using System;
using System.Collections.Generic;

namespace BAIby.Character
{
    // The backpack a pet carries on a trip (docs/pet-trips.md). It lies on the back of a dog or a cat that walks to the right,
    // in the dip between its tail and its head, which is found on the drawings themselves, so it fits every breed; and it
    // peeks out from behind a pet that only has a portrait. Its pieces are on the sheet of the presents (PetPresents).
    public static class PetPack
    {
        // The pack is drawn for a pet with its feet this far apart, in pixels of a motion drawing's plain size (340 x 240), of
        // which a unit of the pieces takes so many.
        private const double UsualStride = 150, Unit = .5;
        // And for a portrait this tall, in the same pixels.
        private const double UsualHeight = 150;
        // Where it would lie on a back without a dip, from the hind feet (0) to the fore feet (1).
        private const double Middle = .4;
        private const byte Solid = 128;

        // Puts the pack on every drawing of a walk to the right. The drawings are as big as each other, with the pet's feet in
        // the same place. `detail`: how many times a motion drawing's plain size they have.
        public static void PutOn(IReadOnlyList<Picture> walk, PictureSheet pieces, int detail)
        {
            if (walk == null || walk.Count == 0)
                throw new ArgumentException("A walk needs its drawings.", nameof(walk));
            if (pieces == null)
                throw new ArgumentNullException(nameof(pieces));
            var backs = new int[walk.Count][];
            var places = new double[walk.Count];
            double stride = 0;
            for (var i = 0; i < walk.Count; i++)
            {
                backs[i] = BackOf(walk[i], out var outline);
                var (hind, fore) = FeetOf(walk[i]);
                stride = Math.Max(stride, fore - hind);
                places[i] = DipOf(outline, hind, fore, walk[i].Height);
            }

            // The same place on its back all the way, so the pack goes up and down with it but never slides.
            Array.Sort(places);
            var at = places[places.Length / 2];

            // An ear can be bigger than the body under it: its back is never higher than in the drawings that show it well.
            double level = 0;
            for (var i = 0; i < walk.Count; i++)
                level = Math.Max(level, Smooth(backs[i], (int)at, 6 * detail, walk[i].Height));

            var size = Math.Max(.72, Math.Min(1.12, stride / detail / UsualStride)) * detail * Unit;
            for (var i = 0; i < walk.Count; i++)
            {
                var top = TopNear(walk[i], (int)at, 6 * detail, level);
                Strap(walk[i], pieces, at + 6 * size, top, size);
                PutPiece(walk[i], pieces, "Pack", at, top, size, -6);
            }
        }

        // The pack behind the back of a pet that looks to the right: only a part of it shows. The feet move along on the wider
        // picture.
        internal static Picture Behind(Picture pet, PictureSheet pieces, int detail, ref double footX, ref double footY)
        {
            var drawn = pet.Drawn(pet.All, Solid);
            if (drawn.IsEmpty)
                throw new ArgumentException("There is no pet on the picture.", nameof(pet));
            // Beside the middle of its back, a little into it.
            double sum = 0;
            int first = drawn.Top + drawn.Height * 40 / 100, last = drawn.Top + drawn.Height * 65 / 100;
            for (var y = first; y <= last; y++)
            {
                var x = drawn.Left;
                while (x < drawn.Left + drawn.Width && pet.Pixels[pet.At(x, y) + 3] < Solid)
                    x++;
                sum += x;
            }

            var size = Math.Max(.6, Math.Min(1.1, drawn.Height / (double)detail / UsualHeight)) * detail * Unit;
            var wider = (int)Math.Ceiling(60 * size);
            var on = new Picture(pet.Width + wider, pet.Height, pet.Order);
            PutPiece(on, pieces, "Pack", wider + sum / (last - first + 1) + 6 * size, last, size, -14);
            on.Lay(pet, pet.All, wider, 0);
            footX += wider;
            return on;
        }

        // The pack on the back of a fish's cart, before the bowl.
        internal static Picture OnCart(Picture cart, PictureSheet pieces, int detail, ref double footX, ref double footY)
        {
            var size = .8 * detail * Unit;
            var wider = (int)Math.Ceiling(30 * size);
            var on = new Picture(cart.Width + wider, cart.Height, cart.Order);
            on.Lay(cart, cart.All, wider, 0);
            PutPiece(on, pieces, "Pack", wider + cart.Width * .1, cart.Height * .8, size, -8);
            footX += wider;
            // Its wheels stand a little above the edge of its picture.
            footY -= cart.Height * .034;
            return on;
        }

        // Where the body begins in each column, from the top: at the thickest solid part, as an ear or a tail may hang over the
        // back. `outline` is where anything of it begins. Both are the picture's height where there is nothing.
        private static int[] BackOf(Picture drawing, out int[] outline)
        {
            var back = new int[drawing.Width];
            outline = new int[drawing.Width];
            for (var x = 0; x < back.Length; x++)
            {
                int most = 0, from = 0;
                back[x] = outline[x] = drawing.Height;
                for (var y = 0; y <= drawing.Height; y++)
                {
                    if (y < drawing.Height && drawing.Pixels[drawing.At(x, y) + 3] >= Solid)
                        continue;
                    if (y - from > most)
                    {
                        outline[x] = Math.Min(outline[x], from);
                        most = y - from;
                        back[x] = from;
                    }

                    from = y + 1;
                }
            }

            return back;
        }

        // The mean top of what lies nearest to a level around a place.
        private static double TopNear(Picture drawing, int at, int reach, double level)
        {
            double sum = 0;
            var count = 0;
            for (var x = Math.Max(0, at - reach); x <= Math.Min(drawing.Width - 1, at + reach); x++)
            {
                var from = 0;
                var nearest = double.MaxValue;
                for (var y = 0; y <= drawing.Height; y++)
                {
                    if (y < drawing.Height && drawing.Pixels[drawing.At(x, y) + 3] >= Solid)
                        continue;
                    if (y - from >= reach && Math.Abs(from - level) < Math.Abs(nearest - level))
                        nearest = from;
                    from = y + 1;
                }

                if (nearest == double.MaxValue)
                    continue;
                sum += nearest;
                count++;
            }

            return count == 0 ? level : sum / count;
        }

        // How far to the left and to the right it stands on the ground.
        private static (int Hind, int Fore) FeetOf(Picture drawing)
        {
            var drawn = drawing.Drawn(drawing.All, Solid);
            if (drawn.IsEmpty)
                throw new ArgumentException("A walk's drawing is empty.");
            var feet = drawing.Drawn(new PictureBox(0, drawn.Top + drawn.Height * 9 / 10, drawing.Width,
                drawn.Height - drawn.Height * 9 / 10), Solid);
            return (feet.Left, feet.Left + feet.Width);
        }

        // The lowest place of its back between a raised tail and the head, not far from the middle; the middle itself for a back
        // that only slopes.
        private static double DipOf(int[] outline, int hind, int fore, int height)
        {
            double stride = fore - hind, best = double.MaxValue, at = hind + stride * Middle;
            var beside = (int)(stride * .14);
            for (var x = hind + (int)(stride * .12); x < hind + stride * .75; x++)
            {
                var top = Smooth(outline, x, 4, height);
                if (Smooth(outline, x - beside, 4, height) > top || Smooth(outline, x + beside, 4, height) > top)
                    continue;
                var off = (x - hind) / stride - Middle;
                var cost = -top / height + 1.2 * off * off;
                if (cost >= best)
                    continue;
                best = cost;
                at = x;
            }

            return at;
        }

        // The mean of a line around a place.
        private static double Smooth(int[] line, int at, int reach, int height)
        {
            double sum = 0;
            var count = 0;
            for (var x = Math.Max(0, at - reach); x <= Math.Min(line.Length - 1, at + reach); x++)
                if (line[x] < height)
                {
                    sum += line[x];
                    count++;
                }

            return count == 0 ? height : sum / count;
        }

        // The strap round its tummy: from the pack down, inside its outline.
        private static void Strap(Picture on, PictureSheet pieces, double x, double top, double size)
        {
            var piece = pieces["Strap"];
            var strap = new Picture(on.Width, on.Height, on.Order);
            strap.Stamp(pieces.Picture, piece.Box, piece.HoldX, piece.HoldY, x, top, size / PetPresents.PieceScale);
            var drawn = strap.Drawn(strap.All, 0);
            if (drawn.IsEmpty)
                return;
            var edge = Math.Max(1, (int)Math.Round(6 * size));
            for (var row = drawn.Top; row < drawn.Top + drawn.Height; row++)
                for (var column = drawn.Left; column < drawn.Left + drawn.Width; column++)
                {
                    var from = strap.At(column, row);
                    if (strap.Pixels[from + 3] > 0)
                        on.Dab(column, row, strap.Pixels[from], strap.Pixels[from + 1], strap.Pixels[from + 2],
                            strap.Pixels[from + 3] / 255f * Inside(on, column, row, edge));
                }
        }

        // How far inside its outline a place is: 1 when everything `edge` pixels around is solid too.
        private static float Inside(Picture drawing, int x, int y, int edge)
        {
            byte least = 255;
            for (var dy = -1; dy <= 1; dy++)
                for (var dx = -1; dx <= 1; dx++)
                {
                    int column = x + dx * edge, row = y + dy * edge;
                    if (column < 0 || row < 0 || column >= drawing.Width || row >= drawing.Height)
                        return 0;
                    least = Math.Min(least, drawing.Pixels[drawing.At(column, row) + 3]);
                }

            return least / 255f;
        }

        private static void PutPiece(Picture on, PictureSheet pieces, string name, double x, double y, double size, double turn)
        {
            var piece = pieces[name];
            on.Stamp(pieces.Picture, piece.Box, piece.HoldX, piece.HoldY, x, y, size / PetPresents.PieceScale, turn);
        }
    }
}
