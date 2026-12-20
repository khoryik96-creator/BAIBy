using System;
using System.Collections.Generic;
using BAIby.Application;
using BAIby.Character;
using BAIby.Simulation;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // The Premium shop, in Grown-ups behind the parental gate (docs/monetization.md). Five shelves under a segmented
    // control: Helpers (the auto machines, monthly), Pets (premium breeds by species, with each species' pack), Looks
    // (outfit packs and pet wear), Rooms (room themes and more home rooms) and Bundles. Each card shows the real art: the
    // helper's machine, the breed's portrait, the outfit colours, the room's painting. Tapping a card opens its page: a
    // big picture, what is inside, and one button. There is no payment yet: a store build says checkout opens with the
    // app store release, and a test build adds or removes the item for free. Nothing here appears in a care flow.
    public sealed partial class NurseryPreview
    {
        private PremiumPanel premiumPanel;
        // Where the shop's Done goes: Settings when it was opened there, else the Home or room its Shop button is on.
        private HouseholdView premiumReturn = HouseholdView.Settings;

        private void BuildPremiumPanel() =>
            premiumPanel = new PremiumPanel(Tray("Premium Panel", false, PremiumPanel.Height), ClosePremium, TapPremium, RestorePremium,
                ShopPortrait);

        private void ShowPremium() => ShowPremiumFrom(HouseholdView.Settings);

        // The Shop buttons on Home and in a room's Style tab: the grown-up's sum first, then back to that screen.
        private void OpenShop()
        {
            var back = view;
            RequestGate(() => ShowPremiumFrom(back));
        }

        // The Tricks sheet's Showtime button: the shop opens on the species' pets, where its Showtime pack is.
        private void OpenShopAt(Species species)
        {
            premiumPanel.Aim(ShopShelf.Pets, species);
            OpenShop();
        }

        private void ClosePremium()
        {
            var back = premiumReturn;
            premiumReturn = HouseholdView.Settings;
            if (back == HouseholdView.Settings)
                ShowSettings();
            else
                ReturnTo(back);
        }

        private void ShowPremiumFrom(HouseholdView back)
        {
            if (household == null)
                return;

            premiumReturn = back;
            view = HouseholdView.Premium;
            ApplyHouseholdView();
            premiumPanel.Show(Owned, household.PetCatalog, playtest);
            premiumPanel.Close.Select();
        }

#if UNITY_WEBGL || UNITY_EDITOR || DEVELOPMENT_BUILD
        private static bool previewShopDone;
#endif

        // Web and development builds only: "?shop=1" in the address opens the shop once, the first time Home shows, so
        // automated screenshots can reach it without the gate's random number. Store builds never read the address.
        private void OpenPreviewShop()
        {
#if UNITY_WEBGL || UNITY_EDITOR || DEVELOPMENT_BUILD
            if (previewShopDone || household == null || household.Companions.Count == 0)
                return;
            previewShopDone = true;
            var url = UnityEngine.Application.absoluteURL ?? string.Empty;
            if (url.Contains("?shop=1") || url.Contains("&shop=1"))
                ShowPremium();
#endif
        }

        // Android back: an item's page goes back to its shelf first.
        private void BackFromPremium()
        {
            if (premiumPanel.InDetail)
                premiumPanel.CloseDetail();
            else
                ClosePremium();
        }

        // The item page's button.
        private void TapPremium(PremiumOffer offer)
        {
            if (offer == null || household == null)
                return;
            var catalog = household.PetCatalog;
            var ownership = PremiumCatalog.Ownership(Owned, offer, catalog);
            if (playtest == null)
            {
                premiumPanel.Feedback.text = ownership != ShopOwnership.NotOwned
                    ? $"{offer.Title} is already yours."
                    : "Checkout opens when BAIby is in the app stores. Nothing is charged here.";
                return;
            }

            // A test build: add or remove a test grant for free. Something held by a bundle is changed through the bundle,
            // and something really owned stays.
            if (ownership == ShopOwnership.Included)
            {
                premiumPanel.Feedback.text = $"Already in your {PremiumCatalog.IncludedIn(Owned, offer, catalog)?.Title ?? "earlier purchase"}.";
                return;
            }

            if (ownership == ShopOwnership.Owned && !playtest.Owns(offer.ProductId))
            {
                premiumPanel.Feedback.text = $"{offer.Title} is already yours.";
                return;
            }

            var adding = !playtest.Owns(offer.ProductId);
            try
            {
                playtest.Set(offer.ProductId, adding);
            }
            catch (Exception error)
            {
                ReportFailure(error, "That couldn't be changed. Please try again.");
                return;
            }

            premiumPanel.Refresh(Owned);
            premiumPanel.Feedback.text = adding ? $"{offer.Title} added for testing. No money involved."
                : offer.ProductId == ProductIds.HomeRooms2 && household.HasResting
                    ? "More rooms removed. Little ones beyond the free rooms are resting."
                    : $"{offer.Title} removed.";
        }

        private void RestorePremium()
        {
            premiumPanel.Feedback.text = "Checking…";
            try
            {
                storeFront.RestorePurchases(outcome =>
                {
                    premiumPanel.Feedback.text = outcome == RestoreOutcome.Restored ? "Your purchases are restored."
                        : outcome == RestoreOutcome.Unavailable ? "The store couldn't be reached. Nothing you own has changed."
                        : "Your purchases are up to date.";
                    premiumPanel.Refresh(Owned);
                });
            }
            catch (Exception error)
            {
                ReportFailure(error, "The store couldn't be reached. Nothing you own has changed.");
            }
        }

        // A breed's portrait for a card: its first coat, awake and young, with optional wear.
        private Sprite ShopPortrait(PetBreed breed, PetAccessory accessory, Outfit accent)
        {
            var catalog = household?.PetCatalog;
            if (catalog == null || petStage == null || !catalog.TryGet(breed, out var definition))
                return null;
            return petStage.PortraitFor(new PetAppearance(breed, definition.DefaultCoat, null, accessory, accent), catalog, PetStage.Young);
        }

        private sealed class PremiumPanel
        {
            public const float Height = 1010;
            private const float TabsTop = 84;
            private const float TabsHeight = 104;
            private const float ChipsTop = 210;
            private const float CardHeight = 286;
            private const float CardGap = 16;
            private const float ShelfBottom = Height - 112;
            private static readonly string[] ShelfNames = { "Helpers", "Pets", "Looks", "Rooms", "Bundles" };
            private static readonly Color[] ShelfTints = { Mint, Peach, Lilac, Sky, Butter };
            // The shelf buttons are icons: bright when open (white icon, darker edge), white otherwise.
            private static readonly string[] ShelfIcons = { "Gear", "Paw", "Style", "Home", "PresentRare" };
            private static readonly Color[] ShelfBright = { Hex(0x2F8FD6), Hex(0xE2523F), Hex(0x7A5AF0), Hex(0x2EA56C), Hex(0xE0A81E) };
            private static readonly Color[] ShelfEdge = { Hex(0x1F6AA3), Hex(0xA93526), Hex(0x5A3FC0), Hex(0x1F7A4E), Hex(0xA87A0E) };

            private readonly Action<PremiumOffer> buy;
            private readonly Func<PetBreed, PetAccessory, Outfit, Sprite> portrait;
            private readonly Image[] tabGrounds = new Image[ShelfNames.Length];
            private readonly Image[] tabIcons = new Image[ShelfNames.Length];
            private readonly List<(Button Button, Image Ground, Text Label)> chips = new List<(Button, Image, Text)>();
            private readonly RectTransform shelfRoot, shelfContent;
            private readonly ScrollRect scroll;
            private readonly List<OfferCard> cards = new List<OfferCard>();
            private readonly GameObject shelfPage, footer;
            private readonly OfferPage page;
            private IEntitlements owned;
            private PetCatalog catalog;
            private IReadOnlyList<Species> species = Array.Empty<Species>();
            private IPlaytestUnlocks playtest;
            private int shelf;
            private int speciesIndex;
            private Species? aimSpecies;
            private IReadOnlyList<PremiumOffer> shown = Array.Empty<PremiumOffer>();

            public GameObject Root { get; }
            public Button Close { get; }
            public Text Feedback { get; }
            public bool InDetail => page.Root.activeSelf;

            public PremiumPanel(RectTransform content, Action close, Action<PremiumOffer> buy, Action restore,
                Func<PetBreed, PetAccessory, Outfit, Sprite> portrait)
            {
                Root = content.parent.gameObject;
                this.buy = buy;
                this.portrait = portrait;
                var heading = Label("Premium Heading", content, "Shop", 44, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one,
                    Vector2.zero, FontStyle.Bold);
                PlaceFromTop(heading.rectTransform, 0, 0.72f, 6, 70, 6, 0);
                // A round close button with a chunky edge, top right.
                Close = ActionButton("Close premium", content, 1, 1, 0, 0, close, Paper, Ink);
                Close.GetComponentInChildren<Text>().text = string.Empty;
                var closeRect = (RectTransform)Close.transform;
                closeRect.anchorMin = closeRect.anchorMax = new Vector2(1, 1);
                closeRect.offsetMin = new Vector2(-72, -72);
                closeRect.offsetMax = new Vector2(-4, -4);
                SoftShapes.Disc(Close.image);
                Chunky(Close.gameObject, WithAlpha(ShadowInk, 0.16f), 6);
                var border = Close.transform.Find("Border");
                if (border != null)
                    border.gameObject.SetActive(false);
                IconAt("Close Icon", Close.transform, "Close", Ink, new Vector2(0.5f, 0.5f), Vector2.zero, 30);

                // The shelves: a segmented control, a row of species chips on Pets, and two columns of cards that scroll.
                shelfPage = Box("Premium Shelves", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
                var tabs = Box("Premium Tabs", shelfPage.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(tabs, 0, 1, TabsTop, TabsTop + TabsHeight, 3, 3);
                for (var i = 0; i < ShelfNames.Length; i++)
                {
                    var index = i;
                    var cell = Box(ShelfNames[i] + " Shelf Tab", tabs, new Vector2(i / (float)ShelfNames.Length, 0),
                        new Vector2((i + 1) / (float)ShelfNames.Length, 1), new Vector2(8, 12), new Vector2(-8, 0));
                    tabGrounds[i] = Surface(cell, Paper);
                    tabGrounds[i].raycastTarget = true;
                    SoftShapes.Radius(tabGrounds[i], Px(22));
                    var button = cell.gameObject.AddComponent<Button>();
                    button.targetGraphic = tabGrounds[i];
                    button.colors = Pressable();
                    button.onClick.AddListener(Clicked);
                    button.onClick.AddListener(() => ShowShelf(index, 0));
                    button.gameObject.AddComponent<PressBounce>();
                    tabIcons[i] = IconAt("Icon", cell, ShelfIcons[i], Ink, new Vector2(0.5f, 0.5f), Vector2.zero, 50);
                }

                shelfRoot = Box("Premium Shelf", shelfPage.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                var catcher = Surface(shelfRoot, Color.clear);
                catcher.raycastTarget = true;
                shelfRoot.gameObject.AddComponent<RectMask2D>();
                shelfContent = Box("Cards", shelfRoot, new Vector2(0, 1), new Vector2(1, 1), Vector2.zero, Vector2.zero);
                shelfContent.pivot = new Vector2(0.5f, 1);
                scroll = shelfRoot.gameObject.AddComponent<ScrollRect>();
                scroll.viewport = shelfRoot;
                scroll.content = shelfContent;
                scroll.horizontal = false;
                scroll.vertical = true;
                scroll.movementType = ScrollRect.MovementType.Elastic;
                scroll.scrollSensitivity = 30;

                // Restore, and a quiet line on prices.
                footer = Box("Premium Footer", shelfPage.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero).gameObject;
                var restoreButton = ActionButton("Restore purchases", footer.transform, 0, 0.5f, 0, 0, restore, Mist, Ink);
                PlaceFromTop((RectTransform)restoreButton.transform, 0, 0.5f, ShelfBottom + 14, ShelfBottom + 66, 3, 3);
                FitText(restoreButton.GetComponentInChildren<Text>(), 15, 20);
                SoftShapes.Pill(restoreButton.image);
                var note = Label("Price Note", footer.transform, "US prices. The app store shows yours.", 17, Secondary, TextAnchor.MiddleRight,
                    Vector2.zero, Vector2.one, Vector2.zero);
                FitText(note, 13, 17);
                PlaceFromTop(note.rectTransform, 0.5f, 1, ShelfBottom + 14, ShelfBottom + 66, 10, 3);

                page = new OfferPage(content, () => CloseDetail(), () => buy(page.Offer), portrait);

                Feedback = Label("Premium Feedback", content, "", 19, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero,
                    FontStyle.Bold);
                FitText(Feedback, 13, 19);
                PlaceFromTop(Feedback.rectTransform, 0, 1, Height - 40, Height - 2);
                Root.SetActive(false);
            }

            // The next Show opens on this shelf (and species, on Pets).
            public void Aim(ShopShelf target, Species? kind)
            {
                shelf = (int)target;
                aimSpecies = kind;
            }

            public void Show(IEntitlements owned, PetCatalog catalog, IPlaytestUnlocks playtest)
            {
                this.owned = owned;
                this.catalog = catalog;
                this.playtest = playtest;
                species = PremiumCatalog.PetSpecies(catalog);
                if (aimSpecies is Species aimed)
                {
                    var at = -1;
                    for (var i = 0; i < species.Count; i++)
                        if (species[i] == aimed)
                            at = i;
                    if (at >= 0)
                        speciesIndex = at;
                    aimSpecies = null;
                }

                BuildChips();
                page.Root.SetActive(false);
                shelfPage.SetActive(true);
                ShowShelf(shelf, speciesIndex);
            }

            // After a grant, a removal or a restore.
            public void Refresh(IEntitlements owned)
            {
                this.owned = owned;
                DrawShelf();
                if (InDetail)
                    page.Show(page.Offer, owned, catalog, playtest, ShelfTints[(int)page.Offer.Shelf]);
            }

            public void CloseDetail()
            {
                page.Root.SetActive(false);
                shelfPage.SetActive(true);
                Feedback.text = string.Empty;
                DrawShelf();
            }

            private void Open(int index)
            {
                if (index < 0 || index >= shown.Count)
                    return;
                Feedback.text = string.Empty;
                shelfPage.SetActive(false);
                page.Root.SetActive(true);
                page.Show(shown[index], owned, catalog, playtest, ShelfTints[(int)shown[index].Shelf]);
            }

            private void ShowShelf(int index, int speciesAt)
            {
                shelf = Mathf.Clamp(index, 0, ShelfNames.Length - 1);
                speciesIndex = Mathf.Clamp(speciesAt, 0, Mathf.Max(0, species.Count - 1));
                Feedback.text = string.Empty;
                for (var i = 0; i < ShelfNames.Length; i++)
                {
                    var open = i == shelf;
                    tabGrounds[i].color = open ? ShelfBright[i] : Paper;
                    // The present is drawn in full colour; the other icons take a tint.
                    tabIcons[i].color = (ShopShelf)i == ShopShelf.Bundles ? Color.white : open ? Paper : Ink;
                    Chunky(tabGrounds[i].gameObject, open ? ShelfEdge[i] : WithAlpha(ShadowInk, 0.14f), 9);
                }

                var pets = (ShopShelf)shelf == ShopShelf.Pets && species.Count > 0;
                for (var i = 0; i < chips.Count; i++)
                {
                    chips[i].Button.gameObject.SetActive(pets);
                    chips[i].Ground.color = i == speciesIndex ? FernSoft : Mist;
                    chips[i].Label.color = i == speciesIndex ? FernDeep : Secondary;
                }

                PlaceFromTop(shelfRoot, 0, 1, pets ? ChipsTop + 64 : ChipsTop, ShelfBottom);
                shown = PremiumCatalog.Shelf(catalog, (ShopShelf)shelf, pets ? species[speciesIndex] : (Species?)null);
                shelfContent.anchoredPosition = Vector2.zero;
                scroll.velocity = Vector2.zero;
                DrawShelf();
            }

            private void BuildChips()
            {
                if (chips.Count == species.Count)
                {
                    for (var i = 0; i < chips.Count; i++)
                        chips[i].Label.text = PremiumCatalog.SpeciesPlural(species[i]);
                    return;
                }

                foreach (var chip in chips)
                    UnityEngine.Object.Destroy(chip.Button.gameObject);
                chips.Clear();
                var count = Mathf.Max(1, species.Count);
                for (var i = 0; i < species.Count; i++)
                {
                    var index = i;
                    var button = ActionButton("Species " + species[i], shelfPage.transform, 0, 0, 0, 0, () => ShowShelf(1, index), Mist, Secondary);
                    PlaceFromTop((RectTransform)button.transform, i / (float)count, (i + 1) / (float)count, ChipsTop, ChipsTop + 50, 3, 3);
                    SoftShapes.Pill(button.image);
                    var label = button.GetComponentInChildren<Text>();
                    label.text = PremiumCatalog.SpeciesPlural(species[i]);
                    FitText(label, 14, 20);
                    chips.Add((button, button.image, label));
                }
            }

            private void DrawShelf()
            {
                if (catalog == null)
                    return;
                while (cards.Count < shown.Count)
                {
                    var index = cards.Count;
                    cards.Add(new OfferCard(shelfContent, () => Open(index), portrait));
                }

                for (var i = 0; i < cards.Count; i++)
                {
                    var has = i < shown.Count;
                    cards[i].Root.gameObject.SetActive(has);
                    if (!has)
                        continue;
                    var column = i % 2;
                    var top = i / 2 * (CardHeight + CardGap) + 6;
                    PlaceFromTop(cards[i].Root, column * 0.5f, column * 0.5f + 0.5f, top, top + CardHeight, column == 0 ? 3 : CardGap / 2,
                        column == 0 ? CardGap / 2 : 3);
                    cards[i].Show(shown[i], PremiumCatalog.Ownership(owned, shown[i], catalog), ShelfTints[(int)shown[i].Shelf]);
                }

                var rows = (shown.Count + 1) / 2;
                shelfContent.sizeDelta = new Vector2(0, rows * (CardHeight + CardGap) + 12);
            }
        }

        // One card on a shelf: the art on a pastel ground with an optional tag, then the name, a line and the price.
        private sealed class OfferCard
        {
            private readonly Image ground;
            private readonly OfferArt art;
            private readonly Text title, line, price, tag;
            private readonly Image pricePill, tagPill, ownedMark;

            public RectTransform Root { get; }

            public OfferCard(RectTransform parent, Action open, Func<PetBreed, PetAccessory, Outfit, Sprite> portrait)
            {
                Root = Box("Offer", parent, new Vector2(0, 1), new Vector2(0.5f, 1), Vector2.zero, Vector2.zero);
                var surface = Card(Root, Paper, Px(28), 0);
                Chunky(surface.gameObject, WithAlpha(ShadowInk, 0.1f), 10);
                surface.raycastTarget = true;
                var button = Root.gameObject.AddComponent<Button>();
                button.targetGraphic = surface;
                button.colors = Pressable();
                button.onClick.AddListener(Clicked);
                button.onClick.AddListener(() => open());

                var holder = Box("Art", Root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(holder, 0, 1, 10, 186, 10, 10);
                ground = Surface(holder, Mint);
                SoftShapes.Radius(ground, Px(22));
                art = new OfferArt(holder, portrait);

                tagPill = Surface(Box("Tag", holder, new Vector2(0, 1), new Vector2(0, 1), new Vector2(8, -40), new Vector2(150, -8)), Paper);
                SoftShapes.Pill(tagPill);
                tag = Label("Text", tagPill.transform, "", 16, BlushInk, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero,
                    FontStyle.Bold);
                FitText(tag, 11, 16);
                ownedMark = Surface(Box("Owned", holder, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-44, -44), new Vector2(-8, -8)), Fern);
                SoftShapes.Disc(ownedMark);
                IconAt("Check", ownedMark.transform, "Check", Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, 22);

                // The name, centred, and a candy price button under it; the line is on the item's page.
                title = Label("Title", Root, "", 26, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                SetRole(title, TextRole.Heading);
                FitText(title, 17, 26);
                PlaceFromTop(title.rectTransform, 0, 1, 192, 226, 12, 12);
                line = Label("Line", Root, "", 18, Secondary, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero);
                line.gameObject.SetActive(false);
                var pill = Box("Price", Root, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-96, -278), new Vector2(96, -230));
                pricePill = Surface(pill, Candy);
                SoftShapes.Pill(pricePill);
                price = Label("Text", pill, "", 28, Color.white, TextAnchor.MiddleCenter, new Vector2(10, 0), Vector2.one, new Vector2(-10, 0),
                    FontStyle.Bold);
                SetRole(price, TextRole.Heading);
                FitText(price, 18, 28);
            }

            public void Show(PremiumOffer offer, ShopOwnership ownership, Color tint)
            {
                ground.color = tint;
                art.Show(offer, false);
                title.text = offer.Title;
                line.text = offer.Line;
                tagPill.gameObject.SetActive(offer.Tag != null && ownership == ShopOwnership.NotOwned);
                tag.text = offer.Tag ?? string.Empty;
                ownedMark.gameObject.SetActive(ownership != ShopOwnership.NotOwned);
                var mine = ownership != ShopOwnership.NotOwned;
                price.text = ownership == ShopOwnership.Included ? "Included" : mine ? offer.Billing == ShopBilling.Monthly ? "Active" : "Owned"
                    : offer.PriceLine;
                pricePill.color = mine ? FernSoft : Candy;
                price.color = mine ? FernDeep : Color.white;
                Chunky(pricePill.gameObject, mine ? WithAlpha(FernDeep, 0.25f) : CandyEdge, 6);
            }
        }

        // An item's own page: a big picture, its name, what is inside, and one button.
        private sealed class OfferPage
        {
            private const int MaxRows = PremiumCatalog.MaxInside;
            private readonly Image ground;
            private readonly OfferArt art;
            private readonly Text title, line, tag, note, buttonLabel;
            private readonly Image tagPill;
            private readonly Text[] rows = new Text[MaxRows];
            private readonly Image[] ticks = new Image[MaxRows];
            private readonly Button action;

            public GameObject Root { get; }
            public PremiumOffer Offer { get; private set; }

            public OfferPage(RectTransform content, Action back, Action buy, Func<PetBreed, PetAccessory, Outfit, Sprite> portrait)
            {
                var root = Box("Premium Item", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                Root = root.gameObject;
                var backButton = ActionButton("Back to shelf", root, 0, 0.3f, 0, 0, back, Mist, Ink);
                backButton.GetComponentInChildren<Text>().text = "Back";
                PlaceFromTop((RectTransform)backButton.transform, 0, 0.3f, 82, 136, 3, 3);
                SoftShapes.Pill(backButton.image);

                var holder = Box("Big Art", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(holder, 0, 1, 150, 456, 3, 3);
                ground = Surface(holder, Mint);
                SoftShapes.Radius(ground, Px(22));
                art = new OfferArt(holder, portrait);
                tagPill = Surface(Box("Tag", holder, new Vector2(0, 1), new Vector2(0, 1), new Vector2(14, -58), new Vector2(214, -14)), Paper);
                SoftShapes.Pill(tagPill);
                tag = Label("Text", tagPill.transform, "", 20, BlushInk, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero,
                    FontStyle.Bold);
                FitText(tag, 13, 20);

                title = Label("Title", root, "", 36, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                FitText(title, 22, 36);
                PlaceFromTop(title.rectTransform, 0, 1, 470, 520, 6, 6);
                line = Label("Line", root, "", 21, Secondary, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero);
                FitText(line, 15, 21);
                PlaceFromTop(line.rectTransform, 0, 1, 520, 552, 6, 6);
                for (var i = 0; i < MaxRows; i++)
                {
                    var top = 568 + i * 48;
                    var tick = Box("Tick " + i, root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                    PlaceFromTop(tick, 0, 0, top + 8, top + 40, 6, -38);
                    ticks[i] = Surface(tick, FernSoft);
                    SoftShapes.Disc(ticks[i]);
                    IconAt("Check", tick, "Check", FernDeep, new Vector2(0.5f, 0.5f), Vector2.zero, 20);
                    rows[i] = Label("Row " + i, root, "", 21, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero);
                    FitText(rows[i], 14, 21);
                    PlaceFromTop(rows[i].rectTransform, 0, 1, top, top + 48, 56, 6);
                }

                action = ActionButton("Get it", root, 0, 1, 0, 0, buy, Candy, Color.white);
                PlaceFromTop((RectTransform)action.transform, 0, 1, 822, 898, 3, 3);
                SoftShapes.Pill(action.image);
                buttonLabel = action.GetComponentInChildren<Text>();
                FitText(buttonLabel, 18, 27);
                note = Label("Note", root, "", 17, Secondary, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero);
                FitText(note, 13, 17);
                PlaceFromTop(note.rectTransform, 0, 1, 904, 958, 6, 6);
                Root.SetActive(false);
            }

            public void Show(PremiumOffer offer, IEntitlements owned, PetCatalog catalog, IPlaytestUnlocks playtest, Color tint)
            {
                Offer = offer;
                var testBuild = playtest != null;
                var ownership = PremiumCatalog.Ownership(owned, offer, catalog);
                ground.color = tint;
                art.Show(offer, true);
                title.text = offer.Title;
                line.text = offer.Line;
                // A saving matters only before it is bought, as on the card.
                tagPill.gameObject.SetActive(offer.Tag != null && ownership == ShopOwnership.NotOwned);
                tag.text = offer.Tag ?? string.Empty;
                for (var i = 0; i < MaxRows; i++)
                {
                    var has = i < offer.Inside.Count;
                    rows[i].gameObject.SetActive(has);
                    ticks[i].gameObject.SetActive(has);
                    rows[i].text = has ? offer.Inside[i] : string.Empty;
                }

                var monthly = offer.Billing == ShopBilling.Monthly;
                var included = PremiumCatalog.IncludedIn(owned, offer, catalog);
                switch (ownership)
                {
                    case ShopOwnership.Owned:
                        buttonLabel.text = testBuild && playtest.Owns(offer.ProductId) ? "Remove (test)" : monthly ? "Active" : "Owned";
                        break;
                    case ShopOwnership.Included:
                        buttonLabel.text = "In your " + (included?.Title ?? "earlier purchase");
                        break;
                    default:
                        buttonLabel.text = (monthly ? "Start plan · " : "Get it · ") + offer.PriceLine;
                        break;
                }

                var mine = ownership != ShopOwnership.NotOwned;
                action.image.color = mine ? FernSoft : Candy;
                Chunky(action.gameObject, mine ? WithAlpha(FernDeep, 0.25f) : CandyEdge, 8);
                buttonLabel.color = mine ? FernDeep : Color.white;
                note.text = mine
                    ? monthly ? "Manage or cancel the plan in the app store." : "Yours to keep, on this account."
                    : testBuild ? "Test build: this adds it for free so you can try it."
                    : "Checkout opens when BAIby is in the app stores. Nothing is charged here.";
            }
        }

        // The art for a card or a page, drawn from the game's own pictures: helper machines, breed portraits, outfit
        // colours, room paintings. A pool of frames is reused; each frame can crop a picture to fill it or fit it whole.
        private sealed class OfferArt
        {
            private const string MachineArt = "BAIby/Pets/Helpers/";
            private static readonly Dictionary<string, Sprite> Machines = new Dictionary<string, Sprite>();

            private readonly RectTransform area;
            private readonly Func<PetBreed, PetAccessory, Outfit, Sprite> portrait;
            private readonly List<(RectTransform Frame, Image Image, AspectRatioFitter Fit)> frames =
                new List<(RectTransform, Image, AspectRatioFitter)>();
            private int used;

            public OfferArt(RectTransform holder, Func<PetBreed, PetAccessory, Outfit, Sprite> portrait)
            {
                this.portrait = portrait;
                area = Box("Pictures", holder, Vector2.zero, Vector2.one, new Vector2(8, 8), new Vector2(-8, -8));
            }

            public void Show(PremiumOffer offer, bool big)
            {
                used = 0;
                switch (offer.Art)
                {
                    case ShopArt.Helper:
                        DrawHelpers(offer);
                        break;
                    case ShopArt.Breed:
                        Fit(portrait(offer.Breeds[0], PetAccessory.None, Outfit.Sage), 0.08f, 0.02f, 0.92f, 0.98f);
                        break;
                    case ShopArt.Breeds:
                        DrawBreeds(offer);
                        break;
                    case ShopArt.Outfits:
                        DrawSwatches(offer.Outfits, 0.14f, 0.86f, big);
                        break;
                    case ShopArt.PetWear:
                        Fit(portrait(PetBreed.DomesticShorthair, PetAccessory.Bandana, Outfit.Butter), 0.02f, 0.02f, 0.62f, 0.98f);
                        DrawSwatches(offer.Outfits, 0.62f, 0.98f, big, true);
                        break;
                    case ShopArt.Room:
                        Cover(Room(offer.Rooms[0]), 0, 0, 1, 1);
                        break;
                    case ShopArt.Rooms:
                        for (var i = 0; i < offer.Rooms.Count; i++)
                            Cover(Room(offer.Rooms[i]), i / (float)offer.Rooms.Count + (i > 0 ? 0.01f : 0), 0,
                                (i + 1) / (float)offer.Rooms.Count - (i + 1 < offer.Rooms.Count ? 0.01f : 0), 1);
                        break;
                    case ShopArt.Founder:
                        Cover(Room(offer.Rooms.Count > 0 ? offer.Rooms[0] : NurseryTheme.GoldenHour), 0, 0, 1, 1);
                        Disc(EnergyRing, 0.5f, 0.5f, big ? 110 : 64);
                        Icon("Star", Color.white, 0.5f, 0.5f, big ? 64 : 38);
                        break;
                    case ShopArt.Slots:
                        Disc(Paper, 0.5f, 0.5f, big ? 180 : 110);
                        Icon("HomeAdd", FernDeep, 0.5f, 0.5f, big ? 100 : 60);
                        break;
                    case ShopArt.Tricks:
                        // A free breed of the species, with a star for the show.
                        if (offer.Breeds.Count > 0)
                            Fit(portrait(offer.Breeds[0], PetAccessory.None, Outfit.Sage), 0.04f, 0.02f, 0.78f, 0.98f);
                        Disc(EnergyRing, 0.8f, 0.72f, big ? 96 : 58);
                        Icon("Star", Color.white, 0.8f, 0.72f, big ? 58 : 34);
                        Disc(Paper, 0.84f, 0.3f, big ? 76 : 46);
                        Icon("Paw", FernDeep, 0.84f, 0.3f, big ? 46 : 28);
                        break;
                }

                for (var i = used; i < frames.Count; i++)
                    frames[i].Frame.gameObject.SetActive(false);
            }

            private void DrawHelpers(PremiumOffer offer)
            {
                if (offer.Helper is HelperKind kind)
                {
                    Machine(kind, 0.15f, 0.04f, 0.85f, 0.96f);
                    return;
                }

                // The set: the three machines side by side.
                Machine(HelperKind.Play, 0, 0.06f, 0.36f, 0.62f);
                Machine(HelperKind.Feeder, 0.3f, 0.04f, 0.7f, 0.96f);
                Machine(HelperKind.Tidy, 0.66f, 0.06f, 1, 0.5f);
            }

            private void Machine(HelperKind kind, float left, float bottom, float right, float top)
            {
                switch (kind)
                {
                    case HelperKind.Feeder:
                        Fit(Load("FeederBody"), left, bottom, right, top);
                        Fit(Load("FeederGlass"), left, bottom, right, top);
                        break;
                    case HelperKind.Play:
                        Fit(Load("Launcher"), left, bottom, right, top);
                        break;
                    case HelperKind.Tidy:
                        Fit(Load("TidyBot"), left, bottom, right, top);
                        break;
                    default:
                        Fit(Load("Bed"), left, bottom, right, top);
                        break;
                }
            }

            // A few breeds, the middle one bigger: from different species when the pack spans them.
            private void DrawBreeds(PremiumOffer offer)
            {
                var picked = new List<PetBreed>();
                var mixed = offer.Species == null;
                foreach (var breed in offer.Breeds)
                {
                    if (picked.Count == 3)
                        break;
                    var kind = PetIds.SpeciesOf(breed);
                    if (mixed && (kind == Species.Fish || picked.Exists(other => PetIds.SpeciesOf(other) == kind)))
                        continue;
                    picked.Add(breed);
                }

                if (picked.Count >= 3)
                    Fit(portrait(picked[1], PetAccessory.None, Outfit.Sage), 0, 0.04f, 0.46f, 0.78f);
                if (picked.Count >= 3)
                    Fit(portrait(picked[2], PetAccessory.None, Outfit.Sage), 0.54f, 0.04f, 1, 0.78f);
                if (picked.Count > 0)
                    Fit(portrait(picked[0], PetAccessory.None, Outfit.Sage), 0.2f, 0.02f, 0.8f, 0.98f);
            }

            // Round colour swatches: each outfit's trim colour inside a ring of its main colour.
            private void DrawSwatches(IReadOnlyList<Outfit> outfits, float left, float right, bool big, bool column = false)
            {
                var count = outfits.Count;
                var size = big ? 96f : 58f;
                for (var i = 0; i < count; i++)
                {
                    float x, y;
                    if (column)
                    {
                        x = (left + right) / 2;
                        y = 0.8f - i * (0.6f / Mathf.Max(1, count - 1));
                    }
                    else
                    {
                        var perRow = count > 3 ? 2 : count;
                        var row = i / perRow;
                        var at = i % perRow;
                        x = left + (right - left) * (at + 0.5f) / perRow;
                        y = count > 3 ? (row == 0 ? 0.72f : 0.28f) : 0.5f;
                    }

                    Disc(ToColor(AppearancePalette.OutfitMain(outfits[i], SageMain)), x, y, size + 14);
                    Disc(ToColor(AppearancePalette.OutfitAccent(outfits[i], SageAccent)), x, y, size);
                }
            }

            private static Sprite Room(NurseryTheme theme)
            {
                var name = NurseryVisuals.ThemeArtName(theme);
                return name == null ? null : Resources.Load<Sprite>("BAIby/Nursery/" + name);
            }

            // A helper machine's picture, loaded once.
            internal static Sprite Load(string name)
            {
                if (Machines.TryGetValue(name, out var cached) && cached != null)
                    return cached;
                Sprite sprite = null;
                var asset = Resources.Load<TextAsset>(MachineArt + name);
                if (asset != null)
                {
                    var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false) { name = "Shop " + name };
                    if (ImageConversion.LoadImage(texture, asset.bytes, true))
                    {
                        texture.filterMode = FilterMode.Bilinear;
                        texture.wrapMode = TextureWrapMode.Clamp;
                        sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100);
                    }
                    else
                    {
                        UnityEngine.Object.Destroy(texture);
                    }

                    Resources.UnloadAsset(asset);
                }

                Machines[name] = sprite;
                return sprite;
            }

            private (RectTransform Frame, Image Image, AspectRatioFitter Fit) Next(float left, float bottom, float right, float top)
            {
                if (used == frames.Count)
                {
                    var frame = Box("Frame", area, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                    frame.gameObject.AddComponent<RectMask2D>();
                    var picture = Box("Picture", frame, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                    var image = Surface(picture, Color.white);
                    var fitter = picture.gameObject.AddComponent<AspectRatioFitter>();
                    frames.Add((frame, image, fitter));
                }

                var next = frames[used++];
                next.Frame.gameObject.SetActive(true);
                next.Frame.SetAsLastSibling();
                next.Frame.anchorMin = new Vector2(left, bottom);
                next.Frame.anchorMax = new Vector2(right, top);
                next.Frame.offsetMin = next.Frame.offsetMax = Vector2.zero;
                next.Image.rectTransform.anchorMin = Vector2.zero;
                next.Image.rectTransform.anchorMax = Vector2.one;
                next.Image.rectTransform.offsetMin = next.Image.rectTransform.offsetMax = Vector2.zero;
                next.Image.sprite = null;
                next.Image.color = Color.white;
                next.Image.material = null;
                next.Image.type = Image.Type.Simple;
                next.Fit.enabled = false;
                return next;
            }

            // A picture whole, inside its box.
            private void Fit(Sprite sprite, float left, float bottom, float right, float top)
            {
                var frame = Next(left, bottom, right, top);
                frame.Image.sprite = sprite;
                frame.Image.preserveAspect = true;
                frame.Image.enabled = sprite != null;
            }

            // A picture cropped to fill its box (a room's painting).
            private void Cover(Sprite sprite, float left, float bottom, float right, float top)
            {
                var frame = Next(left, bottom, right, top);
                frame.Image.sprite = sprite;
                frame.Image.preserveAspect = false;
                frame.Image.enabled = sprite != null;
                if (sprite == null)
                    return;
                frame.Fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                frame.Fit.aspectRatio = sprite.rect.width / Mathf.Max(1, sprite.rect.height);
                frame.Fit.enabled = true;
            }

            private void Disc(Color color, float x, float y, float size)
            {
                var frame = Next(x, y, x, y);
                frame.Frame.offsetMin = -Vector2.one * size / 2;
                frame.Frame.offsetMax = Vector2.one * size / 2;
                frame.Image.color = color;
                frame.Image.preserveAspect = false;
                frame.Image.enabled = true;
                SoftShapes.Disc(frame.Image);
            }

            private void Icon(string name, Color color, float x, float y, float size)
            {
                var frame = Next(x, y, x, y);
                frame.Frame.offsetMin = -Vector2.one * size / 2;
                frame.Frame.offsetMax = Vector2.one * size / 2;
                frame.Image.sprite = NurseryPreview.Icon(name);
                frame.Image.color = color;
                frame.Image.preserveAspect = true;
                frame.Image.enabled = frame.Image.sprite != null;
            }
        }
    }
}
