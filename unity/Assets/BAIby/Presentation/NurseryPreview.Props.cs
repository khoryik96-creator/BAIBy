using System.Collections.Generic;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // Care you can see: the thing the pet is given appears with it for the length of the care. A bowl drops in front
    // of it while it eats, a toy bounces about while it plays, a brush (or a cloth) sweeps over it while it is groomed
    // or its home is tidied, and anything else pops up above its head. Cosmetic; follows the pet on screen.
    public sealed partial class NurseryPreview
    {
        private enum PropMotion { Bowl, Toy, Sweep, Pop }

        private const float PropLife = 2.2f;
        private readonly List<(RectTransform Rect, CanvasGroup Fade, PropMotion Motion, float Born)> props =
            new List<(RectTransform, CanvasGroup, PropMotion, float)>();
        private static readonly Color PropTint = new Color(0.82f, 0.47f, 0.33f, 1);

        private void ShowCareProp(PetVerb verb)
        {
            if (safeArea == null || petStage == null || !petStage.TryGetScreenRect(out _))
                return;
            var motion = PropFor(verb);
            // A sticker: the care's icon on a white disc, so it reads clearly over any room or coat.
            var size = motion == PropMotion.Bowl ? Px(34) : Px(28);
            var rect = Box("Care prop", safeArea, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-size, -size),
                new Vector2(size, size));
            var disc = Surface(rect, Color.white);
            SoftShapes.Disc(disc);
            SoftShapes.Lift(rect.gameObject);
            disc.raycastTarget = false;
            var icon = IconAt("Icon", rect, VerbIcon(verb), PropTint, new Vector2(0.5f, 0.5f), Vector2.zero, size * 1.25f);
            icon.raycastTarget = false;
            var fade = rect.gameObject.AddComponent<CanvasGroup>();
            fade.blocksRaycasts = false;
            fade.interactable = false;
            rect.gameObject.SetActive(false);
            props.Add((rect, fade, motion, Time.unscaledTime));
        }

        private static PropMotion PropFor(PetVerb verb)
        {
            switch (verb)
            {
                case PetVerb.Feed:
                case PetVerb.Bowl:
                case PetVerb.Hay:
                case PetVerb.Greens:
                case PetVerb.SprinkleFood:
                    return PropMotion.Bowl;
                case PetVerb.Wand:
                case PetVerb.Fetch:
                case PetVerb.Wheel:
                case PetVerb.FollowFinger:
                case PetVerb.FloorTime:
                case PetVerb.Walk:
                    return PropMotion.Toy;
                case PetVerb.Brush:
                case PetVerb.Groom:
                case PetVerb.WipeGlass:
                case PetVerb.Litter:
                case PetVerb.FluffBedding:
                    return PropMotion.Sweep;
                default:
                    return PropMotion.Pop;
            }
        }

        private void UpdateProps(float now)
        {
            if (props.Count == 0)
                return;
            var pet = default(Rect);
            var onScreen = view == HouseholdView.PetRoom && petStage != null && petStage.TryGetScreenRect(out pet);
            for (var i = props.Count - 1; i >= 0; i--)
            {
                var (rect, fade, motion, born) = props[i];
                var t = (now - born) / PropLife;
                if (rect == null || t >= 1 || !onScreen)
                {
                    if (rect != null)
                        Destroy(rect.gameObject);
                    props.RemoveAt(i);
                    continue;
                }

                rect.gameObject.SetActive(true);
                var floor = pet.yMin + pet.height * 0.1f;
                Vector2 at;
                var turn = 0f;
                var alpha = t > 0.82f ? 1 - (t - 0.82f) / 0.18f : 1;
                var scale = 1f;
                switch (motion)
                {
                    case PropMotion.Bowl:
                    {
                        // Dropped in front of it with a little bounce, then it stays while the pet eats.
                        var drop = Mathf.Clamp01(t / 0.14f);
                        var bounce = drop < 1 ? (1 - drop) * ScreenPx(90) : Mathf.Abs(Mathf.Sin((t - 0.14f) * 18)) * ScreenPx(6) * Mathf.Max(0, 1 - (t - 0.14f) * 6);
                        // Beside its front paws, on the side it faces the room from (kept on screen).
                        var side = pet.center.x > Screen.width * 0.5f ? -1 : 1;
                        var x = Mathf.Clamp(pet.center.x + side * (pet.width * 0.5f + ScreenPx(30)), ScreenPx(40), Screen.width - ScreenPx(40));
                        at = new Vector2(x, floor + ScreenPx(20) + bounce);
                        break;
                    }
                    case PropMotion.Toy:
                    {
                        // Bouncing about in front of it, side to side.
                        var k = t * Mathf.PI;
                        at = new Vector2(pet.center.x + Mathf.Sin(k * 3) * pet.width * 0.45f,
                            floor + Mathf.Abs(Mathf.Sin(k * 6)) * ScreenPx(70));
                        turn = Mathf.Sin(k * 6) * 25;
                        break;
                    }
                    case PropMotion.Sweep:
                    {
                        // Back and forth over its back.
                        var k = t * Mathf.PI;
                        at = new Vector2(pet.center.x + Mathf.Sin(k * 4) * pet.width * 0.3f, pet.center.y + pet.height * 0.12f);
                        turn = -20 + Mathf.Sin(k * 4) * 18;
                        break;
                    }
                    default:
                        at = new Vector2(pet.center.x, pet.yMax + ScreenPx(20) + t * ScreenPx(60));
                        scale = Mathf.Sin(Mathf.Clamp01(t * 4) * Mathf.PI * 0.5f);
                        break;
                }

                rect.anchoredPosition = HintLocal(at);
                rect.localRotation = Quaternion.Euler(0, 0, turn);
                rect.localScale = Vector3.one * scale;
                fade.alpha = alpha;
                rect.SetAsLastSibling();
            }
        }
    }
}
