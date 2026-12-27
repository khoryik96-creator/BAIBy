using System;
using System.Collections;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace BAIby.Character
{
    // The 2x motion art (art/cat-motion-hd, art/dog-motion-hd, format trimmed-parts-v1). Each 680 by 480 frame is cut
    // into tight parts packed onto a few pages of at most 2048 pixels; a grown cat's frame can be fifty parts across
    // three pages. On load every frame is put back together in memory and kept as its own texture, cropped to the drawing
    // (up to about 59 MiB for a grown cat and 11 MiB for a dog, against about 34 MiB for a 1x cat), and the pages
    // are let go. Putting frames together on the graphics card instead would need texture copies, which WebGL and many
    // Android phones can't do.
    //
    // The 2x drawings have a clean outlined edge under the belly, so they are not tidied like the 1x ones (SheetRepair).
    internal sealed class PackedFrames
    {
        public const int Scale = 2;
        public const int Width = 680;
        public const int Height = 480;
        public const string Format = "trimmed-parts-v1";
        private const int Floor = 54;
        // Clear pixels round each cropped frame, so smoothing at its edge blends into nothing.
        private const int Pad = 2;

        private struct Part
        {
            public Texture2D source;
            // The page decoded as ARGB32 (WebGL does), so each pixel's bytes are a, r, g, b.
            public bool argb;
            // In texture pixels from the bottom left.
            public int sx, sy, w, h, dx, dy;
        }

        private readonly List<Part>[] parts;
        private readonly Sprite[] sprites;
        private readonly List<UnityEngine.Object> assets = new List<UnityEngine.Object>();
        private bool disposed;

        private PackedFrames(int frameCount)
        {
            parts = new List<Part>[frameCount];
            sprites = new Sprite[frameCount];
        }

        // The standing and seated poses' drawn size, in 1x pixels (as CatWalk measures its 1x sheets).
        public float StandHeight { get; private set; }
        public float StandLength { get; private set; }
        public float SeatHeight { get; private set; }

        public bool Has(int index) => index >= 0 && index < sprites.Length && sprites[index] != null;

        // While loading, before the frames are unpacked: the maps listed parts for this frame.
        private bool HasParts(int index) => index >= 0 && index < parts.Length && parts[index] != null;

        // All of the frames from `first` up to `first + count` are there.
        public bool HasAll(int first, int count)
        {
            for (var i = first; i < first + count; i++)
                if (!Has(i))
                    return false;
            return true;
        }

        // A frame at 200 pixels per unit (the same size on screen as a 1x frame), pivoted on the floor line at the cell's
        // middle like a 1x frame; null when the set has no such frame.
        public Sprite Get(int index) => Has(index) ? sprites[index] : null;

        public void Dispose()
        {
            disposed = true;
            foreach (var asset in assets)
                if (asset != null)
                    UnityEngine.Object.Destroy(asset);
            assets.Clear();
            Array.Clear(sprites, 0, sprites.Length);
        }

        // Builds a set from its fetched pages and maps (bytes in the catalog's order), checking each against its hash.
        // `atlases` gives each logical atlas's first frame index and count; `stand`, `seat` are the poses to measure; `dye` is
        // a palette coat's, or null. Hands back null (and logs why) when anything does not add up, so the 1x sheets can be used
        // instead. A coroutine: it pauses after each page's check and each page's decoding, then every few frames.
        // `begun` gets the set before anything is in it: disposing of that stops the build and frees what it made so far (a
        // look that changed again meanwhile), and `done` is then not called.
        public static IEnumerator Build(PackedEntry entry, byte[][] pages, byte[][] maps, int frameCount,
            IReadOnlyDictionary<string, (int first, int count)> atlases, int stand, int seat, SideDye dye,
            Action<PackedFrames> begun, Action<PackedFrames> done)
        {
            var built = new PackedFrames(frameCount);
            begun(built);
            var cell = new Color32[Width * Height];
            bool Went(Action step)
            {
                try
                {
                    step();
                    return true;
                }
                catch (Exception error)
                {
                    Debug.LogWarning("The HD motion art for " + entry.id + " could not be used: " + error.Message);
                    built.Dispose();
                    done(null);
                    return false;
                }
            }

            if (!Went(() => CheckCount(entry, pages, maps)))
                yield break;
            for (var p = 0; p < entry.pages.Length; p++)
            {
                var page = p;
                if (!Went(() => Check(entry.pages[page], pages[page], maps[page])))
                    yield break;
                yield return null;
                if (built.disposed || !Went(() => built.Read(entry.pages[page], pages[page], maps[page], atlases)))
                    yield break;
                yield return null;
                if (built.disposed)
                    yield break;
            }

            if (!Went(() => built.Measure(stand, seat, cell)))
                yield break;
            for (var index = 0; index < frameCount; index++)
            {
                if (built.parts[index] == null)
                    continue;
                var frame = index;
                if (!Went(() => built.Unpack(frame, cell, dye)))
                    yield break;
                if (index % 6 != 5)
                    continue;
                yield return null;
                if (built.disposed)
                    yield break;
            }

            built.ReleasePages();
            if (built.StandHeight <= 0 || built.StandLength <= 0)
            {
                Debug.LogWarning("The HD motion art for " + entry.id + " has no standing pose to size it by.");
                built.Dispose();
                done(null);
                yield break;
            }

            done(built);
        }

        private readonly List<Texture2D> pageTextures = new List<Texture2D>();

        private static void CheckCount(PackedEntry entry, byte[][] pages, byte[][] maps)
        {
            if (entry.pages == null || entry.pages.Length == 0 || pages.Length != entry.pages.Length || maps.Length != entry.pages.Length)
                throw new InvalidOperationException("its pages are missing.");
        }

        private static void Check(PackedPage page, byte[] picture, byte[] map)
        {
            if (picture == null || map == null)
                throw new InvalidOperationException(page.file + " did not arrive.");
            if (!Matches(picture, page.sha256) || !Matches(map, page.mapSha256))
                throw new InvalidOperationException(page.file + " does not match its hash.");
        }

        // Decodes a checked page and adds its parts to the frames they belong to.
        private void Read(PackedPage page, byte[] picture, byte[] mapped, IReadOnlyDictionary<string, (int first, int count)> atlases)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false) { name = "HD motion " + page.file };
            assets.Add(texture);
            // Readable: the frames are put together from its pixels, then it goes (ReleasePages).
            if (!texture.LoadImage(picture, false))
                throw new InvalidOperationException(page.file + " is not a readable PNG.");
            var argb = texture.format == TextureFormat.ARGB32;
            if (!argb && texture.format != TextureFormat.RGBA32 || texture.width != page.width || texture.height != page.height)
                throw new InvalidOperationException(page.file + " is " + texture.width + " by " + texture.height + " " +
                    texture.format + ", not " + page.width + " by " + page.height + " RGBA32 or ARGB32.");
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            pageTextures.Add(texture);

            var map = JsonUtility.FromJson<PackedMap>(Encoding.UTF8.GetString(mapped));
            foreach (var rect in map?.frames ?? Array.Empty<PackedRect>())
            {
                if (rect.atlas == null || !atlases.TryGetValue(rect.atlas, out var atlas) || rect.frame < 0 || rect.frame >= atlas.count)
                    continue;
                if (rect.w <= 0 || rect.h <= 0 || rect.x < 0 || rect.y < 0 || rect.x + rect.w > texture.width ||
                    rect.y + rect.h > texture.height || rect.offsetX < 0 || rect.offsetY < 0 ||
                    rect.offsetX + rect.w > Width || rect.offsetY + rect.h > Height)
                    throw new InvalidOperationException("a part of " + rect.atlas + " frame " + rect.frame + " lies outside its page or cell.");
                var index = atlas.first + rect.frame;
                (parts[index] ?? (parts[index] = new List<Part>())).Add(new Part
                {
                    source = texture,
                    argb = argb,
                    sx = rect.x,
                    sy = texture.height - rect.y - rect.h,
                    w = rect.w,
                    h = rect.h,
                    dx = rect.offsetX,
                    dy = Height - rect.offsetY - rect.h,
                });
            }
        }

        // Puts a frame together in memory, top row first.
        private void Assemble(int index, Color32[] cell)
        {
            Array.Clear(cell, 0, cell.Length);
            foreach (var part in parts[index])
            {
                var data = part.source.GetPixelData<Color32>(0);
                var width = part.source.width;
                for (var row = 0; row < part.h; row++)
                {
                    // Texture rows run bottom up: the part's top row is its highest.
                    var from = (part.sy + part.h - 1 - row) * width + part.sx;
                    var to = (Height - 1 - (part.dy + part.h - 1 - row)) * Width + part.dx;
                    Unity.Collections.NativeArray<Color32>.Copy(data, from, cell, to, part.w);
                    if (part.argb)
                        for (var x = to; x < to + part.w; x++)
                        {
                            var c = cell[x];
                            cell[x] = new Color32(c.g, c.b, c.a, c.r);
                        }
                }
            }
        }

        // Puts a frame together, crops it to the drawing, dyes it if asked to and keeps it as a sprite.
        private void Unpack(int index, Color32[] cell, SideDye dye)
        {
            Assemble(index, cell);
            int left = Width, right = -1, top = Height, bottom = -1;
            for (var y = 0; y < Height; y++)
            {
                var row = y * Width;
                for (var x = 0; x < Width; x++)
                {
                    if (cell[row + x].a == 0)
                        continue;
                    if (x < left) left = x;
                    if (x > right) right = x;
                    if (y < top) top = y;
                    bottom = y;
                }
            }

            if (right < 0)
                left = right = top = bottom = 0;
            left = Mathf.Max(0, left - Pad);
            top = Mathf.Max(0, top - Pad);
            right = Mathf.Min(Width - 1, right + Pad);
            bottom = Mathf.Min(Height - 1, bottom + Pad);
            int w = right - left + 1, h = bottom - top + 1;
            var pixels = new Color32[w * h];
            // Texture rows run bottom up.
            for (var row = 0; row < h; row++)
                Array.Copy(cell, (bottom - row) * Width + left, pixels, row * w, w);
            CatWalk.Colour(pixels, dye);
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = "HD motion " + index,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            assets.Add(texture);
            texture.SetPixelData(pixels, 0);
            texture.Apply(false, true);
            // The cell's floor point (the middle, 54 pixels up), measured from the crop's bottom left.
            var pivot = new Vector2((Width / 2f - left) / w, (Floor - (Height - 1 - bottom)) / (float)h);
            var sprite = Sprite.Create(texture, new Rect(0, 0, w, h), pivot, CatWalk.PixelsPerUnit * Scale, 0,
                SpriteMeshType.FullRect);
            sprite.name = texture.name;
            assets.Add(sprite);
            sprites[index] = sprite;
        }

        // The pages are only needed while the frames are put together.
        private void ReleasePages()
        {
            foreach (var page in pageTextures)
            {
                assets.Remove(page);
                UnityEngine.Object.Destroy(page);
            }

            pageTextures.Clear();
            Array.Clear(parts, 0, parts.Length);
        }

        private void Measure(int stand, int seat, Color32[] cell)
        {
            if (HasParts(stand))
            {
                Assemble(stand, cell);
                var size = Bounds(cell);
                StandLength = size.x;
                StandHeight = size.y;
            }

            if (HasParts(seat))
            {
                Assemble(seat, cell);
                SeatHeight = Bounds(cell).y;
            }
        }

        // A frame's drawn width and height above the floor line, in 1x pixels (CatWalk.Bounds at 2x).
        private static Vector2 Bounds(Color32[] cell)
        {
            int top = -1, left = Width, right = -1, bottom = Height;
            for (var row = 0; row < Height; row++)
            {
                var y = Height - 1 - row;
                for (var x = 0; x < Width; x++)
                {
                    if (cell[row * Width + x].a < 102)
                        continue;
                    top = Mathf.Max(top, y);
                    bottom = Mathf.Min(bottom, y);
                    left = Mathf.Min(left, x);
                    right = Mathf.Max(right, x);
                }
            }

            return new Vector2(right < 0 ? 220 : (right - left) / (float)Scale,
                top < 0 ? 150 : (top - Mathf.Max(bottom, Floor - 4 * Scale)) / (float)Scale);
        }

        private static bool Matches(byte[] bytes, string sha256)
        {
            if (string.IsNullOrEmpty(sha256))
                return false;
            byte[] hash;
            using (var sha = new SHA256Managed())
                hash = sha.ComputeHash(bytes);
            var hex = new StringBuilder(hash.Length * 2);
            foreach (var b in hash)
                hex.Append(b.ToString("x2"));
            return string.Equals(hex.ToString(), sha256, StringComparison.OrdinalIgnoreCase);
        }

        [Serializable]
        public sealed class PackedCatalog
        {
            public int scale;
            public string format;
            public PackedEntry[] entries;
        }

        [Serializable]
        public sealed class PackedEntry
        {
            public string id;
            public string stage;
            public string fur;
            public PackedPage[] pages;
        }

        [Serializable]
        public sealed class PackedPage
        {
            public string file;
            public string sha256;
            public string map;
            public string mapSha256;
            public int width;
            public int height;
        }

        [Serializable]
        private sealed class PackedMap
        {
            public PackedRect[] frames;
        }

        [Serializable]
        private sealed class PackedRect
        {
            public string atlas;
            public int frame;
            public int x;
            public int y;
            public int w;
            public int h;
            public int offsetX;
            public int offsetY;
        }
    }
}
