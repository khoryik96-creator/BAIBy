using System;
using BAIby.Simulation;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // Upgrades (docs/ui-and-progression-plan.md, slice 4): four household items bought with stars, five levels each.
    // Levels 1 and 2 are ready at once; 3 to 5 build for 10 minutes, an hour and four hours, one at a time, with the
    // countdown on the item. Opened from a room's Grow tab and from Today's goals; nothing here costs money.
    public sealed partial class NurseryPreview
    {
        private UpgradesPanel upgradesPanel;
        private HouseholdView upgradesReturn = HouseholdView.Home;
        private float upgradesTick;

        private void BuildUpgrades() =>
            upgradesPanel = new UpgradesPanel(Tray("Upgrades Panel", false, UpgradesPanel.Height), CloseUpgrades, BuyUpgrade);

        private void ShowUpgrades()
        {
            if (household == null)
                return;
            if (view != HouseholdView.Upgrades)
                upgradesReturn = view == HouseholdView.Goals ? goalsReturn : view;
            view = HouseholdView.Upgrades;
            ApplyHouseholdView();
            upgradesPanel.Root.SetActive(true);
            upgradesPanel.Show(household.Upgrades, household.Progress.Stars, household.Now);
        }

        private void CloseUpgrades()
        {
            upgradesPanel.Root.SetActive(false);
            var back = upgradesReturn;
            upgradesReturn = HouseholdView.Home;
            ReturnTo(back);
        }

        private void BuyUpgrade(UpgradeItem item)
        {
            UpgradeResult result;
            try
            {
                result = household.BuyUpgrade(item);
            }
            catch (Exception error)
            {
                ReportFailure(error, "That upgrade couldn't be saved. Please try again.");
                return;
            }

            var name = Upgrades.Name(item);
            switch (result)
            {
                case UpgradeResult.Done:
                    Sfx("levelup", 0.8f);
                    FloatHearts(6, "Star");
                    upgradesPanel.Feedback.text = $"{name} is now level {household.Upgrade(item)}!";
                    break;
                case UpgradeResult.Building:
                    Sfx("star", 0.8f);
                    upgradesPanel.Feedback.text = $"Building the {name.ToLowerInvariant()}: ready in " +
                        ActionClock.Countdown(household.Upgrades.ReadyAt.Value - household.Now) + ".";
                    break;
                case UpgradeResult.NotEnoughStars:
                    upgradesPanel.Feedback.text = $"That needs {Upgrades.Cost(household.Upgrade(item))} stars. Goals, presents and the Arcade earn more.";
                    break;
                case UpgradeResult.AlreadyBuilding:
                    upgradesPanel.Feedback.text = "One upgrade builds at a time. This one waits until it's done.";
                    break;
                default:
                    upgradesPanel.Feedback.text = $"The {name.ToLowerInvariant()} is at its top level.";
                    break;
            }

            upgradesPanel.Show(household.Upgrades, household.Progress.Stars, household.Now);
            UpdateStarPill();
        }

        // Once a second while the sheet is open: the build countdown, and the level when it finishes.
        private void UpdateUpgrades()
        {
            if (upgradesPanel == null || view != HouseholdView.Upgrades)
                return;
            upgradesTick -= Time.unscaledDeltaTime;
            if (upgradesTick > 0)
                return;
            upgradesTick = 1;
            upgradesPanel.Show(household.Upgrades, household.Progress.Stars, household.Now);
        }

        private sealed class UpgradesPanel
        {
            public const float Height = 820;
            private const float RowTop = 130;
            private const float RowHeight = 142;
            private const float RowGap = 12;
            private static readonly string[] Icons = { "Star", "Play", "Star", "Heart" };
            private static readonly Color[] Tints = { Peach, Butter, Lilac, Blush };

            private readonly Text stars;
            private readonly Text[] names = new Text[4];
            private readonly Text[] effects = new Text[4];
            private readonly Image[][] pips = new Image[4][];
            private readonly Button[] buys = new Button[4];
            private readonly Text[] prices = new Text[4];

            public GameObject Root { get; }
            public Text Feedback { get; }

            public UpgradesPanel(RectTransform content, Action close, Action<UpgradeItem> buy)
            {
                Root = content.parent.gameObject;
                var heading = Label("Upgrades Heading", content, "Upgrades", 38, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one,
                    Vector2.zero, FontStyle.Bold);
                PlaceFromTop(heading.rectTransform, 0, 0.72f, 10, 70);
                var done = ActionButton("Close upgrades", content, 0.73f, 1, 0, 0, close, Mist, Ink);
                done.GetComponentInChildren<Text>().text = "Done";
                PlaceFromTop((RectTransform)done.transform, 0.73f, 1, 12, 70, 3, 3);
                SoftShapes.Round(done.image, 1f);
                stars = Label("Upgrades Stars", content, "", 24, Secondary, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero,
                    FontStyle.Bold);
                FitText(stars, 16, 24);
                PlaceFromTop(stars.rectTransform, 0, 1, 76, 118);

                for (var i = 0; i < Upgrades.All.Count; i++)
                {
                    var item = Upgrades.All[i];
                    var top = RowTop + i * (RowHeight + RowGap);
                    var row = Box("Upgrade " + item, content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                    PlaceFromTop(row, 0, 1, top, top + RowHeight, 3, 3);
                    SoftShapes.Radius(Surface(row, Paper), Px(18));
                    SoftShapes.Lift(row.gameObject);
                    var badge = Box("Badge", row, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(18, -40), new Vector2(98, 40));
                    SoftShapes.Radius(Surface(badge, Tints[i]), Px(16));
                    IconAt("Icon", badge, Icons[i], Ink, new Vector2(0.5f, 0.5f), Vector2.zero, 40);
                    names[i] = Label("Name", row, "", 27, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                    FitText(names[i], 18, 27);
                    Place(names[i].rectTransform, 116, 14, 0.68f, 52);
                    effects[i] = Label("Effect", row, Upgrades.Effect(item), 20, Secondary, TextAnchor.UpperLeft, Vector2.zero, Vector2.one,
                        Vector2.zero);
                    FitText(effects[i], 14, 20);
                    Place(effects[i].rectTransform, 116, 54, 0.68f, 104);
                    pips[i] = new Image[Upgrades.MaxLevel];
                    for (var p = 0; p < Upgrades.MaxLevel; p++)
                    {
                        var pip = Box("Pip " + p, row, new Vector2(0, 0), new Vector2(0, 0), new Vector2(116 + p * 30, 14),
                            new Vector2(116 + p * 30 + 22, 36));
                        pips[i][p] = Surface(pip, Mist);
                        SoftShapes.Disc(pips[i][p]);
                    }

                    var which = item;
                    buys[i] = ActionButton("Buy " + item, row, 0.7f, 1, 0, 0, () => buy(which), Butter, ButterInk);
                    var rect = (RectTransform)buys[i].transform;
                    rect.anchorMin = new Vector2(0.7f, 0.5f);
                    rect.anchorMax = new Vector2(1, 0.5f);
                    rect.offsetMin = new Vector2(0, -40);
                    rect.offsetMax = new Vector2(-16, 40);
                    SoftShapes.Round(buys[i].image, 1f);
                    prices[i] = buys[i].GetComponentInChildren<Text>();
                    FitText(prices[i], 15, 24);
                }

                Feedback = Label("Upgrades Feedback", content, "", 22, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero);
                FitText(Feedback, 15, 22);
                var feedbackTop = RowTop + 4 * (RowHeight + RowGap);
                PlaceFromTop(Feedback.rectTransform, 0, 1, feedbackTop, feedbackTop + 60);
                Root.SetActive(false);
            }

            private static void Place(RectTransform rect, float left, float top, float rightAnchor, float bottom)
            {
                rect.anchorMin = new Vector2(0, 1);
                rect.anchorMax = new Vector2(rightAnchor, 1);
                rect.offsetMin = new Vector2(left, -bottom);
                rect.offsetMax = new Vector2(0, -top);
            }

            public void Show(UpgradeRecord record, int starCount, DateTimeOffset now)
            {
                stars.text = $"{starCount} stars to spend";
                for (var i = 0; i < Upgrades.All.Count; i++)
                {
                    var item = Upgrades.All[i];
                    var level = record.LevelOf(item);
                    var building = record.Building == item;
                    names[i].text = $"{Upgrades.Name(item)} · Lv {level}";
                    for (var p = 0; p < pips[i].Length; p++)
                        pips[i][p].color = p < level ? EnergyRing : building && p == level ? Butter : Mist;
                    if (level >= Upgrades.MaxLevel)
                    {
                        prices[i].text = "Top level";
                        buys[i].image.color = FernSoft;
                        prices[i].color = FernDeep;
                        buys[i].interactable = false;
                    }
                    else if (building)
                    {
                        prices[i].text = "Ready in " + ActionClock.Countdown(record.ReadyAt.Value - now);
                        buys[i].image.color = Mist;
                        prices[i].color = Muted;
                        buys[i].interactable = false;
                    }
                    else
                    {
                        var cost = Upgrades.Cost(level);
                        var time = Upgrades.BuildTime(level);
                        prices[i].text = $"{cost} stars" + (time > TimeSpan.Zero ? $" · {ActionClock.Countdown(time)}" : string.Empty);
                        var afford = starCount >= cost && record.Building == null;
                        buys[i].image.color = afford ? Butter : Mist;
                        prices[i].color = afford ? ButterInk : Muted;
                        buys[i].interactable = true;
                    }
                }
            }
        }
    }
}
