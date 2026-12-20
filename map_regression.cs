using System;
using System.IO;
using Ultima;
using Ultima.Helpers;

internal static class MapRegression
{
    private static void Assert(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }

    private static void Sized(string path, long length, ushort tile = 0)
    {
        using (var stream = File.Create(path))
        {
            stream.SetLength(length);
            if (length >= 6)
            {
                stream.Position = 4;
                stream.WriteByte((byte)tile);
                stream.WriteByte((byte)(tile >> 8));
            }
        }
    }

    private static void Mul(string dir, int facet, int width, ushort tile, int height = 4096)
    {
        long blocks = (width / 8L) * (height / 8);
        Sized(Path.Combine(dir, $"map{facet}.mul"), blocks * 196, tile);
        Sized(Path.Combine(dir, $"staidx{facet}.mul"), blocks * 12);
        Sized(Path.Combine(dir, $"statics{facet}.mul"), 0);
    }

    private static void Uop(string dir)
    {
        using (var writer = new BinaryWriter(File.Create(Path.Combine(dir, "map1legacymul.uop"))))
        {
            writer.Write(0x50594Du); writer.Write(5u); writer.Write(0u); writer.Write(28L);
            writer.Write(1u); writer.Write(1); writer.Write(1); writer.Write(0L);
            writer.Write(74L); writer.Write(0); writer.Write(100352); writer.Write(100352);
            writer.Write(UopUtils.HashFileName("build/map1legacymul/00000000.dat"));
            writer.Write(0u); writer.Write((short)0);
            writer.Write(0); writer.Write((ushort)123); writer.Write(new byte[100346]);
        }
        Sized(Path.Combine(dir, "staidx1.mul"), 512 * 12);
        Sized(Path.Combine(dir, "statics1.mul"), 0);
    }

    private static void ExpectFacetError(Map map, string facet)
    {
        try { var tiles = map.Tiles; throw new Exception("expected invalid " + facet); }
        catch (InvalidDataException ex) { Assert(ex.Message.Contains(facet), ex.Message); }
    }

    private static void Main(string[] args)
    {
        string root = args[0];
        string a = Path.Combine(root, "a"), b = Path.Combine(root, "b"), c = Path.Combine(root, "c");
        Directory.CreateDirectory(a); Directory.CreateDirectory(b); Directory.CreateDirectory(c);
        Mul(a, 0, 6144, 41); Mul(a, 1, 7168, 42);
        Mul(a, 2, 2312, 0, 1600);
        Mul(a, 3, 16, 33, 2048);
        Mul(a, 4, 24, 44, 1448);
        Mul(a, 5, 32, 55, 4096);
        using (var stream = new FileStream(Path.Combine(a, "map2.mul"), FileMode.Open, FileAccess.Write))
        {
            stream.Position = 288L * 200 * 196 + 4;
            stream.WriteByte(77);
        }
        Map ilshenar = Map.Ilshenar;
        Files.Directory = a;
        Assert(Object.ReferenceEquals(ilshenar, Map.Ilshenar), "static facet identity");
        Assert(Map.Ilshenar.Width == 2312 && Map.Ilshenar.Height == 1600, "custom map2 dimensions");
        Assert(Map.Ilshenar.Tiles.GetLandBlock(288, 0)[0].Id == 77, "custom map2 last column");
        Assert(Map.Malas.Width == 16 && Map.Malas.Tiles.GetLandBlock(0, 0)[0].Id == 33, "custom map3");
        Assert(Map.Tokuno.Width == 24 && Map.Tokuno.Tiles.GetLandBlock(0, 0)[0].Id == 44, "custom map4");
        Assert(Map.TerMur.Width == 32 && Map.TerMur.Tiles.GetLandBlock(0, 0)[0].Id == 55, "custom map5");
        Assert(Map.Felucca.Width == 6144 && Map.Trammel.Width == 7168 && Map.Trammel.FileIndex == 1, "standard dimensions");
        Assert(Map.Trammel.Tiles.GetLandBlock(0, 0)[0].Id == 42, "map1 land");
        Mul(b, 0, 8, 73);
        Map.Custom = new Map(b, 0, 9, 8, 4096);
        Map custom = Map.Custom;
        Files.Directory = b;
        Sized(Path.Combine(a, "map1.mul"), 0);
        Assert(Object.ReferenceEquals(custom, Map.Custom), "explicit custom map preserved");
        Assert(Object.ReferenceEquals(ilshenar, Map.Ilshenar) && Map.Ilshenar.Width == 2304, "missing map2 resets width");
        Assert(Map.Malas.Width == 2560 && Map.Tokuno.Width == 1448 && Map.TerMur.Width == 1280, "missing facets reset widths");
        Assert(!Map.Ilshenar.Tiles.AllFilesExist(), "missing map2 stays unavailable");
        Sized(Path.Combine(a, "staidx2.mul"), 11);
        Files.Directory = a;
        Assert(Map.Ilshenar.Width == 2304 && Map.Ilshenar.Tiles.GetLandBlock(0, 0)[0].Id == 0, "short map2 index preserves default terrain");
        Assert(Map.Felucca.Tiles.GetLandBlock(0, 0)[0].Id == 41, "short map2 index remains facet-local");
        Files.Directory = b;
        Assert(Map.Ilshenar.Width == 2304 && !Map.Ilshenar.Tiles.AllFilesExist(), "missing map2 clears prior error");
        Assert(Map.Felucca.Width == 8 && Map.Trammel.Width == 8 && Map.Trammel.FileIndex == 0, "custom fallback after reload");
        Assert(Map.Trammel.Tiles.GetLandBlock(0, 0)[0].Id == 73, "reloaded land");
        Sized(Path.Combine(b, "map1.mul"), 0);
        Files.Directory = b;
        Assert(Map.Trammel.FileIndex == 0, "empty map1 fallback");
        using (var writer = new BinaryWriter(File.OpenWrite(Path.Combine(b, "staidx0.mul"))))
        {
            writer.Write(0); writer.Write(7); writer.Write(0);
        }
        using (var writer = new BinaryWriter(File.Create(Path.Combine(b, "statics0.mul"))))
        {
            writer.Write((ushort)88); writer.Write(new byte[5]);
        }
        Mul(b, 1, 6144, 99);
        Sized(Path.Combine(b, "staidx1.mul"), 11);
        Files.Directory = b;
        Assert(Map.Felucca.Tiles.GetLandBlock(0, 0)[0].Id == 73, "facet zero remains usable");
        Assert(Map.Trammel.FileIndex == 1 && Map.Trammel.Width == 6144 && Map.Trammel.Tiles.GetLandBlock(0, 0)[0].Id == 99, "partial index keeps map1 terrain");
        Assert(Map.Trammel.Tiles.GetStaticTiles(0, 0).Length == 0, "partial index has no complete static record");
        Sized(Path.Combine(b, "staidx1.mul"), 512 * 12 * 2);
        Files.Directory = b;
        Assert(Map.Trammel.Tiles.GetLandBlock(0, 0)[0].Id == 99, "short index keeps terrain");
        File.Delete(Path.Combine(b, "staidx1.mul"));
        Files.Directory = b;
        Assert(Map.Trammel.FileIndex == 1 && Map.Trammel.Tiles.GetLandBlock(0, 0)[0].Id == 99, "missing index retains map1");
        Assert(Map.Felucca.Tiles.GetStaticTiles(0, 0).Length == 1 && Map.Felucca.Tiles.GetStaticTiles(0, 0)[0].Id == 88, "map0 statics are present");
        Assert(Map.Trammel.Tiles.GetStaticTiles(0, 0).Length == 0, "missing map1 index does not borrow map0 statics");
        Sized(Path.Combine(c, "map0.mul"), 0);
        Files.Directory = c;
        ExpectFacetError(Map.Trammel, "map1");
        Mul(c, 0, 8, 11); Uop(c);
        Files.Directory = c;
        Assert(Map.Trammel.Width == 8 && Map.Trammel.FileIndex == 1, "UOP dimensions");
        Assert(Map.Trammel.Tiles.GetLandBlock(0, 0)[0].Id == 123, "UOP land");
        Map.Reload();
        using (var writer = new BinaryWriter(File.Create(Path.Combine(c, "map1legacymul.uop"))))
        {
            writer.Write(0x50594Du); writer.Write(5u); writer.Write(0u); writer.Write(28L);
            writer.Write(1u); writer.Write(1);
        }
        Files.Directory = c;
        try { Map.Trammel.Tiles.GetLandBlock(0, 0); throw new Exception("expected truncated UOP error"); }
        catch (InvalidDataException ex) { Assert(ex.Message.Contains("map1"), ex.Message); }
        Map.Reload();
        Sized(Path.Combine(c, "map1legacymul.uop"), 4);
        Files.Directory = c;
        ExpectFacetError(Map.Trammel, "map1");
        Map.Reload();

        string d = Path.Combine(root, "d");
        Directory.CreateDirectory(d);
        Mul(d, 0, 6144, 61);
        using (var stream = new FileStream(Path.Combine(d, "map0.mul"), FileMode.Append))
            stream.Write(new byte[196], 0, 196);
        using (var writer = new BinaryWriter(File.Create(Path.Combine(d, "staidx0.mul"))))
        {
            writer.Write(0); writer.Write(14); writer.Write(0);
            writer.Write(new byte[5]);
        }
        using (var writer = new BinaryWriter(File.Create(Path.Combine(d, "statics0.mul"))))
        {
            writer.Write((ushort)123); writer.Write((byte)0); writer.Write((byte)0);
            writer.Write((byte)0); writer.Write((ushort)0);
            writer.Write(new byte[3]);
        }
        Files.Directory = d;
        Assert(Map.Felucca.Width == 6144 && Map.Felucca.Tiles.GetLandBlock(0, 0)[0].Id == 61, "extra block keeps terrain and default width");
        var statics = Map.Felucca.Tiles.GetStaticTiles(0, 0);
        Assert(statics.Length == 1 && statics[0].Id == 123, "only complete static payload is read");
        Assert(Map.Felucca.Tiles.GetStaticTiles(0, 8).Length == 0, "partial index entry is not consumed");
        Map.Reload();
        Console.WriteLine("map regression passed");
    }
}
