using System;
using System.Collections.Generic;
using System.Globalization;

namespace BAIby.Character
{
    // A part of a picture, in pixels from its top left.
    public readonly struct PictureBox
    {
        public PictureBox(int left, int top, int width, int height)
        {
            Left = left;
            Top = top;
            Width = width;
            Height = height;
        }

        public int Left { get; }
        public int Top { get; }
        public int Width { get; }
        public int Height { get; }
        public bool IsEmpty => Width <= 0 || Height <= 0;
    }

    // A picture in memory to paint on, for the postcards and presents of pet trips: RGBA bytes with straight alpha. Places on
    // it are measured in pixels from the top left, whichever way its rows are stored.
    public sealed class Picture
    {
        private const float Full = 255f;

        public Picture(int width, int height, PixelRowOrder order)
            : this(new byte[Math.Max(0, width) * Math.Max(0, height) * 4], width, height, order)
        {
        }

        public Picture(byte[] pixels, int width, int height, PixelRowOrder order)
        {
            if (pixels == null)
                throw new ArgumentNullException(nameof(pixels));
            if (width <= 0 || height <= 0 || pixels.Length != width * height * 4)
                throw new ArgumentException("A picture needs width x height RGBA bytes.", nameof(pixels));
            Pixels = pixels;
            Width = width;
            Height = height;
            Order = order;
        }

        public byte[] Pixels { get; }
        public int Width { get; }
        public int Height { get; }
        public PixelRowOrder Order { get; }
        public PictureBox All => new PictureBox(0, 0, Width, Height);

        // The index of a pixel's first byte.
        public int At(int x, int y) => ((Order == PixelRowOrder.BottomUp ? Height - 1 - y : y) * Width + x) * 4;

        // Paints one pixel over what is there: `cover` is how much of it the colour takes, 0 to 1.
        public void Dab(int x, int y, byte r, byte g, byte b, float cover)
        {
            if (x >= 0 && y >= 0 && x < Width && y < Height && cover > 0)
                Over(At(x, y), r, g, b, Math.Min(1, cover));
        }

        private void Over(int at, float r, float g, float b, float a)
        {
            var under = Pixels[at + 3] / Full * (1 - a);
            var all = a + under;
            if (all <= 0)
                return;
            float top = a / all, below = under / all;
            Pixels[at] = (byte)(r * top + Pixels[at] * below + .5f);
            Pixels[at + 1] = (byte)(g * top + Pixels[at + 1] * below + .5f);
            Pixels[at + 2] = (byte)(b * top + Pixels[at + 2] * below + .5f);
            Pixels[at + 3] = (byte)(all * Full + .5f);
        }

        // Lays a part of another picture on this one, pixel for pixel, with its corner at x, y.
        public void Lay(Picture from, PictureBox part, int x, int y)
        {
            RequirePart(from, part);
            int first = Math.Max(0, -x), last = Math.Min(part.Width, Width - x);
            for (var row = Math.Max(0, -y); row < part.Height && y + row < Height; row++)
            {
                int source = from.At(part.Left + first, part.Top + row), target = At(x + first, y + row);
                for (var column = first; column < last; column++, source += 4, target += 4)
                {
                    var a = from.Pixels[source + 3];
                    if (a == 0)
                        continue;
                    if (a == 255)
                        Buffer.BlockCopy(from.Pixels, source, Pixels, target, 4);
                    else
                        Over(target, from.Pixels[source], from.Pixels[source + 1], from.Pixels[source + 2], a / Full);
                }
            }
        }

        // Lays a part of another picture at any size and angle. The point `holdX`, `holdY` of the part (from its corner) goes to
        // x, y; `scale` is how many of these pixels one of its own takes; it is mirrored first when `flip`, then turned about
        // that point, clockwise for a positive `turn` in degrees.
        public void Stamp(Picture from, PictureBox part, double holdX, double holdY, double x, double y, double scale, double turn = 0,
            bool flip = false)
        {
            RequirePart(from, part);
            if (part.IsEmpty || !(scale > 0))
                return;

            double angle = turn * Math.PI / 180, cos = Math.Cos(angle), sin = Math.Sin(angle);
            double left = double.MaxValue, top = double.MaxValue, right = double.MinValue, bottom = double.MinValue;
            for (var corner = 0; corner < 4; corner++)
            {
                var u = ((corner & 1) == 0 ? -holdX : part.Width - holdX) * scale * (flip ? -1 : 1);
                var v = ((corner & 2) == 0 ? -holdY : part.Height - holdY) * scale;
                double cornerX = x + u * cos - v * sin, cornerY = y + u * sin + v * cos;
                left = Math.Min(left, cornerX);
                right = Math.Max(right, cornerX);
                top = Math.Min(top, cornerY);
                bottom = Math.Max(bottom, cornerY);
            }

            // Several looks at the part for each pixel when it shrinks, so that no thin line falls between two of them.
            var looks = scale >= .95 ? 1 : (int)Math.Min(4, Math.Ceiling(1 / scale));
            var share = 1f / (looks * looks);
            float acrossX = (float)(cos / scale * (flip ? -1 : 1)), acrossY = (float)(-sin / scale);
            float downX = (float)(sin / scale * (flip ? -1 : 1)), downY = (float)(cos / scale);
            int lastX = Math.Min(Width - 1, (int)Math.Ceiling(right)), lastY = Math.Min(Height - 1, (int)Math.Ceiling(bottom));
            for (var row = Math.Max(0, (int)Math.Floor(top) - 1); row <= lastY; row++)
            {
                for (var column = Math.Max(0, (int)Math.Floor(left) - 1); column <= lastX; column++)
                {
                    float r = 0, g = 0, b = 0, a = 0;
                    for (var look = 0; look < looks * looks; look++)
                    {
                        var dx = (float)(column + (look % looks + .5) / looks - x);
                        var dy = (float)(row + (look / looks + .5) / looks - y);
                        from.Look(part, (float)holdX + dx * acrossX + dy * downX - .5f, (float)holdY + dx * acrossY + dy * downY - .5f,
                            ref r, ref g, ref b, ref a);
                    }

                    if (a > .001f)
                        Over(At(column, row), r / a, g / a, b / a, Math.Min(1, a * share / Full));
                }
            }
        }

        // Adds the colour of a part at a point between its pixels, weighted by its alpha; clear outside the part.
        private void Look(PictureBox part, float x, float y, ref float r, ref float g, ref float b, ref float a)
        {
            if (x <= -1 || y <= -1 || x >= part.Width || y >= part.Height)
                return;
            int left = (int)Math.Floor(x), top = (int)Math.Floor(y);
            float right = x - left, down = y - top;
            for (var corner = 0; corner < 4; corner++)
            {
                int column = left + (corner & 1), row = top + (corner >> 1);
                if (column < 0 || row < 0 || column >= part.Width || row >= part.Height)
                    continue;
                var at = At(part.Left + column, part.Top + row);
                var alpha = Pixels[at + 3];
                if (alpha == 0)
                    continue;
                var weight = ((corner & 1) == 0 ? 1 - right : right) * (corner < 2 ? 1 - down : down) * alpha;
                r += Pixels[at] * weight;
                g += Pixels[at + 1] * weight;
                b += Pixels[at + 2] * weight;
                a += weight;
            }
        }

        // A flat ellipse with a clean edge, such as a pet's shadow on the ground.
        public void Shade(double x, double y, double across, double down, byte r, byte g, byte b, double strength) =>
            Round(x, y, across, down, r, g, b, far =>
                strength * Math.Max(0, Math.Min(1, (1 - far) * Math.Min(across, down) + .5)), 1 / Math.Max(1, Math.Min(across, down)));

        // A round light: strongest in the middle, gone at its edge.
        public void Glow(double x, double y, double radius, byte r, byte g, byte b) =>
            Round(x, y, radius, radius, r, g, b, far => far >= 1 ? 0 : far < .45 ? .95 - .5 * far / .45 : .45 * (1 - far) / .55, 0);

        private void Round(double x, double y, double across, double down, byte r, byte g, byte b, Func<double, double> cover, double margin)
        {
            if (!(across > 0) || !(down > 0))
                return;
            double reachX = across * (1 + margin), reachY = down * (1 + margin);
            int lastX = Math.Min(Width - 1, (int)Math.Ceiling(x + reachX)), lastY = Math.Min(Height - 1, (int)Math.Ceiling(y + reachY));
            for (var row = Math.Max(0, (int)Math.Floor(y - reachY)); row <= lastY; row++)
                for (var column = Math.Max(0, (int)Math.Floor(x - reachX)); column <= lastX; column++)
                {
                    double dx = (column + .5 - x) / across, dy = (row + .5 - y) / down;
                    var a = cover(Math.Sqrt(dx * dx + dy * dy));
                    if (a > 0)
                        Over(At(column, row), r, g, b, (float)Math.Min(1, a));
                }
        }

        // This picture made `times` smaller, each pixel the mean of the ones it stands for. A rest at the right or the bottom
        // that does not fill a pixel is left out.
        public Picture Shrunk(int times)
        {
            if (times < 1)
                throw new ArgumentOutOfRangeException(nameof(times));
            var small = new Picture(Math.Max(1, Width / times), Math.Max(1, Height / times), Order);
            int across = Math.Min(times, Width), down = Math.Min(times, Height);
            for (var y = 0; y < small.Height; y++)
                for (var x = 0; x < small.Width; x++)
                {
                    int r = 0, g = 0, b = 0, a = 0;
                    for (var row = 0; row < down; row++)
                    {
                        var at = At(x * times, y * times + row);
                        for (var column = 0; column < across; column++, at += 4)
                        {
                            var alpha = Pixels[at + 3];
                            r += Pixels[at] * alpha;
                            g += Pixels[at + 1] * alpha;
                            b += Pixels[at + 2] * alpha;
                            a += alpha;
                        }
                    }

                    if (a == 0)
                        continue;
                    var to = small.At(x, y);
                    small.Pixels[to] = (byte)((r + a / 2) / a);
                    small.Pixels[to + 1] = (byte)((g + a / 2) / a);
                    small.Pixels[to + 2] = (byte)((b + a / 2) / a);
                    small.Pixels[to + 3] = (byte)((a + across * down / 2) / (across * down));
                }

            return small;
        }

        // The smallest box around everything drawn in a part of the picture: its pixels more opaque than `above` of 255.
        public PictureBox Drawn(PictureBox part, int above = 40)
        {
            RequirePart(this, part);
            int left = part.Width, right = -1, top = part.Height, bottom = -1;
            for (var y = 0; y < part.Height; y++)
            {
                var at = At(part.Left, part.Top + y) + 3;
                for (var x = 0; x < part.Width; x++, at += 4)
                {
                    if (Pixels[at] <= above)
                        continue;
                    left = Math.Min(left, x);
                    right = Math.Max(right, x);
                    top = Math.Min(top, y);
                    bottom = y;
                }
            }

            return right < 0 ? default : new PictureBox(part.Left + left, part.Top + top, right - left + 1, bottom - top + 1);
        }

        private static void RequirePart(Picture picture, PictureBox part)
        {
            if (picture == null)
                throw new ArgumentNullException(nameof(picture));
            if (part.Left < 0 || part.Top < 0 || part.Left + part.Width > picture.Width || part.Top + part.Height > picture.Height)
                throw new ArgumentOutOfRangeException(nameof(part), "That part is not on the picture.");
        }
    }

    // Loose pictures packed side by side on one sheet, by name, and the point of each that it is held by.
    public sealed class PictureSheet
    {
        public readonly struct Piece
        {
            public Piece(PictureBox box, double holdX, double holdY)
            {
                Box = box;
                HoldX = holdX;
                HoldY = holdY;
            }

            public PictureBox Box { get; }
            public double HoldX { get; }
            public double HoldY { get; }
        }

        private readonly Dictionary<string, Piece> pieces;

        public PictureSheet(Picture picture, Dictionary<string, Piece> pieces)
        {
            Picture = picture ?? throw new ArgumentNullException(nameof(picture));
            this.pieces = pieces ?? throw new ArgumentNullException(nameof(pieces));
        }

        public Picture Picture { get; }

        public Piece this[string name] => pieces.TryGetValue(name, out var piece) ? piece :
            throw new KeyNotFoundException("There is no " + name + " on this sheet.");

        // One line for each piece: its name, its box (x y width height from the sheet's top left) and, after those, where in
        // the box it is held (its middle when left out). Lines that start with # are notes.
        public static Dictionary<string, Piece> Parse(string text)
        {
            var pieces = new Dictionary<string, Piece>(StringComparer.Ordinal);
            foreach (var raw in (text ?? string.Empty).Split('\n'))
            {
                var line = raw.Trim();
                if (line.Length == 0 || line[0] == '#')
                    continue;
                var parts = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length != 5 && parts.Length != 7)
                    throw new FormatException("A piece needs a name, a box and maybe the point it is held by: " + line);
                var n = new double[6];
                for (var i = 1; i < parts.Length; i++)
                    if (!double.TryParse(parts[i], NumberStyles.Float, CultureInfo.InvariantCulture, out n[i - 1]))
                        throw new FormatException("Not a number in: " + line);
                var box = new PictureBox((int)n[0], (int)n[1], (int)n[2], (int)n[3]);
                if (box.IsEmpty)
                    throw new FormatException("An empty piece: " + line);
                pieces[parts[0]] = parts.Length == 7 ? new Piece(box, n[4], n[5]) : new Piece(box, box.Width / 2.0, box.Height / 2.0);
            }

            return pieces;
        }
    }
}
