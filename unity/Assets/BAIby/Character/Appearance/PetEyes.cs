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
    // - Scared: the drawn eyes kept wide open, under brows raised in worry.
    // Blush, tears, sweat and the like are drawn stickers laid over the face (PetFeelings), not painted here.
    public static class PetEyes
    {
        public const string Path = "BAIby/PetArt/Eyes";

        public enum Face { Closed, Happy, Sleepy, Sad, Grumpy, Excited, Shy, Hurt, Angry, Scared }

        // How far out, in eye-box radii, an eye's outline and lid can reach (and so what a face may change).
        public const double Reach = 2.2;

        // How far apart (in luma) an eye's fur and its outline must be for a pale-lashed eye to take its partner's dark lashes.
        private const double PairedLine = 35;

        // Fur at least this light (luma), or brown fur (at least this far between its strongest and weakest channel),
        // takes a darker lash line where the outline's colour would not show; grey and black fur a lighter one.
        private const double DarkLineFrom = 90;
        private const double BrownFrom = 35;

        // How far from an eye's middle, in eye radii, a drawn closed eye's lash line is looked for.
        private const double LineReach = 1.35;

        // How far past its box a drawn eye's outline goes, at most, in box radii, for placing brows.
        // The rays that find the eye can run on through a dark patch round it (a Siamese mask), which would put brows
        // far too high.
        private const double DrawnReach = 1.45;

        public readonly struct Box
        {
            public Box(int left, int top, int right, int bottom, double most = 0, double lidX = 0, double lidY = 0,
                bool lidSpot = false, int browX = -1, int browY = -1, bool split = false, bool under = false)
            {
                Split = split;
                Under = under;
                BrowX = browX;
                BrowY = browY;
                Left = left;
                Top = top;
                Right = right;
                Bottom = bottom;
                Most = most;
                LidX = lidX;
                LidY = lidY;
                LidSpot = lidSpot;
            }

            // Image pixels from the top-left, inclusive.
            public int Left { get; }
            public int Top { get; }
            public int Right { get; }
            public int Bottom { get; }
            // How far out, in box radii, the eye may reach (0: as far as it is found to). For a breed whose eyes sit in
            // a dark patch of fur (a panda hamster), so the patch is not taken for more eye.
            public double Most { get; }
            // Where on the fur the closed lid takes its colour from (LidSpot), from the eye's centre in box radii: LidX
            // out toward its outer corner, LidY down. For a breed whose eye sits where the usual pick goes wrong (a
            // beagle's darker ear right by it); unset, it is the fur that rings the eye.
            public double LidX { get; }
            public double LidY { get; }
            public bool LidSpot { get; }
            // The eye sits on the edge between two patches of fur (dark fur and a pale blaze): the closed lid carries that
            // edge across, in both colours, rather than covering the pale side in the dark.
            public bool Split { get; }
            // A fully closed eye's lower half takes the fur drawn under the eye (a white muzzle, a different patch) rather
            // than the lid's colour: for an eye whose lid colour, carried down, would cover the fur below it.
            public bool Under { get; }
            // Where the drawing has its own brow over this eye (image pixels; -1 none): a face with brows of its own
            // takes it off and draws its brow there instead, so there are never two.
            public int BrowX { get; }
            public int BrowY { get; }
        }

        public static string Key(string species, string breed, string pose) => species + "/" + breed + "/" + pose;

        // "Species/Breed/Pose x0 y0 x1 y1 x0 y0 x1 y1 [most=R] [lid=X,Y[,X,Y]] [split] [under] [brow=x0,y0,x1,y1]" per line
        // ("Species/Breed/Coat/Pose" for a coat drawn as a different pet, "Species/Breed/Coat/Fur/Pose" for a grown-out
        // one); blank lines and # comments are skipped.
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
                if (parts.Length < 9)
                    throw new FormatException("An eye line needs a key and eight numbers: " + line);
                double most = 0, lidX = 0, lidY = 0, lidX2 = 0, lidY2 = 0;
                bool lidSpot = false, split = false, under = false;
                int[] brow = null;
                for (var i = 9; i < parts.Length; i++)
                    if (parts[i].StartsWith("most=", StringComparison.Ordinal) && most == 0)
                    {
                        most = double.Parse(parts[i].Substring(5), NumberStyles.Float, CultureInfo.InvariantCulture);
                        if (most < MinEdge || most > MaxEdge)
                            throw new FormatException("An eye's most reach is between " + MinEdge + " and " + MaxEdge + ": " + line);
                    }
                    else if (parts[i].StartsWith("lid=", StringComparison.Ordinal) && !lidSpot)
                    {
                        // One spot for both eyes (mirrored), or a second for the right eye where the fur differs.
                        var xy = parts[i].Substring(4).Split(',');
                        if (xy.Length != 2 && xy.Length != 4)
                            throw new FormatException("A lid spot is lid=X,Y or lid=X,Y,X,Y: " + line);
                        var spot = Array.ConvertAll(xy, v => double.Parse(v, NumberStyles.Float, CultureInfo.InvariantCulture));
                        if (Array.Exists(spot, v => Math.Abs(v) > Reach))
                            throw new FormatException("A lid spot is within " + Reach + " eye radii: " + line);
                        lidX = spot[0];
                        lidY = spot[1];
                        lidX2 = spot[spot.Length - 2];
                        lidY2 = spot[spot.Length - 1];
                        lidSpot = true;
                    }
                    else if (parts[i] == "split" && !split)
                        split = true;
                    else if (parts[i] == "under" && !under)
                        under = true;
                    else if (parts[i].StartsWith("brow=", StringComparison.Ordinal) && brow == null)
                    {
                        var xy = parts[i].Substring(5).Split(',');
                        if (xy.Length != 4)
                            throw new FormatException("Drawn brows are brow=x0,y0,x1,y1: " + line);
                        brow = Array.ConvertAll(xy, v => int.Parse(v, NumberStyles.Integer, CultureInfo.InvariantCulture));
                        if (Array.Exists(brow, v => v < 0))
                            throw new FormatException("Drawn brows are in image pixels: " + line);
                    }
                    else
                        throw new FormatException("An eye line has eight numbers, then most=R, lid=X,Y[,X,Y], split, under and brow=x0,y0,x1,y1 at most once each: " + line);
                var n = new int[8];
                for (var i = 0; i < 8; i++)
                    n[i] = int.Parse(parts[i + 1], NumberStyles.Integer, CultureInfo.InvariantCulture);
                var left = new Box(n[0], n[1], n[2], n[3], most, lidX, lidY, lidSpot, brow?[0] ?? -1, brow?[1] ?? -1, split, under);
                var right = new Box(n[4], n[5], n[6], n[7], most, lidX2, lidY2, lidSpot, brow?[2] ?? -1, brow?[3] ?? -1, split, under);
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

        // A pose's eyes as read from its drawing, with their lids worked out: most of the work of a face, done once for
        // all of the pose's faces (ReadEyes, then PaintFace for each).
        public sealed class Reading
        {
            internal byte[] Pixels;
            internal int Width, Height;
            internal bool BottomUp;
            internal List<EyeShape> Found;
        }

        // Several faces of one pose at once, each on its own copy of the pixels (which are left as they are). A face drawn for
        // the pose (drawn: the pose's size and row order, clear away from the eyes) is laid on as drawn instead of painted.
        public static byte[][] PaintFaces(byte[] pixels, int width, int height, IReadOnlyList<Box> eyes, bool bottomUp,
            IReadOnlyList<Face> faces, byte[] closed = null, IReadOnlyDictionary<Face, byte[]> drawn = null)
        {
            var reading = ReadEyes(pixels, width, height, eyes, bottomUp, closed);
            var painted = new byte[faces.Count][];
            for (var f = 0; f < faces.Count; f++)
                painted[f] = PaintFace(reading, faces[f], drawn != null && drawn.TryGetValue(faces[f], out var art) ? art : null);
            return painted;
        }

        // Finds a pose's eyes and works out their lids. The pixels are kept, not copied: they stay as they are until the last
        // face is painted.
        // Where there is a drawing of the same pose with its eyes closed (closed: same size and row order), the lids
        // come from it instead of the fur round each eye: a blink shows it as drawn, and the other faces lay their
        // lines and brows over its lids with the lash line rubbed out.
        public static Reading ReadEyes(byte[] pixels, int width, int height, IReadOnlyList<Box> eyes, bool bottomUp, byte[] closed = null)
        {
            if (pixels == null)
                throw new ArgumentNullException(nameof(pixels));
            if (pixels.Length != width * height * 4)
                throw new ArgumentException("The pixels must be width x height RGBA.", nameof(pixels));
            if (closed != null && closed.Length != pixels.Length)
                throw new ArgumentException("The closed-eyes drawing must be the pose's size.", nameof(closed));
            var found = eyes == null ? new List<EyeShape>() : FindAll(pixels, width, height, eyes, bottomUp);
            foreach (var shape in found)
                PrepareLid(pixels, width, height, bottomUp, shape);
            if (closed != null)
                foreach (var shape in found)
                    ReadClosedArt(pixels, closed, width, height, bottomUp, shape, found);

            // A pair's lash lines and brows match: where one eye's fur only just missed showing the outline's colour
            // (a little darker round one eye, a shadow), it takes that colour too, not a pale line beside a dark one.
            if (found.Count == 2 && (found[0].Line == null) != (found[1].Line == null))
            {
                var pale = found[0].Line == null ? found[1] : found[0];
                if (pale.LidColour != null && Math.Abs(Luma(pale.LidColour) - Luma(pale.Ink)) > PairedLine)
                    pale.Line = null;
            }

            return new Reading { Pixels = pixels, Width = width, Height = height, BottomUp = bottomUp, Found = found };
        }

        // One face of a pose whose eyes were read, on its own copy of the pixels. drawn: the face as drawn for this pose (its
        // eyes and brows; clear everywhere else), laid on as it is, or null to paint it.
        public static byte[] PaintFace(Reading eyes, Face face, byte[] drawn = null)
        {
            if (eyes == null)
                throw new ArgumentNullException(nameof(eyes));
            if (drawn != null && drawn.Length != eyes.Pixels.Length)
                throw new ArgumentException("A drawn face must be the pose's size.", nameof(drawn));
            var painted = (byte[])eyes.Pixels.Clone();
            if (drawn == null)
                foreach (var shape in eyes.Found)
                    PaintOne(painted, eyes.Width, eyes.Height, shape, eyes.BottomUp, face);
            else
                for (var i = 0; i < drawn.Length; i += 4)
                    if (drawn[i + 3] > 0)
                        for (var ch = 0; ch < 4; ch++)
                            painted[i + ch] = drawn[i + ch];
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
        internal sealed class EyeShape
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
            // The fur all round the eye, whatever its colour (for the lower half of a fully closed eye).
            public double[][] LidAll;
            // The lid's one colour (the fur just above the eye), also what a brow is drawn against.
            public double[] LidColour;
            // The colour lash lines are drawn in: the outline's, or on fur too dark for that to show, a lighter shade
            // of the fur.
            public double[] Line;
            // The box's lid spot, if it has one, and its drawn brow (-1 none).
            public double LidX, LidY;
            public bool LidSpot;
            public bool Split;
            public bool Under;
            public int BrowX = -1, BrowY = -1;
            // A drawing of the pose with its eyes closed, where there is one: each pixel it changes round this eye (at
            // X, Y), as drawn and bare (its lash line rubbed out, the lid's fur filled across it), and its lash colour.
            public List<(int X, int Y, int I, byte[] Closed, double[] Bare)> Art;
            public double[] ArtLine;
        }

        private static EyeShape Find(byte[] pixels, int width, int height, Box eye, bool bottomUp, int side)
        {
            var shape = new EyeShape
            {
                Cx = (eye.Left + eye.Right) / 2.0, Cy = (eye.Top + eye.Bottom) / 2.0,
                Rx = (eye.Right - eye.Left) / 2.0 + .5, Ry = (eye.Bottom - eye.Top) / 2.0 + .5, Side = side,
                LidX = eye.LidX, LidY = eye.LidY, LidSpot = eye.LidSpot, Split = eye.Split, Under = eye.Under, BrowX = eye.BrowX, BrowY = eye.BrowY,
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

        // How far the eye reaches in one direction, in box radii: as found (less the soft rim), at most as far as a drawn
        // eye goes past its box.
        private static double Reached(EyeShape eye, double angle) => Math.Min(DrawnReach, EdgeAt(eye, angle) - .08);

        private static void PaintOne(byte[] pixels, int width, int height, EyeShape eye, bool bottomUp, Face face)
        {
            double cx = eye.Cx, cy = eye.Cy, rx = eye.Rx, ry = eye.Ry;
            // Which way is "outer" for this eye (away from the nose): the side it is on.
            double outer = eye.Side == 0 ? 1 : eye.Side;
            double thick = Math.Max(2, Math.Min(rx, ry) * .3);
            double reachX = rx * 1.25;

            // A blink with a drawing of the eyes closed: the drawing, as it is.
            if (face == Face.Closed && eye.Art != null)
            {
                foreach (var a in eye.Art)
                    for (var ch = 0; ch < 4; ch++)
                        pixels[a.I + ch] = a.Closed[ch];
                return;
            }

            if (face == Face.Scared)
            {
                // The drawn eyes stay wide open as they are; the worry is in the brows (and the mouth and stickers).
                Brow(pixels, width, height, bottomUp, eye, .45, thick);
                return;
            }

            if (face == Face.Hurt)
            {
                // Squeezed shut: the lid over the whole eye, and two lash strokes meeting toward the nose.
                Fill(pixels, width, height, bottomUp, eye, null);
                Stroke(pixels, width, height, bottomUp, eye, t => cy - ry * .5 * (t * outer + 1) / 2, reachX * .85, thick, false);
                Stroke(pixels, width, height, bottomUp, eye, t => cy + ry * .5 * (t * outer + 1) / 2, reachX * .85, thick, false);
                Brow(pixels, width, height, bottomUp, eye, .35, thick);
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
                Brow(pixels, width, height, bottomUp, eye, face == Face.Sad ? .4 : -.35, thick);
            if (face == Face.Angry)
                Brow(pixels, width, height, bottomUp, eye, -.55, thick * 1.2);
        }

        // A short brow just above the eye as drawn (its outline's top, not the box): `lift` above 0 raises its inner end
        // (worried, sad), below 0 draws it down to the nose (a frown), as a share of the eye's height. It is drawn in the
        // outline colour, or on fur too dark for that to show, in a lighter shade of the fur.
        private static void Brow(byte[] pixels, int width, int height, bool bottomUp, EyeShape eye, double lift, double thick)
        {
            if (eye.Region == null)
                PrepareLid(pixels, width, height, bottomUp, eye);
            double outer = eye.Side == 0 ? 1 : eye.Side;
            double top = eye.Ry * Reached(eye, -Math.PI / 2);
            double side = eye.Rx * (Reached(eye, Math.PI) + Reached(eye, 0)) / 2;
            double bx = eye.Cx, by = eye.Cy - top - Math.Max(thick * 1.6, top * .32), half = side * .78;
            if (eye.BrowX >= 0)
            {
                // The drawing's own brow comes off (painted over in the fur round it), and this one goes where it was.
                bx = eye.BrowX;
                by = eye.BrowY;
                var drawn = Unbrow(pixels, width, height, bottomUp, eye, Math.Max(16, side * 1.3), Math.Max(9, top * .7));
                if (drawn > 0)
                    half = Math.Max(side * .45, Math.Min(side * .9, drawn * 1.05));
            }

            lift *= top;
            // A face stays within its reach of the eye: a steep brow over a small eye box is brought down and in to it.
            by = Math.Max(by, eye.Cy - Reach * eye.Ry + Math.Abs(lift) * .5 + thick + 1);
            half = Math.Min(half, Reach * eye.Rx - Math.Abs(bx - eye.Cx) - thick - 1);
            Func<double, double> brow = t => by - lift * (1 - (t * outer + 1) / 2) + lift * .5;
            var ink = eye.Line ?? eye.Ink;
            var browEye = new EyeShape { Cx = bx, Cy = eye.Cy, Rx = eye.Rx, Ry = eye.Ry, Ink = ink };
            Stroke(pixels, width, height, bottomUp, browEye, brow, half, thick * .85, false);
        }

        // Paints out the drawing's own brow: the dark mark joined to its spot (within a window round it, so another
        // line nearby, an ear's edge, is left alone) and a pixel round it, faded to the fur's colour there (the commonest
        // colour of the window's lighter half) by how much darker than the fur each pixel is.
        // Gives the drawn brow's half-length (0 when there was none to take off).
        private static double Unbrow(byte[] pixels, int width, int height, bool bottomUp, EyeShape eye, double rx, double ry)
        {
            int x0 = (int)Math.Floor(eye.BrowX - rx), x1 = (int)Math.Ceiling(eye.BrowX + rx);
            int y0 = (int)Math.Floor(eye.BrowY - ry), y1 = (int)Math.Ceiling(eye.BrowY + ry);
            int gw = x1 - x0 + 1, gh = y1 - y0 + 1;
            var luma = new double[gw * gh];
            var around = new List<double[]>();
            for (var y = y0; y <= y1; y++)
                for (var x = x0; x <= x1; x++)
                {
                    var g = (y - y0) * gw + (x - x0);
                    luma[g] = double.NaN;
                    if (Sample(pixels, width, height, bottomUp, x, y, out var c))
                    {
                        luma[g] = Luma(c);
                        around.Add(c);
                    }
                }

            around.Sort((p, q) => Luma(q).CompareTo(Luma(p)));
            var fur = Mode(around.GetRange(0, around.Count / 2));
            if (fur == null)
                return 0;
            var furLuma = Luma(fur);
            // The brow: from its darkest pixel near the spot, every pixel joined to it that is darker than the fur.
            int seed = -1;
            for (var y = eye.BrowY - 4; y <= eye.BrowY + 4; y++)
                for (var x = eye.BrowX - 4; x <= eye.BrowX + 4; x++)
                {
                    if (x < x0 || x > x1 || y < y0 || y > y1)
                        continue;
                    var g = (y - y0) * gw + (x - x0);
                    if (!double.IsNaN(luma[g]) && (seed < 0 || luma[g] < luma[seed]))
                        seed = g;
                }

            if (seed < 0 || luma[seed] > furLuma - 30)
                return 0;
            var mark = new bool[gw * gh];
            var queue = new Queue<int>();
            mark[seed] = true;
            queue.Enqueue(seed);
            while (queue.Count > 0)
            {
                var g = queue.Dequeue();
                int gx = g % gw, gy = g / gw;
                foreach (var n in new[] { gx > 0 ? g - 1 : -1, gx < gw - 1 ? g + 1 : -1, gy > 0 ? g - gw : -1, gy < gh - 1 ? g + gw : -1 })
                    if (n >= 0 && !mark[n] && !double.IsNaN(luma[n]) && luma[n] < furLuma - 12)
                    {
                        mark[n] = true;
                        queue.Enqueue(n);
                    }
            }

            int left = gw, right = -1;
            for (var g = 0; g < mark.Length; g++)
                if (mark[g])
                {
                    left = Math.Min(left, g % gw);
                    right = Math.Max(right, g % gw);
                }

            for (var gy = 0; gy < gh; gy++)
                for (var gx = 0; gx < gw; gx++)
                {
                    var g = gy * gw + gx;
                    var near = mark[g] || (gx > 0 && mark[g - 1]) || (gx < gw - 1 && mark[g + 1]) || (gy > 0 && mark[g - gw]) ||
                        (gy < gh - 1 && mark[g + gw]);
                    if (!near || double.IsNaN(luma[g]))
                        continue;
                    var t = Math.Max(0, Math.Min(1, (furLuma - luma[g] - 4) / 24));
                    if (t <= 0)
                        continue;
                    var i = Index(gx + x0, gy + y0, width, height, bottomUp);
                    for (var ch = 0; ch < 3; ch++)
                        pixels[i + ch] = (byte)Math.Round(pixels[i + ch] + (fur[ch] - pixels[i + ch]) * t);
                }

            return (right - left + 1) / 2.0;
        }

        // Reads a drawing of the pose with its eyes closed round one eye: the pixels it changes (nearer this eye than
        // the other), each as drawn and bare, and the colour of its lash line. The line is what stands out from the
        // fur round it (lighter or darker than the middle of its neighbourhood); it is rubbed out by filling it across
        // from the lid's fur on both sides.
        private static void ReadClosedArt(byte[] pixels, byte[] closed, int width, int height, bool bottomUp, EyeShape eye,
            List<EyeShape> all)
        {
            int x0 = Math.Max(0, (int)(eye.Cx - eye.Rx * Reach)), x1 = Math.Min(width - 1, (int)(eye.Cx + eye.Rx * Reach));
            int y0 = Math.Max(0, (int)(eye.Cy - eye.Ry * Reach)), y1 = Math.Min(height - 1, (int)(eye.Cy + eye.Ry * Reach));
            int gw = x1 - x0 + 1, gh = y1 - y0 + 1;
            if (gw < 3 || gh < 3)
                return;
            var changed = new bool[gw * gh];
            var luma = new double[gw * gh];
            var count = 0;
            for (var gy = 0; gy < gh; gy++)
                for (var gx = 0; gx < gw; gx++)
                {
                    int x = x0 + gx, y = y0 + gy, i = Index(x, y, width, height, bottomUp), g = gy * gw + gx;
                    luma[g] = .299 * closed[i] + .587 * closed[i + 1] + .114 * closed[i + 2];
                    if (closed[i + 3] < 128 || pixels[i + 3] < 128)
                        continue;
                    var diff = Math.Abs(closed[i] - pixels[i]) + Math.Abs(closed[i + 1] - pixels[i + 1]) +
                        Math.Abs(closed[i + 2] - pixels[i + 2]);
                    if (diff <= 18)
                        continue;
                    // A pixel between the two eyes belongs to the nearer.
                    if (!Nearest(eye, all, x, y))
                        continue;
                    changed[g] = true;
                    count++;
                }

            if (count < 8)
                return;

            // Where the drawing happens to match the open eye (its dark outline under the closed lash line) it counts as
            // changed too: the gaps in what it changes are closed (three pixels), and all of the eye as found is in.
            var grown = new bool[gw * gh];
            const int Gap = 3;
            for (var gy = 0; gy < gh; gy++)
                for (var gx = 0; gx < gw; gx++)
                    if (changed[gy * gw + gx])
                        for (var dy = -Gap; dy <= Gap; dy++)
                            for (var dx = -Gap; dx <= Gap; dx++)
                            {
                                int nx = gx + dx, ny = gy + dy;
                                if (nx >= 0 && ny >= 0 && nx < gw && ny < gh)
                                    grown[ny * gw + nx] = true;
                            }
            var closedGaps = new bool[gw * gh];
            for (var gy = 0; gy < gh; gy++)
                for (var gx = 0; gx < gw; gx++)
                {
                    var all4 = true;
                    for (var dy = -Gap; dy <= Gap && all4; dy++)
                        for (var dx = -Gap; dx <= Gap && all4; dx++)
                        {
                            int nx = gx + dx, ny = gy + dy;
                            if (nx >= 0 && ny >= 0 && nx < gw && ny < gh && !grown[ny * gw + nx])
                                all4 = false;
                        }
                    closedGaps[gy * gw + gx] = all4;
                }
            foreach (var (x, y, _) in eye.Region)
                if (x >= x0 && x <= x1 && y >= y0 && y <= y1)
                    closedGaps[(y - y0) * gw + x - x0] = true;
            count = 0;
            for (var gy = 0; gy < gh; gy++)
                for (var gx = 0; gx < gw; gx++)
                {
                    var g = gy * gw + gx;
                    var i = Index(x0 + gx, y0 + gy, width, height, bottomUp);
                    changed[g] = closedGaps[g] && closed[i + 3] >= 128 && pixels[i + 3] >= 128 &&
                        Nearest(eye, all, x0 + gx, y0 + gy);
                    if (changed[g])
                        count++;
                }

            // The lash line: changed pixels well off the middle brightness of the 13 x 13 round them, and three pixels more
            // (a drawn line is soft at its edges).
            const int R = 6;
            var line = new bool[gw * gh];
            var off = new double[gw * gh];
            var window = new List<double>((2 * R + 1) * (2 * R + 1));
            for (var gy = 0; gy < gh; gy++)
                for (var gx = 0; gx < gw; gx++)
                {
                    var g = gy * gw + gx;
                    if (!changed[g])
                        continue;
                    window.Clear();
                    for (var dy = -R; dy <= R; dy++)
                        for (var dx = -R; dx <= R; dx++)
                        {
                            int nx = gx + dx, ny = gy + dy;
                            if (nx >= 0 && ny >= 0 && nx < gw && ny < gh)
                                window.Add(luma[ny * gw + nx]);
                        }
                    window.Sort();
                    off[g] = luma[g] - window[window.Count / 2];
                }

            // The line is darker than the lid (or, on dark fur, lighter): whichever way the strongest pixels go. Its soft
            // edge is caught too, but not fur grain the other way.
            double darker = 0, lighter = 0;
            for (var g = 0; g < gw * gh; g++)
                if (changed[g] && Math.Abs(off[g]) > 20)
                {
                    if (off[g] < 0)
                        darker += -off[g];
                    else
                        lighter += off[g];
                }
            var sign = lighter > darker ? 1 : -1;
            // It lies across the eye, never out by the nose or a cheek.
            for (var g = 0; g < gw * gh; g++)
                line[g] = changed[g] && off[g] * sign > 7 && Near(eye, x0 + g % gw, y0 + g / gw) <= LineReach * LineReach;

            // Its colour: the stronger half of it, as drawn.
            var strokes = new List<int>();
            for (var g = 0; g < gw * gh; g++)
                if (line[g])
                    strokes.Add(g);
            if (strokes.Count >= 12)
            {
                strokes.Sort((a, b) => Math.Abs(off[b]).CompareTo(Math.Abs(off[a])));
                double r = 0, gg = 0, b2 = 0;
                var n = Math.Max(1, strokes.Count / 2);
                for (var k = 0; k < n; k++)
                {
                    var g = strokes[k];
                    var i = Index(x0 + g % gw, y0 + g / gw, width, height, bottomUp);
                    r += closed[i];
                    gg += closed[i + 1];
                    b2 += closed[i + 2];
                }

                // Only on fur too close to the outline's colour (elsewhere the lashes stay in the outline's colour), and
                // only a line on the same side of the fur as the painted one: a pale drawn line on mid-tone fur is not used.
                var drawnLine = new[] { r / n, gg / n, b2 / n };
                if (eye.Line != null && eye.LidColour != null &&
                    Luma(drawnLine) < Luma(eye.LidColour) == Luma(eye.Line) < Luma(eye.LidColour))
                    eye.ArtLine = drawnLine;
            }

            var wide = (bool[])line.Clone();
            for (var gy = 0; gy < gh; gy++)
                for (var gx = 0; gx < gw; gx++)
                    if (line[gy * gw + gx])
                        for (var dy = -3; dy <= 3; dy++)
                            for (var dx = -3; dx <= 3; dx++)
                            {
                                int nx = gx + dx, ny = gy + dy;
                                if (nx >= 0 && ny >= 0 && nx < gw && ny < gh && changed[ny * gw + nx])
                                    wide[ny * gw + nx] = true;
                            }

            // Rub it out: each line pixel starts as the average of the fur in its window, then settles between its
            // neighbours.
            var bare = new double[3][];
            for (var ch = 0; ch < 3; ch++)
                bare[ch] = new double[gw * gh];
            for (var gy = 0; gy < gh; gy++)
                for (var gx = 0; gx < gw; gx++)
                {
                    var g = gy * gw + gx;
                    var i = Index(x0 + gx, y0 + gy, width, height, bottomUp);
                    for (var ch = 0; ch < 3; ch++)
                        bare[ch][g] = closed[i + ch];
                }

            for (var gy = 0; gy < gh; gy++)
                for (var gx = 0; gx < gw; gx++)
                {
                    var g = gy * gw + gx;
                    if (!wide[g])
                        continue;
                    double r = 0, gg = 0, b2 = 0, n = 0;
                    for (var dy = -R; dy <= R; dy++)
                        for (var dx = -R; dx <= R; dx++)
                        {
                            int nx = gx + dx, ny = gy + dy;
                            if (nx < 0 || ny < 0 || nx >= gw || ny >= gh || wide[ny * gw + nx] || !changed[ny * gw + nx])
                                continue;
                            var k = ny * gw + nx;
                            r += bare[0][k];
                            gg += bare[1][k];
                            b2 += bare[2][k];
                            n++;
                        }
                    if (n > 0)
                    {
                        bare[0][g] = r / n;
                        bare[1][g] = gg / n;
                        bare[2][g] = b2 / n;
                    }
                }

            for (var pass = 0; pass < 60; pass++)
                for (var gy = 1; gy < gh - 1; gy++)
                    for (var gx = 1; gx < gw - 1; gx++)
                    {
                        var g = gy * gw + gx;
                        if (!wide[g])
                            continue;
                        // Only from the drawing's own lid (not the nose or fur it left as it was).
                        var n = 0;
                        double r = 0, gg = 0, b2 = 0;
                        foreach (var k in new[] { g - 1, g + 1, g - gw, g + gw })
                            if (changed[k])
                            {
                                r += bare[0][k];
                                gg += bare[1][k];
                                b2 += bare[2][k];
                                n++;
                            }
                        if (n == 0)
                            continue;
                        bare[0][g] = r / n;
                        bare[1][g] = gg / n;
                        bare[2][g] = b2 / n;
                    }

            eye.Art = new List<(int X, int Y, int I, byte[] Closed, double[] Bare)>(count);
            for (var gy = 0; gy < gh; gy++)
                for (var gx = 0; gx < gw; gx++)
                {
                    var g = gy * gw + gx;
                    if (!changed[g])
                        continue;
                    int x = x0 + gx, y = y0 + gy, i = Index(x, y, width, height, bottomUp);
                    eye.Art.Add((x, y, i, new[] { closed[i], closed[i + 1], closed[i + 2], closed[i + 3] },
                        new[] { bare[0][g], bare[1][g], bare[2][g] }));
                }
        }

        // Whether a point is no nearer any other eye than this one.
        private static bool Nearest(EyeShape eye, List<EyeShape> all, int x, int y)
        {
            var mine = Near(eye, x, y);
            foreach (var other in all)
                if (other != eye && Near(other, x, y) < mine)
                    return false;
            return true;
        }

        // How far a point is from an eye's middle, in eye radii.
        private static double Near(EyeShape eye, int x, int y)
        {
            double dx = (x - eye.Cx) / eye.Rx, dy = (y - eye.Cy) / eye.Ry;
            return dx * dx + dy * dy;
        }

        // Covers the eye with the fur around it. Where `keep` is given, only pixels with keep(x, y) > 0 are covered (that
        // much, up to 1), so a lowered lid leaves the lower eye showing.
        private static void Fill(byte[] pixels, int width, int height, bool bottomUp, EyeShape eye, Func<int, int, double> keep)
        {
            if (eye.Art != null)
            {
                // The drawn closed eye's bare lid, down to the lid's line.
                foreach (var a in eye.Art)
                {
                    var cover = keep == null ? 1 : Math.Max(0, Math.Min(1, keep(a.X, a.Y)));
                    if (cover <= 0)
                        continue;
                    for (var ch = 0; ch < 3; ch++)
                        pixels[a.I + ch] = Mix(pixels[a.I + ch], a.Bare[ch], cover);
                }

                return;
            }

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
                // A fully closed eye's lower half turns to the fur under it.
                var low = keep != null || !eye.Under || eye.LidAll[k] == null ? 0 : Math.Max(0, Math.Min(1, ((y - eye.Cy) / eye.Ry - .2) / .5));
                low = low * low * (3 - 2 * low);
                for (var ch = 0; ch < 3; ch++)
                    pixels[i + ch] = Mix(pixels[i + ch], (eye.Lid[k][ch] * (1 - low) + eye.LidAll[k][ch] * low) * shade, cover);
            }
        }

        // Works out the lid's pixels and colours from the pose as drawn.
        private static void PrepareLid(byte[] pixels, int width, int height, bool bottomUp, EyeShape eye)
        {
            var region = new List<(int X, int Y, double Cover)>();
            ForEachIn(eye, width, height, (x, y, cover) => region.Add((x, y, cover)));
            eye.Region = region;
            eye.Lid = new double[region.Count][];
            eye.LidAll = new double[region.Count][];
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

            x0 = Math.Max(0, x0 - 6);
            y0 = Math.Max(0, y0 - 6);
            x1 = Math.Min(width - 1, x1 + 6);
            y1 = Math.Min(height - 1, y1 + 6);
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

            // The main fur colour above the eye, where a lid comes from (two-means over the upper rim, the larger group):
            // what the lid is painted from and a brow drawn against.
            var fur = new List<double[]>();
            foreach (var p in ring)
                if (p.Y < -.2 && Distance(p.C, Plane(model, p.X, p.Y)) <= limit)
                    fur.Add(p.C);
            if (fur.Count < 6)
                foreach (var p in ring)
                    if (Distance(p.C, Plane(model, p.X, p.Y)) <= limit)
                        fur.Add(p.C);
            var main = Dominant(fur) ?? Plane(model, 0, 0);
            eye.LidColour = main;
            var outlineShows = Math.Abs(Luma(main) - Luma(eye.Ink)) > 60;
            if (!outlineShows)
                eye.Line = LineOn(main);

            var field = new double[3][];
            for (var ch = 0; ch < 3; ch++)
                field[ch] = new double[gw * gh];
            // How far each pixel is from the eye (steps), to seed from fur a few pixels out: right at the eye's edge
            // the drawing has its outline's soft edge and the shadow around it.
            var steps = new int[gw * gh];
            var queue = new Queue<int>();
            for (var g = 0; g < steps.Length; g++)
            {
                steps[g] = inside[g] ? 0 : int.MaxValue;
                if (inside[g])
                    queue.Enqueue(g);
            }

            while (queue.Count > 0)
            {
                var g = queue.Dequeue();
                int gx = g % gw, gy = g / gw;
                foreach (var n in new[] { gx > 0 ? g - 1 : -1, gx < gw - 1 ? g + 1 : -1, gy > 0 ? g - gw : -1, gy < gh - 1 ? g + gw : -1 })
                    if (n >= 0 && steps[n] == int.MaxValue)
                    {
                        steps[n] = steps[g] + 1;
                        queue.Enqueue(n);
                    }
            }

            var touching = new List<(int G, int X, int Y, double[] C)>();
            for (var gy = 0; gy < gh; gy++)
                for (var gx = 0; gx < gw; gx++)
                {
                    int x = gx + x0, y = gy + y0, g = gy * gw + gx;
                    if (inside[g])
                        continue;
                    var plane = Plane(model, (x - eye.Cx) / eye.Rx, (y - eye.Cy) / eye.Ry);
                    var c = plane;
                    var drawn = Sample(pixels, width, height, bottomUp, x, y, out var actual) && Distance(actual, plane) <= limit * 1.5;
                    if (drawn)
                        c = actual;
                    for (var ch = 0; ch < 3; ch++)
                        field[ch][g] = c[ch];
                    // Only fur as drawn seeds the lid, not the shading guessed where the drawing strays from it.
                    if (!drawn)
                        continue;
                    // Rim pixels a few steps out seed it, except the eye's own outline (on fur lighter than it), which
                    // would streak dark spikes across the lid.
                    if (outlineShows && Distance(c, eye.Ink) < 50)
                        continue;
                    if (steps[g] >= 3 && steps[g] <= 5)
                        touching.Add((g, gx, gy, c));
                }

            // The lid is painted in the fur that rings the eye: where it rings in two colours, the darker of them if it
            // takes a fair share of the ring (the eye sits in a mask, a patch, dark fur by a blaze or the chest), else the
            // larger. Fur of the other colour touching it (a blaze's edge, the chest, the pale forehead above a mask) is
            // left out, as it would smear across the lid. A breed may name the spot to take it from instead.
            var colours = touching.ConvertAll(t => t.C);
            var lidMain = main;
            var near = 60.0;
            double[] other = null;
            if (eye.LidSpot)
            {
                var spot = new List<double[]>();
                int sx = (int)Math.Round(eye.Cx + eye.LidX * eye.Rx * (eye.Side == 0 ? 1 : eye.Side)),
                    sy = (int)Math.Round(eye.Cy + eye.LidY * eye.Ry);
                for (var y = sy - 3; y <= sy + 3; y++)
                    for (var x = sx - 3; x <= sx + 3; x++)
                        if (Sample(pixels, width, height, bottomUp, x, y, out var c))
                            spot.Add(c);
                lidMain = Mode(spot) ?? main;
                near = 45;
                var groups = eye.Split ? TwoMeans(colours) : null;
                if (groups != null)
                {
                    var (a, _, b, _) = groups.Value;
                    var far = Distance(a, lidMain) > Distance(b, lidMain) ? a : b;
                    if (Distance(far, lidMain) >= 24)
                        other = Mode(colours.FindAll(c => Distance(c, far) < Distance(c, lidMain)));
                }
            }
            else
            {
                var groups = TwoMeans(colours);
                if (groups != null)
                {
                    var (a, na, b, nb) = groups.Value;
                    var pick = Distance(a, b) < 24 ? null : Luma(a) <= Luma(b) ? (na >= (na + nb) * .25 ? a : b) : (nb >= (na + nb) * .25 ? b : a);
                    // The group's commonest colour: the fur's own flat colour, where its average would be pulled toward
                    // the other colour by the soft edge between them.
                    var members = new List<double[]>();
                    foreach (var c in colours)
                        if (pick == null || Distance(c, pick) <= Distance(c, pick == a ? b : a))
                            members.Add(c);
                    lidMain = Mode(members) ?? lidMain;
                    if (eye.Split && pick != null)
                    {
                        var rest = colours.FindAll(c => !members.Contains(c));
                        other = Mode(rest);
                    }
                }
            }

            eye.LidColour = lidMain;
            // Lash lines in the outline's colour, or on fur too close to it for that to show, a shade of the fur (darker
            // on mid-tone and brown fur, lighter on grey and black fur). On an eye between two patches, the outline's colour if either
            // is light enough for it to show.
            eye.Line = Math.Abs(Luma(lidMain) - Luma(eye.Ink)) > 60 || (other != null && Math.Abs(Luma(other) - Luma(eye.Ink)) > 60)
                ? null : LineOn(lidMain);
            // Seeded from fur close to that colour (not a lighter glow drawn round the eye), or if too little is, from
            // its wider run.
            var rim = new List<(int G, int X, int Y, double[] C)>();
            foreach (var limitTo in eye.LidSpot ? new[] { 20.0, 35.0, near } : new[] { 35.0, near })
            {
                rim.Clear();
                foreach (var t in touching)
                    if (Distance(t.C, lidMain) <= limitTo || (other != null && Distance(t.C, other) <= limitTo))
                        rim.Add(t);
                if (rim.Count >= touching.Count / 4)
                    break;
            }

            // Each covered pixel is a blend of the rim fur, the nearer the more (inverse square distance), so the fur's
            // own shading carries on across the eye smoothly, with no streaks from single rim pixels. And beside it, a
            // blend of the fur all round the eye, whatever its colour: a fully closed eye's lower half turns to what lies
            // under it (a white muzzle, a cheek's blush) rather than carrying the lid's colour down over it.
            var all = new double[3][];
            for (var ch = 0; ch < 3; ch++)
                all[ch] = (double[])field[ch].Clone();
            // A cheek's blush stays on the cheek: it is redder than the fur by more than the fur's own run.
            var plain = touching.FindAll(t => !(t.C[0] - t.C[1] > lidMain[0] - lidMain[1] + 22 && t.C[0] - t.C[1] > 28));
            Blend(rim, plain, inside, gw, gh, field, all);

            for (var sweep = 0; sweep < 6; sweep++)
                for (var gy = 1; gy < gh - 1; gy++)
                    for (var gx = 1; gx < gw - 1; gx++)
                    {
                        var g = gy * gw + gx;
                        if (!inside[g])
                            continue;
                        for (var ch = 0; ch < 3; ch++)
                        {
                            var f = all[ch];
                            f[g] += .9 * ((f[g - 1] + f[g + 1] + f[g - gw] + f[g + gw]) / 4 - f[g]);
                        }
                    }

            // Where the fur round it is in two colours, each pixel takes one or the other with a clean edge between, as
            // the drawing has it, not a smudge of both.
            var plainColours = plain.ConvertAll(t => t.C);
            var two = TwoMeans(plainColours);
            if (two != null && Distance(two.Value.Item1, two.Value.Item3) >= 24)
            {
                var ga = Mode(plainColours.FindAll(c => Distance(c, two.Value.Item1) <= Distance(c, two.Value.Item3))) ?? two.Value.Item1;
                var gb = Mode(plainColours.FindAll(c => Distance(c, two.Value.Item1) > Distance(c, two.Value.Item3))) ?? two.Value.Item3;
                double[] axis = { gb[0] - ga[0], gb[1] - ga[1], gb[2] - ga[2] };
                var span = axis[0] * axis[0] + axis[1] * axis[1] + axis[2] * axis[2];
                for (var g = 0; g < gw * gh; g++)
                    if (inside[g] && span > 0)
                    {
                        var t = 0.0;
                        for (var ch = 0; ch < 3; ch++)
                            t += (all[ch][g] - ga[ch]) * axis[ch];
                        t = Math.Max(0, Math.Min(1, t / span));
                        var u = Math.Max(0, Math.Min(1, (t - .4) / .2));
                        u = u * u * (3 - 2 * u);
                        for (var ch = 0; ch < 3; ch++)
                        {
                            var off = all[ch][g] - (ga[ch] + t * axis[ch]);
                            all[ch][g] = ga[ch] + u * axis[ch] + off * .3;
                        }
                    }
            }

            // A few light sweeps soften the seams between the rim's pixels just enough to take off the jaggies: a patch's
            // edge carries on across the closed eye as a clean line, as an artist would draw it, not a smudge of both.
            var sweeps = 6;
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
                            f[g] += .9 * (mean - f[g]);
                        }
                    }

            // On an eye between two patches the blend of the two is pulled apart into a clean edge across the lid, as an
            // artist would draw it, not a soft smudge of both.
            if (other != null)
            {
                double[] axis = { other[0] - lidMain[0], other[1] - lidMain[1], other[2] - lidMain[2] };
                var span = axis[0] * axis[0] + axis[1] * axis[1] + axis[2] * axis[2];
                for (var g = 0; g < gw * gh; g++)
                    if (inside[g] && span > 0)
                    {
                        var t = 0.0;
                        for (var ch = 0; ch < 3; ch++)
                            t += (field[ch][g] - lidMain[ch]) * axis[ch];
                        t = Math.Max(0, Math.Min(1, t / span));
                        var u = Math.Max(0, Math.Min(1, (t - .4) / .2));
                        u = u * u * (3 - 2 * u);
                        // Off the line between the two (a blush's pink) is mostly dropped too: a cheek's blush does
                        // not run up over a closed eye.
                        for (var ch = 0; ch < 3; ch++)
                        {
                            var off = field[ch][g] - (lidMain[ch] + t * axis[ch]);
                            field[ch][g] = lidMain[ch] + u * axis[ch] + off * .1;
                        }
                    }
            }

            // Where the breed names the fur to take the lid from, the lid leans to it: the rim right round such an eye
            // is often a lighter glow drawn there, which would show as a pale disc.
            if (eye.LidSpot)
                for (var g = 0; g < gw * gh; g++)
                    if (inside[g])
                    {
                        var here = new[] { field[0][g], field[1][g], field[2][g] };
                        var to = other != null && Distance(here, other) < Distance(here, lidMain) ? other : lidMain;
                        for (var ch = 0; ch < 3; ch++)
                            field[ch][g] = field[ch][g] * .4 + to[ch] * .6;
                    }

            // The fur's grain, so a lid on speckled or brushed fur is not a flat smooth patch: each covered pixel takes
            // the fine detail (the pixel less its neighbours' average) of a rim pixel picked by its position. On smooth
            // fur that detail is nothing. Detail far beyond the usual (a patch's edge) is left out.
            var grain = new List<double[]>();
            foreach (var (_, rx, ry, _) in rim)
            {
                int x = rx + x0, y = ry + y0;
                if (!Sample(pixels, width, height, bottomUp, x, y, out var c))
                    continue;
                double[] sum = { 0, 0, 0 };
                var n = 0;
                for (var dy = -1; dy <= 1; dy++)
                    for (var dx = -1; dx <= 1; dx++)
                        if ((dx != 0 || dy != 0) && Sample(pixels, width, height, bottomUp, x + dx, y + dy, out var nc))
                        {
                            for (var ch = 0; ch < 3; ch++)
                                sum[ch] += nc[ch];
                            n++;
                        }
                if (n == 8)
                    grain.Add(new[] { c[0] - sum[0] / 8, c[1] - sum[1] / 8, c[2] - sum[2] / 8 });
            }

            if (grain.Count >= 8)
            {
                var sizes = grain.ConvertAll(d => Math.Abs(Luma(d)));
                sizes.Sort();
                var cap = sizes[sizes.Count / 2] * 3 + 4;
                grain.RemoveAll(d => Math.Abs(Luma(d)) > cap);
            }

            for (var k = 0; k < region.Count; k++)
            {
                var g = (region[k].Y - y0) * gw + (region[k].X - x0);
                var detail = grain.Count >= 8 ? grain[(int)((uint)(region[k].X * 73856093 ^ region[k].Y * 19349663) % (uint)grain.Count)] : null;
                eye.Lid[k] = new double[3];
                eye.LidAll[k] = new double[3];
                for (var ch = 0; ch < 3; ch++)
                {
                    eye.Lid[k][ch] = Math.Max(0, Math.Min(255, field[ch][g] + (detail == null ? 0 : detail[ch])));
                    eye.LidAll[k][ch] = Math.Max(0, Math.Min(255, all[ch][g] + (detail == null ? 0 : detail[ch])));
                }
            }
        }

        // Fills each pixel inside the eye with a blend of the fur points round it, the nearer the more (inverse square
        // distance): of `rim` into `lid`, and of `around` into `under` (both in the same order, and mostly the same
        // points). Every pixel looks at every point, up to 8 million steps for a kitten's eye, so the points are laid out
        // flat and walked once by index: a foreach over each list took most of the second that a coat change froze the
        // web build for.
        private static void Blend(List<(int G, int X, int Y, double[] C)> rim, List<(int G, int X, int Y, double[] C)> around,
            bool[] inside, int gw, int gh, double[][] lid, double[][] under)
        {
            // The points of either list, in their order (by position), and which list each is in.
            var most = rim.Count + around.Count;
            int[] px = new int[most], py = new int[most];
            double[] pr = new double[most], pg = new double[most], pb = new double[most];
            bool[] inRim = new bool[most], inAround = new bool[most];
            var count = 0;
            for (int a = 0, b = 0; a < rim.Count || b < around.Count; count++)
            {
                int fromRim = a < rim.Count ? rim[a].G : int.MaxValue, fromAround = b < around.Count ? around[b].G : int.MaxValue;
                inRim[count] = fromRim <= fromAround;
                inAround[count] = fromAround <= fromRim;
                var point = inRim[count] ? rim[a] : around[b];
                if (inRim[count])
                    a++;
                if (inAround[count])
                    b++;
                px[count] = point.X;
                py[count] = point.Y;
                pr[count] = point.C[0];
                pg[count] = point.C[1];
                pb[count] = point.C[2];
            }

            for (var gy = 0; gy < gh; gy++)
                for (var gx = 0; gx < gw; gx++)
                {
                    var g = gy * gw + gx;
                    if (!inside[g])
                        continue;
                    double rimTotal = 0, rimR = 0, rimG = 0, rimB = 0, total = 0, sumR = 0, sumG = 0, sumB = 0;
                    for (var k = 0; k < count; k++)
                    {
                        int dx = px[k] - gx, dy = py[k] - gy;
                        double d = dx * dx + dy * dy;
                        var weight = 1 / (d * d + 1);
                        double r = weight * pr[k], gg = weight * pg[k], b = weight * pb[k];
                        if (inRim[k])
                        {
                            rimTotal += weight;
                            rimR += r;
                            rimG += gg;
                            rimB += b;
                        }

                        if (inAround[k])
                        {
                            total += weight;
                            sumR += r;
                            sumG += gg;
                            sumB += b;
                        }
                    }

                    if (rimTotal > 0)
                    {
                        lid[0][g] = rimR / rimTotal;
                        lid[1][g] = rimG / rimTotal;
                        lid[2][g] = rimB / rimTotal;
                    }

                    if (total > 0)
                    {
                        under[0][g] = sumR / total;
                        under[1][g] = sumG / total;
                        under[2][g] = sumB / total;
                    }
                }
        }

        // The main colour of a set of fur samples: split in two by colour (two-means from the darkest and lightest),
        // and the larger group's average.
        private static double[] Dominant(List<double[]> samples)
        {
            var groups = TwoMeans(samples);
            if (groups == null)
                return null;
            var (a, na, b, nb) = groups.Value;
            // Two near-equal groups of nearly the same colour are one: their average.
            if (Distance(a, b) < 24)
                return new[] { (a[0] * na + b[0] * nb) / (na + nb), (a[1] * na + b[1] * nb) / (na + nb), (a[2] * na + b[2] * nb) / (na + nb) };
            return na >= nb ? a : b;
        }

        // Fur samples split in two by colour (two-means from the darkest and lightest): each group's average and size.
        private static (double[] A, int NA, double[] B, int NB)? TwoMeans(List<double[]> samples)
        {
            if (samples.Count == 0)
                return null;
            double[] a = samples[0], b = samples[0];
            foreach (var c in samples)
            {
                if (Luma(c) < Luma(a))
                    a = c;
                if (Luma(c) > Luma(b))
                    b = c;
            }

            a = (double[])a.Clone();
            b = (double[])b.Clone();
            int na = 0, nb = 0;
            for (var pass = 0; pass < 8; pass++)
            {
                var sa = new double[3];
                var sb = new double[3];
                na = nb = 0;
                foreach (var c in samples)
                {
                    var toA = Distance(c, a) <= Distance(c, b);
                    var sum = toA ? sa : sb;
                    for (var ch = 0; ch < 3; ch++)
                        sum[ch] += c[ch];
                    if (toA)
                        na++;
                    else
                        nb++;
                }

                for (var ch = 0; ch < 3; ch++)
                {
                    if (na > 0)
                        a[ch] = sa[ch] / na;
                    if (nb > 0)
                        b[ch] = sb[ch] / nb;
                }
            }

            return (a, na, b, nb);
        }

        // The commonest colour among samples (binned, then that bin's average): the fur's own flat colour, where an
        // average would be pulled toward an ear, a blush or the shadow next to it.
        private static double[] Mode(List<double[]> samples)
        {
            var bins = new Dictionary<int, (int N, double R, double G, double B)>();
            foreach (var c in samples)
            {
                var key = ((int)c[0] >> 4) << 8 | ((int)c[1] >> 4) << 4 | ((int)c[2] >> 4);
                bins.TryGetValue(key, out var bin);
                bins[key] = (bin.N + 1, bin.R + c[0], bin.G + c[1], bin.B + c[2]);
            }

            var best = (N: 0, R: 0.0, G: 0.0, B: 0.0);
            foreach (var bin in bins.Values)
                if (bin.N > best.N)
                    best = bin;
            return best.N == 0 ? null : new[] { best.R / best.N, best.G / best.N, best.B / best.N };
        }

        // A lash line on fur too close to the outline's colour for that to show: a darker shade on mid-tone or brown
        // fur (a pale line there reads as a smudge, a Seal point), a lighter one on grey and black fur.
        private static double[] LineOn(double[] fur) =>
            Luma(fur) >= DarkLineFrom || Math.Max(fur[0], Math.Max(fur[1], fur[2])) - Math.Min(fur[0], Math.Min(fur[1], fur[2])) >= BrownFrom
                ? Darker(fur) : Lighter(fur);

        private static double[] Darker(double[] c) => new[] { c[0] * .4, c[1] * .4, c[2] * .4 };

        private static double[] Lighter(double[] c) =>
            new[] { c[0] + (255 - c[0]) * .32, c[1] + (255 - c[1]) * .32, c[2] + (255 - c[2]) * .32 };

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
                        pixels[i + c] = Mix(pixels[i + c], (eye.ArtLine ?? eye.Line ?? eye.Ink)[c], ink);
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
