import json
import os
import pathlib
import shutil
import signal
import subprocess
import tempfile
import time
import unittest

ROOT = pathlib.Path(__file__).resolve().parent


class BuildScriptTests(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory(prefix='razor build test ')
        self.addCleanup(self.tmp.cleanup)
        self.base = pathlib.Path(self.tmp.name)
        self.root = self.base / 'checkout with spaces'
        self.root.mkdir()
        for name in ('build-linux.sh', 'mono-tools.sh'):
            shutil.copyfile(ROOT / name, self.root / name)
        (self.root / 'Razor.Linux.sln').touch()
        self.framework = self.root / 'packages/Microsoft.NETFramework.ReferenceAssemblies.net472.1.0.3/build/.NETFramework/v4.7.2'
        self.framework.mkdir(parents=True)
        (self.framework / 'mscorlib.dll').touch()
        self.fakebin = self.base / 'fake bin'
        self.fakebin.mkdir()
        self.record = self.base / 'invocation.json'
        dotnet = self.fakebin / 'dotnet'
        dotnet.write_text('#!/usr/bin/python3\nimport json,os,sys,time\nwith open(os.environ["RECORD"],"w") as f: json.dump({"args":sys.argv[1:],"temp":os.environ.get("TEMP"),"cwd":os.getcwd()},f)\ntime.sleep(float(os.environ.get("DELAY","0")))\nsys.exit(int(os.environ.get("EXIT_CODE","0")))\n')
        dotnet.chmod(0o755)
        prefix = self.base / 'mono prefix'
        self.mono = prefix / 'bin/mono'
        self.mono.parent.mkdir(parents=True)
        self.mono.write_text('#!/bin/sh\nexit 0\n')
        self.mono.chmod(0o755)
        self.tools = prefix / 'lib/mono/4.5'
        self.tools.mkdir(parents=True)
        for name in ('resgen.exe', 'sn.exe'):
            (self.tools / name).touch()
        self.inherited = self.base / 'inherited temp'
        self.inherited.mkdir()
        (self.inherited / 'keep').touch()
        self.env = dict(os.environ, PATH=str(self.fakebin) + os.pathsep + os.environ['PATH'],
                        RECORD=str(self.record), TEMP='/not/a/valid/temp', TMPDIR=str(self.inherited),
                        RAZOR_MONO=str(self.mono))
        for name in ('RAZOR_RESGEN_EXE', 'RAZOR_SN_EXE', 'RAZOR_MONO_DIR'):
            self.env.pop(name, None)

    def run_script(self, *args, env=None):
        return subprocess.run(['bash', str(self.root / 'build-linux.sh'), *args], cwd=self.base,
                              env=env or self.env, text=True, capture_output=True)

    def test_discovery_propagation_and_cleanup(self):
        result = self.run_script('output with spaces')
        self.assertEqual(result.returncode, 0, result.stderr)
        data = json.loads(self.record.read_text())
        self.assertEqual(data['cwd'], str(self.root))
        self.assertIn('-p:OutDir=' + str(self.base / 'output with spaces') + '/', data['args'])
        self.assertIn('-p:FrameworkPathOverride=' + str(self.framework), data['args'])
        self.assertIn('-p:MonoExecutable=' + str(self.mono), data['args'])
        self.assertIn('-p:MonoResgenExe=' + str(self.tools / 'resgen.exe'), data['args'])
        self.assertIn('-p:MonoSnExe=' + str(self.tools / 'sn.exe'), data['args'])
        self.assertNotEqual(data['temp'], self.env['TEMP'])
        self.assertFalse(pathlib.Path(data['temp']).exists())
        self.assertTrue((self.inherited / 'keep').exists())

    def test_relative_tmpdir_uses_absolute_owned_path_and_preserves_checkout_decoy(self):
        relative = self.base / 'relative tmp'
        relative.mkdir()
        decoy_parent = self.root / 'relative tmp'
        decoy_parent.mkdir()
        fake_mktemp = self.fakebin / 'mktemp'
        fake_mktemp.write_text('#!/usr/bin/python3\nimport os,sys\np=os.path.join(os.path.dirname(sys.argv[-1]), "razor-build.fixed")\nos.mkdir(p)\nprint(p)\n')
        fake_mktemp.chmod(0o755)
        decoy = decoy_parent / 'razor-build.fixed'
        decoy.mkdir()
        (decoy / 'keep').write_text('unrelated')
        result = self.run_script(env=dict(self.env, TMPDIR='relative tmp'))
        self.assertEqual(result.returncode, 0, result.stderr)
        data = json.loads(self.record.read_text())
        self.assertEqual(data['temp'], str(relative / 'razor-build.fixed'))
        self.assertFalse((relative / 'razor-build.fixed').exists())
        self.assertEqual((decoy / 'keep').read_text(), 'unrelated')

    def test_overrides_take_precedence_and_invalid_fails_closed(self):
        override = self.base / 'alternate resgen.exe'
        override.touch()
        result = self.run_script(env=dict(self.env, RAZOR_RESGEN_EXE=str(override)))
        self.assertEqual(result.returncode, 0, result.stderr)
        self.assertIn('-p:MonoResgenExe=' + str(override), json.loads(self.record.read_text())['args'])
        alternate = self.base / 'alternate mono tools'
        alternate.mkdir()
        (alternate / 'resgen.exe').touch()
        (alternate / 'sn.exe').touch()
        result = self.run_script(env=dict(self.env, RAZOR_MONO_DIR=str(alternate), RAZOR_RESGEN_EXE=str(override)))
        self.assertEqual(result.returncode, 0, result.stderr)
        args = json.loads(self.record.read_text())['args']
        self.assertIn('-p:MonoResgenExe=' + str(override), args)
        self.assertIn('-p:MonoSnExe=' + str(alternate / 'sn.exe'), args)
        self.record.unlink()
        result = self.run_script(env=dict(self.env, RAZOR_RESGEN_EXE=str(self.base / 'missing')))
        self.assertNotEqual(result.returncode, 0)
        self.assertIn('resgen.exe', result.stderr)
        self.assertFalse(self.record.exists())
        result = self.run_script(env=dict(self.env, RAZOR_MONO=str(self.base / 'missing-mono')))
        self.assertNotEqual(result.returncode, 0)
        self.assertFalse(self.record.exists())
        (self.tools / 'sn.exe').unlink()
        result = self.run_script()
        self.assertNotEqual(result.returncode, 0)
        self.assertIn('sn.exe', result.stderr)
        self.assertFalse(self.record.exists())

    def test_missing_packages_failure_exit_code_and_keep(self):
        (self.framework / 'mscorlib.dll').unlink()
        result = self.run_script()
        self.assertNotEqual(result.returncode, 0)
        self.assertIn('restore_linux.py', result.stderr)
        self.assertFalse(self.record.exists())
        (self.framework / 'mscorlib.dll').touch()
        result = self.run_script(env=dict(self.env, EXIT_CODE='17'))
        self.assertEqual(result.returncode, 17)
        self.assertFalse(pathlib.Path(json.loads(self.record.read_text())['temp']).exists())
        result = self.run_script('--keep-intermediates', env=dict(self.env, EXIT_CODE='19'))
        self.assertEqual(result.returncode, 19)
        self.assertTrue(pathlib.Path(json.loads(self.record.read_text())['temp']).is_dir())

    def test_termination_cleans_only_owned_intermediate(self):
        for sig, status in ((signal.SIGTERM, 143), (signal.SIGHUP, 129), (signal.SIGINT, 130)):
            with self.subTest(signal=sig):
                self.record.unlink(missing_ok=True)
                process = subprocess.Popen(['bash', str(self.root / 'build-linux.sh')], cwd=self.base,
                                           env=dict(self.env, DELAY='1'), stdout=subprocess.PIPE, stderr=subprocess.PIPE, text=True)
                for _ in range(100):
                    if self.record.exists():
                        break
                    time.sleep(0.02)
                self.assertTrue(self.record.exists())
                data = json.loads(self.record.read_text())
                process.send_signal(sig)
                process.communicate(timeout=10)
                self.assertEqual(process.returncode, status)
                self.assertFalse(pathlib.Path(data['temp']).exists())
                self.assertTrue((self.inherited / 'keep').exists())


if __name__ == '__main__':
    unittest.main()
