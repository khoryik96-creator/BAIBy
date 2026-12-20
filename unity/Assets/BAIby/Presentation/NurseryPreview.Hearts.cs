using System.Collections.Generic;
using UnityEngine;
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

        private void FloatHearts(int count = 4, string icon = "Heart")
        {
            if (safeArea == null)
                return;

            var colour = icon == "Star" ? new Color(0.96f, 0.72f, 0.2f, 1) : new Color(0.93f, 0.45f, 0.55f, 1);
            // From the pet's head wherever it has walked to; from the middle of the room for the baby.
            var petShown = view == HouseholdView.PetRoom || view == HouseholdView.Rescue || view == HouseholdView.Certificate ||
                view == HouseholdView.Wish;
            var origin = petShown && petStage != null && petStage.TryGetScreenRect(out var pet)
                ? HintLocal(new Vector2(pet.center.x, pet.yMax - pet.height * 0.2f))
                : HintPoint(new Vector2(0.5f, 0.55f));
            for (var i = 0; i < count; i++)
            {
                var rect = Box("Floating " + icon, safeArea, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(-Px(13), -Px(13)), new Vector2(Px(13), Px(13)));
                var image = Surface(rect, colour);
                image.sprite = Icon(icon);
                image.preserveAspect = true;
                rect.anchoredPosition = origin + new Vector2((float)(heartRandom.NextDouble() - 0.5) * Px(120), (float)heartRandom.NextDouble() * Px(30));
                hearts.Add((rect, image, Time.unscaledTime + i * 0.12f, (float)(heartRandom.NextDouble() - 0.5) * Px(40)));
            }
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
