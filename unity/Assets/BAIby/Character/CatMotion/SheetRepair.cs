using System;
using System.Collections.Generic;
using UnityEngine;

namespace BAIby.Character
{
    // Tidies the 1x cat walk and stand drawings. Cutting out the background left the edge under each cat's belly jagged,
    // without its outline and with a step where the back leg begins (TidyCell). An earlier version filled the arch in
    // with a flat belly, which changed shape from frame to frame and looked distorted as the cat walked. The 2x art
    // (PackedFrames) has a clean outlined edge already and is left alone. Cells with no gap between their legs are left
    // exactly as they are.
    internal static class SheetRepair
    {
        private const byte Opaque = 100;
        private const int LineWidth = 4;

        // Tidies the first `count` cells of a sheet `columns` wide, read from its top left.
        public static void Mend(Texture2D texture, int columns, int cellWidth, int cellHeight, int count)
        {
            var pixels = texture.GetPixels32();
            var width = texture.width;
            var height = texture.height;
            var cell = new Color32[cellWidth * cellHeight];
            var changed = false;
            for (var i = 0; i < count; i++)
            {
                var x0 = i % columns * cellWidth;
                // Texture rows run bottom up; a sheet's first row of cells is at the top.
                var y0 = height - (i / columns + 1) * cellHeight;
                if (x0 + cellWidth > width || y0 < 0)
                    break;
                // The cell, top row first.
                for (var y = 0; y < cellHeight; y++)
                    Array.Copy(pixels, (y0 + cellHeight - 1 - y) * width + x0, cell, y * cellWidth, cellWidth);
                if (!TidyCell(cell, cellWidth, cellHeight))
                    continue;
                for (var y = 0; y < cellHeight; y++)
                    Array.Copy(cell, y * cellWidth, pixels, (y0 + cellHeight - 1 - y) * width + x0, cellWidth);
                changed = true;
            }

            if (changed)
                texture.SetPixels32(pixels);
        }

        // The gap between the legs on the floor and the arch's edge over it: for each column, the lowest body pixel above
        // the gap (-1 over a far leg). False when the cell has no such gap.
        private static bool FindArch(Color32[] px, int w, int h, out int floor, out int footRow, out int gapStart,
            out int[] under, out bool[] leg)
        {
            floor = -1;
            footRow = gapStart = 0;
            under = null;
            leg = null;
            for (var i = 0; i < px.Length; i++)
                if (px[i].a >= Opaque)
                    floor = i / w;
            if (floor < 12)
                return false;
            footRow = floor - 3;
            int start = -1, end = -1, lastFoot = -1;
            for (var x = 0; x < w; x++)
            {
                if (px[footRow * w + x].a < Opaque)
                    continue;
                if (lastFoot >= 0 && x - lastFoot - 1 > end - start + 1)
                {
                    start = lastFoot + 1;
                    end = x - 1;
                }

                lastFoot = x;
            }

            if (start < 0 || end - start < 8)
                return false;
            gapStart = start;
            var n = end - start + 1;
            under = new int[n];
            for (var x = start; x <= end; x++)
            {
                var y = footRow;
                while (y > 0 && px[y * w + x].a < Opaque)
                    y--;
                under[x - start] = y > 0 ? y : -1;
            }

            // A far leg (drawn behind) that hangs into the gap reads as an edge far below the arch's: those columns take the
            // belly line across the leg from their neighbours, as an outline only.
            var valid = new List<int>();
            foreach (var y in under)
                if (y >= 0)
                    valid.Add(y);
            if (valid.Count < 4)
                return false;
            valid.Sort();
            var middle = valid[valid.Count / 2];
            var limit = middle + Mathf.Max(3, (footRow - middle) / 3);
            leg = new bool[n];
            for (var i = 0; i < n; i++)
            {
                if (under[i] > limit)
                {
                    leg[i] = true;
                    under[i] = -1;
                }
            }

            return true;
        }

        // Keeps the drawn arch under the belly, which is how a belly looks from the side, and only tidies its edge. The cut
        // left that edge jagged and without its outline. Per cell: follow the top of the arch across the gap between the
        // legs, smooth it with a moving average (only ever downwards, so notches fill in and the body is never cut into),
        // fill the sliver down to it in the belly's colour and draw the outline along it. Lower down, the arch's sides are
        // legs and lifted paws, drawn as they should be, and are left alone, so no line is drawn across one. The arch keeps its own shape from frame to frame, so the belly moves with
        // the drawing instead of being redrawn differently each frame. True when it changed anything.
        public static bool TidyCell(Color32[] px, int w, int h)
        {
            if (!FindArch(px, w, h, out var floor, out var footRow, out var gapStart, out var drawn, out var leg))
                return false;
            var op = new bool[w * h];
            for (var i = 0; i < op.Length; i++)
                op[i] = px[i].a >= Opaque;
            var n = drawn.Length;
            var under = (int[])drawn.Clone();

            // Only the top of the arch is belly. Lower down, the edge is a leg's inner side or a lifted paw, drawn as it
            // should be: leave those columns alone, so no line is drawn across a leg or a paw.
            var apex = int.MaxValue;
            foreach (var y in under)
                if (y >= 0)
                    apex = Mathf.Min(apex, y);
            var depth = apex + Mathf.Max(5, (floor - apex) / 6);
            for (var i = 0; i < n; i++)
                if (under[i] > depth)
                    under[i] = drawn[i] = -1;

            int first = -1, lastValid = -1;
            for (var i = 0; i < n; i++)
            {
                if (under[i] < 0)
                    continue;
                if (first < 0)
                    first = i;
                lastValid = i;
            }

            // Smoothed with a window a fifth of the gap wide, and never above the drawn edge.
            var half = Mathf.Max(2, n / 10);
            var edge = new float[n];
            for (var i = 0; i < n; i++)
            {
                if (under[i] < 0)
                {
                    edge[i] = -1;
                    continue;
                }

                float sum = 0;
                var count = 0;
                for (var j = Mathf.Max(0, i - half); j <= Mathf.Min(n - 1, i + half); j++)
                {
                    if (under[j] < 0)
                        continue;
                    sum += under[j];
                    count++;
                }

                edge[i] = Mathf.Min(footRow - 2, Mathf.Max(under[i], sum / count));
            }

            // Across a far leg: straight between the edges either side (none past the arch's own ends).
            for (var i = first + 1; i < lastValid; i++)
            {
                if (!leg[i])
                    continue;
                int l = i - 1, r = i + 1;
                while (l > first && edge[l] < 0)
                    l--;
                while (r < lastValid && edge[r] < 0)
                    r++;
                if (edge[l] < 0 || edge[r] < 0)
                    continue;
                edge[i] = edge[l] + (edge[r] - edge[l]) * (i - l) / (float)(r - l);
            }

            // The belly's colour, from a band just inside the edge, and the outline's, from the cell's dark edge pixels.
            var band = new List<Color32>();
            for (var i = 0; i < n; i++)
            {
                var y = drawn[i];
                for (var yy = Mathf.Max(0, y - 9); y >= 0 && yy <= y - 5; yy++)
                    if (op[yy * w + gapStart + i])
                        band.Add(px[yy * w + gapStart + i]);
            }

            if (band.Count == 0)
                return false;
            var fill = Median(band);
            var dark = new List<Color32>();
            for (var y = 0; y < h; y++)
                for (var x = 0; x < w; x++)
                    if (Luma(px[y * w + x]) < 100 && Edge(px, w, h, x, y))
                        dark.Add(px[y * w + x]);
            var outline = dark.Count > 20 ? Median(dark) : new Color32(60, 40, 30, 255);

            int top = h, bottom = 0;
            for (var i = 0; i < n; i++)
            {
                if (edge[i] < 0)
                    continue;
                top = Mathf.Min(top, leg[i] ? (int)edge[i] : drawn[i]);
                bottom = Mathf.Max(bottom, (int)edge[i] + 1);
            }

            if (bottom <= top)
                return false;
            var bx = gapStart;
            var by = Mathf.Max(0, top - LineWidth);
            var bw = n;
            var bh = Mathf.Min(h - 1, bottom + 1) - by + 1;
            var touched = new bool[bw * bh];
            for (var i = 0; i < n; i++)
            {
                if (edge[i] < 0)
                    continue;
                var x = gapStart + i;
                var e = edge[i];
                var last = (int)e;
                // Down to the smoothed edge in the belly's colour (over a far leg, only the line).
                for (var y = leg[i] ? last + 1 : drawn[i] + 1; y <= last; y++)
                {
                    px[y * w + x] = fill;
                    touched[(y - by) * bw + i] = true;
                }

                // The outline: solid for its width above the edge, and a part-covered pixel below it for a soft line.
                for (var y = Mathf.Max(0, last - (LineWidth - 2)); y <= last; y++)
                {
                    if (px[y * w + x].a < Opaque || Luma(px[y * w + x]) <= Luma(outline) + 10)
                        continue;
                    px[y * w + x] = outline;
                    touched[(y - by) * bw + i] = true;
                }

                var below = last + 1;
                var cover = (byte)Mathf.Clamp(Mathf.RoundToInt((e - last) * 255), 0, 255);
                if (below < h && px[below * w + x].a < cover)
                {
                    px[below * w + x] = new Color32(outline.r, outline.g, outline.b, cover);
                    touched[(below - by) * bw + i] = true;
                }
            }

            Soften(px, w, h, bx, by, bw, bh, touched);
            return true;
        }

        // Smooths the new pixels' steps: each one in the mask takes the alpha-weighted average of the 3 by 3 round it.
        private static void Soften(Color32[] px, int w, int h, int bx, int by, int bw, int bh, bool[] mask)
        {
            var before = new Color32[bw * bh];
            for (var y = 0; y < bh; y++)
                Array.Copy(px, (by + y) * w + bx, before, y * bw, bw);
            for (var y = 0; y < bh; y++)
            {
                for (var x = 0; x < bw; x++)
                {
                    if (!mask[y * bw + x])
                        continue;
                    int r = 0, g = 0, b = 0, a = 0;
                    for (var dy = -1; dy <= 1; dy++)
                    {
                        for (var dx = -1; dx <= 1; dx++)
                        {
                            int sx = x + dx, sy = y + dy;
                            // Beyond the box, the sheet as it was.
                            var c = sx >= 0 && sy >= 0 && sx < bw && sy < bh ? before[sy * bw + sx]
                                : bx + sx >= 0 && by + sy >= 0 && bx + sx < w && by + sy < h ? px[(by + sy) * w + bx + sx]
                                : new Color32(0, 0, 0, 0);
                            r += c.r * c.a;
                            g += c.g * c.a;
                            b += c.b * c.a;
                            a += c.a;
                        }
                    }

                    px[(by + y) * w + bx + x] = a == 0 ? new Color32(0, 0, 0, 0)
                        : new Color32((byte)(r / a), (byte)(g / a), (byte)(b / a), (byte)(a / 9));
                }
            }
        }

        // An opaque pixel with a see-through pixel (or the cell's edge) left, right, above or below it.
        private static bool Edge(Color32[] px, int w, int h, int x, int y)
        {
            if (px[y * w + x].a < Opaque)
                return false;
            return x == 0 || y == 0 || x == w - 1 || y == h - 1 || px[y * w + x - 1].a < Opaque ||
                px[y * w + x + 1].a < Opaque || px[(y - 1) * w + x].a < Opaque || px[(y + 1) * w + x].a < Opaque;
        }

        private static int Luma(Color32 c) => (c.r * 299 + c.g * 587 + c.b * 114) / 1000;

        // The middle value of each channel.
        private static Color32 Median(List<Color32> colours)
        {
            var count = colours.Count;
            var r = new byte[count];
            var g = new byte[count];
            var b = new byte[count];
            for (var i = 0; i < count; i++)
            {
                r[i] = colours[i].r;
                g[i] = colours[i].g;
                b[i] = colours[i].b;
            }

            Array.Sort(r);
            Array.Sort(g);
            Array.Sort(b);
            return new Color32(r[count / 2], g[count / 2], b[count / 2], 255);
        }
    }
}
