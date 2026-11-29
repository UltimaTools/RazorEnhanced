import hashlib
import io
import tempfile
import unittest
import zipfile
from pathlib import Path
from unittest.mock import patch

import restore_linux as restore


def package(extra=None, package_id="Demo"):
    out = io.BytesIO()
    with zipfile.ZipFile(out, "w") as z:
        z.writestr("Demo.nuspec", f"<package><metadata><id>{package_id}</id><version>1.0</version></metadata></package>")
        z.writestr("lib/a.dll", b"payload")
        if extra is not None:
            z.writestr(extra, b"bad")
    return out.getvalue()


class RestoreTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.root = Path(self.temp.name)
        self.addCleanup(self.temp.cleanup)
        self.archive = self.root / "package.zip"
        self.dest = self.root / "cache"

    def test_restore_and_detect_modified_missing_and_extra_cache(self):
        self.archive.write_bytes(package())
        restore.extract_verified(self.archive, self.dest, "demo", "1.0")
        restore.extract_verified(self.archive, self.dest, "demo", "1.0")
        f = self.dest / "lib/a.dll"
        f.write_bytes(b"altered")
        with self.assertRaises(ValueError): restore.extract_verified(self.archive, self.dest, "demo", "1.0")
        f.unlink()
        with self.assertRaises(ValueError): restore.extract_verified(self.archive, self.dest, "demo", "1.0")
        f.write_bytes(b"payload")
        (self.dest / "extra").touch()
        with self.assertRaises(ValueError): restore.extract_verified(self.archive, self.dest, "demo", "1.0")

    def test_traversal_and_identity_are_rejected(self):
        self.archive.write_bytes(package("../escape"))
        with self.assertRaises(ValueError): restore.extract_verified(self.archive, self.dest, "demo", "1.0")
        self.archive.write_bytes(package(package_id="Other"))
        with self.assertRaises(ValueError): restore.extract_verified(self.archive, self.dest, "demo", "1.0")
        self.assertFalse(self.dest.exists())

    def test_symlink_is_rejected(self):
        out = io.BytesIO()
        with zipfile.ZipFile(out, "w") as z:
            info = zipfile.ZipInfo("link")
            info.create_system = 3
            info.external_attr = 0o120777 << 16
            z.writestr(info, "target")
        self.archive.write_bytes(out.getvalue())
        with self.assertRaises(ValueError): restore.extract_verified(self.archive, self.dest, "demo", "1.0")

    def test_locked_digest_and_download_failure_do_not_install(self):
        data = package()
        entries = {("demo", "1.0"): ("Demo", "1.0")}
        digest = hashlib.sha256(f"demo@1.0:{hashlib.sha256(data).hexdigest()}\n".encode()).hexdigest()
        with patch.object(restore, "dependencies", return_value=entries), patch.object(restore.urllib.request, "urlopen", return_value=io.BytesIO(data)), patch.object(restore, "LOCK_SHA256", "0" * 64):
            with self.assertRaises(ValueError): restore.restore(self.root)
        self.assertFalse((self.root / "packages/Demo.1.0").exists())
        with patch.object(restore, "dependencies", return_value=entries), patch.object(restore.urllib.request, "urlopen", side_effect=OSError("offline")), patch.object(restore, "LOCK_SHA256", digest):
            with self.assertRaises(OSError): restore.restore(self.root)
        self.assertFalse((self.root / "packages/Demo.1.0").exists())
        with patch.object(restore, "dependencies", return_value=entries), patch.object(restore.urllib.request, "urlopen", return_value=io.BytesIO(data)), patch.object(restore, "LOCK_SHA256", digest):
            restore.restore(self.root)
        self.assertTrue((self.root / "packages/Demo.1.0/lib/a.dll").is_file())


if __name__ == "__main__":
    unittest.main()
