using System;
using System.Collections.Generic;
using System.Globalization;
using BAIby.Simulation.Pets;

namespace BAIby.Character
{
    // The nine presents of pet trips (docs/pet-trips.md), worn by any pet in any pose. The shop's collars are drawn breed by
    // breed (DrawnPetArt); a present is put together instead: a band or a cord along the line of the pet's neck (PetArt/Necks,
    // made by tools/pets/necks.py) with loose pieces strung on it (Trips/Presents, and Trips/Pieces for where each is; made by
    // tools/trips/build.py). Sunglasses go over the eyes of an awake pet (PetArt/Eyes).
    public static class PetPresents
    {
        public const string NecksPath = "BAIby/PetArt/Necks";
        public const string PicturePath = "BAIby/Trips/Presents";
        public const string PiecesPath = "BAIby/Trips/Pieces";

        // The pieces are drawn at this many pixels for each of their units.
        public const double PieceScale = 2;

        // The neck the pieces were drawn for is this long, in units.
        private const double UsualNeck = 185;
        // Drawings stand this many pixels above the edge of their picture.
        private const int Floor = 6;
        // The two lenses of the sunglasses are this far apart, and a fish's one lens covers an eye this wide, in units.
        private const double LensGap = 67, LensWidth = 46;

        private static readonly (byte R, byte G, byte B) Ink = (0x4A, 0x2F, 0x22), Blue = (0x8C, 0xCB, 0xFA), Red = (0xFF, 0x7F, 0x8E),
            Cream = (0xFF, 0xF6, 0xE4), Fern = (0x8C, 0xD1, 0x7D), DarkFern = (0x5F, 0xAE, 0x55), Tan = (0xC9, 0x8A, 0x4B),
            Grape = (0xC3, 0xA9, 0xFF);

        // The line round a pet's neck, from its left end to its right in the picture.
        public sealed class Neck
        {
            private const int Steps = 8;
            private readonly double[] x, y;

            // `size`: how many pixels a unit of the pieces takes. `hang`: how far along the line a pendant hangs, 0 to 1.
            public Neck(double[] x, double[] y, double size, double hang)
            {
                if (x == null || y == null || x.Length != y.Length || x.Length < 2)
                    throw new ArgumentException("A neck needs a line of points.");
                this.x = x;
                this.y = y;
                Size = size;
                Hang = hang;
                var count = (x.Length - 1) * Steps + 1;
                X = new double[count];
                Y = new double[count];
                Along = new double[count];
                for (var i = 0; i < count; i++)
                {
                    int from = Math.Min(i / Steps, x.Length - 2);
                    var t = (double)i / Steps - from;
                    X[i] = Curve(x, from, t);
                    Y[i] = Curve(y, from, t);
                    if (i > 0)
                        Along[i] = Along[i - 1] + Math.Sqrt((X[i] - X[i - 1]) * (X[i] - X[i - 1]) + (Y[i] - Y[i - 1]) * (Y[i] - Y[i - 1]));
                }
            }

            public double Size { get; }
            public double Hang { get; }
            public double Length => Along[Along.Length - 1];

            // The line as short straight pieces, and how far along it each begins.
            internal double[] X { get; }
            internal double[] Y { get; }
            internal double[] Along { get; }

            private static double Curve(double[] points, int from, double t)
            {
                double b = points[from], c = points[from + 1];
                var a = from > 0 ? points[from - 1] : 2 * b - c;
                var d = from + 2 < points.Length ? points[from + 2] : 2 * c - b;
                return .5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t);
            }

            // The point `far` pixels along the line, and which way the line runs there in degrees (0 to the right, clockwise).
            public (double X, double Y, double Turn) PointAt(double far)
            {
                far = Math.Max(0, Math.Min(Length, far));
                var i = 1;
                while (i < Along.Length - 1 && Along[i] < far)
                    i++;
                var step = Along[i] - Along[i - 1];
                var t = step > 0 ? (far - Along[i - 1]) / step : 0;
                double dx = X[i] - X[i - 1], dy = Y[i] - Y[i - 1];
                return (X[i - 1] + dx * t, Y[i - 1] + dy * t, Math.Atan2(dy, dx) * 180 / Math.PI);
            }

            // The same neck on a drawing whose face sits elsewhere (a grown-out coat): it keeps its place under the eyes.
            public Neck Follow(IReadOnlyList<PetEyes.Box> from, IReadOnlyList<PetEyes.Box> to)
            {
                if (from == null || to == null || from.Count != 2 || to.Count != 2)
                    return this;
                var (fromX, fromY, fromGap, _) = Between(from);
                var (toX, toY, toGap, _) = Between(to);
                var k = fromGap > 0 ? toGap / fromGap : 1;
                double[] movedX = new double[x.Length], movedY = new double[y.Length];
                for (var i = 0; i < x.Length; i++)
                {
                    movedX[i] = toX + (x[i] - fromX) * k;
                    movedY[i] = toY + (y[i] - fromY) * k;
                }

                return new Neck(movedX, movedY, Size * k, Hang);
            }
        }

        // One line for each drawing: Species/Breed/Pose (a street cat's coat goes before the pose), the points of the neck's
        // line in image pixels from the top left, a bar, its size and where a pendant hangs. Lines that start with # are notes.
        public static Dictionary<string, Neck> ParseNecks(string text)
        {
            var necks = new Dictionary<string, Neck>(StringComparer.Ordinal);
            foreach (var raw in (text ?? string.Empty).Split('\n'))
            {
                var line = raw.Trim();
                if (line.Length == 0 || line[0] == '#')
                    continue;
                var parts = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                var bar = Array.IndexOf(parts, "|");
                if (bar < 5 || bar % 2 == 0 || parts.Length != bar + 3)
                    throw new FormatException("A neck needs a key, two points or more, a bar, a size and a hang: " + line);
                double Number(int i) => double.TryParse(parts[i], NumberStyles.Float, CultureInfo.InvariantCulture, out var n) ? n :
                    throw new FormatException("Not a number in: " + line);
                double[] x = new double[(bar - 1) / 2], y = new double[(bar - 1) / 2];
                for (var i = 0; i < x.Length; i++)
                {
                    x[i] = Number(1 + i * 2);
                    y[i] = Number(2 + i * 2);
                }

                double size = Number(bar + 1), hang = Number(bar + 2);
                if (!(size > 0) || hang < 0 || hang > 1)
                    throw new FormatException("A neck's size or hang is out of range: " + line);
                necks[parts[0]] = new Neck(x, y, size, hang);
            }

            return necks;
        }

        // A present for one pose, on an empty picture of the pose's size: lay it over the pose, and over each of its faces.
        // Null when there is nowhere to put it: sunglasses on a pet asleep, or a drawing whose neck is not known. `eyes` are
        // the pose's two eyes, or the one eye of a fish.
        public static Picture Draw(PetAccessory present, Picture pose, PictureSheet pieces, Neck neck, IReadOnlyList<PetEyes.Box> eyes)
        {
            if (pose == null)
                throw new ArgumentNullException(nameof(pose));
            if (pieces == null)
                throw new ArgumentNullException(nameof(pieces));
            var on = new Picture(pose.Width, pose.Height, pose.Order);
            if (present == PetAccessory.Sunglasses)
                return PutGlasses(on, pieces, eyes) ? on : null;
            if (neck == null)
                return null;

            // A band follows how wide the neck is, a pendant how big the pet is; what lies between them goes between.
            double wide = neck.Length / UsualNeck, middle = Math.Sqrt(wide * neck.Size);
            var hang = neck.Length * neck.Hang;
            void Band(double width, double edge, double scale, Func<double, (byte R, byte G, byte B)> color, bool over = false) =>
                PutBand(on, pose, neck, width / 2 * scale, edge * scale, color, over);
            void Hung(string name, double scale, double lean = 0, double shift = 0)
            {
                // Near the ground (a pet that lies down, a fish low in its picture) the piece hangs higher up the line.
                double far = hang + shift, ground = pose.Height - Floor, up = neck.Hang < .5 ? 2 : -2;
                var (x, y, turn) = neck.PointAt(far);
                var below = Below(pieces[name], scale, turn * lean);
                while (y + below > ground && (up > 0 ? far < neck.Length * .8 : far > neck.Length * .2))
                {
                    far += up;
                    (x, y, turn) = neck.PointAt(far);
                    below = Below(pieces[name], scale, turn * lean);
                }

                PutPiece(on, pieces, name, x, Math.Min(y, Math.Max(ground - below, y - below / 2)), scale, turn * lean);
            }

            void Strung(double gap, double scale, params string[] names)
            {
                var count = Math.Max(3, (int)Math.Round(neck.Length / (gap * scale)));
                for (var i = 0; i < count; i++)
                {
                    var (x, y, _) = neck.PointAt((i + .5) / count * neck.Length);
                    PutPiece(on, pieces, names[i % names.Length], x, y, scale, 0);
                }
            }

            switch (present)
            {
                case PetAccessory.Medal:
                    Band(13, 4.4, middle, far => far < hang ? Blue : Red);
                    Hung("Medal", neck.Size);
                    break;
                case PetAccessory.BellCollar:
                    Band(14, 4.4, middle, _ => Blue);
                    Hung("Bell", neck.Size);
                    break;
                case PetAccessory.Scarf:
                    Band(29, 4.4, middle, far => ((far / (32 * middle)) % 1 + 1) % 1 < .24 ? Cream : Red, true);
                    Hung("ScarfEnd", middle, 0, neck.Hang < .7 ? 34 * middle : -34 * middle);
                    break;
                case PetAccessory.WaterLily:
                    Band(10, 4.4, middle, _ => Fern);
                    Hung("Lily", neck.Size, .6);
                    break;
                case PetAccessory.Garland:
                    Band(4, 2.6, middle, _ => DarkFern);
                    Strung(24, middle, "FlowerPink", "FlowerWhite", "FlowerOrange", "FlowerRed", "FlowerWhite");
                    break;
                case PetAccessory.LeafBow:
                    Band(9, 4, middle, _ => Tan);
                    Hung("Bow", neck.Size, .8);
                    break;
                case PetAccessory.Pearls:
                    Band(1, 2, middle, _ => Ink);
                    Strung(19, middle, "Pearl");
                    Hung("PinkPearl", neck.Size);
                    break;
                case PetAccessory.Crystal:
                    Band(4, 2.6, middle, _ => Grape);
                    Hung("Crystal", neck.Size);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(present), present, "That is not a present.");
            }

            return on;
        }

        private static void PutPiece(Picture on, PictureSheet pieces, string name, double x, double y, double scale, double turn)
        {
            var piece = pieces[name];
            on.Stamp(pieces.Picture, piece.Box, piece.HoldX, piece.HoldY, x, y, scale / PieceScale, turn);
        }

        // How far a piece reaches below the point it is held by, turned as it hangs.
        private static double Below(PictureSheet.Piece piece, double scale, double turn)
        {
            double sin = Math.Sin(turn * Math.PI / 180), cos = Math.Cos(turn * Math.PI / 180);
            double left = -piece.HoldX * sin, right = (piece.Box.Width - piece.HoldX) * sin;
            double top = -piece.HoldY * cos, bottom = (piece.Box.Height - piece.HoldY) * cos;
            return (Math.Max(left, right) + Math.Max(top, bottom)) * scale / PieceScale;
        }

        // The middle between two eyes, how far apart they are, and how the line through them leans.
        private static (double X, double Y, double Gap, double Turn) Between(IReadOnlyList<PetEyes.Box> eyes)
        {
            double leftX = (eyes[0].Left + eyes[0].Right) / 2.0, leftY = (eyes[0].Top + eyes[0].Bottom) / 2.0;
            double dx = (eyes[1].Left + eyes[1].Right) / 2.0 - leftX, dy = (eyes[1].Top + eyes[1].Bottom) / 2.0 - leftY;
            return (leftX + dx / 2, leftY + dy / 2, Math.Sqrt(dx * dx + dy * dy), Math.Atan2(dy, dx) * 180 / Math.PI);
        }

        private static bool PutGlasses(Picture on, PictureSheet pieces, IReadOnlyList<PetEyes.Box> eyes)
        {
            if (eyes == null || eyes.Count == 0)
                return false;
            if (eyes.Count == 1)
            {
                var eye = eyes[0];
                PutPiece(on, pieces, "GlassesSide", (eye.Left + eye.Right) / 2.0, (eye.Top + eye.Bottom) / 2.0, (eye.Right - eye.Left) / LensWidth, 0);
                return true;
            }

            var (x, y, gap, turn) = Between(eyes);
            PutPiece(on, pieces, "Glasses", x, y, gap / LensGap, turn);
            return true;
        }

        // A band along the neck with its outline, `half` pixels to either side of the line and as long as the line. It stays
        // inside the pet's drawing, so it seems to go round behind, unless it lies `over` everything: then its round ends show,
        // and it is shortened where they would run off the picture.
        private static void PutBand(Picture on, Picture pose, Neck neck, double half, double edge, Func<double, (byte R, byte G, byte B)> color,
            bool over)
        {
            double reach = half + edge + 1, begin = Math.Min(over ? 0 : half + edge, neck.Length / 4), end = neck.Length - begin;
            bool Fits(double far) => neck.PointAt(far).Y is var y && y >= reach && y <= on.Height - reach;
            while (over && begin < neck.Length / 4 && !Fits(begin))
                begin++;
            while (over && end > neck.Length * .75 && !Fits(end))
                end--;
            double left = double.MaxValue, top = double.MaxValue, right = double.MinValue, bottom = double.MinValue;
            for (var i = 0; i < neck.X.Length; i++)
            {
                left = Math.Min(left, neck.X[i]);
                right = Math.Max(right, neck.X[i]);
                top = Math.Min(top, neck.Y[i]);
                bottom = Math.Max(bottom, neck.Y[i]);
            }

            int lastX = Math.Min(on.Width - 1, (int)(right + reach)), lastY = Math.Min(on.Height - 1, (int)(bottom + reach));
            for (var row = Math.Max(0, (int)(top - reach)); row <= lastY; row++)
                for (var column = Math.Max(0, (int)(left - reach)); column <= lastX; column++)
                {
                    double x = column + .5, y = row + .5, best = reach * reach, far = -1;
                    for (var i = 1; i < neck.X.Length; i++)
                    {
                        // The round ends of the band stop where the line does.
                        double begins = neck.Along[i - 1], length = neck.Along[i] - begins;
                        double first = begin - begins, last = end - begins;
                        if (length <= 0 || first > length || last < 0)
                            continue;
                        double dx = (neck.X[i] - neck.X[i - 1]) / length, dy = (neck.Y[i] - neck.Y[i - 1]) / length;
                        double ax = x - neck.X[i - 1], ay = y - neck.Y[i - 1];
                        var t = Math.Max(Math.Max(0, first), Math.Min(Math.Min(length, last), ax * dx + ay * dy));
                        double awayX = ax - dx * t, awayY = ay - dy * t, away = awayX * awayX + awayY * awayY;
                        if (away >= best)
                            continue;
                        best = away;
                        far = begins + t;
                    }

                    if (far < 0)
                        continue;
                    var cover = over ? 1 : pose.Pixels[pose.At(column, row) + 3] / 255f;
                    var distance = Math.Sqrt(best);
                    on.Dab(column, row, Ink.R, Ink.G, Ink.B, cover * (float)Math.Min(1, half + edge - distance + .5));
                    var (r, g, b) = color(far);
                    on.Dab(column, row, r, g, b, cover * (float)Math.Min(1, half - distance + .5));
                }
        }
    }
}
