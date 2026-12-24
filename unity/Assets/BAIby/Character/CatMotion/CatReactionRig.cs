using System;

namespace BAIby.Character
{
    // Draws a cat in any moment of a reaction, after rig.cjs of GPT's program (art/cat-reactions): a tail, a body on two hind
    // legs, the chest, the head cut from the cat's own portrait, and forelegs that reach in front of it. Everything is measured
    // on a square of 800, the cat's feet on `FootX`, `FootY`.
    internal sealed partial class CatReactionRig
    {
        public const float Square = 800, FootX = 385, FootY = 682;

        private const float Degree = MathF.PI / 180;
        // The middle of the body, which the legs and arms mirror about.
        private const float Middle = 213;
        // One of a portrait's measure (CatReactionFace.Marks) is so many units here, and there the cat stands on this place.
        private const float Measure = 2.5f, PortraitX = 90, PortraitY = 196;
        private static readonly Tint Pale = Tint.Of(0xfff3d7);

        // One foreleg: where it is, and its outlines once worked out.
        private sealed class Arm
        {
            public float[] Pose = new float[7];
            public readonly Outline Shoulder = new Outline(), Fore = new Outline(), Rim = new Outline(), Edge = new Outline();
            public int Side;
        }

        private readonly CatReactionFace face = new CatReactionFace();
        private readonly PaintPath path = new PaintPath();
        private readonly Outline shaft = new Outline(), toes = new Outline(), border = new Outline(), flank = new Outline(), tail = new Outline();
        private readonly Outline.Joiner joiner = new Outline.Joiner();
        private readonly Arm left = new Arm { Side = -1 }, right = new Arm { Side = 1 };
        private readonly Leg[] legs = { new Leg { Side = -1 }, new Leg { Side = 1 } };
        private readonly float[] body = new float[10], nod = new float[2], lunge = new float[1];
        private float[] ringX = new float[256], ringY = new float[256];

        private PaintCanvas g;
        private CatReactionLook look;
        private CatPattern pattern;
        // `dusk` is what they turn to in the shade: the outline's colour but for a shaggy coat.
        private Tint fur, mark, bib, paw, plume, ink, dusk;
        private bool young;
        private int ruff;
        private float build, age, tailWidth, headSize;
        // Where the middle of the cat stands: a shaggy one, which keeps the portrait's tail beside it, where it sits in the portrait.
        private float standX;

        // The moment being drawn.
        private CatReaction move;
        private float time, dx, dy, tilt, hips, up, low, air, whip, travel, size, settled;
        // 1, or -1 when it moves the other way.
        private int way;

        public CatReactionFace Face => face;
        // How far the cat has moved to the side and off the ground in the moment last drawn.
        public float Travel => travel;
        public float Air => air;

        // How a portrait's own pixels lie on this square: a pixel's size, and where the portrait's top left corner is.
        public static (float Pixel, float Left, float Top) Place(CatReactionFace.Marks marks) => (marks.Pixel * Measure,
            FootX + (marks.Left - PortraitX) * Measure, FootY + (marks.Top - PortraitY) * Measure);

        // Dresses the rig as a cat. `coat`: 0 for a trimmed coat, 1 for a fluffy and 2 for an overgrown one. The face is prepared
        // apart (CatReactionFace.Prepare).
        public void Dress(CatReactionLook newLook, bool isYoung, int coat)
        {
            look = newLook;
            pattern = look.Body.Pattern;
            (fur, mark, bib, paw, plume, ink, dusk) = (look.Fur, look.Mark, look.Bib, look.Paw, look.Tail, look.Ink, look.Shade);
            young = isYoung;
            ruff = coat;
            build = look.Body.Build + (young ? .05f : 0) + ruff * .027f;
            age = young ? .755f : .94f;
            tailWidth = look.Body.TailWidth + ruff * 9;
            headSize = face.Size * (young ? 1.26f : 1.08f);
            standX = Shaggy ? FootX + (face.ChinX - PortraitX) * Measure : FootX;
        }

        // One moment of a reaction. `mirrored` turns the move the other way, but not the cat's own marks. `settle`: how far the
        // head has come from where the cat's portrait has it (0) to its place on this body (1).
        public void Draw(PaintCanvas canvas, CatReaction reaction, float at, bool mirrored = false, float settle = 1)
        {
            g = canvas;
            move = reaction;
            time = at;
            way = mirrored ? -1 : 1;
            settled = settle;
            CatReactions.At(CatReactions.Body(move), time, body);
            (dx, dy, tilt, hips, up, low, air, whip) = (body[0], body[1], body[2], body[3], body[4], body[5], body[6], body[7]);
            (travel, size) = (body[8], body[9]);
            CatReactions.At(CatReactions.Right(move), time, right.Pose);
            CatReactions.At(CatReactions.Left(move), time, left.Pose);
            if (move == CatReaction.SeatedTriple)
                Sit();
            else if (move == CatReaction.WiggleDash)
                Rush();
            if (mirrored)
            {
                (dx, tilt, hips, travel) = (-dx, -tilt, -hips, -travel);
                (left.Pose, right.Pose) = (right.Pose, left.Pose);
            }

            g.Clear();
            g.Dye = look.Dye;
            g.Scale(g.Width / Square, g.Height / Square);
            g.Move(standX + travel, FootY + (size - 1) * 143);
            g.Scale(size * build * age, size * age);
            g.Move(-Middle, -600);
            if (Shaggy)
                Plume();
            else
                Tail();
            Body();
            if (move == CatReaction.HighPounce && time > 1.2f && time < 1.58f)
                Land();

            // The arm that strikes comes last.
            var leftFirst = move == CatReaction.SeatedTriple || move == CatReaction.StandingSix &&
                (time < 1.015f || time >= 1.291f && time < 1.693f || time >= 2.29f && time < 2.562f);
            Arm one = leftFirst != mirrored ? left : right, two = one == left ? right : left;
            Upper(one);
            Upper(two);
            // A ruff from the portrait comes with the head and hangs over the chest and the forelegs.
            if (Shaggy)
                Sleeves(one, two, false);
            else
                Chest();
            if (move == CatReaction.StandingSix)
                Nod();
            else
                Head(dx, dy, tilt);
            if (Shaggy)
            {
                Sleeves(one, two, true);
                if (face.TailInFront)
                    Plume((1 - Cut(up * 4)) * (1 - Cut(low * 5)) * (1 - Cut(air / 20)), false);
            }
            else
            {
                Reach(one);
                Reach(two);
            }

            g.Dye = null;
        }

        // ---- The pose -----------------------------------------------------------------------------------------------------

        // Sitting, only the right paw strikes; it folds in as it comes up.
        private void Sit()
        {
            var p = right.Pose;
            float tuck = Cut((p[2] - 300) / 53), lift = Cut((432 - p[3]) / 128);
            p[0] -= dx + 7 * lift;
            p[1] -= dy + 15 * tuck * lift;
            p[2] -= dx + 10 * tuck;
            p[3] += 24 * tuck - dy;
            p[4] -= 39 * tuck;
            p = left.Pose;
            (p[0], p[1], p[2], p[3], p[4], p[5], p[6]) = (291 + dx * .42f, 458 - dy * .6f, 268 + dx, 553 - dy, 0, 1, 0);
        }

        // The front paws stay on the floor while it wiggles, then are thrown ahead one after the other.
        private void Rush()
        {
            if (time > .13f && time < .981f)
            {
                var still = Cut((.981f - time) * 10) * Cut((time - .13f) * 10);
                left.Pose[3] = 553 - dy - (left.Pose[5] - 1) * 47;
                right.Pose[3] = 553 - dy - (right.Pose[5] - 1) * 47;
                left.Pose[2] += dx * still;
                right.Pose[2] -= dx * still;
            }

            CatReactions.At(CatReactions.Lunge, time, lunge);
            var rush = lunge[0];
            left.Pose[2] += 45 * rush;
            left.Pose[3] += 23 * rush;
            left.Pose[4] -= 42 * rush;
            left.Pose[6] = 0;
            right.Pose[2] -= 36 * rush;
            right.Pose[3] += 44 * rush;
            right.Pose[4] -= 20 * rush;
            right.Pose[6] = 0;
        }

        // Down from the pounce, the paws press on the floor.
        private void Land()
        {
            var press = Cut((time - 1.216f) / .09f) * Cut((1.58f - time) / .06f);
            left.Pose[3] += (601 - dy - left.Pose[5] * 49 - left.Pose[3]) * press;
            right.Pose[3] += (601 - dy - right.Pose[5] * 49 - right.Pose[3]) * press;
        }

        // ---- Colours ------------------------------------------------------------------------------------------------------

        private Tint Shade(Tint tint, float part = .3f) => tint.To(dusk, part);
        private Tint Dim(Tint tint, float part) => Shaggy ? Shade(tint, part) : tint.Tone(-part);
        private static Tint Bright(Tint tint, float part = .23f) => tint.To(Pale, part);
        private bool LongFur => pattern == CatPattern.Points || pattern == CatPattern.Swirls || pattern == CatPattern.Forest || pattern == CatPattern.Mane;
        private bool Barred => pattern == CatPattern.Bars || pattern == CatPattern.Swirls || pattern == CatPattern.Forest;

        private void Spot(float x, float y, float size)
        {
            g.Save();
            g.Move(x, y);
            g.Scale(size / 10, size / 10);
            g.Fill(Rosette, mark);
            Oval(.5f, .7f, 5.1f, 4.3f, fur.To(mark, .59f));
            g.Restore();
        }

        private void Oval(float x, float y, float across, float down, Tint tint, float turn = 0) =>
            g.Fill(path.Clear().Oval(x, y, across, down, turn), tint);

        // ---- Tail ---------------------------------------------------------------------------------------------------------

        private void Tail()
        {
            bool stub = pattern == CatPattern.Bobtail, plush = LongFur;
            float baseX = 295 + hips, baseY = 531 - air - 95 * up - 36 * low;
            float tipX = stub ? 404 + hips : 401 + hips + whip * 44 - low * 88;
            float tipY = stub ? 492 - air - 75 * up + whip * 24 : 380 - air - 124 * up - 147 * low + whip * 25 - (plush ? 40 : 0);
            float oneX = baseX + (stub ? 45 : 128), oneY = baseY + 34 + up * 72;
            float twoX = stub ? 430 : 475 + hips + whip * 33, twoY = tipY + 59;
            (float X, float Y) At(float t)
            {
                float v = 1 - t, p = v * v * v, q = 3 * t * v * v, r = 3 * t * t * v, s = t * t * t;
                return (baseX * p + oneX * q + twoX * r + tipX * s, baseY * p + oneY * q + twoY * r + tipY * s);
            }

            // To a place along the tail, facing along it.
            void On(float t)
            {
                var (x, y) = At(t);
                var (u, v) = At(t + .01f);
                g.Save();
                g.Move(x, y);
                g.Turn(MathF.Atan2(v - y, u - x));
            }

            tail.Clear();
            path.Clear().M(baseX, baseY).C(oneX, oneY, twoX, twoY, tipX, tipY).Flatten(tail, g.Closeness * .4f);
            g.Use(ink);
            g.Stroke(tail, tailWidth + 13);
            g.Use(0, tipY, 0, baseY + 40, Bright(plume, .22f), plume, Shade(plume, .41f));
            g.Stroke(tail, tailWidth);
            g.Save();
            g.ClipStroke(tail, tailWidth);
            if (pattern == CatPattern.Bars || pattern == CatPattern.Spots || pattern == CatPattern.Swirls || pattern == CatPattern.Tortie ||
                pattern == CatPattern.Patches)
                foreach (var t in Rings)
                {
                    On(t);
                    g.Scale(1, tailWidth / 68);
                    g.Fill(Ring, mark);
                    g.Restore();
                }

            g.Save();
            g.Move(-tailWidth * .18f, -tailWidth * .07f);
            g.Use(0, tipY, 0, baseY + 30, Tint.Of(0xfff2c6, 0x4c), Tint.Of(0xfff3cb, 0x22), Tint.Of(0xffffff, 0x09));
            g.Stroke(tail, tailWidth * .48f);
            g.Restore();
            if (plush)
                foreach (var t in Tufts)
                {
                    On(t);
                    g.Use(-47, -1, 61, 1, Shade(plume, .51f).Fade(0x26), Bright(plume, .34f).Fade(0x89), Bright(plume, .2f).Fade(0x26));
                    g.Fill(Tuft);
                    g.Fill(TuftShade, Shade(plume, .52f).Fade(0x9a));
                    g.Restore();
                }

            g.Restore();
            if (plush)
                foreach (var t in Tips)
                {
                    On(t);
                    g.Move(0, tailWidth / 2);
                    g.Fill(Lock, plume.Tone(.08f));
                    g.Stroke(LockLine, 4, ink);
                    g.Restore();
                }
        }

        // ---- Body and hind legs -------------------------------------------------------------------------------------------

        private sealed class Leg
        {
            public int Side;
            public float KneeX, KneeY, Paw;
            // The outside of a shaggy coat, before its tufts.
            public readonly Outline Edge = new Outline();
        }

        // The standing pose stretches the hocks; each hind paw stays put until the cat takes off.
        private void Body()
        {
            float stand;
            if (move == CatReaction.HighPounce)
            {
                CatReactions.At(Rise, time, lunge);
                stand = lunge[0];
            }
            else
            {
                stand = Cut((up - .13f) / .54f);
            }

            float load = stand * stand * (3 - 2 * stand), ground = 600 - air, top = 312 + dy, hip = Middle + hips * .74f;
            float seat = ground - 9 - 78 * up - 6 * low, sole = 10 * MathF.Sin(load * MathF.PI);
            var squat = move == CatReaction.HighPounce || move == CatReaction.WiggleDash ? Cut((top + air - 330) / 122) : 0;
            border.Clear();
            flank.Clear();
            Flank(legs[0], stand, load, ground, top, hip, seat, sole, squat, border);
            Flank(legs[1], stand, load, ground, top, hip, seat, sole, squat, flank);
            border.AddBackwards(flank);
            border.Shut();
            g.Use(0, top, 0, ground, Shade(fur, .32f), Bright(fur, .12f), fur, Shade(fur, Shaggy ? .24f : .38f));
            g.Fill(border);
            g.Use(ink);
            if (!Shaggy)
                g.Stroke(border, 7.5f);
            g.Save();
            g.Clip(border);
            float belly = (pattern == CatPattern.Bib ? 42 : pattern == CatPattern.Mask ? 76 : pattern == CatPattern.Spots ? 72 : 99) -
                up * (pattern == CatPattern.Bib ? 19 : 38);
            var middle = Middle + dx;
            if (pattern != CatPattern.Bib && pattern != CatPattern.Heart && !LongFur)
            {
                g.Use(0, top, 0, seat + 3, Shade(bib, .21f), Bright(bib, .32f), bib, Shade(bib, .31f));
                g.Fill(path.Clear().M(middle - 101, top - 28).Q(middle, top - 61, middle + 101, top - 28)
                    .C(middle + 103, top + 57, hip + belly + 23, seat - 137, hip + belly, seat - 74)
                    .Q(hip + belly - 6, seat - 29, hip + 17, seat + 22).L(hip - 17, seat + 22)
                    .Q(hip - belly + 6, seat - 29, hip - belly, seat - 74)
                    .C(hip - belly - 23, seat - 137, middle - 103, top + 57, middle - 101, top - 28).Z());
            }

            foreach (var leg in legs)
                Haunch(leg, hip, ground, load);
            if (pattern == CatPattern.Mane)
                Pelt(middle, hip, top, seat);
            else if (pattern == CatPattern.Forest)
                Belly(middle, hip, top, seat);

            // A narrow shadow shows which leg carries the weight, without drawing a seam up to the shoulder.
            var length = seat - top;
            for (var side = -1; side <= 1 && !Shaggy; side += 2)
            {
                g.Save();
                g.Move(hip, ground);
                g.Scale(side, 1);
                g.Alpha = (1 - Cut(up * 1.4f)) * Cut((length - 130) / 125) * .87f;
                g.Use(58, -134, 138, -113, dusk.Fade(0xa0), dusk.Fade(0x45), dusk.Fade(0));
                g.Fill(LegShadow);
                g.Restore();
            }

            if (pattern == CatPattern.Folds)
                foreach (var part in Folds)
                {
                    g.Save();
                    g.Move(middle + (hip - middle) * part, top + length * part);
                    g.Fill(Fold, mark.Fade(0x72));
                    g.Restore();
                }

            g.Restore();
            if (Shaggy)
            {
                // After the painted fur, which reaches up to the edge.
                g.Use(ink);
                g.Stroke(border, 4.3f);
            }

            var rear = pattern == CatPattern.Bib || pattern == CatPattern.Mask || pattern == CatPattern.Spots || LongFur && pattern != CatPattern.Mane
                ? paw : fur;
            foreach (var leg in legs)
            {
                g.Save();
                g.Move(leg.Paw, ground - sole);
                g.Scale(leg.Side, 1);
                g.Use(0, -44, 0, -2, Shade(rear, .05f), Bright(rear, .18f), Shade(rear, .32f));
                g.Fill(HindPaw);
                g.Stroke(HindPawLine, 4.6f, ink);
                g.Fill(HindPawShade, Dim(fur, .25f));
                g.Fill(HindToes, ink);
                g.Restore();
            }
        }

        // One side of the body from the neck down to the paw and back up between the legs, added to an outline.
        private void Flank(Leg leg, float stand, float load, float ground, float top, float hip, float seat, float sole, float squat, Outline into)
        {
            int i = leg.Side;
            float shift = i * hips * .74f, foot = 103 - 43 * load, pads = ground - 25 - sole;
            leg.KneeX = Middle + i * (181 - 61 * load - 11 * low + shift * .49f);
            leg.KneeY = seat - 90 + up * (47 - i * dx * .38f);
            leg.Paw = Middle + i * foot;
            float ankle = Middle + i * (foot + 33 + up * .6f), heel = ground - 30 - up * 31 - sole + up * dx * i * .14f;
            float waist = Middle + i * (126 - 17 * load + shift * .7f), waistY = leg.KneeY - 84 - up * 14 + 12 * squat;
            float neck = Middle + dx + i * 72, inside = leg.Paw - i * 33, groin = Middle + (hip - Middle) * .4f;
            // Down the outside, from the neck to the ankle.
            PaintPath Side(PaintPath on) => on
                .C(neck + i * (58 - 46 * squat), top - 4 - 58 * squat, waist - i * (26 - 20 * load + 8 * squat), waistY - 40 + 28 * squat, waist, waistY)
                .C(waist + i * (39 - 38 * load), waistY + 31 - 19 * squat, leg.KneeX + i * (4 - 2 * load - 2 * squat), leg.KneeY - 37, leg.KneeX, leg.KneeY)
                .C(leg.KneeX + i * (7 - 14 * load), leg.KneeY + 45 - 5 * load, ankle + i * (20 - 22 * load), heel + 7 - 31 * load, ankle, heel);

            if (Shaggy)
            {
                Side(path.Clear().M(neck, top - 25)).Flatten(leg.Edge.Clear(), g.Closeness);
                path.Clear().M(Middle + dx, top - 41).L(neck, top - 25);
                Shag(leg.Edge, i, look.Body.Shag * (1 + ruff * .16f), 8);
            }
            else
            {
                Side(path.Clear().M(Middle + dx, top - 41).L(neck, top - 25));
            }

            path.Q(ankle, pads - 7, leg.Paw + i * 35, pads).L(inside, pads)
                .C(inside + i * 6, pads - 41 * up, groin + i * (50 - 35 * load), seat + up, groin, seat)
                .Flatten(into, g.Closeness);
        }

        // The folded thigh tapers into the hock, and the marks follow that arc.
        private void Haunch(Leg leg, float hip, float ground, float load)
        {
            g.Save();
            g.Move(hip, leg.KneeY);
            g.Scale(leg.Side, 1);
            float k = (leg.KneeX - hip) * leg.Side, offset = (leg.Paw - hip) * leg.Side;
            switch (pattern)
            {
                case CatPattern.Spots:
                    Spot(k - 32, -55, 14);
                    Spot(k - 13, -21, 15);
                    Spot(k - 50, -5, 12);
                    Spot(k - 26, 19, 15);
                    Spot(k - 42, 52, 12);
                    break;
                case CatPattern.Patches:
                case CatPattern.Tortie:
                    Oval(k - 33, 5, 42, 48, leg.Side > 0 ? mark : plume, .4f);
                    Oval(k - 25, -57, 28, 32, leg.Side > 0 ? plume : mark, -.26f);
                    break;
                case CatPattern.Swirls:
                    g.Fill(Swirl, mark);
                    break;
                case CatPattern.Forest:
                    Stripes(k, load);
                    break;
                case CatPattern.Bars:
                    g.Fill(path.Clear().M(k - 45, -105).Q(k - 8, -112, k + 8, -151).L(k + 22, -114).Q(k - 5, -92, k - 45, -105)
                        .M(k - 62, -54).Q(k - 20, -48, k + 6, -91).L(k + 19, -55).Q(k - 16, -32, k - 62, -54)
                        .M(k - 61, -4).Q(k - 28, 6, k + 10, -36).L(k + 12, 0).Q(k - 28, 22, k - 61, -4)
                        .M(k - 68, 43).Q(k - 33, 48, k, 20).L(k + 8, 46).Q(k - 40, 68, k - 68, 43), mark);
                    break;
            }

            if (Shaggy)
            {
                g.Restore();
                return;
            }

            // The folded haunch has a curved light of its own, and a shadow where it touches.
            g.Save();
            g.Move(k, 0);
            g.Use(0, -100, 0, 94, Tint.Of(0x592418, 0x05), Tint.Of(0x602316, 0x39), Tint.Of(0x351310, 0x9e));
            g.Fill(HaunchShade);
            // Both belong to a folded thigh and fade as the cat stands up.
            g.Alpha = 1 - load * .55f;
            g.Fill(HaunchLight, fur.To(Tint.Of(0xfff4c8), .62f).Fade(0x5c));
            if (LongFur)
            {
                g.Alpha = 1 - load;
                g.Use(0, -30, 0, 78, Bright(fur, .25f).Fade(0x20), Shade(fur, .27f));
                g.Fill(HaunchFur);
            }

            g.Restore();
            g.Alpha = load * .56f;
            g.Fill(HockShade, ink.Fade(0x73));
            g.Alpha = 1;
            var length = ground - leg.KneeY;
            g.Fill(path.Clear().M(offset - 37, length - 7).Q(offset - 34, length - 59, offset - 8, length - 66)
                .Q(offset - 22, length - 50, offset - 15, length - 26).Z(), fur.Tone(.19f));
            g.Restore();
        }

        // ---- Chest --------------------------------------------------------------------------------------------------------

        // The fur of the chest follows the breastbone, behind the moving forelegs.
        private void Chest()
        {
            var depth = 1 - .54f * low;
            var coat = pattern == CatPattern.Heart || pattern == CatPattern.Folds ? fur : bib;
            var furry = pattern == CatPattern.Bib || LongFur || ruff > 0;
            // Low on the floor its tip stays above the paws.
            if (furry)
                depth = MathF.Min(depth, (582 - air - dy - 325) / (184 * RuffLength));
            g.Save();
            g.Move(Middle + dx, dy + 325);
            g.Scale(1, depth);
            if (furry)
                Ruff(coat);
            else
                Breast();
            g.Restore();
            g.Save();
            g.Move(Middle + dx, dy + 324);
            g.Scale(1, depth);
            g.Use(0, 8, 0, 74, ink.Fade(0x99), ink.Fade(0x62), ink.Fade(0));
            g.Fill(ChinShadow);
            g.Restore();
        }

        private float RuffLength => (LongFur ? 1.12f : .87f) + ruff * .12f;

        private void Ruff(Tint coat)
        {
            g.Scale(LongFur ? 1.07f : .88f, RuffLength);
            Tint light = Bright(coat, .56f), shade = Shade(coat, LongFur ? .39f : .26f);
            g.Use(-79, 15, 71, 119, Shade(coat, .28f), light, bib, shade);
            g.Fill(RuffShape);
            g.Stroke(RuffShape, 2.9f, Shade(coat, .42f));
            g.Use(0, 33, 0, 129, shade, light, bib);
            g.Fill(RuffInner);
            if (!LongFur && ruff < 2)
                return;
            g.Fill(RuffTop, light);
            for (var side = -1; side <= 1; side += 2)
            {
                g.Save();
                g.Scale(side, 1);
                g.Use(3, 70, 28, 128, Bright(bib, .68f).Fade(0), Shade(bib, .39f).Fade(0x87), Bright(bib, .7f).Fade(0x8c));
                g.Fill(RuffLockLow);
                g.Use(72, 44, 49, 114, Shade(bib, .43f).Fade(0xca), Bright(bib, .53f).Fade(0xab));
                g.Fill(RuffLockSide);
                g.Use(10, 0, 70, 55, shade.Fade(0x65), light.Fade(0x9c));
                g.Fill(RuffLockHigh);
                g.Restore();
            }
        }

        private void Breast()
        {
            if (pattern == CatPattern.Spots || pattern == CatPattern.Bars)
            {
                g.Use(0, 33, 0, 150, Shade(bib, .21f), Bright(bib, .46f), bib);
                g.Fill(BreastShape);
                for (var side = -1; side <= 1; side += 2)
                {
                    g.Save();
                    g.Scale(side, 1);
                    g.Fill(BreastBars, mark);
                    g.Restore();
                }
            }

            if (pattern == CatPattern.Heart)
                g.Fill(Heart, look.Heart);
            if (look.Body.Plush)
            {
                g.Use(0, 30, 0, 120, Shade(bib, .25f), Bright(bib, .24f), bib.Fade(0x11));
                g.Fill(PlushBreast);
            }
        }

        // ---- Head ---------------------------------------------------------------------------------------------------------

        private void Head(float x, float y, float degrees)
        {
            float turn = degrees * Degree, wide = Shaggy ? 1 : look.Body.Plush ? 1.10f : 1.015f, drop = young ? 84 : 69;
            var soles = g.Down(Middle, 588 - air);
            g.Save();
            if (settled < 1)
            {
                // On its way between the two: its chin's place, its angle and its size are in between.
                float tall = size * age, far = settled;
                g.Move(Middle, 600);
                g.Scale(1 / (tall * build), 1 / tall);
                g.Move(-standX - travel, -FootY - (size - 1) * 143);
                g.Move(Between(FootX + (face.ChinX - PortraitX) * Measure, standX + travel + tall * (build * x - MathF.Sin(turn) * drop), far),
                    Between(FootY + (face.ChinY - PortraitY) * Measure, FootY + (size - 1) * 143 + tall * (y - 304 + MathF.Cos(turn) * drop), far));
                g.Turn(turn * far);
                g.Scale(Between(Measure, tall * headSize * wide, far), Between(Measure, tall * headSize, far));
            }
            else
            {
                g.Move(Middle + x, 296 + y);
                g.Scale(1 / build, 1);
                g.Turn(turn);
                g.Move(0, drop);
                g.Scale(headSize * wide, headSize);
            }

            var (strike, back, gaze, jaw) = CatReactions.Face(move, time);
            // The face is cut from the cat's portrait, which has its palette's colour already.
            g.Dye = null;
            face.Paint(g, strike, back, gaze * way, jaw, (FootY + (size - 1) * 143) * g.Height / Square, soles);
            g.Dye = look.Dye;
            g.Restore();
        }

        private static float Between(float from, float to, float part) => from + (to - from) * part;

        // Standing tall it tips its head back between the swats, which shows the underside of the jaw.
        private void Nod()
        {
            CatReactions.At(CatReactions.Nods, time, nod);
            float pitch = nod[0], lean = nod[1] * way;
            if (pitch <= 0)
            {
                Head(dx, dy, tilt + lean);
                return;
            }

            g.Save();
            g.Move(Middle + dx - 9 * pitch * way, 298 + dy);
            g.Turn((tilt + lean) * Degree);
            g.Move(-Middle, -298);
            if (!Shaggy)
            {
                float lower = 356 - 8 * pitch, side = 295 - pitch * 24;
                g.Use(0, 307, 0, lower, Shade(bib, .34f), bib.Tone(-.11f), bib.Tone(-.05f));
                g.Fill(path.Clear().M(111, side).C(139, lower + 19, 288, lower + 19, 317, side).L(269, 276).L(150, 279).Z());
                g.Fill(path.Clear().M(126, 321 - 28 * pitch).Q(211, 388 - 7 * pitch, 303, 318 - 28 * pitch)
                    .Q(218, 392 + 3 * pitch, 126, 321 - pitch * 28), Shade(bib, .7f).Fade(0x69));
            }

            g.Move(Middle, 314 - pitch * 32);
            g.Scale(1 - .048f * pitch, 1 - .048f * pitch);
            g.Move(-Middle, -314);
            Head(0, 0, 0);
            g.Restore();
        }

        // ---- Forelegs -----------------------------------------------------------------------------------------------------

        // Where an arm is drawn, mirrored for the left one.
        private void ToArm(Arm arm)
        {
            g.Save();
            g.Move(Middle + dx, dy);
            g.Scale(arm.Side, 1);
            g.Move(-Middle, 0);
        }

        // Works out an arm and paints its upper half, behind the chest and the head.
        private void Upper(Arm arm)
        {
            var p = arm.Pose;
            float reach = Cut((p[2] - 288) / 68) * Cut((422 - p[3]) / 95), shift = reach * ((1 / build - 1) * 120 + (young ? 36 : 18));
            p[2] += shift;
            p[0] += shift * .47f;
            p[5] *= 1 + MathF.Max(0, .83f - build) * .7f;
            // The shoulder of a shaggy cat has a line all round, and stays above the seat.
            if (Shaggy)
                p[1] = MathF.Min(p[1], 561 - air - 78 * up - 6 * low - dy);
            float ex = p[0], ey = p[1], wx = p[2], wy = p[3], lift = Cut((430 - wy) / 135);
            const float X = 284, Y = 329;
            float root = X - 39, lower = Y + 52 - lift * 18, thick = Thick(wy), thin = 30 - 3 * (1 - Cut((wy - 463) / 90));
            float length = MathF.Sqrt((ex - wx) * (ex - wx) + (ey - wy) * (ey - wy)), turn = MathF.Atan2(ex - wx, wy - ey);

            // Its foreleg has one too, and the shoulder goes no farther than that.
            float close = g.Closeness, round = Shaggy ? 26 : 44;
            path.Clear().M(X - 60, Y - 36).Q(X - 58, Y + 14, root, lower)
                .C(root + 14, lower + 38, ex - 31, ey + round - 7 - lift * 5, ex - 9 * lift, ey + round)
                .C(ex + round + 10 - 6 * lift, ey + round, ex + round + 7, Y + 17, X + 9, Y - 48).Z().Flatten(arm.Shoulder.Clear(), close);
            path.Clear().M(-thick, 0).C(-thick, length * .44f, -thin, length * .7f, -thin, length)
                .C(-thin, length + 35, thin, length + 35, thin, length)
                .C(thin, length * .7f, thick, length * .44f, thick, 0)
                .C(thick, -thick * 1.29f, -thick, -thick * 1.29f, -thick, 0).Z().Flatten(shaft.Clear(), close);
            float cos = MathF.Cos(turn), sin = MathF.Sin(turn);
            shaft.Place(cos, sin, -sin, cos, ex, ey);
            Toes.Flatten(toes.Clear(), close / p[5]);
            cos = MathF.Cos(p[4] * Degree) * p[5];
            sin = MathF.Sin(p[4] * Degree) * p[5];
            toes.Place(cos, sin, -sin, cos, wx, wy);
            joiner.Join(shaft, toes, arm.Fore);
            if (!Shaggy)
            {
                joiner.Join(arm.Fore, arm.Shoulder, arm.Rim);
                Edge(arm.Rim, X + 9, Y - 48, wx - sin * 48, wy + cos * 48, wx, wy, arm.Edge);
            }

            ToArm(arm);
            g.Use(X, Y, X + 35, ey + 44, fur, Bright(fur, .16f), Shade(fur, .22f));
            g.Fill(arm.Shoulder);
            g.Save();
            g.Clip(arm.Shoulder);
            g.Fill(ArmBib, bib);
            if (Barred)
            {
                g.Alpha = (1 - lift * .86f) * (1 - low * .55f) * Cut((wy - 290) / 149);
                g.Fill(ArmBar, mark);
            }

            g.Restore();
            if (Shaggy)
            {
                g.Use(X - 20, 0, X + 30, 0, ink.Fade(0), ink);
                g.Stroke(arm.Shoulder, 4.4f);
            }
            else
            {
                UseLine(arm);
                g.Stroke(arm.Edge, 6);
            }

            g.Restore();
        }

        private static float Thick(float wristY) => 42 - 6 * (1 - Cut((wristY - 463) / 90));

        // The outline fades where the arm lies on the body.
        private void UseLine(Arm arm) => g.Use(arm.Pose[0] - 36, arm.Pose[1], arm.Pose[0] + 38, arm.Pose[1],
            Tint.Of(0x522512, (int)(255 * (1 - Cut((arm.Pose[2] - 300) / 55)) + .5f)), ink, ink);

        // The outline from the shoulder to the paw's tip on the side that faces away from the body, smoothed.
        private void Edge(Outline rim, float fromX, float fromY, float toX, float toY, float wristX, float wristY, Outline into)
        {
            // Points every two units all the way round.
            var count = 0;
            float turn = 0;
            int last = rim.To(0);
            for (var i = 0; i < last; i++)
            {
                var next = i + 1 == last ? 0 : i + 1;
                float x = rim.X[i], y = rim.Y[i], ux = rim.X[next] - x, uy = rim.Y[next] - y;
                turn += x * rim.Y[next] - y * rim.X[next];
                var parts = Math.Max(1, (int)MathF.Ceiling(MathF.Sqrt(ux * ux + uy * uy) / 2));
                if (count + parts > ringX.Length)
                {
                    Array.Resize(ref ringX, (count + parts) * 2);
                    Array.Resize(ref ringY, (count + parts) * 2);
                }

                for (var j = 0; j < parts; j++, count++)
                {
                    ringX[count] = x + ux * j / parts;
                    ringY[count] = y + uy * j / parts;
                }
            }

            int start = Nearest(count, fromX, fromY), tip = Nearest(count, toX, toY), way = turn > 0 ? 1 : -1;
            var steps = ((tip - start) * way + count) % count;
            into.Clear();
            into.Begin(ringX[start], ringY[start]);
            for (var i = 1; i <= steps; i++)
            {
                var at = ((start + i * way) % count + count) % count;
                float x = ringX[at], y = ringY[at];
                var close = (x - wristX) * (x - wristX) + (y - wristY) * (y - wristY) < 43 * 43;
                var spread = Math.Min(Math.Min(i, steps - i), close ? 1 : 8);
                float sumX = 0, sumY = 0;
                for (var j = -spread; j <= spread; j++)
                {
                    var k = ((at + j * way) % count + count) % count;
                    sumX += ringX[k];
                    sumY += ringY[k];
                }

                into.Add(sumX / (2 * spread + 1), sumY / (2 * spread + 1));
            }
        }

        private int Nearest(int count, float x, float y)
        {
            var best = 0;
            var nearest = float.MaxValue;
            for (var i = 0; i < count; i++)
            {
                float u = ringX[i] - x, v = ringY[i] - y, far = u * u + v * v;
                if (far >= nearest)
                    continue;
                nearest = far;
                best = i;
            }

            return best;
        }

        // The forearm and the paw, in front of the head, or the paw alone.
        private void Reach(Arm arm, bool pawOnly = false)
        {
            var p = arm.Pose;
            float ex = p[0], ey = p[1], wx = p[2], wy = p[3];
            float thick = Thick(wy), length = MathF.Sqrt((ex - wx) * (ex - wx) + (ey - wy) * (ey - wy)), turn = MathF.Atan2(ex - wx, wy - ey);
            float sin = MathF.Sin(turn), cos = MathF.Cos(turn);
            // A gradient from one place along the forearm to another.
            void Along(float from, float to, Tint one, Tint two, Tint three) =>
                g.Use(ex - sin * from, ey + cos * from, ex - sin * to, ey + cos * to, one, two, three);

            ToArm(arm);
            g.Save();
            if (Shaggy)
            {
                Along(-thick * 1.2f, MathF.Max(length * .55f, 22), Shade(fur, .3f), fur, fur.Tone(.06f));
                if (!pawOnly)
                    g.Fill(arm.Fore);
            }
            else
            {
                Along(-thick * .95f, 5, fur.Fade(0), fur.Fade(0xef), fur);
                g.Fill(arm.Fore);
                Along(-thick * .1f, MathF.Max(length * .55f, 22), fur.Fade(0), fur, fur.Tone(.06f));
                g.Fill(arm.Fore);
            }

            g.Clip(arm.Fore);
            if (!pawOnly)
            {
                g.Save();
                g.Move(ex, ey);
                g.Turn(turn);
                g.Use(-thick, 0, thick, 0, dusk.Fade(0x99), dusk.Fade(0x32), dusk.Fade(0), Tint.Of(0xfff5da, 0x2e), dusk.Fade(0x3a));
                for (var i = 0; i < 6; i++)
                {
                    g.Alpha = (i + .5f) / 6;
                    g.Fill(path.Clear().Box(-thick, i * 5, thick * 2, 5));
                }

                g.Alpha = 1;
                if (length > 30)
                    g.Fill(path.Clear().Box(-thick, 30, thick * 2, length - 30));
                Sleeve(arm.Side, thick, length);
                g.Restore();
            }

            ToPaw(arm);
            g.Clip(Toes);
            Paw(arm);
            g.Restore();
            if (Shaggy)
            {
                // Softer at the elbow, which goes over into the fur behind it.
                Along(-thick * .9f, thick * .5f, Shade(fur, .55f), Shade(fur, .7f), ink);
                g.Stroke(arm.Fore, 4.4f);
                g.Restore();
                return;
            }

            // The shoulder's line stays behind the head; only a raised paw may cover it.
            g.Save();
            g.ClipStroke(arm.Fore, 8);
            g.Clip(OutsideHead);
            g.Use(300, 374, 301, 423, ink, ink, ink.Fade(0x22));
            g.Stroke(arm.Rim, 5.4f);
            g.Restore();
            g.Save();
            g.ClipStroke(arm.Fore, 7);
            UseLine(arm);
            g.Stroke(arm.Edge, 4.4f);
            Along(length * .37f, length + 18, ink.Fade(0), ink.Fade(0x85), ink);
            g.Stroke(arm.Rim, 4.85f);
            g.Restore();
            g.Restore();
        }

        // To the paw, which hangs down from the wrist.
        private void ToPaw(Arm arm)
        {
            g.Move(arm.Pose[2], arm.Pose[3]);
            g.Turn(arm.Pose[4] * Degree);
            g.Scale(arm.Pose[5], arm.Pose[5]);
        }

        // The toes, and the pads of a paw that shows its underside.
        private void Paw(Arm arm)
        {
            var toe = pattern == CatPattern.Tortie && arm.Side < 0 ? mark : paw;
            g.Use(0, -9, 0, 54, toe, Bright(toe, .32f), toe, Shade(toe, .34f));
            g.Fill(ToeBack);
            g.Fill(ToeShade, Dim(toe, .21f));
            g.Fill(ToeLines, ink);
            g.Fill(ToeTop, Dim(toe, .29f).Fade(0xa0));
            var pads = MathF.Max(0, 1.32f * arm.Pose[6] - .32f);
            if (pads <= .29f)
                return;
            g.Move(-29 * (1 - pads), 18);
            g.Scale(pads, .9f);
            g.Fill(Pad, Tint.Of(0xf59079));
            g.Stroke(Pad, 2.2f, Tint.Of(0x9c461f));
            for (var i = 0; i < 3; i++)
            {
                float x = i == 0 ? -25 : i == 1 ? 0 : 24, y = i == 1 ? 16 : 9;
                Oval(x, y, 7.6f, 8.6f, Tint.Of(0xac4624));
                Oval(x, y, 5.9f, 6.9f, Tint.Of(0xff9a85));
            }
        }

        // The marks on a forearm, which runs down from 0 to its length.
        private void Sleeve(int side, float thick, float length)
        {
            if (pattern == CatPattern.Points || pattern == CatPattern.Mask)
            {
                g.Use(0, -thick * .76f, 0, length, mark.Fade(0), mark.Fade(pattern == CatPattern.Points ? 0xb5 : 0x47), mark.Fade(0xf4));
                g.Fill(path.Clear().Box(-thick, -thick * .76f, thick * 2, length + thick + 35));
            }

            if (pattern == CatPattern.Spots)
            {
                Spot(12, length * .08f, 14);
                Spot(-7, length * .43f, 13);
                Spot(14, length * .75f, 11);
            }

            if (pattern == CatPattern.Points || pattern == CatPattern.Bib || pattern == CatPattern.Tortie && side < 0)
            {
                var sock = pattern == CatPattern.Tortie ? mark : paw;
                g.Use(0, 0, 0, length + 10, sock.Fade(0), sock.Fade(0), sock.Fade(0), sock.Fade(0x11), sock);
                g.Fill(path.Clear().Box(-50, -10, 100, length + 35));
            }

            if (!Barred)
                return;
            // Bars that taper, broad on the outside and soft towards the chest.
            g.Alpha = Cut((length - 15) / 58);
            g.Use(-thick, 0, thick, 0, mark.Fade(0), mark, mark);
            float l = length;
            g.Fill(path.Clear().M(-30, l * .39f).C(-12, l * .22f - 24, 27, l * .03f - 22, 51, l * .1f + 1).L(47, l * .13f + 29)
                .Q(24, l * .1f - 5, -32, l * .39f));
            g.Fill(path.Clear().M(-24, l * .73f).Q(10, l * .38f - 9, 40, l * .51f).L(37, l * .77f).Q(12, l * .51f, -24, l * .73f));
        }

        private static float Cut(float t) => t < 0 ? 0 : t > 1 ? 1 : t;

        // ---- Shapes that never change -------------------------------------------------------------------------------------

        private static readonly float[] Rings = { .28f, .52f, .75f, .94f };
        private static readonly float[] Tufts = { .34f, .56f, .78f, .92f };
        private static readonly float[] Tips = { .4f, .55f, .72f, .88f };
        private static readonly float[] Folds = { .36f, .42f, .5f };
        private static readonly float[][] Rise =
        {
            new[] { 0f, 0 }, new[] { .34f, 0 }, new[] { .54f, 1 }, new[] { .95f, 1 }, new[] { 1.09f, .72f }, new[] { 1.32f, 0 },
        };

        private static readonly PaintPath Rosette = PaintPath.Of("M-11 1 C-12 -7 -4 -12 4 -9 Q14 -6 10 4 Q8 12 -3 10 Q-11 9 -11 1");
        private static readonly PaintPath Ring = PaintPath.Of("M-19 -45 Q9 0 -18 45 H13 Q42 0 12 -45Z");
        private static readonly PaintPath Tuft =
            PaintPath.Of("M-59 -40 Q14 -55 63 4 Q21 -30 -32 -18 Q15 -20 47 22 Q-8 -16 -58 14 Q-23 -15 -59 -40Z");
        private static readonly PaintPath TuftShade = PaintPath.Of("M-32 14 Q8 -5 39 26 Q12 10 -32 14");
        private static readonly PaintPath Lock = PaintPath.Of("M-15 -12 Q9 -21 42 13 Q9 -2 -17 5");
        private static readonly PaintPath LockLine = PaintPath.Of("M23 -4 Q33 2 42 13 Q16 1 -12 5");
        private static readonly PaintPath LegShadow =
            PaintPath.Of("M95 -213 Q62 -123 95 -33 Q131 -7 163 -60 Q139 -2 84 -10 Q47 -44 67 -118Z");
        private static readonly PaintPath Fold = PaintPath.Of("M-49 1 Q1 18 49 0 Q16 26 -49 1");
        private static readonly PaintPath HindPaw =
            PaintPath.Of("M-36 -35 C-20 -53 17 -49 34 -33 C46 -24 50 -3 21 -3 Q6 1 -9 -3 Q-42 -1 -40 -18 Q-40 -28 -35 -35Z");
        private static readonly PaintPath HindPawLine =
            PaintPath.Of("M32 -37 C49 -23 49 -3 21 -3 Q6 1 -9 -3 Q-44 -1 -40 -21 Q-39 -30 -33 -36");
        private static readonly PaintPath HindPawShade = PaintPath.Of("M-34 -33 Q-11 -52 22 -39 Q-7 -48 -34 -33");
        private static readonly PaintPath HindToes = PaintPath.Of("M20 -3 Q21 -17 13 -24 Q19 -13 15 -3 M-9 -2 Q-8 -20 -16 -25 Q-12 -12 -14 -2");
        private static readonly PaintPath Swirl = PaintPath.Of(
            "M44 -40 Q80 -75 132 -53 Q180 -17 132 4 Q67 27 87 -28 Q104 -44 126 -18 Q107 -24 109 -11 Q140 -4 142 -27 Q119 -64 59 -22Z");
        private static readonly PaintPath HaunchShade =
            PaintPath.Of("M-107 -136 C-48 -145 18 -99 21 2 Q12 102 -95 121 L-106 66 C-38 90 2 23 -16 -44 Q-35 -104 -107 -136");
        private static readonly PaintPath HaunchLight = PaintPath.Of("M-58 -94 Q-19 -84 -14 -27 Q-21 -59 -56 -70Z");
        private static readonly PaintPath HaunchFur =
            PaintPath.Of("M-68 78 Q-17 69 -10 16 L-31 27 Q-12 10 -12 -15 Q-42 8 -52 5 L-28 -21 Q-51 -11 -65 -19");
        private static readonly PaintPath HockShade = PaintPath.Of("M44 -3 Q24 21 18 51 Q18 19 44 -3");
        private static readonly PaintPath ChinShadow = PaintPath.Of("M-104 -5 Q-96 52 -66 55 Q6 89 80 50 Q101 36 105 -5Z");
        private static readonly PaintPath RuffShape = PaintPath.Of(
            "M-94 3 Q-115 22 -109 57 L-95 41 Q-97 69 -75 91 L-75 74 C-70 110 -30 122 -23 143 L-22 129 Q0 150 -3 184 Q13 162 20 133 " +
            "L23 144 Q60 114 68 83 L75 99 Q94 73 95 45 L107 58 Q117 26 94 3 Q0 -51 -94 3Z");
        private static readonly PaintPath RuffInner = PaintPath.Of(
            "M-62 19 Q-91 54 -60 86 Q-67 55 -48 47 Q-44 80 -21 99 Q-32 72 -18 65 Q-4 85 -4 124 Q23 99 27 64 Q40 74 39 87 Q67 61 61 32Z");
        private static readonly PaintPath RuffTop = PaintPath.Of(
            "M-94 25 C-77 48 -53 25 -20 48 Q-35 33 -51 26 Q-5 29 18 56 Q17 42 0 30 Q57 30 87 64 Q70 41 76 16Z");
        private static readonly PaintPath RuffLockLow =
            PaintPath.Of("M9 78 Q14 107 4 149 Q17 130 20 115 L19 122 Q45 102 49 80 Q40 99 25 104 L30 78 Q25 98 15 105Z");
        private static readonly PaintPath RuffLockSide = PaintPath.Of("M46 71 Q63 76 84 46 Q79 101 42 110 Q55 94 55 85 L42 95Z");
        private static readonly PaintPath RuffLockHigh =
            PaintPath.Of("M42 44 Q21 74 26 97 Q28 77 42 73 L38 86 Q66 66 69 37 Q57 59 46 60 L56 46Z");
        private static readonly PaintPath BreastShape = PaintPath.Of("M-76 5 Q0 -43 76 5 Q60 106 0 149 Q-60 111 -76 5Z");
        private static readonly PaintPath BreastBars =
            PaintPath.Of("M99 43 Q74 38 25 51 Q60 72 87 65Z M91 84 Q70 77 34 87 Q66 105 76 104Z");
        private static readonly PaintPath Heart = PaintPath.Of("M-30 68 Q-35 40 -19 38 Q-7 36 0 46 Q12 30 27 42 Q44 58 0 100Z");
        private static readonly PaintPath PlushBreast = PaintPath.Of("M-90 38 Q-73 76 -35 94 L-40 81 Q-5 113 4 119 Q68 94 87 46Z");
        private static readonly PaintPath ArmBib = PaintPath.Of("M256 290 Q277 359 226 449 L184 446 L170 301Z");
        private static readonly PaintPath ArmBar = PaintPath.Of("M263 391 Q328 367 347 319 L362 359 Q343 382 263 391");
        private static readonly PaintPath Toes =
            PaintPath.Of("M-31 5 C-47 22 -37 52 -15 45 C-8 52 8 52 15 45 C37 52 46 22 31 5 C17 -13 -17 -13 -31 5Z");
        private static readonly PaintPath ToeBack = PaintPath.Of("M-44 -9 L44 -9 L45 52 L-44 52Z");
        private static readonly PaintPath ToeShade = PaintPath.Of("M-40 19 Q-36 43 -16 41 Q0 50 15 41 Q36 43 39 19 L40 59 L-40 59Z");
        private static readonly PaintPath ToeLines =
            PaintPath.Of("M-19 47 Q-23 36 -15 27 Q-20 36 -14 46 M16 47 Q21 36 13 26 Q17 37 12 46");
        private static readonly PaintPath ToeTop = PaintPath.Of("M-29 5 Q-9 -7 20 0 Q-9 -11 -29 5");
        private static readonly PaintPath Pad = PaintPath.Of("M-16 -9 C-22 -3 -16 5 -9 3 Q0 0 9 3 C20 6 22 -6 11 -10 Q0 -23 -10 -10Z");
        private static readonly PaintPath OutsideHead = PaintPath.Of("M305 302 Q326 354 369 408 L525 420 L518 163 L311 157Z");
    }
}
