using System;
using System.Collections.Generic;
using System.Globalization;

namespace BAIby.Character
{
    // Where a drawn pet's eyes are, so it can blink and make faces (Resources/BAIby/PetArt/Eyes.txt,
    // docs/pet-art-spec.md). Every coat of a breed shares its drawing, so the eyes are listed once per breed and awake
    // pose. Paint draws a face over each eye: closed (a lid in the fur colour and a soft downward curve where the lashes
    // meet), happy (the lid with an upward "^" curve, a smiling squint) or sleepy (the lid lowered halfway, so the lower
    // half of the eye still shows under a heavy lid line).
    public static class PetEyes
    {
        public const string Path = "BAIby/PetArt/Eyes";

        public enum Face { Closed, Happy, Sleepy }

        public readonly struct Box
        {
            public Box(int left, int top, int right, int bottom)
            {
                Left = left;
                Top = top;
                Right = right;
                Bottom = bottom;
            }

            // Image pixels from the top-left, inclusive.
            public int Left { get; }
            public int Top { get; }
            public int Right { get; }
            public int Bottom { get; }
        }

        public static string Key(string species, string breed, string pose) => species + "/" + breed + "/" + pose;

        // "Species/Breed/Pose x0 y0 x1 y1 x0 y0 x1 y1" per line; blank lines and # comments are skipped.
        public static Dictionary<string, Box[]> Parse(string text)
        {
            var eyes = new Dictionary<string, Box[]>(StringComparer.Ordinal);
            if (string.IsNullOrEmpty(text))
                return eyes;
            foreach (var raw in text.Split('\n'))
            {
                var line = raw.Trim();
                if (line.Length == 0 || line[0] == '#')
                    continue;
                var parts = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length != 9)
                    throw new FormatException("An eye line needs a key and eight numbers: " + line);
                var n = new int[8];
                for (var i = 0; i < 8; i++)
                    n[i] = int.Parse(parts[i + 1], NumberStyles.Integer, CultureInfo.InvariantCulture);
                var left = new Box(n[0], n[1], n[2], n[3]);
                var right = new Box(n[4], n[5], n[6], n[7]);
                if (left.Right <= left.Left || left.Bottom <= left.Top || right.Right <= right.Left || right.Bottom <= right.Top)
                    throw new FormatException("An eye box is empty: " + line);
                eyes[parts[0]] = new[] { left, right };
            }

            return eyes;
        }

        // Paints both eyes closed on an RGBA pose. Rows run from the top when bottomUp is false (PNG order) or from the
        // bottom (Unity's texture order); the boxes are always from the top-left.
        public static void Close(byte[] pixels, int width, int height, IReadOnlyList<Box> eyes, bool bottomUp) =>
            Paint(pixels, width, height, eyes, bottomUp, Face.Closed);

        // Paints a face over both eyes (see the class comment).
        public static void Paint(byte[] pixels, int width, int height, IReadOnlyList<Box> eyes, bool bottomUp, Face face)
        {
            if (pixels == null)
                throw new ArgumentNullException(nameof(pixels));
            if (pixels.Length != width * height * 4)
                throw new ArgumentException("The pixels must be width x height RGBA.", nameof(pixels));
            if (eyes == null)
                return;
            foreach (var eye in eyes)
                PaintOne(pixels, width, height, eye, bottomUp, face);
        }

        private static void PaintOne(byte[] pixels, int width, int height, Box eye, bool bottomUp, Face face)
        {
            // A little bigger than the eye, so its outline is covered too.
            double cx = (eye.Left + eye.Right) / 2.0, cy = (eye.Top + eye.Bottom) / 2.0;
            double rx = (eye.Right - eye.Left) / 2.0 * 1.32 + 1, ry = (eye.Bottom - eye.Top) / 2.0 * 1.3 + 1;
            if (!LidColour(pixels, width, height, cx, cy, rx, ry, bottomUp, out var lid))
                return;

            int x0 = Math.Max(0, (int)Math.Floor(cx - rx - 2)), x1 = Math.Min(width - 1, (int)Math.Ceiling(cx + rx + 2));
            int y0 = Math.Max(0, (int)Math.Floor(cy - ry - 2)), y1 = Math.Min(height - 1, (int)Math.Ceiling(cy + ry + 2));
            // A sleepy lid comes down to just above the middle of the eye, arching a little; below it the eye shows.
            double LidLine(double tc) => cy + ry * .2 - ry * .1 * (1 - tc * tc);
            for (var y = y0; y <= y1; y++)
                for (var x = x0; x <= x1; x++)
                {
                    double dx = (x - cx) / rx, dy = (y - cy) / ry;
                    double d = Math.Sqrt(dx * dx + dy * dy);
                    if (d >= 1)
                        continue;
                    var i = Index(x, y, width, height, bottomUp);
                    if (pixels[i + 3] < 128)
                        continue;
                    // Soft edge, and a touch of shade toward the lower lid.
                    double cover = d < .82 ? 1 : (1 - d) / .18;
                    if (face == Face.Sleepy)
                    {
                        // Only above the lid line (with a pixel of softening), and in the eye's own width.
                        double tc = Math.Max(-1, Math.Min(1, (x - cx) / (rx * .86)));
                        cover *= Math.Max(0, Math.Min(1, LidLine(tc) - y + .5));
                    }

                    if (cover <= 0)
                        continue;
                    double shade = 1 - .07 * Math.Max(0, dy);
                    for (var c = 0; c < 3; c++)
                        pixels[i + c] = Mix(pixels[i + c], lid[c] * shade, cover);
                }

            // The line: a gentle downward curve for a closed eye, an upward "^" for a happy one, and the heavy lid's edge
            // for a sleepy one.
            double half = rx * (face == Face.Sleepy ? .86 : .72), thick = Math.Max(1.6, rx * (face == Face.Closed ? .16 : .19));
            for (var y = y0; y <= y1; y++)
                for (var x = x0; x <= x1; x++)
                {
                    double t = (x - cx) / half;
                    if (t < -1.15 || t > 1.15)
                        continue;
                    double tc = Math.Max(-1, Math.Min(1, t));
                    double curveY = face == Face.Happy ? cy + ry * .3 - ry * .5 * (1 - tc * tc)
                        : face == Face.Sleepy ? LidLine(tc)
                        : cy + ry * .08 + ry * .28 * (1 - tc * tc);
                    double px = cx + tc * half;
                    double dist = Math.Sqrt((x - px) * (x - px) + (y - curveY) * (y - curveY));
                    double ink = Math.Max(0, Math.Min(1, thick / 2 + .6 - dist));
                    // The line thins toward its ends.
                    ink *= 1 - .35 * tc * tc;
                    if (ink <= 0)
                        continue;
                    var i = Index(x, y, width, height, bottomUp);
                    if (pixels[i + 3] < 128)
                        continue;
                    pixels[i] = Mix(pixels[i], 62, ink);
                    pixels[i + 1] = Mix(pixels[i + 1], 38, ink);
                    pixels[i + 2] = Mix(pixels[i + 2], 30, ink);
                }
        }

        // The fur around the top and sides of the eye: the brighter middle of the samples, so the outline is left out.
        private static bool LidColour(byte[] pixels, int width, int height, double cx, double cy, double rx, double ry,
            bool bottomUp, out double[] lid)
        {
            var samples = new List<(double L, byte R, byte G, byte B)>();
            for (var radius = 1.06; radius <= 1.3; radius += .08)
                for (var a = 165; a <= 375; a += 5)
                {
                    double angle = a * Math.PI / 180;
                    int x = (int)Math.Round(cx + Math.Cos(angle) * rx * radius);
                    int y = (int)Math.Round(cy + Math.Sin(angle) * ry * radius);
                    if (x < 0 || y < 0 || x >= width || y >= height)
                        continue;
                    var i = Index(x, y, width, height, bottomUp);
                    if (pixels[i + 3] < 200)
                        continue;
                    byte r = pixels[i], g = pixels[i + 1], b = pixels[i + 2];
                    samples.Add((.299 * r + .587 * g + .114 * b, r, g, b));
                }

            lid = null;
            if (samples.Count < 6)
                return false;
            samples.Sort((p, q) => p.L.CompareTo(q.L));
            int from = samples.Count / 2, to = Math.Max(from + 1, samples.Count * 17 / 20);
            double sr = 0, sg = 0, sb = 0;
            for (var k = from; k < to; k++)
            {
                sr += samples[k].R;
                sg += samples[k].G;
                sb += samples[k].B;
            }

            var count = to - from;
            lid = new[] { sr / count, sg / count, sb / count };
            return true;
        }

        private static int Index(int x, int y, int width, int height, bool bottomUp) =>
            ((bottomUp ? height - 1 - y : y) * width + x) * 4;

        private static byte Mix(byte from, double to, double amount) =>
            (byte)Math.Max(0, Math.Min(255, Math.Round(from + (to - from) * amount)));
    }
}
