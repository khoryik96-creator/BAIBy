using System.Collections.Generic;
using UnityEngine;

namespace BAIby.Character
{
    // The bubble beside a little one who isn't well: a cream disc with the ink outline every sticker has, and a picture of what
    // is the matter. A drop under the weather, a thermometer when sick, the medicine bottle while recovering. The baby's and
    // the pet's are the same.
    public sealed class HealthBubble
    {
        // World units.
        private const float Size = .62f;
        private const float Outline = .032f;
        private const float PictureSize = .43f;
        private const int Pixels = 160;
        private static readonly Color Ink = new Color32(74, 47, 34, 255);
        private static readonly Color Cream = new Color32(255, 251, 243, 255);

        private readonly SpriteRenderer ground;
        private readonly SpriteRenderer drop;
        private readonly SpriteRenderer thermometer;
        private readonly SpriteRenderer medicine;

        public Transform Root { get; }

        // Whose it is ("Baby", "Pet") names its parts. What it makes joins `assets`, for its owner to destroy.
        public HealthBubble(string whose, Transform parent, int order, List<Object> assets)
        {
            Root = new GameObject(whose + " health bubble").transform;
            Root.SetParent(parent, false);
            ground = Layer(whose + " health ground", Disc(assets), order, Size);
            drop = Layer(whose + " health drop", Resources.Load<Sprite>("BAIby/Pets/Stickers/TearDrop"), order + 1, PictureSize);
            thermometer = Layer(whose + " health thermometer", Resources.Load<Sprite>("BAIby/UI/Stickers/Thermometer"), order + 1,
                PictureSize);
            medicine = Layer(whose + " health medicine", Resources.Load<Sprite>("BAIby/UI/Stickers/Medicine"), order + 1, PictureSize);
            Show(0, 0, 0);
        }

        // How much of each shows, from 0 to 1: one picture fades into the next while the disc stays.
        public void Show(float unwell, float sick, float recovering)
        {
            Fade(ground, Mathf.Clamp01(unwell + sick + recovering));
            Fade(drop, unwell);
            Fade(thermometer, sick);
            Fade(medicine, recovering);
        }

        // How far its middle has to stay from the room's edge.
        public static float Reach => Size / 2 + .06f;

        private static void Fade(SpriteRenderer layer, float opacity)
        {
            layer.enabled = opacity > 0;
            layer.color = new Color(1, 1, 1, opacity);
        }

        private SpriteRenderer Layer(string name, Sprite sprite, int order, float size)
        {
            var layer = new GameObject(name).AddComponent<SpriteRenderer>();
            layer.transform.SetParent(Root, false);
            layer.sprite = sprite;
            layer.sortingOrder = order;
            if (sprite != null)
                layer.transform.localScale = Vector3.one * (size / Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y));
            return layer;
        }

        private static Sprite Disc(List<Object> assets)
        {
            var texture = new Texture2D(Pixels, Pixels, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[Pixels * Pixels];
            const float radius = Pixels / 2f - 1;
            const float inner = radius - Outline / Size * Pixels;
            for (var y = 0; y < Pixels; y++)
            {
                for (var x = 0; x < Pixels; x++)
                {
                    var across = x + .5f - Pixels / 2f;
                    var up = y + .5f - Pixels / 2f;
                    var distance = Mathf.Sqrt(across * across + up * up);
                    var color = Color.Lerp(Cream, Ink, Mathf.Clamp01(distance - inner + .5f));
                    color.a = Mathf.Clamp01(radius - distance + .5f);
                    pixels[y * Pixels + x] = color;
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            var sprite = NurseryVisuals.SpriteFrom(texture, 100);
            assets.Add(sprite);
            assets.Add(texture);
            return sprite;
        }
    }
}
