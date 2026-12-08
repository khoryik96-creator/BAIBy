using System;
using BAIby.Simulation.Pets;

namespace BAIby.Character
{
    // Hand-drawn pet art (docs/pet-art-spec.md): every breed and coat as four transparent poses on the species' canvases,
    // and each breed's removable wear (collar, bow, bandana) as one flat-colour layer per pose on the same canvas.
    // Resources/BAIby/PetArt/{Species}/{Breed}/{Coat}/{Pose}.bytes and .../{Breed}/Wear/{Accessory}/{Pose}.bytes, PNG.
    // A coat without drawings keeps the composed art (PetComposer). Groomable coats also have Fluffy and Overgrown
    // drawings of every pose (.../{Coat}/{Fur}/{Pose}.bytes); without them the fur grows procedurally (CoatFringe).
    public static class DrawnPetArt
    {
        public const string Root = "BAIby/PetArt/";

        public static string PosePath(Species species, PetBreed breed, PetCoat coat, string pose) =>
            species + "/" + breed + "/" + coat + "/" + pose;

        // The same pose drawn with its eyes closed, where there is one (PetEyes takes the lids from it): .../{Pose}Closed.
        public static string ClosedPath(Species species, PetBreed breed, PetCoat coat, string pose) =>
            FacePath(species, breed, coat, pose, "Closed");

        // The pose's eyes drawn for a feeling, where there are (clear away from the eyes): .../{Pose}{Face}, e.g. YoungAwakeAngry.
        public static string FacePath(Species species, PetBreed breed, PetCoat coat, string pose, string face) =>
            PosePath(species, breed, coat, pose) + face;

        // A grown-out coat (Fluffy or Overgrown) drawn as its own full pose on the same canvas: .../{Coat}/{Fur}/{Pose}.
        public static string GroomPath(Species species, PetBreed breed, PetCoat coat, CoatState fur, string pose) =>
            species + "/" + breed + "/" + coat + "/" + fur + "/" + pose;

        public static string WearPath(Species species, PetBreed breed, PetAccessory accessory, string pose) =>
            species + "/" + breed + "/Wear/" + accessory + "/" + pose;

        // Lays a wear layer over a pose (both RGBA, same size and row order) in the accent colour: the layer's shape and
        // soft edges are kept, its flat colour becomes the player's choice.
        public static void Wear(byte[] pose, byte[] wear, AppearanceColor accent)
        {
            if (pose == null)
                throw new ArgumentNullException(nameof(pose));
            if (wear == null)
                throw new ArgumentNullException(nameof(wear));
            if (pose.Length != wear.Length || pose.Length % 4 != 0)
                throw new ArgumentException("A wear layer must match its pose.", nameof(wear));

            var r = (byte)Math.Round(accent.R);
            var g = (byte)Math.Round(accent.G);
            var b = (byte)Math.Round(accent.B);
            for (var i = 0; i < pose.Length; i += 4)
            {
                var a = wear[i + 3];
                if (a == 0)
                    continue;
                // Source over: the wear on top, its alpha over the pose's.
                var top = a / 255.0;
                var under = pose[i + 3] / 255.0;
                var outA = top + under * (1 - top);
                pose[i] = (byte)Math.Round((r * top + pose[i] * under * (1 - top)) / outA);
                pose[i + 1] = (byte)Math.Round((g * top + pose[i + 1] * under * (1 - top)) / outA);
                pose[i + 2] = (byte)Math.Round((b * top + pose[i + 2] * under * (1 - top)) / outA);
                pose[i + 3] = (byte)Math.Round(outA * 255);
            }
        }
    }
}
