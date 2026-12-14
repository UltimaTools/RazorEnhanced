import os
import pathlib
import shutil
import subprocess
import tempfile
import unittest

ROOT = pathlib.Path(__file__).resolve().parent


class LauncherTest(unittest.TestCase):
    def test_numeric_ironpython_binding(self):
        source = os.environ.get('CLASSICUO_NUMERICS_FIXTURE')
        if not source:
            self.skipTest('set CLASSICUO_NUMERICS_FIXTURE to the unmodified ClassicUO System.Numerics.dll')
        libs = pathlib.Path(os.environ.get('RAZOR_NUMERIC_LIB_DIR', str(ROOT / 'bin/x64/Debug')))
        with tempfile.TemporaryDirectory(prefix='numeric-fixture-') as root:
            fixture = pathlib.Path(root)
            exe = fixture / 'numeric-diagnostic.exe'
            subprocess.run(['bash', str(ROOT / 'mono-tools.sh'), 'mcs',
                            '-r:' + str(libs / 'IronPython.dll'), '-r:' + str(libs / 'Microsoft.Scripting.dll'),
                            '-r:' + str(libs / 'Microsoft.Dynamic.dll'), '-out:' + str(exe), str(ROOT / 'numeric_diagnostic.cs')], check=True)
            shutil.copyfile(source, fixture / 'System.Numerics.dll')
            env = dict(os.environ, MONO_PATH=str(fixture) + os.pathsep + str(libs))
            cmd = ['bash', str(ROOT / 'mono-tools.sh'), 'run', str(exe), str(libs), str(fixture)]
            bad = subprocess.run(cmd, env=env, text=True, capture_output=True)
            self.assertNotEqual(bad.returncode, 0, bad.stdout + bad.stderr)
            self.assertIn(str(fixture / 'System.Numerics.dll'), bad.stdout)
            self.assertIn('ReadOnlySpan', bad.stderr)
            self.assertIn('get_Item', bad.stderr)
            core = next(line.removeprefix('MSCORLIB ') for line in bad.stdout.splitlines() if line.startswith('MSCORLIB '))
            self.assertEqual(pathlib.Path(core).name.lower(), 'mscorlib.dll')
            self.assertFalse(pathlib.Path(core).is_relative_to(fixture))
            (fixture / 'System.Numerics.dll').unlink()
            good = subprocess.run(cmd, env=env, text=True, capture_output=True, check=True)
            self.assertIn('MSCORLIB ' + core, good.stdout)
            self.assertIn('2904566157', good.stdout)
            self.assertIn('4294967295', good.stdout)
            self.assertIn('2904566157', (fixture / 'numeric.json').read_text())
            self.assertEqual((fixture / 'numeric.txt').read_text(), '2904566157 4294967295')

    def test_launcher_requires_dist_helper_and_never_prepares(self):
        with tempfile.TemporaryDirectory(prefix='launcher fixture ') as tmp:
            root = pathlib.Path(tmp) / 'razor source'
            dist = pathlib.Path(tmp) / 'dist with spaces'
            root.mkdir(); dist.mkdir()
            shutil.copyfile(ROOT / 'start-razor.sh', root / 'start-razor.sh')
            exe = root / 'bin/x64/Debug/RazorEnhanced.exe'
            exe.parent.mkdir(parents=True); exe.write_bytes(b'fixture')
            fakebin = pathlib.Path(tmp) / 'fake bin'; fakebin.mkdir()
            mono = fakebin / 'mono'
            mono.write_text('#!/bin/sh\nprintf "MONO=%s\\nLIB=%s\\n" "$*" "$LD_LIBRARY_PATH"\n')
            mono.chmod(0o755)
            env = dict(os.environ, PATH=str(fakebin) + os.pathsep + os.environ['PATH'])
            cmd = ['bash', str(root / 'start-razor.sh'), str(dist)]
            missing = subprocess.run(cmd, env=env, capture_output=True, text=True)
            self.assertNotEqual(missing.returncode, 0)
            self.assertIn('helper missing', missing.stderr)
            helper = dist / 'prepare-linux.py'
            helper.write_text('import sys\nsys.exit(1)\n')
            failed = subprocess.run(cmd, env=env, capture_output=True, text=True)
            self.assertNotEqual(failed.returncode, 0)
            self.assertIn('Prepare explicitly', failed.stderr)
            helper.write_text('import sys\nassert sys.argv[1:] == ["--check", ' + repr(str(dist)) + ']\n')
            before = {p.name: p.read_bytes() for p in dist.iterdir()}
            result = subprocess.run(cmd, env=env, capture_output=True, text=True, check=True)
            self.assertIn('RazorEnhanced.exe', result.stdout)
            self.assertIn('LIB=' + str(dist), result.stdout)
            self.assertEqual(before, {p.name: p.read_bytes() for p in dist.iterdir()})


if __name__ == '__main__':
    unittest.main()
