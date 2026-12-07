// /***************************************************************************
//  *
//  * $Author: Turley
//  *
//  * "THE BEER-WARE LICENSE"
//  * As long as you retain this notice you can do whatever you want with
//  * this stuff. If we meet some day, and you think this stuff is worth it,
//  * you can buy me a beer in return.
//  *
//  ***************************************************************************/

using System;
using System.IO;

namespace Ultima.Helpers
{
    public sealed class MapHelper
    {
        private const int MapHeight = 4096;
        private const int LandBlockBytes = 196;
        private const int StaticIndexEntryBytes = 12;

        public static int? DetectMapWidth(long mapSize, long staticIndexSize)
        {
            return DetectMapWidth(mapSize, staticIndexSize, MapHeight);
        }

        private static int? DetectMapWidth(long mapSize, long staticIndexSize, int height)
        {
            if (height <= 0 || height % 8 != 0 || mapSize < 0 || staticIndexSize <= 0 || staticIndexSize % StaticIndexEntryBytes != 0)
                return null;

            long blocks = staticIndexSize / StaticIndexEntryBytes;
            if (mapSize > 0 && (mapSize % LandBlockBytes != 0 || mapSize / LandBlockBytes != blocks))
                return null;
            if (blocks % (height / 8) != 0 || blocks / (height / 8) > int.MaxValue / 8)
                return null;
            return (int)(blocks / (height / 8)) * 8;
        }

        private static Map ReadFacet(int index, int defaultWidth, int height, out bool absent)
        {
            string map = Files.GetFilePath($"map{index}.mul");
            bool uop = false;
            if (map == null)
            {
                map = Files.GetFilePath($"map{index}legacymul.uop");
                uop = map != null;
            }

            absent = map == null;
            if (absent)
                return null;

            try
            {
                long mapSize = new FileInfo(map).Length;
                if (mapSize == 0)
                {
                    absent = true;
                    return null;
                }

                string indexPath = Files.GetFilePath($"staidx{index}.mul");
                string statics = Files.GetFilePath($"statics{index}.mul");
                if (indexPath == null || statics == null)
                    return InvalidFacet(index, defaultWidth, height, "static index or static file is missing");
                if (uop)
                {
                    using (var stream = new FileStream(map, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    using (var reader = new BinaryReader(stream))
                    {
                        if (stream.Length < 28 || reader.ReadUInt32() != 0x50594D)
                            return InvalidFacet(index, defaultWidth, height, "UOP header is malformed");
                    }
                }

                int? width = DetectMapWidth(uop ? 0 : mapSize, new FileInfo(indexPath).Length, height);
                return width.HasValue ? new Map(index, index, width.Value, height)
                    : InvalidFacet(index, defaultWidth, height, "map and static index dimensions are malformed or inconsistent");
            }
            catch (IOException ex)
            {
                return InvalidFacet(index, defaultWidth, height, ex.Message);
            }
            catch (UnauthorizedAccessException ex)
            {
                return InvalidFacet(index, defaultWidth, height, ex.Message);
            }
        }

        private static Map InvalidFacet(int index, int width, int height, string message)
        {
            return new Map(index, index, width, height) { LoadError = $"map{index}: {message}" };
        }

        private static void UpdateFacet(Map map, int index, int defaultWidth)
        {
            map.ReleaseResources();
            Map detected = ReadFacet(index, defaultWidth, map.Height, out _);
            map.Width = detected?.Width ?? defaultWidth;
            map.LoadError = detected?.LoadError;
        }

        public static void CheckForNewMapSize()
        {
            Map.Felucca.ReleaseResources();
            Map.Trammel.ReleaseResources();
            Map felucca = ReadFacet(0, 6144, MapHeight, out _) ?? InvalidFacet(0, 6144, MapHeight, "map file is missing or empty");
            Map trammel = ReadFacet(1, 6144, MapHeight, out bool missing1);
            if (missing1)
            {
                trammel = felucca.LoadError == null
                    ? new Map(0, 1, felucca.Width, felucca.Height)
                    : InvalidFacet(1, 6144, MapHeight, "map1 is missing or empty and map0 is unavailable");
            }
            Map.Felucca = felucca;
            Map.Trammel = trammel;
            UpdateFacet(Map.Ilshenar, 2, 2304);
            UpdateFacet(Map.Malas, 3, 2560);
            UpdateFacet(Map.Tokuno, 4, 1448);
            UpdateFacet(Map.TerMur, 5, 1280);
        }
    }
}
