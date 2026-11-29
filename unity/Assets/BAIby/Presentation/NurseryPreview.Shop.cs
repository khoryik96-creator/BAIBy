using System;
using BAIby.Application;
using BAIby.Simulation;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // The Star Shop (StarShop): stars earned through care buy free-game looks. It opens from Today's goals; outfits
    // then show in Style, collar colours in a pet's Decor. Nothing here costs money, links to a store or sells anything
    // the paid packs hold.
    public sealed partial class NurseryPreview
    {
        private ShopPanel shopPanel;

        private void BuildShopPanel() =>
            shopPanel = new ShopPanel(Tray("Shop Panel", false, ShopPanel.Height), ShowGoals, BuyShopItem);

        private void ShowShop()
        {
            if (household == null)
                return;

            view = HouseholdView.Shop;
            ApplyHouseholdView();
            shopPanel.Show(household);
            shopPanel.Close.Select();
        }

        private void BuyShopItem(string id)
        {
            if (household == null)
                return;

            var item = StarShop.Find(id);
            ShopResult result;
            try
            {
                result = household.BuyFromShop(id);
            }
            catch (Exception error)
            {
                ReportFailure(error, "That couldn't be saved. Please try again.");
                return;
            }

            shopPanel.Show(household);
            switch (result)
            {
                case ShopResult.Bought:
                    shopPanel.Feedback.text = item.Kind == ShopKind.Outfit
                        ? $"The {item.Name} is yours! Find it in Style, under More."
                        : $"The {item.Name} is yours! Choose it in a pet's Decor.";
                    ShowTopHint($"Bought: {item.Name}!", "Star");
                    break;
                case ShopResult.AlreadyOwned:
                    shopPanel.Feedback.text = "You already have this one.";
                    break;
                case ShopResult.NeedsLevel:
                    shopPanel.Feedback.text = $"Opens at carer level {item.Level}. Every bit of care brings you closer!";
                    break;
                case ShopResult.NeedsStars:
                    shopPanel.Feedback.text =
                        $"{item.Price - household.Progress.Stars} more stars to go. Care, goals and perfect games earn them!";
                    break;
            }
        }

        private sealed class ShopPanel
        {
            public const float Height = 620;

            private readonly Action<string> buy;
            private readonly Text stars;
            private readonly Button[] buttons;
            private readonly Text[] labels;

            public GameObject Root { get; }
            public Button Close { get; }
            public Text Feedback { get; }

            public ShopPanel(RectTransform content, Action close, Action<string> buy)
            {
                this.buy = buy;
                Root = content.parent.gameObject;
                var heading = Label("Shop Heading", content, "Star Shop", 38, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one,
                    Vector2.zero, FontStyle.Bold);
                PlaceFromTop(heading.rectTransform, 0, 0.72f, 14, 76);
                Close = ActionButton("Close shop", content, 0.73f, 1, 0, 0, close, Mist, Ink);
                Close.GetComponentInChildren<Text>().text = "Done";
                PlaceFromTop((RectTransform)Close.transform, 0.73f, 1, 16, 76, 3, 3);
                SoftShapes.Round(Close.image, 1f);

                stars = Label("Shop Stars", content, "", 24, ButterInk, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero,
                    FontStyle.Bold);
                PlaceFromTop(stars.rectTransform, 0, 1, 84, 124);

                var items = StarShop.Items;
                buttons = new Button[items.Count];
                labels = new Text[items.Count];
                for (var i = 0; i < items.Count; i++)
                {
                    var id = items[i].Id;
                    float left = i % 2 * 0.5f, right = left + 0.5f, top = 132 + i / 2 * 98;
                    var button = ActionButton("Shop " + id, content, left, right, 0, 0, () => this.buy(id), Butter, Ink);
                    PlaceFromTop((RectTransform)button.transform, left, right, top, top + 90, 3, 3);
                    var label = button.GetComponentInChildren<Text>();
                    FitText(label, 14, 21);
                    SoftShapes.Radius(button.image, Px(18));
                    SoftShapes.Lift(button.gameObject);
                    buttons[i] = button;
                    labels[i] = label;
                }

                Feedback = Label("Shop Feedback", content, "", 21, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero);
                FitText(Feedback, 15, 21);
                PlaceFromTop(Feedback.rectTransform, 0, 1, 532, 612);
                Root.SetActive(false);
            }

            public void Show(HouseholdSession household)
            {
                var progress = household.Progress;
                stars.text = $"{progress.Stars} stars to spend · Level {progress.Level}";
                Feedback.text = string.Empty;
                for (var i = 0; i < StarShop.Items.Count; i++)
                {
                    var item = StarShop.Items[i];
                    var owned = household.OwnsShopItem(item.Id);
                    var open = progress.Level >= item.Level;
                    labels[i].text = item.Name + "\n" + (owned ? "Yours" : open ? $"{item.Price} stars" : $"Opens at level {item.Level}");
                    buttons[i].image.color = owned ? FernSoft : open ? Butter : Mist;
                    labels[i].color = owned ? FernDeep : open ? Ink : Muted;
                }
            }
        }
    }
}
