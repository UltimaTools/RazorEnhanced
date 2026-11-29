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
from pathlib import Path, PurePosixPath

ROOT = Path(__file__).resolve().parent
LOCK_SHA256 = "65c2dd44d6e8bdd7347c8eb12edc55c40c4fcf086be6c501dc87bf72a90430d6"
REF = ("Microsoft.NETFramework.ReferenceAssemblies.net472", "1.0.3")


def dependencies(root=ROOT):
    entries = {}
    for config in (root / "Razor/packages.config", root / "UltimaSDK/packages.config"):
        for package in ET.parse(config).getroot().findall("package"):
            name, version = package.attrib["id"], package.attrib["version"]
            if not re.fullmatch(r"[A-Za-z0-9_.-]+", name) or not re.fullmatch(r"[A-Za-z0-9_.+-]+", version):
                raise ValueError("Invalid package identity")
            entries[(name.lower(), version.lower())] = (name, version)
    entries[(REF[0].lower(), REF[1])] = REF
    return entries


def files_in_archive(zf):
    files = {}
    for info in zf.infolist():
        path = PurePosixPath(info.filename.replace("\\", "/"))
        mode = info.external_attr >> 16
        if path.is_absolute() or ".." in path.parts or not path.parts or stat.S_ISLNK(mode):
            raise ValueError(f"Unsafe archive entry: {info.filename}")
        if info.is_dir():
            continue
        key = str(path)
        if key in files or key == ".restore-complete":
            raise ValueError(f"Duplicate or reserved archive entry: {key}")
        files[key] = info
    return files


def extract_verified(archive, dest, expected_name, expected_version):
    with zipfile.ZipFile(archive) as zf:
        files = files_in_archive(zf)
        manifests = [name for name in files if "/" not in name and name.endswith(".nuspec")]
        if len(manifests) != 1:
            raise ValueError("Missing or ambiguous nuspec")
        metadata = ET.fromstring(zf.read(manifests[0]))
        def field(key):
            return next((e.text for e in metadata.iter() if e.tag.split("}")[-1] == key), None)
        if (field("id") or "").lower() != expected_name or (field("version") or "").lower() != expected_version:
            raise ValueError("Package identity mismatch")
        if dest.exists():
            if dest.is_symlink() or not dest.is_dir():
                raise ValueError(f"Unsafe cache directory: {dest}")
            actual = {}
            for path in dest.rglob("*"):
                if path.is_symlink():
                    raise ValueError(f"Symlink in cache: {path}")
                if path.is_file() and path.name != ".restore-complete":
                    actual[path.relative_to(dest).as_posix()] = path
            if set(actual) != set(files):
                raise ValueError(f"Cache file list mismatch: {dest}")
            for name, path in actual.items():
                if hashlib.sha256(path.read_bytes()).digest() != hashlib.sha256(zf.read(files[name])).digest():
                    raise ValueError(f"Cache content mismatch: {path}")
            return
        with tempfile.TemporaryDirectory(dir=dest.parent) as tmp:
            unpack = Path(tmp) / "content"
            unpack.mkdir()
            zf.extractall(unpack)
            (unpack / ".restore-complete").touch()
            os.rename(unpack, dest)


def restore(root=ROOT):
    entries = dependencies(root)
    packages = root / "packages"
    packages.mkdir(exist_ok=True)
    with tempfile.TemporaryDirectory(dir=packages) as tmp:
        tmp = Path(tmp)
        archives = []
        aggregate = hashlib.sha256()
        for (name, version), (original, original_version) in sorted(entries.items()):
            url = f"https://api.nuget.org/v3-flatcontainer/{name}/{version}/{name}.{version}.nupkg"
            print(f"Downloading {original} {original_version}", flush=True)
            path = tmp / f"{name}.{version}.nupkg"
            with urllib.request.urlopen(url, timeout=60) as response, path.open("wb") as output:
                shutil.copyfileobj(response, output)
            digest = hashlib.sha256(path.read_bytes()).hexdigest()
            aggregate.update(f"{name}@{version}:{digest}\n".encode())
            archives.append((path, packages / f"{original}.{original_version}", name, version))
        if aggregate.hexdigest() != LOCK_SHA256:
            raise ValueError("Dependency set or official archive digest does not match the checked-in lock")
        for archive, dest, name, version in archives:
            extract_verified(archive, dest, name, version)


if __name__ == "__main__":
    restore()
