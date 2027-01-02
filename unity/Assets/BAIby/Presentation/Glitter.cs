using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // Glitter round a shiny pet's picture: little stars that come and go at its edges, never over its face. The picture itself
    // keeps its colours.
    [RequireComponent(typeof(Image))]
    public sealed class Glitter : MonoBehaviour
    {
        private const int Count = 7;
        private static readonly float[] Sizes = { 30, 18, 24, 16, 26, 20, 22 };

        private Image[] stars;

        public bool Shown { get; set; }

        private void Update()
        {
            if (stars == null)
            {
                if (!Shown)
                    return;
                stars = new Image[Count];
                for (var i = 0; i < Count; i++)
                {
                    var star = new GameObject("Glitter " + i, typeof(RectTransform)).AddComponent<Image>();
                    star.sprite = Resources.Load<Sprite>("BAIby/UI/Stickers/Twinkle");
                    star.raycastTarget = false;
                    star.rectTransform.SetParent(transform, false);
                    star.rectTransform.sizeDelta = Vector2.one * Sizes[i % Sizes.Length];
                    stars[i] = star;
                }
            }

            var size = ((RectTransform)transform).rect.size;
            // Smaller round a small picture.
            var scale = Mathf.Clamp(size.x / 180, 0.6f, 1.35f);
            for (var i = 0; i < Count; i++)
            {
                var star = stars[i];
                if (star.enabled != Shown)
                    star.enabled = Shown;
                if (!Shown)
                    continue;
                // Each star comes, goes and comes back somewhere else on the way round.
                var beat = Time.unscaledTime * 0.5f + i * 0.43f;
                var turn = Mathf.Floor(beat);
                var around = Mathf.Repeat(Mathf.Sin((turn * 7 + i) * 12.9898f) * 43758.55f, 1) * Mathf.PI * 2;
                star.rectTransform.anchoredPosition = new Vector2(Mathf.Cos(around) * size.x * 0.47f, Mathf.Sin(around) * size.y * 0.45f);
                star.rectTransform.localScale = Vector3.one * (scale * Mathf.Sin(Mathf.PI * (beat - turn)));
            }
        }
    }
}
