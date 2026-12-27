using System;
using System.Collections.Generic;
using BAIby.Simulation.Pets;

namespace BAIby.Character
{
    // A palette coat (Drops.PaletteCoats) on a drawn pet: one of the breed's own drawings, dyed, so every breed can wear
    // every palette without art of its own. The fur keeps its shading, markings and pale patches in the palette's colour;
    // the outline, the eyes and whatever is pink (inner ears, nose, blush, tongue) keep theirs. Pixels are RGBA. Pure, and
    // checked by tests/Appearance.
    public static class PaletteDye
    {
        private const int Channels = 4;
        // The share of the fur that is darker than the shade that becomes the palette's own colour.
        private const double Middle = 0.62;
        // How far fur paler than that shade fades to white.
        private const double Fade = 0.62;

        // The coat of a breed that the dye goes over: its palest, which takes a colour best.
        public static PetCoat Over(PetBreed breed, IReadOnlyList<PetCoat> coats)
        {
            if (coats == null || coats.Count == 0)
                throw new ArgumentException("A breed has at least one coat.", nameof(coats));

            switch (breed)
            {
                // The cream sphynx is bare pink skin, which would stay pink.
                case PetBreed.Sphynx: return PetCoat.Gray;
                // The pink of these breeds' palest coat blends into its fur, so it would stay in flecks.
                case PetBreed.Siamese: return PetCoat.Blue;
                case PetBreed.ShihTzu: return PetCoat.LiverAndWhite;
                case PetBreed.FlemishGiant: return PetCoat.Gray;
                case PetBreed.Koi: return PetCoat.Orange;
            }

            var palest = coats[0];
            foreach (var coat in coats)
                if (Paleness(coat) > Paleness(palest))
                    palest = coat;
            return palest;
        }

        // How light a drawing's fur is, from 0 to 1. Measured once for a breed and used for all its poses, so the pet is
        // the same colour asleep and awake.
        public static double FurLight(byte[] pixels, PetBreed breed)
        {
            if (pixels == null || pixels.Length % Channels != 0)
                throw new ArgumentException("The pixels must be RGBA.", nameof(pixels));

            var pinks = PinksOf(breed);
            var shades = new int[256];
            var fur = 0;
            for (var i = 0; i < pixels.Length; i += Channels)
            {
                double r = pixels[i], g = pixels[i + 1], b = pixels[i + 2];
                var luma = Luma(r, g, b);
                if (pixels[i + 3] <= 200 || Line(luma) >= 0.2 || Pink(r, g, b, luma, pinks) >= 0.3)
                    continue;
                shades[(int)(luma * 255)]++;
                fur++;
            }

            var shade = 255;
            for (int k = 0, darker = 0; k < shades.Length && fur > 0; k++)
            {
                darker += shades[k];
                if (darker < fur * Middle)
                    continue;
                shade = k;
                break;
            }

            return Math.Max(0.3, shade / 255.0);
        }

        // The drawing in a palette's colour, as a new picture. eyes: where the pose's eyes are, which keep their colours.
        public static byte[] Dyed(byte[] pixels, int width, int height, PetBreed breed, AppearanceColor colour, double light,
            IReadOnlyList<PetEyes.Box> eyes, bool bottomUp)
        {
            if (pixels == null)
                throw new ArgumentNullException(nameof(pixels));
            if (width <= 0 || height <= 0 || pixels.Length != width * height * Channels)
                throw new ArgumentException("The pixels must be width x height RGBA.", nameof(pixels));

            var pinks = PinksOf(breed);
            var dyed = (byte[])pixels.Clone();
            for (var y = 0; y < height; y++)
            {
                var row = bottomUp ? height - 1 - y : y;
                for (var x = 0; x < width; x++)
                {
                    var i = (y * width + x) * Channels;
                    if (pixels[i + 3] == 0)
                        continue;
                    var keep = 0.0;
                    if (eyes != null)
                        foreach (var eye in eyes)
                            keep = Math.Max(keep, InEye(eye, x, row));
                    Dye(ref dyed[i], ref dyed[i + 1], ref dyed[i + 2], colour, light, pinks, keep);
                }
            }

            return dyed;
        }

        // One colour of a drawing's fur in a palette's colour.
        public static (byte R, byte G, byte B) Dyed(byte r, byte g, byte b, PetBreed breed, AppearanceColor colour, double light)
        {
            Dye(ref r, ref g, ref b, colour, light, PinksOf(breed), 0);
            return (r, g, b);
        }

        // A face painted on a drawing (PetEyes.PaintFaces, which reads the drawing's own fur and lines), brought into the
        // colour the drawing was dyed: its lids and lines are dyed like the fur and lines round them, and the rest becomes
        // the dyed drawing. inEyes: the face only adds to the open eyes (a sparkle), so it keeps its colours.
        public static void DyeFace(byte[] face, byte[] drawing, byte[] dyed, PetBreed breed, AppearanceColor colour, double light,
            bool inEyes)
        {
            if (face == null || drawing == null || dyed == null)
                throw new ArgumentNullException(face == null ? nameof(face) : drawing == null ? nameof(drawing) : nameof(dyed));
            if (face.Length != drawing.Length || face.Length != dyed.Length)
                throw new ArgumentException("A face is its drawing's size.", nameof(face));

            var pinks = PinksOf(breed);
            for (var i = 0; i < face.Length; i += Channels)
            {
                if (face[i] == drawing[i] && face[i + 1] == drawing[i + 1] && face[i + 2] == drawing[i + 2] &&
                    face[i + 3] == drawing[i + 3])
                {
                    for (var channel = 0; channel < Channels; channel++)
                        face[i + channel] = dyed[i + channel];
                }
                else if (!inEyes)
                    Dye(ref face[i], ref face[i + 1], ref face[i + 2], colour, light, pinks, 0);
            }
        }

        // One pixel in the palette's colour. keep: how much of its own colour it keeps whatever it is, from 0 to 1.
        internal static void Dye(ref byte red, ref byte green, ref byte blue, AppearanceColor colour, double light, in Pinks pinks,
            double keep)
        {
            double r = red, g = green, b = blue;
            var luma = Luma(r, g, b);
            keep = Math.Max(keep, Math.Max(Line(luma), Pink(r, g, b, luma, pinks)));
            if (keep >= 1)
                return;
            var shade = Math.Min(luma / light, 1);
            var pale = Math.Min(Math.Max(0, luma - light) / Math.Max(1 - light, 0.06), 1) * Fade;
            // A darker yellow is olive green, so a gold's shadows and markings lean to orange, as metal's do.
            var warm = Math.Min(Math.Max(0, colour.R - colour.B - 150) / 50.0, 1) * (1 - shade);
            red = Mix(r, colour.R, shade * (1 + 0.6 * warm), pale, keep);
            green = Mix(g, colour.G, shade * (1 + 0.08 * warm), pale, keep);
            blue = Mix(b, colour.B, shade, pale, keep);
        }

        private static byte Mix(double drawn, double colour, double shade, double pale, double keep)
        {
            var fur = colour * shade;
            fur += (255 - fur) * pale;
            return (byte)Math.Round(fur + (drawn - fur) * keep);
        }

        // A patched or pointed coat counts as darker than its palest fur.
        private static double Paleness(PetCoat coat)
        {
            var colour = PetPalette.FallbackCoat(coat);
            return Luma(colour.R, colour.G, colour.B) - (coat == PetCoat.Tricolor || coat == PetCoat.Seal ? 0.5 : 0);
        }

        private static double Luma(double r, double g, double b) => (r * 0.299 + g * 0.587 + b * 0.114) / 255;

        // 1 for the drawing's dark lines, down to 0 for fur.
        private static double Line(double luma) => 1 - Step(0.20, 0.34, luma);

        // Which reds of a breed count as pink: from how strong a red, up to how strong, how far it may lean to orange, from where
        // it is ginger fur, and from how light.
        internal readonly struct Pinks
        {
            public Pinks(double from, double to, double orange, double ginger, double light)
            {
                From = from;
                To = to;
                Orange = orange;
                Ginger = ginger;
                Light = light;
            }

            public double From { get; }
            public double To { get; }
            public double Orange { get; }
            public double Ginger { get; }
            public double Light { get; }
        }

        // The siamese's ears are a duller pink than any other's. The tan fur of the beagle and the dachshund is as strong
        // a red as their tongues and only more orange, so that alone tells them apart.
        internal static Pinks PinksOf(PetBreed breed) =>
            breed == PetBreed.Siamese ? new Pinks(0.10, 0.52, 0.40, 0.56, 0.40)
            : breed == PetBreed.Beagle || breed == PetBreed.Dachshund ? new Pinks(0.20, 0.72, 0.24, 0.32, 0.24)
            : new Pinks(0.20, 0.52, 0.40, 0.56, 0.40);

        // 1 for the pink parts: a red that leans neither to orange, like ginger fur, nor to a strong red, like a koi's
        // patches.
        private static double Pink(double r, double g, double b, double luma, in Pinks pinks)
        {
            if (r <= g)
                return 0;
            var strength = (r - g) / r;
            var orange = (g - b) / (r - g);
            return Step(pinks.From, pinks.From + 0.10, strength) * (1 - Step(pinks.To, pinks.To + 0.08, strength)) *
                (1 - Step(pinks.Orange, pinks.Ginger, orange)) * Step(pinks.Light, pinks.Light + 0.16, luma);
        }

        // 1 inside the eye, down to 0 just past its edge.
        private static double InEye(PetEyes.Box eye, int x, int y)
        {
            var across = (x - (eye.Left + eye.Right) / 2.0) / ((eye.Right - eye.Left + 1) / 2.0);
            var down = (y - (eye.Top + eye.Bottom) / 2.0) / ((eye.Bottom - eye.Top + 1) / 2.0);
            return 1 - Step(1.0, 1.12, Math.Sqrt(across * across + down * down));
        }

        internal static double Step(double from, double to, double x)
        {
            var t = Math.Min(Math.Max((x - from) / (to - from), 0), 1);
            return t * t * (3 - 2 * t);
        }
    }
}
