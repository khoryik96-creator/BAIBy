using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // A few hearts float up from the little one after a care it enjoyed (or stars after a perfect mini-game): a small,
    // cheerful sign that it worked. Drawn on the interface layer above the stage; they fade within about a second and a half.
    public sealed partial class NurseryPreview
    {
        private const float HeartLife = 1.5f;
        private readonly List<(RectTransform Rect, Image Image, float Born, float Drift)> hearts =
            new List<(RectTransform, Image, float, float)>();
        private readonly System.Random heartRandom = BAIby.Character.Dice.New();

        private void FloatHearts(int count = 4, string art = "Heart")
        {
            if (safeArea == null)
                return;

            // From the pet's head wherever it has walked to; from the middle of the room for the baby; on a page or a sheet over
            // one, from the button that did it.
            var petShown = view == HouseholdView.PetRoom || view == HouseholdView.Rescue || view == HouseholdView.Certificate;
            var tapped = (IsPage(view) && view != HouseholdView.Wish || view == HouseholdView.Upgrades) && EventSystem.current != null
                ? EventSystem.current.currentSelectedGameObject : null;
            var origin = petShown && petStage != null && petStage.TryGetScreenRect(out var pet)
                ? HintLocal(new Vector2(pet.center.x, pet.yMax - pet.height * 0.2f))
                : tapped != null && tapped.activeInHierarchy && tapped.transform is RectTransform button ? LocalOf(button)
                : HintPoint(new Vector2(0.5f, view == HouseholdView.Wish ? 0.68f : 0.55f));
            for (var i = 0; i < count; i++)
            {
                var image = ArtAt("Floating " + art, safeArea, art, new Vector2(0.5f, 0.5f), Vector2.zero, Px(30));
                var rect = image.rectTransform;
                rect.anchoredPosition = origin + new Vector2((float)(heartRandom.NextDouble() - 0.5) * Px(120), (float)heartRandom.NextDouble() * Px(30));
                hearts.Add((rect, image, Time.unscaledTime + i * 0.12f, (float)(heartRandom.NextDouble() - 0.5) * Px(40)));
            }
        }

        // Another screen: what was still floating belonged to the last one.
        private void ClearFloating()
        {
            foreach (var heart in hearts)
                if (heart.Rect != null)
                    Destroy(heart.Rect.gameObject);
            hearts.Clear();
            foreach (var star in flyingStars)
                if (star.Rect != null)
                    Destroy(star.Rect.gameObject);
            flyingStars.Clear();
            // (and the count of taps belongs to the room)
            if (tapMeter.Pill != null)
                tapMeter.Pill.gameObject.SetActive(false);
        }

        private void UpdateHearts()
        {
            for (var i = hearts.Count - 1; i >= 0; i--)
            {
                var (rect, image, born, drift) = hearts[i];
                var age = Time.unscaledTime - born;
                if (age >= HeartLife || rect == null)
                {
                    if (rect != null)
                        Destroy(rect.gameObject);
                    hearts.RemoveAt(i);
                    continue;
                }

                var t = Mathf.Clamp01(age / HeartLife);
                rect.gameObject.SetActive(age >= 0);
                rect.anchoredPosition += new Vector2(drift * Time.unscaledDeltaTime, Px(70) * Time.unscaledDeltaTime);
                var scale = Mathf.Sin(Mathf.Clamp01(t * 3) * Mathf.PI * 0.5f) * (1 - 0.2f * t);
                rect.localScale = new Vector3(scale, scale, 1);
                var c = image.color;
                image.color = new Color(c.r, c.g, c.b, 1 - t * t);
            }
        }
    }
}
