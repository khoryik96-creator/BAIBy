using System;

namespace BAIby.Character
{
    // A colour with straight alpha.
    internal readonly struct Tint
    {
        public Tint(int r, int g, int b, int a = 255)
        {
            R = (byte)r;
            G = (byte)g;
            B = (byte)b;
            A = (byte)a;
        }

        public readonly byte R, G, B, A;

        public static Tint Of(int rgb) => new Tint(rgb >> 16 & 255, rgb >> 8 & 255, rgb & 255);
        public static Tint Of(int rgb, int alpha) => new Tint(rgb >> 16 & 255, rgb >> 8 & 255, rgb & 255, alpha);
        public Tint Fade(int alpha) => new Tint(R, G, B, alpha);
        // How light it is, from 0 to 1.
        public float Light => (R * .299f + G * .587f + B * .114f) / 255;

        // A part of the way to another colour.
        public Tint To(Tint other, float part) => new Tint(Mix(R, other.R, part), Mix(G, other.G, part), Mix(B, other.B, part));

        // Towards white, or towards black for a negative amount.
        public Tint Tone(float amount) => To(amount > 0 ? new Tint(255, 255, 255) : new Tint(0, 0, 0), Math.Abs(amount));

        private static int Mix(byte from, byte to, float part) => (int)(from * (1 - part) + to * part + .5f);
    }

    // A small painting surface in plain C#: filled paths, round pens, gradients, clips and pictures, all with soft edges. It
    // follows the rules of a browser's canvas (places are measured from the top left; Save and Restore keep the transform, the
    // alpha and the clip), so a drawing made for one can be painted here. Rows are stored from the bottom, as textures are.
    internal sealed class PaintCanvas
    {
        private const float Error = .12f;
        private const uint Red = 0xFF00FF, Half = 0x800080;

        private struct State
        {
            public float A, B, C, D, E, F, Alpha;
            public int Clips;
        }

        // How much of each pixel a clip lets through, row by row; nothing shows outside a row's part or outside the rows.
        private sealed class Mask
        {
            public byte[] Cover;
            public int[] From, To;
            public int Top, Bottom;
        }

        private readonly int stride;
        private readonly uint[] pixels;
        private readonly float[] cover;
        private readonly int[] from, to;
        private readonly Outline outline = new Outline();
        private int top, bottom;

        private readonly State[] states = new State[32];
        private readonly Mask[] masks = new Mask[8];
        private int depth, clips;
        private float a = 1, b, c, d = 1, e, f;

        // What to paint with: one colour, or a gradient along a line in the transform of the moment it is painted.
        private readonly uint[] ramp = new uint[256];
        private readonly int[] rampAlpha = new int[256];
        private bool blends;
        private uint colour;
        private int colourAlpha;
        private float lineX, lineY, lineU, lineV;
        // In use while a shape is painted: the clip on this row, and the gradient's place and step.
        private long slide, slideX, slideY;

        public PaintCanvas(int width, int height)
        {
            Width = width;
            Height = height;
            stride = width + 2;
            pixels = new uint[width * height];
            cover = new float[stride * height];
            from = new int[height];
            to = new int[height];
            Rewind();
        }

        public int Width { get; }
        public int Height { get; }
        public float Alpha { get; set; } = 1;
        // Turns every colour that is used into the one painted (a palette coat), or null.
        public Func<Tint, Tint> Dye { get; set; }
        // Paint only where something is painted already, keeping its alpha.
        public bool OnlyOnTop { get; set; }

        public void Clear()
        {
            Array.Clear(pixels, 0, pixels.Length);
            (a, b, c, d, e, f) = (1, 0, 0, 1, 0, 0);
            Alpha = 1;
            depth = clips = 0;
            OnlyOnTop = false;
        }

        public void Save()
        {
            states[depth++] = new State { A = a, B = b, C = c, D = d, E = e, F = f, Alpha = Alpha, Clips = clips };
        }

        public void Restore()
        {
            var state = states[--depth];
            (a, b, c, d, e, f) = (state.A, state.B, state.C, state.D, state.E, state.F);
            Alpha = state.Alpha;
            clips = state.Clips;
        }

        public void Move(float x, float y)
        {
            e += a * x + c * y;
            f += b * x + d * y;
        }

        public void Turn(float radians)
        {
            float cos = MathF.Cos(radians), sin = MathF.Sin(radians);
            (a, b, c, d) = (a * cos + c * sin, b * cos + d * sin, c * cos - a * sin, d * cos - b * sin);
        }

        public void Scale(float across, float down)
        {
            a *= across;
            b *= across;
            c *= down;
            d *= down;
        }

        // Straight lines stay this close to a curve, in the units of the transform.
        public float Closeness => Error / Zoom;

        // How far down the canvas, in its pixels, a place lies as things are set now.
        public float Down(float x, float y) => b * x + d * y + f;
        private float Zoom => MathF.Max(1e-4f, MathF.Sqrt(MathF.Max(a * a + b * b, c * c + d * d)));

        public void Use(Tint tint)
        {
            tint = Dyed(tint);
            blends = false;
            colour = 0xFF000000 | (uint)(tint.B << 16 | tint.G << 8 | tint.R);
            colourAlpha = tint.A + (tint.A >> 7);
        }

        // A gradient from one place to another, its colours evenly spread.
        public void Use(float x, float y, float u, float v, Tint one, Tint two)
        {
            Along(x, y, u, v);
            Ramp(0, 255, one, two);
        }

        public void Use(float x, float y, float u, float v, Tint one, Tint two, Tint three, float middle = .5f)
        {
            Along(x, y, u, v);
            var at = (int)(middle * 255 + .5f);
            Ramp(0, at, one, two);
            Ramp(at, 255, two, three);
        }

        public void Use(float x, float y, float u, float v, Tint one, Tint two, Tint three, Tint four)
        {
            Along(x, y, u, v);
            Ramp(0, 85, one, two);
            Ramp(85, 170, two, three);
            Ramp(170, 255, three, four);
        }

        public void Use(float x, float y, float u, float v, Tint one, Tint two, Tint three, Tint four, Tint five)
        {
            Along(x, y, u, v);
            Ramp(0, 64, one, two);
            Ramp(64, 128, two, three);
            Ramp(128, 191, three, four);
            Ramp(191, 255, four, five);
        }

        private Tint Dyed(Tint tint) => Dye == null ? tint : Dye(tint);

        private void Along(float x, float y, float u, float v)
        {
            blends = true;
            (lineX, lineY, lineU, lineV) = (x, y, u, v);
        }

        private void Ramp(int first, int last, Tint one, Tint two)
        {
            const int Whole = 1 << 16;
            (one, two) = (Dyed(one), Dyed(two));
            int parts = Math.Max(1, last - first);
            int r = one.R * Whole + Whole / 2, g = one.G * Whole + Whole / 2, blue = one.B * Whole + Whole / 2, alpha = one.A * Whole + Whole / 2;
            int r1 = (two.R - one.R) * Whole / parts, g1 = (two.G - one.G) * Whole / parts;
            int b1 = (two.B - one.B) * Whole / parts, a1 = (two.A - one.A) * Whole / parts;
            for (var i = first; i <= last; i++)
            {
                ramp[i] = 0xFF000000 | (uint)(blue & 0xFF0000 | g >> 8 & 0xFF00 | r >> 16);
                rampAlpha[i] = (alpha >> 16) + (alpha >> 23);
                r += r1;
                g += g1;
                blue += b1;
                alpha += a1;
            }
        }

        public void Fill(PaintPath path) => Fill(Flat(path));
        public void Stroke(PaintPath path, float width) => Stroke(Flat(path), width);
        public void Clip(PaintPath path) => Clip(Flat(path));

        public void Fill(PaintPath path, Tint tint)
        {
            Use(tint);
            Fill(Flat(path));
        }

        public void Stroke(PaintPath path, float width, Tint tint)
        {
            Use(tint);
            Stroke(Flat(path), width);
        }

        private Outline Flat(PaintPath path)
        {
            path.Flatten(outline.Clear(), Closeness);
            return outline;
        }

        public void Fill(Outline shape)
        {
            Shape(shape);
            Paint(null);
        }

        public void Stroke(Outline line, float width)
        {
            Pen(line, width / 2);
            Paint(null);
        }

        public void Clip(Outline shape)
        {
            Shape(shape);
            Paint(NextMask());
        }

        // Lets through only what a round pen of this width would paint along the line.
        public void ClipStroke(Outline line, float width)
        {
            Pen(line, width / 2);
            Paint(NextMask());
        }

        private Mask NextMask()
        {
            var mask = masks[clips];
            if (mask == null)
                masks[clips] = mask = new Mask { Cover = new byte[Width * Height], From = new int[Height], To = new int[Height] };
            return mask;
        }

        // ---- Shapes and pens to edges -------------------------------------------------------------------------------------

        private void Shape(Outline shape)
        {
            for (var loop = 0; loop < shape.Loops; loop++)
            {
                int first = shape.From(loop), last = shape.To(loop) - 1;
                PenDown(shape.X[first], shape.Y[first]);
                for (var i = first + 1; i <= last; i++)
                    PenTo(shape.X[i], shape.Y[i]);
                PenUp();
            }
        }

        private float penX, penY, startX, startY;

        private void PenDown(float x, float y)
        {
            startX = penX = a * x + c * y + e;
            startY = penY = b * x + d * y + f;
        }

        private void PenTo(float x, float y)
        {
            float u = a * x + c * y + e, v = b * x + d * y + f;
            Edge(penX, penY, u, v);
            penX = u;
            penY = v;
        }

        private void PenUp() => Edge(penX, penY, startX, startY);

        // The two sides of a line as a round pen draws it, half its width away.
        private void Pen(Outline line, float half)
        {
            var arc = MathF.Sqrt(8 * Error / MathF.Max(Error * 2, half * Zoom));
            for (var loop = 0; loop < line.Loops; loop++)
            {
                int first = line.From(loop), last = line.To(loop) - 1;
                // Points in one place give no direction: a closed loop's last point is often its first again.
                while (last > first && Same(line, first, last) && line.IsShut(loop))
                    last--;
                if (Side(line, first, last, 1, line.IsShut(loop), half, arc, true))
                    Side(line, last, first, -1, line.IsShut(loop), half, arc, line.IsShut(loop));
                else
                    Dot(line.X[first], line.Y[first], half, arc);
                PenUp();
            }
        }

        private static bool Same(Outline line, int i, int j) =>
            MathF.Abs(line.X[i] - line.X[j]) + MathF.Abs(line.Y[i] - line.Y[j]) < 1e-3f;

        // Along one side of the line, with a round cap at its end unless it is closed. False when it goes nowhere.
        private bool Side(Outline line, int first, int last, int step, bool shut, float half, float arc, bool lift)
        {
            float px = line.X[first], py = line.Y[first], nx = 0, ny = 0, firstX = 0, firstY = 0;
            var moved = false;
            var count = (last - first) * step + (shut ? 1 : 0);
            for (var i = 1; i <= count; i++)
            {
                var at = shut && i == count ? first : first + i * step;
                float qx = line.X[at], qy = line.Y[at], ux = qx - px, uy = qy - py, length = MathF.Sqrt(ux * ux + uy * uy);
                if (length < 1e-3f)
                    continue;
                float mx = uy / length * half, my = -ux / length * half;
                if (moved)
                {
                    Joint(px, py, nx, ny, mx, my, arc);
                }
                else
                {
                    if (lift)
                    {
                        if (step < 0)
                            PenUp();
                        PenDown(px + mx, py + my);
                    }

                    firstX = mx;
                    firstY = my;
                    moved = true;
                }

                PenTo(qx + mx, qy + my);
                (px, py, nx, ny) = (qx, qy, mx, my);
            }

            if (!moved)
                return false;
            if (shut)
                Joint(px, py, nx, ny, firstX, firstY, arc);
            else
                Round(px, py, nx, ny, -nx, -ny, arc);
            return true;
        }

        // From one side piece to the next round a corner: an arc outside, straight over inside.
        private void Joint(float x, float y, float nx, float ny, float mx, float my, float arc)
        {
            float square = nx * nx + ny * ny, along = nx * mx + ny * my, across = nx * my - ny * mx;
            if (along > square * (1 - arc * arc / 2))
            {
                PenTo(x + mx, y + my);
            }
            else if (across > 0)
            {
                Round(x, y, nx, ny, mx, my, arc);
            }
            else
            {
                PenTo(x, y);
                PenTo(x + mx, y + my);
            }
        }

        private void Round(float x, float y, float nx, float ny, float mx, float my, float arc)
        {
            var angle = MathF.Atan2(nx * my - ny * mx, nx * mx + ny * my);
            if (angle <= 0)
                angle += 2 * MathF.PI;
            var parts = Math.Max(1, (int)MathF.Ceiling(angle / arc));
            float cos = MathF.Cos(angle / parts), sin = MathF.Sin(angle / parts);
            for (var i = 1; i < parts; i++)
            {
                (nx, ny) = (nx * cos - ny * sin, nx * sin + ny * cos);
                PenTo(x + nx, y + ny);
            }

            PenTo(x + mx, y + my);
        }

        private void Dot(float x, float y, float half, float arc)
        {
            PenDown(x + half, y);
            Round(x, y, half, 0, -half, 0, arc);
            Round(x, y, -half, 0, half, 0, arc);
        }

        // ---- Edges to cover -----------------------------------------------------------------------------------------------

        private void Rewind()
        {
            for (var y = 0; y < Height; y++)
            {
                from[y] = int.MaxValue;
                to[y] = 0;
            }

            top = Height;
            bottom = 0;
        }

        // Adds one edge: each cell holds the change of cover from the pixel before it, so that adding up a row gives how much of
        // every pixel lies inside the shape (more than once where it lies over itself).
        private void Edge(float x0, float y0, float x1, float y1)
        {
            if (y0 == y1)
                return;
            float way = 1;
            if (y0 > y1)
            {
                (x0, y0, x1, y1) = (x1, y1, x0, y0);
                way = -1;
            }

            if (y1 <= 0 || y0 >= Height)
                return;
            var slope = (x1 - x0) / (y1 - y0);
            if (y0 < 0)
            {
                x0 -= y0 * slope;
                y0 = 0;
            }

            if (y1 > Height)
                y1 = Height;
            int row = (int)y0, last = (int)MathF.Ceiling(y1);
            if (row < top)
                top = row;
            if (last > bottom)
                bottom = last;
            for (var x = x0; row < last; row++)
            {
                float high = row > y0 ? row : y0, low = row + 1 < y1 ? row + 1 : y1, part = low - high;
                float next = x + slope * part, tall = part * way;
                float left = x < next ? x : next, right = x < next ? next : x;
                x = next;
                left = left < 0 ? 0 : left > Width ? Width : left;
                right = right < 0 ? 0 : right > Width ? Width : right;
                int l = (int)left, r = (int)right, at = row * stride + l;
                if (l < from[row])
                    from[row] = l;
                if (r + 2 > to[row])
                    to[row] = r + 2;
                if (l == r)
                {
                    var middle = (left + right) * .5f - l;
                    cover[at] += tall * (1 - middle);
                    cover[at + 1] += tall * middle;
                    continue;
                }

                float steep = 1 / (right - left), start = 1 - (left - l), end = right - r;
                float one = .5f * steep * start * start, rest = .5f * steep * end * end;
                cover[at] += tall * one;
                if (r == l + 1)
                {
                    cover[at + 1] += tall * (1 - one - rest);
                }
                else
                {
                    var two = steep * (start + .5f);
                    cover[at + 1] += tall * (two - one);
                    for (var i = 2; i < r - l; i++)
                        cover[at + i] += tall * steep;
                    cover[at + r - l] += tall * (1 - two - (r - l - 2) * steep - rest);
                }

                cover[at + r - l + 1] += tall * rest;
            }
        }

        // Paints what the edges enclose, or keeps it as a clip within the present one.
        private void Paint(Mask into)
        {
            var clip = clips > 0 ? masks[clips - 1] : null;
            if (into != null)
            {
                into.Top = Math.Max(top, clip?.Top ?? 0);
                into.Bottom = Math.Max(into.Top, Math.Min(bottom, clip?.Bottom ?? Height));
                clips++;
            }
            else if (blends)
            {
                Slide();
            }

            for (var y = top; y < bottom; y++)
            {
                int x = from[y], end = to[y], last = Math.Min(end, Width), row = y * stride;
                from[y] = int.MaxValue;
                to[y] = 0;
                int first = 0, stop = Width;
                byte[] through = null;
                if (clip != null)
                {
                    through = clip.Cover;
                    if (y >= clip.Top && y < clip.Bottom)
                        (first, stop) = (clip.From[y], clip.To[y]);
                    else
                        stop = 0;
                }

                if (into != null && y >= into.Top && y < into.Bottom)
                {
                    into.From[y] = Math.Min(stop, Math.Max(x, first));
                    into.To[y] = Math.Max(into.From[y], Math.Min(last, stop));
                }

                float sum = 0;
                while (x < last)
                {
                    var start = x;
                    sum += cover[row + x];
                    cover[row + x++] = 0;
                    while (x < last && cover[row + x] == 0)
                        x++;
                    int left = start < first ? first : start, right = x > stop ? stop : x;
                    if (left >= right)
                        continue;
                    var much = (int)((sum < 0 ? -sum : sum) * 256 + .5f);
                    if (much > 256)
                        much = 256;
                    if (into != null)
                        Keep(into.Cover, y * Width + left, right - left, much, through);
                    else if (much > 0)
                        Lay(y, left, right, much, through);
                }

                for (; x < end; x++)
                    cover[row + x] = 0;
            }

            top = Height;
            bottom = 0;
        }

        private static void Keep(byte[] mask, int at, int count, int much, byte[] through)
        {
            var end = at + count;
            var value = (byte)(much - (much >> 8));
            if (through == null || much == 0)
                for (; at < end; at++)
                    mask[at] = value;
            else
                for (; at < end; at++)
                    mask[at] = (byte)(through[at] * much >> 8);
        }

        // ---- Cover to pixels ----------------------------------------------------------------------------------------------

        // Where the gradient is at the first pixel and how it moves on, in 1/65536ths of a step of the ramp.
        private void Slide()
        {
            float dx = lineU - lineX, dy = lineV - lineY, square = MathF.Max(1e-9f, dx * dx + dy * dy), turn = a * d - b * c;
            float scale = 255 * 65536f / square;
            if (MathF.Abs(turn) < 1e-12f)
                turn = 1e-12f;
            // The place a pixel shows, seen in the transform: ((d X - c Y) / turn, (a Y - b X) / turn).
            float across = (dx * d - dy * b) / turn * scale, down = (dy * a - dx * c) / turn * scale;
            float x = (d * (.5f - e) - c * (.5f - f)) / turn - lineX, y = (a * (.5f - f) - b * (.5f - e)) / turn - lineY;
            slideX = (long)across;
            slideY = (long)down;
            slide = (long)((x * dx + y * dy) * scale) + 32768;
        }

        private void Lay(int y, int x, int end, int much, byte[] through)
        {
            int at = (Height - 1 - y) * Width + x, stop = at + end - x, mask = y * Width + x;
            var alpha = Alpha < 1 ? much * Math.Max(0, (int)(Alpha * 256 + .5f)) >> 8 : much;
            if (blends)
            {
                Blend(at, stop, slide + slideY * y + slideX * x, alpha, through, mask);
                return;
            }

            alpha = alpha * colourAlpha >> 8;
            if (alpha <= 0)
                return;
            if (OnlyOnTop)
            {
                for (; at < stop; at++, mask++)
                    pixels[at] = OnTop(pixels[at], colour, through == null ? alpha : alpha * Full(through[mask]) >> 8);
            }
            else if (through == null)
            {
                if (alpha == 256)
                {
                    for (; at < stop; at++)
                        pixels[at] = colour;
                    return;
                }

                uint red = colour & Red, green = colour >> 8 & Red, part = (uint)alpha;
                for (; at < stop; at++)
                {
                    uint under = pixels[at], r = under & Red, g = under >> 8 & Red;
                    r = r + ((red - r) * part + Half >> 8) & Red;
                    g = g + ((green - g) * part + Half >> 8) & Red;
                    pixels[at] = r | g << 8;
                }
            }
            else
            {
                for (; at < stop; at++, mask++)
                {
                    int open = through[mask];
                    if (open != 0)
                        pixels[at] = Over(pixels[at], colour, alpha * Full(open) >> 8);
                }
            }
        }

        private void Blend(int at, int stop, long place, int alpha, byte[] through, int mask)
        {
            // Past either end the ramp holds its last colour; the place is kept small enough to count on in 32 bits.
            var step = (int)Math.Max(-(1 << 24), Math.Min(1 << 24, slideX));
            var run = (int)Math.Max(-(1L << 30), Math.Min(1L << 30, place));
            var steady = step > -(1 << 20) && step < 1 << 20;
            for (; at < stop; at++, mask++)
            {
                var i = run >> 16;
                if ((uint)i > 255)
                    i = i < 0 ? 0 : 255;
                if (steady)
                    run += step;
                else
                    run = (int)Math.Max(-(1L << 30), Math.Min(1L << 30, place += slideX));
                var much = rampAlpha[i] * alpha >> 8;
                if (through != null)
                    much = much * Full(through[mask]) >> 8;
                if (much == 0)
                    continue;
                pixels[at] = OnlyOnTop ? OnTop(pixels[at], ramp[i], much) : much == 256 ? ramp[i] : Over(pixels[at], ramp[i], much);
            }
        }

        private static int Full(int open) => open + (open >> 7);

        // A colour laid over a pixel, both premultiplied: a step from the pixel to the full colour.
        private static uint Over(uint under, uint colour, int much)
        {
            uint r = under & Red, g = under >> 8 & Red, part = (uint)much;
            r = r + (((colour & Red) - r) * part + Half >> 8) & Red;
            g = g + (((colour >> 8 & Red) - g) * part + Half >> 8) & Red;
            return r | g << 8;
        }

        private static uint OnTop(uint under, uint colour, int much)
        {
            var held = under >> 24;
            held += held >> 7;
            uint r = (colour & Red) * held + Half >> 8 & Red, g = (colour >> 8 & Red) * held + Half >> 8 & Red;
            return Over(under, r | g << 8, much) & 0xFFFFFF | under & 0xFF000000;
        }

        // ---- Pictures -----------------------------------------------------------------------------------------------------

        // Lays another canvas on this one with its corner at x, y, stretched to the size given.
        public void Picture(PaintCanvas from, float x, float y, float width, float height)
        {
            var clip = clips > 0 ? masks[clips - 1] : null;
            // From this canvas's pixels back to the picture's.
            float sx = width / from.Width, sy = height / from.Height, turn = a * d - b * c;
            if (MathF.Abs(turn * sx * sy) < 1e-9f)
                return;
            float ux = d / turn / sx, uy = -c / turn / sx, vx = -b / turn / sy, vy = a / turn / sy;
            float left = float.MaxValue, right = 0, high = float.MaxValue, low = 0;
            for (var i = 0; i < 4; i++)
            {
                float px = x + (i & 1) * width, py = y + (i >> 1) * height, qx = a * px + c * py + e, qy = b * px + d * py + f;
                left = MathF.Min(left, qx);
                right = MathF.Max(right, qx);
                high = MathF.Min(high, qy);
                low = MathF.Max(low, qy);
            }

            int x0 = Math.Max(0, (int)left), x1 = Math.Min(Width, (int)right + 2), y1 = Math.Min(Height, (int)low + 2);
            float baseU = -x / sx - .5f, baseV = -y / sy - .5f, limitU = from.Width - 1, limitV = from.Height - 1;
            for (var row = Math.Max(0, (int)high); row < y1; row++)
            {
                if (clip != null && (row < clip.Top || row >= clip.Bottom))
                    continue;
                float px = x0 + .5f - e, py = row + .5f - f;
                float u = ux * px + uy * py + baseU, v = vx * px + vy * py + baseV;
                // The part of this row that shows the picture.
                float first = 0, last = x1 - x0;
                Within(u, ux, limitU, ref first, ref last);
                Within(v, vx, limitV, ref first, ref last);
                int start = Math.Max(0, (int)MathF.Ceiling(first)), stop = Math.Min(x1 - x0, (int)MathF.Floor(last) + 1);
                if (clip != null)
                    (start, stop) = (Math.Max(start, clip.From[row] - x0), Math.Min(stop, clip.To[row] - x0));
                if (start < stop)
                    from.Copy(this, (Height - 1 - row) * Width + x0 + start, stop - start, u + ux * start, v + vx * start, ux, vx,
                        clip?.Cover, row * Width + x0 + start);
            }
        }

        // Narrows a row to where a place that moves by `step` a pixel lies between 0 and a limit.
        private static void Within(float at, float step, float limit, ref float first, ref float last)
        {
            if (MathF.Abs(step) < 1e-7f)
            {
                if (at < 0 || at > limit)
                    last = -1;
                return;
            }

            float one = -at / step, two = (limit - at) / step;
            first = MathF.Max(first, MathF.Min(one, two));
            last = MathF.Min(last, MathF.Max(one, two));
        }

        private void Copy(PaintCanvas to, int at, int count, float u, float v, float du, float dv, byte[] through, int mask)
        {
            int x = (int)(u * 65536), y = (int)(v * 65536), dx = (int)(du * 65536), dy = (int)(dv * 65536);
            int lastX = Width - 1, lastY = Height - 1;
            var alpha = to.Alpha < 1 ? Math.Max(0, (int)(to.Alpha * 256 + .5f)) : 256;
            for (var i = 0; i < count; i++, x += dx, y += dy, at++)
            {
                int px = x >> 16, py = y >> 16;
                if (px < 0 || py < 0 || px > lastX || py > lastY)
                    continue;
                int one = (lastY - py) * Width + px, below = py < lastY ? Width : 0, beside = px < lastX ? 1 : 0;
                uint p = pixels[one], q = pixels[one + beside], r = pixels[one - below], s = pixels[one - below + beside];
                if ((p | q | r | s) == 0)
                    continue;
                uint fx = (uint)(x >> 8 & 255), fy = (uint)(y >> 8 & 255);
                if (p != q || p != r || p != s)
                {
                    p = Between(p, q, fx);
                    p = Between(p, Between(r, s, fx), fy);
                }

                var much = through == null ? alpha : alpha * Full(through[mask + i]) >> 8;
                if (much < 256)
                    p = Between(0, p, (uint)much);
                var held = p >> 24;
                to.pixels[at] = held == 255 ? p : p + Between(0, to.pixels[at], 256 - held - (held >> 7));
            }
        }

        private static uint Between(uint one, uint two, uint part)
        {
            uint r = one & Red, g = one >> 8 & Red;
            r = r + (((two & Red) - r) * part >> 8) & Red;
            g = g + (((two >> 8 & Red) - g) * part >> 8) & Red;
            return r | g << 8;
        }

        // ---- In and out ---------------------------------------------------------------------------------------------------

        // Puts one pixel, counted from the top left, with straight alpha.
        public void Put(int x, int y, float r, float g, float b, float alpha)
        {
            var share = alpha / 255;
            pixels[(Height - 1 - y) * Width + x] = (uint)(alpha + .5f) << 24 | (uint)(b * share + .5f) << 16 |
                (uint)(g * share + .5f) << 8 | (uint)(r * share + .5f);
        }

        // Rubs out all that the present clip would not let through.
        public void Crop()
        {
            var clip = masks[clips - 1];
            for (var y = 0; y < Height; y++)
                for (int x = 0, at = (Height - 1 - y) * Width; x < Width; x++, at++)
                {
                    var open = y < clip.Top || y >= clip.Bottom || x < clip.From[y] || x >= clip.To[y] ? 0 : Full(clip.Cover[y * Width + x]);
                    if (open < 256)
                        pixels[at] = Between(0, pixels[at], (uint)open);
                }
        }

        // The colour at a place in the present transform, with straight alpha.
        public Tint At(float x, float y)
        {
            int px = (int)MathF.Floor(a * x + c * y + e), py = (int)MathF.Floor(b * x + d * y + f);
            if (px < 0 || py < 0 || px >= Width || py >= Height)
                return default;
            var pixel = Straight(pixels[(Height - 1 - py) * Width + px], 0);
            return new Tint((int)(pixel & 255), (int)(pixel >> 8 & 255), (int)(pixel >> 16 & 255), (int)(pixel >> 24));
        }

        // Lets what lies round the unit circle (in the present transform) grow in over it, the nearest most, so that patches and
        // stripes go on where something was.
        public void Mend()
        {
            // The colours along a ring just outside. Of four places going outwards the second lightest counts, and of five
            // along the ring the middling one: the thin lines of an eye or a cheek are passed over.
            const int Places = 36;
            const float Ring = 1.18f, Rim = 1.1f;
            var found = new Tint[Places];
            var row = new Tint[5];
            for (var i = 0; i < Places; i++)
            {
                float turned = i * 2 * MathF.PI / Places, u = MathF.Cos(turned), v = MathF.Sin(turned);
                var count = 0;
                for (var j = 0; j < 4; j++)
                {
                    var tint = At(u * (1.08f + j * .07f), v * (1.08f + j * .07f));
                    if (tint.A > 230)
                        row[count++] = tint;
                }

                ByLight(row, count);
                found[i] = count == 0 ? default : row[Math.Max(0, count - 2)];
            }

            var ring = new Tint[Places];
            for (var i = 0; i < Places; i++)
            {
                var count = 0;
                for (var j = -2; j <= 2; j++)
                    if (found[(i + j + Places) % Places].A > 0)
                        row[count++] = found[(i + j + Places) % Places];
                ByLight(row, count);
                ring[i] = count == 0 ? default : row[count / 2];
            }

            var turn = a * d - b * c;
            float wide = MathF.Sqrt(a * a + c * c) * Rim, tall = MathF.Sqrt(b * b + d * d) * Rim;
            int x1 = Math.Min(Width, (int)(e + wide) + 2), y1 = Math.Min(Height, (int)(f + tall) + 2);
            for (var y = Math.Max(0, (int)(f - tall)); y < y1; y++)
                for (var x = Math.Max(0, (int)(e - wide)); x < x1; x++)
                {
                    float px = x + .5f - e, py = y + .5f - f, u = (d * px - c * py) / turn, v = (a * py - b * px) / turn;
                    var far = MathF.Sqrt(u * u + v * v);
                    if (far >= Rim)
                        continue;
                    float red = 0, green = 0, blue = 0, sum = 0;
                    for (var i = 0; i < Places; i++)
                    {
                        if (ring[i].A == 0)
                            continue;
                        float turned = i * 2 * MathF.PI / Places, du = u - MathF.Cos(turned) * Ring, dv = v - MathF.Sin(turned) * Ring;
                        var near = 1 / (du * du + dv * dv);
                        near *= near;
                        red += ring[i].R * near;
                        green += ring[i].G * near;
                        blue += ring[i].B * near;
                        sum += near;
                    }

                    if (sum <= 0)
                        return;
                    var at = (Height - 1 - y) * Width + x;
                    var flat = 0xFF000000 | (uint)(blue / sum + .5f) << 16 | (uint)(green / sum + .5f) << 8 | (uint)(red / sum + .5f);
                    pixels[at] = OnTop(pixels[at], flat, far <= 1 ? 256 : (int)((Rim - far) / (Rim - 1) * 256 + .5f));
                }
        }

        private static void ByLight(Tint[] tints, int count)
        {
            for (var i = 1; i < count; i++)
                for (var j = i; j > 0 && tints[j].Light < tints[j - 1].Light; j--)
                    (tints[j], tints[j - 1]) = (tints[j - 1], tints[j]);
        }

        // Fills a round spot of the unit circle in the present transform: solid up to `hard`, gone at its rim.
        public void Glow(Tint tint, float hard)
        {
            var clip = clips > 0 ? masks[clips - 1] : null;
            var turn = a * d - b * c;
            float wide = MathF.Sqrt(a * a + c * c), tall = MathF.Sqrt(b * b + d * d);
            int x1 = Math.Min(Width, (int)(e + wide) + 2), y1 = Math.Min(Height, (int)(f + tall) + 2);
            var flat = 0xFF000000 | (uint)(tint.B << 16 | tint.G << 8 | tint.R);
            for (var y = Math.Max(0, (int)(f - tall)); y < y1; y++)
                for (var x = Math.Max(0, (int)(e - wide)); x < x1; x++)
                {
                    float px = x + .5f - e, py = y + .5f - f, u = (d * px - c * py) / turn, v = (a * py - b * px) / turn;
                    var far = MathF.Sqrt(u * u + v * v);
                    if (far >= 1)
                        continue;
                    var much = (int)((far <= hard ? 1 : (1 - far) / (1 - hard)) * 256 + .5f);
                    if (clip != null)
                        much = y < clip.Top || y >= clip.Bottom || x < clip.From[y] || x >= clip.To[y] ? 0
                            : much * Full(clip.Cover[y * Width + x]) >> 8;
                    var at = (Height - 1 - y) * Width + x;
                    pixels[at] = OnlyOnTop ? OnTop(pixels[at], flat, much) : Over(pixels[at], flat, much);
                }
        }

        // The picture as a texture takes it: RGBA in memory, rows from the bottom, straight alpha. Clear pixels take the colour
        // of the outline, so that a smoothed edge never turns light or dark.
        public void Read(uint[] into, Tint clear)
        {
            var empty = (uint)(clear.B << 16 | clear.G << 8 | clear.R);
            for (var i = 0; i < pixels.Length; i++)
                into[i] = Straight(pixels[i], empty);
        }

        private static uint Straight(uint pixel, uint empty)
        {
            var alpha = pixel >> 24;
            if (alpha == 255)
                return pixel;
            if (alpha == 0)
                return empty;
            uint r = ((pixel & 255) * 255 + alpha / 2) / alpha, g = ((pixel >> 8 & 255) * 255 + alpha / 2) / alpha;
            uint blue = ((pixel >> 16 & 255) * 255 + alpha / 2) / alpha;
            return alpha << 24 | Math.Min(255, blue) << 16 | Math.Min(255, g) << 8 | Math.Min(255, r);
        }
    }
}
