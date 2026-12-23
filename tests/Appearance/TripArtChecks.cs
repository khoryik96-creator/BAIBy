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
            var moving = PostcardPet.InMotion(cell, cell.All);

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

            check(jobs.Count(job => job.Plan.Scene == "MountainNight") >= 3 && jobs.Count(job => job.Plan.Asleep) == 2, "the northern lights come at night, and one pet naps");
            foreach (var (passed, label) in jobs.AsParallel().AsOrdered().SelectMany(job =>
            {
                var painted = new PostcardPainting(job.Plan, white, job.Things, job.Pet, true).Finish();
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
            Picture large = new PostcardPainting(park, white, castle, big, false).Finish(), little = new PostcardPainting(park, white, castle, big, true).Finish();
            var away = large.Shrunk(4).Pixels.Zip(little.Pixels, (a, b) => Math.Abs(a - b)).Average();
            check(large.Width == 1200 && away < 1.5, "a small postcard is the big one, smaller (" + away.ToString("0.00") + ")");
            check(Throws<ArgumentException>(() => new PostcardPainting(park, new Picture(10, 10, PixelRowOrder.TopDown), castle, big, true)), "a scene has its size");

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
            var swim = new PostcardPainting(park, white, castle, bowl, true).Finish();
            check(Enumerable.Range(0, swim.Pixels.Length / 4).Count(i => swim.Pixels[i * 4] > 200 && swim.Pixels[i * 4 + 1] < 90 && swim.Pixels[i * 4 + 2] > 200) > 150,
                "a fish is seen in its bowl");
            check(PostcardPet.Portrait(Species.Cat, PetStage.Grown, new Picture(20, 20, PixelRowOrder.TopDown), null) == null, "an empty drawing is no pet");
            foreach (var bad in new[] { "[Nowhere]", "[Park]\nFarm First dog: shade 1 2 3 4", "[Park]\nPark Third dog: shade 1 2 3 4", "[Park]\nPark First dog: shade 1 2", "[Park]\nPark First dog: glow 1 2 3 red" })
                check(Throws<FormatException>(() => PostcardPlans.Parse(bad)), "a broken postcard is refused: " + bad.Replace('\n', ' '));
        }
    }
}
