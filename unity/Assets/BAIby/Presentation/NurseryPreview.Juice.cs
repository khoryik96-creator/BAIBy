using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // Game feel (docs/ui-and-progression-plan.md): stars that fly from the little one into the star pill when they are
    // earned, and a confetti celebration with a big "Level N!" card on a new carer level. The bars' "+25" pops live on
    // NeedMeter; tile bounces on PressBounce.
    public sealed partial class NurseryPreview
    {
        private readonly List<(RectTransform Rect, Vector2 From, Vector2 To, float Born)> flyingStars =
            new List<(RectTransform, Vector2, Vector2, float)>();
        private readonly List<(RectTransform Rect, Image Image, Vector2 Velocity, float Spin, float Born)> confetti =
            new List<(RectTransform, Image, Vector2, float, float)>();
        private RectTransform levelCard;
        private Text levelCardText;
        private float levelCardAt = -10;
        private readonly System.Random juiceRandom = BAIby.Character.Dice.New();
        private const float StarFlight = 0.7f;
        private const float ConfettiLife = 2.4f;

        // A few stars arc from the room's middle into the star pill; the pill pops as they land.
        private void FlyStars(int stars)
        {
            if (safeArea == null || starPill == null || !starPill.gameObject.activeInHierarchy || stars <= 0 ||
                view != HouseholdView.Nursery && view != HouseholdView.PetRoom && view != HouseholdView.BigHouse)
                return;
            var to = LocalOf((RectTransform)starPill.transform);
            var count = Mathf.Clamp(stars, 1, 6);
            for (var i = 0; i < count; i++)
            {
                var rect = Box("Flying star", safeArea, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-24, -24), new Vector2(24, 24));
                SetArt(Surface(rect, Color.white), "Star");
                var from = new Vector2((float)(juiceRandom.NextDouble() - 0.5) * 160, (float)juiceRandom.NextDouble() * 80);
                rect.anchoredPosition = from;
                flyingStars.Add((rect, from, to, Time.unscaledTime + i * 0.07f));
            }
        }

        private Vector2 LocalOf(RectTransform target)
        {
            var world = target.TransformPoint(target.rect.center);
            return (Vector2)safeArea.InverseTransformPoint(world) - safeArea.rect.center;
        }

        // A new carer level: confetti across the screen and a big card in the middle for a couple of seconds.
        private void CelebrateLevel(int level)
        {
            if (safeArea == null)
                return;
            if (levelCard == null)
            {
                levelCard = Box("Level card", safeArea, new Vector2(0.5f, 0.6f), new Vector2(0.5f, 0.6f), new Vector2(-230, -80), new Vector2(230, 80));
                Card(levelCard, Honey, Px(26), 6);
                levelCardText = Label("Level card text", levelCard, "", 60, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one,
                    Vector2.zero, FontStyle.Bold);
            }

            levelCardText.text = $"Level {level}!";
            levelCard.gameObject.SetActive(true);
            levelCard.SetAsLastSibling();
            levelCardAt = Time.unscaledTime;
            ThrowConfetti();
            Sfx("levelup", 0.9f);
        }

        // Paper in many colours, up from the middle of the screen and down again, in front of everything.
        private void ThrowConfetti()
        {
            var colours = new[] { Fern, Honey, Berry, Azure, Grape, FullnessBar };
            for (var i = 0; i < 48; i++)
            {
                var rect = Box("Confetti", safeArea, new Vector2(0.5f, 0.62f), new Vector2(0.5f, 0.62f), new Vector2(-7, -11), new Vector2(7, 11));
                var image = Surface(rect, colours[i % colours.Length]);
                image.raycastTarget = false;
                var angle = (float)(juiceRandom.NextDouble() * Mathf.PI * 2);
                var speed = 380 + (float)juiceRandom.NextDouble() * 520;
                confetti.Add((rect, image, new Vector2(Mathf.Cos(angle), Mathf.Abs(Mathf.Sin(angle)) + 0.4f) * speed,
                    (float)(juiceRandom.NextDouble() - 0.5) * 720, Time.unscaledTime));
            }
        }

        private void UpdateJuice()
        {
            var now = Time.unscaledTime;
            for (var i = flyingStars.Count - 1; i >= 0; i--)
            {
                var (rect, from, to, born) = flyingStars[i];
                var k = (now - born) / StarFlight;
                if (rect == null || k >= 1)
                {
                    if (rect != null)
                    {
                        Destroy(rect.gameObject);
                        starPillPopAt = now;
                    }
                    flyingStars.RemoveAt(i);
                    continue;
                }

                if (k < 0)
                    continue;
                var ease = k * k;
                // An arc: up first, then down into the pill.
                rect.anchoredPosition = Vector2.Lerp(from, to, ease) + new Vector2(0, Mathf.Sin(k * Mathf.PI) * 120);
                rect.localScale = Vector3.one * (1.2f - 0.5f * k);
            }

            var dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            for (var i = confetti.Count - 1; i >= 0; i--)
            {
                var (rect, image, velocity, spin, born) = confetti[i];
                var age = now - born;
                if (rect == null || age >= ConfettiLife)
                {
                    if (rect != null)
                        Destroy(rect.gameObject);
                    confetti.RemoveAt(i);
                    continue;
                }

                velocity += new Vector2(0, -900) * dt;
                velocity *= Mathf.Exp(-0.8f * dt);
                rect.anchoredPosition += velocity * dt;
                rect.localRotation = Quaternion.Euler(0, 0, spin * age);
                var c = image.color;
                image.color = new Color(c.r, c.g, c.b, Mathf.Clamp01((ConfettiLife - age) / 0.6f));
                confetti[i] = (rect, image, velocity, spin, born);
                rect.SetAsLastSibling();
            }

            if (levelCard != null && levelCard.gameObject.activeSelf)
            {
                var age = now - levelCardAt;
                if (age > 2.2f)
                {
                    levelCard.gameObject.SetActive(false);
                }
                else
                {
                    // Pops in with an overshoot, holds, and shrinks away.
                    var grow = Mathf.Clamp01(age / 0.35f);
                    var pop = grow < 1 ? 1.15f * Mathf.Sin(grow * Mathf.PI * 0.5f) + (grow > 0.8f ? (1 - grow) * 0.5f : 0) : 1;
                    var leave = age > 1.9f ? 1 - (age - 1.9f) / 0.3f : 1;
                    levelCard.localScale = Vector3.one * Mathf.Max(0.01f, pop * leave);
                }
            }

            NeedMeter.TickAll(dt);
        }
    }
}
