using System.Collections.Generic;
using UnityEngine;

namespace BAIby.Character
{
    // The dream home's gifts in the pet's room (docs/ui-and-progression-plan.md, long-term goals): one prop for each
    // area the household has built, in every pet's room. Along the back wall from the left, a flower pot (garden), a
    // climbing tree (treehouse) and a toy chest (playroom); on the right a treat jar (kitchen) and a night lamp
    // (bedroom), standing where the wall meets the floor; and a paddling pool (pool) on the floor at the front left. Behind the pet, and behind a cage or pen;
    // a fish's tank has none. Art from tools/pets/helpers.py.
    public sealed class HomeProps
    {
        private const string Art = "BAIby/Pets/Helpers/";
        private const float PixelsPerUnit = 100;

        // In building order (HomeArea): its art, its place (a fraction of the visible width across, world units above
        // the floor line), its width as a share of the visible width, and its sorting order on an open floor.
        private static readonly (string Name, float X, float Y, float Share, int Order)[] Props =
        {
            ("Plant", -.44f, .7f, .1f, -8),
            ("ToyChest", -.12f, .72f, .14f, -9),
            ("TreatJar", .34f, .85f, .06f, -9),
            ("Lamp", .45f, .75f, .1f, -8),
            ("Pool", -.27f, -.42f, .24f, 2),
            ("CatTree", -.3f, .62f, .15f, -7),
        };

        private readonly List<Object> assets;
        private readonly Transform[] holders = new Transform[Props.Length];
        private readonly SpriteRenderer[] arts = new SpriteRenderer[Props.Length];
        private int built;
        private bool loaded, failed;

        public HomeProps(Transform parent, List<Object> assets)
        {
            this.assets = assets;
            for (var i = 0; i < Props.Length; i++)
            {
                holders[i] = new GameObject("Home prop " + Props[i].Name).transform;
                holders[i].SetParent(parent, false);
                holders[i].gameObject.SetActive(false);
                arts[i] = new GameObject(Props[i].Name).AddComponent<SpriteRenderer>();
                arts[i].transform.SetParent(holders[i], false);
            }
        }

        // How many areas are built (the first `built` props show).
        public void Set(int built)
        {
            this.built = Mathf.Clamp(built, 0, Props.Length);
            if (this.built > 0 && !loaded && !failed)
                Load();
        }

        // Called every frame with the room's measures.
        public void Place(float visibleWidth, float floorY, bool caged, bool swims)
        {
            for (var i = 0; i < Props.Length; i++)
            {
                var shown = i < built && loaded && !swims;
                if (holders[i].gameObject.activeSelf != shown)
                    holders[i].gameObject.SetActive(shown);
                if (!shown)
                    continue;
                var prop = Props[i];
                var width = arts[i].sprite.rect.width;
                var size = visibleWidth * prop.Share / (width / PixelsPerUnit);
                holders[i].localPosition = new Vector3(visibleWidth * prop.X, floorY + prop.Y, 0);
                holders[i].localScale = new Vector3(size, size, 1);
                // Behind a pen's back wall, so the pen and the pet stay clear.
                arts[i].sortingOrder = caged ? -7 : prop.Order;
            }
        }

        private void Load()
        {
            try
            {
                for (var i = 0; i < Props.Length; i++)
                    arts[i].sprite = Whole(Texture(Props[i].Name));
                loaded = true;
            }
            catch (System.Exception exception)
            {
                Debug.LogWarning("The home props could not be loaded, so they stay hidden: " + exception.Message);
                failed = true;
            }
        }

        private Sprite Whole(Texture2D texture)
        {
            // Pivoted on the bottom centre, so it stands on its spot.
            var sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, 0), PixelsPerUnit, 0,
                SpriteMeshType.FullRect, Vector4.zero, false);
            assets.Add(sprite);
            return sprite;
        }

        private Texture2D Texture(string name)
        {
            var asset = Resources.Load<TextAsset>(Art + name);
            if (asset == null)
                throw new System.InvalidOperationException("Missing Resources/" + Art + name + ".bytes.");
            try
            {
                var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false) { name = "Home " + name };
                assets.Add(texture);
                if (!ImageConversion.LoadImage(texture, asset.bytes, true))
                    throw new System.InvalidOperationException(name + " is not a readable PNG.");
                texture.filterMode = FilterMode.Bilinear;
                texture.wrapMode = TextureWrapMode.Clamp;
                return texture;
            }
            finally
            {
                Resources.UnloadAsset(asset);
            }
        }
    }
}
