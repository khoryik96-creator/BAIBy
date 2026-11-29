using System;

namespace BAIby.Character
{
    // A grown-out coat (CoatCare): tufts of fur drawn round a composed pet pose, behind its own outline, each in the
    // coat colour just inside the edge and outlined like the art. The tufts reach out sideways and up but not down
    // (paws stay on the floor), and the canvas grows on the left, the right and the top so nothing is clipped while the
    // bottom-centre pivot stays put. Pure, deterministic for a seed, and checked by tests/Appearance. Pixels are RGBA, rows
    // bottom-up (PixelRowOrder.BottomUp, as PetVisuals composes them).
    public static class CoatFringe
    {
        public const int Channels = 4;
        private static readonly byte[] Outline = { 77, 41, 23 }; // #4D2917, the art's outline

        // length: how far the longest tufts reach, as a share of the pose's height (0 leaves the pose as it is).
        public static byte[] Grow(byte[] pixels, int width, int height, double length, int seed, out int grownWidth,
            out int grownHeight)
        {
            if (pixels == null)
                throw new ArgumentNullException(nameof(pixels));
            if (width <= 0 || height <= 0 || pixels.Length < width * height * Channels)
                throw new ArgumentException("The pixels do not match the size.", nameof(pixels));

            var reach = (int)Math.Round(height * Math.Max(0, length));
            if (reach < 3)
            {
                grownWidth = width;
                grownHeight = height;
                return pixels;
            }

            var line = Math.Max(2, (int)Math.Round(height * 0.0065));
            var pad = reach + line + 2;
            var w = width + 2 * pad;
            var h = height + pad;
            var source = new byte[w * h * Channels];
            for (var y = 0; y < height; y++)
                Buffer.BlockCopy(pixels, y * width * Channels, source, (y * w + pad) * Channels, width * Channels);

            bool Solid(int x, int y) => x >= 0 && y >= 0 && x < w && y < h && source[(y * w + x) * Channels + 3] > 127;

            var fur = new byte[w * h * Channels];
            var furred = new bool[w * h];
            for (var y = 0; y < h; y++)
            {
                for (var x = 0; x < w; x++)
                {
                    if (!Solid(x, y) || (Solid(x - 1, y) && Solid(x + 1, y) && Solid(x, y - 1) && Solid(x, y + 1)))
                        continue;
                    var roll = Hash(x, y, seed);
                    if (roll % 7 != 0)
                        continue;

                    // The edge's outward direction, from the solid pixels around it.
                    double gx = 0, gy = 0;
                    for (var dy = -2; dy <= 2; dy++)
                    for (var dx = -2; dx <= 2; dx++)
                    {
                        if (Solid(x + dx, y + dy))
                        {
                            gx -= dx;
                            gy -= dy;
                        }
                    }

                    var norm = Math.Sqrt(gx * gx + gy * gy);
                    if (norm < 1e-6)
                        continue;
                    gx /= norm;
                    gy /= norm;
                    if (gy < -0.25)
                        continue; // no tufts under the paws or belly

                    // The coat colour just inside the outline.
                    byte r = 0, g = 0, b = 0;
                    var found = false;
                    for (var k = 2; k <= line * 6 + 8 && !found; k++)
                    {
                        var sx = (int)Math.Round(x - gx * k);
                        var sy = (int)Math.Round(y - gy * k);
                        if (!Solid(sx, sy))
                            continue;
                        var i = (sy * w + sx) * Channels;
                        if (source[i] * 3 + source[i + 1] * 6 + source[i + 2] < 700)
                            continue; // still the dark outline
                        r = source[i];
                        g = source[i + 1];
                        b = source[i + 2];
                        found = true;
                    }

                    if (!found)
                        continue;

                    var u1 = ((roll >> 8) & 1023) / 1023.0;
                    var u2 = ((roll >> 18) & 1023) / 1023.0;
                    var tuft = reach * (0.55 + 0.45 * u1);
                    var turn = (u2 - 0.5) * 0.6;
                    var cos = Math.Cos(turn);
                    var sin = Math.Sin(turn);
                    var dirX = gx * cos - gy * sin;
                    var dirY = gx * sin + gy * cos;
                    var thick = Math.Max(3.0, reach * 0.55);
                    for (double t = 0; t <= tuft; t += Math.Max(0.75, thick * (1 - t / tuft) * 0.5))
                    {
                        var radius = thick * (1 - t / tuft);
                        var cx = x + dirX * t;
                        var cy = y + dirY * t;
                        var span = (int)Math.Ceiling(radius);
                        for (var py = (int)cy - span; py <= (int)cy + span; py++)
                        for (var px = (int)cx - span; px <= (int)cx + span; px++)
                        {
                            if (px < 0 || py < 0 || px >= w || py >= h || Solid(px, py))
                                continue;
                            var ddx = px - cx;
                            var ddy = py - cy;
                            if (ddx * ddx + ddy * ddy > radius * radius)
                                continue;
                            var j = py * w + px;
                            furred[j] = true;
                            fur[j * Channels] = r;
                            fur[j * Channels + 1] = g;
                            fur[j * Channels + 2] = b;
                            fur[j * Channels + 3] = 255;
                        }
                    }
                }
            }

            // Outline the tufts: fur within `line` pixels of empty space is drawn in the outline colour.
            var distance = new int[w * h];
            var queue = new int[w * h];
            int head = 0, tail = 0;
            for (var j = 0; j < w * h; j++)
            {
                if (!furred[j] && source[j * Channels + 3] <= 127)
                {
                    distance[j] = 0;
                    queue[tail++] = j;
                }
                else
                {
                    distance[j] = int.MaxValue;
                }
            }

            while (head < tail)
            {
                var j = queue[head++];
                if (distance[j] >= line)
                    continue;
                int x = j % w, y = j / w;
                for (var dy = -1; dy <= 1; dy++)
                for (var dx = -1; dx <= 1; dx++)
                {
                    int nx = x + dx, ny = y + dy;
                    if (nx < 0 || ny < 0 || nx >= w || ny >= h)
                        continue;
                    var n = ny * w + nx;
                    if (!furred[n] || distance[n] != int.MaxValue)
                        continue;
                    distance[n] = distance[j] + 1;
                    queue[tail++] = n;
                }
            }

            // The pose over its fur.
            for (var j = 0; j < w * h; j++)
            {
                if (!furred[j])
                    continue;
                var i = j * Channels;
                byte fr = fur[i], fg = fur[i + 1], fb = fur[i + 2];
                if (distance[j] <= line)
                {
                    fr = Outline[0];
                    fg = Outline[1];
                    fb = Outline[2];
                }

                var a = source[i + 3];
                source[i] = (byte)((source[i] * a + fr * (255 - a)) / 255);
                source[i + 1] = (byte)((source[i + 1] * a + fg * (255 - a)) / 255);
                source[i + 2] = (byte)((source[i + 2] * a + fb * (255 - a)) / 255);
                source[i + 3] = 255;
            }

            grownWidth = w;
            grownHeight = h;
            return source;
        }

        private static int Hash(int x, int y, int seed)
        {
            unchecked
            {
                var v = (uint)(x * 73856093) ^ (uint)(y * 19349663) ^ (uint)(seed * 83492791);
                v ^= v >> 13;
                v *= 0x5bd1e995;
                v ^= v >> 15;
                return (int)(v & 0x7fffffff);
            }
        }
    }
}
