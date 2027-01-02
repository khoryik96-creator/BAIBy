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

            goalsChip = HeadingChip("Goals chip", heading, TapGoalsChip, Honey, "Present", out goalsLabel);
            goalsLabel.text = "Build it!";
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
            BuildWalk();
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
            goalsChipFits = visible && !(view == HouseholdView.Nursery && session?.State?.HasPendingNewSound == true) &&
                !(view == HouseholdView.PetRoom && PetIsOut(petSlot));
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

            // Whoever's room it comes from, else whoever stood here last.
            var fromRoom = view == HouseholdView.PetRoom || view == HouseholdView.Nursery;
            if (fromRoom)
                homeSlot = view == HouseholdView.PetRoom ? petSlot : household.Active?.Slot ?? 0;
            view = HouseholdView.Home;
            if (HomeCompanion == null)
            {
                var family = HomeFamily();
                homeSlot = family.Exists(one => one == household.Active) ? household.Active.Slot : family.Count > 0 ? family[0].Slot : 0;
            }

            if (fromRoom)
                petStage.ToMiddle();
            ResetRoomTab();
            ApplyHouseholdView();
            var first = home.Show(household, PlaytestOn, DeveloperModeOn);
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

        // Who the grown-ups' settings can say goodbye to: whoever is on Home, unless it is on a trip.
        private string LeavingName => household != null && household.CanSayGoodbye && HomeCompanion is HouseholdCompanion one && !OnTrip(one.Slot) ? one.Name : null;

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
