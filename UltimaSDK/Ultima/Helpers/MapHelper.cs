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

using System.IO;

namespace Ultima.Helpers
{
    public sealed class MapHelper
    {
        private const int MapHeight = 4096;
        private const int LandBlockBytes = 196;
        private const int StaticIndexEntryBytes = 12;

        /// <summary>
        /// Width of a 4096 high map given the size of its map and static index files; null when the sizes
        /// match no known width. A size of 0 means the file is unavailable (a .uop map has no usable size).
        /// </summary>
        public static int? DetectMapWidth(long mapSize, long staticIndexSize)
        {
            foreach (int width in new[] { 6144, 7168 })
            {
                long blocks = (long)(width >> 3) * (MapHeight >> 3);
                if (mapSize > 0 ? mapSize == blocks * LandBlockBytes : staticIndexSize == blocks * StaticIndexEntryBytes)
                {
                    return width;
                }
            }

            return null;
        }

        /// <summary>
        /// Uses map1/statics1 for Trammel only when they exist and their size gives a known width;
        /// otherwise Trammel keeps sharing map0/statics0 with Felucca.
        /// </summary>
        public static void CheckForNewMapSize()
        {
            string map = Files.GetFilePath("map1.mul");
            string uop = Files.GetFilePath("map1legacymul.uop");
            string index = Files.GetFilePath("staidx1.mul");
            if ((map == null && uop == null) || index == null || Files.GetFilePath("statics1.mul") == null)
            {
                return;
            }

            long mapSize = map != null ? new FileInfo(map).Length : 0;
            int? width = DetectMapWidth(mapSize, new FileInfo(index).Length);
            if (width.HasValue)
            {
                Map.Trammel = new Map(1, 1, width.Value, MapHeight);
            }
        }
    }
}