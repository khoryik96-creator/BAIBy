using System;
using System.Collections.Generic;
using System.Globalization;

namespace BAIby.Character
{
    // Where a drawn pet's eyes are, so it can blink and make faces (Resources/BAIby/PetArt/Eyes.txt,
    // docs/pet-art-spec.md). Every coat of a breed shares its drawing, so the eyes are listed once per breed and awake
    // pose; a box is the eye's middle (iris and catchlights), and the whole eye with its outline is found from it.
    //
    // A lid is painted by filling the eye with the fur around it (blended across, so an eye between orange and white
    // fur gets both), then drawing the lash line in the drawing's own outline colour and weight:
    // - Closed: a gentle downward curve (a blink).
    // - Happy: an upward "^" (a smiling squint).
    // - Sleepy: the lid lowered past halfway, the lower eye still showing.
    // - Sad: lids drooping toward the outer corners, and brows raised in the middle.
    // - Grumpy: lids slanting down toward the nose, and brows drawn down into a frown.
    // - Excited: eyes wide open with a big sparkle in each.
    // - Shy: lids lowered as it looks down.
    // - Hurt: eyes squeezed shut (">  <"), brows raised in the middle.
    // - Angry: lids slanting hard toward the nose, brows drawn steeply down.
    // - Scared: eyes wide and white with tiny pupils, brows raised.
    // Blush, tears, sweat and the like are drawn stickers laid over the face (PetFeelings), not painted here.
    public static class PetEyes
    {
        public const string Path = "BAIby/PetArt/Eyes";

        public enum Face { Closed, Happy, Sleepy, Sad, Grumpy, Excited, Shy, Hurt, Angry, Scared }

        // How far out, in eye-box radii, an eye's outline and lid can reach (and so what a face may change).
        public const double Reach = 2.2;

        public readonly struct Box
        {
            public Box(int left, int top, int right, int bottom, double most = 0)
            {
                Left = left;
                Top = top;
                Right = right;
                Bottom = bottom;
                Most = most;
            }

            // Image pixels from the top-left, inclusive.
            public int Left { get; }
            public int Top { get; }
            public int Right { get; }
            public int Bottom { get; }
            // How far out, in box radii, the eye may reach (0: as far as it is found to). For a breed whose eyes sit in
            // a dark patch of fur (a panda hamster), so the patch is not taken for more eye.
            public double Most { get; }
        }

        public static string Key(string species, string breed, string pose) => species + "/" + breed + "/" + pose;

        // "Species/Breed/Pose x0 y0 x1 y1 x0 y0 x1 y1 [most=R]" per line; blank lines and # comments are skipped.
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
                double most = 0;
                if (parts.Length == 10 && parts[9].StartsWith("most=", StringComparison.Ordinal))
                {
                    most = double.Parse(parts[9].Substring(5), NumberStyles.Float, CultureInfo.InvariantCulture);
                    if (most < MinEdge || most > MaxEdge)
                        throw new FormatException("An eye's most reach is between " + MinEdge + " and " + MaxEdge + ": " + line);
                }
                else if (parts.Length != 9)
                    throw new FormatException("An eye line needs a key and eight numbers: " + line);
                var n = new int[8];
                for (var i = 0; i < 8; i++)
                    n[i] = int.Parse(parts[i + 1], NumberStyles.Integer, CultureInfo.InvariantCulture);
                var left = new Box(n[0], n[1], n[2], n[3], most);
                var right = new Box(n[4], n[5], n[6], n[7], most);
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

        // Paints a face over both eyes (see the class comment). The first box is the eye on the left of the image.
        public static void Paint(byte[] pixels, int width, int height, IReadOnlyList<Box> eyes, bool bottomUp, Face face)
        {
            if (pixels == null)
                throw new ArgumentNullException(nameof(pixels));
            if (pixels.Length != width * height * 4)
                throw new ArgumentException("The pixels must be width x height RGBA.", nameof(pixels));
            if (eyes == null)
                return;
            foreach (var shape in FindAll(pixels, width, height, eyes, bottomUp))
                PaintOne(pixels, width, height, shape, bottomUp, face);
        }

        // Several faces of one pose at once, each on its own copy of the pixels (which are left as they are): the eyes
        // are found, and their lids worked out, only once for them all.
        public static byte[][] PaintFaces(byte[] pixels, int width, int height, IReadOnlyList<Box> eyes, bool bottomUp,
            IReadOnlyList<Face> faces)
        {
            if (pixels == null)
                throw new ArgumentNullException(nameof(pixels));
            if (pixels.Length != width * height * 4)
                throw new ArgumentException("The pixels must be width x height RGBA.", nameof(pixels));
            var found = eyes == null ? new List<EyeShape>() : FindAll(pixels, width, height, eyes, bottomUp);
            foreach (var shape in found)
                PrepareLid(pixels, width, height, bottomUp, shape);
            var painted = new byte[faces.Count][];
            for (var f = 0; f < faces.Count; f++)
            {
                painted[f] = (byte[])pixels.Clone();
                foreach (var shape in found)
                    PaintOne(painted[f], width, height, shape, bottomUp, faces[f]);
            }

            return painted;
        }

        // Both eyes are read before either is painted, so one eye's lid never samples the other's paint.
        private static List<EyeShape> FindAll(byte[] pixels, int width, int height, IReadOnlyList<Box> eyes, bool bottomUp)
        {
            var found = new List<EyeShape>();
            for (var i = 0; i < eyes.Count; i++)
            {
                var shape = Find(pixels, width, height, eyes[i], bottomUp, eyes.Count == 2 ? (i == 0 ? -1 : 1) : 0);
                if (shape != null)
                    found.Add(shape);
            }

            return found;
        }

        private const int Rays = 64;
        // An eye's outline lies between these, in box radii (the box is its middle, so its rim is well outside it); a
        // stripe or brow close above it is not mistaken for more eye.
        private const double MinEdge = .95;
        private const double MaxEdge = 1.75;

        // One eye as found on the drawing: its middle and box radii, how far its outline reaches along each ray, the fur
        // just outside it along each ray, and the colour of its outline.
        private sealed class EyeShape
        {
            public double Cx, Cy, Rx, Ry;
            // -1 the eye on the left of the image, 1 on the right, 0 unknown (its outer corner is away from the nose).
            public int Side;
            public readonly double[] Edge = new double[Rays];
            public readonly double[][] Fur = new double[Rays][];
            public double[] Ink;
            // The lid: the pixels it covers (with how much), and its colour at each; worked out once, from the pose
            // as drawn.
            public List<(int X, int Y, double Cover)> Region;
            public double[][] Lid;
        }

        private static EyeShape Find(byte[] pixels, int width, int height, Box eye, bool bottomUp, int side)
        {
            var shape = new EyeShape
            {
                Cx = (eye.Left + eye.Right) / 2.0, Cy = (eye.Top + eye.Bottom) / 2.0,
                Rx = (eye.Right - eye.Left) / 2.0 + .5, Ry = (eye.Bottom - eye.Top) / 2.0 + .5, Side = side,
            };
            // The fur outside the eye along each ray, then, for each ray, the middle one (by brightness) of it and its
            // neighbours, so a stripe or a brow crossing one ray does not count as the fur there.
            var near = new List<double[]>[Rays];
            for (var a = 0; a < Rays; a++)
            {
                near[a] = new List<double[]>();
                double angle = a * 2 * Math.PI / Rays, ux = Math.Cos(angle), uy = Math.Sin(angle);
                for (var r = 1.9; r <= 2.55; r += .13)
                    if (Sample(pixels, width, height, bottomUp, shape.Cx + ux * shape.Rx * r, shape.Cy + uy * shape.Ry * r, out var c))
                        near[a].Add(c);
            }

            var raw = new double[Rays];
            var known = 0;
            for (var a = 0; a < Rays; a++)
            {
                double angle = a * 2 * Math.PI / Rays, ux = Math.Cos(angle), uy = Math.Sin(angle);
                double[] fur = null;
                if (near[a].Count > 0)
                {
                    var around = new List<double[]>();
                    for (var k = -4; k <= 4; k++)
                        around.AddRange(near[(a + k + Rays) % Rays]);
                    around.Sort((p, q) => Luma(p).CompareTo(Luma(q)));
                    fur = around[around.Count / 2];
                }

                if (fur == null)
                {
                    raw[a] = double.NaN;
                    continue;
                }

                shape.Fur[a] = fur;
                known++;
                // Walking out from the middle, the eye ends where the fur begins for good (a coloured ring or pale rim
                // round the eye is covered too, and a stripe or brow further out is never taken for more eye).
                var furLuma = Luma(fur);
                var steps = new List<(double R, bool Ink, bool Fur)>();
                for (var r = .85; r <= MaxEdge + .001; r += .03)
                    if (Sample(pixels, width, height, bottomUp, shape.Cx + ux * shape.Rx * r, shape.Cy + uy * shape.Ry * r, out var c))
                        steps.Add((r, Luma(c) < furLuma - 60, Distance(c, fur) <= 50));
                // Fur-coloured pixels inside the eye are not fur: a black pupil on a black cat comes before the iris
                // round it, and an iris close to the fur's colour comes before the outline round it.
                var from = 0;
                var firstNot = steps.FindIndex(step => !step.Fur);
                if (firstNot >= 0 && steps[firstNot].R < 1)
                    from = firstNot;
                var outline = steps.FindIndex(from, step => step.Ink && step.R >= .95);
                if (outline >= 0)
                    from = outline;
                var edge = MaxEdge;
                for (var k = from; k + 1 < steps.Count; k++)
                    if (steps[k].Fur && steps[k + 1].Fur)
                    {
                        edge = steps[k].R;
                        break;
                    }

                raw[a] = edge;
            }

            if (known < Rays / 2)
                return null;
            // Fill rays that ran off the drawing from their neighbours, then smooth out spikes (a stripe or an ear).
            for (var a = 0; a < Rays; a++)
            {
                if (!double.IsNaN(raw[a]))
                    continue;
                for (var k = 1; k < Rays; k++)
                {
                    var b = raw[(a + k) % Rays];
                    if (!double.IsNaN(b))
                    {
                        raw[a] = b;
                        shape.Fur[a] = shape.Fur[(a + k) % Rays];
                        break;
                    }
                }
            }

            // An eye is round-ish: no ray strays far from the typical one.
            var all = (double[])raw.Clone();
            Array.Sort(all);
            var typical = all[Rays / 2];
            var window = new double[7];
            for (var a = 0; a < Rays; a++)
            {
                for (var k = 0; k < window.Length; k++)
                    window[k] = raw[(a + k - 3 + Rays) % Rays];
                Array.Sort(window);
                // Covering a little fur is harmless (it is painted as fur), missing a bit of eye is not, so a ray may
                // fall short of the typical one by less than it may pass it.
                var edge = Math.Max(typical - .2, Math.Min(typical + .45, window[3]));
                shape.Edge[a] = Math.Max(MinEdge, Math.Min(eye.Most > 0 ? eye.Most : MaxEdge, edge)) + .08;
            }


            // The outline colour: the darkest tenth of the eye.
            var dark = new List<(double L, byte R, byte G, byte B)>();
            ForEachIn(shape, width, height, (x, y, cover) =>
            {
                var i = Index(x, y, width, height, bottomUp);
                if (pixels[i + 3] < 200)
                    return;
                byte r = pixels[i], g = pixels[i + 1], b = pixels[i + 2];
                dark.Add((.299 * r + .587 * g + .114 * b, r, g, b));
            });
            if (dark.Count < 8)
                return null;
            dark.Sort((p, q) => p.L.CompareTo(q.L));
            double sr = 0, sg = 0, sb = 0;
            var n = Math.Max(1, dark.Count / 10);
            for (var k = 0; k < n; k++)
            {
                sr += dark[k].R;
                sg += dark[k].G;
                sb += dark[k].B;
            }

            shape.Ink = new[] { sr / n, sg / n, sb / n };
            return shape;
        }

        private static void PaintOne(byte[] pixels, int width, int height, EyeShape eye, bool bottomUp, Face face)
        {
            double cx = eye.Cx, cy = eye.Cy, rx = eye.Rx, ry = eye.Ry;
            // Which way is "outer" for this eye (away from the nose): the side it is on.
            double outer = eye.Side == 0 ? 1 : eye.Side;
            double thick = Math.Max(2, Math.Min(rx, ry) * .3);
            double reachX = rx * 1.25;

            if (face == Face.Scared)
            {
                Startled(pixels, width, height, bottomUp, eye);
                Brow(pixels, width, height, bottomUp, eye, ry * .55, thick);
                return;
            }

            if (face == Face.Hurt)
            {
                // Squeezed shut: the lid over the whole eye, and two lash strokes meeting toward the nose.
                Fill(pixels, width, height, bottomUp, eye, null);
                Stroke(pixels, width, height, bottomUp, eye, t => cy - ry * .5 * (t * outer + 1) / 2, reachX * .85, thick, false);
                Stroke(pixels, width, height, bottomUp, eye, t => cy + ry * .5 * (t * outer + 1) / 2, reachX * .85, thick, false);
                Brow(pixels, width, height, bottomUp, eye, ry * .5, thick);
                return;
            }

            if (face == Face.Excited)
            {
                Sparkle(pixels, width, height, bottomUp, cx - outer * rx * .28, cy - ry * .32, Math.Max(3, ry * .62));
                Sparkle(pixels, width, height, bottomUp, cx + outer * rx * .3, cy + ry * .3, Math.Max(2, ry * .28));
                return;
            }

            // Where the lid comes down to (null: the whole eye is covered), and the lash line it ends in.
            Func<double, double> lid = null;
            Func<double, double> line;
            switch (face)
            {
                case Face.Happy:
                    line = t => cy + ry * .35 - ry * .75 * (1 - t * t);
                    break;
                case Face.Sleepy:
                    lid = t => cy + ry * .15 - ry * .12 * (1 - t * t);
                    line = lid;
                    break;
                case Face.Sad:
                    // Higher at the inner corner, drooping to the outer one.
                    lid = t => cy - ry * .25 + ry * .55 * (t * outer + 1) / 2 - ry * .1 * (1 - t * t);
                    line = lid;
                    break;
                case Face.Grumpy:
                    // Low at the inner corner, rising to the outer one.
                    lid = t => cy + ry * .25 - ry * .6 * (t * outer + 1) / 2;
                    line = lid;
                    break;
                case Face.Angry:
                    // As grumpy, but lower and steeper.
                    lid = t => cy + ry * .45 - ry * .85 * (t * outer + 1) / 2;
                    line = lid;
                    break;
                case Face.Shy:
                    // Lowered, looking down, with a soft droop to the outer corner.
                    lid = t => cy + ry * .05 + ry * .2 * (t * outer + 1) / 2 - ry * .12 * (1 - t * t);
                    line = lid;
                    break;
                default:
                    line = t => cy + ry * .15 + ry * .38 * (1 - t * t);
                    break;
            }

            Fill(pixels, width, height, bottomUp, eye, lid == null ? (Func<int, int, double>)null : (x, y) =>
            {
                var t = Math.Max(-1, Math.Min(1, (x - cx) / reachX));
                return lid(t) - y + .5;
            });
            Stroke(pixels, width, height, bottomUp, eye, line, reachX * (lid == null ? .95 : 1), thick, lid != null);

            if (face == Face.Sad || face == Face.Grumpy)
                Brow(pixels, width, height, bottomUp, eye, face == Face.Sad ? ry * .45 : -ry * .45, thick);
            if (face == Face.Angry)
                Brow(pixels, width, height, bottomUp, eye, -ry * .75, thick * 1.2);
        }

        // A short brow over the eye: `lift` above 0 raises its inner end (worried, sad), below 0 draws it down to the
        // nose (a frown).
        private static void Brow(byte[] pixels, int width, int height, bool bottomUp, EyeShape eye, double lift, double thick)
        {
            double outer = eye.Side == 0 ? 1 : eye.Side;
            double by = eye.Cy - eye.Ry * 1.75, half = eye.Rx * .7;
            Func<double, double> brow = t => by - lift * (1 - (t * outer + 1) / 2) + lift * .5;
            var browEye = new EyeShape { Cx = eye.Cx, Cy = eye.Cy, Rx = eye.Rx, Ry = eye.Ry, Ink = eye.Ink };
            Stroke(pixels, width, height, bottomUp, browEye, brow, half, thick * .8, false);
        }

        // Wide, startled eyes: the inside of the eye goes white, inside its outline, with a tiny dark pupil and a shine.
        private static void Startled(byte[] pixels, int width, int height, bool bottomUp, EyeShape eye)
        {
            double pupil = Math.Max(1.6, Math.Min(eye.Rx, eye.Ry) * .42);
            ForEachIn(eye, width, height, (x, y, cover) =>
            {
                double dx = (x - eye.Cx) / eye.Rx, dy = (y - eye.Cy) / eye.Ry;
                double r = Math.Sqrt(dx * dx + dy * dy);
                double edge = EdgeAt(eye, Math.Atan2(dy, dx));
                // Keep the outline: only the inner part of the eye turns white.
                double white = Math.Max(0, Math.Min(1, (edge * .72 - r) * Math.Min(eye.Rx, eye.Ry) + .5));
                if (white <= 0)
                    return;
                var i = Index(x, y, width, height, bottomUp);
                if (pixels[i + 3] < 128)
                    return;
                double px = x - eye.Cx, py = y - eye.Cy;
                double dot = Math.Max(0, Math.Min(1, pupil - Math.Sqrt(px * px + py * py) + .5));
                double gleam = Math.Max(0, Math.Min(1, pupil * .38 - Math.Sqrt(Math.Pow(px + pupil * .35, 2) + Math.Pow(py + pupil * .35, 2)) + .5));
                for (var c = 0; c < 3; c++)
                {
                    var ink = eye.Ink[c] * (1 - gleam) + 255 * gleam;
                    pixels[i + c] = Mix(pixels[i + c], 250 * (1 - dot) + ink * dot, white);
                }
            });
        }

        // Covers the eye with the fur around it. Where `keep` is given, only pixels with keep(x, y) > 0 are covered (that
        // much, up to 1), so a lowered lid leaves the lower eye showing.
        private static void Fill(byte[] pixels, int width, int height, bool bottomUp, EyeShape eye, Func<int, int, double> keep)
        {
            if (eye.Region == null)
                PrepareLid(pixels, width, height, bottomUp, eye);
            for (var k = 0; k < eye.Region.Count; k++)
            {
                var (x, y, cover) = eye.Region[k];
                if (keep != null)
                    cover *= Math.Max(0, Math.Min(1, keep(x, y)));
                if (cover <= 0 || eye.Lid[k] == null)
                    continue;
                var i = Index(x, y, width, height, bottomUp);
                if (pixels[i + 3] < 128)
                    continue;
                // A touch of shade low on the lid gives it a little roundness.
                double shade = 1 - .06 * Math.Max(0, (y - eye.Cy) / eye.Ry);
                for (var ch = 0; ch < 3; ch++)
                    pixels[i + ch] = Mix(pixels[i + ch], eye.Lid[k][ch] * shade, cover);
            }
        }

        // Works out the lid's pixels and colours from the pose as drawn.
        private static void PrepareLid(byte[] pixels, int width, int height, bool bottomUp, EyeShape eye)
        {
            var region = new List<(int X, int Y, double Cover)>();
            ForEachIn(eye, width, height, (x, y, cover) => region.Add((x, y, cover)));
            eye.Region = region;
            eye.Lid = new double[region.Count][];
            if (region.Count == 0)
                return;
            // The lid is painted in the fur all around it. Fur pixels that stray far from the general run
            // of the fur nearby (the eye's own outline, a stripe, a patch of other colour at one corner) are left out of
            // the rim, so they do not smear in.
            int x0 = width, y0 = height, x1 = -1, y1 = -1;
            foreach (var (x, y, _) in region)
            {
                x0 = Math.Min(x0, x);
                y0 = Math.Min(y0, y);
                x1 = Math.Max(x1, x);
                y1 = Math.Max(y1, y);
            }

            x0 = Math.Max(0, x0 - 3);
            y0 = Math.Max(0, y0 - 3);
            x1 = Math.Min(width - 1, x1 + 3);
            y1 = Math.Min(height - 1, y1 + 3);
            int gw = x1 - x0 + 1, gh = y1 - y0 + 1;
            var inside = new bool[gw * gh];
            foreach (var (x, y, _) in region)
                inside[(y - y0) * gw + (x - x0)] = true;

            var ring = new List<(double X, double Y, double[] C)>();
            for (var y = y0; y <= y1; y++)
                for (var x = x0; x <= x1; x++)
                    if (!inside[(y - y0) * gw + (x - x0)] && Sample(pixels, width, height, bottomUp, x, y, out var c))
                        ring.Add(((x - eye.Cx) / eye.Rx, (y - eye.Cy) / eye.Ry, c));
            var model = FitPlane(ring, null);
            if (model == null)
                return;
            double limit = 0;
            for (var pass = 0; pass < 2; pass++)
            {
                var errors = new List<double>();
                foreach (var p in ring)
                    errors.Add(Distance(p.C, Plane(model, p.X, p.Y)));
                var sorted = new List<double>(errors);
                sorted.Sort();
                limit = Math.Max(18, sorted[sorted.Count * 3 / 5] * 1.6);
                var refit = FitPlane(ring, k => errors[k] <= limit);
                if (refit == null)
                    break;
                model = refit;
            }

            var field = new double[3][];
            for (var ch = 0; ch < 3; ch++)
                field[ch] = new double[gw * gh];
            var rim = new List<(int G, int X, int Y)>();
            for (var gy = 0; gy < gh; gy++)
                for (var gx = 0; gx < gw; gx++)
                {
                    int x = gx + x0, y = gy + y0, g = gy * gw + gx;
                    if (inside[g])
                        continue;
                    var plane = Plane(model, (x - eye.Cx) / eye.Rx, (y - eye.Cy) / eye.Ry);
                    var c = plane;
                    if (Sample(pixels, width, height, bottomUp, x, y, out var actual) && Distance(actual, plane) <= limit * 1.5)
                        c = actual;
                    for (var ch = 0; ch < 3; ch++)
                        field[ch][g] = c[ch];
                    // Rim pixels touching the eye seed it.
                    if ((gx > 0 && inside[g - 1]) || (gx < gw - 1 && inside[g + 1]) || (gy > 0 && inside[g - gw]) ||
                        (gy < gh - 1 && inside[g + gw]))
                        rim.Add((g, gx, gy));
                }

            // Each covered pixel starts as the fur nearest it on the rim, so a patch of colour carries on across the
            // eye the way the drawing would (a dark patch over the brow stays dark, a white blaze stays white)...
            for (var gy = 0; gy < gh; gy++)
                for (var gx = 0; gx < gw; gx++)
                {
                    var g = gy * gw + gx;
                    if (!inside[g])
                        continue;
                    int best = -1;
                    var bestDistance = double.MaxValue;
                    foreach (var (rg, rx, ry) in rim)
                    {
                        double d = (rx - gx) * (rx - gx) + (ry - gy) * (ry - gy);
                        if (d < bestDistance)
                        {
                            bestDistance = d;
                            best = rg;
                        }
                    }

                    if (best >= 0)
                        for (var ch = 0; ch < 3; ch++)
                            field[ch][g] = field[ch][best];
                }

            // ...then over-relaxed sweeps soften the seams between them into a gentle blend.
            var sweeps = Math.Max(8, (int)(Math.Min(eye.Rx, eye.Ry) * .6));
            for (var sweep = 0; sweep < sweeps; sweep++)
                for (var gy = 1; gy < gh - 1; gy++)
                    for (var gx = 1; gx < gw - 1; gx++)
                    {
                        var g = gy * gw + gx;
                        if (!inside[g])
                            continue;
                        for (var ch = 0; ch < 3; ch++)
                        {
                            var f = field[ch];
                            var mean = (f[g - 1] + f[g + 1] + f[g - gw] + f[g + gw]) / 4;
                            f[g] += 1.85 * (mean - f[g]);
                        }
                    }

            for (var k = 0; k < region.Count; k++)
            {
                var g = (region[k].Y - y0) * gw + (region[k].X - x0);
                eye.Lid[k] = new[]
                {
                    Math.Max(0, Math.Min(255, field[0][g])), Math.Max(0, Math.Min(255, field[1][g])),
                    Math.Max(0, Math.Min(255, field[2][g])),
                };
            }
        }

        private static double Luma(double[] c) => .299 * c[0] + .587 * c[1] + .114 * c[2];

        // A smooth line along y = line(t) for t in -1..1 over the eye's width (half-width `half`), thinning toward its
        // ends; with `edge`, the ends are not tapered as much (the edge of a lid).
        private static void Stroke(byte[] pixels, int width, int height, bool bottomUp, EyeShape eye, Func<double, double> line,
            double half, double thick, bool edge)
        {
            int x0 = Math.Max(0, (int)Math.Floor(eye.Cx - half * 1.2 - thick)), x1 = Math.Min(width - 1, (int)Math.Ceiling(eye.Cx + half * 1.2 + thick));
            double top = double.MaxValue, bottom = double.MinValue;
            for (var t = -1.0; t <= 1.0; t += .05)
            {
                top = Math.Min(top, line(t));
                bottom = Math.Max(bottom, line(t));
            }

            int y0 = Math.Max(0, (int)Math.Floor(top - thick - 2)), y1 = Math.Min(height - 1, (int)Math.Ceiling(bottom + thick + 2));
            for (var y = y0; y <= y1; y++)
                for (var x = x0; x <= x1; x++)
                {
                    // The nearest point of the curve, searched along it.
                    double best = double.MaxValue, bestT = 0;
                    for (var t = -1.0; t <= 1.0; t += .025)
                    {
                        double px = eye.Cx + t * half, py = line(t);
                        double d = (x - px) * (x - px) + (y - py) * (y - py);
                        if (d < best)
                        {
                            best = d;
                            bestT = t;
                        }
                    }

                    double taper = 1 - (edge ? .3 : .55) * bestT * bestT;
                    double ink = Math.Max(0, Math.Min(1, thick * taper / 2 + .6 - Math.Sqrt(best)));
                    if (ink <= 0)
                        continue;
                    var i = Index(x, y, width, height, bottomUp);
                    if (pixels[i + 3] < 128)
                        continue;
                    for (var c = 0; c < 3; c++)
                        pixels[i + c] = Mix(pixels[i + c], eye.Ink[c], ink);
                }
        }

        // A four-pointed white sparkle with a soft glow.
        private static void Sparkle(byte[] pixels, int width, int height, bool bottomUp, double cx, double cy, double size)
        {
            int x0 = Math.Max(0, (int)(cx - size - 2)), x1 = Math.Min(width - 1, (int)(cx + size + 2));
            int y0 = Math.Max(0, (int)(cy - size - 2)), y1 = Math.Min(height - 1, (int)(cy + size + 2));
            for (var y = y0; y <= y1; y++)
                for (var x = x0; x <= x1; x++)
                {
                    double dx = Math.Abs(x - cx) / size, dy = Math.Abs(y - cy) / size;
                    // A star: |dx|^0.5 + |dy|^0.5 <= 1 is a four-pointed shape with thin points.
                    double star = Math.Sqrt(dx) + Math.Sqrt(dy);
                    double amount = Math.Max(0, Math.Min(1, (1 - star) * size * .6));
                    if (amount <= 0)
                        continue;
                    var i = Index(x, y, width, height, bottomUp);
                    if (pixels[i + 3] < 128)
                        continue;
                    for (var c = 0; c < 3; c++)
                        pixels[i + c] = Mix(pixels[i + c], 255, amount);
                }
        }

        // Least-squares colour = a + b*x + c*y per channel over the samples (those `use` accepts), or null with too few.
        private static double[][] FitPlane(List<(double X, double Y, double[] C)> samples, Func<int, bool> use)
        {
            double n = 0, sx = 0, sy = 0, sxx = 0, syy = 0, sxy = 0;
            var sc = new double[3];
            var sxc = new double[3];
            var syc = new double[3];
            for (var k = 0; k < samples.Count; k++)
            {
                if (use != null && !use(k))
                    continue;
                var (x, y, c) = samples[k];
                n++;
                sx += x;
                sy += y;
                sxx += x * x;
                syy += y * y;
                sxy += x * y;
                for (var ch = 0; ch < 3; ch++)
                {
                    sc[ch] += c[ch];
                    sxc[ch] += x * c[ch];
                    syc[ch] += y * c[ch];
                }
            }

            if (n < 12)
                return null;
            // Solve the 3x3 normal equations by Cramer's rule.
            double[,] m = { { n, sx, sy }, { sx, sxx, sxy }, { sy, sxy, syy } };
            double det = Det(m);
            if (Math.Abs(det) < 1e-9)
                return null;
            var model = new double[3][];
            for (var ch = 0; ch < 3; ch++)
            {
                var v = new[] { sc[ch], sxc[ch], syc[ch] };
                model[ch] = new double[3];
                for (var col = 0; col < 3; col++)
                {
                    var mc = (double[,])m.Clone();
                    for (var row = 0; row < 3; row++)
                        mc[row, col] = v[row];
                    model[ch][col] = Det(mc) / det;
                }
            }

            return model;
        }

        private static double Det(double[,] m) =>
            m[0, 0] * (m[1, 1] * m[2, 2] - m[1, 2] * m[2, 1]) - m[0, 1] * (m[1, 0] * m[2, 2] - m[1, 2] * m[2, 0]) +
            m[0, 2] * (m[1, 0] * m[2, 1] - m[1, 1] * m[2, 0]);

        private static double[] Plane(double[][] model, double x, double y)
        {
            var c = new double[3];
            for (var ch = 0; ch < 3; ch++)
                c[ch] = Math.Max(0, Math.Min(255, model[ch][0] + model[ch][1] * x + model[ch][2] * y));
            return c;
        }

        // Every pixel inside the eye's outline (with a soft rim), with how much it is inside.
        private static void ForEachIn(EyeShape eye, int width, int height, Action<int, int, double> visit)
        {
            double reach = 0;
            foreach (var e in eye.Edge)
                reach = Math.Max(reach, e);
            if (reach <= 0)
                reach = 1.3;
            int x0 = Math.Max(0, (int)Math.Floor(eye.Cx - eye.Rx * reach - 2)), x1 = Math.Min(width - 1, (int)Math.Ceiling(eye.Cx + eye.Rx * reach + 2));
            int y0 = Math.Max(0, (int)Math.Floor(eye.Cy - eye.Ry * reach - 2)), y1 = Math.Min(height - 1, (int)Math.Ceiling(eye.Cy + eye.Ry * reach + 2));
            for (var y = y0; y <= y1; y++)
                for (var x = x0; x <= x1; x++)
                {
                    double dx = (x - eye.Cx) / eye.Rx, dy = (y - eye.Cy) / eye.Ry;
                    double r = Math.Sqrt(dx * dx + dy * dy);
                    double edge = EdgeAt(eye, Math.Atan2(dy, dx));
                    // A pixel and a half of soft rim, in box radii.
                    double soft = 1.5 / Math.Min(eye.Rx, eye.Ry);
                    double cover = Math.Max(0, Math.Min(1, (edge - r) / soft + .5));
                    if (cover > 0)
                        visit(x, y, cover);
                }
        }

        private static double EdgeAt(EyeShape eye, double angle)
        {
            if (angle < 0)
                angle += 2 * Math.PI;
            double at = angle / (2 * Math.PI) * Rays;
            int a = (int)Math.Floor(at) % Rays, b = (a + 1) % Rays;
            double f = at - Math.Floor(at);
            return eye.Edge[a] * (1 - f) + eye.Edge[b] * f;
        }

        private static bool Sample(byte[] pixels, int width, int height, bool bottomUp, double fx, double fy, out double[] colour)
        {
            int x = (int)Math.Round(fx), y = (int)Math.Round(fy);
            colour = null;
            if (x < 0 || y < 0 || x >= width || y >= height)
                return false;
            var i = Index(x, y, width, height, bottomUp);
            if (pixels[i + 3] < 200)
                return false;
            colour = new double[] { pixels[i], pixels[i + 1], pixels[i + 2] };
            return true;
        }

        private static double Distance(double[] a, double[] b)
        {
            double dr = a[0] - b[0], dg = a[1] - b[1], db = a[2] - b[2];
            return Math.Sqrt(dr * dr + dg * dg + db * db);
        }

        private static int Index(int x, int y, int width, int height, bool bottomUp) =>
            ((bottomUp ? height - 1 - y : y) * width + x) * 4;

        private static byte Mix(byte from, double to, double amount) =>
            (byte)Math.Max(0, Math.Min(255, Math.Round(from + (to - from) * amount)));
    }
}
