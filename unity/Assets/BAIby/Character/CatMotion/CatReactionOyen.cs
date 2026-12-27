using System;

namespace BAIby.Character
{
    // Grown Oyen has a drawing of his own in GPT's pack, the one the others were made after (oyen.cjs): softer, with a folded
    // chin, painted straight in his portrait's own pixels, and with a head that GPT drew angry (Resources/BAIby/CatMotion/Oyen).
    // He moves as the others do, so only the painting is here, with the colours and shapes of that program.
    internal sealed partial class CatReactionRig
    {
        private static readonly Tint OyenInk = Tint.Of(0x522512), OyenFur = Tint.Of(0xfa9732), OyenBib = Tint.Of(0xfbd19c),
            OyenStripe = Tint.Of(0xb4521c);

        private void DrawOyen(Arm one, Arm two)
        {
            OyenTail();
            OyenBody();
            OyenUpper(one);
            OyenUpper(two);
            OyenChest();
            if (move == CatReaction.StandingSix)
                OyenNod();
            else
                OyenHead(dx, dy, tilt);
            OyenReach(one);
            OyenReach(two);
        }

        private void OyenTail()
        {
            float baseX = 295 + hips, baseY = 531 - air - 95 * up - 36 * low;
            float tipX = 401 + hips + whip * 44 - low * 88, tipY = 380 - air - 124 * up - 147 * low + whip * 25;
            float oneX = baseX + 128, oneY = baseY + 34 + up * 72, twoX = 475 + hips + whip * 33, twoY = tipY + 59;
            path.Clear().M(baseX, baseY).C(oneX, oneY, twoX, twoY, tipX, tipY).Flatten(tail.Clear(), g.Closeness * .4f);
            g.Use(OyenInk);
            g.Stroke(tail, 78);
            g.Use(0, tipY, 0, baseY + 40, Tint.Of(0xffa644), OyenFur, Tint.Of(0xea7820));
            g.Stroke(tail, 68);
            g.Save();
            g.ClipStroke(tail, 68);
            foreach (var t in Rings)
            {
                var (x, y) = Curve(baseX, baseY, oneX, oneY, twoX, twoY, tipX, tipY, t);
                var (u, v) = Curve(baseX, baseY, oneX, oneY, twoX, twoY, tipX, tipY, t + .01f);
                g.Save();
                g.Move(x, y);
                g.Turn(MathF.Atan2(v - y, u - x));
                g.Fill(Ring, OyenStripe);
                g.Restore();
            }

            g.Restore();
        }

        private void OyenBody()
        {
            var (load, ground, top, hip, seat, sole) = Stance();
            g.Use(0, top, 0, ground, Tint.Of(0xffad42), Tint.Of(0xffa238), OyenFur, Tint.Of(0xeb7927));
            g.Fill(border);
            g.Use(OyenInk);
            g.Stroke(border, 5);
            g.Save();
            g.Clip(border);
            float belly = 106 - 40 * up, middle = Middle + dx;
            g.Use(0, top, 0, seat + 3, Tint.Of(0xffdca9), OyenBib, Tint.Of(0xfcc890), Tint.Of(0xeda46b));
            g.Fill(Belly(middle, top, hip, seat, belly));
            foreach (var leg in legs)
            {
                g.Save();
                g.Move(hip, leg.KneeY);
                g.Scale(leg.Side, 1);
                float k = (leg.KneeX - hip) * leg.Side, offset = (leg.Paw - hip) * leg.Side, length = ground - leg.KneeY;
                g.Fill(HaunchBars(k), OyenStripe);
                g.Alpha = load * .78f;
                g.Fill(HockShade, Tint.Of(0xbb5d24, 0x73));
                g.Alpha = 1;
                g.Fill(HockLight(offset, length), Tint.Of(0xffb557));
                g.Restore();
            }

            // The folds of his belly show as it stretches.
            var tall = seat - top;
            g.Alpha = Cut((tall - 140) / 190);
            for (var i = 0; i < 2; i++)
            {
                float part = .38f + i * .2f, x = middle + (hip - middle) * part, y = top + tall * part, wide = 79 - 18 * i;
                g.Fill(path.Clear().M(x - wide, y).Q(x, y + 35 - 7 * i, x + wide, y).Q(x, y + 50 - 7 * i, x - wide, y), Tint.Of(0xdd8c4e, 0x60));
            }

            g.Restore();
            foreach (var leg in legs)
            {
                g.Save();
                g.Move(leg.Paw, ground - sole);
                g.Scale(leg.Side, 1);
                g.Use(0, -44, 0, -2, Tint.Of(0xff9e36), Tint.Of(0xffa338), Tint.Of(0xed7c22));
                g.Fill(HindPaw);
                g.Stroke(HindPawLine, 4.6f, OyenInk);
                g.Fill(HindPawShade, Tint.Of(0xbd581d));
                g.Fill(HindToes, OyenInk);
                g.Restore();
            }
        }

        private void OyenUpper(Arm arm)
        {
            var p = arm.Pose;
            Shape(arm);
            var lift = Cut((430 - p[3]) / 135);
            ToArm(arm);
            g.Use(ArmX, ArmY, ArmX + 35, p[1] + 44, OyenFur, Tint.Of(0xff9e39), Tint.Of(0xed8024));
            g.Fill(arm.Shoulder);
            g.Save();
            g.Clip(arm.Shoulder);
            g.Fill(ArmBib, OyenBib);
            g.Alpha = (1 - lift * .86f) * (1 - low * .55f) * Cut((p[3] - 290) / 149);
            g.Fill(ArmBar, OyenStripe);
            g.Restore();
            UseLine(arm, OyenInk);
            g.Stroke(arm.Edge, 4.45f);
            g.Restore();
        }

        private void OyenChest()
        {
            var depth = 80 - 43 * low;
            g.Save();
            g.Move(Middle + dx, dy + 318);
            g.Use(0, 0, 0, depth, OyenBib, Tint.Of(0xfcd39f));
            g.Fill(path.Clear().M(-85, -25).Q(0, -61, 85, -25).Q(70, depth - 4, 0, depth).Q(-70, depth - 4, -85, -25));
            g.Fill(path.Clear().M(-58, depth - 20).Q(-7, depth + 6, 58, depth - 20).Q(0, depth + 20, -58, depth - 20), Tint.Of(0xf0b276));
            g.Restore();
        }

        private void OyenHead(float x, float y, float degrees)
        {
            g.Save();
            g.Move(Middle + x, 298 + y);
            g.Turn(degrees * Degree);
            g.Move(-Middle, -298);
            g.Fill(OyenChinShade, Tint.Of(0xae4e1c, 0x2e));
            face.PaintDrawn(g, (FootY + (size - 1) * 143) * g.Height / Square);
            g.Restore();
        }

        private void OyenNod()
        {
            CatReactions.At(CatReactions.Nods, time, nod);
            float pitch = nod[0], lean = nod[1] * way;
            if (pitch <= 0)
            {
                OyenHead(dx, dy, tilt + lean);
                return;
            }

            g.Save();
            g.Move(Middle + dx - 9 * pitch * way, 298 + dy);
            g.Turn((tilt + lean) * Degree);
            g.Move(-Middle, -298);
            float lower = 356 - 8 * pitch;
            g.Use(0, 307, 0, lower, Tint.Of(0xdd8d47), Tint.Of(0xedab73), Tint.Of(0xf6bf84));
            g.Fill(Jaw(pitch, lower));
            g.Fill(JawFold(pitch), Tint.Of(0x9a4318, 0x69));
            g.Move(Middle, 314 - pitch * 32);
            g.Scale(1 - .048f * pitch, 1 - .048f * pitch);
            g.Move(-Middle, -314);
            OyenHead(0, 0, 0);
            g.Restore();
        }

        private void OyenReach(Arm arm)
        {
            var p = arm.Pose;
            float ex = p[0], ey = p[1], wx = p[2], wy = p[3], degrees = p[4], size = p[5], pads = p[6];
            float thick = Thick(wy), length = MathF.Sqrt((ex - wx) * (ex - wx) + (ey - wy) * (ey - wy)), turn = MathF.Atan2(ex - wx, wy - ey);
            float sin = MathF.Sin(turn), cos = MathF.Cos(turn);
            void Along(float from, float to, Tint one, Tint two, Tint three) =>
                g.Use(ex - sin * from, ey + cos * from, ex - sin * to, ey + cos * to, one, two, three);

            ToArm(arm);
            g.Save();
            Along(-thick * .95f, 5, OyenFur.Fade(0), OyenFur.Fade(0xef), OyenFur);
            g.Fill(arm.Fore);
            Along(-thick * .1f, MathF.Max(length * .55f, 22), OyenFur.Fade(0), OyenFur, Tint.Of(0xff9e35));
            g.Fill(arm.Fore);
            g.Clip(arm.Fore);
            g.Save();
            g.Move(ex, ey);
            g.Turn(turn);
            g.Alpha = Cut((length - 15) / 58);
            g.Use(-thick, 0, thick, 0, Tint.Of(0xc46527, 0), Tint.Of(0xbd5923), Tint.Of(0xae4c1c));
            g.Fill(SleeveBarHigh(length));
            g.Fill(SleeveBarLow(length));
            g.Restore();

            g.Move(wx, wy);
            g.Turn(degrees * Degree);
            g.Scale(size, size);
            g.Clip(Toes);
            g.Use(0, -9, 0, 54, OyenFur, Tint.Of(0xffa641), OyenFur, Tint.Of(0xde651f));
            g.Fill(ToeBack);
            g.Fill(ToeShade, Tint.Of(0xe27a23));
            g.Fill(ToeLines, OyenInk);
            g.Fill(ToeTop, Tint.Of(0xb65420, 0xa0));
            Pads(pads);
            g.Restore();

            // The outline shows only where the paw is off the head.
            g.Save();
            g.Clip(OutsideHead);
            g.Use(300, 374, 301, 423, OyenInk, OyenInk, OyenInk.Fade(0x22));
            g.Stroke(arm.Rim, 4.55f);
            g.Restore();
            g.Save();
            g.ClipStroke(arm.Fore, 7);
            UseLine(arm, OyenInk);
            g.Stroke(arm.Edge, 4.4f);
            Along(length * .37f, length + 18, Tint.Of(0xa65117, 0), Tint.Of(0xb35a24, 0x50), Tint.Of(0x61270c, 0xee));
            g.Stroke(arm.Rim, 3.55f);
            g.Restore();
            g.Restore();
        }

        private static readonly PaintPath OyenChinShade = PaintPath.Of("M101 305 Q140 365 217 366 Q284 365 323 309Z");
    }
}
