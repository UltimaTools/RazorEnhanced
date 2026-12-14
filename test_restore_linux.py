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

    def lock_demo(self, data, checksum=None):
        digest = checksum or hashlib.sha256(data).hexdigest()
        (self.root / 'nuget-lock.txt').write_text(f'version 1\ndemo 1.0 {digest}\n')
        return {('demo', '1.0'): ('Demo', '1.0')}

    def test_locked_digest_and_download_failure_do_not_install(self):
        data = package()
        entries = self.lock_demo(data, '0' * 64)
        with patch.object(restore, 'dependencies', return_value=entries), patch.object(restore.urllib.request, 'urlopen', return_value=io.BytesIO(data)):
            with self.assertRaisesRegex(ValueError, 'demo@1.0'): restore.restore(self.root)
        self.assertFalse((self.root / 'packages/Demo.1.0').exists())
        self.assertFalse((self.root / 'packages/.nuget-archives/demo@1.0.nupkg').exists())
        self.lock_demo(data)
        with patch.object(restore, 'dependencies', return_value=entries), patch.object(restore.urllib.request, 'urlopen', side_effect=OSError('offline')):
            with self.assertRaisesRegex(OSError, 'demo@1.0'): restore.restore(self.root)
        self.assertFalse((self.root / 'packages/Demo.1.0').exists())
        with patch.object(restore, 'dependencies', return_value=entries), patch.object(restore.urllib.request, 'urlopen', return_value=io.BytesIO(data)):
            restore.restore(self.root)
        self.assertTrue((self.root / 'packages/Demo.1.0/lib/a.dll').is_file())

    def test_archive_reuse_rehash_and_extracted_cache_validation(self):
        data = package()
        entries = self.lock_demo(data)
        with patch.object(restore, 'dependencies', return_value=entries):
            with patch.object(restore.urllib.request, 'urlopen', return_value=io.BytesIO(data)):
                restore.restore(self.root)
            with patch.object(restore.urllib.request, 'urlopen', side_effect=AssertionError('unexpected network')):
                restore.restore(self.root)
                (self.root / 'packages/Demo.1.0/lib/.restore-complete').touch()
                with self.assertRaisesRegex(ValueError, 'file list'): restore.restore(self.root)
                (self.root / 'packages/Demo.1.0/lib/.restore-complete').unlink()
                (self.root / 'packages/.nuget-archives/demo@1.0.nupkg').write_bytes(b'tampered')
                with self.assertRaisesRegex(ValueError, 'demo@1.0'): restore.restore(self.root)

    def test_dependency_mismatch_fails_before_network_or_cache_creation(self):
        entries = self.lock_demo(package())
        (self.root / 'nuget-lock.txt').write_text('version 1\nother 1.0 ' + '0' * 64 + '\n')
        with patch.object(restore, 'dependencies', return_value=entries), patch.object(restore.urllib.request, 'urlopen', side_effect=AssertionError('unexpected network')):
            with self.assertRaisesRegex(ValueError, 'missing demo@1.0; unexpected other@1.0'): restore.restore(self.root)
        self.assertFalse((self.root / 'packages').exists())

    def test_unsafe_root_and_archive_cache_links_are_rejected(self):
        entries = self.lock_demo(package())
        outside = self.root / 'outside'
        outside.mkdir()
        packages = self.root / 'packages'
        packages.symlink_to(outside, target_is_directory=True)
        with patch.object(restore, 'dependencies', return_value=entries):
            with self.assertRaisesRegex(ValueError, 'Unsafe cache directory'): restore.restore(self.root)
        self.assertEqual(list(outside.iterdir()), [])
        packages.unlink()
        packages.mkdir()
        (packages / '.nuget-archives').symlink_to(outside, target_is_directory=True)
        with patch.object(restore, 'dependencies', return_value=entries):
            with self.assertRaisesRegex(ValueError, 'Unsafe cache directory'): restore.restore(self.root)
        self.assertEqual(list(outside.iterdir()), [])

    def test_cache_root_swap_is_rejected_before_writing_outside(self):
        data = package()
        entries = self.lock_demo(data)
        outside = self.root / 'outside'
        outside.mkdir()
        real_anchor = restore.anchored_directory
        def swap(path):
            if path == self.root / 'packages':
                path.rename(self.root / 'original-packages')
                path.symlink_to(outside, target_is_directory=True)
            return real_anchor(path)
        with patch.object(restore, 'dependencies', return_value=entries), patch.object(restore, 'anchored_directory', side_effect=swap), patch.object(restore.urllib.request, 'urlopen', side_effect=AssertionError('unexpected network')):
            with self.assertRaisesRegex(ValueError, 'safely open'): restore.restore(self.root)
        self.assertEqual(list(outside.iterdir()), [])

    def test_incomplete_second_download_never_installs_first_package(self):
        data = package()
        entries = {('demo', '1.0'): ('Demo', '1.0'), ('other', '1.0'): ('Other', '1.0')}
        checksum = hashlib.sha256(data).hexdigest()
        (self.root / 'nuget-lock.txt').write_text(f'version 1\ndemo 1.0 {checksum}\nother 1.0 {checksum}\n')
        with patch.object(restore, 'dependencies', return_value=entries), patch.object(restore.urllib.request, 'urlopen', side_effect=[io.BytesIO(data), OSError('interrupted')]):
            with self.assertRaisesRegex(OSError, 'other@1.0'): restore.restore(self.root)
        self.assertFalse((self.root / 'packages/Demo.1.0').exists())
        self.assertEqual(list((self.root / 'packages/.nuget-archives').iterdir()), [])

    def test_archive_cache_symlink_is_rejected_without_network(self):
        data = package()
        entries = self.lock_demo(data)
        with patch.object(restore, 'dependencies', return_value=entries), patch.object(restore.urllib.request, 'urlopen', return_value=io.BytesIO(data)):
            restore.restore(self.root)
        archive = self.root / 'packages/.nuget-archives/demo@1.0.nupkg'
        archive.unlink()
        archive.symlink_to(self.archive)
        with patch.object(restore, 'dependencies', return_value=entries), patch.object(restore.urllib.request, 'urlopen', side_effect=AssertionError('unexpected network')):
            with self.assertRaisesRegex(ValueError, 'demo@1.0'): restore.restore(self.root)

    def test_lock_duplicate_and_malformed_rejected(self):
        entries = self.lock_demo(package())
        path = self.root / 'nuget-lock.txt'
        entry = 'demo 1.0 ' + '0' * 64
        for text in ('version 2\n' + entry, 'version 1\n' + entry + '\n' + entry, 'version 1\ndemo 1.0 wrong'):
            with self.subTest(text=text):
                path.write_text(text)
                with patch.object(restore, 'dependencies', return_value=entries), patch.object(restore.urllib.request, 'urlopen', side_effect=AssertionError('unexpected network')):
                    with self.assertRaises(ValueError): restore.restore(self.root)
                self.assertFalse((self.root / 'packages').exists())

    def test_archive_normalization_reserved_names_and_aliases(self):
        self.archive.write_bytes(package('lib\\\\nested.dll'))
        restore.extract_verified(self.archive, self.dest, 'demo', '1.0')
        self.assertEqual((self.dest / 'lib/nested.dll').read_bytes(), b'bad')
        restore.extract_verified(self.archive, self.dest, 'demo', '1.0')
        for extra in ('lib/../escape', 'C:\\\\escape', 'lib/.restore-complete', 'lib//a.dll'):
            with self.subTest(extra=extra):
                self.archive.write_bytes(package(extra))
                with self.assertRaises(ValueError): restore.extract_verified(self.archive, self.root / 'new', 'demo', '1.0')


if __name__ == "__main__":
    unittest.main()
