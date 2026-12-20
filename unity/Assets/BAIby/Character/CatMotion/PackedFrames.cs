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
    // three pages. The pages stay on the graphics card, and a frame is put together there when it is shown: the parts are
    // copied onto a cleared frame texture (Graphics.CopyTexture), one of a few kept for the frames shown last, so the
    // walk's next step costs a few copies and no new memory. The pages of one set fit in 48 MiB for a cat and 16 MiB for
    // a dog (docs/art-brief-motion-hd.md).
    //
    // The cut-out took the same scoop out of the walk drawings' bellies as at 1x, so those frames are put together once
    // on load, mended (SheetRepair at scale 2), and what changed is kept as one more small part laid over the rest.
    internal sealed class PackedFrames
    {
        public const int Scale = 2;
        public const int Width = 680;
        public const int Height = 480;
        public const string Format = "trimmed-parts-v1";
        private const int Floor = 54;
        private const int Slots = 3;

        private struct Part
        {
            public Texture2D source;
            // In texture pixels from the bottom left, as CopyTexture counts.
            public int sx, sy, w, h, dx, dy;
        }

        private readonly List<Part>[] parts;
        private readonly List<UnityEngine.Object> assets = new List<UnityEngine.Object>();
        private readonly Texture2D[] slotTextures = new Texture2D[Slots];
        private readonly Sprite[] slotSprites = new Sprite[Slots];
        private readonly int[] slotFrames = new int[Slots];
        private readonly int[] slotUsed = new int[Slots];
        private Texture2D blank;
        private int clock;

        private PackedFrames(int frameCount)
        {
            parts = new List<Part>[frameCount];
            for (var i = 0; i < Slots; i++)
                slotFrames[i] = -1;
        }

        // The standing and seated poses' drawn size, in 1x pixels (as CatWalk measures its 1x sheets).
        public float StandHeight { get; private set; }
        public float StandLength { get; private set; }
        public float SeatHeight { get; private set; }

        // This device can copy between textures on the graphics card (WebGL 2, OpenGL ES 3, Metal, Vulkan all can).
        public static bool Supported => (SystemInfo.copyTextureSupport & UnityEngine.Rendering.CopyTextureSupport.Basic) != 0;

        public bool Has(int index) => index >= 0 && index < parts.Length && parts[index] != null;

        // All of the frames from `first` up to `first + count` are there.
        public bool HasAll(int first, int count)
        {
            for (var i = first; i < first + count; i++)
                if (!Has(i))
                    return false;
            return true;
        }

        // A frame put together on one of the frame textures, at 200 pixels per unit (the same size as a 1x frame), pivoted
        // on the floor line; null when the set has no such frame. The sprite stays this frame until a few other frames
        // have been asked for, which is all a renderer that asks for its frame every update needs.
        public Sprite Get(int index)
        {
            if (!Has(index))
                return null;
            var slot = 0;
            for (var i = 0; i < Slots; i++)
            {
                if (slotFrames[i] == index)
                {
                    slotUsed[i] = ++clock;
                    return slotSprites[i];
                }

                if (slotUsed[i] < slotUsed[slot])
                    slot = i;
            }

            var target = slotTextures[slot];
            Graphics.CopyTexture(blank, target);
            foreach (var part in parts[index])
                Graphics.CopyTexture(part.source, 0, 0, part.sx, part.sy, part.w, part.h, target, 0, 0, part.dx, part.dy);
            slotFrames[slot] = index;
            slotUsed[slot] = ++clock;
            return slotSprites[slot];
        }

        public void Dispose()
        {
            foreach (var asset in assets)
                if (asset != null)
                    UnityEngine.Object.Destroy(asset);
            assets.Clear();
        }

        // Builds a set from its fetched pages and maps (bytes in the catalog's order), checking each against its hash.
        // `atlases` gives each logical atlas's first frame index and count; `mend` lists the frame indices to mend and
        // `stand`, `seat` the poses to measure. Hands back null (and logs why) when anything does not add up, so the 1x
        // sheets can be used instead. A coroutine: it pauses between frames while mending.
        public static IEnumerator Build(PackedEntry entry, byte[][] pages, byte[][] maps, int frameCount,
            IReadOnlyDictionary<string, (int first, int count)> atlases, int[] mend, int stand, int seat,
            Action<PackedFrames> done)
        {
            PackedFrames built = null;
            try
            {
                built = new PackedFrames(frameCount);
                built.Read(entry, pages, maps, atlases);
                // Measured before mending: a mend's part is not kept in memory, and the belly does not change the size.
                built.Measure(stand, seat, new Color32[Width * Height]);
            }
            catch (Exception error)
            {
                Debug.LogWarning("The HD motion art for " + entry.id + " could not be used: " + error.Message);
                built?.Dispose();
                done(null);
                yield break;
            }

            var cell = new Color32[Width * Height];
            var before = new Color32[Width * Height];
            for (var k = 0; k < mend.Length; k++)
            {
                try
                {
                    built.Mend(mend[k], cell, before);
                }
                catch (Exception error)
                {
                    Debug.LogWarning("An HD frame for " + entry.id + " could not be mended: " + error.Message);
                }

                if (k % 4 == 3)
                    yield return null;
            }

            try
            {
                built.Finish();
                done(built);
            }
            catch (Exception error)
            {
                Debug.LogWarning("The HD motion art for " + entry.id + " could not be finished: " + error.Message);
                built.Dispose();
                done(null);
            }
        }

        private readonly List<Texture2D> pageTextures = new List<Texture2D>();

        private void Read(PackedEntry entry, byte[][] pages, byte[][] maps, IReadOnlyDictionary<string, (int first, int count)> atlases)
        {
            if (entry.pages == null || entry.pages.Length == 0 || pages.Length != entry.pages.Length || maps.Length != entry.pages.Length)
                throw new InvalidOperationException("its pages are missing.");
            for (var p = 0; p < entry.pages.Length; p++)
            {
                var page = entry.pages[p];
                if (pages[p] == null || maps[p] == null)
                    throw new InvalidOperationException(page.file + " did not arrive.");
                if (!Matches(pages[p], page.sha256) || !Matches(maps[p], page.mapSha256))
                    throw new InvalidOperationException(page.file + " does not match its hash.");
                var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false) { name = "HD motion " + page.file };
                assets.Add(texture);
                // Readable for now: the walk frames are mended from it, then Finish lets the copy in memory go.
                if (!texture.LoadImage(pages[p], false))
                    throw new InvalidOperationException(page.file + " is not a readable PNG.");
                if (texture.format != TextureFormat.RGBA32 || texture.width != page.width || texture.height != page.height)
                    throw new InvalidOperationException(page.file + " is " + texture.width + " by " + texture.height + " " +
                        texture.format + ", not " + page.width + " by " + page.height + " RGBA32.");
                texture.wrapMode = TextureWrapMode.Clamp;
                texture.filterMode = FilterMode.Bilinear;
                pageTextures.Add(texture);

                var map = JsonUtility.FromJson<PackedMap>(Encoding.UTF8.GetString(maps[p]));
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
                        sx = rect.x,
                        sy = texture.height - rect.y - rect.h,
                        w = rect.w,
                        h = rect.h,
                        dx = rect.offsetX,
                        dy = Height - rect.offsetY - rect.h,
                    });
                }
            }
        }

        // Puts a frame together in memory, top row first (as SheetRepair reads a cell), from the pages while they are
        // still readable (before Finish, and before the frame has a mend's part).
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
                }
            }
        }

        private void Mend(int index, Color32[] cell, Color32[] before)
        {
            if (!Has(index))
                return;
            Assemble(index, cell);
            Array.Copy(cell, before, cell.Length);
            if (!SheetRepair.MendCell(cell, Width, Height, Scale))
                return;
            int left = Width, right = -1, top = Height, bottom = -1;
            for (var y = 0; y < Height; y++)
            {
                for (var x = 0; x < Width; x++)
                {
                    var a = cell[y * Width + x];
                    var b = before[y * Width + x];
                    if (a.r == b.r && a.g == b.g && a.b == b.b && a.a == b.a)
                        continue;
                    left = Mathf.Min(left, x);
                    right = Mathf.Max(right, x);
                    top = Mathf.Min(top, y);
                    bottom = Mathf.Max(bottom, y);
                }
            }

            if (right < 0)
                return;
            int w = right - left + 1, h = bottom - top + 1;
            var patch = new Color32[w * h];
            for (var row = 0; row < h; row++)
                Array.Copy(cell, (bottom - row) * Width + left, patch, row * w, w);
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = "HD motion mend " + index };
            assets.Add(texture);
            texture.SetPixelData(patch, 0);
            texture.Apply(false, true);
            // Laid over the frame's other parts, so it goes last.
            parts[index].Add(new Part { source = texture, sx = 0, sy = 0, w = w, h = h, dx = left, dy = Height - 1 - bottom });
        }

        private void Measure(int stand, int seat, Color32[] cell)
        {
            if (Has(stand))
            {
                Assemble(stand, cell);
                var size = Bounds(cell);
                StandLength = size.x;
                StandHeight = size.y;
            }

            if (Has(seat))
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

        // The memory copies of the pages go (they live on the graphics card from here), and the frame textures are made.
        private void Finish()
        {
            foreach (var page in pageTextures)
                page.Apply(false, true);

            pageTextures.Clear();
            blank = NewFrameTexture("HD motion blank");
            blank.SetPixelData(new Color32[Width * Height], 0);
            blank.Apply(false, true);
            for (var i = 0; i < Slots; i++)
            {
                var texture = NewFrameTexture("HD motion frame " + i);
                texture.SetPixelData(new Color32[Width * Height], 0);
                texture.Apply(false, true);
                slotTextures[i] = texture;
                var sprite = Sprite.Create(texture, new Rect(0, 0, Width, Height), new Vector2(.5f, Floor / (float)Height),
                    CatWalk.PixelsPerUnit * Scale, 0, SpriteMeshType.FullRect);
                sprite.name = texture.name;
                assets.Add(sprite);
                slotSprites[i] = sprite;
            }
        }

        private Texture2D NewFrameTexture(string name)
        {
            var texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false)
            {
                name = name,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            assets.Add(texture);
            return texture;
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
