using System;
using System.IO;
using System.Resources;
using System.Collections;
using System.Windows.Forms;
using FastColoredTextBoxNS;

internal static class VerifyResourceEntries
{
    private static int Main(string[] args)
    {
        object colors = null, images = null;
        using (var reader = new ResourceReader(args[0]))
        {
            foreach (DictionaryEntry entry in reader)
            {
                if ((string)entry.Key == "fastColoredTextBoxEditor.ServiceColors") colors = entry.Value;
                if ((string)entry.Key == "imageList2.ImageStream") images = entry.Value;
            }
        }
        if (!(colors is ServiceColors) || !(images is ImageListStreamer))
        {
            Console.Error.WriteLine("Resource types missing or mismatched");
            return 1;
        }
        Console.WriteLine("ServiceColors: " + colors.GetType().FullName);
        Console.WriteLine("ImageStream: " + images.GetType().FullName);
        return 0;
    }
}
