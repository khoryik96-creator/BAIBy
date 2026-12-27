using System;
using System.Collections.Generic;
using System.Globalization;
using BAIby.Simulation.Pets;

namespace BAIby.Character
{
    // How a postcard shows its pet: a dog or a cat doing something (a drawing of its motion collection), or any pet by its portrait.
    public enum PostcardPose { Dog, Cat, Still }

    // One layer of a postcard. Places and lengths are in the postcard's units, 600 across and 420 down.
    public sealed class PostcardLayer
    {
        internal enum Kinds { Thing, Shade, Glow, Pet }

        internal Kinds Kind;
        // The thing on the place's sheet, and where its corner goes in the scene's own pixels.
        internal string Thing;
        internal double X, Y;
        // A shadow's or a light's reach; how big the pet is, 1 for as usual.
        internal double Size;
        internal double Strength;
        internal byte R, G, B;
        // The pet: turned clockwise about its feet, mirrored, the edge of what stands in front of it (0 when nothing does),
        // and its drawing: a number in its motion collection, or -1 for its portrait, awake or asleep, with a crown or without.
        internal double Turn, Rim;
        internal bool Flip, Asleep, Crown;
        internal int Frame = -1;
    }

    // One postcard from back to front.
    public sealed class PostcardPlan
    {
        internal PostcardPlan(TripPlace place, string scene, List<PostcardLayer> layers)
        {
            Place = place;
            Scene = scene;
            Layers = layers;
            Frame = -1;
            foreach (var layer in layers)
            {
                if (layer.Frame >= 0)
                    Frame = layer.Frame;
                Asleep |= layer.Asleep;
                Crowned |= layer.Crown;
            }
        }

        public TripPlace Place { get; }
        // The packed picture behind everything, usually named as the place.
        public string Scene { get; }
        internal IReadOnlyList<PostcardLayer> Layers { get; }

        // The drawing of the pet's own motion collection this postcard shows, or -1 when it shows the portrait or no pet.
        public int Frame { get; }
        // Whether that portrait sleeps, and whether it wears a crown.
        public bool Asleep { get; }
        public bool Crowned { get; }

        // The drawing for a breed: three dogs have no ball in their bound with one, so they are seen carrying it instead.
        public int FrameFor(PetBreed breed) =>
            Frame == BoundWithBall && (breed == PetBreed.FrenchBulldog || breed == PetBreed.Pekingese || breed == PetBreed.ShihTzu)
                ? CarryBall : Frame;

        private const int CarryBall = 16, BoundWithBall = 17;
    }

    // Every postcard of pet trips (docs/pet-trips.md), as tools/trips/build.py wrote them down in Trips/Cards.
    public sealed class PostcardPlans
    {
        public const string Path = "BAIby/Trips/Cards";

        private readonly Dictionary<(TripPlace, string, PostcardPose), PostcardPlan> cards =
            new Dictionary<(TripPlace, string, PostcardPose), PostcardPlan>();
        private readonly Dictionary<TripPlace, PostcardPlan> usual = new Dictionary<TripPlace, PostcardPlan>();
        private readonly Dictionary<TripPlace, Dictionary<string, PictureSheet.Piece>> things =
            new Dictionary<TripPlace, Dictionary<string, PictureSheet.Piece>>();

        // A place on an ordinary day, without a pet: its own page and what stands behind the halfway question.
        public PostcardPlan Usual(TripPlace place) => usual[place];

        // Best friends is the friend's postcard again (in a gold frame).
        public PostcardPlan Of(TripPlace place, TripCard card, PostcardPose pose) =>
            cards[(place, (card == TripCard.BestFriends ? TripCard.Friend : card).ToString(), pose)];

        // Every drawing of its motion collection a breed needs for all its postcards.
        public IEnumerable<int> FramesFor(PetBreed breed, PostcardPose pose)
        {
            var frames = new HashSet<int>();
            foreach (var card in cards)
                if (card.Key.Item3 == pose && card.Value.Frame >= 0)
                    frames.Add(card.Value.FrameFor(breed));
            return frames;
        }

        // Where each thing is on the place's sheet.
        public Dictionary<string, PictureSheet.Piece> Things(TripPlace place) => things[place];

        // "[Place]" starts a place; under it are its things ("Name x y width height" on its sheet) and its postcards
        // ("Place Card pet: layer; layer; ..."). Lines that start with # are notes.
        public static PostcardPlans Parse(string text)
        {
            var plans = new PostcardPlans();
            var place = default(TripPlace);
            var pieces = new List<string>();
            void Close()
            {
                if (PetTrips.IsPlace(place))
                    plans.things[place] = PictureSheet.Parse(string.Join("\n", pieces));
                pieces.Clear();
            }

            foreach (var raw in (text ?? string.Empty).Split('\n'))
            {
                var line = raw.Trim();
                if (line.Length == 0 || line[0] == '#')
                    continue;
                if (line[0] == '[')
                {
                    Close();
                    place = PlaceNamed(line.Trim('[', ']'), line);
                    continue;
                }

                var colon = line.IndexOf(':');
                if (colon < 0)
                {
                    pieces.Add(line);
                    continue;
                }

                var head = line.Substring(0, colon).Split(' ');
                if (head.Length != 3 || PlaceNamed(head[0], line) != place)
                    throw new FormatException("A postcard needs its place, its name and its pet: " + line);
                var plan = PlanOf(place, line.Substring(colon + 1));
                if (head[1] == "Usual")
                    plans.usual[place] = plan;
                else if (Enum.TryParse<TripCard>(head[1], out _) && Enum.TryParse<PostcardPose>(head[2], true, out var pose))
                    plans.cards[(place, head[1], pose)] = plan;
                else
                    throw new FormatException("There is no such postcard: " + line);
            }

            Close();
            return plans;
        }

        private static TripPlace PlaceNamed(string name, string line) =>
            Enum.TryParse<TripPlace>(name, out var place) && PetTrips.IsPlace(place) ? place :
                throw new FormatException("There is no such place: " + line);

        private static PostcardPlan PlanOf(TripPlace place, string text)
        {
            var scene = place.ToString();
            var layers = new List<PostcardLayer>();
            foreach (var part in text.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var words = part.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (words.Length == 0)
                    continue;
                double Number(int i) => i < words.Length && double.TryParse(words[i], NumberStyles.Float, CultureInfo.InvariantCulture, out var n)
                    ? n : throw new FormatException("Not a layer of a postcard: " + part);
                switch (words[0])
                {
                    case "scene":
                        scene = words[1];
                        break;
                    case "shade":
                        layers.Add(new PostcardLayer
                        {
                            Kind = PostcardLayer.Kinds.Shade, X = Number(1), Y = Number(2), Size = Number(3), Strength = Number(4),
                        });
                        break;
                    case "glow":
                        var color = words.Length == 5 && words[4].Length == 6 &&
                            int.TryParse(words[4], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var rgb) ? rgb :
                            throw new FormatException("A light needs a colour: " + part);
                        layers.Add(new PostcardLayer
                        {
                            Kind = PostcardLayer.Kinds.Glow, X = Number(1), Y = Number(2), Size = Number(3), R = (byte)(color >> 16),
                            G = (byte)(color >> 8), B = (byte)color,
                        });
                        break;
                    case "pose":
                    case "still":
                        var still = words[0] == "still";
                        layers.Add(new PostcardLayer
                        {
                            Kind = PostcardLayer.Kinds.Pet, X = Number(1), Y = Number(2), Size = Number(3), Turn = Number(4), Flip = Number(5) > 0,
                            Rim = Number(6), Frame = still ? -1 : (int)Number(7), Asleep = still && Number(7) > 0, Crown = still && Number(8) > 0,
                        });
                        break;
                    default:
                        layers.Add(new PostcardLayer { Kind = PostcardLayer.Kinds.Thing, Thing = words[0], X = Number(1), Y = Number(2) });
                        break;
                }
            }

            return new PostcardPlan(place, scene, layers);
        }
    }

    // A pet ready to stand on a postcard: a picture of it that looks to the right.
    public sealed class PostcardPet
    {
        // How many units a pixel takes: of a portrait, grown and young, and of the motion drawings at their plain size.
        private const double FrameScale = 1.24;
        // The feet in a motion drawing's cell of 340 x 240.
        public const int FrameFootX = 170, FrameFootY = 213;
        // The middle and the size of the room for a fish in its bowl, and the bowl's open top, in units.
        private const double BowlX = 84, BowlY = 82, BowlWidth = 112, BowlHeight = 88, BowlTop = 20, YoungFish = .78;
        private const int BowlDetail = 2;

        private readonly Picture picture;
        private readonly PictureBox part;
        private readonly double footX, footY, scale, tall;
        private readonly bool mirrored;
        // Where a crown sits: the middle of its lower edge from the feet, its width and how it leans; no width, no crown.
        private double crownX, crownY, crownWidth, crownTurn;

        private PostcardPet(Picture picture, PictureBox part, double footX, double footY, double scale, bool mirrored, double tall)
        {
            this.picture = picture;
            this.part = part;
            this.footX = footX;
            this.footY = footY;
            this.scale = scale;
            this.mirrored = mirrored;
            this.tall = tall;
        }

        // A drawing of a cat's or a dog's motion collection, with `detail` times the pixels of its plain size (a cell of
        // 340 x 240). `footX`, `footY`: where its feet are on the picture, FrameFootX, FrameFootY of the plain cell.
        public static PostcardPet InMotion(Picture drawing, double footX, double footY, int detail)
        {
            var drawn = drawing.Drawn(drawing.All);
            if (drawn.IsEmpty)
                return null;
            return new PostcardPet(drawing, drawn, footX - drawn.Left, footY - drawn.Top, FrameScale / detail, false, footY - drawn.Top);
        }

        // A drawn portrait. `eyes` are its two eyes, when they are known, for a crown.
        public static PostcardPet Portrait(Species species, PetStage stage, Picture portrait, IReadOnlyList<PetEyes.Box> eyes)
        {
            var drawn = portrait.Drawn(portrait.All);
            if (drawn.IsEmpty)
                return null;
            var mirrored = species == Species.Rabbit || species == Species.Hamster || species == Species.Dog;
            var pet = new PostcardPet(portrait, drawn, drawn.Width / 2.0, drawn.Height, ScaleOf(species, stage), mirrored, drawn.Height);
            if (eyes == null || eyes.Count != 2)
                return pet;

            // The top of the head is the first of the drawing in the columns between its eyes.
            double leftX = (eyes[0].Left + eyes[0].Right) / 2.0, rightX = (eyes[1].Left + eyes[1].Right) / 2.0;
            double lean = (eyes[1].Top + eyes[1].Bottom - eyes[0].Top - eyes[0].Bottom) / 2.0;
            int middle = (int)Math.Round((leftX + rightX) / 2), top = drawn.Top;
            while (top < drawn.Top + drawn.Height && !Solid(portrait, middle, top))
                top++;
            pet.crownX = (middle - drawn.Left - pet.footX) * (mirrored ? -1 : 1);
            pet.crownY = top - drawn.Top - pet.footY;
            pet.crownWidth = 1.15 * (rightX - leftX);
            pet.crownTurn = Math.Atan2(lean, rightX - leftX) * 180 / Math.PI * (mirrored ? -1 : 1);
            return pet;
        }

        // A fish, in the bowl it travels in.
        public static PostcardPet InBowl(PetStage stage, Picture fish, Picture bowlBack, Picture bowlFront)
        {
            var drawn = fish.Drawn(fish.All);
            if (drawn.IsEmpty)
                return null;
            var all = new Picture((byte[])bowlBack.Pixels.Clone(), bowlBack.Width, bowlBack.Height, bowlBack.Order);
            var fit = Math.Min(BowlWidth / drawn.Width, BowlHeight / drawn.Height) * (stage == PetStage.Young ? YoungFish : 1);
            all.Stamp(fish, drawn, drawn.Width / 2.0, drawn.Height / 2.0, BowlX * BowlDetail, BowlY * BowlDetail, fit * BowlDetail);
            all.Lay(bowlFront, bowlFront.All, 0, 0);
            return new PostcardPet(all, all.All, all.Width / 2.0, all.Height, 1.0 / BowlDetail, false, all.Height)
            {
                crownX = BowlX * BowlDetail - all.Width / 2.0,
                crownY = BowlTop * BowlDetail - all.Height,
                crownWidth = 62 * BowlDetail,
            };
        }

        private static double ScaleOf(Species species, PetStage stage)
        {
            var young = stage == PetStage.Young;
            switch (species)
            {
                case Species.Rabbit: return young ? .27 : .34;
                case Species.Hamster: return young ? .22 : .27;
                default: return young ? .28 : .335;
            }
        }

        private static bool Solid(Picture picture, int x, int y)
        {
            for (var i = Math.Max(0, x - 4); i <= Math.Min(picture.Width - 1, x + 4); i++)
                if (picture.Pixels[picture.At(i, y) + 3] > 127)
                    return true;
            return false;
        }

        // The pet alone, looking to the right, as big as it is beside a motion drawing at its plain size (a unit to a pixel).
        internal Picture OnTheRoad(int detail, out double feetX, out double feetY)
        {
            var size = scale / FrameScale * detail;
            var picture = new Picture((int)Math.Ceiling(part.Width * size) + 2, (int)Math.Ceiling(part.Height * size) + 2, this.picture.Order);
            feetX = 1 + (mirrored ? part.Width - footX : footX) * size;
            feetY = 1 + footY * size;
            picture.Stamp(this.picture, part, footX, footY, feetX, feetY, size, 0, mirrored);
            return picture;
        }

        // Puts the pet on a postcard of `detail` pixels to a unit, and the crown, when its layer asks for one.
        internal void Stand(Picture on, PostcardLayer spot, double detail, PictureSheet things)
        {
            // How far a pet looks out over what stands in front of it, at least.
            const double Peek = 62;
            var size = scale * spot.Size;
            var y = spot.Rim > 0 ? Math.Min(spot.Y, spot.Rim - Peek + tall * size) : spot.Y;
            on.Stamp(picture, part, footX, footY, spot.X * detail, y * detail, size * detail, spot.Turn, spot.Flip != mirrored);
            if (!spot.Crown || crownWidth <= 0)
                return;
            var crown = things["Crown"];
            double side = (spot.Flip ? -crownX : crownX) * size, up = crownY * size;
            double sin = Math.Sin(spot.Turn * Math.PI / 180), cos = Math.Cos(spot.Turn * Math.PI / 180);
            on.Stamp(things.Picture, crown.Box, crown.Box.Width / 2.0, crown.Box.Height * .84, (spot.X + side * cos - up * sin) * detail,
                (y + side * sin + up * cos) * detail, crownWidth * size * detail / crown.Box.Width, spot.Turn + (spot.Flip ? -crownTurn : crownTurn));
        }
    }

    // One postcard being painted, a layer at a time, so that a phone can spread the work over a few frames.
    public sealed class PostcardPainting
    {
        // The scenes and the things in them have this many pixels to a unit.
        public const int Detail = 2;
        public const int Width = 600, Height = 420;
        // A small postcard has a quarter of a big one's pixels each way.
        public const int Shrink = 4;

        private readonly PostcardPlan plan;
        private readonly PictureSheet things;
        private readonly PostcardPet pet;
        private readonly double detail;
        private int next;

        // `scene` is the plan's scene (for a small postcard already Shrunk) and `things` the sheet of its place; `pet` may be
        // null for a place without one.
        public PostcardPainting(PostcardPlan plan, Picture scene, PictureSheet things, PostcardPet pet, bool small)
        {
            this.plan = plan ?? throw new ArgumentNullException(nameof(plan));
            this.things = things ?? throw new ArgumentNullException(nameof(things));
            var size = small ? Shrink : 1;
            if (scene == null || scene.Width != Width * Detail / size || scene.Height != Height * Detail / size)
                throw new ArgumentException("This postcard's scene is " + Width * Detail / size + " x " + Height * Detail / size + " pixels.",
                    nameof(scene));
            this.pet = pet;
            detail = (double)Detail / size;
            Picture = new Picture((byte[])scene.Pixels.Clone(), scene.Width, scene.Height, scene.Order);
        }

        // The postcard as far as it is painted.
        public Picture Picture { get; }

        // Paints the next layer. False when there is none left.
        public bool Step()
        {
            if (next >= plan.Layers.Count)
                return false;
            var layer = plan.Layers[next++];
            switch (layer.Kind)
            {
                case PostcardLayer.Kinds.Thing:
                    var box = things[layer.Thing].Box;
                    if (detail == Detail)
                        Picture.Lay(things.Picture, box, (int)layer.X, (int)layer.Y);
                    else
                        Picture.Stamp(things.Picture, box, 0, 0, layer.X * detail / Detail, layer.Y * detail / Detail, detail / Detail);
                    break;
                case PostcardLayer.Kinds.Shade:
                    Picture.Shade(layer.X * detail, layer.Y * detail, layer.Size * detail, layer.Size * .13 * detail, 0x4A, 0x2F, 0x22, layer.Strength);
                    break;
                case PostcardLayer.Kinds.Glow:
                    Picture.Glow(layer.X * detail, layer.Y * detail, layer.Size * detail, layer.R, layer.G, layer.B);
                    break;
                default:
                    pet?.Stand(Picture, layer, detail, things);
                    break;
            }

            return next < plan.Layers.Count;
        }

        public Picture Finish()
        {
            while (Step())
            {
            }

            return Picture;
        }
    }
}
