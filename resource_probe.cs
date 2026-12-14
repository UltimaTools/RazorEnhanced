using System;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;

internal static class ResourceProbe
{
    private static int Main(string[] args)
    {
        Assembly assembly = Assembly.LoadFrom(args[0]);
        int count = 0;
        foreach (string name in assembly.GetManifestResourceNames())
        {
            string input = name == "Assistant.UI.App.ico" ? args[2] : Path.Combine(args[1], name);
            if (!File.Exists(input)) { Console.Error.WriteLine("Missing source: " + name); return 1; }
            using (Stream embedded = assembly.GetManifestResourceStream(name))
            using (Stream generated = File.OpenRead(input))
            using (SHA256 sha = SHA256.Create())
            {
                string a = Convert.ToBase64String(sha.ComputeHash(embedded));
                string b = Convert.ToBase64String(sha.ComputeHash(generated));
                if (a != b) { Console.Error.WriteLine("Mismatch: " + name); return 1; }
            }
            Console.WriteLine(name);
            count++;
        }
        return count == 23 ? 0 : 1;
    }
}
