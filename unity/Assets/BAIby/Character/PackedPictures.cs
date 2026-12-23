using System.Collections.Generic;
using BAIby.Simulation;
using UnityEngine;

namespace BAIby.Character
{
    // Pictures the art ships as PNG or JPEG data (Resources/BAIby/{path}.bytes), decoded when one is first shown and kept:
    // the rooms, the trips' scenes and postcards, a helper machine, a hat. Imported as textures the eight rooms alone would
    // take 6 MB each in the app.
    public static class PackedPictures
    {
        private static readonly Dictionary<string, Sprite> Decoded = new Dictionary<string, Sprite>();

        // Null, with a warning, when the picture is missing or cannot be read.
        public static Sprite Load(string path)
        {
            if (Decoded.TryGetValue(path, out var sprite) && sprite != null)
                return sprite;

            sprite = null;
            var asset = Resources.Load<TextAsset>("BAIby/" + path);
            if (asset != null)
            {
                var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false) { name = path };
                if (ImageConversion.LoadImage(texture, asset.bytes, true))
                {
                    texture.filterMode = FilterMode.Bilinear;
                    texture.wrapMode = TextureWrapMode.Clamp;
                    sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100, 0,
                        SpriteMeshType.FullRect);
                    sprite.name = path;
                }
                else
                {
                    Object.Destroy(texture);
                }

                Resources.UnloadAsset(asset);
            }

            if (sprite == null)
                Debug.LogWarning($"Missing packed picture {path}.");
            Decoded[path] = sprite;
            return sprite;
        }

        // Lets a large picture go again when no screen shows it; the next Load decodes it anew.
        public static void Release(string path)
        {
            if (!Decoded.TryGetValue(path, out var sprite))
                return;
            Decoded.Remove(path);
            if (sprite == null)
                return;
            Object.Destroy(sprite.texture);
            Object.Destroy(sprite);
        }

        // A room's illustration, for a theme the household may show (CosmeticCatalog.Displayed).
        public static Sprite Room(NurseryTheme theme) => Load("Nursery/" + NurseryVisuals.RoomArtName(theme));
    }
}
