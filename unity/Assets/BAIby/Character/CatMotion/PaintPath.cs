using System;
using System.Collections.Generic;
using System.Globalization;

namespace BAIby.Character
{
    // A path in the letters of SVG, read from text once or added step by step: M, L, H, V, Q, C and Z with absolute places.
    internal sealed class PaintPath
    {
        private const byte Move = 0, Line = 1, Quad = 2, Cubic = 3, Shut = 4;
        private byte[] steps = new byte[16];
        private float[] places = new float[64];
        private int stepCount, placeCount;

        public static PaintPath Of(string svg)
        {
            var path = new PaintPath();
            var numbers = new List<float>();
            for (var i = 0; i < svg.Length;)
            {
                var letter = svg[i++];
                if (letter == ' ' || letter == '\n' || letter == '\r')
                    continue;
                numbers.Clear();
                while (i < svg.Length && !char.IsLetter(svg[i]))
                {
                    var from = i;
                    if (svg[i] == ' ' || svg[i] == ',' || svg[i] == '\n' || svg[i] == '\r')
                    {
                        i++;
                        continue;
                    }

                    if (svg[i] == '-')
                        i++;
                    while (i < svg.Length && (char.IsDigit(svg[i]) || svg[i] == '.'))
                        i++;
                    numbers.Add(float.Parse(svg.Substring(from, i - from), CultureInfo.InvariantCulture));
                }

                path.Read(letter, numbers);
            }

            return path;
        }

        // One letter with its numbers; a letter with several sets of numbers repeats.
        private void Read(char letter, List<float> n)
        {
            switch (letter)
            {
                case 'Z': Z(); break;
                case 'M': M(n[0], n[1]); break;
                case 'H': L(n[0], places[placeCount - 1]); break;
                case 'V': L(places[placeCount - 2], n[0]); break;
                case 'L':
                    for (var i = 0; i < n.Count; i += 2)
                        L(n[i], n[i + 1]);
                    break;
                case 'Q':
                    for (var i = 0; i < n.Count; i += 4)
                        Q(n[i], n[i + 1], n[i + 2], n[i + 3]);
                    break;
                case 'C':
                    for (var i = 0; i < n.Count; i += 6)
                        C(n[i], n[i + 1], n[i + 2], n[i + 3], n[i + 4], n[i + 5]);
                    break;
                default: throw new FormatException("Unknown path letter " + letter + ".");
            }
        }

        public PaintPath Clear()
        {
            stepCount = placeCount = 0;
            return this;
        }

        public PaintPath M(float x, float y) => Step(Move).Place(x, y);
        public PaintPath L(float x, float y) => Step(Line).Place(x, y);
        public PaintPath Q(float x, float y, float u, float v) => Step(Quad).Place(x, y).Place(u, v);
        public PaintPath C(float x, float y, float u, float v, float w, float z) => Step(Cubic).Place(x, y).Place(u, v).Place(w, z);
        public PaintPath Z() => Step(Shut);

        public PaintPath Box(float x, float y, float width, float height) =>
            M(x, y).L(x + width, y).L(x + width, y + height).L(x, y + height).Z();

        // An ellipse, turned by `turn` radians.
        public PaintPath Oval(float x, float y, float across, float down, float turn = 0)
        {
            const float Bend = .5522848f;
            float c = MathF.Cos(turn), s = MathF.Sin(turn);
            float ax = c * across, ay = s * across, bx = -s * down, by = c * down;
            M(x + ax, y + ay);
            for (var i = 0; i < 4; i++)
            {
                C(x + ax + bx * Bend, y + ay + by * Bend, x + bx + ax * Bend, y + by + ay * Bend, x + bx, y + by);
                (ax, ay, bx, by) = (bx, by, -ax, -ay);
            }

            return Z();
        }

        private PaintPath Step(byte step)
        {
            if (stepCount == steps.Length)
                Array.Resize(ref steps, stepCount * 2);
            steps[stepCount++] = step;
            return this;
        }

        private PaintPath Place(float x, float y)
        {
            if (placeCount + 2 > places.Length)
                Array.Resize(ref places, placeCount * 2);
            places[placeCount++] = x;
            places[placeCount++] = y;
            return this;
        }

        // Adds the path to an outline of straight lines that stay within `error` of its curves.
        public void Flatten(Outline into, float error)
        {
            float x = 0, y = 0, startX = 0, startY = 0;
            for (int s = 0, p = 0; s < stepCount; s++)
            {
                switch (steps[s])
                {
                    case Move:
                        x = startX = places[p];
                        y = startY = places[p + 1];
                        p += 2;
                        into.Begin(x, y);
                        break;
                    case Line:
                        x = places[p];
                        y = places[p + 1];
                        p += 2;
                        into.Add(x, y);
                        break;
                    case Quad:
                    {
                        float a = places[p], b = places[p + 1], u = places[p + 2], v = places[p + 3];
                        p += 4;
                        var bend = Length(x - 2 * a + u, y - 2 * b + v);
                        var parts = Parts(bend / (4 * error));
                        for (var i = 1; i < parts; i++)
                        {
                            float t = i / (float)parts, r = 1 - t;
                            into.Add(r * r * x + 2 * r * t * a + t * t * u, r * r * y + 2 * r * t * b + t * t * v);
                        }

                        into.Add(x = u, y = v);
                        break;
                    }
                    case Cubic:
                    {
                        float a = places[p], b = places[p + 1], c = places[p + 2], d = places[p + 3], u = places[p + 4], v = places[p + 5];
                        p += 6;
                        var bend = MathF.Max(Length(x - 2 * a + c, y - 2 * b + d), Length(a - 2 * c + u, b - 2 * d + v));
                        var parts = Parts(.75f * bend / error);
                        for (var i = 1; i < parts; i++)
                        {
                            float t = i / (float)parts, r = 1 - t;
                            float e = r * r * r, f = 3 * r * r * t, g = 3 * r * t * t, h = t * t * t;
                            into.Add(e * x + f * a + g * c + h * u, e * y + f * b + g * d + h * v);
                        }

                        into.Add(x = u, y = v);
                        break;
                    }
                    default:
                        into.Shut();
                        x = startX;
                        y = startY;
                        break;
                }
            }
        }

        private static float Length(float x, float y) => MathF.Sqrt(x * x + y * y);
        private static int Parts(float square) => Math.Max(1, Math.Min(40, (int)MathF.Ceiling(MathF.Sqrt(square))));
    }

    // Loops and lines made of straight pieces: what a path becomes before it is painted, joined or measured.
    internal sealed class Outline
    {
        public float[] X = new float[128];
        public float[] Y = new float[128];
        private int[] ends = new int[4];
        private bool[] shut = new bool[4];

        public int Count { get; private set; }
        public int Loops { get; private set; }
        public int From(int loop) => loop == 0 ? 0 : ends[loop - 1];
        public int To(int loop) => ends[loop];
        public bool IsShut(int loop) => shut[loop];

        public Outline Clear()
        {
            Count = Loops = 0;
            return this;
        }

        public void Begin(float x, float y)
        {
            if (Loops == ends.Length)
            {
                Array.Resize(ref ends, Loops * 2);
                Array.Resize(ref shut, Loops * 2);
            }

            shut[Loops] = false;
            ends[Loops++] = Count;
            Add(x, y);
        }

        public void Add(float x, float y)
        {
            if (Count == X.Length)
            {
                Array.Resize(ref X, Count * 2);
                Array.Resize(ref Y, Count * 2);
            }

            X[Count] = x;
            Y[Count++] = y;
            ends[Loops - 1] = Count;
        }

        public void Shut() => shut[Loops - 1] = true;

        // Moves every point: x and y become (a x + c y + e, b x + d y + f).
        public void Place(float a, float b, float c, float d, float e, float f)
        {
            for (var i = 0; i < Count; i++)
                (X[i], Y[i]) = (a * X[i] + c * Y[i] + e, b * X[i] + d * Y[i] + f);
        }

        // Adds another outline's first loop to the end of this one's last, its points in the other order.
        public void AddBackwards(Outline other)
        {
            for (var i = other.To(0) - 1; i >= 0; i--)
                Add(other.X[i], other.Y[i]);
        }

        // Twice the area inside the first loop; negative when it runs the other way round.
        private float Turn()
        {
            float sum = 0;
            for (int i = 0, n = To(0); i < n; i++)
            {
                var next = i + 1 == n ? 0 : i + 1;
                sum += X[i] * Y[next] - Y[i] * X[next];
            }

            return sum;
        }

        private bool Holds(float x, float y)
        {
            var inside = false;
            for (int i = 0, n = To(0), j = n - 1; i < n; j = i++)
                if (Y[i] > y != Y[j] > y && x < (X[j] - X[i]) * (y - Y[i]) / (Y[j] - Y[i]) + X[i])
                    inside = !inside;
            return inside;
        }

        // The outline of two shapes together (the first loop of each), without the lines inside them.
        public sealed class Joiner
        {
            // A corner of either shape, or a place where they cross: a crossing has a corner on each ring, its twin on the other.
            private struct Corner
            {
                public float X, Y;
                public int Next, Twin;
                public bool Seen;
            }

            private struct Crossing
            {
                public int EdgeA, EdgeB;
                public float AlongA, AlongB, X, Y;
                public bool Enters;
                public int OnA, OnB;
            }

            private readonly Outline first = new Outline(), second = new Outline();
            private readonly Comparison<int> alongA, alongB;
            private readonly List<int> order = new List<int>();
            private Crossing[] crossings = new Crossing[8];
            private Corner[] corners = new Corner[256];
            private int crossingCount, cornerCount;

            public Joiner()
            {
                alongA = (p, q) => crossings[p].EdgeA != crossings[q].EdgeA ? crossings[p].EdgeA.CompareTo(crossings[q].EdgeA)
                    : crossings[p].AlongA.CompareTo(crossings[q].AlongA);
                alongB = (p, q) => crossings[p].EdgeB != crossings[q].EdgeB ? crossings[p].EdgeB.CompareTo(crossings[q].EdgeB)
                    : crossings[p].AlongB.CompareTo(crossings[q].AlongB);
            }

            public void Join(Outline a, Outline b, Outline into)
            {
                // Both the same way round, and the second moved a hair, so that no corner lies exactly on the other's line.
                first.Take(a, 0, 0);
                second.Take(b, .0037f, .0019f);
                into.Clear();
                Cross();
                if (crossingCount < 2)
                {
                    // One holds the other, or they stand apart.
                    if (!second.Holds(first.X[0], first.Y[0]))
                        into.Append(first);
                    if (into.Count == 0 || !first.Holds(second.X[0], second.Y[0]))
                        into.Append(second);
                    return;
                }

                cornerCount = 0;
                Ring(first, alongA, true);
                Ring(second, alongB, false);
                for (var i = 0; i < crossingCount; i++)
                {
                    corners[crossings[i].OnA].Twin = crossings[i].OnB;
                    corners[crossings[i].OnB].Twin = crossings[i].OnA;
                }

                // The point farthest to the left is on the outside for sure. From there, change over to the other shape at every
                // crossing. Any crossing left where the first shape goes into the second borders a gap between the two.
                var start = 0;
                for (var i = 1; i < cornerCount; i++)
                    if (corners[i].Twin < 0 && (corners[start].Twin >= 0 || corners[i].X < corners[start].X))
                        start = i;
                Walk(start, into);
                for (var i = 0; i < crossingCount; i++)
                    if (crossings[i].Enters && !corners[crossings[i].OnA].Seen)
                        Walk(crossings[i].OnA, into);
            }

            private void Cross()
            {
                crossingCount = 0;
                int countA = first.Count, countB = second.Count;
                for (var i = 0; i < countA; i++)
                {
                    var i2 = i + 1 == countA ? 0 : i + 1;
                    float px = first.X[i], py = first.Y[i], rx = first.X[i2] - px, ry = first.Y[i2] - py;
                    float left = MathF.Min(px, px + rx), right = MathF.Max(px, px + rx);
                    float top = MathF.Min(py, py + ry), bottom = MathF.Max(py, py + ry);
                    float qx = second.X[countB - 1], qy = second.Y[countB - 1];
                    for (int j = 0, j0 = countB - 1; j < countB; j0 = j++)
                    {
                        float nx = second.X[j], ny = second.Y[j];
                        if (!(MathF.Max(qx, nx) < left || MathF.Min(qx, nx) > right || MathF.Max(qy, ny) < top || MathF.Min(qy, ny) > bottom))
                        {
                            float sx = nx - qx, sy = ny - qy, cross = rx * sy - ry * sx;
                            float t = ((qx - px) * sy - (qy - py) * sx) / cross, u = ((qx - px) * ry - (qy - py) * rx) / cross;
                            if (cross != 0 && t >= 0 && t < 1 && u >= 0 && u < 1)
                            {
                                if (crossingCount == crossings.Length)
                                    Array.Resize(ref crossings, crossingCount * 2);
                                crossings[crossingCount++] = new Crossing
                                    { EdgeA = i, EdgeB = j0, AlongA = t, AlongB = u, X = px + t * rx, Y = py + t * ry, Enters = cross < 0 };
                            }
                        }

                        qx = nx;
                        qy = ny;
                    }
                }
            }

            // One shape's corners in a ring, with the crossings where they come.
            private void Ring(Outline shape, Comparison<int> along, bool isA)
            {
                order.Clear();
                for (var i = 0; i < crossingCount; i++)
                    order.Add(i);
                order.Sort(along);
                int start = cornerCount, at = 0;
                for (var i = 0; i < shape.Count; i++)
                {
                    Put(shape.X[i], shape.Y[i]);
                    for (; at < order.Count && (isA ? crossings[order[at]].EdgeA : crossings[order[at]].EdgeB) == i; at++)
                    {
                        ref var c = ref crossings[order[at]];
                        if (isA)
                            c.OnA = cornerCount;
                        else
                            c.OnB = cornerCount;
                        Put(c.X, c.Y);
                    }
                }

                corners[cornerCount - 1].Next = start;
            }

            private void Put(float x, float y)
            {
                if (cornerCount == corners.Length)
                    Array.Resize(ref corners, cornerCount * 2);
                corners[cornerCount] = new Corner { X = x, Y = y, Next = cornerCount + 1, Twin = -1 };
                cornerCount++;
            }

            private void Walk(int from, Outline into)
            {
                into.Begin(corners[from].X, corners[from].Y);
                var at = from;
                for (var guard = 0; guard < cornerCount; guard++)
                {
                    corners[at].Seen = true;
                    if (corners[at].Twin >= 0)
                    {
                        at = corners[at].Twin;
                        corners[at].Seen = true;
                    }

                    at = corners[at].Next;
                    if (corners[at].Seen)
                        break;
                    into.Add(corners[at].X, corners[at].Y);
                }

                into.Shut();
            }
        }

        // The first loop of another outline, running the way that gives it a positive area, moved a little.
        private void Take(Outline other, float x, float y)
        {
            Clear();
            int n = other.To(0);
            var back = other.Turn() < 0;
            for (var i = 0; i < n; i++)
            {
                var at = back ? n - 1 - i : i;
                if (i == 0)
                    Begin(other.X[at] + x, other.Y[at] + y);
                else
                    Add(other.X[at] + x, other.Y[at] + y);
            }

            Shut();
        }

        private void Append(Outline other)
        {
            Begin(other.X[0], other.Y[0]);
            for (var i = 1; i < other.To(0); i++)
                Add(other.X[i], other.Y[i]);
            Shut();
        }
    }
}
