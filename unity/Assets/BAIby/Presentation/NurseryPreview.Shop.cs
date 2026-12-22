using System;
using System.Collections.Generic;
using BAIby.Application;
using BAIby.Character;
using BAIby.Simulation;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // The Star shop (StarShop), one of the main pages: stars earned through care buy free-game looks. Outfits then show in
    // Style, collar colours in a pet's Decor. Nothing here costs money; the shop that does stands apart at the foot of the
    // page, behind the grown-ups' question.
    public sealed partial class NurseryPreview
    {
        private ShopPanel shopPanel;

        private HouseholdView shopReturn = HouseholdView.Home;

        private void BuildShopPanel() =>
            shopPanel = new ShopPanel(new Page("Shop Panel", pageLayer, "Shop Feedback", ShopPanel.HeaderHeight), CloseShop, ShowGoals,
                BuyShopItem, ShowUpgrades, OpenShop);

        private void ShowShop()
        {
            ShowShop(WayBack());
            shopPanel.ScrollToTop();
        }

        private void ShowShop(HouseholdView back)
        {
            if (household == null)
                return;

            shopReturn = back;
            view = HouseholdView.Shop;
            ApplyHouseholdView();
            shopPanel.Feedback.text = string.Empty;
            shopPanel.Show(household, back != HouseholdView.Home);
        }

        private void CloseShop()
        {
            var back = shopReturn;
            shopReturn = HouseholdView.Home;
            ReturnTo(back);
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

            shopPanel.Show(household, shopReturn != HouseholdView.Home);
            switch (result)
            {
                case ShopResult.Bought:
                    shopPanel.Feedback.text = item.Kind == ShopKind.Outfit
                        ? $"The {item.Name} is yours! Find it in Style, under More."
                        : $"The {item.Name} is yours! Pick it in a pet's Style tab, under Room.";
                    Sfx("levelup", 0.8f);
                    FloatHearts(8, "Star");
                    UpdateStarPill();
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
            public const float HeaderHeight = PageHead.Bottom;
            private const float OutfitsTop = 8 + LevelCard.Height + 28;
            private const float OutfitHeight = 274;
            private const float CollarsTop = OutfitsTop + 58 + OutfitHeight + 40;
            private const float CollarHeight = 144;

            private readonly Page page;
            private readonly PageHead head;
            private readonly LevelCard level;
            private readonly List<Card> cards = new List<Card>();

            public GameObject Root => page.Root;
            public Button Close => head.Close;
            public Text Feedback => page.Feedback;

            private sealed class Card
            {
                public ShopItem Item;
                public Button Button;
                public PriceTag Tag;
            }

            public ShopPanel(Page page, Action close, Action goals, Action<string> buy, Action upgrades, Action grownUps)
            {
                this.page = page;
                head = new PageHead("Shop Heading", page.Header, "Close shop", close, goals);
                head.Title.text = "Star shop";
                var content = page.Content;
                level = new LevelCard("Shop", content, 8);
                Section(content, "Baby outfits", "Wear them in Style", OutfitsTop);
                Section(content, "Pet collars", "Pick them in a pet's Style", CollarsTop);
                int outfits = 0, collars = 0, outfitCount = 0;
                foreach (var item in StarShop.Items)
                    outfitCount += item.Kind == ShopKind.Outfit ? 1 : 0;
                foreach (var item in StarShop.Items)
                    cards.Add(item.Kind == ShopKind.Outfit ? Outfit(content, item, outfits++, outfitCount, buy) : Collar(content, item, collars++, buy));

                // More to do with stars, and the one shop that is for grown-ups.
                var top = CollarsTop + 58 + (collars + 1) / 2 * (CollarHeight + 24) + 16;
                new ListRow("Shop upgrades", content, "Hammer", "Home upgrades", "Make every day a little easier", upgrades).Place(top);
                new ListRow("Shop for grown-ups", content, "Lock", "Grown-ups' shop", "Extra rooms, breeds and packs", grownUps)
                    .Place(top + ListRow.Step);
                page.SetHeight(top + 2 * ListRow.Step);
            }

            private static void Section(RectTransform content, string title, string note, float top)
            {
                var name = Label(title, content, title, 36, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                PlaceFromTop(name.rectTransform, 0, 0.5f, top, top + 48, 6);
                var where = Label(title + " Note", content, note, 25, Secondary, TextAnchor.MiddleRight, Vector2.zero, Vector2.one, Vector2.zero);
                FitText(where, 21, 25);
                PlaceFromTop(where.rectTransform, 0.42f, 1, top + 2, top + 50, 0, 6);
            }

            // Drawn white, so an item's own colours can tint them.
            private static void Look(Transform card, ShopItem item, Vector2 anchor, Vector2 offset, float size)
            {
                var outfit = item.Kind == ShopKind.Outfit;
                var disc = Surface(Box("Look Ground", card, anchor, anchor, offset - Vector2.one * size / 2, offset + Vector2.one * size / 2),
                    outfit ? Sky : Peach);
                SoftShapes.Disc(disc);
                var picture = size * 0.8f;
                var main = ArtAt("Look", disc.transform, outfit ? "OnesieBody" : "CollarBand", new Vector2(0.5f, 0.5f), Vector2.zero, picture);
                main.color = ToColor(AppearancePalette.OutfitMain(item.Look, SageMain));
                var second = ArtAt("Look Trim", disc.transform, outfit ? "OnesieTrim" : "CollarTag", new Vector2(0.5f, 0.5f), Vector2.zero, picture);
                if (outfit)
                    second.color = ToColor(AppearancePalette.OutfitAccent(item.Look, SageAccent));
            }

            private static Card Outfit(RectTransform content, ShopItem item, int index, int count, Action<string> buy)
            {
                var button = ActionButton("Shop " + item.Id, content, 0, 1, 0, 0, () => buy(item.Id), Paper, Ink);
                SoftShapes.Radius(button.image, Px(20));
                var top = OutfitsTop + 58;
                PlaceFromTop((RectTransform)button.transform, index / (float)count, (index + 1f) / count, top, top + OutfitHeight,
                    index == 0 ? 0 : 9, index == count - 1 ? 0 : 9);
                var name = button.GetComponentInChildren<Text>();
                name.text = item.Name.Replace(" outfit", string.Empty);
                FitText(name, 24, 32);
                PlaceFromTop(name.rectTransform, 0, 1, 164, 204, 8, 8);
                Look(button.transform, item, new Vector2(0.5f, 1), new Vector2(0, -90), 142);
                return new Card
                {
                    Item = item, Button = button,
                    Tag = new PriceTag("Price", button.transform, new Vector2(0.5f, 0), new Vector2(0, 42)),
                };
            }

            private static Card Collar(RectTransform content, ShopItem item, int index, Action<string> buy)
            {
                var button = ActionButton("Shop " + item.Id, content, 0, 1, 0, 0, () => buy(item.Id), Paper, Ink);
                SoftShapes.Radius(button.image, Px(20));
                var left = index % 2 == 0;
                var top = CollarsTop + 58 + index / 2 * (CollarHeight + 24);
                PlaceFromTop((RectTransform)button.transform, left ? 0 : 0.5f, left ? 0.5f : 1, top, top + CollarHeight, left ? 0 : 11, left ? 11 : 0);
                var name = button.GetComponentInChildren<Text>();
                name.text = item.Name.Replace(" collar colour", string.Empty);
                name.alignment = TextAnchor.MiddleLeft;
                FitText(name, 24, 32);
                PlaceFromTop(name.rectTransform, 0, 1, 18, 62, 130, 8);
                Look(button.transform, item, new Vector2(0, 0.5f), new Vector2(68, 0), 104);
                return new Card
                {
                    Item = item, Button = button,
                    Tag = new PriceTag("Price", button.transform, Vector2.zero, new Vector2(128, 46)),
                };
            }

            public void ScrollToTop() => page.ScrollToTop();

            public void Tick() => page.Tick();

            public void Show(HouseholdSession household, bool canClose)
            {
                var progress = household.Progress;
                head.Show(progress.Stars, canClose);
                level.Show(progress);
                foreach (var card in cards)
                {
                    var owned = household.OwnsShopItem(card.Item.Id);
                    var open = progress.Level >= card.Item.Level;
                    card.Button.image.color = owned ? FernSoft : Paper;
                    if (owned)
                        card.Tag.Show("Tick", "Yours", Paper);
                    else if (open)
                        card.Tag.ShowPrice(card.Item.Price, progress.Stars >= card.Item.Price);
                    else
                        card.Tag.Show("Lock", $"Level {card.Item.Level}", Cream, true);
                }
            }
        }
    }
}
