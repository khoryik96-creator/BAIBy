using System;

namespace BAIby.Character
{
    // What is different about the very longest coats, those of the Persian and the Norwegian Forest Cat: the ruff and the tail are
    // the portrait's own, and the body between them is as shaggy and as warm as they are.
    internal sealed partial class CatReactionRig
    {
        private readonly Outline line = new Outline(), belly = new Outline(), half = new Outline();

        private bool Shaggy => look.Body.Grown != null;

        // The portrait's tail. While the cat crouches or leaps it is held up from behind the body, upside down; it swings up to
        // that about its root.
        private void Plume()
        {
            var held = MathF.Max(Cut((low - .2f) / .22f), Cut(air / 50));
            Plume(MathF.Min(1, 2 - 2 * held), false, held);
            Plume(MathF.Min(1, 2 * held), true, held - 1);
        }

        // Paints as much of it: lying on the floor, as it does in the portrait, or held up. `swing`: a part of the way up, for
        // which it is lifted off the floor.
        private void Plume(float much, bool held, float swing = 0)
        {
            if (much <= 0)
                return;
            var side = face.TailX < face.ChinX ? -1 : 1;
            g.Save();
            g.Alpha = much;
            // From the feet, in the measure of the whole square, as the portrait lies on it.
            g.Move(Middle, 600);
            g.Scale(1 / (build * age), 1 / age);
            g.Move((face.RootX - face.ChinX) * Measure + hips * .6f - side * (young ? 0 : 14) * up,
                (held ? -115 : (face.RootY - PortraitY) * Measure - swing * 64) - (air + 34 * up) * age);
            g.Turn(-side * swing * .9f);
            if (held)
                g.Turn(side * whip * .2f);
            g.Scale(Measure, held ? -Measure : Measure);
            g.Move(face.TailX - face.RootX, face.TailY - face.RootY);
            if (!held)
                g.Turn(side * whip * .16f);
            g.Dye = null;
            face.PaintTail(g);
            g.Dye = look.Dye;
            g.Restore();
        }

        // Follows a line down one side of the cat in tufts that lie over one another, and adds them to the path.
        private void Shag(Outline line, int side, float size, int tufts)
        {
            var length = Length(line);
            // Smaller where the side is short, when the cat lies low.
            size *= Math.Clamp(length / 270, .55f, 1.15f);
            for (var i = 0; i < tufts; i++)
            {
                float end = (i + 1f) / tufts, much = size * Uneven[i % Uneven.Length] * MathF.Min(1, (tufts - i) * .45f);
                var (x, y, u, v) = Along(line, length * (i + .55f) / tufts);
                var (p, q, s, t) = Along(line, length * end);
                // Outwards is to the right of the way down on the cat's right side.
                float a = p + (t * side + s * .8f) * much, b = q + (-s * side + t * .8f) * much;
                path.Q(x + v * side * much * 1.35f, y - u * side * much * 1.35f, a, b)
                    .Q(p + t * side * much * .3f, q - s * side * much * .3f, p, q);
            }
        }

        private static float Length(Outline line)
        {
            var length = 0f;
            for (var i = 1; i < line.Count; i++)
                length += Apart(line, i);
            return length;
        }

        private static float Apart(Outline line, int i)
        {
            float x = line.X[i] - line.X[i - 1], y = line.Y[i] - line.Y[i - 1];
            return MathF.Sqrt(x * x + y * y);
        }

        // A place on a line so far from its start, and the way the line runs there.
        private static (float X, float Y, float U, float V) Along(Outline line, float far)
        {
            for (var i = 1; i < line.Count; i++)
            {
                var step = Apart(line, i);
                if (far > step && i < line.Count - 1)
                {
                    far -= step;
                    continue;
                }

                if (step <= 0)
                    continue;
                float u = (line.X[i] - line.X[i - 1]) / step, v = (line.Y[i] - line.Y[i - 1]) / step;
                return (line.X[i - 1] + u * far, line.Y[i - 1] + v * far, u, v);
            }

            return (line.X[0], line.Y[0], 0, 1);
        }

        // The pale fur from the chest down to the hind legs.
        private void Belly(float middle, float hip, float top, float seat)
        {
            var wide = 74 - 22 * up;
            for (var side = -1; side <= 1; side += 2)
            {
                path.Clear().M(middle + side * 66, top - 20)
                    .C(middle + side * 84, top + 60, hip + side * (wide + 18), seat - 130, hip + side * wide, seat - 62)
                    .Q(hip + side * (wide - 8), seat - 16, hip + side * 20, seat + 24).Flatten(line.Clear(), g.Closeness);
                path.Clear().M(middle, top - 30).L(middle + side * 66, top - 20);
                Shag(line, side, 9, 7);
                path.L(hip, seat + 26).Flatten((side < 0 ? belly : half).Clear(), g.Closeness);
            }

            belly.AddBackwards(half);
            belly.Shut();
            g.Use(0, top, 0, seat + 3, Shade(bib, .2f), Bright(bib, .2f), bib, Shade(bib, .26f));
            g.Fill(belly);
            g.Save();
            g.Clip(belly);
            Pelt(middle, hip, top, seat);
            g.Restore();
        }

        // Broad stripes over the flank and the thigh, ragged where they end on the belly.
        private void Stripes(float knee, float load)
        {
            for (var i = 0; i < 4; i++)
            {
                g.Save();
                g.Move(knee + 12 - (i == 0 ? 16 : i == 3 ? 6 : 0), -116 + i * 50);
                g.Turn(-.1f + i * .06f);
                g.Scale(1 - load * .22f, 1);
                g.Fill(Stripe, mark);
                g.Restore();
            }
        }

        // Painted fur for the body: the portrait's ruff again and again, the lowest first, each row over the one below it.
        private void Pelt(float middle, float hip, float top, float seat)
        {
            for (var row = 3; row > 0; row--)
            {
                g.Save();
                g.Move(middle + (hip - middle) * row / 3, top + (seat - top) * (row * .34f - .16f));
                // Wide enough for the edges of the ruff to stay outside.
                g.Scale(headSize * (1.4f - .26f * up) / build, headSize);
                g.Alpha = .8f;
                face.PaintPelt(g);
                g.Restore();
            }
        }

        // The forelegs, behind the head and its ruff and once more in front of them: of a leg that stands on the floor only the paw
        // comes out from under the ruff; the higher it is raised, the more of it does.
        private void Sleeves(Arm one, Arm two, bool front)
        {
            for (var i = 0; i < 2; i++)
            {
                var arm = i == 0 ? one : two;
                // A paw that is thrown ahead comes with all of its foreleg too.
                var bare = MathF.Max(Cut((535 - arm.Pose[3] - dy - air) / 45), Cut((arm.Pose[5] - 1.15f) * 10) * (1 - Cut((low - .4f) * 2.5f)));
                if (!front || bare >= 1)
                {
                    Reach(arm);
                    continue;
                }

                var p = arm.Pose;
                float length = MathF.Sqrt((p[0] - p[2]) * (p[0] - p[2]) + (p[1] - p[3]) * (p[1] - p[3])), thick = Thick(p[3]);
                var hem = (length - 14) * (1 - bare) - thick * 1.6f * bare;
                g.Save();
                ToArm(arm);
                g.Move(p[0], p[1]);
                g.Turn(MathF.Atan2(p[0] - p[2], p[3] - p[1]));
                g.Move(0, hem);
                g.Clip(Hem);
                // Back to where the arm is drawn from.
                g.Move(0, -hem);
                g.Turn(-MathF.Atan2(p[0] - p[2], p[3] - p[1]));
                g.Move(-p[0], -p[1]);
                g.Move(Middle, 0);
                g.Scale(arm.Side, 1);
                g.Move(-Middle - dx, -dy);
                Reach(arm, bare <= 0);
                g.Restore();
                g.Restore();
                // One that lies on the floor in front of a crouching cat is seen whole.
                var whole = Cut((low - .3f) * 4) * (1 - bare);
                if (whole <= 0)
                    continue;
                ToArm(arm);
                ToPaw(arm);
                g.Alpha = whole;
                g.Save();
                g.Clip(Toes);
                Paw(arm);
                g.Restore();
                g.Stroke(Toes, 4.4f / p[5], ink);
                g.Restore();
            }
        }

        private static readonly float[] Uneven = { .8f, 1.05f, .9f, 1.15f, .95f, 1.1f, .85f, 1 };
        // The part of a foreleg below the ruff's tufts, which hang over it.
        private static readonly PaintPath Hem = PaintPath.Of(
            "M-400 0 L-58 0 Q-46 4 -38 22 Q-34 8 -24 0 Q-14 10 -8 28 Q-2 10 8 -2 Q18 8 24 24 Q30 8 40 0 Q48 4 56 16 L62 0 L400 0 L400 500 L-400 500Z");
        private static readonly PaintPath Stripe = PaintPath.Of(
            "M22 -17 C-4 -22 -32 -14 -54 -2 L-42 -1 L-70 9 L-48 9 L-60 18 Q-20 10 22 17Z");
    }
}
