using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using BAIby.Character;
using BAIby.Simulation;
using BAIby.Simulation.Pets;

namespace BAIby.Tests.Appearance
{
    // Palette coats in side view (SideDye): every cat and dog that can wear one has walking drawings of the coat the dye goes
    // over, and they take the colour of the portrait while the lines stay as drawn.
    internal static class SideDyeChecks
    {
        private const int Cell = 340, CellHeight = 240;
        private static readonly string Repository =
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));
        private static readonly string Shipped = Path.Combine(Repository, "unity", "Assets", "Resources", "BAIby");
        // The breeds whose palest coat is a strong colour itself: SideDye doesn't look for their eyes.
        private static readonly PetBreed[] StrongFur =
            { PetBreed.Beagle, PetBreed.Corgi, PetBreed.Dachshund, PetBreed.Pekingese, PetBreed.ShihTzu };

        // Of these, the ones whose fur itself could be taken for pink.
        private static readonly PetBreed[] RedFur = { PetBreed.Beagle, PetBreed.Dachshund };

        public static void Run(Action<bool, string> check)
        {
            var breeds = PetCatalog.Default.AllBreeds
                .Where(b => (b.Species == Species.Cat || b.Species == Species.Dog) && b.Breed != PetBreed.StreetCat).ToList();
            check(breeds.Count >= 28, "cats and dogs can wear a palette (" + breeds.Count + ")");
            using var cats = JsonDocument.Parse(File.ReadAllText(Path.Combine(Shipped, "CatMotion", "catalog.json")));
            using var dogs = JsonDocument.Parse(File.ReadAllText(Path.Combine(Shipped, "DogMotion", "catalog.json")));
            PetArtChecks.SideBySide(breeds, check, (breed, said) =>
            {
                Dyes(breed, (breed.Species == Species.Dog ? dogs : cats).RootElement.GetProperty("entries"), said);
                return true;
            });

            check(Throws(() => new SideDye(PetBreed.Tabby, PetCoat.Silver, .8)), "a coat that is drawn is no dye");
            check(Throws(() => new SideDye(PetBreed.Tabby, PetCoat.Mint, 0)), "fur without any light can't be dyed");
            check(Throws(() => new SideDye(PetBreed.Tabby, PetCoat.Mint, .8).Colour(new byte[3])), "a drawing to dye is RGBA");
        }

        private static void Dyes(BreedDefinition breed, JsonElement entries, Action<bool, string> check)
        {
            var dog = breed.Species == Species.Dog;
            var over = PaletteDye.Over(breed.Breed, breed.Coats);
            var id = breed.Breed + "/" + over;
            foreach (var stage in new[] { "Young", "Grown" })
            {
                var file = entries.EnumerateArray().Where(e => e.GetProperty("id").GetString() == id && e.GetProperty("stage").GetString() == stage &&
                    e.GetProperty("fur").GetString() == "Neat").Select(e => e.GetProperty("file").GetString()).FirstOrDefault();
                var sheet = file == null ? null : Path.Combine(Repository, "art", dog ? "dog-motion" : "cat-motion", file);
                check(sheet != null && File.Exists(sheet), id + " (" + stage + "), which palettes are dyed over, has a side view");
                if (sheet == null || !File.Exists(sheet))
                    continue;

                var front = Path.Combine(Shipped, "PetArt", breed.Species.ToString(), breed.Breed.ToString(), over.ToString(), "YoungAwake.bytes");
                var (width, height) = Png.Size(front);
                var portrait = Png.Read(front, width, height);
                var light = PaletteDye.FurLight(portrait, breed.Breed);
                // Their tan fur, nearly the red of their tongues, is dyed from the front too.
                if (RedFur.Contains(breed.Breed))
                {
                    var mint = PetPalette.FallbackCoat(PetCoat.Mint);
                    var (missed, all) = Missed(portrait, PaletteDye.Dyed(portrait, width, height, breed.Breed, mint, light, null, false),
                        mint, light, false, false);
                    check(all > 200 && missed < all * .02, id + " is mint all over from the front (" + missed + " of " + all + ")");
                }

                (width, height) = Png.Size(sheet);
                var stand = Stand(Png.Read(sheet, width, height), width, dog ? 4 : 6, dog ? 4 : 32);
                foreach (var palette in Drops.PaletteCoats.Append(PetCoat.Shiny))
                    DyesWell(id + " (" + stage + ") in " + palette, stand, new SideDye(breed.Breed, palette, light), light,
                        !StrongFur.Contains(breed.Breed), !RedFur.Contains(breed.Breed), check);
            }
        }

        private static void DyesWell(string name, byte[] drawn, SideDye dye, double light, bool keepsEyes, bool hasPink,
            Action<bool, string> check)
        {
            var dyed = (byte[])drawn.Clone();
            dye.Colour(dyed);
            var again = (byte[])drawn.Clone();
            dye.Colour(again);
            check(again.SequenceEqual(dyed), name + " is dyed the same every time");

            var colour = PetPalette.FallbackCoat(dye.Palette);
            int shape = 0, lines = 0, eyes = 0, tongue = 0, pale = 0;
            for (var i = 0; i < drawn.Length; i += 4)
            {
                shape += dyed[i + 3] == drawn[i + 3] ? 0 : 1;
                if (drawn[i + 3] < 200)
                    continue;
                int r = drawn[i], g = drawn[i + 1], b = drawn[i + 2];
                var luma = (.299 * r + .587 * g + .114 * b) / 255;
                var same = dyed[i] == r && dyed[i + 1] == g && dyed[i + 2] == b;
                if (luma < .19)
                    lines += same ? 0 : 1;
                else if (keepsEyes && Strong(r, g, b))
                    eyes += same ? 0 : 1;
                else if (!hasPink && luma > .45 && r - g > r * .35 && r - g < r * .7 && g - b < (r - g) * .2)
                {
                    tongue++;
                    pale += same ? 0 : 1;
                }
            }

            var (left, fur) = Missed(drawn, dyed, colour, light, keepsEyes, hasPink);
            check(shape == 0 && lines == 0, name + " keeps its shape and its lines (" + shape + ", " + lines + ")");
            check(eyes == 0, name + " keeps the colour of its eyes (" + eyes + ")");
            check(hasPink || tongue > 10 && pale == 0, name + " keeps its tongue pink (" + pale + " of " + tongue + ")");
            check(fur > 200 && left < fur * .1, name + " is that colour all over (" + left + " of " + fur + ")");
        }

        // How much of a drawing's fur is far from the dye's own shade of what was drawn: the patches it missed. Paler fur than
        // the coat's own fades to white, the eyes keep their colour, and ears, nose, blush and tongue stay pink: none of these
        // count.
        private static (int Missed, int Fur) Missed(byte[] drawn, byte[] dyed, AppearanceColor colour, double light, bool keepsEyes,
            bool hasPink)
        {
            int missed = 0, fur = 0;
            for (var i = 0; i < drawn.Length; i += 4)
            {
                int r = drawn[i], g = drawn[i + 1], b = drawn[i + 2];
                var luma = (.299 * r + .587 * g + .114 * b) / 255;
                if (drawn[i + 3] < 200 || luma <= .45 || luma >= light + .02 || keepsEyes && Strong(r, g, b) ||
                    hasPink && PetArtChecks.Pink(drawn, i))
                    continue;
                fur++;
                var shade = Math.Min(luma / light, 1);
                var off = Math.Abs(dyed[i] - dyed[i + 1] - (colour.R - colour.G) * shade) +
                    Math.Abs(dyed[i + 1] - dyed[i + 2] - (colour.G - colour.B) * shade);
                missed += off > 60 ? 1 : 0;
            }

            return (missed, fur);
        }

        // A colour as strong as the eyes'.
        private static bool Strong(int r, int g, int b)
        {
            int most = Math.Max(r, Math.Max(g, b)), least = Math.Min(r, Math.Min(g, b));
            return most > 110 && most - least > most * .61;
        }

        // The drawing of the pet standing, cut out of its sheet.
        private static byte[] Stand(byte[] sheet, int width, int columns, int frame)
        {
            var cell = new byte[Cell * CellHeight * 4];
            for (var y = 0; y < CellHeight; y++)
                Array.Copy(sheet, ((frame / columns * CellHeight + y) * width + frame % columns * Cell) * 4, cell, y * Cell * 4, Cell * 4);
            return cell;
        }

        private static bool Throws(Action action)
        {
            try
            {
                action();
                return false;
            }
            catch (ArgumentException)
            {
                return true;
            }
        }
    }
}
