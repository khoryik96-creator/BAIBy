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
    // The grown-ups' shop on screen (docs/monetization.md): a page with a named tab for each shelf and two cards to a row,
    // and a sheet for the item a card opens. Every card shows the real thing: the helper's machine, the breed's portrait,
    // the outfits in their colours, the room's painting.
    public sealed partial class NurseryPreview
    {
        private sealed class PremiumPanel
        {
            private const float TabsHeight = 112;
            public const float HeaderHeight = PageHead.Bottom + TabsHeight + 22;
            private const float CardGap = 26;

            // Four shelves. What is for rabbits, hamsters and fish is one card each, which opens a shelf of its own.
            private static readonly (string Name, string Label, string Icon)[] Shelves =
            {
                ("Pets Shelf Tab", "Pets", "Paw"), ("Wear Shelf Tab", "Wear", "Style"), ("Helpers Shelf Tab", "Helpers", "Robot"), ("Rooms Shelf Tab", "Home", "Home")
            };

            private readonly Page page;
            private readonly PageHead head;
            private readonly TabBar tabs;
            private readonly Text note;
            private readonly Action<PremiumOffer> open;
            private readonly Func<PetBreed, PetAccessory, Outfit, PetPicture> portrait;
            private readonly Func<PremiumOffer, string> priceOf, tagOf;
            private readonly Func<string> priceNote;
            private readonly List<OfferCard> cards = new List<OfferCard>();
            private readonly Text prices;
            private readonly Func<bool> babies;
            private IEntitlements owned;
            private PetCatalog catalog;
            private IReadOnlyList<PremiumOffer> shown = Array.Empty<PremiumOffer>();
            private int shelf;
            // The one species on show, when its card was opened.
            private Species? only;
            // The widest card, on top of its shelf.
            private OfferCard front;
            private PremiumOffer inFront;

            public GameObject Root => page.Root;
            public Button Close => head.Close;
            public Text Feedback => page.Feedback;
            // Whether the shelf on screen shows any price.
            public bool HasPrices { get; private set; }

            // A price or a tag is null while the store hasn't said.
            public PremiumPanel(Page page, Action close, Action<PremiumOffer> open, Func<bool> babies,
                Func<PetBreed, PetAccessory, Outfit, PetPicture> portrait, Func<PremiumOffer, string> priceOf,
                Func<PremiumOffer, string> tagOf, Func<string> priceNote)
            {
                this.page = page;
                this.open = open;
                this.babies = babies;
                this.portrait = portrait;
                this.priceOf = priceOf;
                this.tagOf = tagOf;
                this.priceNote = priceNote;
                page.SetFoot(48);
                head = new PageHead("Premium Heading", page.Header, "Close premium", close, null);
                head.Title.text = "Grown-ups' shop";
                head.Show();
                tabs = new TabBar("Premium Tabs", page.Header, Shelves, index =>
                {
                    Clicked();
                    ShowShelf(index);
                }, 25);
                tabs.PlaceInHeader(PageHead.Bottom, TabsHeight);
                note = SheetNote("Premium Note", page.Content, 6, 50);
                prices = SheetNote("Price Note", page.Content, 0, 44);
                prices.alignment = TextAnchor.MiddleCenter;
            }

            // From one species' shelf back to all of them; false when there is nothing to go back to.
            public bool LeaveSpecies()
            {
                if (!only.HasValue)
                    return false;
                ShowShelf(0);
                return true;
            }

            // The next Show opens on this shelf.
            public void Aim(ShopShelf target, Species? species) => shelf = target == ShopShelf.Pets ? 0 : target == ShopShelf.Looks ? 1 : target == ShopShelf.Helpers ? 2 : 3;

            public void Show(IEntitlements owned, PetCatalog catalog)
            {
                this.owned = owned;
                this.catalog = catalog;
                ShowShelf(shelf);
            }

            // After a grant, a removal or a restore.
            public void Refresh(IEntitlements owned)
            {
                this.owned = owned;
                DrawShelf();
            }

            public void Tick() => page.Tick();

            // A species with a pack opens from its card.
            private void Tap(PremiumOffer offer)
            {
                if (!only.HasValue && offer.Shelf == ShopShelf.Pets && offer.Art == ShopArt.Breeds && offer.Species is Species kind)
                {
                    Clicked();
                    ShowShelf(0, kind);
                }
                else
                {
                    open(offer);
                }
            }

            private void ShowShelf(int index, Species? kind = null)
            {
                shelf = Mathf.Clamp(index, 0, Shelves.Length - 1);
                only = kind;
                Feedback.text = string.Empty;
                tabs.Show(shelf);
                tabs.Root.gameObject.SetActive(!kind.HasValue);
                page.SetHeader(kind.HasValue ? PageHead.Bottom : HeaderHeight);
                head.Title.text = kind.HasValue ? PremiumCatalog.SpeciesPlural(kind.Value) : "Grown-ups' shop";
                note.text = shelf == 2 ? "Monthly plans. Stop any time in the app store." : string.Empty;
                var offers = new List<PremiumOffer>();
                if (kind.HasValue)
                {
                    offers.AddRange(PremiumCatalog.Shelf(catalog, ShopShelf.Pets, kind));
                }
                else if (shelf == 0)
                {
                    // Cats and dogs, then a card for each of the others.
                    foreach (var offer in PremiumCatalog.Shelf(catalog, ShopShelf.Pets))
                        if (offer.Art == ShopArt.Food || offer.Art == ShopArt.Tricks || offer.Art == ShopArt.Breeds)
                            offers.Add(offer);
                }
                else if (shelf == 1)
                {
                    // Hats for everyone, then what is worn round a neck. What dresses a baby is with the rooms.
                    foreach (var offer in PremiumCatalog.Shelf(catalog, ShopShelf.Looks))
                        if (offer.Art != ShopArt.Outfits)
                            offers.Add(offer);
                    offers.Sort((a, b) => (a.Art == ShopArt.Hats ? 0 : 1).CompareTo(b.Art == ShopArt.Hats ? 0 : 1));
                }
                else if (shelf == 2)
                {
                    offers.AddRange(PremiumCatalog.Shelf(catalog, ShopShelf.Bundles));
                    offers.RemoveAll(offer => offer.Billing != ShopBilling.Monthly);
                    offers.AddRange(PremiumCatalog.Shelf(catalog, ShopShelf.Helpers));
                }
                else
                {
                    offers.AddRange(PremiumCatalog.Shelf(catalog, ShopShelf.Rooms));
                    // What dresses a baby, the Founder pack too, only for a home that has one.
                    foreach (var offer in PremiumCatalog.Shelf(catalog, ShopShelf.Bundles))
                        if (offer.Billing != ShopBilling.Monthly && (offer.Art != ShopArt.Founder || babies()))
                            offers.Add(offer);
                    foreach (var offer in PremiumCatalog.Shelf(catalog, ShopShelf.Looks))
                        if (offer.Art == ShopArt.Outfits && babies())
                            offers.Add(offer);
                }

                inFront = offers.Count > 0 ? offers[0] : null;
                if (inFront != null)
                    offers.RemoveAt(0);
                shown = offers;
                page.ScrollToTop();
                DrawShelf();
            }

            private void DrawShelf()
            {
                if (catalog == null)
                    return;
                while (cards.Count < shown.Count)
                {
                    var index = cards.Count;
                    cards.Add(new OfferCard(page.Content, () => Tap(shown[index]), portrait, false));
                }

                front ??= new OfferCard(page.Content, () => Tap(inFront), portrait, true);
                var top = shelf == 2 ? 70f : 26f;
                HasPrices = false;
                front.Root.gameObject.SetActive(inFront != null);
                if (inFront != null)
                {
                    PlaceFromTop(front.Root, 0, 1, top, top + OfferCard.WideHeight, 3, 3);
                    Fill(front, inFront);
                    top += OfferCard.WideHeight + CardGap;
                }

                for (var i = 0; i < cards.Count; i++)
                {
                    cards[i].Root.gameObject.SetActive(i < shown.Count);
                    if (i >= shown.Count)
                        continue;
                    var left = i % 2 == 0;
                    var from = top + i / 2 * (OfferCard.Height + CardGap);
                    PlaceFromTop(cards[i].Root, left ? 0 : 0.5f, left ? 0.5f : 1, from, from + OfferCard.Height, left ? 0 : 11, left ? 11 : 0);
                    Fill(cards[i], shown[i]);
                }

                prices.text = priceNote();

                var end = top + (shown.Count + 1) / 2 * (OfferCard.Height + CardGap) + 4;
                PlaceFromTop(prices.rectTransform, 0, 1, end, end + 44);
                page.SetHeight(end + 44);
            }

            private void Fill(OfferCard card, PremiumOffer offer)
            {
                var price = priceOf(offer);
                HasPrices |= price != null;
                // A card that leads on to a shelf names the species, and has no price of its own.
                var leads = !only.HasValue && offer.Shelf == ShopShelf.Pets && offer.Art == ShopArt.Breeds && offer.Species.HasValue;
                card.Show(offer, leads ? PremiumCatalog.SpeciesPlural(offer.Species.Value) : offer.Title, PremiumCatalog.Ownership(owned, offer, catalog), price,
                    leads ? null : tagOf(offer), leads);
            }
        }

        // A soft ground of its shelf's own colour behind what a card shows.
        private static Color ShelfTint(ShopShelf shelf)
        {
            switch (shelf)
            {
                case ShopShelf.Helpers: return Mint;
                case ShopShelf.Pets: return Peach;
                case ShopShelf.Looks: return Lilac;
                case ShopShelf.Rooms: return Sky;
                default: return Butter;
            }
        }

        // One card on a shelf: what it is, its name and its price, with a tag for a saving or something new.
        private sealed class OfferCard
        {
            public const float Height = 326, WideHeight = 320;
            private const float Inset = 15;

            private readonly Button button;
            private readonly Image ground;
            private readonly OfferArt art;
            private readonly Text title;
            private readonly PriceTag price;
            private readonly (Image Ground, Text Label, Image Star) tag;
            private readonly Glitter glitter;
            private readonly float nameTop;

            public RectTransform Root { get; }

            // wide: as wide as the page, with its words beside the picture.
            public OfferCard(RectTransform parent, Action open, Func<PetBreed, PetAccessory, Outfit, PetPicture> portrait, bool wide)
            {
                var size = wide ? new Vector2(350, WideHeight - 2 * Inset) : new Vector2((StackWidth - 22) / 2 - 2 * Inset, 194);
                button = ActionButton("Offer", parent, 0, 1, 0, 0, open, Paper, Ink);
                SoftShapes.Radius(button.image, Px(20));
                Root = (RectTransform)button.transform;
                var holder = Box("Offer Picture", Root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(holder, 0, wide ? 0 : 1, Inset, Inset + size.y, Inset, wide ? -Inset - size.x : Inset);
                ground = Surface(holder, Mint);
                SoftShapes.Radius(ground, Px(13));
                art = new OfferArt(holder, size, Px(13), 0, portrait);
                title = button.GetComponentInChildren<Text>();
                FitText(title, 23, wide ? 42 : 30);
                nameTop = wide ? 0 : Inset + size.y;
                if (wide)
                {
                    title.horizontalOverflow = HorizontalWrapMode.Wrap;
                    PlaceFromTop(title.rectTransform, 0, 1, 50, 170, size.x + 2 * Inset + 6, 14);
                }
                else
                {
                    PlaceFromTop(title.rectTransform, 0, 1, nameTop + 6, nameTop + 48, 10, 10);
                }

                // (on a wide card, over the words)
                var side = Root;
                if (wide)
                {
                    side = Box("Words", Root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                    PlaceFromTop(side, 0, 1, 0, WideHeight, size.x + 2 * Inset + 6, 14);
                }

                price = new PriceTag("Price", side, new Vector2(0.5f, 0), new Vector2(0, wide ? 96 : 40));
                tag = Tag("Offer Tag", side, "Offer Tag Label");
                glitter = ground.gameObject.AddComponent<Glitter>();
            }

            public void Show(PremiumOffer offer, string name, ShopOwnership ownership, string cost, string note, bool leads)
            {
                Root.name = "Offer " + offer.ProductId;
                var mine = ownership != ShopOwnership.NotOwned;
                button.image.color = mine ? FernSoft : Paper;
                // The pellets' cards wear their own colours all over: royal purple and gold, special sea blue.
                var pellets = HouseholdSession.PelletsIn(offer.ProductId);
                ground.color = pellets == PetFood.Royal ? Royal : pellets == PetFood.Special ? Ocean : ShelfTint(offer.Shelf);
                PelletCard(button.image, pellets ?? PetFood.Everyday, pellets == PetFood.Royal ? 5 : 4);
                glitter.Shown = pellets == PetFood.Royal;
                art.Show(offer, false);
                title.text = name;
                // A name alone stands in the middle of its place.
                if (nameTop > 0)
                    PlaceFromTop(title.rectTransform, 0, 1, nameTop + (leads && !mine ? 30 : 6), nameTop + (leads && !mine ? 82 : 48), 10, 10);
                // A saving matters only before it is bought.
                ShowTag(tag, mine ? null : note, Honey);
                price.Root.SetActive(!leads || mine);
                if (mine)
                    price.Show("Tick", ownership == ShopOwnership.Included ? "Included"
                        : offer.Billing == ShopBilling.Monthly ? "Active" : "Yours", Paper);
                else
                    price.Show(null, cost ?? "…", cost != null ? Fern : Paper);
            }
        }

        // An item's own sheet: a big picture, what is inside, and one button.
        private sealed class OfferSheet
        {
            private const float PictureTop = 96;
            private const float LineTop = PictureTop + 312;
            private const float RowsTop = LineTop + 50;
            private const float RowHeight = 50;
            private const float ButtonHeight = 92;
            private static readonly Vector2 PictureSize = new Vector2(720 - 2 * SheetPad, 296);

            private readonly RectTransform content;
            private readonly Image ground;
            private readonly OfferArt art;
            private readonly Text title, line, buttonLabel;
            private readonly Text[] rows = new Text[PremiumCatalog.MaxInside];
            private readonly Image[] ticks = new Image[PremiumCatalog.MaxInside];
            private readonly Button action;
            private readonly (Image Ground, Text Label, Image Star) tag;
            private readonly Glitter glitter;

            public GameObject Root { get; }
            public Button Close { get; }
            public Text Feedback { get; }
            public PremiumOffer Offer { get; private set; }

            public OfferSheet(RectTransform content, Action close, Action<PremiumOffer> buy,
                Func<PetBreed, PetAccessory, Outfit, PetPicture> portrait)
            {
                this.content = content;
                Root = content.parent.gameObject;
                (title, Close) = SheetTitle("Offer Heading", content, "", "Back to shelf", close);
                var holder = Box("Big Art", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(holder, 0, 1, PictureTop, PictureTop + PictureSize.y);
                ground = Surface(holder, Mint);
                SoftShapes.Radius(ground, Px(20));
                Edge(ground);
                art = new OfferArt(holder, PictureSize, Px(20), Px(2.5f) - 0.6f, portrait);
                glitter = ground.gameObject.AddComponent<Glitter>();
                tag = Tag("Offer Sheet Tag", holder, "Offer Sheet Tag Label");
                line = SheetNote("Offer Line", content, LineTop, LineTop + 44);
                for (var i = 0; i < rows.Length; i++)
                {
                    var top = RowsTop + i * RowHeight;
                    ticks[i] = ArtAt("Offer Tick " + i, content, "Tick", new Vector2(0, 1), new Vector2(22, -top - RowHeight / 2), 38);
                    rows[i] = Label("Offer Row " + i, content, "", 27, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero);
                    FitText(rows[i], 20, 27);
                    PlaceFromTop(rows[i].rectTransform, 0, 1, top, top + RowHeight, 56, 4);
                }

                action = ActionButton("Get it", content, 0, 1, 0, 0, () => buy(Offer), Fern, Ink);
                buttonLabel = action.GetComponentInChildren<Text>();
                FitText(buttonLabel, 26, 36);
                Feedback = SheetNote("Offer Feedback", content, 0, 60);
                Feedback.alignment = TextAnchor.MiddleCenter;
                Root.SetActive(false);
            }

            public void Show(PremiumOffer offer, IEntitlements owned, PetCatalog catalog, IPlaytestUnlocks playtest, Till till,
                string price, string note, bool canManagePlans, int royal)
            {
                Offer = offer;
                var ownership = PremiumCatalog.Ownership(owned, offer, catalog);
                var mine = ownership != ShopOwnership.NotOwned;
                var monthly = offer.Billing == ShopBilling.Monthly;
                title.text = offer.Title;
                Edge(ground);
                var pellets = HouseholdSession.PelletsIn(offer.ProductId);
                ground.color = ShelfTint(offer.Shelf);
                if (pellets.HasValue)
                    PelletCard(ground, pellets.Value, 0);
                glitter.Shown = pellets == PetFood.Royal;
                art.Show(offer, true);
                ShowTag(tag, mine ? null : note, Honey);
                line.text = offer.IsUsedUp && royal > 0 ? $"You have {royal} {(royal == 1 ? "bowl" : "bowls")} left." : offer.Line;
                for (var i = 0; i < rows.Length; i++)
                {
                    var has = i < offer.Inside.Count;
                    rows[i].gameObject.SetActive(has);
                    ticks[i].gameObject.SetActive(has);
                    rows[i].text = has ? offer.Inside[i] : string.Empty;
                }

                // A test build takes a test grant back; what a bundle holds, or a real purchase, stays.
                var removable = ownership == ShopOwnership.Owned && till == Till.Test && playtest.Owns(offer.ProductId);
                var manageable = ownership == ShopOwnership.Owned && monthly && till != Till.Test && canManagePlans;
                buttonLabel.text = !mine ? BuyWords(till, offer.Billing, price)
                    : ownership == ShopOwnership.Included
                        ? "In your " + HeldBy(owned, offer, catalog)
                        : removable ? "Remove (test)" : manageable ? "Manage plan" : monthly ? "Active" : "Yours";
                action.interactable = mine ? removable || manageable
                    : till != Till.Asking && till != Till.Paying && till != Till.Waiting;
                action.image.color = mine || !action.interactable ? Paper : Fern;
                Feedback.text = mine
                    ? monthly ? "Manage or stop the plan in the app store." : "Yours to keep, on this account."
                    : BuyNote(till, offer.Billing, price, PremiumCatalog.PlansPaidTwice(owned, offer, catalog));

                var from = RowsTop + offer.Inside.Count * RowHeight + 18;
                PlaceFromTop((RectTransform)action.transform, 0, 1, from, from + ButtonHeight);
                PlaceFromTop(Feedback.rectTransform, 0, 1, from + ButtonHeight + 16, from + ButtonHeight + 80);
                SetSheetHeight(content, from + ButtonHeight + 80);
            }

            private static string BuyWords(Till till, ShopBilling billing, string price)
            {
                switch (till)
                {
                    case Till.Asking: return "One moment…";
                    case Till.Closed: return "Try again";
                    case Till.Paying: return "Opening the app store…";
                    case Till.Waiting: return "Waiting for approval";
                    default: return (billing == ShopBilling.Monthly ? "Start plan · " : billing == ShopBilling.Bag ? "Get a bag · " : "Get it · ") + price;
                }
            }

            private static string BuyNote(Till till, ShopBilling billing, string price, IReadOnlyList<PremiumOffer> paidTwice)
            {
                switch (till)
                {
                    case Till.None: return "Checkout opens when BAIby is in the app stores. Nothing is charged here.";
                    case Till.Test: return "Test build: this adds it for free, so you can try it.";
                    case Till.Asking: return "Asking the app store for the price.";
                    case Till.Closed: return "The app store isn't answering. Is there a connection?";
                    case Till.Paying: return string.Empty;
                    case Till.Waiting: return "It arrives by itself once a grown-up approves it.";
                    default:
                        // A single plan inside a set goes on being charged until it is stopped by hand.
                        return paidTwice.Count == 1 ? $"Stop your {paidTwice[0].Title} plan in the app store too, or you pay for it twice."
                            : paidTwice.Count > 1 ? $"Stop your {paidTwice.Count} single plans in the app store too, or you pay for them twice."
                            : billing == ShopBilling.Bag ? "Paid for each bag. Bowls can't be restored on another phone."
                            : billing == ShopBilling.Monthly ? $"{price}, renewed every month until you stop it in the app store." : "Paid once, through your app store account.";
                }
            }
        }

        // What a card or a sheet shows, put together from the game's own pictures: helper machines, portraits, onesies and
        // rooms. A pool of pictures is laid out again for each item.
        private sealed class OfferArt
        {
            private readonly RectTransform area;
            private readonly Vector2 size;
            private readonly float corner;
            private readonly Func<PetBreed, PetAccessory, Outfit, PetPicture> portrait;
            private readonly List<(Image Picture, PictureShape Shape)> rooms = new List<(Image, PictureShape)>();
            private readonly List<Image> pictures = new List<Image>();
            private RectTransform roomLayer, pictureLayer;
            private int roomsUsed, used;

            // The size is that of the holder; rim is how thick its outline is.
            public OfferArt(RectTransform holder, Vector2 size, float radius, float rim,
                Func<PetBreed, PetAccessory, Outfit, PetPicture> portrait)
            {
                this.portrait = portrait;
                this.size = size - Vector2.one * 2 * rim;
                corner = radius - rim;
                area = Box("Pictures", holder, Vector2.zero, Vector2.one, new Vector2(rim, rim), new Vector2(-rim, -rim));
                roomLayer = Box("Rooms", area, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                pictureLayer = Box("Things", area, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            }

            public void Show(PremiumOffer offer, bool big)
            {
                roomsUsed = used = 0;
                switch (offer.Art)
                {
                    case ShopArt.Helper:
                        if (offer.Helper is HelperKind helper)
                        {
                            Machine(helper, 0.5f, 0.88f);
                        }
                        else
                        {
                            Machine(HelperKind.Play, big ? 0.24f : 0.2f, 0.52f);
                            Machine(HelperKind.Tidy, big ? 0.77f : 0.82f, 0.4f);
                            Machine(HelperKind.Feeder, 0.5f, 0.9f);
                        }

                        break;
                    case ShopArt.Breed:
                        Pet(offer.Breeds[0], PetAccessory.None, Outfit.Sage, 0.5f, 0.86f);
                        break;
                    case ShopArt.Breeds:
                        Breeds(offer);
                        break;
                    case ShopArt.Outfits:
                        // Hung in a row, one up and one down.
                        for (var i = 0; i < offer.Outfits.Count; i++)
                            Onesie(offer.Outfits[i], 0.5f + (i - (offer.Outfits.Count - 1) / 2f) * 0.215f, i % 2 == 0 ? 0.63f : 0.37f,
                                big ? 0.58f : 0.53f);
                        break;
                    case ShopArt.PetWear:
                        Pet(PetBreed.DomesticShorthair, PetAccessory.Bandana, Wear(offer, 0), 0.2f, 0.66f, 0.42f);
                        Pet(PetBreed.DomesticShorthair, PetAccessory.Bow, Wear(offer, 1), 0.8f, 0.66f, 0.42f);
                        Pet(PetBreed.DomesticShorthair, PetAccessory.Bandana, Wear(offer, 2), 0.5f, 0.88f, 0.5f);
                        break;
                    case ShopArt.Hats:
                        // One of them worn, the others beside it.
                        var wearer = offer.ProductId == CosmeticCatalog.PartyHats ? PetBreed.Corgi : offer.ProductId == CosmeticCatalog.MagicHats ? PetBreed.Tabby
                            : offer.ProductId == CosmeticCatalog.GardenHats ? PetBreed.HollandLop : PetBreed.Husky;
                        Pet(wearer, PetAccessory.None, Outfit.Sage, 0.34f, 0.66f, 0.6f, offer.Hats[0]);
                        for (var i = 1; i < offer.Hats.Count; i++)
                            Sticker(PetHats.ArtOf(offer.Hats[i]), 0.8f - (i == 2 ? 0.06f : 0), 1.08f - 0.29f * i, 0.32f);
                        break;
                    case ShopArt.Room:
                    case ShopArt.Rooms:
                        for (var i = 0; i < offer.Rooms.Count; i++)
                            Room(offer.Rooms[i], i, offer.Rooms.Count, big);
                        break;
                    case ShopArt.Founder:
                        Room(offer.Rooms.Count > 0 ? offer.Rooms[0] : NurseryTheme.GoldenHour, 0, 1, big);
                        Onesie(offer.Outfits.Count > 0 ? offer.Outfits[0] : Outfit.Sage, 0.5f, 0.46f, 0.76f);
                        Sticker("Medal", big ? 0.66f : 0.76f, 0.66f, 0.42f);
                        break;
                    case ShopArt.House:
                        View(PackedPictures.Load("House/Card"), 0, 1, new Vector2(0.52f, 0.5f));
                        Pet(PetBreed.Corgi, PetAccessory.None, Outfit.Sage, 0.3f, 0.5f, 0.3f);
                        Pet(PetBreed.DomesticShorthair, PetAccessory.None, Outfit.Sage, 0.52f, 0.54f, 0.3f);
                        Pet(PetBreed.HollandLop, PetAccessory.None, Outfit.Sage, 0.73f, 0.46f, 0.3f);
                        break;
                    case ShopArt.Food:
                        var royal = offer.ProductId == ProductIds.RoyalPellets;
                        Sticker(royal ? "RoyalBag" : "SpecialBag", big ? 0.38f : 0.36f, 0.53f, 0.9f);
                        Sticker(royal ? "RoyalBowl" : "SpecialBowl", big ? 0.62f : 0.68f, 0.33f, 0.56f);
                        break;
                    case ShopArt.Slots:
                        Sticker("House", 0.5f, 0.52f, 0.84f);
                        break;
                    case ShopArt.Tricks:
                        // A free breed of the species, with stars and music for the show.
                        if (offer.Breeds.Count > 0)
                            Pet(offer.Breeds[0], PetAccessory.None, Outfit.Sage, 0.5f, 0.86f);
                        Sticker("Star", big ? 0.7f : 0.82f, 0.72f, 0.36f);
                        Sticker("Star", big ? 0.77f : 0.9f, 0.36f, 0.2f);
                        Sticker("Music", big ? 0.29f : 0.17f, 0.64f, 0.34f);
                        break;
                }

                for (var i = roomsUsed; i < rooms.Count; i++)
                    rooms[i].Picture.gameObject.SetActive(false);
                for (var i = used; i < pictures.Count; i++)
                    pictures[i].gameObject.SetActive(false);
            }

            private static Outfit Wear(PremiumOffer offer, int index) => index < offer.Outfits.Count ? offer.Outfits[index] : Outfit.Sage;

            // A few breeds, the middle one in front: from different species when the pack spans them.
            private void Breeds(PremiumOffer offer)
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

                if (picked.Count == 3)
                {
                    Pet(picked[1], PetAccessory.None, Outfit.Sage, 0.2f, 0.62f, 0.42f);
                    Pet(picked[2], PetAccessory.None, Outfit.Sage, 0.8f, 0.62f, 0.42f);
                }

                if (picked.Count > 0)
                    Pet(picked[0], PetAccessory.None, Outfit.Sage, 0.5f, 0.84f, 0.5f);
            }

            // On the card's floor: its middle as a share of the width, how much of the height and the width it may take.
            private void Pet(PetBreed breed, PetAccessory accessory, Outfit accent, float x, float height, float width = 0.8f, PetHat hat = PetHat.None)
            {
                var picture = Next(new Vector2(x, 0));
                var pet = portrait(breed, accessory, accent);
                var feet = new Vector2(0, size.y * 0.05f);
                pet.Stand(picture, feet, size.x * width, size.y * height);
                if (hat != PetHat.None)
                    PutOnHead(Next(new Vector2(x, 0)), pet, hat, feet, pet.Fit(size.x * width, size.y * height));
            }

            private void Machine(HelperKind kind, float x, float height)
            {
                var sprite = Load(kind == HelperKind.Feeder ? "FeederBody" : kind == HelperKind.Play ? "Launcher"
                    : kind == HelperKind.Tidy ? "TidyBot" : "Bed");
                if (sprite == null)
                    return;
                // Wide machines are held by the card's width.
                var tall = Mathf.Min(size.y * height, size.x * 0.8f * sprite.rect.height / sprite.rect.width);
                var at = new Vector2(x, 0);
                var offset = new Vector2(0, size.y * 0.05f + tall / 2);
                var whole = new Vector2(tall * sprite.rect.width / sprite.rect.height, tall);
                Put(Next(at), sprite, offset, whole);
                if (kind != HelperKind.Feeder)
                    return;
                // Nearly full of food, behind the glass of its window.
                var window = HelperMachines.FeederWindow;
                var unit = tall / sprite.rect.height;
                var food = Next(at);
                Put(food, Load("FeederKibble"), new Vector2((window.center.x - sprite.rect.width / 2) * unit,
                    offset.y + (sprite.rect.height / 2 - window.center.y) * unit), new Vector2(window.width, window.height) * unit);
                food.type = Image.Type.Filled;
                food.fillMethod = Image.FillMethod.Vertical;
                food.fillAmount = 0.72f;
                Put(Next(at), Load("FeederGlass"), offset, whole);
            }

            private void Onesie(Outfit look, float x, float y, float height)
            {
                var at = new Vector2(x, y);
                var side = Vector2.one * (size.y * height);
                var body = Next(at);
                Put(body, Art("OnesieBody"), Vector2.zero, side);
                body.color = ToColor(AppearancePalette.OutfitMain(look, SageMain));
                var trim = Next(at);
                Put(trim, Art("OnesieTrim"), Vector2.zero, side);
                trim.color = ToColor(AppearancePalette.OutfitAccent(look, SageAccent));
            }

            private void Sticker(string art, float x, float y, float height) =>
                Put(Next(new Vector2(x, y)), Art(art), Vector2.zero, Vector2.one * (size.y * height));

            private static void Put(Image picture, Sprite sprite, Vector2 offset, Vector2 whole)
            {
                picture.sprite = sprite;
                picture.enabled = sprite != null;
                picture.rectTransform.sizeDelta = whole;
                picture.rectTransform.anchoredPosition = offset;
            }

            // A room's painting, cut to the card; several stand side by side.
            private void Room(NurseryTheme theme, int index, int count, bool big)
            {
                // The small picture cards suit a shelf; a sheet needs the painting itself.
                View(big ? PackedPictures.Room(theme) : ThemeCard(theme), index, count, new Vector2(0.5f, big ? 0.62f : 0.5f));
            }

            // A picture that fills the card, or its share of it, showing most of what is round the focus.
            private void View(Sprite sprite, int index, int count, Vector2 focus)
            {
                if (roomsUsed == rooms.Count)
                {
                    var box = Box("Room " + roomsUsed, roomLayer, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                    var painting = Surface(box, Color.white);
                    rooms.Add((painting, box.gameObject.AddComponent<PictureShape>()));
                }

                var (picture, shape) = rooms[roomsUsed++];
                picture.gameObject.SetActive(true);
                picture.sprite = sprite;
                picture.enabled = picture.sprite != null;
                var rect = picture.rectTransform;
                rect.anchorMin = new Vector2(index / (float)count, 0);
                rect.anchorMax = new Vector2((index + 1f) / count, 1);
                rect.offsetMin = new Vector2(index == 0 ? 0 : 4, 0);
                rect.offsetMax = new Vector2(index == count - 1 ? 0 : -4, 0);
                shape.Set(corner, focus);
            }

            private Image Next(Vector2 anchor)
            {
                if (used == pictures.Count)
                    pictures.Add(Surface(Box("Picture " + used, pictureLayer, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero), Color.white));
                var picture = pictures[used++];
                picture.gameObject.SetActive(true);
                picture.color = Color.white;
                picture.type = Image.Type.Simple;
                var rect = picture.rectTransform;
                rect.anchorMin = rect.anchorMax = anchor;
                rect.pivot = new Vector2(0.5f, 0.5f);
                return picture;
            }

            // A helper machine's picture.
            internal static Sprite Load(string name) => PackedArt("Pets/Helpers/" + name);
        }
    }
}
