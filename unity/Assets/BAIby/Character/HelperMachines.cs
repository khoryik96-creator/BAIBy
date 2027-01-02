using System.Collections.Generic;
using UnityEngine;

namespace BAIby.Character
{
    // The helpers you can see (docs/care-and-growth.md, Helpers): while a helper is on, its machine stands in the pet's
    // room. The auto feeder stands to the right, its window showing the food as high as it is stocked, and gives a little
    // wobble when it fills the bowl; the ball launcher stands to the left and now and then puffs its ball up; the cosy
    // bed with its moon night light sits at the back, beside the feeder; and the tidy robot trundles to and fro along
    // the front of the floor. Beside a cage or pen they stand in front of it, and a fish's tank has none. Art from
    // tools/pets/helpers.py.
    public sealed class HelperMachines
    {
        private const string Art = "BAIby/Pets/Helpers/";
        private const float PixelsPerUnit = 100;
        // The feeder's window in its body's image pixels, from the top-left.
        public static readonly RectInt FeederWindow = new RectInt(78, 92, 144, 144);

        private readonly List<Object> assets;
        private readonly Transform feeder, launcher, bed, bot;
        private readonly SpriteRenderer feederBody, feederFood, feederGlass, launcherArt, bedArt, botArt;
        private readonly Dictionary<int, Sprite> foodLevels = new Dictionary<int, Sprite>();
        private Texture2D food;
        private bool loaded, failed;
        private bool feederOn, playOn, tidyOn, restOn;
        private int stock = -1;
        private float fedAt = -100;
        // The robot's place along the floor (a fraction of the visible width), its heading, and when it next turns.
        private float botX = -.3f, botDirection = 1, botPauseUntil;

        public HelperMachines(Transform parent, List<Object> assets)
        {
            this.assets = assets;
            feeder = Child(parent, "Helper feeder");
            feederBody = Layer(feeder, "Feeder body");
            feederFood = Layer(feeder, "Feeder food");
            feederGlass = Layer(feeder, "Feeder glass");
            launcher = Child(parent, "Helper ball launcher");
            launcherArt = Layer(launcher, "Ball launcher");
            bed = Child(parent, "Helper bed");
            bedArt = Layer(bed, "Cosy bed");
            bot = Child(parent, "Helper tidy robot");
            botArt = Layer(bot, "Tidy robot");
        }

        public void Set(bool feederOn, bool playOn, bool tidyOn, bool restOn, int stock, int capacity)
        {
            if ((feederOn || playOn || tidyOn || restOn) && !loaded && !failed)
                Load();
            if (failed)
                feederOn = playOn = tidyOn = restOn = false;
            if (feederOn && this.feederOn && stock < this.stock)
                fedAt = Time.unscaledTime;
            this.feederOn = feederOn;
            this.playOn = playOn;
            this.tidyOn = tidyOn;
            this.restOn = restOn;
            this.stock = stock;
            if (!feederOn || food == null)
                return;
            int height = capacity <= 0 ? 0 : Mathf.RoundToInt(FeederWindow.height * Mathf.Clamp01((float)stock / capacity));
            if (!foodLevels.TryGetValue(height, out var level))
            {
                // The food's lower part, as high as it is stocked, on the window's bottom edge (texture rows run upward).
                level = height <= 0 ? null : Sprite.Create(food, new Rect(0, 0, FeederWindow.width, height), new Vector2(.5f, 0),
                    PixelsPerUnit, 0, SpriteMeshType.FullRect, Vector4.zero, false);
                if (level != null)
                    assets.Add(level);
                foodLevels[height] = level;
            }

            feederFood.sprite = level;
        }

        // The world bounds of the machines standing on the floor (the feeder and the ball launcher, and the bed where it
        // stands in front of a cage or pen), for keeping things placed in the room (a present) off them. On an open floor
        // the bed is at the back, and the robot keeps moving, so they are left out.
        public void AddStanding(List<Bounds> into)
        {
            if (feeder.gameObject.activeSelf && feederBody.sprite != null)
                into.Add(feederBody.bounds);
            if (launcher.gameObject.activeSelf && launcherArt.sprite != null)
                into.Add(launcherArt.bounds);
            if (bedInFront && bed.gameObject.activeSelf && bedArt.sprite != null)
                into.Add(bedArt.bounds);
        }

        private bool bedInFront;

        // Called every frame with the room's measures: where each machine stands, and its little movements.
        public void Place(float now, float visibleWidth, float floorY, bool caged, bool swims)
        {
            // The feeder rolls in from the side when it serves, and out again.
            var serving = Mathf.Min(Mathf.Clamp01((now - fedAt) / .4f), Mathf.Clamp01((fedAt + 4.2f - now) / .5f));
            Show(feeder, feederOn && !swims && serving > 0);
            Show(launcher, playOn && !swims);
            Show(bed, restOn && !swims);
            Show(bot, tidyOn && !swims);
            // Behind the pet on an open floor; in front of a cage or pen.
            int behind = caged ? 5 : -4;
            bedInFront = caged;

            if (feeder.gameObject.activeSelf)
            {
                float wobble = Mathf.Max(0, 1 - (now - fedAt) / .7f);
                float size = Size(visibleWidth, .17f, 300);
                feeder.localPosition = new Vector3(visibleWidth * (caged ? .4f : .37f) + (1 - serving) * visibleWidth * .35f, floorY - (caged ? .12f : 0), 0);
                feeder.localScale = new Vector3(size * (1 + .04f * wobble), size * (1 - .04f * wobble), 1);
                feeder.localRotation = Quaternion.Euler(0, 0, Mathf.Sin((now - fedAt) * 30f) * 5f * wobble);
                feederBody.sortingOrder = behind;
                feederFood.sortingOrder = behind + 1;
                feederGlass.sortingOrder = behind + 2;
            }

            if (launcher.gameObject.activeSelf)
            {
                // Every few seconds it puffs: a quick squash and stretch.
                float puff = Mathf.Pow(Mathf.Max(0, Mathf.Sin(now * 1.1f)), 24);
                float size = Size(visibleWidth, .14f, 260);
                launcher.localPosition = new Vector3(visibleWidth * (caged ? -.41f : -.38f), floorY - (caged ? .12f : 0), 0);
                launcher.localScale = new Vector3(size * (1 - .05f * puff), size * (1 + .08f * puff), 1);
                launcherArt.sortingOrder = behind;
            }

            if (bed.gameObject.activeSelf)
            {
                // On an open floor it sits at the back where the wall meets the floor, right of the middle (where the pet likes
                // to stand), so the pet does not hide it.
                float size = Size(visibleWidth, caged ? .15f : .17f, 360);
                bed.localPosition = new Vector3(visibleWidth * (caged ? -.24f : .2f), floorY + (caged ? -.14f : .6f), 0);
                bed.localScale = new Vector3(size, size, 1);
                bedArt.sortingOrder = caged ? 5 : -5;
            }

            if (bot.gameObject.activeSelf)
            {
                // It trundles along the front of the floor, pausing and turning about now and then.
                if (now >= botPauseUntil)
                {
                    botX += botDirection * .06f * Time.unscaledDeltaTime;
                    if (Mathf.Abs(botX) > .4f)
                    {
                        botX = Mathf.Sign(botX) * .4f;
                        botDirection = -botDirection;
                        botPauseUntil = now + 1.5f + Random.value * 2;
                    }
                    else if (Random.value < .002f)
                        botPauseUntil = now + 1 + Random.value * 2;
                }

                float rolling = now < botPauseUntil ? 0 : 1;
                float size = Size(visibleWidth, .09f, 200);
                bot.localPosition = new Vector3(visibleWidth * botX, floorY - .28f + Mathf.Abs(Mathf.Sin(now * 9)) * .012f * rolling, 0);
                bot.localScale = new Vector3(size * botDirection, size, 1);
                botArt.sortingOrder = caged ? 6 : 3;
            }
        }

        // A machine drawn `width` pixels wide shown at `share` of the visible width.
        private static float Size(float visibleWidth, float share, int width) => visibleWidth * share / (width / PixelsPerUnit);

        private static void Show(Transform machine, bool shown)
        {
            if (machine.gameObject.activeSelf != shown)
                machine.gameObject.SetActive(shown);
        }

        private void Load()
        {
            try
            {
                var body = Texture("FeederBody");
                food = Texture("FeederKibble");
                feederBody.sprite = Whole(body);
                feederGlass.sprite = Whole(Texture("FeederGlass"));
                // The food sits in the window: its bottom edge, from the body's centre bottom.
                feederFood.transform.localPosition = new Vector3(
                    (FeederWindow.x + FeederWindow.width / 2f - body.width / 2f) / PixelsPerUnit,
                    (body.height - FeederWindow.y - FeederWindow.height) / PixelsPerUnit, 0);
                launcherArt.sprite = Whole(Texture("Launcher"));
                bedArt.sprite = Whole(Texture("Bed"));
                botArt.sprite = Whole(Texture("TidyBot"));
                loaded = true;
            }
            catch (System.Exception exception)
            {
                Debug.LogWarning("The helper machines could not be loaded, so they stay hidden: " + exception.Message);
                failed = true;
            }
        }

        private Sprite Whole(Texture2D texture)
        {
            // Pivoted on the bottom centre, so it stands on the floor line.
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
                var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false) { name = "Helper " + name };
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

        private static Transform Child(Transform parent, string name)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            child.gameObject.SetActive(false);
            return child;
        }

        private static SpriteRenderer Layer(Transform parent, string name)
        {
            var layer = new GameObject(name).AddComponent<SpriteRenderer>();
            layer.transform.SetParent(parent, false);
            return layer;
        }
    }
}
