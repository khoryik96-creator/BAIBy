using System;
using System.Collections.Generic;
using UnityEngine;

namespace BAIby.Character
{
    // Mends the cat walk and stand drawings. Cutting out the background took a scoop out of every cat's belly (with the
    // far legs and the belly's outline), so the cat stood on its legs under an arch with a step where the back leg
    // began. Per cell: find the gap between the front and back legs, run a soft belly line (the low hull of the arch,
    // with a little sag) across it, fill up to it in the belly's colour, round the corners into the legs, and draw the
    // outline back along the new edge in the colour the cell's own outline uses. Cells with no gap between their legs
    // are left exactly as they are.
    internal static class SheetRepair
    {
        private const byte Opaque = 100;
        private const float Depth = .3f;
        private const float Sag = .1f;
        private const int Round = 7;
        private const int LineWidth = 4;

        // Mends the first `count` cells of a sheet `columns` wide, read from its top left.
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
                if (!MendCell(cell, cellWidth, cellHeight, 1))
                    continue;
                for (var y = 0; y < cellHeight; y++)
                    Array.Copy(cell, y * cellWidth, pixels, (y0 + cellHeight - 1 - y) * width + x0, cellWidth);
                changed = true;
            }

            if (changed)
                texture.SetPixels32(pixels);
        }

        // Mends one cell, top row first, drawn at `scale` times the 340 by 240 cell (the HD sheets are 2): every distance
        // below is in 1x pixels and scales with it. True when it changed anything.
        public static bool MendCell(Color32[] px, int w, int h, int scale)
        {
            var s = Mathf.Max(1, scale);
            var op = new bool[w * h];
            var floor = -1;
            for (var i = 0; i < op.Length; i++)
            {
                op[i] = px[i].a >= Opaque;
                if (op[i])
                    floor = i / w;
            }

            if (floor < 12 * s)
                return false;

            // The feet, just above the floor: the widest gap between two of them is under the belly.
            var footRow = floor - 3 * s;
            int gapStart = -1, gapEnd = -1, lastFoot = -1;
            for (var x = 0; x < w; x++)
            {
                if (!op[footRow * w + x])
                    continue;
                if (lastFoot >= 0 && x - lastFoot - 1 > gapEnd - gapStart + 1)
                {
                    gapStart = lastFoot + 1;
                    gapEnd = x - 1;
                }

                lastFoot = x;
            }

            if (gapStart < 0 || gapEnd - gapStart < 8 * s)
                return false;

            // The underside over the gap, column by column.
            var under = new int[gapEnd - gapStart + 1];
            var top = int.MaxValue;
            for (var x = gapStart; x <= gapEnd; x++)
            {
                var y = footRow;
                while (y > 0 && !op[y * w + x])
                    y--;
                under[x - gapStart] = y > 0 ? y : -1;
                if (y > 0 && y < top)
                    top = y;
            }

            if (top == int.MaxValue)
                return false;

            // The belly line: the low hull of the arch's points no deeper than a share of the leg height.
            var deepest = top + Mathf.RoundToInt(Depth * (floor - top));
            var hull = new List<Vector2Int>();
            for (var x = gapStart; x <= gapEnd; x++)
            {
                var y = under[x - gapStart];
                if (y < 0 || y > deepest)
                    continue;
                while (hull.Count >= 2)
                {
                    var a = hull[hull.Count - 2];
                    var b = hull[hull.Count - 1];
                    if ((b.x - a.x) * (y - a.y) - (b.y - a.y) * (x - a.x) >= 0)
                        hull.RemoveAt(hull.Count - 1);
                    else
                        break;
                }

                hull.Add(new Vector2Int(x, y));
            }

            if (hull.Count < 2)
                return false;
            var xa = hull[0].x;
            var xb = hull[hull.Count - 1].x;
            var line = new float[xb - xa + 1];
            for (var k = 0; k + 1 < hull.Count; k++)
            {
                var a = hull[k];
                var b = hull[k + 1];
                for (var x = a.x; x <= b.x; x++)
                    line[x - xa] = a.y + (b.y - a.y) * (x - a.x) / (float)Mathf.Max(1, b.x - a.x);
            }

            var lowest = 0f;
            for (var x = xa; x <= xb; x++)
            {
                var t = (x - xa) / (float)Mathf.Max(1, xb - xa);
                line[x - xa] = Mathf.Min(floor, line[x - xa] + Sag * (xb - xa) * t * (1 - t) * 2);
                lowest = Mathf.Max(lowest, line[x - xa]);
            }

            // The belly's colour, from a band just inside the arch.
            var band = new List<Color32>();
            for (var x = xa; x <= xb; x++)
            {
                var y = under[x - gapStart];
                for (var yy = Mathf.Max(0, y - 9 * s); y >= 0 && yy <= y - 5 * s; yy++)
                {
                    if (op[yy * w + x])
                        band.Add(px[yy * w + x]);
                }
            }

            if (band.Count == 0)
                return false;
            var fill = Median(band);
            var fillLuma = Luma(fill);

            // Work inside a box round the gap.
            var round = Round * s;
            var bx = Mathf.Max(0, gapStart - round - 2 * s);
            var by = Mathf.Max(0, top - round - 4 * s);
            var bw = Mathf.Min(w, gapEnd + round + 3 * s) - bx;
            var bh = floor + 1 - by;
            var n = bw * bh;
            var opaque = new bool[n];
            var want = new bool[n];
            var zone = new bool[n];
            var zoneBottom = Mathf.Min(floor, (int)lowest + round - s);
            for (var y = 0; y < bh; y++)
            {
                for (var x = 0; x < bw; x++)
                {
                    var gx = bx + x;
                    var gy = by + y;
                    opaque[y * bw + x] = op[gy * w + gx];
                    zone[y * bw + x] = gx >= gapStart && gx <= gapEnd && gy >= top - 2 * s && gy <= zoneBottom;
                }
            }

            for (var x = xa; x <= xb; x++)
            {
                var y0 = under[x - gapStart];
                if (y0 < 0)
                    continue;
                for (var y = y0 + 1; y <= (int)line[x - xa]; y++)
                    want[(y - by) * bw + x - bx] = true;
            }

            // Round the corners where the new belly meets the legs.
            var body = new bool[n];
            for (var i = 0; i < n; i++)
                body[i] = opaque[i] || want[i];
            var closed = Shrink(Grow(body, bw, bh, round), bw, bh, round);
            for (var i = 0; i < n; i++)
                want[i] |= closed[i] && !opaque[i] && zone[i];

            // The old cut's dark edge just above the arch goes under the new belly.
            for (var x = xa; x <= xb; x++)
            {
                var y0 = under[x - gapStart];
                for (var y = Mathf.Max(by, y0 - 3 * s); y0 >= 0 && y <= y0; y++)
                {
                    // At 2x the old edge fades out over more pixels and has a pale rim inside it: those go under too.
                    var luma = Luma(px[y * w + x]);
                    if (s == 1 ? luma < fillLuma - 40 : Math.Abs(luma - fillLuma) > 12)
                        want[(y - by) * bw + x - bx] = true;
                }
            }

            // And so do bits of old outline left inside the new shape.
            var inside = new bool[n];
            for (var y = 0; y < bh; y++)
            {
                for (var x = 0; x < bw; x++)
                {
                    inside[y * bw + x] = Set(opaque, want, bw, bh, x, y) && Set(opaque, want, bw, bh, x - 1, y) &&
                        Set(opaque, want, bw, bh, x + 1, y) && Set(opaque, want, bw, bh, x, y - 1) &&
                        Set(opaque, want, bw, bh, x, y + 1);
                }
            }

            for (var pass = 0; pass < 4; pass++)
            {
                var eat = new List<int>();
                for (var y = 0; y < bh; y++)
                {
                    for (var x = 0; x < bw; x++)
                    {
                        var i = y * bw + x;
                        if (!opaque[i] || want[i] || !inside[i] || !zone[i] || Neighbour(want, bw, bh, x, y) < 0)
                            continue;
                        if (Luma(px[(by + y) * w + bx + x]) < fillLuma - 40)
                            eat.Add(i);
                    }
                }

                if (eat.Count == 0)
                    break;
                foreach (var i in eat)
                    want[i] = true;
            }

            var any = false;
            for (var i = 0; i < n; i++)
            {
                if (!want[i])
                    continue;
                px[(by + i / bw) * w + bx + i % bw] = fill;
                opaque[i] = true;
                any = true;
            }

            if (!any)
                return false;

            // The outline's colour: the cell's dark edge pixels.
            var dark = new List<Color32>();
            for (var y = 0; y < h; y++)
            {
                for (var x = 0; x < w; x++)
                {
                    if (Luma(px[y * w + x]) < 100 && Edge(px, w, h, x, y))
                        dark.Add(px[y * w + x]);
                }
            }

            var outline = dark.Count > 20 ? Median(dark) : new Color32(60, 40, 30, 255);
            var outlineLuma = Luma(outline);

            // The line, drawn inwards along the belly's new edge where it is not dark already.
            var lineTop = top - 2 * s;
            var lineBottom = (int)lowest + 2 * s;
            var seed = new bool[n];
            var stroke = new bool[n];
            for (var y = 0; y < bh; y++)
            {
                for (var x = 0; x < bw; x++)
                {
                    var gx = bx + x;
                    var gy = by + y;
                    stroke[y * bw + x] = gx >= xa - 2 * s && gx <= xb + 2 * s && gy >= lineTop && gy <= lineBottom;
                    seed[y * bw + x] = stroke[y * bw + x] && Edge(px, w, h, gx, gy) &&
                        Luma(px[gy * w + gx]) > outlineLuma + 40;
                }
            }

            var grown = Grow(seed, bw, bh, LineWidth * s - 1);
            var touched = new bool[n];
            for (var i = 0; i < n; i++)
            {
                touched[i] = want[i];
                if (!grown[i] || !stroke[i] || !opaque[i])
                    continue;
                px[(by + i / bw) * w + bx + i % bw] = outline;
                touched[i] = true;
            }

            // One 3 by 3 smoothing at any scale: it only takes the steps off, and at 2x more would blur the line against
            // the drawing's crisp ones.
            Soften(px, w, h, bx, by, bw, bh, Grow(touched, bw, bh, 1));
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

        private static bool Set(bool[] a, bool[] b, int bw, int bh, int x, int y) =>
            x >= 0 && y >= 0 && x < bw && y < bh && (a[y * bw + x] || b[y * bw + x]);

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

        // The index of a set neighbour (left, right, above, below), or -1.
        private static int Neighbour(bool[] set, int bw, int bh, int x, int y)
        {
            if (x > 0 && set[y * bw + x - 1]) return y * bw + x - 1;
            if (x < bw - 1 && set[y * bw + x + 1]) return y * bw + x + 1;
            if (y > 0 && set[(y - 1) * bw + x]) return (y - 1) * bw + x;
            if (y < bh - 1 && set[(y + 1) * bw + x]) return (y + 1) * bw + x;
            return -1;
        }

        // Grows a mask by steps of one pixel (left, right, up, down).
        private static bool[] Grow(bool[] mask, int bw, int bh, int steps)
        {
            var current = mask;
            for (var s = 0; s < steps; s++)
            {
                var next = (bool[])current.Clone();
                for (var y = 0; y < bh; y++)
                {
                    for (var x = 0; x < bw; x++)
                    {
                        if (!current[y * bw + x])
                            next[y * bw + x] = Neighbour(current, bw, bh, x, y) >= 0;
                    }
                }

                current = next;
            }

            return current;
        }

        // Shrinks a mask by steps of one pixel; beyond the box counts as set, so the box's own edge does not eat in.
        private static bool[] Shrink(bool[] mask, int bw, int bh, int steps)
        {
            var current = mask;
            for (var s = 0; s < steps; s++)
            {
                var next = (bool[])current.Clone();
                for (var y = 0; y < bh; y++)
                {
                    for (var x = 0; x < bw; x++)
                    {
                        var i = y * bw + x;
                        if (current[i])
                            next[i] = (x == 0 || current[i - 1]) && (x == bw - 1 || current[i + 1]) &&
                                (y == 0 || current[i - bw]) && (y == bh - 1 || current[i + bw]);
                    }
                }

                current = next;
            }

            return current;
        }
    }
}
