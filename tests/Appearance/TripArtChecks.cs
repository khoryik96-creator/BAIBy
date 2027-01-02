using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BAIby.Character;
using BAIby.Simulation.Pets;

namespace BAIby.Tests.Appearance
{
    // The pictures pet trips paint (docs/pet-trips.md): the presents a pet wears and the postcards it sends, checked against
    // the shipped art.
    internal static class TripArtChecks
    {
        private static readonly string Resources = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..",
            "unity", "Assets", "Resources"));
        private static readonly string Pets = Path.Combine(Resources, "BAIby", "PetArt");
        private static readonly string[] Poses = { "GrownAwake", "GrownRest", "YoungAwake", "YoungRest" };

        public static void Run(Action<bool, string> check)
        {
            Pictures(check);
            Presents(check);
            Postcards(check);
            OnTheRoad(check);
            SoftEdges(check);
        }

        private static Picture Read(string path, PixelRowOrder order = PixelRowOrder.TopDown)
        {
            var (width, height) = Png.Size(path);
            var picture = new Picture(Png.Read(path, width, height), width, height, PixelRowOrder.TopDown);
            return order == PixelRowOrder.TopDown ? picture : Turned(picture);
        }

        // The same picture with its rows stored the other way up.
        private static Picture Turned(Picture picture)
        {
            var other = picture.Order == PixelRowOrder.TopDown ? PixelRowOrder.BottomUp : PixelRowOrder.TopDown;
            var turned = new Picture(picture.Width, picture.Height, other);
            for (var y = 0; y < picture.Height; y++)
                Array.Copy(picture.Pixels, picture.At(0, y), turned.Pixels, turned.At(0, y), picture.Width * 4);
            return turned;
        }

        private static bool Same(Picture a, Picture b) => a.Pixels.AsSpan().SequenceEqual((a.Order == b.Order ? b : Turned(b)).Pixels);

        private static (int R, int G, int B, int A) Pixel(Picture picture, int x, int y)
        {
            var at = picture.At(x, y);
            return (picture.Pixels[at], picture.Pixels[at + 1], picture.Pixels[at + 2], picture.Pixels[at + 3]);
        }

        // A picture of coloured squares, 4 pixels each, clear along its edge.
        private static Picture Squares(int width, int height, PixelRowOrder order)
        {
            var picture = new Picture(width, height, order);
            for (var y = 1; y < height - 1; y++)
                for (var x = 1; x < width - 1; x++)
                    picture.Dab(x, y, (byte)(x / 4 * 40), (byte)(y / 4 * 50), 90, 1);
            return picture;
        }

        // Painting on a picture gives the same result whichever way its rows are stored, and ends up where it should.
        private static void Pictures(Action<bool, string> check)
        {
            foreach (var order in new[] { PixelRowOrder.TopDown, PixelRowOrder.BottomUp })
            {
                var part = Squares(20, 14, order);
                var label = order.ToString();
                check(Pixel(part, 0, 0).A == 0 && Pixel(part, 1, 1) == (0, 0, 90, 255) && Pixel(part, 18, 12) == (160, 150, 90, 255),
                    label + ": a dab lands on its own pixel");
                check(part.Drawn(part.All) is { Left: 1, Top: 1, Width: 18, Height: 12 }, label + ": the drawn part leaves out the clear edge");
                check(new Picture(5, 5, order).Drawn(new PictureBox(0, 0, 5, 5)).IsEmpty, label + ": nothing is drawn on an empty picture");

                Picture Painted(Action<Picture> paint)
                {
                    var on = new Picture(60, 50, order);
                    paint(on);
                    return on;
                }

                var laid = Painted(on => on.Lay(part, part.All, 7, 9));
                check(Pixel(laid, 8, 10) == (0, 0, 90, 255) && Pixel(laid, 25, 21) == (160, 150, 90, 255) && Pixel(laid, 6, 9).A == 0,
                    label + ": a part lies where its corner was put");
                check(Same(laid, Painted(on => on.Stamp(part, part.All, 0, 0, 7, 9, 1))), label + ": at its own size a stamp is the same as laying it down");
                check(Same(laid, Painted(on => on.Stamp(part, part.All, 5, 3, 12, 12, 1))), label + ": the point it is held by goes where it was put");
                var over = Painted(on => on.Lay(part, part.All, -5, 45));
                check(Pixel(over, 0, 46) == Pixel(part, 5, 1) && Pixel(over, 14, 49).A == 0, label + ": what runs over the edge is left out");

                var mirrored = Painted(on => on.Stamp(part, part.All, 10, 7, 30, 25, 1, 0, true));
                check(Pixel(mirrored, 21, 19) == Pixel(part, 18, 1) && Pixel(mirrored, 38, 19) == Pixel(part, 1, 1), label + ": a mirrored stamp is mirrored about its point");
                var quarter = Painted(on => on.Stamp(part, part.All, 10, 7, 30, 25, 1, 90));
                check(Pixel(quarter, 35, 16) == Pixel(part, 1, 1) && Pixel(quarter, 24, 33) == Pixel(part, 18, 12), label + ": a turn is clockwise");
                var twice = Painted(on => on.Stamp(part, part.All, 0, 0, 0, 0, 2));
                check(Pixel(twice, 20, 14) == Pixel(part, 10, 7) && Pixel(twice, 45, 14).A == 0, label + ": a stamp grows with its scale");
                var half = Painted(on => on.Stamp(part, part.All, 0, 0, 0, 0, .5));
                check(Pixel(half, 5, 3).A == 255 && half.Drawn(half.All) is { Left: 0, Top: 0, Width: 10, Height: 7 }, label + ": and shrinks with it");

                var small = laid.Shrunk(4);
                check(small.Width == 15 && small.Height == 12 && small.Order == order && Pixel(small, 4, 4).A == 255 && Pixel(small, 12, 8).A == 0,
                    label + ": a smaller copy has the same picture");
                var lit = Painted(on =>
                {
                    on.Shade(30, 25, 12, 4, 10, 20, 30, 1);
                    on.Glow(30, 10, 8, 250, 240, 200);
                });
                check(Pixel(lit, 30, 25) == (10, 20, 30, 255) && Pixel(lit, 30, 31).A == 0 && Pixel(lit, 44, 25).A == 0, label + ": a shade is flat and wide");
                check(Pixel(lit, 30, 10).A > 200 && Pixel(lit, 35, 10).A is > 20 and < 150 && Pixel(lit, 39, 10).A == 0, label + ": a light fades to its edge");
                check(Same(lit, Turned(lit)) && Same(mirrored, Turned(mirrored)), label + ": the rows can be stored either way");
            }

            Picture Mixed(PixelRowOrder order) => new Picture(40, 40, order).With(on => on.Stamp(Squares(20, 14, order), new PictureBox(0, 0, 20, 14), 4, 4, 18, 20, 1.3, 33, true));
            check(Same(Mixed(PixelRowOrder.TopDown), Mixed(PixelRowOrder.BottomUp)), "a turned, mirrored, bigger stamp is the same both ways up");
            check(Throws<ArgumentOutOfRangeException>(() => new Picture(4, 4, PixelRowOrder.TopDown).Lay(new Picture(4, 4, PixelRowOrder.TopDown), new PictureBox(2, 0, 4, 4), 0, 0)),
                "a part has to be on its picture");
            check(Throws<ArgumentException>(() => new Picture(new byte[5], 2, 2, PixelRowOrder.TopDown)), "a picture has all its pixels");

            var pieces = PictureSheet.Parse("# a note\nBell 1 2 30 40 15 6\n\nLeaf 0 0 10 20\n");
            check(pieces.Count == 2 && pieces["Bell"].Box.Height == 40 && pieces["Bell"].HoldY == 6 && pieces["Leaf"].HoldX == 5, "a sheet's pieces are read");
            foreach (var bad in new[] { "Bell 1 2 30", "Bell 1 2 30 40 5", "Bell 1 2 30 forty", "Bell 1 2 0 40" })
                check(Throws<FormatException>(() => PictureSheet.Parse(bad)), "a broken piece is refused: " + bad);
        }

        private static Picture With(this Picture picture, Action<Picture> paint)
        {
            paint(picture);
            return picture;
        }

        private static bool Throws<T>(Action action) where T : Exception
        {
            try
            {
                action();
                return false;
            }
            catch (T)
            {
                return true;
            }
        }

        // Every present fits every drawn pet, awake and asleep: it has a neck to hang on, the whole of it is on the picture,
        // it is seen, and it does not hide the pet.
        private static void Presents(Action<bool, string> check)
        {
            var necks = PetPresents.ParseNecks(File.ReadAllText(Path.Combine(Resources, PetPresents.NecksPath + ".txt")));
            var eyes = PetEyes.Parse(File.ReadAllText(Path.Combine(Pets, "Eyes.txt")));
            var sheet = new PictureSheet(Read(Path.Combine(Resources, PetPresents.PicturePath + ".bytes")),
                PictureSheet.Parse(File.ReadAllText(Path.Combine(Resources, PetPresents.PiecesPath + ".txt"))));
            var presents = PetTrips.Stops.Select(stop => stop.Present).ToArray();
            var used = new HashSet<string>();
            var jobs = new List<(string Key, string File, PetPresents.Neck Neck, PetEyes.Box[] Eyes, bool Fish)>();
            foreach (var breed in ((Species[])Enum.GetValues(typeof(Species))).SelectMany(PetCatalog.Default.BreedsOf))
            {
                var folder = Path.Combine(Pets, breed.Species.ToString(), breed.Breed.ToString());
                // Every coat of a breed shares its drawing, except street cats: each is another cat.
                foreach (var coat in breed.Breed == PetBreed.StreetCat ? breed.Coats : breed.Coats.Take(1))
                    foreach (var pose in Poses)
                    {
                        string plain = PetEyes.Key(breed.Species.ToString(), breed.Breed.ToString(), pose), own = PetEyes.Key(breed.Species.ToString(), breed.Breed + "/" + coat, pose);
                        var key = necks.ContainsKey(own) ? own : plain;
                        used.Add(key);
                        check(necks.TryGetValue(key, out var neck), own + " has a neck to wear a present on");
                        var file = Path.Combine(folder, coat.ToString(), pose + ".bytes");
                        if (neck == null || !File.Exists(file))
                            continue;
                        eyes.TryGetValue(eyes.ContainsKey(own) ? own : plain, out var box);
                        jobs.Add((own, file, neck, box, breed.Species == Species.Fish));
                    }
            }

            check(necks.Keys.All(used.Contains), "every neck belongs to a drawing: " + string.Join(", ", necks.Keys.Where(key => !used.Contains(key))));
            check(jobs.Count >= 224, "all drawings are looked at (" + jobs.Count + ")");
            foreach (var (passed, label) in jobs.AsParallel().AsOrdered().SelectMany(job =>
            {
                var found = new List<(bool, string)>();
                var pose = Read(job.File, PixelRowOrder.BottomUp);
                var drawn = Enumerable.Range(0, pose.Pixels.Length / 4).Count(i => pose.Pixels[i * 4 + 3] > 127);
                foreach (var present in presents)
                {
                    var layer = PetPresents.Draw(present, pose, sheet, job.Neck, job.Eyes);
                    var name = present + " on " + job.Key;
                    if (present == PetAccessory.Sunglasses && job.Eyes == null)
                    {
                        found.Add((layer == null, name + " stays off closed eyes"));
                        if (!job.Fish)
                            continue;
                        layer = PetPresents.Draw(present, pose, sheet, null, new[] { new PetEyes.Box(200, 200, 270, 270) });
                    }

                    if (layer == null)
                    {
                        found.Add((false, name + " is drawn"));
                        continue;
                    }

                    int covered = 0, edge = 0;
                    for (var y = 0; y < layer.Height; y++)
                        for (var x = 0; x < layer.Width; x++)
                            if (layer.Pixels[layer.At(x, y) + 3] > 127)
                            {
                                covered++;
                                if (x == 0 || y == 0 || x == layer.Width - 1 || y == layer.Height - 1)
                                    edge++;
                            }
                    var share = (double)covered / drawn;
                    found.Add((share > .004 && share < (present == PetAccessory.Sunglasses ? .3 : .22), name + " is neither lost nor hiding the pet (" + share.ToString("0.000") + ")"));
                    found.Add((edge <= 16, name + " is not cut off at the edge of the picture (" + edge + ")"));
                }

                return found;
            }))
                check(passed, label);

            var (straight, moved) = (new PetPresents.Neck(new double[] { 100, 200, 300 }, new double[] { 50, 50, 50 }, 1.2, .5),
                new[] { new PetEyes.Box(120, 10, 140, 30), new PetEyes.Box(220, 10, 240, 30) });
            var higher = new[] { new PetEyes.Box(130, 0, 150, 20), new PetEyes.Box(230, 0, 250, 20) };
            var followed = straight.Follow(moved, higher);
            check(Math.Abs(straight.Length - 200) < .01 && Math.Abs(straight.PointAt(50).X - 150) < .5 && straight.PointAt(50).Turn == 0, "a neck is as long as its line");
            check(Math.Abs(followed.PointAt(0).X - 110) < .01 && Math.Abs(followed.PointAt(0).Y - 40) < .01 && followed.Size == straight.Size, "a neck follows a face that sits elsewhere");
            check(straight.Follow(null, higher) == straight, "and stays when the face is not known");
            foreach (var bad in new[] { "Cat/A/B 1 2 | 1 .5", "Cat/A/B 1 2 3 | 1 .5", "Cat/A/B 1 2 3 4 1 .5", "Cat/A/B 1 2 3 4 | 0 .5", "Cat/A/B 1 2 3 x | 1 .5" })
                check(Throws<FormatException>(() => PetPresents.ParseNecks(bad)), "a broken neck is refused: " + bad);
            check(Throws<ArgumentOutOfRangeException>(() => PetPresents.Draw(PetAccessory.Collar, new Picture(10, 10, PixelRowOrder.TopDown), sheet, straight, null)),
                "a collar is not a present");
        }

        // Every place has its four postcards for a dog, a cat and any other pet. Whatever they show is on the place's sheet and
        // in the picture, and the household's pet is always to be seen, however small it is.
        private static void Postcards(Action<bool, string> check)
        {
            var folder = Path.Combine(Resources, "BAIby", "Trips");
            var plans = PostcardPlans.Parse(File.ReadAllText(Path.Combine(Resources, PostcardPlans.Path + ".txt")));
            var white = new Picture(PostcardPainting.Width * PostcardPainting.Detail, PostcardPainting.Height * PostcardPainting.Detail, PixelRowOrder.BottomUp);
            Array.Fill(white.Pixels, (byte)255);
            var whiteSmall = white.Shrunk(PostcardPainting.Shrink);
            // A pet as small as the smallest hamster, and one as big as the biggest cat, in a colour nothing else has.
            Picture Flat(int width, int height)
            {
                var pet = new Picture(width, height, PixelRowOrder.BottomUp);
                for (var y = 0; y < height; y++)
                    for (var x = 0; x < width; x++)
                        pet.Dab(x, y, 255, 0, 255, 1);
                return pet;
            }

            var eyes = new[] { new PetEyes.Box(60, 60, 90, 90), new PetEyes.Box(130, 60, 160, 90) };
            var small = PostcardPet.Portrait(Species.Hamster, PetStage.Young, Flat(220, 170), eyes);
            var big = PostcardPet.Portrait(Species.Cat, PetStage.Grown, Flat(420, 590), eyes);
            // The drawing of a motion collection fills a part of its cell.
            var cell = new Picture(340, 240, PixelRowOrder.BottomUp);
            cell.Lay(Flat(150, 110), new PictureBox(0, 0, 150, 110), 95, 103);
            var moving = PostcardPet.InMotion(cell, PostcardPet.FrameFootX, PostcardPet.FrameFootY, 1);

            var jobs = new List<(string Label, PostcardPlan Plan, PostcardPet Pet, PictureSheet Things)>();
            foreach (var stop in PetTrips.Stops)
            {
                var place = stop.Place;
                var sheet = new PictureSheet(Read(Path.Combine(folder, place + "Things.bytes"), PixelRowOrder.BottomUp), plans.Things(place));
                foreach (var name in plans.Things(place).Keys)
                {
                    var box = sheet[name].Box;
                    check(box.Left >= 0 && box.Top >= 0 && box.Left + box.Width <= sheet.Picture.Width && box.Top + box.Height <= sheet.Picture.Height,
                        place + "'s " + name + " is on its sheet");
                }

                check(plans.Usual(place).Frame < 0 && plans.Usual(place).Scene == place.ToString(), place + " has a picture without a pet");
                jobs.Add((place + " on an ordinary day", plans.Usual(place), null, sheet));
                foreach (var card in PetTrips.Cards)
                    foreach (var pose in (PostcardPose[])Enum.GetValues(typeof(PostcardPose)))
                    {
                        var plan = plans.Of(place, card, pose);
                        var label = place + " " + card + " for a " + pose;
                        check(File.Exists(Path.Combine(folder, plan.Scene + ".bytes")), label + " has a scene");
                        check(pose != PostcardPose.Still || plan.Frame < 0, label + " shows a portrait");
                        check(plan.Frame < 0 || (pose == PostcardPose.Dog ? plan.Frame < 32 : plan.Frame >= 44 && plan.Frame < 69), label + " has a drawing to use");
                        if (card == TripCard.BestFriends)
                        {
                            check(plan == plans.Of(place, TripCard.Friend, pose), label + " is the friend's picture");
                            continue;
                        }

                        if (plan.Frame >= 0)
                        {
                            jobs.Add((label, plan, moving, sheet));
                            continue;
                        }

                        jobs.Add((label + ", tiny", plan, small, sheet));
                        jobs.Add((label + ", big", plan, big, sheet));
                    }
            }

            check(jobs.Count(job => job.Plan.Scene == "MountainNight") >= 3 && jobs.Count(job => job.Plan.Asleep) == 2 &&
                jobs.Where(job => job.Plan.Crowned).All(job => job.Label.StartsWith("Castle First")) && jobs.Any(job => job.Plan.Crowned),
                "the northern lights come at night, one pet naps, and guests at the castle wear a crown");
            foreach (var (passed, label) in jobs.AsParallel().AsOrdered().SelectMany(job =>
            {
                var painted = new PostcardPainting(job.Plan, whiteSmall, job.Things, job.Pet, true).Finish();
                int seen = 0, left = painted.Width, right = -1, drawn = 0;
                for (var y = 0; y < painted.Height; y++)
                    for (var x = 0; x < painted.Width; x++)
                    {
                        var (r, g, b, _) = Pixel(painted, x, y);
                        drawn += r < 250 || g < 250 || b < 250 ? 1 : 0;
                        if (r < 235 || g > 20 || b < 235)
                            continue;
                        seen++;
                        left = Math.Min(left, x);
                        right = Math.Max(right, x);
                    }
                return new[]
                {
                    (painted.Width == 300 && painted.Height == 210, job.Label + " is a small postcard"),
                    (job.Pet == null ? seen == 0 : seen > 150 && left > 0 && right < painted.Width - 1, job.Label + " shows its pet (" + seen + ")"),
                    (job.Pet == null || drawn > seen + 40, job.Label + " shows something else too"),
                };
            }))
                check(passed, label);

            // Big and small postcards are the same picture.
            var park = plans.Of(TripPlace.Castle, TripCard.First, PostcardPose.Still);
            var castle = new PictureSheet(Read(Path.Combine(folder, "CastleThings.bytes"), PixelRowOrder.BottomUp), plans.Things(TripPlace.Castle));
            Picture large = new PostcardPainting(park, white, castle, big, false).Finish(), little = new PostcardPainting(park, whiteSmall, castle, big, true).Finish();
            var away = large.Shrunk(4).Pixels.Zip(little.Pixels, (a, b) => Math.Abs(a - b)).Average();
            check(large.Width == 1200 && away < 1.5, "a small postcard is the big one, smaller (" + away.ToString("0.00") + ")");
            check(Throws<ArgumentException>(() => new PostcardPainting(park, white, castle, big, true)) &&
                Throws<ArgumentException>(() => new PostcardPainting(park, whiteSmall, castle, big, false)), "a scene has its size");

            // Three dogs are drawn without a ball in their bound: they carry it.
            check(plans.Of(TripPlace.Park, TripCard.First, PostcardPose.Dog).FrameFor(PetBreed.Corgi) == 17 &&
                plans.Of(TripPlace.Park, TripCard.First, PostcardPose.Dog).FrameFor(PetBreed.ShihTzu) == 16, "a dog without a ball in its bound carries one");
            var needed = plans.FramesFor(PetBreed.ShihTzu, PostcardPose.Dog).ToArray();
            check(needed.Contains(16) && !needed.Contains(17) && !needed.Contains(-1) && needed.Length > 8 &&
                !plans.FramesFor(PetBreed.Bengal, PostcardPose.Still).Any(), "a breed's drawings are known before they are fetched");

            // The crown sits on top of the head, between the eyes.
            var bare = new PictureSheet(new Picture(castle.Picture.Width, castle.Picture.Height, PixelRowOrder.BottomUp).With(on =>
                on.Lay(castle.Picture, castle["Crown"].Box, castle["Crown"].Box.Left, castle["Crown"].Box.Top)), plans.Things(TripPlace.Castle));
            var crowned = new PostcardPainting(park, white, bare, big, false).Finish();
            var gold = new List<(int X, int Y)>();
            for (var y = 0; y < crowned.Height; y++)
                for (var x = 0; x < crowned.Width; x++)
                    if (Pixel(crowned, x, y) is var (r, g, b, _) && r > 240 && g is > 190 and < 220 && b < 100)
                        gold.Add((x, y));
            check(gold.Count > 500, "a guest at the castle wears a crown (" + gold.Count + ")");

            var bowl = PostcardPet.InBowl(PetStage.Young, Flat(400, 200), Read(Path.Combine(folder, "BowlBack.bytes")), Read(Path.Combine(folder, "BowlFront.bytes")));
            var swim = new PostcardPainting(park, whiteSmall, castle, bowl, true).Finish();
            check(Enumerable.Range(0, swim.Pixels.Length / 4).Count(i => swim.Pixels[i * 4] > 200 && swim.Pixels[i * 4 + 1] < 90 && swim.Pixels[i * 4 + 2] > 200) > 150,
                "a fish is seen in its bowl");
            check(PostcardPet.Portrait(Species.Cat, PetStage.Grown, new Picture(20, 20, PixelRowOrder.TopDown), null) == null, "an empty drawing is no pet");
            foreach (var bad in new[] { "[Nowhere]", "[Park]\nFarm First dog: shade 1 2 3 4", "[Park]\nPark Third dog: shade 1 2 3 4", "[Park]\nPark First dog: shade 1 2", "[Park]\nPark First dog: glow 1 2 3 red" })
                check(Throws<FormatException>(() => PostcardPlans.Parse(bad)), "a broken postcard is refused: " + bad.Replace('\n', ' '));
        }

        // On its way a pet has its backpack on: on the back of every dog and cat, in the same place at every step, and behind
        // everyone else.
        private static void OnTheRoad(Action<bool, string> check)
        {
            var sheet = new PictureSheet(Read(Path.Combine(Resources, PetPresents.PicturePath + ".bytes")),
                PictureSheet.Parse(File.ReadAllText(Path.Combine(Resources, PetPresents.PiecesPath + ".txt"))));
            var art = Path.GetFullPath(Path.Combine(Resources, "..", "..", "..", "art"));
            // The base sheet of one coat of every breed, grown and young: a coat changes only the colours. A street cat's coat is
            // a cat of its own.
            var walks = new List<(string Label, string File, int Columns, int[] Steps)>();
            foreach (var breed in Directory.GetDirectories(Path.Combine(art, "dog-motion", "Sheets")))
                foreach (var stage in new[] { "Grown", "Young" })
                    walks.Add((Path.GetFileName(breed) + " " + stage, Path.Combine(FirstOf(breed), stage + "_Neat.png"), 4, new[] { 0, 1, 2, 3 }));
            foreach (var breed in Directory.GetDirectories(Path.Combine(art, "cat-motion", "Sheets")))
                foreach (var coat in Path.GetFileName(breed) == "Street" ? Directory.GetDirectories(breed) : new[] { FirstOf(breed) })
                    foreach (var stage in new[] { "Grown", "Young" })
                        walks.Add((Path.GetFileName(breed) + " " + Path.GetFileName(coat) + " " + stage, Path.Combine(coat, "Neat", stage + ".png"), 6,
                            new[] { 0, 4, 8, 12, 16, 20, 24, 28 }));
            check(walks.Count >= 60, "there are walks to check");
            foreach (var (passed, label) in walks.OrderBy(walk => walk.Label, StringComparer.Ordinal).AsParallel().AsOrdered().SelectMany(walk =>
            {
                var whole = Read(walk.File);
                var bare = walk.Steps.Select(step =>
                {
                    var one = new Picture(340, 240, PixelRowOrder.TopDown);
                    one.Lay(whole, new PictureBox(step % walk.Columns * 340, step / walk.Columns * 240, 340, 240), 0, 0);
                    return one;
                }).ToList();
                var road = RoadPet.Walking(bare.Select(one => new RoadPet.Step(one, PostcardPet.FrameFootX, PostcardPet.FrameFootY, 1)).ToList(), sheet);
                var packs = road.Steps.Select(PackOn).ToList();
                var tall = road.Steps[0].Drawn(road.Steps[0].All).Height;
                // How far along its back the pack is, from the hind feet to the fore feet of its widest step, and in how many of
                // the drawings no ear or tail was in its place.
                var feet = bare.Select(one => one.Drawn(new PictureBox(0, 200, 340, 40), 128)).OrderByDescending(box => box.Width).First();
                var along = (packs[0].X - road.FootX + PostcardPet.FrameFootX - feet.Left) / feet.Width;
                var clear = bare.Zip(packs, (one, pack) =>
                {
                    int column = (int)(pack.X - road.FootX + PostcardPet.FrameFootX), top = 0;
                    while (top < one.Height && Pixel(one, column, top).A < 128)
                        top++;
                    return top + road.FootY - PostcardPet.FrameFootY > pack.Bottom - 12;
                }).Count(open => open);
                return new[]
                {
                    (road.Way == RoadPet.Going.Walks && road.Steps.Count == walk.Steps.Length && road.Steps.All(step => step.Width == road.Steps[0].Width && step.Height == road.Steps[0].Height),
                        walk.Label + " walks in pictures of one size"),
                    (packs.All(pack => pack.Seen > 250), walk.Label + " has its whole pack on (" + packs.Min(pack => pack.Seen) + ")"),
                    (packs.Max(pack => pack.X) - packs.Min(pack => pack.X) < 2, walk.Label + "'s pack does not slide"),
                    (packs.Max(pack => pack.Y) - packs.Min(pack => pack.Y) < tall * .12, walk.Label + "'s pack does not jump (" +
                        (packs.Max(pack => pack.Y) - packs.Min(pack => pack.Y)).ToString("0.0") + " of " + tall + ")"),
                    // Below it is the pet: it lies on a back, not on an ear or in the air.
                    (road.Steps.Zip(packs, (step, pack) => Pixel(step, (int)pack.X, pack.Bottom + 8).A > 200 && Pixel(step, (int)pack.X, Math.Min(step.Height - 1, pack.Bottom + tall / 7)).A > 200).All(on => on),
                        walk.Label + "'s pack lies on its back"),
                    (along > .2 && along < .6, walk.Label + "'s pack lies between its tail and its head (" + along.ToString("0.00") + ")"),
                    (clear * 4 >= bare.Count * 3, walk.Label + "'s pack is not where its ears or its tail go (" + clear + " of " + bare.Count + " are clear)"),
                };
            }))
                check(passed, label);

            foreach (var species in new[] { Species.Rabbit, Species.Hamster, Species.Fish, Species.Dog, Species.Cat })
                foreach (var breed in Directory.GetDirectories(Path.Combine(Pets, species.ToString())).OrderBy(name => name, StringComparer.Ordinal))
                    foreach (var stage in new[] { PetStage.Grown, PetStage.Young })
                    {
                        var portrait = Read(Path.Combine(FirstOf(breed), stage + "Awake.bytes"));
                        var road = RoadPet.Still(species, species != Species.Fish ? PostcardPet.Portrait(species, stage, portrait, null)
                            : PostcardPet.InBowl(stage, portrait, Read(Path.Combine(Resources, "BAIby", "Trips", "BowlBack.bytes")),
                                Read(Path.Combine(Resources, "BAIby", "Trips", "BowlFront.bytes"))), sheet);
                        var label = Path.GetFileName(breed) + " " + stage;
                        var pack = PackOn(road.Steps[0]);
                        check(road.Way == (species == Species.Fish ? RoadPet.Going.Rolls : RoadPet.Going.Hops) && road.Steps.Count == 1, label + " goes along in one picture");
                        check(pack.Seen > 60, label + "'s pack shows (" + pack.Seen + ")");
                        // On a walk with the player it has none.
                        if (species != Species.Fish)
                            check(PackOn(RoadPet.Still(species, PostcardPet.Portrait(species, stage, portrait, null), null).Steps[0]).Seen < pack.Seen / 3, label + " goes for a walk without a pack");
                        check(pack.X < road.FootX, label + "'s pack is on its back");
                        check(road.FootX > 0 && road.FootX < road.Steps[0].Width && road.FootY > road.Steps[0].Height * .9 && road.FootY <= road.Steps[0].Height,
                            label + " stands on the ground");
                    }

            // Drawings of different detail end up on pictures of one size.
            Picture body = new Picture(100, 60, PixelRowOrder.TopDown), twice = new Picture(200, 120, PixelRowOrder.BottomUp);
            for (var y = 10; y < 60; y++)
                for (var x = 5; x < 95; x++)
                    body.Dab(x, y, 200, 200, 200, 1);
            twice.Stamp(body, body.All, 0, 0, 0, 0, 2);
            var mixed = RoadPet.Walking(new[] { new RoadPet.Step(body, 50, 60, 1), new RoadPet.Step(twice, 100, 120, 2) }, sheet);
            check(PackOn(mixed.Steps[0]).Top > 4, "a pack higher than the pet is not cut off");
            var bareWalk = RoadPet.Walking(new[] { new RoadPet.Step(body, 50, 60, 1) }, null);
            check(PackOn(bareWalk.Steps[0]).Seen == 0 && bareWalk.Way == RoadPet.Going.Walks, "a walk without a pack");
            check(mixed.Detail == 2 && Math.Abs(PackOn(mixed.Steps[0]).X - PackOn(mixed.Steps[1]).X) < 1 && Math.Abs(PackOn(mixed.Steps[0]).Y - PackOn(mixed.Steps[1]).Y) < 1.5,
                "a plain drawing and a sharp one fit together");
            check(Throws<ArgumentException>(() => RoadPet.Walking(new RoadPet.Step[0], sheet)) &&
                Throws<ArgumentException>(() => RoadPet.Walking(new[] { new RoadPet.Step(new Picture(20, 20, PixelRowOrder.TopDown), 10, 20, 1) }, sheet)),
                "a walk without a pet is refused");
        }

        // The game's own drawing smooths colours apart from alpha. So the see-through pixels beside an edge have to have that
        // edge's colour (`spread` in tools/trips/build.py): black ones show as a thin dark line. Things and presents are painted
        // by Picture, which leaves out what cannot be seen.
        private static void SoftEdges(Action<bool, string> check)
        {
            var drawn = 0;
            foreach (var path in Directory.GetFiles(Path.Combine(Resources, "BAIby", "Trips"), "*.bytes").OrderBy(path => path, StringComparer.Ordinal))
            {
                var name = Path.GetFileNameWithoutExtension(path);
                if (name.EndsWith("Things", StringComparison.Ordinal) || name == "Presents" || File.ReadAllBytes(path)[0] != 0x89)
                    continue;
                drawn++;
                var picture = Read(path);
                var dark = 0;
                for (var y = 0; y < picture.Height; y++)
                    for (var x = 0; x < picture.Width; x++)
                    {
                        var (r, g, b, a) = Pixel(picture, x, y);
                        if (a > 0 || r + g + b > 0)
                            continue;
                        if (x > 0 && Pixel(picture, x - 1, y).A > 24 || x + 1 < picture.Width && Pixel(picture, x + 1, y).A > 24 ||
                            y > 0 && Pixel(picture, x, y - 1).A > 24 || y + 1 < picture.Height && Pixel(picture, x, y + 1).A > 24)
                            dark++;
                    }

                check(dark == 0, $"{name}'s edges keep their colour when the game smooths them ({dark} black pixels beside them)");
            }

            check(drawn >= 10, "the pictures of trips that the game draws itself are there");
        }

        private static string FirstOf(string folder) =>
            Directory.GetDirectories(folder).Where(name => Path.GetFileName(name) != "Wear").OrderBy(name => name, StringComparer.Ordinal).First();

        // Where the backpack is on a picture, by the reds only it has: its middle, its edges and how many pixels of it show.
        private static (double X, double Y, int Top, int Bottom, int Seen) PackOn(Picture picture)
        {
            double x = 0, y = 0;
            int seen = 0, top = picture.Height, bottom = -1;
            for (var row = 0; row < picture.Height; row++)
                for (var column = 0; column < picture.Width; column++)
                {
                    var (r, g, b, a) = Pixel(picture, column, row);
                    if (a < 250 || r < 253 || !(Math.Abs(g - 0x97) < 3 && Math.Abs(b - 0xA3) < 3 || Math.Abs(g - 0x7F) < 3 && Math.Abs(b - 0x8E) < 3))
                        continue;
                    seen++;
                    x += column;
                    y += row;
                    top = Math.Min(top, row);
                    bottom = row;
                }

            return seen == 0 ? (0, 0, 0, 0, 0) : (x / seen, y / seen, top, bottom, seen);
        }
    }
}
