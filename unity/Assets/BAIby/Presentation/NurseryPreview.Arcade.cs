using System;
using System.Collections.Generic;
using BAIby.Simulation;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // Something to grind (docs/ui-and-progression-plan.md, slice 3). The Arcade (a Play tile in every room) is Bubble
    // pop: 30 seconds of bubbles floating up, one point each and five for a golden one, as many rounds as you like.
    // Tapping the little one in its room fills a heart meter, and every ten taps pay a star. Both pay play stars
    // (ProgressRules.Play): in full up to the day's play allowance, then one in four, and the sheet says how many full
    // ones are left. Never a cost, never a timer to wait out, never a loss.
    public sealed partial class NurseryPreview
    {
        private ArcadePanel arcade;
        private HouseholdView arcadeReturn = HouseholdView.Home;
        private int tapHearts;
        // Full heart meters since the day's full-rate play allowance ran out: like the Arcade, taps then pay one star
        // for every ProgressRules.SlowPlay meters (paying each meter alone would always round up to a whole star).
        private int slowTapMeters;
        private float tapMeterShownAt = -10;
        private (Image Pill, Text Label, Image Mark) tapMeter;

        private void BuildArcade() =>
            arcade = new ArcadePanel(Tray("Arcade Panel", false, ArcadePanel.Height), CloseArcade, FinishArcadeRound);

        private void ShowArcade()
        {
            if (household == null)
                return;
            arcadeReturn = view;
            view = HouseholdView.Arcade;
            ApplyHouseholdView();
            arcade.Root.SetActive(true);
            arcade.Begin(household.PlayLeft, Upgrades.ArcadeExtraSeconds(household.Upgrade(UpgradeItem.ToyBox)),
                Upgrades.GoldenChance(household.Upgrade(UpgradeItem.ToyBox)));
        }

        private void CloseArcade()
        {
            arcade.Root.SetActive(false);
            var back = arcadeReturn;
            arcadeReturn = HouseholdView.Home;
            ReturnTo(back);
        }

        // Back to the room a sheet was opened from, or Home.
        private void ReturnTo(HouseholdView back)
        {
            if (back == HouseholdView.PetRoom && FindCompanion(petSlot)?.PetState != null && !household.IsResting(petSlot))
                ShowPetRoom(FindCompanion(petSlot));
            else if (back == HouseholdView.Nursery && household?.Active != null)
                ShowActiveCompanion();
            else
                ShowHome();
        }

        // A round's score becomes play stars: half the score, up to 30 a round.
        private int FinishArcadeRound(int score)
        {
            var earned = Math.Min(30, score / 2);
            if (household == null)
                return 0;
            try
            {
                var paid = household.PlayStars(earned, arcadeRound: true);
                if (paid <= 0)
                    return 0;
                FloatHearts(Math.Min(10, 3 + paid / 3), "Star");
                ShowProgressNews();
                return paid;
            }
            catch (Exception error)
            {
                ReportFailure(error, "Those stars couldn't be saved. Please try again.");
                return 0;
            }
        }

        private void UpdateArcade()
        {
            if (arcade != null && view == HouseholdView.Arcade)
                arcade.Tick(Time.unscaledDeltaTime);
            if (tapMeter.Pill != null && tapMeter.Pill.gameObject.activeSelf && Time.unscaledTime - tapMeterShownAt > 4)
                tapMeter.Pill.gameObject.SetActive(false);
        }

        // Each tap on the little one fills the heart meter; a full meter pays a play star.
        private void NoteTapHeart()
        {
            if (household == null)
                return;
            tapHearts++;
            var taps = Upgrades.TapsPerStar(household.Upgrade(UpgradeItem.CuddleCushion));
            if (tapHearts >= taps)
            {
                tapHearts = 0;
                try
                {
                    if (household.PlayLeft <= 0 && ++slowTapMeters < ProgressRules.SlowPlay)
                    {
                        FloatHearts(3, "Heart");
                    }
                    else
                    {
                        slowTapMeters = 0;
                        household.PlayStars(1);
                        FloatHearts(6, "Star");
                        ShowProgressNews();
                    }
                }
                catch (Exception error)
                {
                    Debug.LogWarning("A tap star couldn't be saved: " + error.Message);
                }
            }

            if (tapMeter.Pill == null)
            {
                tapMeter = Pill("Tap Hearts", safeArea, "", new Color(1, 1, 1, 0.9f), Ink, BlushInk, "Heart");
                var rect = (RectTransform)tapMeter.Pill.transform;
                rect.anchorMin = rect.anchorMax = new Vector2(0.96f, 0.5f);
                rect.pivot = new Vector2(1, 0.5f);
                rect.anchoredPosition = Vector2.zero;
            }

            tapMeter.Label.text = tapHearts == 0 ? "+1 star!" : $"{tapHearts} / {taps}";
            ((RectTransform)tapMeter.Pill.transform).sizeDelta = new Vector2(PillWidth(tapMeter.Label, Px(10) + 30) + Px(8), 48);
            tapMeter.Pill.gameObject.SetActive(true);
            tapMeter.Pill.transform.SetAsLastSibling();
            tapMeterShownAt = Time.unscaledTime;
        }

        private sealed class ArcadePanel
        {
            public const float Height = 760;
            private const float BaseTime = 30;
            private float roundTime = BaseTime;
            private double goldenChance = 0.12;
            private const int Pool = 10;
            private static readonly Color BubbleBlue = new Color(0.74f, 0.88f, 1f, 0.95f);
            private static readonly Color Golden = new Color(0.98f, 0.82f, 0.32f, 1f);

            private readonly Func<int, int> finish;
            private readonly Text status;
            private readonly Text result;
            private readonly RectTransform field;
            private readonly Button again;
            private readonly List<(Button Button, RectTransform Rect, float Speed, bool Golden)> bubbles =
                new List<(Button, RectTransform, float, bool)>();
            private readonly System.Random random = BAIby.Character.Dice.New();

            private bool running;
            private float clock;
            private float spawnIn;
            private int score;
            private int playLeft;

            public GameObject Root { get; }

            public ArcadePanel(RectTransform content, Action close, Func<int, int> finish)
            {
                this.finish = finish;
                Root = content.parent.gameObject;
                var heading = Label("Arcade Heading", content, "Bubble pop", 38, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one,
                    Vector2.zero, FontStyle.Bold);
                PlaceFromTop(heading.rectTransform, 0, 0.72f, 10, 70);
                var done = ActionButton("Close arcade", content, 0.73f, 1, 0, 0, close, Mist, Ink);
                done.GetComponentInChildren<Text>().text = "Done";
                PlaceFromTop((RectTransform)done.transform, 0.73f, 1, 12, 70, 3, 3);
                SoftShapes.Round(done.image, 1f);

                status = Label("Arcade Status", content, "", 25, Secondary, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one,
                    Vector2.zero, FontStyle.Bold);
                FitText(status, 16, 25);
                PlaceFromTop(status.rectTransform, 0, 1, 76, 116);

                field = Box("Arcade Field", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(field, 0, 1, 126, 640, 3, 3);
                SoftShapes.Radius(Surface(field, Hex(0xEEF5FB)), Px(20));
                field.gameObject.AddComponent<RectMask2D>();
                for (var i = 0; i < Pool; i++)
                {
                    var index = i;
                    var bubble = ActionButton("Arcade bubble " + i, field, 0, 0, 0, 0, () => Pop(index), BubbleBlue, Ink);
                    bubble.GetComponentInChildren<Text>().text = string.Empty;
                    SoftShapes.Disc(bubble.image);
                    SoftShapes.Lift(bubble.gameObject);
                    var rect = (RectTransform)bubble.transform;
                    rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0);
                    bubble.gameObject.SetActive(false);
                    bubbles.Add((bubble, rect, 0, false));
                }

                result = Label("Arcade Result", field, "", 30, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero,
                    FontStyle.Bold);
                result.rectTransform.offsetMin = new Vector2(24, 140);
                result.rectTransform.offsetMax = new Vector2(-24, -40);
                again = ActionButton("Arcade again", field, 0.2f, 0.8f, 0, 0, () => Begin(playLeft, roundTime - BaseTime, goldenChance), Fern, Color.white);
                again.GetComponentInChildren<Text>().text = "Play again";
                var againRect = (RectTransform)again.transform;
                againRect.anchorMin = new Vector2(0.2f, 0);
                againRect.anchorMax = new Vector2(0.8f, 0);
                againRect.offsetMin = new Vector2(0, 40);
                againRect.offsetMax = new Vector2(0, 124);
                SoftShapes.Round(again.image, 1f);
                SoftShapes.Lift(again.gameObject);
                Root.SetActive(false);
            }

            public void Begin(int left, float extraSeconds, double golden)
            {
                playLeft = left;
                roundTime = BaseTime + Mathf.Max(0, extraSeconds);
                goldenChance = golden;
                running = true;
                clock = 0;
                spawnIn = 0;
                score = 0;
                result.gameObject.SetActive(false);
                again.gameObject.SetActive(false);
                for (var i = 0; i < bubbles.Count; i++)
                    bubbles[i].Button.gameObject.SetActive(false);
                ShowStatus();
            }

            private void ShowStatus() =>
                status.text = running
                    ? $"Score {score} · {Mathf.CeilToInt(Mathf.Max(0, roundTime - clock))}s left · golden bubbles are 5!"
                    : $"Bonus stars left today: {playLeft}";

            public void Tick(float delta)
            {
                if (!running)
                    return;
                clock += delta;
                if (clock >= roundTime)
                {
                    End();
                    return;
                }

                spawnIn -= delta;
                if (spawnIn <= 0)
                {
                    spawnIn = Mathf.Lerp(0.7f, 0.38f, clock / roundTime);
                    Spawn();
                }

                var height = field.rect.height;
                for (var i = 0; i < bubbles.Count; i++)
                {
                    var bubble = bubbles[i];
                    if (!bubble.Button.gameObject.activeSelf)
                        continue;
                    var position = bubble.Rect.anchoredPosition;
                    position.y += bubble.Speed * delta;
                    position.x += Mathf.Sin((clock + i) * 2.2f) * 18 * delta;
                    bubble.Rect.anchoredPosition = position;
                    if (position.y > height + 80)
                        bubble.Button.gameObject.SetActive(false);
                }

                ShowStatus();
            }

            private void Spawn()
            {
                for (var i = 0; i < bubbles.Count; i++)
                {
                    if (bubbles[i].Button.gameObject.activeSelf)
                        continue;
                    var golden = random.NextDouble() < goldenChance;
                    var size = golden ? 92f : 100f + (float)random.NextDouble() * 40f;
                    var width = field.rect.width;
                    var x = (float)(random.NextDouble() - 0.5) * (width - size - 40);
                    var speed = (golden ? 330f : 190f) + (float)random.NextDouble() * 120f + clock * 4;
                    var rect = bubbles[i].Rect;
                    rect.sizeDelta = new Vector2(size, size);
                    rect.anchoredPosition = new Vector2(x, -size / 2);
                    bubbles[i].Button.image.color = golden ? Golden : BubbleBlue;
                    bubbles[i] = (bubbles[i].Button, rect, speed, golden);
                    bubbles[i].Button.gameObject.SetActive(true);
                    return;
                }
            }

            private void Pop(int index)
            {
                if (!running || !bubbles[index].Button.gameObject.activeSelf)
                    return;
                bubbles[index].Button.gameObject.SetActive(false);
                score += bubbles[index].Golden ? 5 : 1;
                Sfx(bubbles[index].Golden ? "star" : "pop", 0.8f);
                ShowStatus();
            }

            private void End()
            {
                running = false;
                foreach (var bubble in bubbles)
                    bubble.Button.gameObject.SetActive(false);
                var paid = finish(score);
                playLeft = Math.Max(0, playLeft - Math.Min(30, score / 2));
                result.text = paid > 0
                    ? $"Score {score}!\n+{paid} {(paid == 1 ? "star" : "stars")}"
                    : $"Score {score}!\nPop a few more next time.";
                result.gameObject.SetActive(true);
                again.gameObject.SetActive(true);
                again.Select();
                ShowStatus();
            }
        }
    }
}
