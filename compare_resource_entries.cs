using System;
using System.Collections;
using System.IO;
using System.Resources;
using System.Windows.Forms;
using FastColoredTextBoxNS;

internal static class CompareResourceEntries
{
    static object Find(IResourceReader reader, string key)
    {
        foreach (DictionaryEntry e in reader) if ((string)e.Key == key) return e.Value;
        throw new Exception("Missing resource " + key);
    }
    static bool Same(ServiceColors a, ServiceColors b)
    {
        foreach (var p in typeof(ServiceColors).GetProperties())
            if (p.CanRead && p.GetIndexParameters().Length == 0 && !object.Equals(p.GetValue(a, null), p.GetValue(b, null))) return false;
        return true;
    }
    static byte[] Serialize(object obj)
    {
        using (var s = new MemoryStream())
        {
            new System.Runtime.Serialization.Formatters.Binary.BinaryFormatter().Serialize(s, obj);
            return s.ToArray();
        }
    }
    static bool Equal(byte[] a, byte[] b)
    {
        if (a.Length != b.Length) return false;
        for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
        return true;
    }
    static int Main(string[] args)
    {
        using (var source = new ResXResourceReader(args[0]))
        using (var generated = new ResourceReader(args[1]))
        {
            var a = (ServiceColors)Find(source, "fastColoredTextBoxEditor.ServiceColors");
            var b = (ServiceColors)Find(generated, "fastColoredTextBoxEditor.ServiceColors");
            if (!Same(a, b)) throw new Exception("ServiceColors changed");
            var original = (ImageListStreamer)Find(source, "imageList2.ImageStream");
            var result = (ImageListStreamer)Find(generated, "imageList2.ImageStream");
            var x = Serialize(original); var y = Serialize(result);
            if (!Equal(x, y)) throw new Exception("ImageListStreamer changed");
            var corrupted = (byte[])y.Clone(); corrupted[corrupted.Length - 1] ^= 1;
            if (Equal(x, corrupted)) throw new Exception("Negative comparison failed");
            Console.WriteLine("ServiceColors properties match; serialized ImageListStreamer matches; corrupted control rejected.");
        }
        return 0;
    }
}
