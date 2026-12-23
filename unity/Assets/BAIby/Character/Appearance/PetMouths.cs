using System;
using System.Collections.Generic;
using System.Globalization;

namespace BAIby.Character
{
    // Mouths that match a drawn pet's feelings (Resources/BAIby/PetArt/Mouths.txt, docs/pet-art-spec.md). Every pose is
    // drawn smiling, which suits a happy or excited face but not a sad, grumpy, angry, scared, hurt, shy or sleepy one.
    // For those, the drawn mouth is covered with the muzzle fur around it, and a drawn mouth for the feeling (one per
    // species and feeling, Resources/BAIby/PetArt/MouthArt/{Species}_{Face}.bytes) is laid on just under the nose, in
    // the drawing's own outline colour.
    //
    // Each breed's awake pose lists its drawn mouth (tongue, lip corners and the line from the nose; image pixels from
    // the top-left) and its nose, which is never painted over. Every coat of a breed shares its drawing, so the boxes are
    // listed once per breed and pose (grown-out coats that were drawn a little elsewhere have their own); the fur is read
    // from the coat being shown.
    public static class PetMouths
    {
        public const string Path = "BAIby/PetArt/Mouths";
        public const string ArtFolder = "MouthArt/";

        // A mouth sticker is a square canvas with its top (where the line from the nose meets it) at this point.
        public const int StickerSize = 256;
        public const int StickerTopX = 128;
        public const int StickerTopY = 48;

        // How wide the sad mouth is drawn, against the smile it replaces: a frown is narrower than a grin.
        public const double Width = .72;

        // The faces that get a mouth of their own; the others keep the drawn smile.
        public static bool Shows(PetEyes.Face face) =>
            face == PetEyes.Face.Sad || face == PetEyes.Face.Grumpy || face == PetEyes.Face.Angry ||
            face == PetEyes.Face.Scared || face == PetEyes.Face.Hurt || face == PetEyes.Face.Shy ||
            face == PetEyes.Face.Sleepy;

        public static string StickerPath(string species, PetEyes.Face face) => ArtFolder + species + "_" + face;

        public readonly struct Spot
        {
            public Spot(int left, int top, int right, int bottom, int noseLeft, int noseTop, int noseRight, int noseBottom,
                int furX = -1, int furY = -1)
            {
                Left = left;
                Top = top;
                Right = right;
                Bottom = bottom;
                NoseLeft = noseLeft;
                NoseTop = noseTop;
                NoseRight = noseRight;
                NoseBottom = noseBottom;
                FurX = furX;
                FurY = furY;
            }

            // The drawn mouth, inclusive.
            public int Left { get; }
            public int Top { get; }
            public int Right { get; }
            public int Bottom { get; }
            // The nose, inclusive: left as drawn. A new mouth hangs from the middle of its bottom edge.
            public int NoseLeft { get; }
            public int NoseTop { get; }
            public int NoseRight { get; }
            public int NoseBottom { get; }
            // A spot on the muzzle's own fur, for a dark muzzle on a paler face (-1 none): the mouth is covered with
            // that fur, not the cheeks'.
            public int FurX { get; }
            public int FurY { get; }
        }

        // "Species/Breed/Pose x0 y0 x1 y1 nose=x0,y0,x1,y1 [fur=x,y]" per line; blank lines and # comments are skipped.
        public static Dictionary<string, Spot> Parse(string text)
        {
            var mouths = new Dictionary<string, Spot>(StringComparer.Ordinal);
            if (string.IsNullOrEmpty(text))
                return mouths;
            foreach (var raw in text.Split('\n'))
            {
                var line = raw.Trim();
                if (line.Length == 0 || line[0] == '#')
                    continue;
                var parts = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length < 6 || parts.Length > 7 || !parts[5].StartsWith("nose=", StringComparison.Ordinal) ||
                        (parts.Length == 7 && !parts[6].StartsWith("fur=", StringComparison.Ordinal)))
                    throw new FormatException("A mouth line is a key, four numbers, nose=x0,y0,x1,y1 and at most fur=x,y: " + line);
                var nose = parts[5].Substring(5).Split(',');
                if (nose.Length != 4)
                    throw new FormatException("A nose is nose=x0,y0,x1,y1: " + line);
                var fur = parts.Length == 7 ? parts[6].Substring(4).Split(',') : new[] { "0", "0" };
                if (fur.Length != 2)
                    throw new FormatException("A spot of muzzle fur is fur=x,y: " + line);
                var n = new int[10];
                for (var i = 0; i < 2; i++)
                    n[i + 8] = int.Parse(fur[i], NumberStyles.Integer, CultureInfo.InvariantCulture);
                for (var i = 0; i < 4; i++)
                {
                    n[i] = int.Parse(parts[i + 1], NumberStyles.Integer, CultureInfo.InvariantCulture);
                    n[i + 4] = int.Parse(nose[i], NumberStyles.Integer, CultureInfo.InvariantCulture);
                }

                if (Array.Exists(n, v => v < 0))
                    throw new FormatException("A mouth is in image pixels: " + line);
                if (n[2] <= n[0] || n[3] <= n[1] || n[6] <= n[4] || n[7] <= n[5])
                    throw new FormatException("A mouth or nose box is empty: " + line);
                if (n[3] <= n[7])
                    throw new FormatException("A mouth hangs below its nose: " + line);
                mouths[parts[0]] = parts.Length == 7 ? new Spot(n[0], n[1], n[2], n[3], n[4], n[5], n[6], n[7], n[8], n[9])
                    : new Spot(n[0], n[1], n[2], n[3], n[4], n[5], n[6], n[7]);
            }

            return mouths;
        }

        // How far past the drawn mouth the fur is laid (its soft edge and any shading round the lines), in pixels.
        private const int Margin = 3;
        // How far round the nose stays as drawn.
        private const double NoseMargin = 2.5;
        // How far past its box, in box radii, a drawn eye reaches (its outline and lashes).
        private const double EyeReach = 1.2;
        // How far out a ray looks for fur to fill a covered pixel from.
        private const int Look = 14;
        // How far a dark muzzle's fur runs from its named spot (the channels' differences together), and how much lighter
        // than it the cheeks are.
        private const int MuzzleRun = 110;
        private const int CheekLuma = 40;

        // The drawn mouth covered over with fur, worked out once per pose and laid on each face that has a mouth.
        public sealed class Cover
        {
            internal int Left, Top, Right, Bottom;
            // RGBA for each pixel of the box (row from the top), and which of them are covered.
            internal byte[] Fur;
            internal bool[] Covered;
            // How much of each covered pixel the fur replaces (softer at the edge).
            internal double[] Weight;
            // The drawing's outline colour round the mouth, for the new mouth's lines.
            internal byte InkR, InkG, InkB;
        }

        // Reads the fur round the drawn mouth and fills the mouth with it (blended across, so a mouth between two
        // colours of fur gets both), keeping the drawing's grain. Null when the mouth lies off the canvas.
        public static Cover Prepare(byte[] pixels, int width, int height, Spot spot, bool bottomUp,
            IReadOnlyList<PetEyes.Box> eyes = null)
        {
            if (pixels == null)
                throw new ArgumentNullException(nameof(pixels));
            if (pixels.Length != width * height * 4)
                throw new ArgumentException("The pixels must be width x height RGBA.", nameof(pixels));
            int left = spot.Left - Margin, top = spot.Top, right = spot.Right + Margin, bottom = spot.Bottom + Margin;
            if (left - Look < 0 || top - Look < 0 || right + Look >= width || bottom + Look >= height ||
                    spot.FurX >= width - 2 || spot.FurY >= height - 2)
                return null;
            int Index(int x, int y) => ((bottomUp ? height - 1 - y : y) * width + x) * 4;
            // The nose, as the oval its box holds (a little larger, for its soft edge): the fur and lines beside and
            // under it are covered like the rest of the mouth.
            double ncx = (spot.NoseLeft + spot.NoseRight) / 2.0, ncy = (spot.NoseTop + spot.NoseBottom) / 2.0;
            double nrx = (spot.NoseRight - spot.NoseLeft) / 2.0 + NoseMargin, nry = (spot.NoseBottom - spot.NoseTop) / 2.0 + NoseMargin;
            bool NoseOnly(int x, int y) => (x - ncx) * (x - ncx) / (nrx * nrx) + (y - ncy) * (y - ncy) / (nry * nry) <= 1;
            // The eyes, out to as far as a drawn eye reaches past its box, are kept as drawn too (a lip line can reach
            // in under an eye on a pet drawn three-quarters on).
            bool Eye(int x, int y)
            {
                if (eyes == null)
                    return false;
                foreach (var e in eyes)
                {
                    double ex = (e.Left + e.Right) / 2.0, ey = (e.Top + e.Bottom) / 2.0;
                    double erx = (e.Right - e.Left) / 2.0 * EyeReach + 2, ery = (e.Bottom - e.Top) / 2.0 * EyeReach + 2;
                    if ((x - ex) * (x - ex) / (erx * erx) + (y - ey) * (y - ey) / (ery * ery) <= 1)
                        return true;
                }

                return false;
            }

            bool Nose(int x, int y) => NoseOnly(x, y) || Eye(x, y);
            bool Inside(int x, int y) => x >= left && x <= right && y >= top && y <= bottom;
            double Luma(int i) => .299 * pixels[i] + .587 * pixels[i + 1] + .114 * pixels[i + 2];

            // The muzzle's fur: the lighter half of the ring just outside the box (lines, nose and tongue are darker).
            var ring = new List<double>();
            for (var y = top - 4; y <= bottom + 4; y++)
                for (var x = left - 4; x <= right + 4; x++)
                    if (!Inside(x, y) && !Nose(x, y) && pixels[Index(x, y) + 3] >= 128)
                        ring.Add(Luma(Index(x, y)));
            if (ring.Count == 0)
                return null;
            ring.Sort();
            var furLuma = ring[ring.Count * 3 / 4];

            // A dark muzzle's own colour, where the line names a spot on it.
            var muzzle = spot.FurX < 2 || spot.FurY < 2 ? null : new double[3];
            if (muzzle != null)
                for (var y = spot.FurY - 2; y <= spot.FurY + 2; y++)
                    for (var x = spot.FurX - 2; x <= spot.FurX + 2; x++)
                        for (var k = 0; k < 3; k++)
                            muzzle[k] += pixels[Index(x, y) + k] / 25.0;

            // Fur a pixel can be filled from: opaque, not the nose, and no darker than the fur less a margin (so the
            // mouth's own lines, the tongue and shadows are never copied in).
            bool Fur(int x, int y)
            {
                if (Inside(x, y) || Nose(x, y))
                    return false;
                var i = Index(x, y);
                if (pixels[i + 3] < 128)
                    return false;
                if (muzzle != null)
                    return Math.Abs(pixels[i] - muzzle[0]) + Math.Abs(pixels[i + 1] - muzzle[1]) +
                        Math.Abs(pixels[i + 2] - muzzle[2]) <= MuzzleRun;
                var l = Luma(i);
                var pink = pixels[i] - pixels[i + 1] > 40 && l < furLuma - 25;
                return !pink && l >= furLuma - Math.Max(30, furLuma * .3);
            }

            var cover = new Cover
            {
                Left = left,
                Top = top,
                Right = right,
                Bottom = bottom,
                Fur = new byte[(right - left + 1) * (bottom - top + 1) * 4],
                Covered = new bool[(right - left + 1) * (bottom - top + 1)],
            };

            // The outline colour: the darkest tenth of the drawn mouth's opaque pixels.
            var dark = new List<(double l, int i)>();
            for (var y = spot.Top; y <= spot.Bottom; y++)
                for (var x = spot.Left; x <= spot.Right; x++)
                    if (!Nose(x, y) && pixels[Index(x, y) + 3] >= 128)
                        dark.Add((Luma(Index(x, y)), Index(x, y)));
            dark.Sort((a, b) => a.l.CompareTo(b.l));
            int inkCount = Math.Max(1, dark.Count / 10), r = 0, g = 0, b = 0;
            for (var k = 0; k < inkCount; k++)
            {
                r += pixels[dark[k].i];
                g += pixels[dark[k].i + 1];
                b += pixels[dark[k].i + 2];
            }

            cover.InkR = (byte)(r / inkCount);
            cover.InkG = (byte)(g / inkCount);
            cover.InkB = (byte)(b / inkCount);

            // Each covered pixel starts from the fur its rays first meet in 16 directions (weighted toward the nearer),
            // then is smoothed as a membrane held by the fur all round (so no streaks run out from the mouth), and
            // gets the fine grain of one of those fur pixels (picked by position, so the cover is steady).
            int w = right - left + 1, h = bottom - top + 1;
            var cheek = muzzle == null ? null
                : Cheeks(left, top, w, h, .299 * muzzle[0] + .587 * muzzle[1] + .114 * muzzle[2] + CheekLuma,
                    (x, y) => Nose(x, y) || pixels[Index(x, y) + 3] < 128 ? 0 : Luma(Index(x, y)));
            var value = new double[w * h * 3];
            var pick = new int[w * h];
            for (var y = top; y <= bottom; y++)
                for (var x = left; x <= right; x++)
                {
                    var c = (y - top) * w + (x - left);
                    if (Nose(x, y) || pixels[Index(x, y) + 3] < 128 || (cheek != null && cheek[c]))
                        continue;
                    double sr = 0, sg = 0, sb = 0, sw = 0;
                    var hits = new List<int>(16);
                    for (var d = 0; d < 16; d++)
                    {
                        var angle = d * Math.PI / 8;
                        double dx = Math.Cos(angle), dy = Math.Sin(angle);
                        for (var step = 1; step <= Look + Math.Max(w, h); step++)
                        {
                            int px = x + (int)Math.Round(dx * step), py = y + (int)Math.Round(dy * step);
                            if (px < 0 || py < 0 || px >= width || py >= height)
                                break;
                            if (!Inside(px, py) && Fur(px, py))
                            {
                                var i = Index(px, py);
                                var weight = 1.0 / (step * step);
                                sr += pixels[i] * weight;
                                sg += pixels[i + 1] * weight;
                                sb += pixels[i + 2] * weight;
                                sw += weight;
                                hits.Add(i);
                                break;
                            }

                            if (!Inside(px, py) && (Math.Abs(px - Clamp(px, left, right)) > Look ||
                                    Math.Abs(py - Clamp(py, top, bottom)) > Look))
                                break;
                        }
                    }

                    if (sw <= 0)
                        continue;
                    value[c * 3] = sr / sw;
                    value[c * 3 + 1] = sg / sw;
                    value[c * 3 + 2] = sb / sw;
                    pick[c] = hits[(int)(Hash(x, y) % (uint)hits.Count)];
                    cover.Covered[c] = true;
                }

            // Only the drawn mouth itself is covered: pixels well off the fur that rings it (its lines, tongue and their
            // shading), and two pixels round them, softer the further out. Fur inside the box is kept as drawn, so the
            // cover has no edges of its own (a lip line reaching under an eye does not take a square of cheek with it).
            var soft = new double[w * h];
            for (var c = 0; c < w * h; c++)
            {
                if (!cover.Covered[c])
                    continue;
                var i = Index(left + c % w, top + c / w);
                var off = Math.Abs(pixels[i] - value[c * 3]) + Math.Abs(pixels[i + 1] - value[c * 3 + 1]) +
                    Math.Abs(pixels[i + 2] - value[c * 3 + 2]);
                if (off > 45)
                    soft[c] = 1;
            }

            for (var band = 1; band <= 2; band++)
            {
                var next = (double[])soft.Clone();
                for (var c = 0; c < w * h; c++)
                {
                    if (!cover.Covered[c] || soft[c] > 0)
                        continue;
                    int x = c % w, y = c / w;
                    if ((x > 0 && soft[c - 1] > 0) || (x < w - 1 && soft[c + 1] > 0) || (y > 0 && soft[c - w] > 0) ||
                            (y < h - 1 && soft[c + w] > 0))
                        next[c] = band == 1 ? .85 : .5;
                }

                soft = next;
            }

            for (var c = 0; c < w * h; c++)
                cover.Covered[c] = soft[c] > 0;
            cover.Weight = soft;

            // The membrane: each covered pixel becomes the mean of its four neighbours, covered ones as they settle and
            // the rest as drawn fur (over-relaxed, so it settles quickly).
            var dirs = new[] { (1, 0), (-1, 0), (0, 1), (0, -1) };
            for (var pass = 0; pass < 160; pass++)
                for (var y = top; y <= bottom; y++)
                    for (var x = left; x <= right; x++)
                    {
                        var c = (y - top) * w + (x - left);
                        if (!cover.Covered[c])
                            continue;
                        double mr = 0, mg = 0, mb = 0;
                        var n = 0;
                        foreach (var (dx, dy) in dirs)
                        {
                            int px = x + dx, py = y + dy;
                            if (Inside(px, py) && cover.Covered[(py - top) * w + (px - left)])
                            {
                                var e = (py - top) * w + (px - left);
                                mr += value[e * 3];
                                mg += value[e * 3 + 1];
                                mb += value[e * 3 + 2];
                            }
                            else if (Inside(px, py) ? !Nose(px, py) && pixels[Index(px, py) + 3] >= 128 : Fur(px, py))
                            {
                                var i = Index(px, py);
                                mr += pixels[i];
                                mg += pixels[i + 1];
                                mb += pixels[i + 2];
                            }
                            else
                                continue;
                            n++;
                        }

                        if (n == 0)
                            continue;
                        value[c * 3] += 1.8 * (mr / n - value[c * 3]);
                        value[c * 3 + 1] += 1.8 * (mg / n - value[c * 3 + 1]);
                        value[c * 3 + 2] += 1.8 * (mb / n - value[c * 3 + 2]);
                    }

            for (var c = 0; c < w * h; c++)
            {
                if (!cover.Covered[c])
                    continue;
                Grain(pixels, width, height, pick[c], out var gr, out var gg, out var gb);
                int x = left + c % w, y = top + c / w;
                cover.Fur[c * 4] = Byte(value[c * 3] + gr);
                cover.Fur[c * 4 + 1] = Byte(value[c * 3 + 1] + gg);
                cover.Fur[c * 4 + 2] = Byte(value[c * 3 + 2] + gb);
                cover.Fur[c * 4 + 3] = pixels[Index(x, y) + 3];
            }

            return cover;
        }

        // The cheeks that reach into the box beside a dark muzzle: what is lighter than the given brightness and joins fur as
        // light outside the box (the tongue, ringed by the muzzle, does not).
        private static bool[] Cheeks(int left, int top, int w, int h, double lighter, Func<int, int, double> luma)
        {
            var cheek = new bool[w * h];
            var next = new Queue<(int X, int Y)>();
            for (var y = -1; y <= h; y++)
                for (var x = -1; x <= w; x++)
                    if ((x < 0 || y < 0 || x == w || y == h) && luma(left + x, top + y) > lighter)
                        next.Enqueue((x, y));
            while (next.Count > 0)
            {
                var (x, y) = next.Dequeue();
                foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    int nx = x + dx, ny = y + dy;
                    if (nx < 0 || ny < 0 || nx >= w || ny >= h || cheek[ny * w + nx] || luma(left + nx, top + ny) <= lighter)
                        continue;
                    cheek[ny * w + nx] = true;
                    next.Enqueue((nx, ny));
                }
            }

            return cheek;
        }

        // Lays the cover over a face, then the feeling's mouth (RGBA, StickerSize square, rows in the same order as the
        // pixels) hanging from the nose, sized against the drawn mouth: sadWidth is how wide the species' sad mouth is
        // drawn on its canvas, so every feeling's mouth keeps the same size against the others.
        public static void Paint(byte[] pixels, int width, int height, Spot spot, Cover cover, byte[] sticker, int sadWidth,
            bool bottomUp)
        {
            if (pixels == null)
                throw new ArgumentNullException(nameof(pixels));
            if (pixels.Length != width * height * 4)
                throw new ArgumentException("The pixels must be width x height RGBA.", nameof(pixels));
            if (cover == null || sticker == null)
                return;
            if (sticker.Length != StickerSize * StickerSize * 4)
                throw new ArgumentException("A mouth is a " + StickerSize + " pixel square of RGBA.", nameof(sticker));
            int Index(int x, int y) => ((bottomUp ? height - 1 - y : y) * width + x) * 4;

            var w = cover.Right - cover.Left + 1;
            for (var y = cover.Top; y <= cover.Bottom; y++)
                for (var x = cover.Left; x <= cover.Right; x++)
                {
                    var c = (y - cover.Top) * w + (x - cover.Left);
                    if (!cover.Covered[c])
                        continue;
                    var i = Index(x, y);
                    var t = cover.Weight[c];
                    for (var k = 0; k < 3; k++)
                        pixels[i + k] = Byte(pixels[i + k] + (cover.Fur[c * 4 + k] - pixels[i + k]) * t);
                }

            // The sticker's own outline colour, to be swapped for the drawing's.
            StickerInk(sticker, out var inkR, out var inkG, out var inkB);
            var scale = Width * (spot.Right - spot.Left + 1) / Math.Max(1, sadWidth);
            var anchorX = (spot.NoseLeft + spot.NoseRight + 1) / 2.0;
            var anchorY = spot.NoseBottom + 1.0;
            var x0 = (int)Math.Floor(anchorX - StickerTopX * scale);
            var x1 = (int)Math.Ceiling(anchorX + (StickerSize - StickerTopX) * scale);
            var y0 = (int)Math.Floor(anchorY - StickerTopY * scale);
            var y1 = (int)Math.Ceiling(anchorY + (StickerSize - StickerTopY) * scale);
            for (var y = Math.Max(0, y0); y <= Math.Min(height - 1, y1); y++)
                for (var x = Math.Max(0, x0); x <= Math.Min(width - 1, x1); x++)
                {
                    var sx = (x + .5 - anchorX) / scale + StickerTopX - .5;
                    var sy = (y + .5 - anchorY) / scale + StickerTopY - .5;
                    if (!Sample(sticker, sx, sy, bottomUp, out var sr, out var sg, out var sb, out var sa) || sa <= 0)
                        continue;
                    // Near the sticker's outline colour: the drawing's outline instead (inside of the mouth kept).
                    var distance = Math.Abs(sr - inkR) + Math.Abs(sg - inkG) + Math.Abs(sb - inkB);
                    var swap = distance <= 60 ? 1 : distance >= 110 ? 0 : (110 - distance) / 50;
                    sr += (cover.InkR - inkR) * swap;
                    sg += (cover.InkG - inkG) * swap;
                    sb += (cover.InkB - inkB) * swap;
                    var i = Index(x, y);
                    var a = sa / 255;
                    pixels[i] = Byte(pixels[i] + (sr - pixels[i]) * a);
                    pixels[i + 1] = Byte(pixels[i + 1] + (sg - pixels[i + 1]) * a);
                    pixels[i + 2] = Byte(pixels[i + 2] + (sb - pixels[i + 2]) * a);
                }
        }

        // How wide a mouth sticker is drawn: its opaque columns, end to end (0 when it is empty).
        public static int InkWidth(byte[] sticker)
        {
            if (sticker == null || sticker.Length != StickerSize * StickerSize * 4)
                return 0;
            int first = -1, last = -1;
            for (var x = 0; x < StickerSize; x++)
                for (var y = 0; y < StickerSize; y++)
                    if (sticker[(y * StickerSize + x) * 4 + 3] >= 128)
                    {
                        if (first < 0)
                            first = x;
                        last = x;
                        break;
                    }

            return first < 0 ? 0 : last - first + 1;
        }

        // The sticker's outline colour: the darkest quarter of its solid pixels.
        private static void StickerInk(byte[] sticker, out double r, out double g, out double b)
        {
            var solid = new List<(double l, int i)>();
            for (var i = 0; i < sticker.Length; i += 4)
                if (sticker[i + 3] >= 200)
                    solid.Add((.299 * sticker[i] + .587 * sticker[i + 1] + .114 * sticker[i + 2], i));
            r = g = b = 0;
            if (solid.Count == 0)
                return;
            solid.Sort((p, q) => p.l.CompareTo(q.l));
            var n = Math.Max(1, solid.Count / 4);
            for (var k = 0; k < n; k++)
            {
                r += sticker[solid[k].i];
                g += sticker[solid[k].i + 1];
                b += sticker[solid[k].i + 2];
            }

            r /= n;
            g /= n;
            b /= n;
        }

        // Bilinear, with colour weighted by alpha; sx, sy are sticker pixels from the top-left.
        private static bool Sample(byte[] sticker, double sx, double sy, bool bottomUp, out double r, out double g,
            out double b, out double a)
        {
            r = g = b = a = 0;
            var ix = (int)Math.Floor(sx);
            var iy = (int)Math.Floor(sy);
            if (ix < -1 || iy < -1 || ix >= StickerSize || iy >= StickerSize)
                return false;
            double fx = sx - ix, fy = sy - iy;
            for (var j = 0; j < 2; j++)
                for (var k = 0; k < 2; k++)
                {
                    int x = ix + k, y = iy + j;
                    if (x < 0 || y < 0 || x >= StickerSize || y >= StickerSize)
                        continue;
                    var weight = (k == 0 ? 1 - fx : fx) * (j == 0 ? 1 - fy : fy);
                    var i = ((bottomUp ? StickerSize - 1 - y : y) * StickerSize + x) * 4;
                    var alpha = sticker[i + 3] * weight;
                    r += sticker[i] * alpha;
                    g += sticker[i + 1] * alpha;
                    b += sticker[i + 2] * alpha;
                    a += alpha;
                }

            if (a <= 0)
                return true;
            r /= a;
            g /= a;
            b /= a;
            return true;
        }

        // A fur pixel's fine grain: how far it sits from the mean of the 5x5 round it, kept small.
        private static void Grain(byte[] pixels, int width, int height, int index, out double r, out double g, out double b)
        {
            var pixel = index / 4;
            int px = pixel % width, py = pixel / width;
            double mr = 0, mg = 0, mb = 0;
            var n = 0;
            for (var dy = -2; dy <= 2; dy++)
                for (var dx = -2; dx <= 2; dx++)
                {
                    int x = px + dx, y = py + dy;
                    if (x < 0 || y < 0 || x >= width || y >= height)
                        continue;
                    var i = (y * width + x) * 4;
                    mr += pixels[i];
                    mg += pixels[i + 1];
                    mb += pixels[i + 2];
                    n++;
                }

            r = Math.Max(-10, Math.Min(10, pixels[index] - mr / n));
            g = Math.Max(-10, Math.Min(10, pixels[index + 1] - mg / n));
            b = Math.Max(-10, Math.Min(10, pixels[index + 2] - mb / n));
        }

        private static uint Hash(int x, int y)
        {
            unchecked
            {
                var h = (uint)(x * 73856093) ^ (uint)(y * 19349663);
                h ^= h >> 13;
                h *= 0x5bd1e995;
                return h ^ (h >> 15);
            }
        }

        private static int Clamp(int v, int lo, int hi) => v < lo ? lo : v > hi ? hi : v;

        private static byte Byte(double v) => (byte)(v < 0 ? 0 : v > 255 ? 255 : Math.Round(v));
    }
}
