using System;
using IronPython.Hosting;
class NumericDiagnostic
{
    static int Main(string[] args)
    {
        try
        {
            var e = Python.CreateEngine();
            e.SetSearchPaths(new[] { System.IO.Path.Combine(args[0], "Lib"), args[0] });
            var s = e.CreateScope();
            s.SetVariable("output_dir", args[1]);
            e.Execute("import clr\nclr.AddReference('System.Numerics')\nimport json, System, os\nimport System.Numerics\nprint('MSCORLIB', clr.GetClrType(System.Object).Assembly.Location)\nprint('NUMERICS', System.Numerics.BigInteger.Parse('2904566157').GetType().Assembly.Location)\nx = 2904566157\nvalues = {'gump': x, 'large': 4294967295}\nj = json.dumps(values)\nt = str(x) + ' ' + repr(values['large'])\nwith open(os.path.join(output_dir, 'numeric.json'), 'w') as f: f.write(j)\nwith open(os.path.join(output_dir, 'numeric.txt'), 'w') as f: f.write(t)\nwith open(os.path.join(output_dir, 'numeric.json'), 'r') as f: assert json.load(f) == values\nwith open(os.path.join(output_dir, 'numeric.txt'), 'r') as f: assert f.read() == t\nprint('JSON', j)\nprint('TEXT', t)", s);
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }
}
