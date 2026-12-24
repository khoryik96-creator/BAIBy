using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BAIby.Character;
using BAIby.Simulation.Pets;

namespace BAIby.Tests.Appearance
{
    // The four answers of a cat that was tapped too often (CatReactions), drawn from the shipped portraits as the game does it.
    internal static class CatReactionChecks
    {
        private static readonly string Resources = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..",
            "unity", "Assets", "Resources"));
        private static readonly Tint Beside = new Tint(67, 36, 28);
        private static readonly CatReaction[] Reactions = (CatReaction[])Enum.GetValues(typeof(CatReaction));
        private static readonly PetStage[] Stages = { PetStage.Young, PetStage.Grown };
        private static readonly CoatState[] Furs = { CoatState.Neat, CoatState.Fluffy, CoatState.Overgrown };

        public static void Run(Action<bool, string> check)
        {
            Painting(check);
            Timing(check);
            var faces = Faces(check);
            Moves(check, faces);
            Worn(check, faces);
            Palettes(check, faces);
        }

        // ---- The canvas ---------------------------------------------------------------------------------------------------

        private static void Painting(Action<bool, string> check)
        {
            var canvas = new PaintCanvas(16, 12);
            var path = new PaintPath();
            var fur = new Tint(200, 120, 40);
            canvas.Clear();
            canvas.Fill(path.Clear().Box(2.5f, 2, 4, 3), fur);
            var pixels = Pixels(canvas);
            check(Pixel(canvas, pixels, 3, 3) == (200, 120, 40, 255) && Near(Pixel(canvas, pixels, 2, 3), (200, 120, 40, 128), 3) &&
                Near(Pixel(canvas, pixels, 6, 4), (200, 120, 40, 128), 3), "a shape covers a pixel as far as it reaches into it");
            check(Pixel(canvas, pixels, 7, 3).A == 0 && Pixel(canvas, pixels, 3, 5).A == 0 && Pixel(canvas, pixels, 3, 1).A == 0,
                "and paints nothing beside itself");
            check(Pixel(canvas, pixels, 12, 9) == (67, 36, 28, 0), "a clear pixel has the colour asked for, so edges are not filtered to black");

            canvas.Clear();
            canvas.Stroke(path.Clear().M(8, 2).L(8, 10), 4, fur);
            pixels = Pixels(canvas);
            check(Enumerable.Range(0, 16).All(x => Pixel(canvas, pixels, x, 6).A == (x >= 6 && x < 10 ? 255 : 0)), "a line is as wide as asked");

            canvas.Clear();
            canvas.Save();
            canvas.Clip(path.Clear().Box(4, 0, 4, 12));
            canvas.Fill(path.Clear().Box(0, 0, 16, 12), fur);
            canvas.Restore();
            canvas.Fill(path.Clear().Box(0, 10, 16, 2), fur);
            pixels = Pixels(canvas);
            check(Pixel(canvas, pixels, 5, 5).A == 255 && Pixel(canvas, pixels, 3, 5).A == 0 && Pixel(canvas, pixels, 8, 5).A == 0 &&
                Pixel(canvas, pixels, 1, 11).A == 255, "a clip holds until it is restored");

            canvas.Clear();
            canvas.Use(0, 0, 16, 0, new Tint(0, 0, 0), new Tint(255, 255, 255));
            canvas.Fill(path.Clear().Box(0, 0, 16, 12));
            pixels = Pixels(canvas);
            check(Enumerable.Range(1, 15).All(x => Pixel(canvas, pixels, x, 4).R > Pixel(canvas, pixels, x - 1, 4).R) &&
                Pixel(canvas, pixels, 0, 4).R < 12 && Pixel(canvas, pixels, 15, 4).R > 243, "a gradient runs from one colour to the other");

            var copy = new PaintCanvas(16, 12);
            copy.Clear();
            copy.Picture(canvas, 0, 0, 16, 12);
            check(Pixels(copy).SequenceEqual(pixels), "a picture laid on at its own size stays as it is");
            copy.Clear();
            copy.Save();
            copy.Clip(path.Clear().Box(4, 3, 6, 5));
            copy.Picture(canvas, 0, 0, 16, 12);
            copy.Restore();
            check(Bounds(copy) == (4, 3, 9, 7), "and only shows inside a clip");

            canvas.Clear();
            canvas.Dye = tint => new Tint(tint.B, tint.G, tint.R, tint.A);
            canvas.Fill(path.Clear().Box(0, 0, 8, 12), fur);
            canvas.Dye = null;
            canvas.Fill(path.Clear().Box(8, 0, 8, 12), fur);
            pixels = Pixels(canvas);
            check(Pixel(canvas, pixels, 2, 2) == (40, 120, 200, 255) && Pixel(canvas, pixels, 12, 2) == (200, 120, 40, 255),
                "a dye turns the colours used while it is set");
        }

        // ---- When things happen -------------------------------------------------------------------------------------------

        private static void Timing(Action<bool, string> check)
        {
            foreach (var reaction in Reactions)
            {
                float length = CatReactions.Length(reaction), whole = CatReactions.Whole(reaction);
                var hits = CatReactions.Hits(reaction);
                check(hits.Count > 0 && hits.Zip(hits.Skip(1), (one, two) => two - one).All(gap => gap > .1f) && hits[0] > .4f &&
                    hits[hits.Count - 1] < length - .4f, reaction + ": its paws land one after the other, with time to draw back and to sit down");
                check(CatReactions.Blend(reaction, 0) == (0, 1, 0), reaction + ": it starts from the portrait");
                var (move, portrait, settle) = CatReactions.Blend(reaction, whole);
                check(move < .001f && portrait > .999f && settle < .001f, reaction + ": and ends in it");
                var covered = true;
                for (var time = 0f; time <= whole; time += .01f)
                {
                    (move, portrait, settle) = CatReactions.Blend(reaction, time);
                    covered &= (1 - move) * (1 - portrait) < .05f;
                    if (time > .2f && time < whole - .2f)
                        covered &= move == 1 && portrait == 0 && settle > .999f;
                }

                check(covered, reaction + ": the two together always hide the room behind the cat, and only the move shows in between");

                // Another one that is asked for while it sits down again follows on it without the portrait in between.
                float calms = CatReactions.Calms(reaction), sits = CatReactions.Sits(reaction);
                check(calms > hits[hits.Count - 1] && sits - calms > .5f, reaction + ": there is time to ask for the next one");
                check(CatReactions.Blend(reaction, sits) == (1, 0, 1) && CatReactions.Blend(reaction, 0, true) == (1, 0, 1) &&
                    CatReactions.Blend(reaction, whole, true) == CatReactions.Blend(reaction, whole),
                    reaction + ": the next one starts while only the move shows, and the last one still ends in the portrait");
            }
        }

        // ---- Where the faces lie ------------------------------------------------------------------------------------------

        private static string Portrait(PetBreed breed, PetCoat coat, CoatState fur, PetStage stage) => Path.Combine(Resources,
            DrawnPetArt.Root + (fur == CoatState.Neat ? DrawnPetArt.PosePath(Species.Cat, breed, coat, stage + "Awake")
                : DrawnPetArt.GroomPath(Species.Cat, breed, coat, fur, stage + "Awake")) + ".bytes");

        private static string Design(PetBreed breed, PetCoat coat) =>
            breed == PetBreed.StreetCat ? StreetCats.MotionId(coat) : breed + "/" + coat;

        private static Dictionary<string, CatReactionFace.Marks> Faces(Action<bool, string> check)
        {
            var faces = CatReactionFaces.Parse(File.ReadAllText(Path.Combine(Resources, CatReactionFaces.Path + ".txt")));
            var drawn = new HashSet<string>();
            foreach (var breed in PetCatalog.Default.AllBreeds.Where(b => b.Species == Species.Cat))
                foreach (var coat in breed.Coats)
                {
                    check(CatReactionLook.For(Design(breed.Breed, coat)) != null,
                        breed.Breed + " " + coat + " has its colours in CatReactionLook, or it only looks cross when it is tapped too often");
                    foreach (var stage in Stages)
                        foreach (var fur in Furs)
                        {
                            if (!File.Exists(Portrait(breed.Breed, coat, fur, stage)))
                                continue;
                            var key = CatReactionFaces.Key(Design(breed.Breed, coat), fur, stage);
                            drawn.Add(key);
                            check(faces.ContainsKey(key), key + " has its line in ReactionFaces.txt, or it only looks cross when it is tapped too often");
                        }
                }

            check(drawn.Count > 200, "the cats' portraits were found (" + drawn.Count + ")");
            var spare = faces.Keys.Where(key => !drawn.Contains(key)).ToArray();
            check(spare.Length == 0, "every line in ReactionFaces.txt belongs to a portrait: " + string.Join(", ", spare));

            check(Throws(() => CatReactionFaces.Parse("Tabby/Brown/Neat/Grown 1 2 3")), "a line with too few numbers is refused");
            check(Throws(() => CatReactionFaces.Parse("Tabby/Brown/Neat/Grown 109 79 65 79 87 90 110 13 0.3 19 16")),
                "and one with its eyes the wrong way round");
            check(CatReactionFaces.Parse(null).Count == 0, "no list, no reactions");
            return faces;
        }

        // ---- The moves ----------------------------------------------------------------------------------------------------

        private static CatReactionRig Cat(Dictionary<string, CatReactionFace.Marks> faces, PetBreed breed, PetCoat coat, CoatState fur,
            PetStage stage, int size, PetAccessory wear = PetAccessory.None, PetCoat? palette = null)
        {
            var file = Portrait(breed, coat, fur, stage);
            var (width, height) = Png.Size(file);
            var pixels = Turned(Png.Read(file, width, height), width, height);
            Func<Tint, Tint> dye = null;
            if (palette != null)
            {
                var colour = PetPalette.FallbackCoat(palette.Value);
                var light = PaletteDye.FurLight(pixels, breed);
                pixels = PaletteDye.Dyed(pixels, width, height, breed, colour, light, null, true);
                dye = tint =>
                {
                    var (r, g, b) = PaletteDye.Dyed(tint.R, tint.G, tint.B, breed, colour, light);
                    return new Tint(r, g, b, tint.A);
                };
            }

            var look = CatReactionLook.For(Design(breed, coat), dye);
            var rig = new CatReactionRig();
            var scale = size / 320f * 1.25f;
            rig.Face.Prepare(look, faces[CatReactionFaces.Key(Design(breed, coat), fur, stage)], stage == PetStage.Young, (int)fur,
                pixels, width, height, scale);
            if (PetTrips.IsPresent(wear))
                rig.Face.Wear(Present(wear, breed, pixels, stage, width, height), width, height, scale);
            else if (wear != PetAccessory.None)
                rig.Face.Wear(Turned(Png.Read(Path.Combine(Resources, DrawnPetArt.Root + DrawnPetArt.WearPath(Species.Cat, breed, wear,
                    stage + "Awake") + ".bytes"), width, height), width, height), width, height, scale);

            rig.Dress(look, stage == PetStage.Young, (int)fur);
            return rig;
        }

        private static void Moves(Action<bool, string> check, Dictionary<string, CatReactionFace.Marks> faces)
        {
            const int size = 160;
            // The breeds one by one, some kittens and then the longest coats.
            var cats = PetCatalog.Default.AllBreeds.Where(b => b.Species == Species.Cat)
                .Select(b => (b.Breed, Coat: b.DefaultCoat, Fur: CoatState.Neat, Stage: PetStage.Grown)).ToList();
            cats.Add((PetBreed.StreetCat, PetCoat.Ginger, CoatState.Neat, PetStage.Young));
            cats.Add((PetBreed.Persian, PetCoat.Cream, CoatState.Neat, PetStage.Young));
            cats.Add((PetBreed.NorwegianForestCat, PetCoat.Silver, CoatState.Fluffy, PetStage.Young));
            cats.Add((PetBreed.MaineCoon, PetCoat.Silver, CoatState.Overgrown, PetStage.Grown));
            cats.Add((PetBreed.Persian, PetCoat.White, CoatState.Overgrown, PetStage.Grown));
            var canvas = new PaintCanvas(size, size);
            foreach (var (breed, coat, fur, stage) in cats)
            {
                var name = breed + " " + coat + " " + fur + " " + stage;
                var rig = Cat(faces, breed, coat, fur, stage, size);
                float margin = size, highest = 0;
                rig.Draw(canvas, Reactions[0], 0);
                var sat = Pixels(canvas);
                int floor = Bounds(canvas).Bottom, lowest = 0;
                var together = 0.0;
                foreach (var reaction in Reactions)
                {
                    var length = CatReactions.Length(reaction);
                    for (var time = 0f; time < length; time += .05f)
                    {
                        rig.Draw(canvas, reaction, time);
                        var (left, top, right, bottom) = Bounds(canvas);
                        margin = Math.Min(margin, Math.Min(Math.Min(left, top), Math.Min(size - 1 - right, size - 1 - bottom)));
                        highest = Math.Max(highest, rig.Air);
                        if (reaction == CatReaction.WiggleDash && time < .95f)
                            lowest = Math.Max(lowest, bottom);
                    }

                    // It sits down again where it got up, and as every other move starts.
                    foreach (var time in new[] { 0, CatReactions.Sits(reaction), length })
                    {
                        rig.Draw(canvas, reaction, time);
                        together = Math.Max(together, Apart(sat, Pixels(canvas)));
                    }

                    var feet = Bounds(canvas).Bottom * CatReactionRig.Square / size;
                    check(Math.Abs(feet - CatReactionRig.FootY) < 14, name + " " + reaction + ": it sits on the floor at the end (" + feet + ")");
                }

                check(margin >= 5, name + ": no move leaves its picture (" + margin + " of " + size + " left)");
                check(together < .5, name + ": every move starts and ends in the same pose (" + together.ToString("0.00") + ")");
                check(highest > 60, name + ": it leaves the ground to pounce (" + highest + ")");
                check(lowest <= floor + 1, name + ": nothing of it goes through the floor while it crouches (" + (lowest - floor) + ")");
            }

            // To the right as to the left, but its own marks stay where they are.
            var calico = Cat(faces, PetBreed.Calico, PetCoat.Tricolor, CoatState.Neat, PetStage.Grown, size);
            calico.Draw(canvas, CatReaction.WiggleDash, 1.18f);
            var travel = calico.Travel;
            calico.Draw(canvas, CatReaction.WiggleDash, 1.18f, true);
            check(Math.Abs(travel) > 20 && Math.Abs(calico.Travel + travel) < .01f, "a dash goes as far to the other side when it is mirrored");
            calico.Draw(canvas, CatReaction.StandingSix, 0, false, 0);
            var one = Pixels(canvas);
            calico.Draw(canvas, CatReaction.StandingSix, 0, true, 0);
            check(Apart(one, Pixels(canvas)) < 4, "a mirrored cat keeps its patches on their own side");
        }

        // A present from a trip, on a cat's portrait.
        private static byte[] Present(PetAccessory present, PetBreed breed, byte[] pixels, PetStage stage, int width, int height)
        {
            string Text(string path) => File.ReadAllText(Path.Combine(Resources, path + ".txt"));
            var key = PetEyes.Key(Species.Cat.ToString(), breed.ToString(), stage + "Awake");
            var file = Path.Combine(Resources, PetPresents.PicturePath + ".bytes");
            var (across, down) = Png.Size(file);
            var pieces = new PictureSheet(new Picture(Png.Read(file, across, down), across, down, PixelRowOrder.TopDown),
                PictureSheet.Parse(Text(PetPresents.PiecesPath)));
            return PetPresents.Draw(present, new Picture(pixels, width, height, PixelRowOrder.BottomUp), pieces,
                PetPresents.ParseNecks(Text(PetPresents.NecksPath))[key], PetEyes.Parse(Text(DrawnPetArt.Root + "Eyes"))[key]).Pixels;
        }

        // What a cat wears shows, and never hangs through the floor when it crouches.
        private static void Worn(Action<bool, string> check, Dictionary<string, CatReactionFace.Marks> faces)
        {
            const int size = 160;
            var canvas = new PaintCanvas(size, size);
            var bare = Cat(faces, PetBreed.Tabby, PetCoat.Ginger, CoatState.Neat, PetStage.Grown, size);
            foreach (var wear in ((PetAccessory[])Enum.GetValues(typeof(PetAccessory))).Where(PetCatalog.Default.Get(Species.Cat).Offers))
            {
                if (wear == PetAccessory.None)
                    continue;
                var dressed = Cat(faces, PetBreed.Tabby, PetCoat.Ginger, CoatState.Neat, PetStage.Grown, size, wear);
                bare.Draw(canvas, CatReaction.StandingSix, 1.6f);
                var without = Pixels(canvas);
                dressed.Draw(canvas, CatReaction.StandingSix, 1.6f);
                var shows = Apart(without, Pixels(canvas)) > .01;
                var below = 0;
                // The landing of the pounce, and the dash, while its feet are on the ground.
                foreach (var (reaction, from, to) in new[] { (CatReaction.HighPounce, 1.2f, 1.8f), (CatReaction.WiggleDash, .2f, 1.9f) })
                    for (var time = from; time < to; time += .05f)
                    {
                        bare.Draw(canvas, reaction, time);
                        if (bare.Air > 1)
                            continue;
                        var floor = Bounds(canvas).Bottom;
                        dressed.Draw(canvas, reaction, time);
                        below = Math.Max(below, Bounds(canvas).Bottom - floor);
                    }

                check(shows && below <= 1, wear + ": it shows, and stays above the floor in every crouch (" + below + ")");
            }
        }

        // A palette's colour goes over the whole cat, its tail and its bib too (their light and shade are painted on in the reactions).
        private static void Palettes(Action<bool, string> check, Dictionary<string, CatReactionFace.Marks> faces)
        {
            const int size = 160;
            var canvas = new PaintCanvas(size, size);
            var colour = PetPalette.FallbackCoat(PetCoat.Sky);
            var plain = new byte[] { 246, 223, 202, 255 };
            var dyed = PaletteDye.Dyed(plain, 1, 1, PetBreed.Persian, colour, .9, null, true);
            check(PaletteDye.Dyed(246, 223, 202, PetBreed.Persian, colour, .9) == (dyed[0], dyed[1], dyed[2]),
                "a single colour is dyed like the pixels of a drawing");
            foreach (var breed in new[] { PetBreed.Persian, PetBreed.MaineCoon })
            {
                PetCatalog.Default.TryGet(breed, out var info);
                var rig = Cat(faces, breed, PaletteDye.Over(breed, info.Coats), CoatState.Neat, PetStage.Grown, size, PetAccessory.None, PetCoat.Sky);
                rig.Draw(canvas, CatReaction.HighPounce, 1.05f);
                int fur = 0, blue = 0;
                foreach (var pixel in Pixels(canvas))
                {
                    int r = (int)(pixel & 255), g = (int)(pixel >> 8 & 255), b = (int)(pixel >> 16 & 255);
                    if (pixel >> 24 < 250 || r + g + b < 330)
                        continue;
                    fur++;
                    if (b > r + 14)
                        blue++;
                }

                check(fur > 1500 && blue > fur * .85, breed + " in sky blue is blue all over (" + blue + " of " + fur + ")");
            }
        }

        // ---- Pictures -----------------------------------------------------------------------------------------------------

        private static uint[] Pixels(PaintCanvas canvas)
        {
            var pixels = new uint[canvas.Width * canvas.Height];
            canvas.Read(pixels, Beside);
            return pixels;
        }

        // Counted from the top left.
        private static (int R, int G, int B, int A) Pixel(PaintCanvas canvas, uint[] pixels, int x, int y)
        {
            var pixel = pixels[(canvas.Height - 1 - y) * canvas.Width + x];
            return ((int)(pixel & 255), (int)(pixel >> 8 & 255), (int)(pixel >> 16 & 255), (int)(pixel >> 24));
        }

        private static bool Near((int R, int G, int B, int A) one, (int R, int G, int B, int A) two, int by) =>
            Math.Abs(one.R - two.R) <= by && Math.Abs(one.G - two.G) <= by && Math.Abs(one.B - two.B) <= by && Math.Abs(one.A - two.A) <= by;

        private static (int Left, int Top, int Right, int Bottom) Bounds(PaintCanvas canvas)
        {
            var pixels = Pixels(canvas);
            int left = canvas.Width, top = canvas.Height, right = -1, bottom = -1;
            for (var y = 0; y < canvas.Height; y++)
                for (var x = 0; x < canvas.Width; x++)
                {
                    if (pixels[(canvas.Height - 1 - y) * canvas.Width + x] >> 24 < 60)
                        continue;
                    left = Math.Min(left, x);
                    right = Math.Max(right, x);
                    top = Math.Min(top, y);
                    bottom = y;
                }

            return (left, top, right, bottom);
        }

        // How far two pictures are apart: the mean difference of a pixel's parts, from 0 to 255.
        private static double Apart(uint[] one, uint[] two)
        {
            long sum = 0;
            for (var i = 0; i < one.Length; i++)
                for (var shift = 0; shift < 32; shift += 8)
                    sum += Math.Abs((int)(one[i] >> shift & 255) - (int)(two[i] >> shift & 255));
            return sum / (4.0 * one.Length);
        }

        // The rows from the bottom, as in Unity.
        private static byte[] Turned(byte[] pixels, int width, int height)
        {
            var turned = new byte[pixels.Length];
            for (var y = 0; y < height; y++)
                Array.Copy(pixels, y * width * 4, turned, (height - 1 - y) * width * 4, width * 4);
            return turned;
        }

        private static bool Throws(Action action)
        {
            try
            {
                action();
                return false;
            }
            catch (FormatException)
            {
                return true;
            }
        }
    }
}
