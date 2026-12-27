using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace BAIby.Character
{
    // Where the top of the head is in each side-view frame, for the crown. The file is made from the motion art by
    // tools/pets/crown_spots.py, which describes it.
    internal static class CrownSpots
    {
        private static Dictionary<string, byte[]> looks;

        // In the frame's own units, from its middle on the floor (CatWalk's pivot); null when the frame has no clear top of the
        // head, or the look is not listed.
        public static Vector2? Of(CatWalk.Entry entry, int frame)
        {
            looks ??= Read();
            if (entry == null || frame < 0 || !looks.TryGetValue(
                (entry.dog ? "dog|" : "cat|") + entry.id + "|" + entry.stage + "|" + entry.fur, out var spots) || frame * 2 + 1 >= spots.Length)
                return null;
            int x = spots[frame * 2] * 2, y = spots[frame * 2 + 1];
            if (x == 0 && y == 0)
                return null;
            return new Vector2(x - CatWalk.Cell / 2f, CatWalk.CellHeight - CatWalk.FloorLine - y) / CatWalk.PixelsPerUnit;
        }

        private static Dictionary<string, byte[]> Read()
        {
            var read = new Dictionary<string, byte[]>();
            var asset = Resources.Load<TextAsset>("BAIby/CatMotion/CrownSpots");
            if (asset == null)
                return read;
            var data = asset.bytes;
            for (var at = 0; at < data.Length;)
            {
                int end = at + 1 + data[at];
                if (end >= data.Length || end + 1 + data[end] * 2 > data.Length)
                    break;
                var spots = new byte[data[end] * 2];
                System.Array.Copy(data, end + 1, spots, 0, spots.Length);
                read[Encoding.ASCII.GetString(data, at + 1, end - at - 1)] = spots;
                at = end + 1 + spots.Length;
            }

            Resources.UnloadAsset(asset);
            return read;
        }
    }
}
