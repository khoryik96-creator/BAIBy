using System;
using System.Collections.Generic;
using System.Linq;
using BAIby.Application;
using BAIby.Character;
using BAIby.Simulation;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // Better food, crowns and crown coins (docs/crowns.md). Feeding a cat or dog offers three bowls once there are stars for a
    // better one. A chip beside the Paw Power says how many days the crown is away; a tap opens its sheet, where a crowned
    // pet's coins are collected. The day a pet earns its crown is celebrated over the whole screen.
    public sealed partial class NurseryPreview
    {
        private Button crownChip;
        private Image crownChipArt;
        private Text crownChipLabel;
        private Image crownChipDot;
        private float crownChipPop = -10;
        private int crownChipPoints = -1, crownChipSlot = -1;
        private CrownPanel crownPanel;
        private PetPanel crownBack;
        private FoodPanel foodPanel;
        private CrownMoment crownMoment;
        private float crownCheckAt;
        private float fedAt = -10;
        // Told already though the save that remembers it failed: not again until the game opens next.
        private readonly HashSet<int> crownsTold = new HashSet<int>();

        private bool CrownMomentShown => crownMoment != null && crownMoment.Shown;

        private static string FoodName(PetFood food) => food == PetFood.Royal ? "Royal" : food == PetFood.Special ? "Special" : "Everyday";

        private static string FoodArt(PetFood food) => food == PetFood.Royal ? "RoyalBowl" : food == PetFood.Special ? "SpecialBowl" : "KibbleBowl";

        private static string CoinsWord(int coins) => coins == 1 ? "crown coin" : "crown coins";

        // ---- the chip in the pet's room

        private void BuildCrownChip(RectTransform top)
        {
            crownChip = Chunk("Crown", top, OpenCrown, Paper);
            SoftShapes.Pill(crownChip.image);
            crownChip.image.raycastPadding += new Vector4(-6, -10, -10, -10);
            crownChipArt = ArtAt("Crown Art", crownChip.transform, "Crown", new Vector2(0, 0.5f), new Vector2(37, 1), 46);
            crownChipLabel = Label("Crown Days", crownChip.transform, "", 32, Ink, TextAnchor.MiddleLeft, new Vector2(68, 0), Vector2.one,
                Vector2.zero, FontStyle.Bold);
            crownChipLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            crownChipDot = Dot("Crown Dot", crownChip.transform);
            crownChip.gameObject.SetActive(false);
        }

        private bool CrownChipShown => crownChip != null && crownChip.gameObject.activeSelf;

        private float CrownChipWidth => crownChipLabel.text.Length == 0 ? 74 : 68 + TextWidth(crownChipLabel) + 22;

        private void PaintCrownChip()
        {
            if (crownChip == null)
                return;
            var card = view == HouseholdView.PetRoom ? household?.CrownOf(petSlot) : null;
            crownChip.gameObject.SetActive(card != null && homeChip.gameObject.activeSelf);
            if (card == null)
                return;
            crownChipArt.color = new Color(1, 1, 1, card.HasCrown ? 1 : 0.45f);
            crownChipLabel.text = !card.HasCrown ? card.Crown.DaysLeft(PetFood.Everyday) + "d" : card.Waiting > 0 ? "+" + card.Waiting : "";
            crownChipDot.gameObject.SetActive(card.Waiting > 0);
            // A day that has just counted makes it jump.
            if (crownChipSlot == petSlot && card.Crown.Points > crownChipPoints)
                crownChipPop = Time.unscaledTime;
            (crownChipSlot, crownChipPoints) = (petSlot, card.Crown.Points);
        }

        // ---- better food

        // Whether a tap on Feed offers a choice: a cat or dog that would eat. Without the stars for a better bowl it still shows
        // what there is to save for; only the very first meal is simply served.
        private bool OffersFood(PetState state) => state != null && PetFoods.HasChoice(state.Species) &&
            (household.CanAfford(PetFood.Special) || household.CanAfford(PetFood.Royal) || household.CrownOf(petSlot)?.Crown.Points > 0) &&
            !household.IsResting(petSlot) && !household.IsTooFull(petSlot);

        private void OpenFood()
        {
            var state = FindCompanion(petSlot)?.PetState;
            if (state == null)
                return;
            foodPanel.Show(state.Name, state.Food, household.CrownOf(petSlot), household.CanAfford, household.RoyalBowls);
            ShowPetPanel(PetPanel.Food);
        }

        private void FeedWith(PetFood food)
        {
            if (!household.CanAfford(food))
            {
                // The shop itself never opens from a meal.
                if (PetFoods.ComesInBags(food))
                {
                    foodPanel.Say("Royal pellets are in the grown-ups' shop.");
                    return;
                }

                var missing = PetFoods.Stars(food) - household.Progress.Stars;
                foodPanel.Say(missing == 1 ? "1 more star to go!" : $"{missing} more stars to go!");
                return;
            }

            ShowPetPanel(PetPanel.Care);
            CarePet(PetVerb.Feed, food);
        }

        // What a better bowl adds to the words after a meal.
        private static string FeastLine(PetFood food) =>
            food == PetFood.Royal ? "A royal feast! " : food == PetFood.Special ? "Ooh, the special pellets! " : "";

        // ---- the crown's sheet

        private void BuildCrownPanels()
        {
            foodPanel = new FoodPanel(Tray("Food Panel", false, FoodPanel.Height), () => ShowPetPanel(PetPanel.Care), FeedWith);
            crownPanel = new CrownPanel(Tray("Crown Panel", false, CrownPanel.Height), () => ShowPetPanel(crownBack), CollectCoins, () => ShowFamily(petSlot));
        }

        private void OpenCrown()
        {
            if (household?.CrownOf(petSlot) == null)
                return;
            crownBack = petPanel == PetPanel.Moment && shownEvent != null ? PetPanel.Moment : PetPanel.Care;
            ShowPetPanel(PetPanel.Crown);
        }

        private void ShowCrownPanel(PetState state) => crownPanel.Show(state.Name, household.CrownOf(petSlot), household.CrownCoins, household.Now);

        // Every coin that waits, whoever gave it.
        private void CollectCoins()
        {
            int got;
            try
            {
                got = household.CollectCrownCoins().Sum(one => one.Coins);
            }
            catch (Exception error)
            {
                ReportFailure(error, "The coins couldn't be saved. Please try again.");
                return;
            }

            if (got <= 0)
                return;
            Sfx("present");
            FloatHearts(Mathf.Min(8, 2 + got), "CrownCoin");
            PaintCrownChip();
            LayoutTopStack();
            UpdateHomeDot();
            if (view == HouseholdView.PetRoom && petPanel == PetPanel.Crown && FindCompanion(petSlot)?.PetState is PetState state)
            {
                petStage.Boop();
                ShowCrownPanel(state);
            }
            else if (view == HouseholdView.Home)
            {
                home.Refresh(household);
            }
        }

        // ---- the day it earns its crown

        // The crown is put on once the household has been told.
        private bool WearsCrown(int slot) => household.HasCrown(slot) && (crownsTold.Contains(slot) || !household.NewCrowns.Contains(slot));

        private void UpdateCrowns()
        {
            var now = Time.unscaledTime;
            crownMoment?.Tick(now, Time.unscaledDeltaTime);
            crownPanel?.Tick();
            if (CrownChipShown)
            {
                var pop = Mathf.Clamp01((now - crownChipPop) / 0.6f);
                crownChip.transform.localScale = Vector3.one * (1 + 0.22f * Mathf.Sin(pop * Mathf.PI) * (1 - pop * 0.4f));
            }

            if (now < crownCheckAt || household == null)
                return;
            crownCheckAt = now + 0.5f;
            PreviewCrowns();
            // It waits for the meal that earned it to be eaten, and for anything else over the screen.
            if (now - fedAt < 2.4f || CrownMomentShown || HeartsCardShown || MeetCardShown || road?.Shown == true || unlockCard?.Shown == true ||
                !HeartsMayInterrupt)
                return;
            var news = household.NewCrowns.Where(slot => !crownsTold.Contains(slot) && !household.IsResting(slot)).ToList();
            if (news.Count > 0)
                ShowCrownMoment(view == HouseholdView.PetRoom && news.Contains(petSlot) ? petSlot : news[0]);
        }

        private void ShowCrownMoment(int slot)
        {
            var state = FindCompanion(slot)?.PetState;
            if (state == null)
                return;
            crownMoment ??= new CrownMoment(this, safeArea, CloseCrownMoment);
            crownMoment.Show(slot, state.Name, PictureOf(PetPortrait(state)));
            Sfx("levelup");
        }

        private void CloseCrownMoment()
        {
            var slot = crownMoment.Slot;
            crownMoment.Hide();
            crownsTold.Add(slot);
            crownCheckAt = Time.unscaledTime + 1.2f;
            try
            {
                household.SeeCrown(slot);
                crownsTold.Remove(slot);
            }
            catch (Exception)
            {
                // It is told again the next time the game opens.
            }

            if (view == HouseholdView.PetRoom && petSlot == slot)
            {
                petStage.SetCrown(true, true);
                petStage.Boop();
                Sfx("star", 0.8f);
                LayoutTopStack();
            }
            else if (view == HouseholdView.Home)
            {
                home.Show(household, PlaytestOn, DeveloperModeOn, false);
            }
        }

#if UNITY_WEBGL || UNITY_EDITOR || DEVELOPMENT_BUILD
        private static bool previewCrownDone;
#endif

        // Web and development builds only, in developer mode: "?dev=1&crown=1" brings every pet to its last meal before its crown,
        // and gives those with a crown a coin.
        private void PreviewCrowns()
        {
#if UNITY_WEBGL || UNITY_EDITOR || DEVELOPMENT_BUILD
            if (previewCrownDone || household == null || !DeveloperModeOn)
                return;
            previewCrownDone = true;
            var url = UnityEngine.Application.absoluteURL ?? string.Empty;
            if (url.Contains("?crown=1") || url.Contains("&crown=1"))
                household.PreviewCrowns();
#endif
        }

        // A crown on a pet's picture that stands with its feet at a point of the crown's anchor, and is this large.
        private void CrownOn(Image crown, PetPicture pet, Vector2 feet, Vector2 fit)
        {
            crown.enabled = pet.Sprite != null && pet.Box.width > 0 && crown.sprite != null;
            if (!crown.enabled)
                return;
            var whole = new Vector2(fit.x / pet.Box.width, fit.y / pet.Box.height);
            var seat = petStage.PortraitCrown(pet.Sprite);
            var size = whole.x * PetVisuals.CrownShare;
            var rect = crown.rectTransform;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = Vector2.one * size;
            rect.anchoredPosition = feet + new Vector2((seat.x - pet.Box.center.x) * whole.x, (seat.y - pet.Box.yMin) * whole.y + size * PetVisuals.CrownRise);
        }

        // The three bowls: what each is good for, and its price.
        private sealed class FoodPanel
        {
            private const float CardsTop = 92, CrownRow = 214, PriceTop = 262, CardHeight = 330;
            private const float NoteHeight = 58;
            public const float Height = CardsTop + CardHeight + NoteHeight;

            private readonly RectTransform content;
            private readonly Text title;
            private readonly Text note;
            private readonly Bowl[] bowls = new Bowl[3];

            public GameObject Root { get; }
            public Button Close { get; }
            public Button Chosen { get; private set; }

            private sealed class Bowl
            {
                public PetFood Food;
                public Button Button;
                public GameObject Crown;
                public Text Days;
                public PriceTag Price;
            }

            public FoodPanel(RectTransform content, Action close, Action<PetFood> feed)
            {
                this.content = content;
                Root = content.parent.gameObject;
                (title, Close) = SheetTitle("Food Heading", content, "", "Close food", close);
                for (var i = 0; i < 3; i++)
                {
                    var food = (PetFood)i;
                    var bowl = bowls[i] = new Bowl { Food = food };
                    bowl.Button = ActionButton(FoodName(food) + " bowl", content, 0, 1, 0, 0, () => feed(food), Paper, Ink);
                    SoftShapes.Radius(bowl.Button.image, Px(20));
                    var card = bowl.Button.transform;
                    ArtAt("Bowl Art", card, FoodArt(food), new Vector2(0.5f, 1), new Vector2(0, -68), 118);
                    var name = bowl.Button.GetComponentInChildren<Text>();
                    name.text = FoodName(food);
                    PlaceFromTop(name.rectTransform, 0, 1, 128, 168, 8, 8);
                    FitText(name, 24, 33);
                    var good = Label("Bowl Good", card, food == PetFood.Royal ? "Full 2x longer" : food == PetFood.Special ? "Full 1.5x longer" : "A good meal",
                        25, Secondary, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero);
                    PlaceFromTop(good.rectTransform, 0, 1, 168, 204, 12, 12);
                    FitText(good, 17, 25);
                    var crown = Box("Bowl Crown", card, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                    PlaceFromTop(crown, 0, 1, CrownRow, CrownRow + 40);
                    bowl.Crown = crown.gameObject;
                    ArtAt("Crown Art", crown, "Crown", new Vector2(0.5f, 0.5f), new Vector2(-54, 1), 36);
                    bowl.Days = Label("Crown Days", crown, "", 26, Ink, TextAnchor.MiddleLeft, new Vector2(0, 0), Vector2.one, Vector2.zero, FontStyle.Bold);
                    bowl.Days.rectTransform.anchorMin = new Vector2(0.5f, 0);
                    bowl.Days.rectTransform.offsetMin = new Vector2(-28, 0);
                    bowl.Days.horizontalOverflow = HorizontalWrapMode.Overflow;
                    bowl.Price = new PriceTag("Bowl Price", card, new Vector2(0.5f, 0), new Vector2(0, 39));
                }

                note = Label("Food Note", content, "", 26, Secondary, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                FitText(note, 20, 26);
                Root.SetActive(false);
            }

            public void Show(string name, PetFood last, CrownCard card, Func<PetFood, bool> affordable, int royal)
            {
                title.text = "Feed " + name;
                var crowned = card == null || card.HasCrown;
                var height = crowned ? CardHeight - (PriceTop - CrownRow) : CardHeight;
                foreach (var bowl in bowls)
                {
                    var i = (int)bowl.Food;
                    PlaceFromTop((RectTransform)bowl.Button.transform, i / 3f, (i + 1) / 3f, CardsTop, CardsTop + height, i == 0 ? 3 : 7, i == 2 ? 3 : 7);
                    var enough = affordable(bowl.Food);
                    bowl.Button.image.color = !enough ? Mist : bowl.Food == last ? Honey : Paper;
                    Sticker(bowl.Button.image, 3, enough ? 4 : 0);
                    bowl.Crown.SetActive(!crowned);
                    if (!crowned)
                        bowl.Days.text = DaysOld(card.Crown.DaysLeft(bowl.Food));
                    if (PetFoods.ComesInBags(bowl.Food))
                        bowl.Price.Show(enough ? null : "Bag", enough ? royal + " left" : "Shop", enough ? Fern : Cream, !enough);
                    else if (PetFoods.Stars(bowl.Food) == 0)
                        bowl.Price.Show(null, "Free", Fern);
                    else
                        bowl.Price.ShowPrice(PetFoods.Stars(bowl.Food), enough);
                    if (bowl.Food == last)
                        Chosen = bowl.Button;
                }

                PlaceFromTop(note.rectTransform, 0, 1, CardsTop + height + 10, CardsTop + height + NoteHeight - 4);
                note.text = crowned ? $"Good food keeps {name} full for longer."
                    : !card.FedToday ? $"Every day you feed {name} brings the crown closer."
                    : card.TodaysBest == PetFood.Royal ? "Today counts as a royal day already!"
                    : "Today counts already. A better bowl counts more.";
                SetSheetHeight(content, CardsTop + height + NoteHeight);
            }

            public void Say(string text) => note.text = text;
        }

        // How far away the crown is, and what a crowned pet has given.
        private sealed class CrownPanel
        {
            private const float ArtTop = 96, ArtSize = 168, Lead = 200;
            private const float TodayTop = ArtTop + ArtSize + 18, TodayHeight = 68;
            private const float FoodsTop = TodayTop + TodayHeight + 16, FoodsHeight = 160;
            private const float NoteHeight = 52, ButtonHeight = 92;
            public const float Height = FoodsTop + FoodsHeight + 16 + NoteHeight;

            private readonly RectTransform content;
            private readonly Text title;
            private readonly PriceTag purse;
            private readonly Image art;
            private readonly Text big;
            private readonly Text words;
            private readonly GameObject track;
            private readonly Image fill;
            private readonly Image today;
            private readonly Image todayArt;
            private readonly Text todayText;
            private readonly GameObject foods;
            private readonly Text[] days = new Text[3];
            private readonly Text note;
            private readonly Button collect;
            private readonly Button family;
            private float shownAt = -10;
            private float target;

            public GameObject Root { get; }
            public Button Close { get; }

            public CrownPanel(RectTransform content, Action close, Action collect, Action family)
            {
                this.content = content;
                Root = content.parent.gameObject;
                (title, Close) = SheetTitle("Crown Heading", content, "", "Close crown", close);
                purse = new PriceTag("Crown Coins", content, Vector2.one, new Vector2(-CloseSize - 24, -40));

                art = ArtAt("Crown Big", content, "Crown", Vector2.up, new Vector2(92, -ArtTop - ArtSize / 2), ArtSize);
                big = Label("Crown Number", content, "", 76, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                FitText(big, 40, 76);
                PlaceFromTop(big.rectTransform, 0, 1, ArtTop, ArtTop + 86, Lead, 0);
                words = Label("Crown Words", content, "", 29, Secondary, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                FitText(words, 22, 29);
                PlaceFromTop(words.rectTransform, 0, 1, ArtTop + 82, ArtTop + 122, Lead + 2, 0);
                var bar = Box("Crown Progress", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(bar, 0, 1, ArtTop + 130, ArtTop + 160, Lead, 4);
                fill = Bar("Fill", bar, Honey);
                track = bar.gameObject;

                var row = Box("Crown Today", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(row, 0, 1, TodayTop, TodayTop + TodayHeight);
                today = Surface(row, Butter);
                SoftShapes.Radius(today, Px(18));
                todayArt = ArtAt("Today Art", row, "KibbleBowl", new Vector2(0, 0.5f), new Vector2(48, 0), 52);
                todayText = Label("Today Text", row, "", 28, Ink, TextAnchor.MiddleLeft, new Vector2(88, 0), Vector2.one, new Vector2(-20, 0), FontStyle.Bold);
                FitText(todayText, 21, 28);

                var table = Box("Crown Foods", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(table, 0, 1, FoodsTop, FoodsTop + FoodsHeight);
                SoftShapes.Radius(Surface(table, Mist), Px(20));
                foods = table.gameObject;
                for (var i = 0; i < 3; i++)
                {
                    var cell = Box("Food " + (PetFood)i, table, new Vector2(i / 3f, 0), new Vector2((i + 1) / 3f, 1), Vector2.zero, Vector2.zero);
                    ArtAt("Food Art", cell, FoodArt((PetFood)i), new Vector2(0.5f, 1), new Vector2(0, -50), 84);
                    days[i] = Label("Food Days", cell, "", 30, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                    PlaceFromTop(days[i].rectTransform, 0, 1, 96, 146, 4, 4);
                    FitText(days[i], 22, 30);
                }

                note = Label("Crown Note", content, "", 26, Secondary, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                FitText(note, 20, 26);
                this.collect = ActionButton("Collect crown coins", content, 0, 1, 0, 0, collect, Fern, Ink);
                FitText(this.collect.GetComponentInChildren<Text>(), 26, 38);
                this.family = ActionButton("Start a family", content, 0, 1, 0, 0, family, Paper, Ink);
                FitText(this.family.GetComponentInChildren<Text>(), 26, 38);
                Root.SetActive(false);
            }

            public void Show(string name, CrownCard card, int coins, DateTimeOffset now)
            {
                title.text = name + "'s crown";
                art.color = new Color(1, 1, 1, card.HasCrown ? 1 : 0.4f);
                purse.Root.SetActive(card.HasCrown || coins > 0);
                purse.Show("CrownCoin", Number(coins), Butter);
                title.rectTransform.offsetMax = new Vector2(-CloseSize - (purse.Root.activeSelf ? 170 : 16), title.rectTransform.offsetMax.y);
                var left = card.Crown.DaysLeft(PetFood.Everyday);
                track.SetActive(!card.HasCrown);
                target = card.Crown.Points / (float)PetCrown.Needed;
                shownAt = Time.unscaledTime;
                collect.gameObject.SetActive(card.Waiting > 0);
                // Cats and dogs have better food, and babies.
                family.gameObject.SetActive(card.HasCrown && card.HasChoice);
                family.image.color = card.Waiting > 0 ? Paper : Fern;
                var choice = card.HasChoice && !card.HasCrown;
                foods.SetActive(choice);
                float y;
                if (card.HasCrown)
                {
                    big.text = "Crowned!";
                    words.text = card.Waiting > 0 ? $"{card.Waiting} {CoinsWord(card.Waiting)} {(card.Waiting == 1 ? "is" : "are")} waiting"
                        : "Gives a crown coin every 3 days";
                    today.color = Butter;
                    SetArt(todayArt, "CrownCoin");
                    todayText.text = card.NextCoinAt.HasValue ? "Next coin in " + ActionClock.Countdown(card.NextCoinAt.Value - now) : "";
                    note.text = card.HasChoice ? $"A crowned girl and boy can have a baby for {Families.Price} coins." : "Crown coins are for the cats' and dogs' babies.";
                    y = TodayTop + TodayHeight + 10;
                    if (card.Waiting > 0)
                    {
                        collect.GetComponentInChildren<Text>().text = "Collect";
                        PlaceFromTop((RectTransform)collect.transform, 0, 1, y + 6, y + 6 + ButtonHeight, 3, 3);
                        y += ButtonHeight + 18;
                    }

                    if (card.HasChoice)
                    {
                        PlaceFromTop((RectTransform)family.transform, 0, 1, y + 6, y + 6 + ButtonHeight, 3, 3);
                        y += ButtonHeight + 18;
                    }
                }
                else
                {
                    big.text = DaysOld(left);
                    words.text = "of meals from you to go";
                    today.color = card.FedToday ? FernSoft : Butter;
                    SetArt(todayArt, card.FedToday ? "Heart" : card.HasChoice ? "KibbleBowl" : "Treat");
                    todayText.text = card.FedToday ? "Today counts!" : $"Feed {name} yourself to count today.";
                    for (var i = 0; i < 3; i++)
                        days[i].text = DaysOld(card.Crown.DaysLeft((PetFood)i));
                    note.text = card.HasChoice ? $"With a crown, {name} gives coins and can have a baby." : $"With a crown, {name} gives a coin every 3 days.";
                    y = choice ? FoodsTop + FoodsHeight + 10 : TodayTop + TodayHeight + 10;
                }

                PlaceFromTop(note.rectTransform, 0, 1, y, y + NoteHeight - 8);
                SetSheetHeight(content, y + NoteHeight);
                Tick();
            }

            // The bar fills as the sheet opens.
            public void Tick()
            {
                if (!Root.activeInHierarchy && shownAt < Time.unscaledTime - 2)
                    return;
                var t = Mathf.Clamp01((Time.unscaledTime - shownAt) / 0.8f);
                SetBar(fill, target * (1 - (1 - t) * (1 - t) * (1 - t)));
            }
        }

        // Home's row for crown coins, once a pet has its crown.
        private sealed class CoinsCard
        {
            public const float Height = 116;
            private readonly NurseryPreview game;
            private readonly RectTransform root;
            private readonly RectTransform art;
            private readonly Text count;
            private readonly Text detail;
            private readonly Button collect;
            private readonly Button family;
            private float nextAt;

            public CoinsCard(NurseryPreview game, RectTransform parent)
            {
                this.game = game;
                root = Box("Crown coins", parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                var ground = Surface(root, Butter);
                SoftShapes.Radius(ground, Px(22));
                Edge(ground, 3);
                art = ArtAt("Crown coins Art", root, "CrownCoin", new Vector2(0, 0.5f), new Vector2(70, 0), 84).rectTransform;
                count = Label("Crown coins Count", root, "", 36, Ink, TextAnchor.LowerLeft, new Vector2(130, 0), Vector2.one, new Vector2(-226, 0), FontStyle.Bold);
                PlaceFromTop(count.rectTransform, 0, 1, 14, 62, 130, 226);
                FitText(count, 24, 36);
                detail = Label("Crown coins Detail", root, "", 25, Ink, TextAnchor.UpperLeft, Vector2.zero, Vector2.one, Vector2.zero);
                PlaceFromTop(detail.rectTransform, 0, 1, 64, 102, 130, 226);
                FitText(detail, 20, 25);
                collect = ActionButton("Collect coins", root, 1, 1, 0, 0, game.CollectCoins, Fern, Ink);
                collect.GetComponentInChildren<Text>().text = "Collect";
                NurseryPreview.Place((RectTransform)collect.transform, new Vector2(1, 0.5f), new Vector2(-20, 2), new Vector2(188, 78));
                // Nothing to collect: what they are for.
                family = ActionButton("Family", root, 1, 1, 0, 0, game.ShowFamily, Paper, Ink);
                NurseryPreview.Place((RectTransform)family.transform, new Vector2(1, 0.5f), new Vector2(-20, 2), new Vector2(188, 78));
                root.gameObject.SetActive(false);
            }

            // False while nobody has a crown and there is nothing to spend.
            public bool Show()
            {
                nextAt = Time.unscaledTime + 1;
                var home = game.household;
                DateTimeOffset? next = null;
                foreach (var companion in home.Companions)
                    if (home.CrownOf(companion.Slot)?.NextCoinAt is DateTimeOffset at && (!next.HasValue || at < next.Value))
                        next = at;
                var shown = next.HasValue || home.CrownCoins > 0;
                root.gameObject.SetActive(shown);
                if (!shown)
                    return false;
                var waiting = home.CrownCoinsWaiting;
                count.text = Number(home.CrownCoins) + " " + CoinsWord(home.CrownCoins);
                detail.text = waiting > 0 ? waiting + " waiting for you" : next.HasValue ? "Next in " + ActionClock.Countdown(next.Value - home.Now)
                    : "For a kitten or a puppy";
                collect.gameObject.SetActive(waiting > 0);
                family.gameObject.SetActive(waiting <= 0);
                return true;
            }

            public void Place(float top) => PlaceFromTop(root, 0, 1, top, top + Height);

            public void Tick()
            {
                if (!root.gameObject.activeInHierarchy)
                    return;
                if (Time.unscaledTime >= nextAt)
                    Show();
                // Coins that wait make it hop.
                var beat = Time.unscaledTime % 2.8f;
                art.anchoredPosition = new Vector2(70, collect.gameObject.activeSelf && beat < 0.5f ? 14 * Mathf.Sin(beat / 0.5f * Mathf.PI) : 0);
            }
        }

        // The pet, its crown coming down onto its head, and what it gives from now on.
        private sealed class CrownMoment
        {
            private const float PetTop = 190, PetHeight = 400;
            private const float WordsTop = PetTop + PetHeight + 26, GiftTop = WordsTop + 66, ButtonTop = GiftTop + 116;
            private const float Height = ButtonTop + 104;
            private const float LandAt = 0.7f, LandTime = 0.8f;

            private readonly RectTransform root;
            private readonly RectTransform rays;
            private readonly Confetti confetti;
            private readonly RectTransform stack;
            private readonly Text title;
            private readonly Image pet;
            private readonly Image crown;
            private readonly Button done;
            private readonly RectTransform gift;
            private readonly NurseryPreview game;
            private Vector2 crownRest;
            private float shownAt;
            private bool landed;

            public int Slot { get; private set; }
            public bool Shown => root.gameObject.activeSelf;

            public CrownMoment(NurseryPreview game, RectTransform safeArea, Action close)
            {
                this.game = game;
                root = Box("Crown Moment", safeArea, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                Surface(Box("Sky", root, Vector2.zero, Vector2.one, new Vector2(-800, -800), new Vector2(800, 800)), Butter).raycastTarget = true;
                rays = Box("Rays", root, new Vector2(0.5f, 0.58f), new Vector2(0.5f, 0.58f), new Vector2(-1500, -1500), new Vector2(1500, 1500));
                Surface(rays, Hex(0xFFF3CF));
                rays.gameObject.AddComponent<SunRays>();
                confetti = new Confetti(root);
                stack = Box("Crowned", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-StackWidth / 2, -Height / 2),
                    new Vector2(StackWidth / 2, Height / 2));
                title = Label("Title", stack, "", 58, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                FitText(title, 34, 58);
                PlaceFromTop(title.rectTransform, 0, 1, 0, 88);
                pet = Surface(Box("Pet", stack, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, Vector2.zero), Color.white);
                crown = ArtAt("Crown", stack, "Crown", new Vector2(0.5f, 1), Vector2.zero, 100);
                var words = Label("Words", stack, "All those meals from your hand!", 31, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero,
                    FontStyle.Bold);
                FitText(words, 24, 31);
                PlaceFromTop(words.rectTransform, 0, 1, WordsTop, WordsTop + 46);
                gift = Box("Gift", stack, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(gift, 0.08f, 0.92f, GiftTop, GiftTop + 88);
                var paper = Surface(gift, Paper);
                SoftShapes.Pill(paper);
                Edge(paper);
                ArtAt("Gift Art", gift, "CrownCoin", new Vector2(0, 0.5f), new Vector2(56, 0), 70);
                FitText(Label("Gift Words", gift, "A crown coin every 3 days", 32, Ink, TextAnchor.MiddleLeft, new Vector2(108, 0), Vector2.one,
                    new Vector2(-28, 0), FontStyle.Bold), 24, 32);
                done = ActionButton("Hooray!", stack, 0, 1, 0, 0, close, Fern, Ink);
                FitText(done.GetComponentInChildren<Text>(), 26, 42);
                PlaceFromTop((RectTransform)done.transform, 0.12f, 0.88f, ButtonTop, ButtonTop + 100);
                root.gameObject.SetActive(false);
            }

            public void Show(int slot, string name, PetPicture picture)
            {
                Slot = slot;
                title.text = name + " earned a crown!";
                var feet = new Vector2(0, -PetTop - PetHeight);
                picture.Stand(pet, feet, 460, PetHeight);
                game.CrownOn(crown, picture, feet, picture.Fit(460, PetHeight));
                crownRest = crown.rectTransform.anchoredPosition;
                shownAt = Time.unscaledTime;
                landed = false;
                confetti.Stop();
                root.SetAsLastSibling();
                root.gameObject.SetActive(true);
                done.Select();
                Tick(shownAt, 0);
            }

            public void Hide()
            {
                confetti.Stop();
                root.gameObject.SetActive(false);
            }

            public void Tick(float now, float delta)
            {
                if (!Shown)
                    return;
                root.SetAsLastSibling();
                rays.localRotation = Quaternion.Euler(0, 0, now * 5 % 360);
                confetti.Tick(delta);
                var age = now - shownAt;
                var k = Mathf.Clamp01(age / 0.35f) - 1;
                var fit = root.rect.height <= 0 ? 1 : Mathf.Min(1, (root.rect.height - 40) / Height);
                stack.localScale = Vector3.one * Mathf.Max(0.01f, (1 + 2.7f * k * k * k + 1.7f * k * k) * fit);

                // Down it comes, a little bounce, and the paper slips fly.
                var t = Mathf.Clamp01((age - LandAt) / LandTime);
                var drop = t < 0.6f ? 1 - t / 0.6f * (t / 0.6f) : 0.06f * Mathf.Sin((t - 0.6f) / 0.4f * Mathf.PI);
                crown.rectTransform.anchoredPosition = crownRest + new Vector2(0, drop * 330);
                crown.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 14) * 10 * (1 - t));
                crown.color = new Color(1, 1, 1, Mathf.Clamp01((age - LandAt) * 6));
                pet.rectTransform.localScale = new Vector3(1, 1 - 0.05f * Mathf.Sin(Mathf.PI * Mathf.Clamp01((t - 0.55f) / 0.3f)), 1);
                if (!landed && t >= 0.6f)
                {
                    landed = true;
                    confetti.Start();
                }

                gift.localScale = Vector3.one * Mathf.Clamp01((age - 1.6f) / 0.25f);
            }
        }
    }
}
