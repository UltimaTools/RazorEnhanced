#!/usr/bin/env python3
"""Restore the locked packages.config set from NuGet without executing package code."""
import hashlib
import os
import re
import shutil
import stat
import tempfile
import urllib.request
import xml.etree.ElementTree as ET
import zipfile
from contextlib import contextmanager
from pathlib import Path, PurePosixPath

ROOT = Path(__file__).resolve().parent
REF = ("Microsoft.NETFramework.ReferenceAssemblies.net472", "1.0.3")
MARKER = ".restore-complete"


def dependencies(root=ROOT):
    entries = {}
    for config in (root / "Razor/packages.config", root / "UltimaSDK/packages.config"):
        for package in ET.parse(config).getroot().findall("package"):
            name, version = package.attrib["id"], package.attrib["version"]
            if not re.fullmatch(r"[A-Za-z0-9_.-]+", name) or not re.fullmatch(r"[A-Za-z0-9_.+-]+", version):
                raise ValueError(f"Invalid package identity: {name}@{version}")
            entries[(name.lower(), version.lower())] = (name, version)
    entries[(REF[0].lower(), REF[1].lower())] = REF
    return entries


def read_lock(path, entries):
    lines = path.read_text(encoding="utf-8").splitlines()
    if not lines or lines[0] != "version 1":
        raise ValueError("Unsupported or malformed NuGet lock version")
    locked = {}
    for number, line in enumerate(lines[1:], 2):
        fields = line.split()
        if len(fields) != 3:
            raise ValueError(f"Malformed NuGet lock line {number}")
        name, version, checksum = fields
        if (not re.fullmatch(r"[a-z0-9_.-]+", name) or
            not re.fullmatch(r"[a-z0-9_.+-]+", version) or
            not re.fullmatch(r"[0-9a-f]{64}", checksum)):
            raise ValueError(f"Invalid NuGet lock entry at line {number}: {name}@{version}")
        key = (name, version)
        if key in locked:
            raise ValueError(f"Duplicate NuGet lock entry: {name}@{version}")
        locked[key] = checksum
    missing, extra = set(entries) - set(locked), set(locked) - set(entries)
    if missing or extra:
        details = []
        if missing:
            details.append("missing " + ", ".join(f"{n}@{v}" for n, v in sorted(missing)))
        if extra:
            details.append("unexpected " + ", ".join(f"{n}@{v}" for n, v in sorted(extra)))
        raise ValueError("NuGet lock dependency mismatch: " + "; ".join(details))
    return locked


def files_in_archive(zf):
    files = {}
    directories = set()
    seen = set()
    for info in zf.infolist():
        raw = info.filename.replace("\\", "/")
        path = PurePosixPath(raw)
        mode = info.external_attr >> 16
        kind = stat.S_IFMT(mode)
        if (path.is_absolute() or ".." in path.parts or not path.parts or
            re.match(r"^[A-Za-z]:", raw) or kind not in (0, stat.S_IFREG, stat.S_IFDIR)):
            raise ValueError(f"Unsafe archive entry: {info.filename}")
        key = str(path)
        if key in seen or MARKER in path.parts:
            raise ValueError(f"Duplicate or reserved archive entry: {key}")
        seen.add(key)
        if raw.endswith("/"):
            directories.add(key)
        else:
            files[key] = info
        directories.update(str(parent) for parent in path.parents if str(parent) != ".")
    if set(files) & directories:
        raise ValueError("Archive file conflicts with directory")
    return files, directories


def cache_file_hash(root, relative):
    fd = os.open(root, os.O_RDONLY | os.O_DIRECTORY | os.O_NOFOLLOW)
    try:
        parts = PurePosixPath(relative).parts
        for part in parts[:-1]:
            child = os.open(part, os.O_RDONLY | os.O_DIRECTORY | os.O_NOFOLLOW, dir_fd=fd)
            os.close(fd)
            fd = child
        file_fd = os.open(parts[-1], os.O_RDONLY | os.O_NOFOLLOW | os.O_NONBLOCK, dir_fd=fd)
        with os.fdopen(file_fd, 'rb') as stream:
            if not stat.S_ISREG(os.fstat(stream.fileno()).st_mode):
                raise ValueError(f"Unsafe cache file: {relative}")
            checksum = hashlib.sha256()
            for chunk in iter(lambda: stream.read(1024 * 1024), b''):
                checksum.update(chunk)
            return checksum.digest()
    finally:
        os.close(fd)


def extract_verified(archive, dest, expected_name, expected_version):
    with zipfile.ZipFile(archive) as zf:
        files, directories = files_in_archive(zf)
        manifests = [name for name in files if "/" not in name and name.endswith(".nuspec")]
        if len(manifests) != 1:
            raise ValueError("Missing or ambiguous nuspec")
        metadata = ET.fromstring(zf.read(manifests[0]))
        def field(key):
            return next((e.text for e in metadata.iter() if e.tag.split("}")[-1] == key), None)
        if (field("id") or "").lower() != expected_name or (field("version") or "").lower() != expected_version:
            raise ValueError(f"Package identity mismatch: expected {expected_name}@{expected_version}")
        if os.path.lexists(dest):
            if dest.is_symlink() or not dest.is_dir():
                raise ValueError(f"Unsafe cache directory: {dest}")
            actual = {}
            actual_dirs = set()
            for path in dest.rglob("*"):
                relative = path.relative_to(dest).as_posix()
                if path.is_symlink():
                    raise ValueError(f"Symlink in cache: {path}")
                if path.is_file():
                    if relative != MARKER:
                        actual[relative] = path
                elif path.is_dir() and relative != MARKER:
                    actual_dirs.add(relative)
                else:
                    raise ValueError(f"Unsafe cache entry: {path}")
            if set(actual) != set(files) or actual_dirs != directories:
                raise ValueError(f"Cache file list mismatch: {dest}")
            for name, path in actual.items():
                if cache_file_hash(dest, name) != hashlib.sha256(zf.read(files[name])).digest():
                    raise ValueError(f"Cache content mismatch: {path}")
            return
        with tempfile.TemporaryDirectory(dir=dest.parent) as tmp:
            unpack = Path(tmp) / "content"
            unpack.mkdir()
            for name in sorted(directories, key=lambda value: (value.count('/'), value)):
                unpack.joinpath(*PurePosixPath(name).parts).mkdir(parents=True, exist_ok=True)
            for name, info in files.items():
                target = unpack.joinpath(*PurePosixPath(name).parts)
                target.parent.mkdir(parents=True, exist_ok=True)
                with zf.open(info) as source, target.open("xb") as output:
                    shutil.copyfileobj(source, output)
            (unpack / MARKER).touch()
            os.rename(unpack, dest)


def ensure_directory(path):
    if os.path.lexists(path):
        if path.is_symlink() or not path.is_dir():
            raise ValueError(f"Unsafe cache directory: {path}")
    else:
        path.mkdir()


@contextmanager
def anchored_directory(path):
    flags = os.O_RDONLY | os.O_DIRECTORY | os.O_NOFOLLOW
    try:
        fd = os.open(path, flags)
    except OSError as exc:
        raise ValueError(f"Cannot safely open cache directory: {path}: {exc}") from exc
    try:
        anchor = Path(f"/proc/self/fd/{fd}")
        if not anchor.is_dir():
            raise ValueError("A mounted /proc/self/fd is required for safe cache access")
        yield anchor
    finally:
        os.close(fd)


def copy_and_hash(source, target):
    checksum = hashlib.sha256()
    with target.open("xb") as output:
        while True:
            chunk = source.read(1024 * 1024)
            if not chunk:
                break
            checksum.update(chunk)
            output.write(chunk)
    return checksum.hexdigest()


def restore(root=ROOT):
    root = Path(root)
    entries = dependencies(root)
    locked = read_lock(root / "nuget-lock.txt", entries)
    packages = root / "packages"
    ensure_directory(packages)
    with anchored_directory(packages) as safe_packages:
        archives_dir = safe_packages / ".nuget-archives"
        ensure_directory(archives_dir)
        with anchored_directory(archives_dir) as safe_archives:
            restore_archives(entries, locked, safe_packages, safe_archives)


def restore_archives(entries, locked, packages, archives_dir):
    with tempfile.TemporaryDirectory(dir=packages) as tmp:
        tmp = Path(tmp)
        archives = []
        for (name, version), (original, original_version) in sorted(entries.items()):
            identity = f"{name}@{version}"
            cached = archives_dir / f"{identity}.nupkg"
            staged = tmp / f"{identity}.nupkg"
            cached_existed = os.path.lexists(cached)
            if cached_existed:
                flags = os.O_RDONLY | os.O_NOFOLLOW | os.O_NONBLOCK
                try:
                    fd = os.open(cached, flags)
                    with os.fdopen(fd, "rb") as source:
                        if not stat.S_ISREG(os.fstat(source.fileno()).st_mode):
                            raise ValueError(f"Unsafe cached archive for {identity}")
                        actual = copy_and_hash(source, staged)
                except OSError as exc:
                    raise ValueError(f"Cannot safely read cached archive for {identity}: {exc}") from exc
            else:
                url = f"https://api.nuget.org/v3-flatcontainer/{name}/{version}/{name}.{version}.nupkg"
                print(f"Downloading {original} {original_version}", flush=True)
                try:
                    with urllib.request.urlopen(url, timeout=60) as source:
                        actual = copy_and_hash(source, staged)
                except OSError as exc:
                    raise OSError(f"Download failed for {identity}: {exc}") from exc
            if actual != locked[(name, version)]:
                raise ValueError(f"SHA256 mismatch for {identity}: expected {locked[(name, version)]}, got {actual}")
            archives.append((staged, cached, packages / f"{original}.{original_version}", name, version, cached_existed))
        for staged, _, dest, name, version, _ in archives:
            try:
                extract_verified(staged, dest, name, version)
            except (OSError, ValueError, ET.ParseError, zipfile.BadZipFile) as exc:
                raise ValueError(f"Cannot restore {name}@{version}: {exc}") from exc
        for staged, cached, _, name, version, cached_existed in archives:
            if not cached_existed:
                try:
                    os.link(staged, cached, follow_symlinks=False)
                except FileExistsError:
                    raise ValueError(f"Archive cache changed during restore: {name}@{version}")


if __name__ == "__main__":
    restore()
