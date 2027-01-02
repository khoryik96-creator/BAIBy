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
            shopPanel.Show(household, NeedsClose(back));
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

            shopPanel.Show(household, NeedsClose(shopReturn));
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
            private const float OutfitHeight = 274;
            private const float CollarHeight = 250;

            private readonly Page page;
            private readonly PageHead head;
            private readonly List<Card> cards = new List<Card>();
            private readonly RectTransform outfits, collars;
            private readonly ListRow upgrades, grownUps;
            private readonly float collarsHeight;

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
                outfits = Section(content, "Baby outfits");
                collars = Section(content, "Pet collars");
                int outfit = 0, collar = 0, outfitCount = 0;
                foreach (var item in StarShop.Items)
                    outfitCount += item.Kind == ShopKind.Outfit ? 1 : 0;
                foreach (var item in StarShop.Items)
                    cards.Add(item.Kind == ShopKind.Outfit ? Outfit(outfits, item, outfit++, outfitCount, buy) : Collar(collars, item, collar++, buy));
                collarsHeight = Head + (collar + 1) / 2 * (CollarHeight + 24) + 16;

                // More to do with stars, and the one shop that is for grown-ups.
                this.upgrades = new ListRow("Shop upgrades", content, "Hammer", "Home upgrades", "", upgrades);
                this.grownUps = new ListRow("Shop for grown-ups", content, "Lock", "Grown-ups' shop", "", grownUps);
            }

            private const float Head = 60;

            private static RectTransform Section(RectTransform content, string title)
            {
                var root = Box(title + " Section", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                var name = Label(title, root, title, 36, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                PlaceFromTop(name.rectTransform, 0, 1, 0, 48, 6);
                return root;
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
                const float top = Head;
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
                var top = Head + index / 2 * (CollarHeight + 24);
                PlaceFromTop((RectTransform)button.transform, left ? 0 : 0.5f, left ? 0.5f : 1, top, top + CollarHeight, left ? 0 : 11, left ? 11 : 0);
                var name = button.GetComponentInChildren<Text>();
                name.text = item.Name.Replace(" collar colour", string.Empty);
                FitText(name, 24, 32);
                PlaceFromTop(name.rectTransform, 0, 1, 146, 186, 8, 8);
                Look(button.transform, item, new Vector2(0.5f, 1), new Vector2(0, -80), 126);
                return new Card
                {
                    Item = item, Button = button,
                    Tag = new PriceTag("Price", button.transform, new Vector2(0.5f, 0), new Vector2(0, 38)),
                };
            }

            public void ScrollToTop() => page.ScrollToTop();

            public void Tick() => page.Tick();

            public void Show(HouseholdSession household, bool canClose)
            {
                var progress = household.Progress;
                head.Show(progress.Stars, canClose);
                // The babies' things only for a home that has a baby.
                var top = 8f;
                outfits.gameObject.SetActive(household.HasBabyThings);
                if (household.HasBabyThings)
                {
                    PlaceFromTop(outfits, 0, 1, top, top + Head + OutfitHeight);
                    top += Head + OutfitHeight + 36;
                }

                PlaceFromTop(collars, 0, 1, top, top + collarsHeight);
                top += collarsHeight;
                upgrades.Place(top);
                grownUps.Place(top + ListRow.Step);
                page.SetHeight(top + 2 * ListRow.Step);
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
