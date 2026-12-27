using System;
using System.Collections.Generic;
using System.Globalization;
using BAIby.Application;
using BAIby.Character;
using BAIby.Simulation;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    public sealed partial class NurseryPreview
    {
        // Choose is "Who's joining your home?"; PetAdoption picks species, breed and name; PetRoom is a pet's room.
        private enum HouseholdView { Adoption, Nursery, Home, Goodbye, Gate, MoreRooms, Settings, Journal, Wake, Choose, PetAdoption, PetRoom, Helpers, Looks, Reminders, Goals, Rescue, Shop, Premium, Offer, HomeReady, Certificate, Arcade, Upgrades, Badges, Wish, Trip, BigHouse, Friends, Fame, Show, Family }

        private HouseholdView view = HouseholdView.Adoption;
        private HouseholdSession household;
        private GameObject header;
        private Button homeChip;
        private Image homeDot;
        private Button switchChip;
        private Text switchLabel;
        private Image switchFace;
        private Button backToHome;
        private HomePanel home;
        private GoodbyePanel goodbye;
        private int goodbyeSlot;

        public void Open(HouseholdSession householdSession) => Open(householdSession, null, null, null);

        // ownedProducts reports what is owned and announces refunds and restores; store is the shop seam
        // (OfflineStoreFront where nothing is sold); playtestUnlocks is the developer toggle, null outside Web, Editor and
        // Development builds.
        public void Open(HouseholdSession householdSession, IEntitlements ownedProducts, IStoreFront store,
            IPlaytestUnlocks playtestUnlocks)
        {
            household = householdSession ?? throw new ArgumentNullException(nameof(householdSession));
            if (QuickTrips)
                household.TripHour = TimeSpan.FromSeconds(30);
            household.QuickFriends = QuickFriends;
            if (entitlements != null)
                entitlements.Changed -= OnEntitlementsChanged;
            entitlements = ownedProducts;
            storeFront.Changed -= OnStoreChanged;
            storeFront = store ?? new OfflineStoreFront();
            storeFront.Changed += OnStoreChanged;
            playtest = playtestUnlocks;
            if (entitlements != null)
                entitlements.Changed += OnEntitlementsChanged;
            adopt.interactable = true;
            var active = household.Active;
            (bool UnlockedSitting, bool UnlockedCrawling, bool UnlockedWalking) launch = default;
            Exception failure = null;
            try
            {
                // Every companion advances on launch, so time away counts the same for each of them.
                launch = household.AdvanceAll(active != null);
            }
            catch (Exception error)
            {
                failure = error;
            }

            refreshIn = 60;
            MeetTrip();
            // (the room of a pet that is out has nobody in it)
            if (active != null && !PetIsOut(active.Slot))
                launch = ShowCompanion(active, launch);
            else if (household.Companions.Count > 0)
                ShowHome();
            else
                StartAdoption();

            // A failed launch advance keeps the active companion's unlocks pending, so ShowCompanion
            // still plays them.
            if (failure != null)
                ReportUnlessAnnounced(failure, "Your progress couldn't be saved. Please try again.", launch);
            OfferHearts();
            if (LetVisitorsIn())
                TellVisitor();
        }

        // The chips at the right of a room's title: the other companion's face, and today's goals (NurseryPreview.GoalGuide).
        // They sit in whichever room's sheet is open (UpdateHouseholdChips moves them).
        private void BuildHeadingChips(RectTransform heading)
        {
            switchChip = Chunk("Switch companion", heading, SwitchToNext, Paper);
            switchChip.image.raycastPadding += new Vector4(-6, 0, -6, 0);
            var window = Box("Switch Window", switchChip.transform, Vector2.zero, Vector2.one, new Vector2(10, 9), new Vector2(-10, -9));
            window.gameObject.AddComponent<RectMask2D>();
            switchFace = Surface(Box("Switch Face", window, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-46, -92),
                new Vector2(46, 0)), Color.white);
            switchFace.preserveAspect = true;
            var badge = Surface(Box("Switch Badge", switchChip.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-28, -14),
                new Vector2(10, 24)), Azure);
            SoftShapes.Disc(badge);
            Edge(badge, 2);
            IconAt("Switch Icon", badge.transform, "Swap", Ink, new Vector2(0.5f, 0.5f), Vector2.zero, 24);
            // Who it switches to, in words, for whoever cannot see the face.
            switchLabel = Label("Switch Label", switchChip.transform, "", 24, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one,
                Vector2.zero);
            switchLabel.enabled = false;
            switchChip.gameObject.SetActive(false);

            goalsChip = HeadingChip("Goals chip", heading, TapGoalsChip, Butter, "Present", out goalsLabel);
            goalsArt = goalsChip.transform.Find("Goals chip Art").GetComponent<Image>();
            goalsChip.gameObject.SetActive(false);
        }

        private const float HeadingChipLead = 78;

        // A chip at the right of a sheet's title: a picture and a few words.
        private static Button HeadingChip(string objectName, Transform heading, Action tap, Color ground, string art, out Text label)
        {
            var chip = Chunk(objectName, heading, tap, ground);
            SoftShapes.Pill(chip.image);
            ArtAt(objectName + " Art", chip.transform, art, new Vector2(0, 0.5f), new Vector2(44, 1), 52);
            label = Label(objectName + " Label", chip.transform, "", 28, Ink, TextAnchor.MiddleLeft, new Vector2(HeadingChipLead, 0),
                Vector2.one, Vector2.zero, FontStyle.Bold);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            return chip;
        }

        private static float HeadingChipWidth(Text label) => PillWidth(label, HeadingChipLead) + 4;

        // A companion's picture as it looks now, with its own hair, coat and outfit.
        private Sprite CompanionPortrait(HouseholdCompanion companion) =>
            companion?.PetState != null ? PetPortrait(companion.PetState)
            : companion?.State != null ? BabyPortrait(companion.State) : null;

        private Sprite BabyPortrait(BabyState state) =>
            nursery.PhotoSprite(ShownLook(state.Appearance), (int)HouseholdRules.StageOf(state), false);

        private void BuildHome()
        {
            BuildPageLayer();
            home = new HomePanel(this, new Page("Home Panel", pageLayer, "Home Feedback"));
            BuildJourney();
            BuildShopPanel();
            BuildPremiumPanel();
            BuildWish();
            BuildTrips();
            BuildFriends();
            BuildFame();
            BuildRibbonShow();
            BuildFamilies();
            BuildMenu();
            goodbye = new GoodbyePanel(Tray("Goodbye Panel", false, GoodbyePanel.Height), ShowHome, ContinueGoodbye, ConfirmGoodbye);
            BuildRoomPanels();
            BuildAdoptionPanels();
            BuildPetRoom();
            BuildPawPanel();
            BuildCrownPanels();
            BuildShiny();
        }

        // The room a companion is in: a baby's own nursery, or the pets' room.
        private Sprite RoomPicture(HouseholdCompanion companion)
        {
            var theme = ShownTheme(companion.State?.NurseryTheme ?? household.PetRoomTheme);
            return PackedPictures.Room(theme);
        }

        // Shows the chosen view's trays and hides the others. The nursery's own panels follow activePanel.
        // The view that was last laid out.
        private HouseholdView viewShown = HouseholdView.Adoption;

        private void ApplyHouseholdView()
        {
            var nurseryShown = view == HouseholdView.Nursery && session?.State != null;
            var choosing = view == HouseholdView.Adoption || view == HouseholdView.Choose;
            var newHome = household == null || household.Companions.Count == 0;
            logo.Root.gameObject.SetActive(choosing && newHome);
            header.SetActive(view == HouseholdView.Nursery || choosing && !newHome || view == HouseholdView.PetAdoption ||
                view == HouseholdView.PetRoom || view == HouseholdView.Rescue || view == HouseholdView.HomeReady ||
                view == HouseholdView.BigHouse);
            welcome.SetActive(view == HouseholdView.Adoption);
            backToHome.gameObject.SetActive(view == HouseholdView.Adoption && household != null &&
                household.Companions.Count > 0);
            if (IsPage(view) || view == HouseholdView.BigHouse)
                pageBehind = view;
            else if (!IsSheet(view))
                pageBehind = HouseholdView.Nursery;
            if (!HintStays)
                HideReminderHint();
            else if (reminderHintSince >= 0)
                PlaceTopHint();
            if (view != viewShown)
                ClearFloating();
            viewShown = view;
            home.Root.SetActive(PageShown(HouseholdView.Home));
            goodbye.Root.SetActive(view == HouseholdView.Goodbye);
            ApplyRoomPanels();
            ApplyPages();
            UpdatePanelVisibility(nurseryShown);
            if (!nurseryShown)
                HideHealthChip();
            ApplyPetViews();
            ApplyBigHouse();
        }

        private void UpdateHouseholdChips(bool visible)
        {
            homeChip.gameObject.SetActive(visible);
            starPill.gameObject.SetActive(visible);
            UpdateStarPill();
            var next = visible ? NextCompanion() : null;
            switchChip.gameObject.SetActive(next != null);
            if (next != null)
            {
                switchLabel.text = "Switch to " + next.Name;
                switchFace.sprite = CompanionPortrait(next);
                switchFace.enabled = switchFace.sprite != null;
            }

            // A new sound's chip takes the goals' place in the nursery until it is answered; where a pet is out its name does.
            goalsChip.gameObject.SetActive(visible && !(view == HouseholdView.Nursery && session?.State?.HasPendingNewSound == true) &&
                !(view == HouseholdView.PetRoom && PetIsOut(petSlot)));
            ShowGoalsChip();
            var heading = view == HouseholdView.PetRoom ? petHead : careHead;
            if (heading != null && switchChip.transform.parent != heading)
            {
                switchChip.transform.SetParent(heading, false);
                goalsChip.transform.SetParent(heading, false);
            }

            UpdateHomeDot();
        }

        // A title waits with its present, or the show has a ribbon or a stage for the home's pet.
        private bool FameOrShowCalls => household != null && (household.Fame.CanOpen || household.ShowCalls);

        // Someone else needs something, a pet on a trip has a question or a bag to open, or something waits on Home.
        private void UpdateHomeDot() => homeDot.gameObject.SetActive(homeChip.gameObject.activeSelf &&
            (AnotherNeedsAttention() || household.HeartJar.IsFull || household.CrownCoinsWaiting > 0 || BabyCalls || WaitingAtGate > 0 || FameOrShowCalls || TripCalls && !(view == HouseholdView.PetRoom && petSlot == tripPet)));

        private void ShowHome()
        {
            if (household == null)
                return;

            view = HouseholdView.Home;
            ResetRoomTab();
            ApplyHouseholdView();
            var first = home.Show(household, PlaytestOn, DeveloperModeOn);
            home.ShowSound(SoundOff);
            if (first != null)
                first.Select();
            OpenPreviewShop();
        }

        private void ShowActiveCompanion()
        {
            var active = household?.Active;
            if (active == null)
                return;

            var failure = CommitHomeTime();
            var shown = ShowCompanion(active, default);
            if (failure != null)
                ReportUnlessAnnounced(failure, "Your progress couldn't be saved. Please try again.", shown);
        }

        private void OpenCompanion(int slot)
        {
            var failure = CommitHomeTime();
            try
            {
                household.Switch(slot);
            }
            catch (Exception error)
            {
                ReportFailure(error, "That room couldn't be opened. Please try again.");
                return;
            }

            var shown = ShowCompanion(household.Active, default);
            if (failure != null)
                ReportUnlessAnnounced(failure, "Your progress couldn't be saved. Please try again.", shown);
        }

        // Home only previews time, so leaving it commits every companion's advance, as a resume does.
        // Every companion advances alike, so decay still never depends on switching. Unlocks wait as
        // pending celebrations and the room that opens plays its own.
        private Exception CommitHomeTime()
        {
            if (view != HouseholdView.Home)
                return null;

            try
            {
                household.AdvanceAll(activeOnScreen: false);
                return null;
            }
            catch (Exception error)
            {
                return error;
            }
        }

        private void SwitchToNext()
        {
            var next = NextCompanion();
            if (next != null)
                OpenCompanion(next.Slot);
        }

        // Re-binds the nursery to a companion's session: its state, look and room theme. Switching never
        // advances time; milestones reached off screen are shown here, once. Returns what was announced.
        // A pet opens its own room.
        private (bool UnlockedSitting, bool UnlockedCrawling, bool UnlockedWalking) ShowCompanion(
            HouseholdCompanion companion, (bool UnlockedSitting, bool UnlockedCrawling, bool UnlockedWalking) unlocked)
        {
            if (companion.PetSession != null)
            {
                ShowPetRoom(companion);
                return unlocked;
            }

            session = companion.Session;
            view = HouseholdView.Nursery;
            activePanel = NurseryPanel.Care;
            nursery.ResetPresentation();
            var failure = TakeCelebrations(companion.Slot, ref unlocked);
            Paint(Reaction.None, unlocked);
            // A memory, once a day, when nothing was announced.
            var quiet = !unlocked.UnlockedSitting && !unlocked.UnlockedCrawling && !unlocked.UnlockedWalking;
            var chapter = quiet ? NoteToddler() ?? NoteKid() ?? NoteSchool() ?? NoteTeen() : null;
            if (chapter != null)
                status.text = chapter;
            else if (quiet && TryRecall(companion, out var memory))
                status.text = memory;
            // And a little moment with choices, about two days in three (its sheet opens below the status).
            if (quiet && failure == null)
                TryOpenLifeEvent(companion);
            if (failure != null)
                ReportUnlessAnnounced(failure, "Your progress couldn't be saved. Please try again.", unlocked);
            return unlocked;
        }

        // Adds the companion's pending celebrations to unlocked, once. When the write fails they stay
        // pending and are shown next time.
        private Exception TakeCelebrations(int slot,
            ref (bool UnlockedSitting, bool UnlockedCrawling, bool UnlockedWalking) unlocked)
        {
            try
            {
                foreach (var milestone in household.TakeCelebrations(slot))
                {
                    unlocked.UnlockedSitting |= milestone == CompanionMilestone.Sitting;
                    unlocked.UnlockedCrawling |= milestone == CompanionMilestone.Crawling;
                    unlocked.UnlockedWalking |= milestone == CompanionMilestone.Walking;
                    firstWordsWaiting |= milestone == CompanionMilestone.FirstWords;
                }

                return null;
            }
            catch (Exception error)
            {
                return error;
            }
        }

        private void StartBabyAdoption()
        {
            if (household == null || !household.CanAdopt)
                return;

            view = HouseholdView.Adoption;
            nameField.text = string.Empty;
            nursery.ResetPresentation();
            Paint(Reaction.None);
        }

        private void AskGoodbye(int slot)
        {
            var companion = FindCompanion(slot);
            if (companion == null || !companion.IsReadable)
                return;

            goodbyeSlot = slot;
            view = HouseholdView.Goodbye;
            ApplyHouseholdView();
            goodbye.Ask(companion.Name);
            goodbye.Keep.Select();
        }

        private void ContinueGoodbye()
        {
            var companion = FindCompanion(goodbyeSlot);
            if (companion == null || !companion.IsReadable)
                return;

            // With companions resting, the freed room goes straight to the next one in Home order.
            var next = household.NextToWake;
            goodbye.Confirm(companion.Name, next == null ? null : next.Name ?? "a resting little one");
        }

        private void ConfirmGoodbye()
        {
            if (LeftMeanwhile(goodbyeSlot))
                return;

            try
            {
                household.SayGoodbye(goodbyeSlot);
            }
            catch (Exception error)
            {
                if (FindCompanion(goodbyeSlot) != null)
                {
                    ReportFailure(error, "The goodbye couldn't be saved. Please try again.");
                    return;
                }

                // The record is already gone and only Home's list couldn't be saved; it is saved with
                // the next change. Leave the goodbye instead of offering a retry that can't apply.
                LeaveGoodbye();
                ReportFailure(error, "The goodbye is done, but Home couldn't be saved yet.");
                return;
            }

            LeaveGoodbye();
        }

        private void LeaveGoodbye()
        {
            goodbyeSlot = 0;
            if (household.Companions.Count == 0 && (household.CanAdopt || household.CanAdoptPet))
                StartAdoption();
            else
                ShowHome();
        }

        private HouseholdCompanion FindCompanion(int slot)
        {
            if (household == null)
                return null;

            foreach (var companion in household.Companions)
            {
                if (companion.Slot == slot)
                    return companion;
            }

            return null;
        }

        // The companion after the active one in Home order, so a switch is always one tap.
        private HouseholdCompanion NextCompanion()
        {
            var active = household?.Active;
            if (active == null)
                return null;

            var companions = household.Companions;
            var start = 0;
            for (var i = 0; i < companions.Count; i++)
            {
                if (companions[i] == active)
                    start = i;
            }

            for (var step = 1; step < companions.Count; step++)
            {
                var candidate = companions[(start + step) % companions.Count];
                if (candidate.IsReadable && !household.IsResting(candidate.Slot) && !PetIsOut(candidate.Slot))
                    return candidate;
            }

            return null;
        }

        private bool AnotherNeedsAttention()
        {
            var active = household?.Active;
            if (active == null)
                return false;

            // In the Big House everyone who is there shows how it is; from there "another" is anyone who is not.
            var inHouse = view == HouseholdView.BigHouse ? new HashSet<HouseholdCompanion>(household.HousePets) : null;
            foreach (var companion in household.Companions)
            {
                if ((inHouse == null ? companion != active : !inHouse.Contains(companion)) && companion.IsReadable && !household.IsResting(companion.Slot) && !PetIsOut(companion.Slot) &&
                    companion.NeedsAttention)
                    return true;
            }

            return false;
        }

        private static string StageTitle(BabyStage stage)
        {
            switch (stage)
            {
                case BabyStage.Walker: return "Early walker";
                case BabyStage.Crawler: return "Crawler";
                case BabyStage.Sitter: return "Early sitter";
                default: return "Newborn";
            }
        }

        // How a little one is, in the two words that fit beside their name on Home. needsCare turns the dot from green.
        private static string MoodWord(BabyState state, out bool needsCare)
        {
            const double low = 45;
            needsCare = true;
            switch (state.Care.Condition)
            {
                case CareCondition.Sick: return "Poorly";
                case CareCondition.UnderTheWeather: return "Unwell";
                case CareCondition.Recovering: return "On the mend";
            }

            if (state.Health < low)
                return "A bit pale";
            if (state.Cleanliness < low)
                return ToddlerChapter.IsToddler(state) || KidChapter.IsLittleKid(state) || SchoolChapter.IsSchoolKid(state) ||
                    TeenChapter.IsTeen(state) ? "Bath time" : "Diaper time";
            if (state.Energy < low)
                return "Sleepy";
            if (state.Satiety < low)
                return "Hungry";
            if (state.Comfort < low)
                return "Cuddle time";

            needsCare = false;
            return "Happy";
        }

        // Positions a rect by distances from its parent's top edge.
        private static void PlaceFromTop(RectTransform rect, float left, float right, float top, float bottom,
            float insetLeft = 0, float insetRight = 0)
        {
            rect.anchorMin = new Vector2(left, 1);
            rect.anchorMax = new Vector2(right, 1);
            rect.offsetMin = new Vector2(insetLeft, -bottom);
            rect.offsetMax = new Vector2(-insetRight, -top);
        }

        // Home: the family together in their own rooms, today's goals, and room for one more. Who needs something reads at a
        // glance: each one wears a name tag with a word and a dot.
        private sealed partial class HomePanel
        {
            private const float TopPad = PageHead.Top;
            private const float ChipSize = StarChip.Size;
            // Under the title and the line that says who lives here.
            public const float HeadBottom = TopPad + ChipSize + 46;
            // The space between two cards; a card that stands on a lip needs that much more under it.
            private const float Gap = 24;
            private const float FamilyHeight = 416;
            private const float FamilyLip = 5;
            // How far above their card's foot the little ones stand; their name tags sit just in front of their feet.
            private const float Floor = 92;
            private const float TagHeight = 68;

            private readonly NurseryPreview game;
            private readonly Page page;
            private readonly RectTransform content;
            private readonly RectTransform cards;
            private readonly Text heading;
            private readonly Text residents;
            private readonly StarChip stars;
            private readonly Image soundIcon;
            private readonly Text playtestBadge;
            private readonly RectTransform playtestChip;
            private readonly RectTransform founderChip;
            private readonly Text founderBadge;
            private readonly FameCard fame;
            private readonly JarCard jar;
            private readonly NestCard nest;
            private readonly CoinsCard coins;
            private readonly GardenCard garden;
            private readonly ShowCard ribbons;
            private readonly HomeTrip trip;
            private readonly TodayCard today;
            private readonly RectTransform full;
            private readonly Text fullDetail;
            private readonly Button more;
            private readonly RectTransform kept;
            private readonly RectTransform keptFaces;
            private readonly List<Resident> family = new List<Resident>();
            // The free room's words that change when a free wish comes in; none without that card.
            private (Text Detail, Text Wish, Image WishIcon) room;

            public GameObject Root => page.Root;
            public Text Feedback => page.Feedback;

            // One of the family on screen: what changes while Home is open.
            private sealed class Resident
            {
                public int Slot;
                public bool Alone;
                public float Room;
                public Image Portrait;
                public Image Crown;
                public RectTransform Tag;
                public Image Dot;
                public Text Name;
                public Text Word;
                public GameObject New;
                public RectTransform Power;
                public Text PowerLabel;
            }

            public HomePanel(NurseryPreview game, Page page)
            {
                this.game = game;
                this.page = page;
                content = page.Content;

                heading = Label("Home Heading", content, "Your home", 55, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one,
                    Vector2.zero, FontStyle.Bold);
                FitText(heading, 36, 55);
                residents = FromTop(Label("Home Rooms", content, "", 27, Secondary, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one,
                    Vector2.zero), 0, 1, TopPad + ChipSize + 4, TopPad + ChipSize + 42);

                // Household settings sit behind the parental gate; they hold Restore purchases.
                var grownUps = IconButton("Household settings", content, "Lock", () => game.RequestGate(game.ShowSettings), Paper);
                Place((RectTransform)grownUps.transform, Vector2.one, new Vector2(0, -TopPad), new Vector2(ChipSize, ChipSize));
                // Sound on or off: no gate, anyone may quieten the game.
                var sound = IconButton("Home sound", content, "Sound", game.ToggleSound, Paper);
                Place((RectTransform)sound.transform, Vector2.one, new Vector2(-ChipSize - 14, -TopPad), new Vector2(ChipSize, ChipSize));
                soundIcon = sound.transform.Find("Home sound Icon").GetComponent<Image>();
                stars = new StarChip("Home progress", content, game.ShowGoals);

                playtestChip = Box("Home playtest chip", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                playtestBadge = Badge(playtestChip, "Home playtest badge", "Playtest unlocks", FernSoft);
                // The Founder pack's badge, for grown-ups who support the game.
                founderChip = Box("Home founder chip", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                founderBadge = Badge(founderChip, "Home founder badge", "Founder", Butter);

                cards = Box("Home Cards", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                fame = new FameCard(game, content);
                jar = new JarCard(game, content);
                nest = new NestCard(game, content);
                coins = new CoinsCard(game, content);
                garden = new GardenCard(game, content);
                ribbons = new ShowCard(game, content);
                trip = new HomeTrip(game, content);
                today = new TodayCard(content, game.ShowGoals);

                // Every room taken: a quiet card that only informs, with a small way to more rooms behind the gate.
                full = Box("Home full", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                Quiet(full);
                ArtAt("Home full Art", full, "House", new Vector2(0, 0.5f), new Vector2(66, 0), 88);
                var fullTitle = Label("Home full Title", full, "Your home is full", 33, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one,
                    Vector2.zero, FontStyle.Bold);
                FitText(fullTitle, 26, 33);
                PlaceFromTop(fullTitle.rectTransform, 0, 1, 20, 64, 122, 238);
                fullDetail = Label("Home full Detail", full, "", 24, Secondary, TextAnchor.UpperLeft, Vector2.zero, Vector2.one, Vector2.zero);
                FitText(fullDetail, 21, 24);
                PlaceFromTop(fullDetail.rectTransform, 0, 1, 64, 130, 122, 252);
                more = ActionButton("More rooms", full, 1, 1, 0, 0, () => game.RequestGate(game.ShowMoreRooms), Paper, Ink);
                Place((RectTransform)more.transform, new Vector2(1, 0.5f), new Vector2(-18, 3), new Vector2(210, 80));
                var moreLabel = more.GetComponentInChildren<Text>();
                moreLabel.fontSize = 27;
                moreLabel.horizontalOverflow = HorizontalWrapMode.Overflow;

                kept = Box("Home Keepsakes Area", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                Quiet(kept);
                PlaceFromTop(Label("Home Keepsakes Heading", kept, "Keepsakes", 32, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one,
                    Vector2.zero, FontStyle.Bold).rectTransform, 0, 1, 14, KeptTop - 8, 28, 24);
                keptFaces = Box("Home keepsakes", kept, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            }

            private static Text FromTop(Text text, float left, float right, float top, float bottom)
            {
                PlaceFromTop(text.rectTransform, left, right, top, bottom);
                return text;
            }

            private static Text Badge(RectTransform chip, string objectName, string text, Color ground)
            {
                var surface = Surface(chip, ground);
                SoftShapes.Pill(surface);
                Edge(surface, 2);
                var label = Label(objectName, chip, text, 24, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero,
                    FontStyle.Bold);
                chip.gameObject.SetActive(false);
                return label;
            }

            // A card to read, not to press: flat, a shade deeper than the page.
            private static void Quiet(RectTransform card) => SoftShapes.Radius(Surface(card, Butter), Px(20));

            // The speaker shows whether sound is on (full ink) or off (faded).
            public void ShowSound(bool off) => soundIcon.color = off ? WithAlpha(Ink, 0.3f) : Ink;

            private void ShowProgress(CarerProgress progress)
            {
                const float buttons = 2 * (ChipSize + 14);
                var width = stars.Show(progress.Stars, buttons, TopPad);
                PlaceFromTop(heading.rectTransform, 0, 1, TopPad, TopPad + ChipSize, 0, buttons + width + 16);
            }

            // Brings the family up to date in place on the minute tick, so focus, a press in progress and any note survive it.
            // The states are previews; nothing is written.
            public void Refresh(HouseholdSession household)
            {
                ShowProgress(household.Progress);
                today.Show(household.Progress, household.Now);
                game.UpdateMenuDots();
                fame.Show();
                jar.Show();
                nest.Show();
                coins.Show();
                garden.Show();
                ribbons.Show();
                foreach (var one in family)
                    Describe(one, household);
                TellRoom(household);
            }

            public void Tick()
            {
                page.Tick();
                fame.Tick(Time.unscaledTime, Time.unscaledDeltaTime);
                jar.Tick();
                nest.Tick(Time.unscaledTime);
                coins.Tick();
                garden.Tick();
                ribbons.Tick(Time.unscaledTime);
                trip.Tick(Time.unscaledDeltaTime);
            }

            // A pet has set off, is back or has a question: who is at home changes, and the page stays where it was scrolled to.
            public void FollowTrip(HouseholdSession household) => Show(household, game.PlaytestOn, game.DeveloperModeOn, false);

            // Lays the page out for the household and returns the first of the family, for focus.
            public Button Show(HouseholdSession household, bool playtestOn, bool developerMode, bool fromTop = true)
            {
                ShowProgress(household.Progress);
                Clear();
                Feedback.text = string.Empty;
                playtestBadge.text = developerMode ? "Developer mode" : "Playtest unlocks";
                playtestChip.gameObject.SetActive(playtestOn || developerMode);
                founderChip.gameObject.SetActive(household.IsCosmeticUnlocked(CosmeticCatalog.FounderBadge));

                var awake = new List<HouseholdCompanion>();
                var others = new List<HouseholdCompanion>();
                HouseholdCompanion away = null;
                foreach (var companion in household.Companions)
                {
                    if (household.IsOut(companion.Slot) && companion.PetState != null)
                        away = companion;
                    else
                        (companion.IsReadable && !household.IsResting(companion.Slot) ? awake : others).Add(companion);
                }

                ShowResidents(awake, away);

                var y = TopPad + ChipSize + 42;
                var x = 0f;
                foreach (var (chip, label) in new[] { (founderChip, founderBadge), (playtestChip, playtestBadge) })
                {
                    if (!chip.gameObject.activeSelf)
                        continue;
                    var width = TextWidth(label) + 40;
                    PlaceFromTop(chip, 0, 0, y + 10, y + 54, x, -x - width);
                    x += width + 12;
                }

                y += x > 0 ? 54 + Gap : Gap - 4;

                heading.text = household.Fame.Title ?? "Your home";
                if (fame.Show())
                {
                    fame.Place(y);
                    y += FameCard.Height + Px(4) + Gap;
                }

                if (nest.Show())
                {
                    nest.Place(y);
                    y += NestCard.Height + Px(4) + Gap;
                }

                if (jar.Show())
                {
                    jar.Place(y);
                    y += JarCard.Height + Gap;
                }

                if (coins.Show())
                {
                    coins.Place(y);
                    y += CoinsCard.Height + Gap;
                }

                if (garden.Show())
                {
                    garden.Place(y);
                    y += GardenCard.Height + Px(5) + Gap;
                }

                // Above the family while there is something to do in it.
                var show = ribbons.Show();
                if (show && ribbons.Wants)
                {
                    ribbons.Place(y);
                    y += ShowCard.Height + Px(4) + Gap;
                }

                var travels = trip.Show();
                if (travels)
                {
                    trip.Place(y);
                    y += HomeTrip.Height + Px(4) + Gap;
                }

                Button first = null;
                if (household.HasBigHouse)
                {
                    first = game.HouseCard(cards, y);
                    y += HouseCardHeight + Px(5) + Gap;
                }

                for (var i = 0; i < awake.Count; i += 2)
                {
                    var button = FamilyCard(household, awake.GetRange(i, Math.Min(2, awake.Count - i)), y);
                    first ??= button;
                    y += FamilyHeight + Px(FamilyLip) + Gap;
                }

                foreach (var companion in others)
                {
                    var button = companion.IsReadable ? RestingRow(companion, y) : UnreadableRow(companion.Slot, y);
                    first ??= button;
                    y += ListRow.Height + 20;
                }

                if (others.Count > 0)
                    y += Gap - 12;

                if (show && !ribbons.Wants)
                {
                    ribbons.Place(y);
                    y += ShowCard.Height + Px(4) + Gap;
                }

                today.Show(household.Progress, household.Now);
                today.Place(y);
                y += TodayCard.Height + Px(4) + Gap;

                if (household.CanAdopt || household.CanAdoptPet)
                {
                    var adopt = RoomCard(household, y);
                    first ??= adopt;
                    y += RoomHeight + Gap;
                }

                full.gameObject.SetActive(household.IsFull);
                // With every place in the home open there are no more to be had.
                more.gameObject.SetActive(household.Capacity < HouseholdRules.PhysicalSlots);
                fullDetail.text = household.HasResting
                    ? "Wake someone to swap who has a room."
                    : household.Nest != null ? "The last room is kept for the baby."
                    : "Every room has a little one to care for.";
                if (household.IsFull)
                {
                    PlaceFromTop(full, 0, 1, y, y + 146);
                    y += 146 + Gap;
                }

                kept.gameObject.SetActive(household.Keepsakes.Count > 0);
                if (household.Keepsakes.Count > 0)
                {
                    var height = ShowKeepsakes(household.Keepsakes);
                    PlaceFromTop(kept, 0, 1, y, y + height);
                    y += height + Gap;
                }

                if (household.CanSayGoodbye)
                {
                    foreach (var companion in awake)
                    {
                        // (not in the middle of a trip)
                        if (game.OnTrip(companion.Slot))
                            continue;
                        Farewell(companion, y);
                        y += FarewellHeight + 2;
                    }
                }

                page.SetHeight(y);
                if (fromTop)
                    page.ScrollToTop();
                SettleText(content);
                return first != null || !travels ? first : trip.Button;
            }

            // Who lives here, or who is at home while a pet is out, in the longest words that fit on one line.
            private void ShowResidents(IReadOnlyList<HouseholdCompanion> awake, HouseholdCompanion away)
            {
                var names = new List<string>();
                foreach (var companion in awake)
                    names.Add(companion.Name);
                var together = names.Count == 0 ? string.Empty
                    : names.Count == 1 ? names[0]
                    : string.Join(", ", names.GetRange(0, names.Count - 1)) + " and " + names[names.Count - 1];
                var phrases = names.Count == 0
                    ? new[] { away == null ? "Someone could live here soon" : away.Name + " is out exploring" }
                    : away != null
                        ? new[] { together + (names.Count == 1 ? " is home" : " are home"), together, $"{names.Count} little ones are home" }
                    : new[] { together + (names.Count == 1 ? " lives here" : " live here"), together, $"{names.Count} little ones live here" };
                foreach (var phrase in phrases)
                {
                    residents.text = phrase;
                    if (TextWidth(residents) <= StackWidth)
                        return;
                }
            }

            private void Clear()
            {
                family.Clear();
                room = default;
                // Detach before destroying so the rebuilt cards are the only ones in the hierarchy this frame.
                foreach (var area in new[] { cards, keptFaces })
                    for (var i = area.childCount - 1; i >= 0; i--)
                    {
                        var child = area.GetChild(i);
                        child.gameObject.SetActive(false);
                        child.SetParent(null, false);
                        UnityEngine.Object.Destroy(child.gameObject);
                    }
            }

            // Up to two of the family in the first one's room.
            private Button FamilyCard(HouseholdSession household, IReadOnlyList<HouseholdCompanion> together, float top)
            {
                const float outline = 3;
                var root = Box("Home family " + together[0].Slot, cards, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(root, 0, 1, top, top + FamilyHeight);
                var card = Card(root, Peach, Px(26), FamilyLip);
                var rim = Px(outline) - 0.6f;
                var picture = Surface(Box("Room", card.transform, Vector2.zero, Vector2.one, new Vector2(rim, rim),
                    new Vector2(-rim, -rim)), Color.white);
                picture.sprite = game.RoomPicture(together[0]);
                picture.gameObject.AddComponent<PictureShape>().Set(Px(26) - rim, new Vector2(0.5f, 0.3f));

                Button first = null;
                for (var i = 0; i < together.Count; i++)
                {
                    var button = Portray(household, together[i], root, i / (float)together.Count, (i + 1f) / together.Count,
                        together.Count == 1);
                    first ??= button;
                }

                return first;
            }

            // One of the family, standing in the room behind a name tag; the active one's tag is yellow. A tap goes to them.
            private Button Portray(HouseholdSession household, HouseholdCompanion companion, RectTransform card, float left, float right,
                bool alone)
            {
                var name = "Home card " + companion.Name;
                var slot = companion.Slot;
                var root = Box(name, card, new Vector2(left, 0), new Vector2(right, 1), new Vector2(left > 0 ? 2 : 12, 0),
                    new Vector2(right < 1 ? -2 : -12, 0));
                Surface(root, Color.clear).raycastTarget = true;
                root.gameObject.AddComponent<PressBounce>();
                var one = new Resident { Slot = slot, Alone = alone, Room = (alone ? 420 : StackWidth / 2 - 18) };
                one.Portrait = Surface(Box(name + " Portrait", root, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, Vector2.zero),
                    Color.white);
                one.Crown = ArtAt(name + " Crown", root, "Crown", new Vector2(0.5f, 0), Vector2.zero, 40);

                var active = companion == household.Active;
                one.Tag = Box(name + (active ? " Selection" : " Tag"), root, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero,
                    Vector2.zero);
                var ground = Surface(one.Tag, active ? Honey : Paper);
                SoftShapes.Pill(ground);
                Sticker(ground, 2.5f, 3);
                one.Dot = Surface(Box(name + " Mood Dot", one.Tag, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(18, -11),
                    new Vector2(40, 11)), Fern);
                SoftShapes.Disc(one.Dot);
                Edge(one.Dot, 2);
                one.Name = Label("Label", one.Tag, companion.Name, 31, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero,
                    FontStyle.Bold);
                one.Name.horizontalOverflow = HorizontalWrapMode.Overflow;
                one.Word = Label(name + " Mood", one.Tag, "", 24, active ? Ink : Secondary, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one,
                    Vector2.zero);
                one.Word.horizontalOverflow = HorizontalWrapMode.Overflow;

                var news = Box(name + " New", root, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(62, FamilyHeight - 82),
                    new Vector2(150, FamilyHeight - 34));
                var berry = Surface(news, Berry);
                SoftShapes.Pill(berry);
                Edge(berry, 2);
                Label("New Label", news, "New!", 26, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                one.New = news.gameObject;

                // A pet's Paw Power, on the wall beside it.
                one.Power = Box(name + " Power", root, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, Vector2.zero);
                var plate = Surface(one.Power, Paper);
                SoftShapes.Pill(plate);
                Edge(plate, 2.5f);
                ArtAt("Power Art", one.Power, "Paw", new Vector2(0, 0.5f), new Vector2(32, 0), 38);
                one.PowerLabel = Label("Power Label", one.Power, "", 34, Ink, TextAnchor.MiddleLeft, new Vector2(56, 0), Vector2.one, Vector2.zero,
                    FontStyle.Bold);
                one.PowerLabel.horizontalOverflow = HorizontalWrapMode.Overflow;

                var button = root.gameObject.AddComponent<Button>();
                button.targetGraphic = one.Portrait;
                button.colors = Pressable();
                button.onClick.AddListener(Clicked);
                button.onClick.AddListener(() => game.OpenCompanion(slot));
                Describe(one, household);
                family.Add(one);
                return button;
            }

            // What changes with time: the picture, how they feel, and whether something happened while no one looked.
            private void Describe(Resident one, HouseholdSession household)
            {
                var baby = household.PreviewState(one.Slot);
                var pet = baby == null ? household.PreviewPetState(one.Slot) : null;
                if (baby == null && pet == null)
                    return;

                var needsCare = false;
                one.Word.text = baby != null ? MoodWord(baby, out needsCare) : PetMoodWord(pet, out needsCare);
                one.Dot.color = needsCare ? Berry : Fern;
                one.New.SetActive(household.HasCelebrations(one.Slot));
                var power = household.PawOf(one.Slot);
                one.Power.gameObject.SetActive(power != null);
                if (power != null)
                {
                    one.PowerLabel.text = Number(power.Power);
                    one.Power.offsetMin = new Vector2(10, -76);
                    one.Power.offsetMax = new Vector2(10 + 56 + TextWidth(one.PowerLabel) + 22, -20);
                }


                var sprite = baby != null ? game.BabyPortrait(baby) : game.PetPortrait(pet);
                one.Portrait.enabled = sprite != null;
                if (sprite != null)
                {
                    one.Portrait.sprite = sprite;
                    // Babies are measured by their height, pets by their width: a pet's picture may have room over its head.
                    var size = sprite.rect.size;
                    var scale = baby != null ? Mathf.Min(272 / size.x, 300 / size.y) : Mathf.Min(214 / size.x, 330 / size.y);
                    if (one.Alone)
                        scale = baby != null ? scale : Mathf.Min(scale * 1.35f, 330 / size.y);
                    var rect = one.Portrait.rectTransform;
                    rect.pivot = new Vector2(0.5f, 0);
                    rect.sizeDelta = size * scale;
                    rect.anchoredPosition = new Vector2(0, Floor);
                    one.Crown.gameObject.SetActive(pet != null && game.WearsCrown(one.Slot));
                    if (one.Crown.gameObject.activeSelf)
                    {
                        var picture = game.PictureOf(sprite);
                        game.CrownOn(one.Crown, picture, new Vector2((picture.Box.center.x - 0.5f) * size.x * scale, Floor + picture.Box.yMin * size.y * scale),
                            Vector2.Scale(size * scale, picture.Box.size));
                    }
                }

                // The tag hugs its words; a long name gets smaller letters before the word is ever cut.
                const float lead = 50, gap = 12, end = 24;
                one.Name.fontSize = 31;
                var word = TextWidth(one.Word);
                var name = TextWidth(one.Name);
                var most = one.Room - lead - gap - end - word;
                if (name > most)
                {
                    one.Name.fontSize = Mathf.Max(20, Mathf.FloorToInt(31 * most / name));
                    name = TextWidth(one.Name);
                }

                var width = lead + name + gap + word + end;
                one.Tag.offsetMin = new Vector2(-width / 2, 26);
                one.Tag.offsetMax = new Vector2(width / 2, 26 + TagHeight);
                one.Name.rectTransform.offsetMin = new Vector2(lead, 0);
                one.Name.rectTransform.offsetMax = Vector2.zero;
                one.Word.rectTransform.offsetMin = new Vector2(lead + name + gap, 0);
                one.Word.rectTransform.offsetMax = Vector2.zero;
            }

            // One who rests while every room is taken: safe, unchanged, and a tap away from their journal.
            private Button RestingRow(HouseholdCompanion companion, float top)
            {
                var slot = companion.Slot;
                var name = "Home card " + companion.Name;
                var row = new ListRow(name, cards, "Moon", companion.Name, "Resting, safe and sound", () => game.OpenJournal(slot), RowEnd.None);
                row.Place(top);
                row.Detail.gameObject.name = name + " Resting";
                row.Art.gameObject.name = name + " Portrait";
                var portrait = game.CompanionPortrait(companion);
                if (portrait != null)
                    row.Art.sprite = portrait;
                row.Art.color = new Color(1, 1, 1, 0.6f);
                var wake = ActionButton("Wake " + companion.Name, row.Button.transform, 1, 1, 0, 0, () => game.AskWake(slot), Fern, Ink);
                wake.GetComponentInChildren<Text>().text = "Wake";
                Place((RectTransform)wake.transform, new Vector2(1, 0.5f), new Vector2(-14, 3), new Vector2(136, 66));
                wake.image.raycastPadding += new Vector4(-8, -6, -14, -10);
                return row.Button;
            }

            private Button UnreadableRow(int slot, float top)
            {
                var card = Box("Home card slot " + slot, cards, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(card, 0, 1, top, top + ListRow.Height);
                Quiet(card);
                ArtAt("Unreadable Art", card, "Lock", new Vector2(0, 0.5f), new Vector2(54, 0), 62);
                Label("Unreadable Title", card, "Couldn't open this save", 29, Ink, TextAnchor.LowerLeft, new Vector2(102, 46), Vector2.one,
                    new Vector2(-18, -4), FontStyle.Bold);
                FitText(Label("Unreadable Detail", card, "It's kept safe and still uses a room.", 24, Secondary, TextAnchor.UpperLeft,
                    new Vector2(102, 4), Vector2.one, new Vector2(-18, -48)), 20, 24);
                return null;
            }

            private const float RoomHeight = 262;

            // A free room: adopt someone, or wish for a cat or a dog.
            private Button RoomCard(HouseholdSession household, float top)
            {
                var root = Box("Home room", cards, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(root, 0, 1, top, top + RoomHeight);
                var ground = Surface(root, Butter);
                SoftShapes.Radius(ground, Px(22));
                Edge(ground, 3);
                ArtAt("Home room Art", root, "House", new Vector2(0, 1), new Vector2(88, -84), 118);
                Label("Home room Title", root, household.CanAdopt && household.CanAdoptPet ? "Room for one more"
                    : household.CanAdopt ? "Room for one more baby" : "Room for one more pet", 38, Ink, TextAnchor.LowerLeft, new Vector2(164, 0), Vector2.one,
                    new Vector2(-24, -24), FontStyle.Bold).rectTransform.anchorMin = new Vector2(0, 0.7f);
                room.Detail = Label("Home room Detail", root, "", 26, Secondary, TextAnchor.UpperLeft, new Vector2(164, 0),
                    new Vector2(1, 0.7f), new Vector2(-24, -2));
                FitText(room.Detail, 22, 26);
                room.Detail.rectTransform.anchorMin = new Vector2(0, 0.44f);

                var both = household.CanAdoptPet;
                var adopt = ActionButton("+ Adopt", root, 0, both ? 0.5f : 1, 0, 0, game.StartAdoption, Paper, Ink);
                adopt.GetComponentInChildren<Text>().text = "Adopt";
                Side((RectTransform)adopt.transform, 0, both ? 0.5f : 1, 24, both ? 8 : 24);
                WithIcon(adopt, "Plus");
                if (both)
                {
                    var wish = ActionButton("Home wish", root, 0.5f, 1, 0, 0, () => game.ShowWish(), Honey, Ink);
                    room.Wish = wish.GetComponentInChildren<Text>();
                    Side((RectTransform)wish.transform, 0.5f, 1, 8, 24);
                    room.WishIcon = WithIcon(wish, "Sparkle");
                }

                TellRoom(household);
                return adopt;

                static void Side(RectTransform rect, float left, float right, float insetLeft, float insetRight)
                {
                    rect.anchorMin = new Vector2(left, 0);
                    rect.anchorMax = new Vector2(right, 0);
                    rect.offsetMin = new Vector2(insetLeft, 22);
                    rect.offsetMax = new Vector2(-insetRight, 22 + 88);
                }
            }

            // The free room's words, with the free wish while there is one.
            private void TellRoom(HouseholdSession household)
            {
                if (room.Detail == null)
                    return;
                var free = household.FreeWishes > 0;
                room.Detail.text = room.Wish == null ? "A new little one can move in today."
                    : free ? "Adopt one, or use today's free wish." : "Adopt one, or wish for a cat or dog.";
                if (room.Wish == null)
                    return;
                room.Wish.text = free ? "Free wish" : "Make a wish";
                CentreIcon(room.Wish, room.WishIcon);
            }

            // A small, quiet way to part, behind the parental gate.
            private void Farewell(HouseholdCompanion companion, float top)
            {
                var slot = companion.Slot;
                var bye = ActionButton("Say goodbye to " + companion.Name, cards, 0, 1, 0, 0,
                    () => game.RequestGate(() => game.AskGoodbye(slot)), Color.clear, Secondary);
                var label = bye.GetComponentInChildren<Text>();
                SetRole(label, TextRole.Strong);
                FitText(label, 20, 25);
                PlaceFromTop((RectTransform)bye.transform, 0.15f, 0.85f, top, top + FarewellHeight);
            }

            private const float FarewellHeight = 82;

            private const float KeptTop = 72;
            private const float KeptFace = 88;
            private const float KeptStep = KeptFace + 18;

            // The little ones who moved on, two to a row: how they looked, their names and the days they were here. Returns the
            // card's height.
            private float ShowKeepsakes(IReadOnlyList<Keepsake> all)
            {
                for (var i = 0; i < all.Count; i++)
                {
                    var one = all[i];
                    var name = "Keepsake " + one.Name;
                    var cell = Box(name, keptFaces, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                    var top = KeptTop + i / 2 * KeptStep;
                    PlaceFromTop(cell, i % 2 * 0.5f, i % 2 * 0.5f + 0.5f, top, top + KeptFace, 24, 8);
                    var face = new FaceDisc(name + " Portrait", cell, new Vector2(0, 0.5f), new Vector2(KeptFace / 2, 0), KeptFace, Paper);
                    if (one.PetAppearance != null)
                        face.ShowPet(game.PictureOf(game.petStage.PortraitFor(game.ShownPet(one.PetAppearance), game.household.PetCatalog,
                            one.PetStage)));
                    else
                        face.ShowBaby(game.nursery.PhotoSprite(game.ShownLook(one.Appearance), (int)one.Stage, false));
                    var title = Label(name + " Name", cell, one.Name, 29, Ink, TextAnchor.LowerLeft, new Vector2(KeptFace + 16, KeptFace / 2),
                        Vector2.one, Vector2.zero, FontStyle.Bold);
                    SetRole(title, TextRole.Heading);
                    FitText(title, 20, 29);
                    FitText(Label(name + " Days", cell, $"{Day(one.AdoptedAt)} – {Day(one.FarewellAt)}", 25, Secondary, TextAnchor.UpperLeft,
                        new Vector2(KeptFace + 16, 0), new Vector2(1, 0.5f), Vector2.zero), 20, 25);
                }

                return KeptTop + (all.Count + 1) / 2 * KeptStep + 6;
            }

            private static string Day(DateTimeOffset instant) =>
                instant.ToLocalTime().ToString("MMM d", CultureInfo.InvariantCulture);
        }

        // Saying goodbye takes two steps on a calm sheet: what stays behind, then the confirmation.
        private sealed class GoodbyePanel
        {
            public const float Height = 390;

            private readonly Text heading;
            private readonly Text detail;
            private readonly Text keepLabel;
            private readonly Button proceed;
            private readonly Button confirm;

            public GameObject Root { get; }
            public Button Keep { get; }
            public Text Feedback { get; }

            public GoodbyePanel(RectTransform content, Action keep, Action proceed, Action confirm)
            {
                Root = content.parent.gameObject;
                heading = Label("Goodbye Heading", content, "", 46, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero,
                    FontStyle.Bold);
                FitText(heading, 30, 46);
                PlaceFromTop(heading.rectTransform, 0, 1, 0, 70);
                ArtAt("Goodbye Art", content, "Suitcase", Vector2.up, new Vector2(66, -152), 124);
                detail = Label("Goodbye Detail", content, "", 28, Secondary, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero);
                FitText(detail, 22, 28);
                PlaceFromTop(detail.rectTransform, 0, 1, 84, 220, 152, 0);
                Keep = ActionButton("Keep companion", content, 0, 0.5f, 54, 146, keep, Fern, Ink);
                keepLabel = Keep.GetComponentInChildren<Text>();
                this.proceed = ActionButton("Continue goodbye", content, 0.5f, 1, 54, 146, proceed, Paper, Ink);
                this.proceed.GetComponentInChildren<Text>().text = "Continue";
                this.confirm = ActionButton("Confirm goodbye", content, 0.5f, 1, 54, 146, confirm, Blush, BlushInk);
                this.confirm.GetComponentInChildren<Text>().text = "Say goodbye";
                foreach (var button in new[] { Keep, this.proceed, this.confirm })
                {
                    var rect = (RectTransform)button.transform;
                    rect.offsetMin = new Vector2(button == Keep ? 0 : 9, rect.offsetMin.y);
                    rect.offsetMax = new Vector2(button == Keep ? -9 : 0, rect.offsetMax.y);
                }

                Feedback = Label("Goodbye Feedback", content, "", 25, Secondary, TextAnchor.MiddleLeft, Vector2.zero, Vector2.right,
                    new Vector2(0, 46));
                FitText(Feedback, 20, 25);
                Root.SetActive(false);
            }

            // First step: explain what stays behind.
            public void Ask(string name)
            {
                heading.text = $"Say goodbye to {name}?";
                detail.text = $"{name} will leave your home. A keepsake with their name, dates and look stays on Home.";
                keepLabel.text = $"Keep {name}";
                proceed.gameObject.SetActive(true);
                confirm.gameObject.SetActive(false);
                Feedback.text = string.Empty;
            }

            // Second step: the confirmation that frees the room, or hands it to the resting companion who wakes.
            public void Confirm(string name, string wakes)
            {
                heading.text = "Are you sure?";
                detail.text = wakes == null
                    ? $"This can't be undone. {name}'s room will be free for someone new."
                    : $"This can't be undone. {name}'s room will go to {wakes}, who wakes up and moves in.";
                proceed.gameObject.SetActive(false);
                confirm.gameObject.SetActive(true);
                Feedback.text = string.Empty;
                confirm.Select();
            }
        }
    }
}
