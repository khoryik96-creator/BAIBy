using System;
using System.Collections.Generic;
using BAIby.Simulation;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // Pet Wish's pages (NurseryPreview.Wish.cs drives them): the wish page with the pets wished for, the page where a
    // household chooses its first five, and the reveal over sunrays; Paw sparkles are spent on a page of their own
    // (NurseryPreview.WishSparkles.cs). A pet's tier is always its stars and one colour: one
    // star and blue for Rare, two and purple for Exotic, three and gold for Super premium.
    public sealed partial class NurseryPreview
    {
        // A pill that names a tier by its stars, with or without words.
        private sealed class TierMark
        {
            private readonly RectTransform root;
            private readonly Image ground;
            private readonly Image[] stars = new Image[3];
            private readonly Text words;
            private readonly Vector2 offset;
            private readonly float height;
            private Vector2 anchor;

            // The offset is of the pill's middle from its anchor, or of its left or right end for an anchor on that side.
            public TierMark(string objectName, Transform parent, Vector2 anchor, Vector2 offset, float height)
            {
                this.anchor = anchor;
                this.offset = offset;
                this.height = height;
                root = Box(objectName, parent, anchor, anchor, Vector2.zero, Vector2.zero);
                ground = Surface(root, Paper);
                SoftShapes.Pill(ground);
                Edge(ground, 2);
                for (var i = 0; i < stars.Length; i++)
                    stars[i] = ArtAt("Star " + i, root, "Star", new Vector2(0, 0.5f), Vector2.zero, height * 0.62f);
                words = Label("Tier", root, "", Mathf.RoundToInt(height * 0.5f), Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one,
                    Vector2.zero, FontStyle.Bold);
                SetRole(words, TextRole.Heading);
                words.horizontalOverflow = HorizontalWrapMode.Overflow;
            }

            public void Hide() => root.gameObject.SetActive(false);

            // Moves it to another anchor; shows there from the next Show on.
            public void Place(Vector2 at)
            {
                anchor = at;
                root.anchorMin = root.anchorMax = at;
            }

            public void Show(WishTier tier, string text, Color colour, Color ink)
            {
                root.gameObject.SetActive(true);
                var count = TierStars(tier);
                var step = height * 0.56f;
                var lead = height * 0.3f;
                for (var i = 0; i < stars.Length; i++)
                {
                    stars[i].enabled = i < count;
                    stars[i].rectTransform.anchoredPosition = new Vector2(lead + step * (i + 0.5f), 0);
                }

                ground.color = colour;
                words.color = ink;
                words.text = text ?? string.Empty;
                var from = lead + step * count + height * 0.16f;
                words.rectTransform.offsetMin = new Vector2(from, 0);
                var width = string.IsNullOrEmpty(text) ? lead * 2 + step * count : from + TextWidth(words) + height * 0.4f;
                // On the parent's side edges the pill starts or ends there; anywhere between, it is centred.
                var pivot = anchor.x <= 0 ? 0 : anchor.x >= 1 ? 1 : 0.5f;
                root.offsetMin = new Vector2(offset.x - pivot * width, offset.y - height / 2);
                root.offsetMax = new Vector2(offset.x + (1 - pivot) * width, offset.y + height / 2);
            }
        }

        // The wish page: the pets on the wish list in their sunshine, one wish or ten, and how close the good ones are.
        private sealed class WishHome
        {
            private const float HeroHeight = 474;
            private const float ButtonsTop = 8 + HeroHeight + 26;
            private const float ButtonHeight = 148;
            private const float SureTop = ButtonsTop + ButtonHeight + 34;
            private const float SureHeight = 178;
            private const float SparklesTop = SureTop + SureHeight + 24;
            private const float HowTop = SparklesTop + ListRow.Step;
            private const float ChancesTop = HowTop + ListRow.Step + 4;
            private const float ChancesHeight = 724;
            private const int Pets = PetWish.ShortlistSize;
            // Where a group of one, two or more pets stands across the picture, and who takes which place, the rarest first.
            private static readonly float[][] Across =
            {
                new[] { 0.5f }, new[] { 0.3f, 0.7f }, new[] { 0.17f, 0.5f, 0.83f }, new[] { 0.14f, 0.365f, 0.635f, 0.865f },
                new[] { 0.1f, 0.29f, 0.5f, 0.71f, 0.9f },
            };
            private static readonly int[][] Order =
            {
                new[] { 0 }, new[] { 0, 1 }, new[] { 1, 0, 2 }, new[] { 1, 2, 0, 3 }, new[] { 2, 1, 3, 0, 4 },
            };

            private readonly Page page;
            private readonly PageHead head;
            private readonly PriceTag caption;
            private readonly Image[] pets = new Image[Pets];
            private readonly TierMark[] marks = new TierMark[Pets];
            private readonly Button one;
            private readonly PriceTag onePrice;
            private readonly Button ten;
            private readonly PriceTag tenPrice;
            private readonly Text superLine;
            private readonly Image superFill;
            private readonly Text exoticLine;
            private readonly Image exoticFill;
            private readonly ListRow how;
            private readonly GameObject chances;
            private readonly ListRow sparkles;

            public GameObject Root => page.Root;
            public Text Feedback => page.Feedback;

            public WishHome(Page page, Action close, Action goals, Action<bool> pull, Action spendSparkles, Action toggleChances)
            {
                this.page = page;
                head = new PageHead("Wish Heading", page.Header, "Wish back", close, goals);
                head.Title.text = "Pet Wish";
                var content = page.Content;

                var hero = Box("Wish Hero", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(hero, 0, 1, 8, 8 + HeroHeight);
                var ground = Surface(hero, Butter);
                SoftShapes.Radius(ground, Px(26));
                Edge(ground, 3);
                var rim = Px(3) - 0.6f;
                var sun = Surface(Box("Sunshine", hero, Vector2.zero, Vector2.one, new Vector2(rim, rim), new Vector2(-rim, -rim)), Color.white);
                SetArt(sun, "Sunshine");
                sun.gameObject.AddComponent<PictureShape>().Set(Px(26) - rim, new Vector2(0.5f, 0));
                // The rarest stand in front, so they are drawn last.
                for (var i = Pets - 1; i >= 0; i--)
                    pets[i] = Surface(Box("Wished " + i, hero, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero), Color.white);
                for (var i = 0; i < Pets; i++)
                    marks[i] = new TierMark("Wished Stars " + i, hero, new Vector2(0.5f, 0), new Vector2(0, 44), 46);

                caption = new PriceTag("Wish Caption", hero, Vector2.up, new Vector2(20, -46));

                one = WishButton("Wish one", content, "1 wish", 0, () => pull(false));
                onePrice = new PriceTag("One Price", one.transform, new Vector2(0.5f, 0), new Vector2(0, 46));
                ten = WishButton("Wish ten", content, "10 wishes", 1, () => pull(true));
                tenPrice = new PriceTag("Ten Price", ten.transform, new Vector2(0.5f, 0), new Vector2(0, 46));

                var sure = Box("Guarantees", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(sure, 0, 1, SureTop, SureTop + SureHeight);
                SoftShapes.Radius(Surface(sure, Butter), Px(22));
                (superLine, superFill) = Sure(sure, "Super Within", WishTier.SuperPremium, 14);
                (exoticLine, exoticFill) = Sure(sure, "Exotic Within", WishTier.Exotic, 92);

                sparkles = new ListRow("Paw Sparkles", content, "Paw", "Paw sparkles", "", spendSparkles);
                sparkles.Place(SparklesTop);
                how = new ListRow("Wish chances", content, "WishCapsule", "How wishes work", "The chances, and what repeats bring", toggleChances);
                how.Place(HowTop);
                chances = Chances(content);
            }

            private static Button WishButton(string objectName, RectTransform content, string label, int column, Action wish)
            {
                var button = ActionButton(objectName, content, 0, 1, 0, 0, wish, Honey, Ink);
                SoftShapes.Radius(button.image, Px(22));
                PlaceFromTop((RectTransform)button.transform, column * 0.5f, (column + 1) * 0.5f, ButtonsTop, ButtonsTop + ButtonHeight,
                    column == 0 ? 0 : 11, column == 0 ? 11 : 0);
                var name = button.GetComponentInChildren<Text>();
                name.text = label;
                name.fontSize = 42;
                PlaceFromTop(name.rectTransform, 0, 1, 12, 74, 8, 8);
                return button;
            }

            // A tier's stars, the wishes it is away at most, and a bar that fills on the way there.
            private static (Text Line, Image Fill) Sure(RectTransform card, string objectName, WishTier tier, float top)
            {
                new TierMark(objectName + " Stars", card, Vector2.up, new Vector2(24, -top - 34), 46).Show(tier, null, Paper, Ink);
                var line = Label(objectName, card, "", 27, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                FitText(line, 22, 27);
                PlaceFromTop(line.rectTransform, 0, 1, top, top + 38, 148, 24);
                var track = Box(objectName + " Track", card, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(track, 0, 1, top + 42, top + 66, 146, 28);
                return (line, Bar("Fill", track, TierColour(tier)));
            }

            private static GameObject Chances(RectTransform content)
            {
                var card = Box("Chances", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(card, 0, 1, ChancesTop, ChancesTop + ChancesHeight);
                SoftShapes.Radius(Surface(card, Mist), Px(22));
                var row = 0;
                foreach (var (tier, percent) in new[] { (WishTier.SuperPremium, "3%"), (WishTier.Exotic, "17%"), (WishTier.Rare, "80%") })
                {
                    var middle = -46 - row * 62;
                    new TierMark(TierName(tier) + " Chance", card, Vector2.up, new Vector2(24, middle), 50)
                        .Show(tier, TierName(tier), TierTint(tier), Ink);
                    var share = Label(TierName(tier) + " Percent", card, percent, 36, Ink, TextAnchor.MiddleRight, Vector2.zero, Vector2.one,
                        Vector2.zero, FontStyle.Bold);
                    PlaceFromTop(share.rectTransform, 0.5f, 1, -middle - 26, -middle + 26, 0, 32);
                    row++;
                }

                var rules = Label("Chances Text", card,
                    "Every pet of a tier is as likely as the others, but the ones on your wish list take half of their tier's chance.\n\n" +
                    $"Every {PetWish.ExoticEvery}th wish is Exotic or better. After {PetWish.SoftPityFrom - 1} wishes without a Super premium, its " +
                    $"chance grows by {PetWish.SoftPityStep * 100 / PetWish.Scale}% a wish, and the {PetWish.HardPity}th is always one.\n\n" +
                    $"Every {PetWish.CopiesPerSkin} repeats of a pet unlock its next coat. Once it has them all, a repeat gives " +
                    $"{PetWish.SparklesPerSpare} Paw sparkles, which bring exactly the pet or coat you choose.\n\n" +
                    $"One wish a day is free, and up to {PetWish.FreeWishBank} wait for you if you miss a day.",
                    25, Secondary, TextAnchor.UpperLeft, Vector2.zero, Vector2.one, Vector2.zero);
                FitText(rules, 20, 25);
                PlaceFromTop(rules.rectTransform, 0, 1, 214, ChancesHeight - 26, 30, 30);
                return card.gameObject;
            }

            public void ScrollToTop() => page.ScrollToTop();

            public void Tick() => page.Tick();

            // The pets on the wish list, the rarest in the middle; with no list, some that may turn up.
            public void ShowPets(IReadOnlyList<PetBreed> wished, IReadOnlyList<BreedDefinition> pool, Func<PetBreed, PetPicture> picture)
            {
                var shown = new List<PetBreed>(wished);
                for (var i = 0; i < pool.Count && wished.Count == 0; i += 5)
                    shown.Add(pool[i].Breed);
                shown.Sort((a, b) => (PetWish.TierOf(b) ?? WishTier.Rare).CompareTo(PetWish.TierOf(a) ?? WishTier.Rare));
                caption.Show("Heart", wished.Count > 0 ? "Your wish list" : "Who will find you?", Paper);
                var count = Mathf.Min(Pets, shown.Count);
                for (var i = 0; i < Pets; i++)
                {
                    pets[i].enabled = i < count;
                    if (i >= count)
                    {
                        marks[i].Hide();
                        continue;
                    }

                    var at = new Vector2(Across[count - 1][Order[count - 1][i]], 0);
                    var front = i < (count == 3 || count == 5 ? 1 : count == 4 ? 2 : count);
                    var width = front ? count > 3 ? 232 : 280 : count > 4 ? 108 : count == 4 ? 152 : 178;
                    pets[i].rectTransform.anchorMin = pets[i].rectTransform.anchorMax = at;
                    picture(shown[i]).Stand(pets[i], new Vector2(0, front ? 82 : 98), width, width * 1.16f);
                    marks[i].Place(at);
                    marks[i].Show(PetWish.TierOf(shown[i]) ?? WishTier.Rare, null, Paper, Ink);
                }
            }

            // enough: whether the sparkles can bring something now.
            public void Show(int stars, WishRecord record, int free, bool enough, bool showChances, bool canClose)
            {
                head.Show(stars, canClose);
                var canOne = free > 0 || stars >= PetWish.StarsPerPull;
                var canTen = stars >= PetWish.StarsPerTenPulls;
                one.image.color = canOne ? Honey : Paper;
                ten.image.color = canTen ? Honey : Paper;
                if (free > 0)
                    onePrice.Show("Present", free > 1 ? $"{free} free!" : "Free today!", Berry);
                else
                    onePrice.Show("Star", PetWish.StarsPerPull.ToString(), canOne ? Paper : Cream, !canOne);
                tenPrice.Show("Star", PetWish.StarsPerTenPulls.ToString(), canTen ? Paper : Cream, !canTen);

                int super = PetWish.SuperWithin(record), exotic = PetWish.ExoticWithin(record);
                superLine.text = super <= 1 ? "Super premium: the next wish!" : $"Super premium within {super} wishes";
                exoticLine.text = exotic <= 1 ? "Exotic or better: the next wish!" : $"Exotic or better within {exotic} wishes";
                SetBar(superFill, 1 - (super - 1f) / PetWish.HardPity);
                SetBar(exoticFill, 1 - (exotic - 1f) / PetWish.ExoticEvery);

                // Opened, it glides up until all of it can be read.
                if (showChances && !chances.activeSelf)
                    page.GlideTo(HowTop - 12);
                chances.SetActive(showChances);
                how.SetOpen(showChances);
                sparkles.Show("Paw sparkles", enough ? $"You have {Number(record.Sparkles)}: choose a pet or a coat!"
                    : record.Sparkles > 0 ? $"{Number(record.Sparkles)} saved for a pet you choose" : "Save them for a pet you choose");
                sparkles.Button.image.color = enough ? Butter : Paper;
                page.SetHeight(showChances ? ChancesTop + ChancesHeight + 16 : HowTop + ListRow.Step);
            }
        }

        // The Wish pets by tier on cards to tap, four across: a line per tier with its stars, its name and a few words.
        private sealed class WishCards
        {
            private const int Columns = 4;
            private const int Most = 24;
            private const float Height = 226;
            private const float PriceHeight = 56;
            private const float SectionHeight = 66;
            private static readonly WishTier[] Tiers = { WishTier.SuperPremium, WishTier.Exotic, WishTier.Rare };

            private readonly Card[] cards = new Card[Most];
            private readonly RectTransform[] sections = new RectTransform[Tiers.Length];
            private readonly float height;

            public sealed class Card
            {
                private readonly Image picture;
                private readonly Text name;
                private readonly Image chosen;

                public Button Button { get; }
                // On the card's foot, for cards with a price.
                public PriceTag Price { get; }
                public PetBreed Breed { get; set; }

                public Card(string objectName, RectTransform content, bool priced, Action<PetBreed> tap)
                {
                    Button = ActionButton(objectName, content, 0, 1, 0, 0, () => tap(Breed), Paper, Ink);
                    SoftShapes.Radius(Button.image, Px(18));
                    picture = Surface(Box("Picture", Button.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, Vector2.zero), Color.white);
                    name = Button.GetComponentInChildren<Text>();
                    FitText(name, 19, 25);
                    PlaceFromTop(name.rectTransform, 0, 1, 158, 220, 6, 6);
                    chosen = ChosenMark("Picked", Button.transform, 46);
                    Place(chosen.rectTransform, Vector2.one, new Vector2(10, 10), new Vector2(46, 46));
                    if (priced)
                        Price = new PriceTag("Price", Button.transform, new Vector2(0.5f, 0), new Vector2(0, 36));
                }

                public void Show(PetPicture pet, string words, Color ground, bool isChosen)
                {
                    pet.Stand(picture, new Vector2(0, Price == null ? 68 : 68 + PriceHeight), 134, 142);
                    name.text = words;
                    Button.image.color = ground;
                    chosen.gameObject.SetActive(isChosen);
                }
            }

            public WishCards(string objectName, RectTransform content, Func<WishTier, string> words, Action<PetBreed> tap, bool priced = false)
            {
                height = priced ? Height + PriceHeight : Height;
                for (var t = 0; t < Tiers.Length; t++)
                {
                    sections[t] = Box(TierName(Tiers[t]) + " Section", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                    new TierMark("Tier", sections[t], new Vector2(0, 0.5f), new Vector2(0, 0), 52).Show(Tiers[t], TierName(Tiers[t]), TierTint(Tiers[t]), Ink);
                    Label("Tier words", sections[t], words(Tiers[t]), 28, Secondary, TextAnchor.MiddleRight, Vector2.zero, Vector2.one,
                        new Vector2(-6, 0), FontStyle.Bold);
                }

                for (var i = 0; i < Most; i++)
                    cards[i] = new Card(objectName + " " + i, content, priced, tap);
            }

            // Lays the pets out from the top, filling each card, and says how tall they stand.
            public float Show(IReadOnlyList<BreedDefinition> pool, Action<Card, WishTier> fill)
            {
                float top = 6;
                var used = 0;
                for (var t = 0; t < Tiers.Length; t++)
                {
                    PlaceFromTop(sections[t], 0, 1, top, top + SectionHeight - 10);
                    top += SectionHeight;
                    var column = 0;
                    foreach (var definition in pool)
                    {
                        if ((PetWish.TierOf(definition.Breed) ?? WishTier.Rare) != Tiers[t] || used >= Most)
                            continue;
                        if (column == Columns)
                        {
                            column = 0;
                            top += height + 20;
                        }

                        var card = cards[used++];
                        card.Breed = definition.Breed;
                        card.Button.gameObject.SetActive(true);
                        PlaceFromTop((RectTransform)card.Button.transform, column / (float)Columns, (column + 1f) / Columns, top, top + height,
                            column == 0 ? 0 : 7, column == Columns - 1 ? 0 : 7);
                        fill(card, Tiers[t]);
                        column++;
                    }

                    top += height + 32;
                }

                for (; used < Most; used++)
                    cards[used].Button.gameObject.SetActive(false);
                return top;
            }
        }

        // The foot of a page whose button stays put while the pets scroll away under it.
        private sealed class WishFoot
        {
            private const float Height = 184;

            private readonly Page page;
            private readonly RectTransform ground;
            private bool raised;

            public RectTransform Root { get; }

            public WishFoot(string objectName, Page page)
            {
                this.page = page;
                page.SetFoot(Height);
                Root = Box(objectName, page.Root.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-StackWidth / 2, 0),
                    new Vector2(StackWidth / 2, Height - 20));
                Root.SetSiblingIndex(Root.GetSiblingIndex() - 1); // under the page's note
                ground = Box("Foot Ground", Root, Vector2.zero, new Vector2(1, 0.8f), new Vector2(-1200, -800), new Vector2(1200, 0));
                Surface(ground, Cream);
            }

            // While there is a note over the button, the pets go under both and don't show between them.
            public void Tick()
            {
                if (raised == page.NoteShows)
                    return;
                raised = page.NoteShows;
                ground.offsetMax = new Vector2(1200, raised ? 80 : 0);
            }
        }

        // Choosing the first five: five places to fill at the top, the pets by tier below, and one button.
        private sealed class WishPicker
        {
            private const float SlotTop = PageHead.Top + StarChip.Size + 72;
            private const float SlotSize = 118;
            public const float HeaderHeight = SlotTop + SlotSize + 26;
            private static readonly WishTier[] Slots = { WishTier.SuperPremium, WishTier.Exotic, WishTier.Rare, WishTier.Rare, WishTier.Rare };

            private readonly Page page;
            private readonly Slot[] slots = new Slot[Slots.Length];
            private readonly WishCards cards;
            private readonly WishFoot foot;
            private readonly Button makeWish;
            private readonly Text makeWishLabel;
            private readonly Button freeInstead;

            public GameObject Root => page.Root;
            public Text Feedback => page.Feedback;

            private sealed class Slot
            {
                public Image Ground;
                public Image Empty;
                public Image Pet;
                public GameObject Stars;
                public PetBreed? Breed;
            }

            public WishPicker(Page page, Action back, Action<PetBreed> toggle, Action wish, Action free)
            {
                this.page = page;
                var header = page.Header;
                var title = Label("Shortlist Heading", header, "Choose five", 55, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero,
                    FontStyle.Bold);
                PlaceFromTop(title.rectTransform, 0, 1, PageHead.Top, PageHead.Top + StarChip.Size, 0, 110);
                var close = IconButton("Wish back", header, "Close", back, Paper);
                Place((RectTransform)close.transform, Vector2.one, new Vector2(0, -PageHead.Top), new Vector2(StarChip.Size, StarChip.Size));
                var line = Label("Shortlist Line", header, "One wish brings one of them home with you.", 27, Secondary, TextAnchor.MiddleLeft,
                    Vector2.zero, Vector2.one, Vector2.zero);
                PlaceFromTop(line.rectTransform, 0, 1, PageHead.Top + StarChip.Size + 6, SlotTop - 16);

                for (var i = 0; i < slots.Length; i++)
                {
                    var index = i;
                    var slot = slots[i] = new Slot();
                    var root = Box("Wish place " + i, header, Vector2.up, Vector2.up, Vector2.zero, Vector2.zero);
                    var left = i * (StackWidth - SlotSize) / (slots.Length - 1);
                    root.offsetMin = new Vector2(left, -SlotTop - SlotSize);
                    root.offsetMax = new Vector2(left + SlotSize, -SlotTop);
                    slot.Ground = Surface(root, TierTint(Slots[i]));
                    slot.Ground.raycastTarget = true;
                    SoftShapes.Radius(slot.Ground, Px(18));
                    slot.Empty = Surface(Box("Empty", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero), Hex(0xC9AD8C));
                    SoftShapes.Dashed(slot.Empty, Px(18));
                    var stars = Box("Stars", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                    slot.Stars = stars.gameObject;
                    var count = TierStars(Slots[i]);
                    for (var s = 0; s < count; s++)
                        ArtAt("Star", stars, "Star", new Vector2(0.5f, 0.5f), new Vector2((s - (count - 1) / 2f) * 32, 0), 38).color =
                            new Color(1, 1, 1, 0.75f);
                    slot.Pet = Surface(Box("Pet", root, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, Vector2.zero), Color.white);
                    // A tap on a filled place lets that pet go again.
                    var button = root.gameObject.AddComponent<Button>();
                    button.targetGraphic = slot.Ground;
                    button.colors = Pressable();
                    button.onClick.AddListener(() =>
                    {
                        if (slots[index].Breed is PetBreed breed)
                        {
                            Clicked();
                            toggle(breed);
                        }
                    });
                }

                cards = new WishCards("Wish card", page.Content, tier => tier == WishTier.Rare ? "Pick 3" : "Pick 1", toggle);
                foot = new WishFoot("Shortlist Foot", page);
                makeWish = ActionButton("Make my wish", foot.Root, 0, 1, 0, 0, wish, Honey, Ink);
                makeWishLabel = makeWish.GetComponentInChildren<Text>();
                makeWishLabel.fontSize = 38;
                freeInstead = ActionButton("Wish free pet", foot.Root, 0, 1, 0, 0, free, Color.clear, Secondary);
                var words = freeInstead.GetComponentInChildren<Text>();
                words.text = "Or adopt a free pet for now";
                words.fontSize = 28;
                PlaceFromTop((RectTransform)freeInstead.transform, 0.1f, 0.9f, 108, 164);
                freeInstead.image.raycastPadding = new Vector4(0, -18, 0, -8);
            }

            public void ScrollToTop() => page.ScrollToTop();

            public void Tick()
            {
                page.Tick();
                foot.Tick();
            }

            public void Show(IReadOnlyList<BreedDefinition> pool, IReadOnlyList<PetBreed> picked, Func<PetBreed, PetPicture> picture, bool canAdoptFree)
            {
                // Each pick takes the first free place of its tier.
                foreach (var slot in slots)
                    slot.Breed = null;
                foreach (var breed in picked)
                    for (var i = 0; i < slots.Length; i++)
                        if (slots[i].Breed == null && Slots[i] == (PetWish.TierOf(breed) ?? WishTier.Rare))
                        {
                            slots[i].Breed = breed;
                            break;
                        }

                for (var i = 0; i < slots.Length; i++)
                {
                    var slot = slots[i];
                    var filled = slot.Breed.HasValue;
                    slot.Ground.color = filled ? TierColour(Slots[i]) : TierTint(Slots[i]);
                    Sticker(slot.Ground, filled ? 3 : 0, filled ? 4 : 0);
                    slot.Empty.enabled = !filled;
                    slot.Stars.SetActive(!filled);
                    slot.Pet.enabled = filled;
                    if (filled)
                        picture(slot.Breed.Value).Stand(slot.Pet, new Vector2(0, 11), 98, 96);
                }

                page.SetHeight(cards.Show(pool, (card, tier) =>
                {
                    var chosen = Contains(picked, card.Breed);
                    card.Show(picture(card.Breed), BreedName(card.Breed), chosen ? TierColour(tier) : Paper, chosen);
                }));

                var left = PetWish.ShortlistSize - picked.Count;
                makeWishLabel.text = left > 0 ? $"{left} more to choose" : "Make my wish!";
                makeWishLabel.color = left > 0 ? Secondary : Ink;
                makeWish.image.color = left > 0 ? Mist : Honey;
                Sticker(makeWish.image, 3, left > 0 ? 0 : 5);
                var offerFree = canAdoptFree && picked.Count == 0;
                freeInstead.gameObject.SetActive(offerFree);
                PlaceFromTop((RectTransform)makeWish.transform, 0, 1, offerFree ? 0 : 28, offerFree ? 100 : 128);
            }

            private static bool Contains(IReadOnlyList<PetBreed> picked, PetBreed breed)
            {
                foreach (var one in picked)
                    if (one == breed)
                        return true;
                return false;
            }
        }

        // A handful of paper slips falling over the whole of a page; they start again from the top when they reach its foot.
        private sealed class Confetti
        {
            private static readonly Color[] Colours = { Honey, Azure, Berry, Grape, Fern };

            private readonly RectTransform root;
            private readonly RectTransform[] pieces = new RectTransform[26];
            private readonly Vector2[] speeds = new Vector2[26];
            private readonly float[] spins = new float[26];

            public Confetti(RectTransform parent)
            {
                root = Box("Confetti", parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                for (var i = 0; i < pieces.Length; i++)
                {
                    pieces[i] = Box("Slip", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-9, -14), new Vector2(9, 14));
                    var paper = Surface(pieces[i], Colours[i % Colours.Length]);
                    SoftShapes.Radius(paper, 4);
                    Edge(paper, 1.5f);
                }

                Stop();
            }

            public void Start()
            {
                var size = root.rect.size;
                for (var i = 0; i < pieces.Length; i++)
                {
                    pieces[i].anchoredPosition = new Vector2(UnityEngine.Random.Range(-0.48f, 0.48f) * size.x, UnityEngine.Random.Range(0.1f, 0.7f) * size.y);
                    pieces[i].localRotation = Quaternion.Euler(0, 0, UnityEngine.Random.Range(0, 360f));
                    speeds[i] = new Vector2(UnityEngine.Random.Range(-30f, 30f), -UnityEngine.Random.Range(90f, 190f));
                    spins[i] = UnityEngine.Random.Range(-160f, 160f);
                }

                root.gameObject.SetActive(true);
            }

            public void Stop() => root.gameObject.SetActive(false);

            public void Tick(float delta)
            {
                if (!root.gameObject.activeInHierarchy)
                    return;
                var half = root.rect.height / 2;
                for (var i = 0; i < pieces.Length; i++)
                {
                    var at = pieces[i].anchoredPosition + speeds[i] * delta;
                    if (at.y < -half - 20)
                        at.y = half + 20;
                    pieces[i].anchoredPosition = at;
                    pieces[i].localRotation *= Quaternion.Euler(0, 0, spins[i] * delta);
                }
            }
        }

        // The pets a wish found, over turning sunrays: a capsule shakes, bursts, and the card of the pet inside springs up.
        // Ten wishes open one after another; the row at the foot fills with who came out, and leads back to each of them.
        private sealed class WishReveal
        {
            private const int Most = 10;
            private const float CardWidth = 592;
            private const float Padding = 30;
            // A card without its picture: the edges, the name and the coat.
            private const float CardWords = 214;
            private const float TallestPicture = 540;
            private const float HeadBottom = 24 + StarChip.Size;
            private const float ButtonHeight = 100;
            private const float LineHeight = 52;
            private const float TileHeight = 178;
            private const float TrayHeight = 158;
            private const float FirstShake = 0.9f;
            private const float NextShake = 0.45f;

            private readonly RectTransform root;
            private readonly Image sky;
            private readonly RectTransform rays;
            private readonly Image rayImage;
            private readonly Confetti confetti;
            private readonly RectTransform countChip;
            private readonly Text count;
            private readonly RectTransform capsule;
            private readonly Image flash;

            private readonly RectTransform card;
            private readonly TierMark ribbon;
            private readonly RectTransform panel;
            private readonly Image panelGround;
            private readonly Image pet;
            private readonly Text name;
            private readonly Text coat;
            private readonly RectTransform stamp;
            private readonly Image stampGround;
            private readonly Text stampText;
            private readonly Text line;
            private readonly Button left;
            private readonly Text leftLabel;
            private readonly Button right;
            private readonly Text rightLabel;

            private readonly RectTransform all;
            private readonly Text allTitle;
            private readonly Tile[] tiles = new Tile[Most];

            private readonly RectTransform tray;
            private readonly Text trayTitle;
            private readonly FaceDisc[] discs = new FaceDisc[Most];
            private readonly Text[] unknown = new Text[Most];
            private readonly Image[] rings = new Image[Most];

            private readonly Action<int> open;
            private readonly Action openAll;
            private readonly Action back;
            private readonly Action bringHome;
            private readonly Action again;

            private IReadOnlyList<WishResult> found = Array.Empty<WishResult>();
            private Func<WishResult, PetPicture> picture;
            private bool welcome;
            private bool bought;
            private readonly bool[] opened = new bool[Most];
            private int current;
            private bool canBring;
            private bool canAgain;
            private bool summary;
            private bool shaking;
            private float shakeFrom;
            private float shakeFor;
            private float shownAt;
            private float laidOut = -1;
            private Action arrived;

            private sealed class Tile
            {
                public Button Button;
                public Image Picture;
                public Image Sparkle;
                public Text Tag;
            }

            public GameObject Root => root.gameObject;
            // The words under the card.
            public Text Line => line;

            public WishReveal(Transform layer, Action back, Action<int> open, Action openAll, Action<int> focus, Action bringHome, Action again)
            {
                (this.back, this.open, this.openAll, this.bringHome, this.again) = (back, open, openAll, bringHome, again);
                root = Box("Wish Reveal", layer, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                sky = Surface(Box("Sky", root, Vector2.zero, Vector2.one, new Vector2(-800, -800), new Vector2(800, 800)), Butter);
                sky.raycastTarget = true;
                // A tap anywhere opens the capsule at once.
                var skip = sky.gameObject.AddComponent<Button>();
                skip.transition = Selectable.Transition.None;
                skip.onClick.AddListener(() => shakeFor = 0);
                rays = Box("Rays", root, new Vector2(0.5f, 0.62f), new Vector2(0.5f, 0.62f), new Vector2(-1500, -1500), new Vector2(1500, 1500));
                rayImage = Surface(rays, Paper);
                rays.gameObject.AddComponent<SunRays>();
                confetti = new Confetti(root);

                var close = IconButton("Wish back", root, "Close", back, Paper);
                Place((RectTransform)close.transform, Vector2.one, new Vector2(-30, -24), new Vector2(StarChip.Size, StarChip.Size));
                countChip = Box("Wish Count", root, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, Vector2.zero);
                var chip = Surface(countChip, Paper);
                SoftShapes.Radius(chip, Px(18));
                Edge(chip, 3);
                count = Label("Wish Heading", countChip, "", 35, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                count.horizontalOverflow = HorizontalWrapMode.Overflow;

                capsule = Box("Capsule", root, new Vector2(0.5f, 0.6f), new Vector2(0.5f, 0.6f), new Vector2(-170, -170), new Vector2(170, 170));
                SetArt(Surface(capsule, Color.white), "WishCapsuleBig");

                // The card, a little askew: its picture in the tier's colour, the name, the coat, a ribbon and a stamp.
                card = Box("Found Card", root, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, Vector2.zero);
                card.localRotation = Quaternion.Euler(0, 0, 2);
                var paper = Surface(card, Paper);
                SoftShapes.Radius(paper, Px(28));
                Sticker(paper, 3, 6);
                panel = Box("Picture", card, Vector2.up, Vector2.one, Vector2.zero, Vector2.zero);
                panelGround = Surface(panel, Honey);
                SoftShapes.Radius(panelGround, Px(20));
                Edge(panelGround, 3);
                ArtAt("Star", panel, "Star", Vector2.up, new Vector2(70, -110), 92);
                ArtAt("Star", panel, "Star", Vector2.one, new Vector2(-64, -270), 62);
                var shade = Surface(Box("Shade", panel, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-150, 10), new Vector2(150, 52)),
                    WithAlpha(Ink, 0.14f));
                SoftShapes.Pill(shade);
                pet = Surface(Box("Pet", panel, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, Vector2.zero), Color.white);
                name = Label("Found Name", card, "", 74, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                FitText(name, 38, 74);
                coat = Label("Found Coat", card, "", 28, Secondary, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                FitText(coat, 22, 28);
                ribbon = new TierMark("Ribbon", card, new Vector2(0.5f, 1), Vector2.zero, 70);
                stamp = Box("Stamp", card, Vector2.one, Vector2.one, new Vector2(-98, -196), new Vector2(32, -66));
                stampGround = Surface(stamp, Berry);
                SoftShapes.Disc(stampGround);
                Sticker(stampGround, 3, 4);
                stamp.localRotation = Quaternion.Euler(0, 0, -14);
                stampText = Label("Stamp Label", stamp, "", 38, Ink, TextAnchor.MiddleCenter, new Vector2(8, 0), Vector2.one, new Vector2(-8, 0),
                    FontStyle.Bold);
                SetRole(stampText, TextRole.Heading);
                line = Label("Found line", root, "", 28, Secondary, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                FitText(line, 22, 28);

                flash = Surface(Box("Flash", root, new Vector2(0.5f, 0.6f), new Vector2(0.5f, 0.6f), new Vector2(-300, -300), new Vector2(300, 300)),
                    Color.white);
                SoftShapes.Disc(flash);

                left = ActionButton("Wish again", root, 0, 1, 0, 0, PressLeft, Paper, Ink);
                leftLabel = left.GetComponentInChildren<Text>();
                right = ActionButton("Bring home", root, 0, 1, 0, 0, PressRight, Fern, Ink);
                rightLabel = right.GetComponentInChildren<Text>();
                foreach (var label in new[] { leftLabel, rightLabel })
                    FitText(label, 24, 35);

                // Everyone at once, once every capsule is open.
                all = Box("Found All", root, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, Vector2.zero);
                var sheet = Surface(all, Paper);
                SoftShapes.Radius(sheet, Px(28));
                Edge(sheet, 3);
                allTitle = Label("Found All Title", all, "", 46, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                FitText(allTitle, 30, 46);
                PlaceFromTop(allTitle.rectTransform, 0, 1, 24, 88, 24, 24);
                for (var i = 0; i < Most; i++)
                {
                    var index = i;
                    var tile = tiles[i] = new Tile();
                    tile.Button = ActionButton("Found tile " + i, all, 0, 1, 0, 0, () => focus(index), Honey, Ink);
                    SoftShapes.Radius(tile.Button.image, Px(16));
                    tile.Picture = Surface(Box("Picture", tile.Button.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, Vector2.zero),
                        Color.white);
                    // Paw sparkles, for a repeat of a pet that has every coat.
                    tile.Sparkle = ArtAt("Sparkle", tile.Button.transform, "Paw", new Vector2(0, 0), new Vector2(32, 31), 32);
                    tile.Tag = tile.Button.GetComponentInChildren<Text>();
                    FitText(tile.Tag, 19, 25);
                }

                tray = Box("Wish Tray", root, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-StackWidth / 2, 40),
                    new Vector2(StackWidth / 2, 40 + TrayHeight));
                var bar = Surface(tray, Paper);
                SoftShapes.Radius(bar, Px(22));
                Sticker(bar, 3, 5);
                trayTitle = Label("Wish Tray Title", tray, "", 26, Secondary, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                PlaceFromTop(trayTitle.rectTransform, 0, 1, 14, 52, 30, 30);
                for (var i = 0; i < Most; i++)
                {
                    var index = i;
                    var at = new Vector2(24 + (StackWidth - 48) * (i + 0.5f) / Most, 56);
                    var spot = Box("Found " + i, tray, Vector2.zero, Vector2.zero, at - Vector2.one * 30, at + Vector2.one * 30);
                    var ring = Surface(Box("Here", spot, Vector2.zero, Vector2.one, new Vector2(-6, -6), new Vector2(6, 6)), Berry);
                    SoftShapes.Disc(ring);
                    rings[i] = ring;
                    discs[i] = new FaceDisc("Face", spot, new Vector2(0.5f, 0.5f), Vector2.zero, 54, Cream);
                    unknown[i] = Label("Unknown", spot, "?", 31, Secondary, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                    var tap = Surface(Box("Tap", spot, Vector2.zero, Vector2.one, new Vector2(0, -14), new Vector2(0, 14)), Color.clear);
                    tap.raycastTarget = true;
                    var button = spot.gameObject.AddComponent<Button>();
                    button.targetGraphic = tap;
                    button.transition = Selectable.Transition.None;
                    button.onClick.AddListener(Clicked);
                    button.onClick.AddListener(() =>
                    {
                        if (shaking)
                            shakeFor = 0;
                        else if (opened[index])
                            focus(index);
                        else
                            OpenNext();
                    });
                }

                Root.SetActive(false);
            }

            // isBought: chosen with Paw sparkles instead of found by a wish.
            public void Begin(IReadOnlyList<WishResult> results, Func<WishResult, PetPicture> pictureOf, bool isWelcome, bool isBought)
            {
                (found, picture, welcome, bought) = (results, pictureOf, isWelcome, isBought);
                Array.Clear(opened, 0, opened.Length);
                summary = false;
                confetti.Stop();
                tray.gameObject.SetActive(found.Count > 1);
                trayTitle.text = $"Your {found.Count} wishes";
                laidOut = -1;
            }

            private int NextClosed()
            {
                for (var i = 0; i < found.Count; i++)
                    if (!opened[i])
                        return i;
                return -1;
            }

            // Fills the card of one pet; with something to do on arrival, its capsule shakes and opens first.
            public void ShowCard(int index, string breed, string coatLine, string note, bool bring, bool more, Action onArrival)
            {
                current = index;
                summary = false;
                canBring = bring;
                canAgain = more;
                arrived = onArrival;
                var result = found[index];
                name.text = breed;
                coat.text = coatLine;
                line.text = note;
                ribbon.Show(result.Tier, TierName(result.Tier), Ink, Honey);
                panelGround.color = TierColour(result.Tier);
                var (tag, colour) = Stamp(result);
                stampText.text = tag;
                stampText.fontSize = tag.Length > 5 ? 26 : 38;
                stampGround.color = colour;
                if (onArrival != null)
                {
                    shaking = true;
                    shakeFrom = Time.unscaledTime;
                    shakeFor = index == 0 ? FirstShake : NextShake;
                    sky.color = Butter;
                    rayImage.color = Hex(0xFFF3CF);
                }
                else
                {
                    // Seen before: no capsule, no waiting.
                    shaking = false;
                    shownAt = Time.unscaledTime - 1;
                    Paint(result.Tier);
                }

                Refresh();
            }

            private static (string Text, Color Colour) Stamp(WishResult result) =>
                result.IsNew ? ("New!", Berry) : result.NewSkin.HasValue ? ("New\ncoat!", Berry)
                : result.Sparkles > 0 ? ($"+{result.Sparkles}", Grape) : ("Again", Paper);

            private void Paint(WishTier tier)
            {
                sky.color = tier == WishTier.SuperPremium ? Butter : tier == WishTier.Exotic ? Hex(0xE3D6FF) : Hex(0xCFE9FF);
                rayImage.color = tier == WishTier.SuperPremium ? Hex(0xFFF3CF) : tier == WishTier.Exotic ? Hex(0xF1EAFF) : Hex(0xE6F5FF);
            }

            // Everyone who came out, at once.
            public void ShowAll(string title, string note)
            {
                for (var i = 0; i < found.Count; i++)
                    opened[i] = true;
                shaking = false;
                summary = true;
                allTitle.text = title;
                line.text = note;
                Paint(WishTier.SuperPremium);
                Refresh();
            }

            private void Refresh()
            {
                var many = found.Count > 1;
                count.text = welcome ? "Your first wish" : bought ? "Your choice" : summary ? $"{found.Count} wishes" : many ? $"Wish {current + 1} of {found.Count}" : "Your wish";
                var width = TextWidth(count) + 68;
                countChip.offsetMin = new Vector2(-width / 2, -24 - StarChip.Size);
                countChip.offsetMax = new Vector2(width / 2, -24);

                capsule.gameObject.SetActive(shaking);
                card.gameObject.SetActive(!shaking && !summary);
                stamp.gameObject.SetActive(!shaking && !summary);
                line.gameObject.SetActive(!shaking);
                tray.gameObject.SetActive(many && !summary);
                flash.gameObject.SetActive(false);
                all.gameObject.SetActive(summary);
                for (var i = 0; i < Most; i++)
                {
                    var has = i < found.Count;
                    rings[i].enabled = has && i == current && !summary;
                    discs[i].Ground.color = has && opened[i] ? TierColour(found[i].Tier) : Cream;
                    discs[i].ShowPet(has && opened[i] ? picture(found[i]) : default);
                    unknown[i].enabled = has && !opened[i];
                }

                // One thing to do next, on the right; on the left a way round it, when there is one.
                var closed = NextClosed() >= 0;
                var showLeft = !shaking && !summary && (many || (canBring ? !welcome : canAgain));
                leftLabel.text = many ? $"See all {found.Count}" : canBring ? "Not now" : "Wish again";
                rightLabel.text = summary ? "Done" : closed ? "Next wish" : canBring ? "Bring home" : "Done";
                left.gameObject.SetActive(showLeft);
                right.gameObject.SetActive(!shaking);
                if (summary)
                    for (var i = 0; i < Most; i++)
                    {
                        tiles[i].Button.gameObject.SetActive(i < found.Count);
                        if (i >= found.Count)
                            continue;
                        tiles[i].Button.image.color = TierColour(found[i].Tier);
                        picture(found[i]).Stand(tiles[i].Picture, new Vector2(0, 54), 98, 104);
                        tiles[i].Tag.text = Stamp(found[i]).Text.Replace("\n", " ");
                        tiles[i].Sparkle.enabled = found[i].Sparkles > 0;
                    }

                laidOut = -1;
                Layout();
            }

            private void PressLeft()
            {
                if (found.Count > 1)
                    openAll();
                else if (canBring)
                    back();
                else
                    again();
            }

            private void PressRight()
            {
                if (summary)
                    back();
                else if (NextClosed() >= 0)
                    OpenNext();
                else if (canBring)
                    bringHome();
                else
                    back();
            }

            private void OpenNext() => open(NextClosed());

            // What was found, its line and its buttons stand together between the heading and the tray. The card takes the
            // height there is: tall on a phone, shorter in a wide window.
            private void Layout()
            {
                var height = root.rect.height;
                if (Mathf.Approximately(height, laidOut) || height <= 0)
                    return;
                laidOut = height;
                const float ribbonAbove = 38, gap = 24, under = gap + LineHeight + 14 + ButtonHeight;
                var space = height - HeadBottom - (tray.gameObject.activeSelf ? 40 + TrayHeight + 20 : 30);
                var rows = Mathf.CeilToInt(found.Count / 5f);
                var tall = summary ? 104 + rows * (TileHeight + 24) + 12
                    : Mathf.Min(CardWords + TallestPicture, space - ribbonAbove - 16 - under);
                var above = summary ? 0 : ribbonAbove;
                var top = HeadBottom + above + Mathf.Max(8, (space - above - tall - under) * 0.42f);

                card.offsetMin = new Vector2(-CardWidth / 2, -top - tall);
                card.offsetMax = new Vector2(CardWidth / 2, -top);
                if (!summary)
                {
                    var side = tall - CardWords;
                    panel.offsetMin = new Vector2(Padding, -44 - side);
                    panel.offsetMax = new Vector2(-Padding, -44);
                    PlaceFromTop(name.rectTransform, 0, 1, 44 + side + 12, 44 + side + 96, 26, 26);
                    PlaceFromTop(coat.rectTransform, 0, 1, 44 + side + 96, 44 + side + 136, 26, 26);
                    picture(found[current]).Stand(pet, new Vector2(0, 28), 400, side - 56);
                }

                all.offsetMin = new Vector2(-StackWidth / 2, -top - tall);
                all.offsetMax = new Vector2(StackWidth / 2, -top);
                for (var i = 0; summary && i < found.Count && i < Most; i++)
                {
                    const float side = 116, step = 125;
                    var rect = (RectTransform)tiles[i].Button.transform;
                    rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1);
                    var x = (i % 5 - (Mathf.Min(5, found.Count) - 1) / 2f) * step;
                    var tileTop = 104 + i / 5 * (TileHeight + 24);
                    rect.offsetMin = new Vector2(x - side / 2, -tileTop - TileHeight);
                    rect.offsetMax = new Vector2(x + side / 2, -tileTop);
                    PlaceFromTop(tiles[i].Tag.rectTransform, 0, 1, TileHeight - 52, TileHeight - 8, tiles[i].Sparkle.enabled ? 48 : 4, 4);
                    tiles[i].Tag.alignment = tiles[i].Sparkle.enabled ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;
                }

                var y = -top - tall - gap;
                line.rectTransform.anchorMin = line.rectTransform.anchorMax = new Vector2(0.5f, 1);
                line.rectTransform.offsetMin = new Vector2(-StackWidth / 2 + 10, y - LineHeight);
                line.rectTransform.offsetMax = new Vector2(StackWidth / 2 - 10, y);
                y -= LineHeight + 14;
                Put((RectTransform)left.transform, -StackWidth / 2, -11, y);
                Put((RectTransform)right.transform, left.gameObject.activeSelf ? 11 : -StackWidth / 2, StackWidth / 2, y);
            }

            private static void Put(RectTransform rect, float from, float to, float top)
            {
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1);
                rect.offsetMin = new Vector2(from, top - ButtonHeight);
                rect.offsetMax = new Vector2(to, top);
            }

            public void Tick(float now, float delta)
            {
                if (!Root.activeInHierarchy)
                    return;
                Layout();
                rays.localRotation = Quaternion.Euler(0, 0, now * 5 % 360);
                confetti.Tick(delta);
                if (shaking)
                {
                    var t = shakeFor <= 0 ? 1 : (now - shakeFrom) / shakeFor;
                    capsule.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * shakeFor * 34) * 16 * t);
                    capsule.localScale = Vector3.one * (1 + 0.14f * t);
                    if (t < 1)
                        return;
                    shaking = false;
                    shownAt = now;
                    opened[current] = true;
                    Paint(found[current].Tier);
                    if (found[current].Tier == WishTier.SuperPremium)
                        confetti.Start();
                    Refresh();
                    arrived?.Invoke();
                    arrived = null;
                }

                // The card springs up out of a flash; then the stamp lands on it.
                var age = now - shownAt;
                var k = Mathf.Clamp01(age / 0.36f) - 1;
                var spring = Mathf.Max(0.01f, 1 + 2.7f * k * k * k + 1.7f * k * k);
                card.localScale = all.localScale = Vector3.one * (summary ? 1 : spring);
                var fade = Mathf.Clamp01(age / 0.3f);
                flash.gameObject.SetActive(!summary && fade < 1);
                flash.color = WithAlpha(Paper, 0.9f * (1 - fade));
                flash.rectTransform.localScale = Vector3.one * (0.6f + 1.6f * fade);
                var land = Mathf.Clamp01((age - 0.24f) / 0.18f);
                stamp.localScale = Vector3.one * (land <= 0 ? 0.001f : 1.7f - 0.7f * land);
            }
        }
    }
}
