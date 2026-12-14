using System;
using System.Reflection;
using System.Runtime.Serialization;

internal static class CheckShortFileName
{
    static int Main()
    {
        var type = typeof(Assistant.ClassicUOClient);
        var method = typeof(Assistant.Client).GetMethod("ShortFileName", BindingFlags.Instance | BindingFlags.NonPublic);
        // Uninitialized instance: the constructor is irrelevant and must not touch the client.
        var instance = FormatterServices.GetUninitializedObject(type);
        string[] paths =
        {
            "/opt/classicuo/bin/Debug/net10.0/cuo",
            "/home/user name/with space/UO Folder/client",
            "/tmp/a b/c d/Razor Enhanced.dll",
        };
        foreach (var p in paths)
        {
            var result = (string)method.Invoke(instance, new object[] { p });
            if (result != p) { Console.WriteLine("FAIL: " + p + " -> " + result); return 1; }
        }
        Console.WriteLine("OK: " + paths.Length + " paths returned unchanged");
        return 0;
    }
}
