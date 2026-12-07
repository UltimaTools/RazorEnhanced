import json
import os
import pathlib
import shutil
import subprocess
import tempfile
import unittest

ROOT = pathlib.Path(__file__).resolve().parent


class BuildScriptTests(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory(prefix='razor build test ')
        self.addCleanup(self.tmp.cleanup)
        self.base = pathlib.Path(self.tmp.name)
        self.root = self.base / 'checkout with spaces'
        self.root.mkdir()
        shutil.copyfile(ROOT / 'build-linux.sh', self.root / 'build-linux.sh')
        (self.root / 'Razor.Linux.sln').touch()
        self.framework = self.root / 'packages/Microsoft.NETFramework.ReferenceAssemblies.net472.1.0.3/build/.NETFramework/v4.7.2'
        self.framework.mkdir(parents=True)
        (self.framework / 'mscorlib.dll').touch()
        self.fakebin = self.base / 'fake bin'
        self.fakebin.mkdir()
        self.record = self.base / 'invocation.json'
        dotnet = self.fakebin / 'dotnet'
        dotnet.write_text('#!/usr/bin/python3\nimport json,os,sys\nwith open(os.environ["RECORD"],"w") as f: json.dump({"args":sys.argv[1:],"temp":os.environ.get("TEMP"),"cwd":os.getcwd()},f)\nsys.exit(int(os.environ.get("EXIT_CODE","0")))\n')
        dotnet.chmod(0o755)
        self.env = dict(os.environ, PATH=str(self.fakebin) + os.pathsep + os.environ['PATH'], RECORD=str(self.record), TEMP='/not/a/valid/temp')

    def run_script(self, *args, env=None):
        return subprocess.run(['bash', str(self.root / 'build-linux.sh'), *args], cwd=self.base,
                              env=env or self.env, text=True, capture_output=True)

    def test_isolated_output_and_inherited_temp_are_handled(self):
        result = self.run_script('output with spaces')
        self.assertEqual(result.returncode, 0, result.stderr)
        data = json.loads(self.record.read_text())
        self.assertEqual(data['cwd'], str(self.root))
        self.assertIn('-p:OutDir=' + str(self.base / 'output with spaces') + '/', data['args'])
        self.assertIn('-p:FrameworkPathOverride=' + str(self.framework), data['args'])
        self.assertIn('-p:UseLinuxLegacyResources=true', data['args'])
        self.assertIn('-p:UseSharedCompilation=false', data['args'])
        self.assertNotEqual(data['temp'], self.env['TEMP'])
        self.assertTrue(pathlib.Path(data['temp']).is_dir())
        self.assertIn(data['temp'], result.stdout)
        first = data['temp']
        second = self.run_script('output with spaces')
        self.assertEqual(second.returncode, 0, second.stderr)
        self.assertNotEqual(json.loads(self.record.read_text())['temp'], first)

    def test_missing_packages_prevents_build_and_failure_is_propagated(self):
        (self.framework / 'mscorlib.dll').unlink()
        result = self.run_script()
        self.assertNotEqual(result.returncode, 0)
        self.assertIn('restore_linux.py', result.stderr)
        self.assertFalse(self.record.exists())
        (self.framework / 'mscorlib.dll').touch()
        result = self.run_script(env=dict(self.env, EXIT_CODE='17'))
        self.assertEqual(result.returncode, 17)
        self.assertFalse(any(x.startswith('-p:OutDir=') for x in json.loads(self.record.read_text())['args']))


if __name__ == '__main__':
    unittest.main()
