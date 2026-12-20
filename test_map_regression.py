import os
import pathlib
import shutil
import subprocess
import tempfile
import unittest

ROOT = pathlib.Path(__file__).resolve().parent


class MapRegressionTest(unittest.TestCase):
    def test_map_loader_lifecycle(self):
        with tempfile.TemporaryDirectory(prefix='razor-map-test-') as tmp:
            root = pathlib.Path(tmp)
            output = root / 'out'
            output.mkdir()
            source = root / 'map_regression.cs'
            shutil.copyfile(ROOT / 'map_regression.cs', source)
            intermediate = root / 'intermediate'
            intermediate.mkdir()
            env = dict(os.environ, HOME=tmp, DOTNET_CLI_HOME=tmp, TEMP=str(intermediate),
                       NUGET_PACKAGES=str(root / 'nuget'))
            framework = pathlib.Path(os.environ.get('NET472_REFERENCE_ASSEMBLIES', ROOT / 'packages/Microsoft.NETFramework.ReferenceAssemblies.net472.1.0.3/build/.NETFramework/v4.7.2'))
            packages = pathlib.Path(os.environ.get('RAZOR_PACKAGES', ROOT / 'packages'))
            search = ['{HintPathFromItem}', '{TargetFrameworkDirectory}', '{RawFileName}']
            search += [str(packages / p) for p in (
                'NLog.5.3.2/lib/net46', 'System.Buffers.4.5.1/lib/net461',
                'System.Memory.4.5.5/lib/net461', 'System.Numerics.Vectors.4.5.0/lib/net46',
                'System.Runtime.CompilerServices.Unsafe.6.0.0/lib/net461')]
            env['AssemblySearchPaths'] = ';'.join(search)
            subprocess.run(['dotnet', 'msbuild', str(ROOT / 'UltimaSDK/Ultima.csproj'), '-t:Rebuild',
                            '-p:Configuration=Debug', '-p:Platform=x64', '-p:UseSharedCompilation=false',
                            '-p:FrameworkPathOverride=' + str(framework), '-p:OutDir=' + str(output) + '/',
                            '-verbosity:quiet'], env=env, cwd=tmp, check=True)
            self.assertTrue(source.exists(), 'build removed test source')
            executable = output / 'map-regression.exe'
            subprocess.run(['bash', str(ROOT / 'mono-tools.sh'), 'mcs',
                            '-r:' + str(output / 'Ultima.dll'), '-out:' + str(executable),
                            source.name], cwd=tmp, env=env, check=True)
            result = subprocess.run(['bash', str(ROOT / 'mono-tools.sh'), 'run', str(executable), str(root)], cwd=tmp, env=env,
                                    text=True, capture_output=True)
            self.assertEqual(0, result.returncode, result.stdout + result.stderr)
            self.assertIn('map regression passed', result.stdout)


if __name__ == '__main__':
    unittest.main()
