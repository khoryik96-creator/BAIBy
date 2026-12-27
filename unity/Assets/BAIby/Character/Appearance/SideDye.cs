using System;
using BAIby.Simulation;
using BAIby.Simulation.Pets;

namespace BAIby.Character
{
    // A palette coat (PaletteDye) on a cat's or a dog's walking drawings, which are those of the coat the dye goes over: about
    // a hundred pictures of a pet that moves, so a colour already mixed is remembered. Pure, and checked by tests/Appearance.
    //
    // Nobody measured where the eyes are on these drawings. They are the only strong colour on the pale coats that a palette
    // goes over, so strong colours stay as drawn; not on the breeds whose palest coat is a strong orange or brown itself,
    // whose eyes are dark enough to take the dye unnoticed.
    public sealed class SideDye
    {
        // Colours remembered: a power of two.
        private const int Mixed = 1 << 13;

        private readonly AppearanceColor colour;
        private readonly double light;
        private readonly double blush;
        private readonly double orange;
        private readonly bool strongFur;
        private readonly int[] known = new int[Mixed];
        private readonly (byte R, byte G, byte B)[] mixed = new (byte R, byte G, byte B)[Mixed];

        // light: PaletteDye.FurLight of the breed's front drawing, so the pet is the same colour whichever way it turns.
        public SideDye(PetBreed breed, PetCoat palette, double light)
        {
            if (!Drops.IsPaletteCoat(palette))
                throw new ArgumentException(palette + " is not a palette.", nameof(palette));
            if (!(light > 0 && light <= 1))
                throw new ArgumentOutOfRangeException(nameof(light));
            Palette = palette;
            colour = PetPalette.FallbackCoat(palette);
            this.light = light;
            blush = PaletteDye.PinkFrom(breed);
            strongFur = HasStrongFur(breed);
            // The fur of these two is as red as a blush, only more orange.
            orange = breed == PetBreed.Dachshund || breed == PetBreed.Beagle ? 0.16 : 0.40;
        }

        public PetCoat Palette { get; }

        public (byte R, byte G, byte B) Of(byte r, byte g, byte b)
        {
            // (never 0, which is a place not used yet)
            var name = r << 16 | g << 8 | b | 1 << 24;
            var at = (r * 31 + g) * 31 + b & Mixed - 1;
            if (known[at] == name)
                return mixed[at];
            var eye = strongFur ? 0 : InEye(r, g, b);
            PaletteDye.Dye(ref r, ref g, ref b, colour, light, blush, eye, orange);
            known[at] = name;
            return mixed[at] = (r, g, b);
        }

        // Dyes a drawing's pixels, RGBA in rows of any order.
        public void Colour(byte[] pixels)
        {
            if (pixels == null || pixels.Length % 4 != 0)
                throw new ArgumentException("The pixels must be RGBA.", nameof(pixels));
            for (var i = 0; i < pixels.Length; i += 4)
                if (pixels[i + 3] > 0)
                    (pixels[i], pixels[i + 1], pixels[i + 2]) = Of(pixels[i], pixels[i + 1], pixels[i + 2]);
        }

        private static bool HasStrongFur(PetBreed breed) =>
            breed == PetBreed.Beagle || breed == PetBreed.Corgi || breed == PetBreed.Dachshund || breed == PetBreed.Pekingese ||
            breed == PetBreed.ShihTzu;

        // 1 for a strong colour, down to 0 for a pale or a dark one.
        private static double InEye(byte r, byte g, byte b)
        {
            int most = Math.Max(r, Math.Max(g, b)), least = Math.Min(r, Math.Min(g, b));
            return most == 0 ? 0 : PaletteDye.Step(0.46, 0.60, (most - least) / (double)most) * PaletteDye.Step(80, 110, most);
        }
    }
}
