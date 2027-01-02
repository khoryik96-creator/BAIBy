using BAIby.Simulation.Pets;
using UnityEngine;

namespace BAIby.Character
{
    // What a pet has on its head: its hat (docs/hats.md), or else the crown it has earned (docs/crowns.md). It sits there on the front drawing it moves with the bent body
    // (PetBody), and in side view with the head of each frame (CatMotion/CrownSpots). It is drawn behind the feelings, the
    // cage bars and the tank's glass.
    internal sealed class CrownOnHead
    {
        // A new crown comes down from above and settles.
        private const float LandTime = .9f;

        private readonly SpriteRenderer front;
        private readonly SpriteRenderer side;
        private bool worn;
        private PetHat hat;
        private float landed = -100;
        private float sideAlpha;

        public CrownOnHead(Transform rig, Transform sideView)
        {
            front = Layer("Pet crown", rig, PetHats.Picture(PetHat.None));
            side = Layer("Pet crown side", sideView, front.sprite);
        }

        private static SpriteRenderer Layer(string name, Transform parent, Sprite sprite)
        {
            var layer = new GameObject(name).AddComponent<SpriteRenderer>();
            layer.transform.SetParent(parent, false);
            layer.sprite = sprite;
            layer.sortingOrder = 2;
            layer.enabled = false;
            return layer;
        }

        public bool Worn => (worn || hat != PetHat.None) && front.sprite != null;

        // How wide it is beside the front drawing.
        public float Width => PetHats.WidthOf(hat);

        // A hat takes the crown's place; None puts the crown back, for a pet that has one.
        public void Put(PetHat next)
        {
            if (next == hat)
                return;
            hat = next;
            front.sprite = side.sprite = PetHats.Picture(hat);
            front.enabled = side.enabled = false;
        }

        public void Wear(bool on, bool fresh, float now)
        {
            if (on && !worn && fresh)
                landed = now;
            worn = on;
            if (!Worn)
                front.enabled = side.enabled = false;
        }

        // On the front drawing: `top` is the head's top in the drawing's own units, `size` the crown's width there.
        public void ShowFront(float now, Vector2 top, float turn, float size, float alpha)
        {
            front.enabled = Worn && alpha > 0;
            if (!front.enabled)
                return;
            var (drop, tilt, fade) = Landing(now);
            var up = Quaternion.Euler(0, 0, turn) * new Vector3(0, size * (PetHats.RiseOf(hat) + drop), 0);
            Place(front, new Vector3(top.x + up.x, top.y + up.y, -.01f), turn + tilt, size, alpha * fade);
        }

        // In side view, on the side view's own renderer: a frame with no clear top of the head shows no crown.
        public void ShowSide(float now, float seconds, Vector2? top, bool mirrored, float size, float alpha)
        {
            sideAlpha = Mathf.MoveTowards(sideAlpha, top.HasValue ? 1 : 0, seconds * 9f);
            side.enabled = Worn && alpha > 0 && top.HasValue;
            if (!side.enabled)
                return;
            var (drop, tilt, fade) = Landing(now);
            var at = top.Value;
            Place(side, new Vector3(mirrored ? -at.x : at.x, at.y + size * (PetHats.RiseOf(hat) + drop), -.01f), tilt, size, alpha * sideAlpha * fade);
        }

        public void HideSide()
        {
            side.enabled = false;
            sideAlpha = 1;
        }

        private static void Place(SpriteRenderer layer, Vector3 at, float turn, float size, float alpha)
        {
            var place = layer.transform;
            place.localPosition = at;
            place.localRotation = Quaternion.Euler(0, 0, turn);
            var scale = size / Mathf.Max(.01f, layer.sprite.bounds.size.x);
            place.localScale = new Vector3(scale, scale, 1);
            layer.color = new Color(1, 1, 1, alpha);
        }

        // How far above the head a new crown still is (in crown sizes), its wobble and how much of it shows.
        private (float Drop, float Tilt, float Fade) Landing(float now)
        {
            var t = (now - landed) / LandTime;
            if (t < 0 || t >= 1)
                return (0, 0, 1);
            var fall = t < .55f ? 1 - t / .55f * (t / .55f) : .1f * Mathf.Sin((t - .55f) / .45f * Mathf.PI);
            return (fall * 2.4f, Mathf.Sin(t * 16f) * 9f * (1 - t), Mathf.Clamp01(t * 5f));
        }
    }
}
