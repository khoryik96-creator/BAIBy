using System;
using System.Collections.Generic;

namespace BAIby.Character
{
    // The angry head of a cat in the reactions, after face.cjs of GPT's program: the head is cut out of the cat's own sitting
    // portrait, its eyes and mouth are covered with fur, and angry ones are drawn in their place, in a pose for every moment.
    internal sealed class CatReactionFace
    {
        // Where a face lies in its portrait, in GPT's measure (a sitting cat is about 200 high), as listed in
        // CatMotion/ReactionFaces.txt: the eyes, the nose, how low the chin is and how large an eye is.
        public struct Marks
        {
            public float LeftX, LeftY, RightX, RightY, NoseX, NoseY, Chin, Eye;
            // The portrait's own pixels to that measure: a pixel's size, and where the portrait's top left corner lies.
            public float Pixel, Left, Top;
            // Where the cheeks meet the neck; 0 for a cat whose fur hides that.
            public float NeckLeftX, NeckLeftY, NeckRightX, NeckRightY;
            // A line down between the right cheek and a tail that is held up beside it, or 0.
            public float TailTopX, TailTopY, TailX, TailY;
        }

        // The head's picture covers this much of that measure.
        private const int Across = 180, Down = 200;
        private static readonly Tint Line = Tint.Of(0x402019);

        private static readonly PaintPath ClosedLid = PaintPath.Of("M-.89 .32 Q.08 .23 .99 -.26");
        private static readonly PaintPath ClosedFold = PaintPath.Of("M-.81 .32 Q-.05 .29 .78 .6");
        private static readonly PaintPath SmallNose = PaintPath.Of("M-.38 -.1 Q-.28 -.29 .27 -.21 Q.5 -.13 .17 .1 Q0 .27 -.16 .11Z");
        private static readonly PaintPath Tooth = PaintPath.Of("M.2 .47 L.48 .81 L.65 .5 L.5 .23Z");
        private static readonly PaintPath GlumMouth = PaintPath.Of("M-.87 .69 Q-.59 .56 -.34 .58 L0 .5 Q.41 .65 .87 .7");
        private static readonly PaintPath PoutMouth =
            PaintPath.Of("M-.84 .69 Q-.69 .44 -.31 .53 Q-.12 .54 0 .4 Q.12 .54 .31 .53 Q.69 .44 .84 .69");
        private static readonly PaintPath Chin = PaintPath.Of("M-.23 .86 Q.02 .77 .23 .86");
        private static readonly PaintPath Snaggle = PaintPath.Of("M-.73 .5 Q-.62 .89 -.49 .81 L-.35 .53Z");
        private static readonly PaintPath SnaggleLine = PaintPath.Of("M-.73 .5 Q-.62 .89 -.49 .81 L-.35 .53");

        private readonly PaintPath path = new PaintPath(), lid = new PaintPath();
        private readonly Outline line = new Outline();
        private PaintCanvas head, worn;
        private float wornX, wornY, wornScale;
        // The ruff of a very long coat, from `ruffTop` of the measure down to `ruffLow`, the same with a soft upper edge, and its
        // tail with its corner's place beside where it meets the body.
        private PaintCanvas ruff, pelt, tail;
        private float ruffTop, ruffLow, tailX, tailY, pieceScale;
        // The line between the head and the ruff.
        private PaintPath seam;
        private float seamWide;
        private CatReactionLook look;
        private Marks at;
        // Dark fur round the mouth, which then gets a pale line.
        private bool young, dark;
        private float chin, middle;

        // How large the head is drawn on the reactions' body, which is made for one size of head.
        public float Size { get; private set; }
        // The lowest place of the head in its portrait, in the measure: what it is drawn from.
        public float ChinX => middle;
        public float ChinY => chin;
        // Where a tail that was cut out of the portrait lies on the floor there, and where it comes out of the body.
        public float TailX { get; private set; }
        public float TailY { get; private set; }
        public float RootX { get; private set; }
        public float RootY { get; private set; }
        // Whether it lies round the front paws there.
        public bool TailInFront => look.Body.TailInFront;

        // Cuts the head out of a portrait (straight alpha, rows from the bottom) and covers its eyes and mouth. `coat`: 0 for a
        // trimmed coat, 1 for a fluffy and 2 for an overgrown one. `scale` is how many pixels of the canvas it will be painted on
        // show one of the measure.
        public void Prepare(CatReactionLook newLook, Marks marks, bool isYoung, int coat, byte[] portrait, int width, int height, float scale)
        {
            look = newLook;
            at = marks;
            young = isYoung;
            worn = ruff = pelt = tail = null;
            var body = look.Body;
            float span = MathF.Sqrt(Square(at.RightX - at.LeftX) + Square(at.RightY - at.LeftY)) / 2, level = (at.LeftY + at.RightY) / 2;
            middle = (at.LeftX + at.RightX) / 2;
            chin = at.Chin + body.Chin;
            float down = chin - level, cheeks = span * (body.Plush ? 4.15f : coat > 0 || body.LongFur ? 3.82f : 3.32f);
            Size = body.Head * MathF.Min(211 / (chin - (young ? 61 : 18)), (body.Plush ? 215 : 182) / cheeks);

            int w = (int)MathF.Ceiling(Across * scale), h = (int)MathF.Ceiling(Down * scale);
            if (head == null || head.Width != w || head.Height != h)
                head = new PaintCanvas(w, h);
            head.Clear();
            Bring(portrait, width, height, head, 0, 0, scale);
            head.Scale(scale, scale);
            var cuts = young ? body.Young : body.Grown;
            if (cuts != null)
            {
                // Fur that was left to grow reaches a little farther out.
                var wide = coat == 2 ? 1.05f : coat == 1 ? 1.025f : 1;
                if (cuts.Hidden)
                    Mirror(cuts.Tail, wide);
                head.Save();
                ToFace(head, wide);
                head.Clip(cuts.Ruff);
                head.Crop();
                head.Restore();
                Cover();
                Loosen(cuts, wide, scale);
                Tail(cuts, wide, portrait, width, height, scale);
                return;
            }

            head.Save();
            if (at.TailX > 0)
                head.Clip(path.Clear().M(0, 0).L(Across, 0).L(Across, at.TailTopY).L(at.TailTopX, at.TailTopY).L(at.TailX, at.TailY)
                    .L(at.TailX, Down).L(0, Down).Z());
            path.Clear().M(0, 0).L(Across, 0);
            ToChin(at.NeckRightX, at.NeckRightY, cheeks, level, down);
            FromChin(at.NeckLeftX, at.NeckLeftY, cheeks, level, down);
            head.Clip(path);
            head.Crop();
            // The chin and the cheeks get an edge where they were cut.
            head.OnlyOnTop = true;
            head.Use(0, level + down * .39f, 0, chin, Tint.Of(0x482617, 0), Tint.Of(0x482617, 0xcc), Tint.Of(0x482617, 0xa1), .4f);
            head.Stroke(path, 2.55f);
            head.OnlyOnTop = false;
            head.Restore();

            Cover();
        }

        // Puts what the other side of the portrait shows where the tail is.
        private void Mirror(PaintPath cut, float wide)
        {
            var other = new PaintCanvas(head.Width, head.Height);
            other.Picture(head, 0, 0, head.Width, head.Height);
            head.Save();
            ToFace(head, wide);
            head.Clip(cut);
            head.Scale(-1 / wide, 1);
            head.Move(-middle, -at.Chin);
            head.Picture(other, 0, 0, Across, Down);
            head.Restore();
        }

        // To the middle of the face, level with the chin, which the cuts of a long coat are measured from.
        private void ToFace(PaintCanvas canvas, float wide)
        {
            canvas.Move(middle, at.Chin);
            canvas.Scale(wide, 1);
        }

        // Parts the ruff from the head, so that it can slide up behind the cheeks when the cat crouches.
        private void Loosen(CatReactionLook.Cuts cuts, float wide, float scale)
        {
            pieceScale = scale;
            var first = (int)((at.Chin - 14) * scale);
            ruffTop = first / scale;
            cuts.Ruff.Flatten(line.Clear(), 1);
            ruffLow = 0;
            for (var i = 0; i < line.Count; i++)
                ruffLow = MathF.Max(ruffLow, line.Y[i] + at.Chin);
            ruff = new PaintCanvas(head.Width, Math.Min(head.Height, (int)MathF.Ceiling(ruffLow * scale) + 1) - first);
            ruff.Picture(head, 0, -first, head.Width, head.Height);
            ruff.Scale(scale, scale);
            ruff.Move(0, -ruffTop);
            ToFace(ruff, wide);
            // It goes on a little way up behind the head, so that no seam shows between them.
            ruff.Save();
            ruff.Move(0, -3);
            ruff.Clip(Beside(cuts.Cheeks, 200));
            ruff.Crop();
            ruff.Restore();
            Soften();
            // At its sides, where the portrait had the body beside it, it gets an outline.
            ruff.OnlyOnTop = true;
            ruff.Dye = look.Dye;
            ruff.Use(-cuts.Wide, 0, cuts.Wide, 0, look.Ink, look.Ink.Fade(0), look.Ink.Fade(0), look.Ink.Fade(0), look.Ink);
            ruff.Stroke(cuts.Ruff, 3.2f);

            head.Save();
            ToFace(head, wide);
            head.Clip(Beside(cuts.Cheeks, -200));
            head.Crop();
            head.Restore();
            (seam, seamWide) = (cuts.Cheeks, wide);
        }

        // What lies above a line from the right to the left, or below it.
        private Outline Beside(PaintPath path, float far)
        {
            path.Flatten(line.Clear(), .1f);
            line.Add(-200, line.Y[line.Count - 1]);
            line.Add(-200, far);
            line.Add(200, far);
            line.Add(200, line.Y[0]);
            line.Shut();
            return line;
        }

        // Fur for the body: the ruff, its upper edge fading.
        private void Soften()
        {
            pelt = new PaintCanvas(ruff.Width, ruff.Height);
            const int Steps = 16;
            var soft = ruff.Height * 2 / 5 / Steps;
            for (var i = 0; i <= Steps; i++)
            {
                pelt.Save();
                pelt.Alpha = i / (float)Steps;
                pelt.Clip(path.Clear().Box(0, i * soft, pelt.Width, i < Steps ? soft : pelt.Height));
                pelt.Picture(ruff, 0, 0, ruff.Width, ruff.Height);
                pelt.Restore();
            }
        }

        // Cuts the tail out of the portrait.
        private void Tail(CatReactionLook.Cuts cuts, float wide, byte[] portrait, int width, int height, float scale)
        {
            cuts.Tail.Flatten(line.Clear(), 1);
            (TailX, TailY) = (middle + line.X[0] * wide, at.Chin + line.Y[0]);
            (RootX, RootY) = (middle + cuts.RootX * wide, at.Chin + cuts.RootY);
            float left = Across, right = 0, top = Down, bottom = 0;
            for (var i = 0; i < line.Count; i++)
            {
                float x = middle + line.X[i] * wide, y = at.Chin + line.Y[i];
                (left, right, top, bottom) = (MathF.Min(left, x), MathF.Max(right, x), MathF.Min(top, y), MathF.Max(bottom, y));
            }

            tail = new PaintCanvas((int)MathF.Ceiling((right - left) * scale), (int)MathF.Ceiling((bottom - top) * scale));
            Bring(portrait, width, height, tail, left, top, scale);
            tail.Scale(scale, scale);
            tail.Move(-left, -top);
            ToFace(tail, wide);
            tail.Clip(cuts.Tail);
            tail.Crop();
            // Where the body lay over it, it gets an outline like the rest has.
            tail.OnlyOnTop = true;
            tail.Dye = look.Dye;
            tail.Stroke(cuts.Tail, 3.2f, look.Ink);
            (tailX, tailY) = (left - TailX, top - TailY);
        }

        // Paints the tail with the place where it lies on the floor at the canvas's present place, a unit of the measure large.
        public void PaintTail(PaintCanvas canvas) =>
            canvas.Picture(tail, tailX, tailY, tail.Width / pieceScale, tail.Height / pieceScale);

        // Paints fur like the ruff's, the middle of its upper edge at the canvas's present place, a unit of the measure large.
        public void PaintPelt(PaintCanvas canvas) =>
            canvas.Picture(pelt, -middle, 0, Across, pelt.Height / pieceScale);

        // The line the head is cut along, in from the right: to where the cheek meets the neck and round to the chin, or in one
        // sweep where fur hides the neck.
        private void ToChin(float neckX, float neckY, float cheeks, float level, float down)
        {
            path.L(Across, level + down * .22f).L(middle + cheeks, level + down * .22f);
            if (neckX > 0)
            {
                var x = neckX - middle;
                path.L(neckX, neckY).C(middle + x * Jaw, chin - (chin - neckY) * .3f, middle + x * Throat, chin, middle, chin);
            }
            else
            {
                path.C(middle + cheeks * .72f, level + down * .73f, middle + cheeks * .46f, chin, middle, chin);
            }
        }

        // And out to the left in the same way.
        private void FromChin(float neckX, float neckY, float cheeks, float level, float down)
        {
            if (neckX > 0)
            {
                var x = neckX - middle;
                path.C(middle + x * Throat, chin, middle + x * Jaw, chin - (chin - neckY) * .3f, neckX, neckY).L(middle - cheeks, level + down * .22f);
            }
            else
            {
                path.C(middle - cheeks * .46f, chin, middle - cheeks * .72f, level + down * .73f, middle - cheeks, level + down * .22f);
            }

            path.L(0, level + down * .22f).Z();
        }

        // How wide the jaw is under the cheeks: fur makes it round.
        private float Jaw => look.Body.LongFur ? .93f : .66f;
        private float Throat => look.Body.LongFur ? .6f : .4f;

        // Gives the head what the cat wears round its neck or over its eyes: a picture as large as the portrait, clear all round
        // it. After Prepare, at the same scale.
        public void Wear(byte[] layer, int width, int height, float scale)
        {
            int left = width, right = -1, top = height, bottom = -1;
            for (var y = 0; y < height; y++)
                for (var x = 0; x < width; x++)
                {
                    if (layer[((height - 1 - y) * width + x) * 4 + 3] == 0)
                        continue;
                    left = Math.Min(left, x);
                    right = Math.Max(right, x);
                    top = Math.Min(top, y);
                    bottom = y;
                }

            worn = null;
            if (right < 0)
                return;
            wornScale = scale;
            wornX = (left - 1) * at.Pixel + at.Left;
            wornY = (top - 1) * at.Pixel + at.Top;
            worn = new PaintCanvas((int)MathF.Ceiling((right - left + 3) * at.Pixel * scale), (int)MathF.Ceiling((bottom - top + 3) * at.Pixel * scale));
            Bring(layer, width, height, worn, wornX, wornY, scale);
        }

        // Brings the part of a picture that starts at `fromX`, `fromY` of the measure to a canvas's size: every pixel is the
        // average of a square of the picture's, at least one of them wide, so that it stays smooth when it grows too.
        private void Bring(byte[] picture, int width, int height, PaintCanvas into, float fromX, float fromY, float scale)
        {
            float step = 1 / scale / at.Pixel, half = MathF.Max(1, step) / 2, whole = 4 * half * half;
            for (var y = 0; y < into.Height; y++)
            {
                float down = ((y + .5f) / scale + fromY - at.Top) / at.Pixel, top = down - half, bottom = down + half;
                if (bottom <= 0 || top >= height)
                    continue;
                for (var x = 0; x < into.Width; x++)
                {
                    float across = ((x + .5f) / scale + fromX - at.Left) / at.Pixel, left = across - half, right = across + half;
                    if (right <= 0 || left >= width)
                        continue;
                    float r = 0, g = 0, b = 0, alpha = 0;
                    int endY = Math.Min(height, (int)MathF.Ceiling(bottom)), endX = Math.Min(width, (int)MathF.Ceiling(right));
                    for (var py = Math.Max(0, (int)top); py < endY; py++)
                    {
                        var tall = MathF.Min(bottom, py + 1) - MathF.Max(top, py);
                        var row = (height - 1 - py) * width;
                        for (var px = Math.Max(0, (int)left); px < endX; px++)
                        {
                            var i = (row + px) * 4;
                            var solid = (MathF.Min(right, px + 1) - MathF.Max(left, px)) * tall * picture[i + 3];
                            r += picture[i] * solid;
                            g += picture[i + 1] * solid;
                            b += picture[i + 2] * solid;
                            alpha += solid;
                        }
                    }

                    if (alpha > 0)
                        into.Put(x, y, r / alpha, g / alpha, b / alpha, alpha / whole);
                }
            }
        }

        // Fur over the open eyes and the smile.
        private void Cover()
        {
            var body = look.Body;
            var turn = Tilt;
            for (var side = -1; side <= 1; side += 2)
            {
                head.Save();
                ToEye(head, side, turn, 1.2f);
                if (body.Brows)
                {
                    // The calm brows go too.
                    head.Move(0, -.45f);
                    head.Scale(1.04f, 1.45f);
                }

                head.Mend();
                head.Restore();
            }

            head.Save();
            head.Move(at.NoseX, at.NoseY);
            head.Turn(turn);
            head.Scale(at.Eye, at.Eye);
            var fur = Muzzle();
            dark = body.DarkFace || fur.Light < .5f;
            var tall = body.WideSmile ? MathF.Min(2.36f, (at.Chin - at.NoseY) / at.Eye) : body.SmallFace ? 1.8f : 1.45f;
            head.OnlyOnTop = true;
            head.Clip(path.Clear().Box(-2, .09f, 4, tall));
            head.Move(0, tall * .52f);
            head.Scale(body.WideMuzzle ? 1.98f : 1.45f, tall * .65f);
            head.Glow(fur, .72f);
            head.OnlyOnTop = false;
            head.Restore();
        }

        // The fur round the mouth: the middling colours beside and under the smile.
        private Tint Muzzle()
        {
            var found = new Tint[180];
            var count = 0;
            for (var y = 0; y < 12; y++)
                for (var x = 0; x < 15; x++)
                {
                    float across = x * .15f - 1.05f, down = .2f + y * .105f;
                    if (MathF.Abs(across) < .55f && down < 1.15f)
                        continue;
                    var tint = head.At(across, down);
                    if (tint.A > 230)
                        found[count++] = tint;
                }

            Array.Sort(found, 0, count, Comparer<Tint>.Create((one, two) => one.Light.CompareTo(two.Light)));
            int r = 0, g = 0, b = 0, sum = 0;
            for (var i = count * 2 / 5; i < count * 7 / 10; i++, sum++)
            {
                r += found[i].R;
                g += found[i].G;
                b += found[i].B;
            }

            return sum == 0 ? look.Dye == null ? look.Bib : look.Dye(look.Bib) : new Tint(r / sum, g / sum, b / sum);
        }

        private float Tilt => MathF.Atan2(at.RightY - at.LeftY, at.RightX - at.LeftX);

        // To the middle of an eye, where 1 is the eye's size and x runs outwards.
        private void ToEye(PaintCanvas canvas, int side, float turn, float size)
        {
            canvas.Move(side < 0 ? at.LeftX : at.RightX, side < 0 ? at.LeftY : at.RightY);
            canvas.Turn(turn);
            canvas.Scale(side * at.Eye * size, at.Eye * size);
        }

        // Paints the head with its chin at the canvas's present place, a unit of the measure large. `floor` and `soles`: how far
        // down the canvas, in its pixels, the floor and the cat's feet are.
        public void Paint(PaintCanvas canvas, float strike, float back, float gaze, float jaw, float floor, float soles)
        {
            canvas.Save();
            canvas.Move(-middle, -chin);
            if (ruff != null)
            {
                // Low on the floor the ruff folds a little and then slides up behind the cheeks, which get a fine line there.
                float low = canvas.Down(middle, ruffLow), unit = low - canvas.Down(middle, ruffLow - 1), over = (low - soles) / unit;
                float length = ruffLow - ruffTop, fold = Math.Clamp(over / length, 0, .14f), up = Math.Clamp(over - fold * length, 0, length - 28);
                // Narrower, too, or its sides would come out beside the cheeks.
                var narrow = 1 - .7f * fold - .1f * MathF.Min(1, up / 28);
                canvas.Save();
                if (up > 0)
                {
                    // Nothing of it may stand out beside the face.
                    canvas.Save();
                    ToFace(canvas, seamWide);
                    canvas.Move(0, -3);
                    canvas.Clip(Beside(seam, 200));
                    canvas.Move(0, 3);
                    canvas.Scale(1 / seamWide, 1);
                    canvas.Move(-middle, -at.Chin);
                }

                canvas.Picture(ruff, middle * (1 - narrow), ruffTop - up, Across * narrow, ruff.Height / pieceScale * (1 - fold));
                if (up > 0)
                {
                    canvas.Restore();
                    ToFace(canvas, seamWide);
                    canvas.Alpha *= MathF.Min(1, up / 8);
                    var tint = look.Fur.To(look.Shade, .55f);
                    canvas.Stroke(seam, 1.7f, look.Dye == null ? tint : look.Dye(tint));
                }

                canvas.Restore();
            }

            canvas.Picture(head, 0, 0, Across, Down);
            var turn = Tilt;
            for (var side = -1; side <= 1; side += 2)
            {
                canvas.Save();
                ToEye(canvas, side, turn, look.Body.EyeSize);
                Eye(canvas, side, strike * look.Body.Vigor, back, gaze);
                canvas.Restore();
            }

            canvas.Save();
            canvas.Move(at.NoseX, at.NoseY);
            canvas.Turn(turn);
            canvas.Scale(at.Eye, at.Eye);
            Mouth(canvas, strike, jaw * look.Body.Vigor);
            canvas.Restore();
            if (worn != null)
                Put(canvas, floor);
            canvas.Restore();
        }

        // What the cat wears. When the cat crouches, a scarf's end or a pendant folds up on the floor instead of hanging below it.
        private void Put(PaintCanvas canvas, float floor)
        {
            float width = worn.Width / wornScale, height = worn.Height / wornScale;
            float top = canvas.Down(wornX + width / 2, wornY);
            var bottom = MathF.Max(canvas.Down(wornX, wornY + height), canvas.Down(wornX + width, wornY + height));
            canvas.Picture(worn, wornX, wornY, width, height * Folded(top, bottom, floor));
        }

        // How much of its length something has that hangs from `top` to `bottom` when it may not go below the floor.
        private static float Folded(float top, float bottom, float floor) =>
            bottom <= floor ? 1 : Math.Clamp((floor - top) / (bottom - top), .3f, 1);

        private void Eye(PaintCanvas canvas, int side, float amount, float back, float gaze)
        {
            var body = look.Body;
            var slant = body.Slant + .05f * amount - (young ? .035f : 0);
            var top = -body.Lift + .17f + body.Skew * side + .5f * amount - .07f * back - (young ? .085f : 0) + (side > 0 ? body.RightLid : 0);
            var bottom = .86f - amount * .25f + body.Under;
            float outer = top - slant + .05f, inner = MathF.Min(bottom - .125f, top + slant + .12f);
            if (body.Cut == CatEyeCut.Sharp)
            {
                top += .05f;
                bottom -= .055f;
            }

            if (amount > .75f && body.Squints)
            {
                canvas.Stroke(ClosedLid, .23f, Line);
                canvas.Stroke(ClosedFold, .12f, Line);
            }
            else
            {
                Lid(body.Cut, top, outer, inner, lid.Clear());
                Lid(body.Cut, top, outer, inner, path.Clear());
                Rim(body.Cut, bottom, outer, inner, path);
                canvas.Use(0, top, 0, bottom, Tint.Of(0x492622), look.Iris, Tint.Of(0xfff3b2), .78f);
                canvas.Fill(path);
                canvas.Save();
                canvas.Clip(path);
                float aim = -.05f + gaze * side * .12f, lifted = young ? .09f : 0;
                Dot(canvas, aim, -.012f - amount * .04f, body.PupilAcross + (young ? .075f : 0) + back * .06f, body.PupilDown + lifted,
                    Tint.Of(dark ? 0x231c26 : 0x361e18));
                Dot(canvas, aim + .24f * side, MathF.Max(top + .25f, .002f), body.ShineAcross, body.ShineDown, Tint.Of(0xfffaf0));
                Dot(canvas, aim - .41f * side, .48f, .078f, .078f, Tint.Of(0xffefcb));
                canvas.Restore();
                Lid(body.Cut, top, outer, inner, path.Clear());
                Rim(body.Cut, bottom, outer, inner, path);
                canvas.Stroke(path, .115f, Line);
                canvas.Stroke(lid, young ? .17f : .195f, Line);
            }

            if ((body.Brow > .24f || body.SoftBrows) && amount < .78f)
            {
                var alpha = canvas.Alpha;
                canvas.Alpha *= .82f;
                canvas.Stroke(path.Clear().M(-.77f, top - .14f + slant * .6f).Q(-.36f, top - .31f, .08f, top - .44f), .104f,
                    Tint.Of(dark ? 0x39252a : 0x713a23));
                canvas.Alpha = alpha;
            }
        }

        // The upper lid, from the inner corner out.
        private static void Lid(CatEyeCut cut, float top, float outer, float inner, PaintPath path)
        {
            switch (cut)
            {
                case CatEyeCut.Round:
                    path.M(-.97f, inner).Q(-.45f, top - .19f, .75f, outer).Q(.98f, outer, .98f, outer + .24f);
                    break;
                case CatEyeCut.Flat:
                    path.M(-.95f, inner).Q(-.2f, top + .14f, 1.08f, outer - .04f);
                    break;
                case CatEyeCut.Sharp:
                    path.M(-.96f, inner).Q(-.35f, top - .14f, 1.09f, outer - .09f);
                    break;
                case CatEyeCut.Narrow:
                    path.M(-.97f, inner).Q(-.25f, top + .02f, 1.15f, outer - .03f);
                    break;
                default:
                    path.M(-.96f, inner).Q(-.23f, top - .05f, 1.02f, outer);
                    break;
            }
        }

        // The rest of the eye, back to the inner corner.
        private static void Rim(CatEyeCut cut, float bottom, float outer, float inner, PaintPath path)
        {
            switch (cut)
            {
                case CatEyeCut.Round:
                    path.C(.99f, bottom - .12f, .42f, bottom + .06f, -.04f, bottom).Q(-.92f, bottom, -.97f, inner).Z();
                    break;
                case CatEyeCut.Flat:
                    path.Q(.92f, bottom + .08f, .05f, bottom).Q(-.77f, bottom + .01f, -.95f, inner).Z();
                    break;
                case CatEyeCut.Sharp:
                    path.Q(.99f, bottom + .18f, .02f, bottom).Q(-.64f, bottom, -.96f, inner).Z();
                    break;
                case CatEyeCut.Narrow:
                    path.Q(.82f, bottom + .15f, .03f, bottom - .13f).Q(-.56f, bottom - .21f, -.97f, inner).Z();
                    break;
                default:
                    path.C(1.04f, bottom - .13f, .35f, bottom + .1f, -.04f, bottom).Q(-.86f, bottom, -.96f, inner).Z();
                    break;
            }
        }

        private void Mouth(PaintCanvas canvas, float strike, float jaw)
        {
            var body = look.Body;
            if (body.SmallFace)
            {
                canvas.Fill(SmallNose, look.Nose);
                canvas.Stroke(SmallNose, .066f, Line);
            }

            var scowl = body.Scowl;
            var open = (scowl == CatScowl.Fangs || scowl == CatScowl.Hiss ? .31f : .02f) + jaw * (young ? .66f : .84f);
            canvas.Scale(body.MouthWidth * (young ? .93f : 1.08f), 1);
            Lip(canvas, path.Clear().M(0, .08f).L(0, .43f + strike * .04f), .12f);
            if (open > .19f && scowl != CatScowl.Pout)
            {
                var low = MathF.Min(.58f + open, (at.Chin - at.NoseY) / at.Eye - .12f);
                path.Clear();
                if (scowl == CatScowl.Hiss)
                    path.M(-.72f, .77f).Q(-.54f, .41f, 0, .36f).Q(.65f, .35f, .72f, .75f).Q(.67f, low, 0, low).Q(-.56f, low, -.72f, .77f).Z();
                else
                    path.M(-.87f, .69f).Q(-.55f, .39f, 0, .43f).Q(.48f, .28f, .87f, .73f).Q(.45f, low, 0, low).Q(-.58f, low + .15f, -.87f, .69f).Z();
                canvas.Fill(path, Tint.Of(0x692d30));
                canvas.Save();
                canvas.Clip(path);
                Dot(canvas, .04f, low + .01f, .48f, .21f, Tint.Of(0xee8b89), lid);
                if (scowl == CatScowl.Fangs || scowl == CatScowl.Snarl || scowl == CatScowl.Hiss && open > .5f)
                    for (var side = -1; side <= (scowl == CatScowl.Snarl ? -1 : 1); side += 2)
                    {
                        canvas.Save();
                        canvas.Scale(side, 1);
                        canvas.Fill(Tooth, Tint.Of(0xfff9e8));
                        canvas.Restore();
                    }

                canvas.Restore();
                Lip(canvas, path, .12f);
            }

            if (scowl == CatScowl.Pout)
            {
                Lip(canvas, body.DarkFace ? GlumMouth : PoutMouth, body.DarkFace ? .155f : .154f);
                if (jaw > .36f * body.Vigor && !body.DarkFace)
                    Lip(canvas, Chin, .09f);
            }
            else if (open <= .19f)
            {
                Lip(canvas, path.Clear().M(-.91f, scowl == CatScowl.Snarl ? .49f : .83f).Q(-.75f, .4f, -.42f, .51f).Q(-.16f, .54f, 0, .4f)
                    .Q(.18f, .56f, .39f, .53f).Q(.74f, .42f, .9f, .83f), .135f);
                if (scowl == CatScowl.Snarl)
                {
                    canvas.Fill(Snaggle, Tint.Of(0xfff5e2));
                    canvas.Stroke(SnaggleLine, .075f, LipTint);
                }
            }
        }

        private Tint LipTint => dark ? Tint.Of(0x28191d) : Line;

        private void Lip(PaintCanvas canvas, PaintPath line, float width)
        {
            if (dark)
                canvas.Stroke(line, width + .082f, Tint.Of(0xfad0be, 0x8c));
            canvas.Stroke(line, width, LipTint);
        }

        private void Dot(PaintCanvas canvas, float x, float y, float across, float down, Tint tint) =>
            Dot(canvas, x, y, across, down, tint, path);

        private static void Dot(PaintCanvas canvas, float x, float y, float across, float down, Tint tint, PaintPath path) =>
            canvas.Fill(path.Clear().Oval(x, y, across, down), tint);

        private static float Square(float x) => x * x;
    }
}
