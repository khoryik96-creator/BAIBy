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

        // Back to the room or page a sheet was opened from, or Home.
        private void ReturnTo(HouseholdView back)
        {
            if (back == HouseholdView.Shop)
                ShowShop(shopReturn);
            else if (back == HouseholdView.Badges)
                ShowJourney(journeyPanel.Shown, journeyReturn);
            else if (back == HouseholdView.Wish)
                ShowWishHome();
            else if (back == HouseholdView.PetRoom && FindCompanion(petSlot)?.PetState != null && !household.IsResting(petSlot))
                ShowPetRoom(FindCompanion(petSlot));
            else if (back == HouseholdView.BigHouse)
                ShowBigHouse();
            else if (back == HouseholdView.Nursery && household?.Active != null)
                ShowActiveCompanion();
            else if (household?.Companions.Count == 0)
                StartAdoption();
            else
                ShowHome();
        }

        // A round's score becomes play stars: half the score, up to 30 a round. Returns what was paid (null when it couldn't
        // be saved; the round's card says so) and how many of today's full-rate play stars are left.
        private (int? Paid, int Left) FinishArcadeRound(int score)
        {
            if (household == null)
                return (0, 0);
            int? paid = null;
            try
            {
                paid = household.PlayStars(Math.Min(30, score / 2), arcadeRound: true);
            }
            catch (Exception error)
            {
                Debug.LogException(error);
            }

            if (paid > 0)
            {
                FloatHearts(Math.Min(10, 3 + paid.Value / 3), "Star");
                ShowProgressNews();
            }

            return (paid, household.PlayLeft);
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
                tapMeter = Pill("Tap Hearts", safeArea, "", Paper, Ink, BlushInk, "Heart");
                Edge(tapMeter.Pill, 2);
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
            private const float FieldTop = 98;
            private const float FieldHeight = 620;
            private const float NoteTop = FieldTop + FieldHeight + 14;
            public const float Height = NoteTop + 62;
            private const float BaseTime = 30;
            private float roundTime = BaseTime;
            private double goldenChance = 0.12;
            private const int Pool = 10;

            private readonly Func<int, (int? Paid, int Left)> finish;
            private readonly Text status;
            private readonly PriceTag scoreTag;
            private readonly PriceTag timeTag;
            private readonly GameObject card;
            private readonly Text result;
            private readonly Text paidLine;
            private readonly Image paidStar;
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

            public ArcadePanel(RectTransform content, Action close, Func<int, (int? Paid, int Left)> finish)
            {
                this.finish = finish;
                Root = content.parent.gameObject;
                SheetTitle("Arcade Heading", content, "Bubble pop", "Close arcade", close);

                // The sky the bubbles rise through.
                var frame = Box("Arcade Frame", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(frame, 0, 1, FieldTop, FieldTop + FieldHeight);
                var ground = Surface(frame, Hex(0xCDE9FF));
                SoftShapes.Radius(ground, Px(22));
                Edge(ground, 3);
                var rim = Px(3) - 0.6f;
                field = Box("Arcade Field", frame, Vector2.zero, Vector2.one, new Vector2(rim, rim), new Vector2(-rim, -rim));
                var sky = Surface(field, Color.white);
                SetArt(sky, "BubbleSky");
                field.gameObject.AddComponent<PictureShape>().Set(Px(22) - rim, new Vector2(0.5f, 0.5f));
                field.gameObject.AddComponent<RectMask2D>();
                for (var i = 0; i < Pool; i++)
                {
                    var index = i;
                    var root = Box("Arcade bubble " + i, field, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, Vector2.zero);
                    var picture = Surface(root, Color.white);
                    picture.raycastTarget = true;
                    SetArt(picture, "Bubble");
                    var bubble = root.gameObject.AddComponent<Button>();
                    bubble.targetGraphic = picture;
                    bubble.transition = Selectable.Transition.None;
                    // A bubble goes the moment it is touched, not when the finger lifts: by then it has floated on.
                    bubble.onClick.AddListener(() => Pop(index));
                    root.gameObject.AddComponent<TouchDown>().Touched = () => Pop(index);
                    root.gameObject.SetActive(false);
                    bubbles.Add((bubble, root, 0, false));
                }

                scoreTag = new PriceTag("Arcade Score", field, Vector2.up, new Vector2(18, -44));
                timeTag = new PriceTag("Arcade Time", field, Vector2.one, new Vector2(-18, -44));

                // A finished round: the score, the stars it earned, and one more go.
                var box = Box("Arcade Card", field, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-210, -160), new Vector2(210, 170));
                var paper = Surface(box, Paper);
                SoftShapes.Radius(paper, Px(24));
                Edge(paper, 3);
                card = box.gameObject;
                result = Label("Arcade Result", box, "", 52, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                FitText(result, 32, 52);
                PlaceFromTop(result.rectTransform, 0, 1, 24, 92, 20, 20);
                paidLine = Label("Arcade Stars", box, "", 30, Secondary, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero);
                FitText(paidLine, 24, 30);
                PlaceFromTop(paidLine.rectTransform, 0, 1, 100, 150, 24, 24);
                paidStar = ArtAt("Arcade Stars Art", box, "Star", new Vector2(0.5f, 1), new Vector2(86, -124), 52);
                again = ActionButton("Arcade again", box, 0, 1, 0, 0, () => Begin(playLeft, roundTime - BaseTime, goldenChance), Fern, Ink);
                again.GetComponentInChildren<Text>().text = "Play again";
                PlaceFromTop((RectTransform)again.transform, 0, 1, 186, 280, 44, 44);
                status = SheetNote("Arcade Status", content, NoteTop, NoteTop + 48);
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
                card.SetActive(false);
                for (var i = 0; i < bubbles.Count; i++)
                    bubbles[i].Button.gameObject.SetActive(false);
                ShowStatus();
            }

            private void ShowStatus()
            {
                scoreTag.Show("Bubble", score.ToString(), Paper);
                timeTag.Show("Clock", $"{Mathf.CeilToInt(Mathf.Max(0, roundTime - clock))}s", Paper);
                status.text = running ? "Golden bubbles count as 5!" : $"Play stars left today: {playLeft}";
            }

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
                    var size = golden ? 108f : 112f + (float)random.NextDouble() * 44f;
                    var width = field.rect.width;
                    var x = (float)(random.NextDouble() - 0.5) * (width - size - 40);
                    var speed = (golden ? 330f : 190f) + (float)random.NextDouble() * 120f + clock * 4;
                    var rect = bubbles[i].Rect;
                    rect.sizeDelta = new Vector2(size, size);
                    rect.anchoredPosition = new Vector2(x, -size / 2);
                    SetArt((Image)bubbles[i].Button.targetGraphic, golden ? "BubbleGold" : "Bubble");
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
                var (paid, left) = finish(score);
                playLeft = left;
                result.text = score <= 0 ? "Try again!" : score == 1 ? "1 point!" : $"{score} points!";
                paidLine.text = paid == null ? "Those stars couldn't be saved."
                    : paid > 0 ? $"You earned {paid}" : "Pop a few more next time.";
                paidStar.enabled = paid > 0;
                // The star follows the words.
                paidLine.rectTransform.offsetMax = new Vector2(paid > 0 ? -80 : -24, paidLine.rectTransform.offsetMax.y);
                paidStar.rectTransform.anchoredPosition = new Vector2(TextWidth(paidLine) / 2 + 6, -124);
                card.SetActive(true);
                again.Select();
                ShowStatus();
            }
        }
    }
}
