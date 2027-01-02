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
            crownChip.gameObject.SetActive(card != null && card.Waiting > 0 && homeChip.gameObject.activeSelf);
            if (card == null)
                return;
            crownChipArt.color = new Color(1, 1, 1, card.HasCrown ? 1 : 0.45f);
            crownChipLabel.text = "+" + card.Waiting;
            crownChipDot.gameObject.SetActive(card.Waiting > 0);
            // A day that has just counted makes it jump.
            if (crownChipSlot == petSlot && card.Crown.Points > crownChipPoints)
                crownChipPop = Time.unscaledTime;
            (crownChipSlot, crownChipPoints) = (petSlot, card.Crown.Points);
        }

        // ---- better food

        // Whether a tap on Feed opens the bowls: always for a cat or dog, hungry or not, so that its food can be switched. Only the
        // very first meal is simply served.
        private bool OffersFood(PetState state) => state != null && PetFoods.HasChoice(state.Species) && !household.IsResting(petSlot) &&
            (household.CrownOf(petSlot)?.Crown.Points > 0 || household.BowlsOf(PetFood.Special) + household.BowlsOf(PetFood.Royal) > 0);

        private void OpenFood()
        {
            if (!DrawFood())
                return;
            foodPanel.Say(string.Empty);
            ShowPetPanel(PetPanel.Food);
        }

        private bool DrawFood()
        {
            var state = FindCompanion(petSlot)?.PetState;
            if (state == null)
                return false;
            foodPanel.Show(state.Name, household.FoodOf(petSlot), household.BowlOf(petSlot), household.IsTooFull(petSlot), household.CrownOf(petSlot),
                household.BowlsOf);
            return true;
        }

        // Another bowl from now on: for the next meal, and for what the auto feeder serves.
        private void SwitchFood(PetFood food)
        {
            try
            {
                household.SwitchFood(petSlot, food);
            }
            catch (Exception error)
            {
                ReportFailure(error, "That couldn't be saved. Please try again.");
                return;
            }

            DrawFood();
            PaintFeedTile();
            foodPanel.Say(household.HasFood(food) ? string.Empty : $"{FoodName(food)} pellets come in bags of {Pantry.BowlsPerBag}.");
        }

        private void FeedFromBowl()
        {
            // (a full pet only nibbles, and that is everyday food)
            var food = household.IsTooFull(petSlot) ? PetFood.Everyday : household.BowlOf(petSlot);
            ShowPetPanel(PetPanel.Care);
            CarePet(PetVerb.Feed, food);
            PaintFeedTile();
        }

        // The pellets are in the grown-ups' shop, behind the grown-up's number.
        private void GetPellets()
        {
            premiumPanel.Aim(ShopShelf.Pets, null);
            OpenShop();
        }

        // The Feed tile shows the bowl this pet eats from.
        private void PaintFeedTile()
        {
            if (!PetFoods.HasChoice(shownSpecies))
                return;
            foreach (var tile in petMealTiles)
                if (tile != null && tile.name == "Pet care " + PetVerb.Feed)
                    SetArt(tile.GetComponent<TileFace>().Art, FoodArt(household.BowlOf(petSlot)));
        }

        // What a better bowl adds to the words after a meal.
        private static string FeastLine(PetFood food) =>
            food == PetFood.Royal ? "A royal feast! " : food == PetFood.Special ? "Ooh, the special pellets! " : "";

        // ---- the crown's sheet

        private void BuildCrownPanels()
        {
            foodPanel = new FoodPanel(Tray("Food Panel", false, FoodPanel.Height), () => ShowPetPanel(PetPanel.Care), SwitchFood, FeedFromBowl, GetPellets);
            crownPanel = new CrownPanel(Tray("Crown Panel", false, CrownPanel.Height), () => ShowPetPanel(crownBack), CollectCoins, () => ShowFamily(petSlot));
        }

        private void OpenCrown()
        {
            if (household?.CrownOf(petSlot) == null)
                return;
            crownBack = petPanel == PetPanel.Power ? PetPanel.Power : petPanel == PetPanel.Moment && shownEvent != null ? PetPanel.Moment : PetPanel.Care;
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

        // What a pet has on its head, on its picture that stands with its feet at a point of the image's anchor and is this large:
        // its hat, or else its crown.
        private void HeadOn(Image image, PetPicture pet, PetHat hat, bool crowned, Vector2 feet, Vector2 fit)
        {
            image.enabled = crowned || hat != PetHat.None;
            if (image.enabled)
                PutOnHead(image, pet, hat, feet, fit);
        }

        // A hat, or with None the crown.
        private static void PutOnHead(Image image, PetPicture pet, PetHat hat, Vector2 feet, Vector2 fit)
        {
            image.enabled = pet.Sprite != null && pet.Box.width > 0;
            if (!image.enabled)
                return;
            SetArt(image, PetHats.ArtOf(hat));
            var whole = new Vector2(fit.x / pet.Box.width, fit.y / pet.Box.height);
            var seat = pet.Seat;
            var size = whole.x * PetHats.WidthOf(hat);
            var rect = image.rectTransform;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = Vector2.one * size;
            rect.anchoredPosition = feet + new Vector2((seat.x - pet.Box.center.x) * whole.x, (seat.y - pet.Box.yMin) * whole.y + size * PetHats.RiseOf(hat));
        }

        // The hat of a pet that lives here, as it may be shown.
        private PetHat HatOf(HouseholdCompanion companion) =>
            companion?.PetState == null ? PetHat.None : ShownPet(companion.PetState.Appearance).Hat;

        // The three bowls and which one this pet eats from: a tap switches, and the button serves it.
        private sealed class FoodPanel
        {
            private const float CardsTop = 92, InfoTop = 184, CardHeight = 288;
            private const float ButtonTop = CardsTop + CardHeight + 30, ButtonHeight = 92;
            public const float Height = ButtonTop + ButtonHeight + 62;

            private readonly RectTransform content;
            private readonly Text title;
            private readonly Text note;
            private readonly Bowl[] bowls = new Bowl[3];
            private readonly Button feed, shop;

            public GameObject Root { get; }
            public Button Close { get; }
            public Button Chosen { get; private set; }

            private sealed class Bowl
            {
                public PetFood Food;
                public Button Button;
                public GameObject Crown;
                public Text Days;
                public Text Good;
                public PriceTag Left;
                public GameObject Tick;
            }

            public FoodPanel(RectTransform content, Action close, Action<PetFood> switchTo, Action serve, Action getBag)
            {
                this.content = content;
                Root = content.parent.gameObject;
                (title, Close) = SheetTitle("Food Heading", content, "", "Close food", close);
                for (var i = 0; i < 3; i++)
                {
                    var food = (PetFood)i;
                    var bowl = bowls[i] = new Bowl { Food = food };
                    bowl.Button = ActionButton(FoodName(food) + " bowl", content, 0, 1, 0, 0, () => switchTo(food), Paper, Ink);
                    SoftShapes.Radius(bowl.Button.image, Px(20));
                    PlaceFromTop((RectTransform)bowl.Button.transform, i / 3f, (i + 1) / 3f, CardsTop, CardsTop + CardHeight, i == 0 ? 3 : 7, i == 2 ? 3 : 7);
                    var card = bowl.Button.transform;
                    ArtAt("Bowl Art", card, FoodArt(food), new Vector2(0.5f, 1), new Vector2(0, -74), 126);
                    if (food == PetFood.Royal)
                        card.Find("Bowl Art").gameObject.AddComponent<Glitter>().Shown = true;
                    var name = bowl.Button.GetComponentInChildren<Text>();
                    name.text = FoodName(food);
                    PlaceFromTop(name.rectTransform, 0, 1, 140, 182, 8, 8);
                    FitText(name, 24, 33);
                    var good = Label("Bowl Good", card, food == PetFood.Royal ? "Full 2x longer" : food == PetFood.Special ? "Full 1.5x longer" : "",
                        25, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero);
                    PlaceFromTop(good.rectTransform, 0, 1, InfoTop, InfoTop + 40, 12, 12);
                    FitText(good, 17, 25);
                    bowl.Good = good;
                    var crown = Box("Bowl Crown", card, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                    PlaceFromTop(crown, 0, 1, InfoTop, InfoTop + 40);
                    bowl.Crown = crown.gameObject;
                    ArtAt("Crown Art", crown, "Crown", new Vector2(0.5f, 0.5f), new Vector2(-54, 1), 36);
                    bowl.Days = Label("Crown Days", crown, "", 26, Ink, TextAnchor.MiddleLeft, new Vector2(0, 0), Vector2.one, Vector2.zero, FontStyle.Bold);
                    bowl.Days.rectTransform.anchorMin = new Vector2(0.5f, 0);
                    bowl.Days.rectTransform.offsetMin = new Vector2(-28, 0);
                    bowl.Days.horizontalOverflow = HorizontalWrapMode.Overflow;
                    bowl.Left = new PriceTag("Bowls Left", card, new Vector2(0.5f, 0), new Vector2(0, 36));
                    var tick = ChosenMark("In the bowl", card, 48).rectTransform;
                    tick.anchorMin = tick.anchorMax = Vector2.one;
                    tick.anchoredPosition = new Vector2(-14, -14);
                    bowl.Tick = tick.gameObject;
                }

                feed = ActionButton("Serve food", content, 0, 1, 0, 0, serve, Fern, Ink);
                shop = ActionButton("Get a bag", content, 0, 1, 0, 0, getBag, Paper, Ink);
                shop.GetComponentInChildren<Text>().text = "Get a bag";
                WithIcon(shop, "Lock");
                note = Label("Food Note", content, "", 26, Secondary, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                FitText(note, 20, 26);
                PlaceFromTop(note.rectTransform, 0, 1, ButtonTop + ButtonHeight + 12, ButtonTop + ButtonHeight + 52);
                Root.SetActive(false);
            }

            // `chosen` is what the pet was switched to, `bowl` what it gets now: everyday food while the chosen bag is empty.
            public void Show(string name, PetFood chosen, PetFood inBowl, bool full, CrownCard card, Func<PetFood, int> left)
            {
                title.text = "Feed " + name;
                // One line says what a bowl is good for: how soon the crown, and after that how long it lasts.
                var crowned = card == null || card.HasCrown;
                foreach (var bowl in bowls)
                {
                    var bag = PetFoods.ComesInBags(bowl.Food);
                    var has = !bag || left(bowl.Food) > 0;
                    PelletCard(bowl.Button.image, bowl.Food, 4);
                    if (!bag)
                        bowl.Button.image.color = bowl.Food == chosen ? Honey : Paper;
                    bowl.Tick.SetActive(bowl.Food == chosen);
                    bowl.Crown.SetActive(!crowned);
                    bowl.Good.gameObject.SetActive(crowned);
                    if (!crowned)
                        bowl.Days.text = DaysOld(card.Crown.DaysLeft(bowl.Food));
                    if (!bag)
                        bowl.Left.Show(null, "Free", Paper);
                    else
                        bowl.Left.Show(has ? null : "Bag", has ? left(bowl.Food) + " left" : "Empty", has ? Paper : Cream, !has);
                    if (bowl.Food == chosen)
                        Chosen = bowl.Button;
                }

                var empty = chosen != inBowl;
                shop.gameObject.SetActive(empty);
                if (empty)
                    PlaceFromTop((RectTransform)shop.transform, 0, 0.5f, ButtonTop, ButtonTop + ButtonHeight, 3, 7);
                PlaceFromTop((RectTransform)feed.transform, empty ? 0.5f : 0, 1, ButtonTop, ButtonTop + ButtonHeight, empty ? 7 : 3, 3);
                // A full pet may still have a nibble while today doesn't count yet (crowns.md).
                var done = full && (crowned || card.FedToday);
                feed.GetComponentInChildren<Text>().text = done ? "Full for now" : full ? "A little nibble" : empty ? "Feed Everyday" : "Feed " + FoodName(inBowl);
                feed.interactable = !done;
                feed.image.color = done ? Mist : Fern;
                Sticker(feed.image, 3, done ? 0 : 4);
                SetSheetHeight(content, Height);
            }

            public void Say(string text) => note.text = text;
        }

        // How far away the crown is, and what a crowned pet has given.
        private sealed class CrownPanel
        {
            private const float ArtTop = 96, ArtSize = 168, Lead = 200;
            private const float TodayTop = ArtTop + ArtSize + 18, TodayHeight = 68;
            private const float ButtonHeight = 92;
            public const float Height = TodayTop + TodayHeight + 16;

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
                float y;
                if (card.HasCrown)
                {
                    big.text = "Crowned!";
                    words.text = card.Waiting > 0 ? $"{card.Waiting} {CoinsWord(card.Waiting)} {(card.Waiting == 1 ? "is" : "are")} waiting"
                        : "Gives a crown coin every 3 days";
                    today.color = Butter;
                    SetArt(todayArt, "CrownCoin");
                    todayText.text = card.NextCoinAt.HasValue ? "Next coin in " + ActionClock.Countdown(card.NextCoinAt.Value - now) : "";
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
                    todayText.text = card.FedToday ? "Today counts!" : $"Feed {name} and today counts.";
                    y = TodayTop + TodayHeight + 10;
                }

                SetSheetHeight(content, y + 6);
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
                var words = Label("Words", stack, "All those good meals!", 31, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero,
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
                game.HeadOn(crown, picture, PetHat.None, true, feet, picture.Fit(460, PetHeight));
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
