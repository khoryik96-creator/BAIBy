using System;
using BAIby.Simulation;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // Upgrades (docs/ui-and-progression-plan.md, slice 4): four household items bought with stars, five levels each.
    // Levels 1 and 2 are ready at once; 3 to 5 build for 10 minutes, an hour and four hours, one at a time, with the
    // countdown on the item. Opened from a room's Grow tab, Today's goals and the Star shop; nothing here costs money.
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
            upgradesPanel.Feedback.text = string.Empty;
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
            private const float RowTop = 100;
            private const float RowHeight = 156;
            private const float RowStep = RowHeight + 14;
            private const float NoteTop = RowTop + 4 * RowStep + 2;
            public const float Height = NoteTop + 64;
            private const float BuyWidth = 184;

            private static readonly string[] Arts = { "Basket", "ToyBox", "StarJar", "Cushion" };

            private readonly PriceTag stars;
            private readonly Row[] rows = new Row[Upgrades.All.Count];

            public GameObject Root { get; }
            public Text Feedback { get; }

            private sealed class Row
            {
                public Text Name;
                public Text Effect;
                public Image[] Pips;
                public Button Buy;
                public Image Star;
                public Text Price;
                public Text Wait;
            }

            public UpgradesPanel(RectTransform content, Action close, Action<UpgradeItem> buy)
            {
                Root = content.parent.gameObject;
                SheetTitle("Upgrades Heading", content, "Upgrades", "Close upgrades", close);
                stars = new PriceTag("Upgrades Stars", content, Vector2.one, new Vector2(-CloseSize - 24, -40));

                for (var i = 0; i < Upgrades.All.Count; i++)
                {
                    var item = Upgrades.All[i];
                    var root = Box("Upgrade " + item, content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                    PlaceFromTop(root, 0, 1, RowTop + i * RowStep, RowTop + i * RowStep + RowHeight);
                    SoftShapes.Radius(Surface(root, Mist), Px(20));
                    ArtAt("Art", root, Arts[i], new Vector2(0, 0.5f), new Vector2(70, 0), 112);
                    var row = new Row { Pips = Pips(root, Upgrades.MaxLevel, new Vector2(140, 16), 34) };
                    rows[i] = row;
                    row.Name = Label("Name", root, Upgrades.Name(item), 32, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero,
                        FontStyle.Bold);
                    FitText(row.Name, 24, 32);
                    PlaceFromTop(row.Name.rectTransform, 0, 1, 8, 50, 140, BuyWidth + 26);
                    row.Effect = Label("Effect", root, "", 24, Secondary, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero);
                    FitText(row.Effect, 20, 24);
                    PlaceFromTop(row.Effect.rectTransform, 0, 1, 50, 112, 140, BuyWidth + 26);

                    row.Buy = ActionButton("Buy " + item, root, 0, 1, 0, 0, () => buy(item), Fern, Ink);
                    row.Price = row.Buy.GetComponentInChildren<Text>();
                    row.Star = ArtAt("Star", row.Buy.transform, "Star", new Vector2(0, 0.5f), new Vector2(46, 1), 46);
                    row.Wait = Label("Wait", root, "", 23, Secondary, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero);
                    FitText(row.Wait, 20, 23);
                    row.Wait.rectTransform.anchorMin = row.Wait.rectTransform.anchorMax = Vector2.right;
                    row.Wait.rectTransform.offsetMin = new Vector2(-BuyWidth - 16, 10);
                    row.Wait.rectTransform.offsetMax = new Vector2(-16, 42);
                }

                Feedback = SheetNote("Upgrades Feedback", content, NoteTop, NoteTop + 56);
                Root.SetActive(false);
            }

            public void Show(UpgradeRecord record, int starCount, DateTimeOffset now)
            {
                stars.Show("Star", starCount.ToString(), Butter);
                for (var i = 0; i < Upgrades.All.Count; i++)
                {
                    var item = Upgrades.All[i];
                    var row = rows[i];
                    var level = record.LevelOf(item);
                    var building = record.Building == item;
                    var full = level >= Upgrades.MaxLevel;
                    row.Effect.text = full ? "All five levels built. Lovely!" : Next(item, level);
                    ShowPips(row.Pips, level, Honey, building);

                    var cost = Upgrades.Cost(level);
                    var time = Upgrades.BuildTime(level);
                    var afford = !full && !building && record.Building == null && starCount >= cost;
                    row.Price.text = full ? "Top level" : building ? "Building" : cost.ToString();
                    row.Price.fontSize = full || building ? 28 : 36;
                    row.Price.color = afford ? Ink : Secondary;
                    row.Star.enabled = !full && !building;
                    row.Star.color = new Color(1, 1, 1, afford ? 1 : 0.6f);
                    var pair = 48 + 6 + TextWidth(row.Price);
                    row.Star.rectTransform.anchoredPosition = new Vector2((BuyWidth - pair) / 2 + 24, 1);
                    row.Price.alignment = row.Star.enabled ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;
                    row.Price.rectTransform.offsetMin = new Vector2(row.Star.enabled ? (BuyWidth - pair) / 2 + 54 : 6, 0);
                    row.Buy.image.color = full ? FernSoft : building ? Butter : afford ? Fern : Paper;
                    row.Buy.interactable = !full && !building;
                    // How long a big one takes to build sits under its price; what cannot be pressed has no lip.
                    var wait = building ? "ready in " + ActionClock.Countdown(record.ReadyAt.Value - now)
                        : !full && time > TimeSpan.Zero ? "takes " + ActionClock.Countdown(time) : string.Empty;
                    row.Wait.text = wait;
                    Sticker(row.Buy.image, 3, row.Buy.interactable ? 4 : 0);
                    var rect = (RectTransform)row.Buy.transform;
                    var middle = wait.Length > 0 ? 16 : 0;
                    rect.anchorMin = rect.anchorMax = new Vector2(1, 0.5f);
                    rect.offsetMin = new Vector2(-BuyWidth - 16, middle - 42);
                    rect.offsetMax = new Vector2(-16, middle + 42);
                }
            }

            // What the next level brings.
            private static string Next(UpgradeItem item, int level)
            {
                switch (item)
                {
                    case UpgradeItem.PresentBasket:
                        return Upgrades.PresentExtraStars(level + 1) > 0
                            ? $"Presents come sooner, with {Upgrades.PresentExtraStars(level + 1)} more stars in each"
                            : "Presents come 10 minutes sooner";
                    case UpgradeItem.ToyBox: return "Bubble pop lasts longer, with more golden bubbles";
                    case UpgradeItem.StarJar: return "20 more play stars every day";
                    default: return "One tap fewer to fill a heart";
                }
            }
        }
    }
}
