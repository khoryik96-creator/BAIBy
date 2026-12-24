using System.Collections.Generic;
using BAIby.Simulation.Pets;
using UnityEngine;

namespace BAIby.Character
{
    // The art of pet trips as pictures to paint with (Picture), from the PNG and JPEG files tools/trips/build.py packs into
    // Resources/BAIby/Trips: the loose pieces of the presents here, and the postcards' places and the things in them.
    internal static class TripArt
    {
        private static PictureSheet presents;
        private static Dictionary<string, PetPresents.Neck> necks;

        // The pieces the presents are put together from. Kept: they are small.
        public static PictureSheet Presents => presents ??
            (presents = new PictureSheet(Read(PetPresents.PicturePath), PictureSheet.Parse(ReadText(PetPresents.PiecesPath))));

        // The line round a drawn pet's neck, or null when it is not known.
        public static PetPresents.Neck NeckOf(Species species, PetBreed breed, PetCoat coat, string pose)
        {
            if (necks == null)
                necks = PetPresents.ParseNecks(ReadText(PetPresents.NecksPath));
            return necks.TryGetValue(PetEyes.Key(species.ToString(), breed + "/" + coat, pose), out var neck) ||
                necks.TryGetValue(PetEyes.Key(species.ToString(), breed.ToString(), pose), out neck) ? neck : null;
        }

        // A packed picture's pixels.
        public static Picture Read(string path)
        {
            var asset = Load(path);
            try
            {
                return Read(asset.bytes, path);
            }
            finally
            {
                Resources.UnloadAsset(asset);
            }
        }

        // The pixels of a PNG or JPEG file.
        public static Picture Read(byte[] file, string name)
        {
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false) { name = name };
            try
            {
                if (!ImageConversion.LoadImage(texture, file, false))
                    throw new System.InvalidOperationException(name + " is not a readable picture.");
                return new Picture(NurseryVisuals.ReadRgba(texture, texture.width * texture.height), texture.width, texture.height,
                    PixelRowOrder.BottomUp);
            }
            finally
            {
                // Runtime textures are not assets, so they can be freed at once.
                Object.DestroyImmediate(texture);
            }
        }

        public static string ReadText(string path)
        {
            var asset = Load(path);
            var text = asset.text;
            Resources.UnloadAsset(asset);
            return text;
        }

        private static TextAsset Load(string path)
        {
            var asset = Resources.Load<TextAsset>(path);
            return asset != null ? asset : throw new System.InvalidOperationException("Missing Resources/" + path + ".");
        }
    }
}
