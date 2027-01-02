using System;
using System.Collections.Generic;
using BAIby.Application;
using BAIby.Simulation;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // Household rooms: More rooms, household settings with Restore Purchases, and resting companions.
    // These open only from Home, behind the parental gate where money or a store is involved, and never
    // from a care flow. The copy stays calm: nothing suggests a companion suffers without a purchase.
    public sealed partial class NurseryPreview
    {
        private IEntitlements entitlements;
        private IStoreFront storeFront = new OfflineStoreFront();
        private IPlaytestUnlocks playtest;
        private MoreRoomsPanel moreRooms;
        private SettingsPanel settings;
        private JournalPanel journal;
        private WakePanel wakePanel;
        private int wakeSlot;

        // Any playtest grant, from the toggle or a ?ent= URL flag, shows the badge.
        private bool PlaytestOn => playtest != null && playtest.HasGrants;

        // Developer mode: every product granted and every earned breed open (Web, Editor and Development builds).
        private bool DeveloperModeOn => playtest != null && playtest.DeveloperMode;

        private void BuildRoomPanels()
        {
            gate = new GatePanel(Tray("Parental Gate Panel", false, GatePanel.Height), CancelGate, SubmitGate);
            moreRooms = new MoreRoomsPanel(Tray("More Rooms Panel", false, 420), ShowHome, ToggleTestRooms);
            settings = new SettingsPanel(Tray("Household Settings Panel", false, SettingsPanel.Height), ShowHome, RestorePurchases,
                ShowPremium, ToggleDeveloperMode, ShowHelpersPanel, ToggleTalkTyping, ShowLooksPanel, ShowRemindersPanel,
                ToggleTeenCrush, ToggleSound, () => AskGoodbye(homeSlot));
            helpersPanel = new HelpersPanel(Tray("Helpers Panel", false, HelpersPanel.Height), ShowSettings, ToggleHelper, ToggleTestHelpers);
            looksPanel = new LooksPanel(Tray("Looks Panel", false, LooksPanel.Height), ShowSettings, ToggleTestPack);
            BuildGoalsPanel();
            BuildArcade();
            BuildUpgrades();
            BuildOfferSheet();
            BuildMiniGamePanel();
            BuildTricksPanel();
            BuildLifeEventPanel();
            remindersPanel = new RemindersPanel(Tray("Reminders Panel", false, RemindersPanel.Height), ShowSettings, ToggleReminder,
                ToggleTripReminder, ToggleBabyReminder);
            journal = new JournalPanel(Tray("Journal Panel", false, JournalPanel.PetHeight), CloseJournal,
                (look, stage, rest) => nursery.PhotoSprite(ShownLook(look), stage, rest));
            wakePanel = new WakePanel(Tray("Wake Panel", false, 360), ShowHome, ConfirmWake, CompanionPortrait);
        }

        private void ApplyRoomPanels()
        {
            gate.Root.SetActive(view == HouseholdView.Gate);
            moreRooms.Root.SetActive(view == HouseholdView.MoreRooms);
            settings.Root.SetActive(view == HouseholdView.Settings);
            helpersPanel.Root.SetActive(view == HouseholdView.Helpers);
            looksPanel.Root.SetActive(view == HouseholdView.Looks);
            remindersPanel.Root.SetActive(view == HouseholdView.Reminders);
            goalsPanel.Root.SetActive(view == HouseholdView.Goals);
            arcade.Root.SetActive(view == HouseholdView.Arcade);
            upgradesPanel.Root.SetActive(view == HouseholdView.Upgrades);
            journeyPanel.Root.SetActive(PageShown(HouseholdView.Badges));
            shopPanel.Root.SetActive(PageShown(HouseholdView.Shop));
            premiumPanel.Root.SetActive(PageShown(HouseholdView.Premium));
            offerSheet.Root.SetActive(view == HouseholdView.Offer);
            friendsPage.Root.SetActive(PageShown(HouseholdView.Friends));
            famePage.Root.SetActive(PageShown(HouseholdView.Fame));
            showPage.Root.SetActive(PageShown(HouseholdView.Show));
            familyPage.Root.SetActive(PageShown(HouseholdView.Family));
            journal.Root.SetActive(view == HouseholdView.Journal);
            wakePanel.Root.SetActive(view == HouseholdView.Wake);
        }

        // The feedback line of the household panel on screen, or null on any other view.
        private Text HouseholdFeedback()
        {
            switch (view)
            {
                case HouseholdView.Gate: return gate.Feedback;
                case HouseholdView.MoreRooms: return moreRooms.Feedback;
                case HouseholdView.Settings: return settings.Feedback;
                case HouseholdView.Helpers: return helpersPanel.Feedback;
                case HouseholdView.Looks: return looksPanel.Feedback;
                case HouseholdView.Reminders: return remindersPanel.Feedback;
                case HouseholdView.Shop: return shopPanel.Feedback;
                case HouseholdView.Wish:
                    return wishMode == WishMode.Shortlist ? wishPicker.Feedback
                        : wishMode == WishMode.Sparkles ? wishSparkles.Feedback
                        : wishMode == WishMode.Reveal ? wishReveal.Line : wishHome.Feedback;
                case HouseholdView.Trip: return TripFeedback();
                case HouseholdView.Friends: return friendsPage.Feedback;
                case HouseholdView.Fame: return famePage.Feedback;
                case HouseholdView.Show: return showPage.Feedback;
                case HouseholdView.Family: return familyPage.Feedback;
                case HouseholdView.Upgrades: return upgradesPanel.Feedback;
                case HouseholdView.Badges: return journeyPanel.Feedback;
                case HouseholdView.Premium: return premiumPanel.Feedback;
                case HouseholdView.Offer: return offerSheet.Feedback;
                case HouseholdView.Wake: return wakePanel.Feedback;
                case HouseholdView.Choose: return choice.Feedback;
                case HouseholdView.PetAdoption: return petAdoption.Feedback;
                // A shared sheet open in the pet's room shows its own message.
                case HouseholdView.PetRoom:
                    return petPanel == PetPanel.Care ? petStatus : petPanel == PetPanel.Bag ? homeBag.Feedback
                        : petPanel == PetPanel.Visit ? visit.Feedback : null;
                default: return null;
            }
        }

        private void OnDestroy()
        {
            if (entitlements != null)
                entitlements.Changed -= OnEntitlementsChanged;
            storeFront.Changed -= OnStoreChanged;
        }

        // A grant, refund or restore changes capacity. Home is rebuilt; a room whose companion now rests
        // closes back to Home. Woken companions get their one capped advance when Home is left, as any
        // companion does.
        private void OnEntitlementsChanged()
        {
            if (household == null)
                return;

            switch (view)
            {
                case HouseholdView.Home:
                    ShowHome();
                    break;
                case HouseholdView.Nursery:
                    if (household.Active?.Session != session)
                    {
                        ShowHome();
                    }
                    else
                    {
                        UpdatePanelVisibility(session?.State != null);
                        // A grant shows a premium look again; a refund shows the free default and keeps the choice.
                        RefreshCosmetics();
                    }
                    break;
                case HouseholdView.PetRoom:
                    if (household.Active == null || household.Active.Slot != petSlot || household.Active.PetSession == null)
                    {
                        ShowHome();
                    }
                    else
                    {
                        UpdateHouseholdChips(true);
                        RefreshCosmetics();
                    }
                    break;
                case HouseholdView.BigHouse:
                    ShowBigHouse();
                    break;
                case HouseholdView.Looks:
                    looksPanel.Show(Owned, playtest, storeFront.SellsProducts);
                    break;
                case HouseholdView.Premium:
                    premiumPanel.Refresh(Owned);
                    break;
                case HouseholdView.Offer:
                    premiumPanel.Refresh(Owned);
                    DrawOffer(offerSheet.Offer);
                    break;
                case HouseholdView.PetAdoption:
                    // A grant or refund can lock or unlock a premium breed in the picker.
                    RefreshPetAdoption();
                    break;
                case HouseholdView.Wake:
                    if (!household.IsResting(wakeSlot))
                        ShowHome();
                    break;
                case HouseholdView.MoreRooms:
                    moreRooms.Show(playtest, household);
                    break;
                case HouseholdView.Settings:
                    settings.Show(household, PlaytestOn, playtest, SoundOff, LeavingName);
                    break;
                case HouseholdView.Helpers:
                    helpersPanel.Show(household, playtest, storeFront.SellsProducts, HelperCopyFor(household.Active?.Name));
                    break;
            }
        }

        private void ShowMoreRooms()
        {
            if (household == null)
                return;

            if (storeFront.SellsProducts)
            {
                premiumPanel.Aim(ShopShelf.Rooms, null);
                ShowPremiumFrom(ShowHome);
                return;
            }

            view = HouseholdView.MoreRooms;
            ApplyHouseholdView();
            moreRooms.Show(playtest, household);
            moreRooms.Close.Select();
        }

        private void ShowSettings()
        {
            if (household == null)
                return;

            view = HouseholdView.Settings;
            ApplyHouseholdView();
            settings.Show(household, PlaytestOn, playtest, SoundOff, LeavingName);
            settings.Close.Select();
        }

        private void ToggleTestRooms()
        {
            if (playtest == null)
                return;

            var adding = !playtest.Owns(ProductIds.HomeRooms2);
            try
            {
                playtest.Set(ProductIds.HomeRooms2, adding);
            }
            catch (Exception error)
            {
                ReportFailure(error, "The playtest rooms couldn't be changed. Please try again.");
                return;
            }

            moreRooms.Show(playtest, household);
            moreRooms.Feedback.text = adding
                ? "Two test rooms added."
                : household.HasResting
                    ? "Test rooms removed. Little ones beyond the free rooms are resting."
                    : "Test rooms removed.";
        }

        // Opens every room, breed and premium item for testing, or returns the game to what is really owned and
        // earned. Only reachable behind the parental gate, and only in builds that compile the playtest toggle.
        private void ToggleDeveloperMode()
        {
            if (playtest == null || household == null)
                return;

            var on = !playtest.DeveloperMode;
            try
            {
                household.UnlockEarnedBreeds = on;
                playtest.SetDeveloperMode(on, DeveloperUnlocks.Products(household.PetCatalog));
            }
            catch (Exception error)
            {
                household.UnlockEarnedBreeds = playtest.DeveloperMode;
                ReportFailure(error, "Developer mode couldn't be changed. Please try again.");
                return;
            }

            settings.Show(household, PlaytestOn, playtest, SoundOff, LeavingName);
            settings.Feedback.text = on
                ? "Developer mode is on: every room, breed and premium item is open."
                : household.HasResting
                    ? "Developer mode is off. Little ones beyond the free rooms are resting."
                    : "Developer mode is off. The game is back to what you own and have earned.";
        }

        // Lets children type a few words in Talk time, or back to feeling chips only (the default). Behind the gate.
        private void ToggleTalkTyping()
        {
            if (household == null)
                return;

            var on = !household.TalkTyping;
            try
            {
                household.SetTalkTyping(on);
            }
            catch (Exception error)
            {
                ReportFailure(error, "Talk time couldn't be changed. Please try again.");
                return;
            }

            settings.Show(household, PlaytestOn, playtest, SoundOff, LeavingName);
            settings.Feedback.text = on
                ? "Children can type a few words in Talk time. The words stay on this device and are never saved."
                : "Talk time uses the feeling chips only.";
        }

        private void RestorePurchases()
        {
            settings.Feedback.text = "Checking…";
            try
            {
                storeFront.RestorePurchases(outcome =>
                {
                    switch (outcome)
                    {
                        case RestoreOutcome.Restored:
                            settings.Feedback.text = "Your purchases are restored.";
                            break;
                        case RestoreOutcome.Unavailable:
                            settings.Feedback.text = "The store couldn't be reached. Nothing you own has changed.";
                            break;
                        default:
                            settings.Feedback.text = "Your purchases are up to date.";
                            break;
                    }
                });
            }
            catch (Exception error)
            {
                ReportFailure(error, "The store couldn't be reached. Nothing you own has changed.");
            }
        }

        // A resting companion's journal can always be read; nothing in it can be changed.
        private void OpenJournal(int slot)
        {
            var companion = FindCompanion(slot);
            if (companion == null || !companion.IsReadable)
                return;

            view = HouseholdView.Journal;
            ApplyHouseholdView();
            if (companion.PetState != null && companion.PetSession.HasCare)
                journal.ShowPetPages(companion.PetState, companion.PetSession.Journal, companion.PetSession.Bonding,
                    household.IsResting(slot), entry => PetPhoto(companion.PetState, entry));
            else if (companion.PetState != null)
                journal.ShowPet(companion.PetState, household.IsResting(slot));
            else
                journal.ShowBaby(companion.State, companion.Session.Journal, companion.Session.Bonding,
                    household.IsResting(slot));
            journal.Close.Select();
        }

        private void AskWake(int slot)
        {
            var companion = FindCompanion(slot);
            if (companion == null || !companion.IsReadable || !household.IsResting(slot))
                return;

            var awake = new List<HouseholdCompanion>();
            foreach (var other in household.Companions)
            {
                // (one that is out, or has its bag still to open, can't lie down now)
                if (!household.IsResting(other.Slot) && !OnTrip(other.Slot))
                    awake.Add(other);
            }

            wakeSlot = slot;
            view = HouseholdView.Wake;
            ApplyHouseholdView();
            wakePanel.Ask(companion.Name, household.Capacity, awake).Select();
        }

        private void ConfirmWake(int restSlot)
        {
            var waking = FindCompanion(wakeSlot);
            var resting = FindCompanion(restSlot);
            if (waking == null || !waking.IsReadable || resting == null || LeftMeanwhile(restSlot))
                return;

            try
            {
                household.SwapResting(wakeSlot, restSlot);
            }
            catch (Exception error)
            {
                if (household.IsResting(wakeSlot))
                {
                    ReportFailure(error, "That change couldn't be saved. Please try again.");
                    return;
                }

                // The swap is saved; only the woken companion's advance failed, and it is retried.
                ShowHome();
                ReportFailure(error, "Your progress couldn't be saved. Please try again.");
                return;
            }

            var name = waking.Name;
            var other = resting.Name;
            ShowHome();
            home.Feedback.text = other == null
                ? $"{name} is back in a room."
                : $"{name} is back in a room, and {other} is resting.";
        }

        private sealed class MoreRoomsPanel
        {
            private readonly Text heading;
            private readonly Text detail;
            private readonly Button toggle;
            private readonly Text toggleLabel;

            public GameObject Root { get; }
            public Button Close { get; }
            public Text Feedback { get; }

            public MoreRoomsPanel(RectTransform content, Action close, Action toggleRooms)
            {
                Root = content.parent.gameObject;
                (heading, Close) = SheetTitle("More Rooms Heading", content, "More rooms", "Close more rooms", close);
                detail = SheetNote("More Rooms Detail", content, 84, 226);
                detail.alignment = TextAnchor.UpperLeft;
                toggle = ActionButton("Playtest rooms toggle", content, 0, 1, 0, 0, toggleRooms, Fern, Ink);
                toggleLabel = toggle.GetComponentInChildren<Text>();
                PlaceFromTop((RectTransform)toggle.transform, 0, 1, 236, 324, 3, 3);
                Feedback = SheetNote("More Rooms Feedback", content, 338, 400);
                SetSheetHeight(content, 400);
                Root.SetActive(false);
            }

            // Devices without a store say the rooms are coming; Web, Editor and Development builds offer the
            // playtest toggle instead. Nothing here is a prompt to buy.
            public void Show(IPlaytestUnlocks playtest, HouseholdSession household)
            {
                Feedback.text = string.Empty;
                toggle.gameObject.SetActive(playtest != null);
                if (playtest == null)
                {
                    heading.text = "More rooms";
                    detail.text = "More rooms for a bigger family are coming soon to the app stores. " +
                        "Your home is just right as it is, and every little one is cared for the same.";
                    return;
                }

                var owned = playtest.Owns(ProductIds.HomeRooms2);
                heading.text = "Playtest unlocks";
                detail.text = $"Your home has {household.Capacity} rooms. In this test build two more are free: add them to try a bigger " +
                    "family, or remove them to see who rests.";
                toggleLabel.text = owned ? "Remove test rooms" : "Add 2 test rooms";
            }
        }

        // Grown-ups: the shop, helpers, looks and reminders as tiles, then the switches.
        private sealed class SettingsPanel
        {
            public const float Height = 700;
            private const float TilesTop = 132;
            private const float TileHeight = 158;
            private const float RowsTop = TilesTop + TileHeight + 26;

            private readonly RectTransform content;
            private readonly Text detail;
            private readonly ListRow sound;
            private readonly ListRow typing;
            private readonly ListRow crush;
            private readonly ListRow developer;
            private readonly Button[] tiles;
            private readonly Button restore;
            // For whoever is on Home.
            private readonly Button goodbye;

            public GameObject Root { get; }
            public Button Close { get; }
            public Text Feedback { get; }

            public SettingsPanel(RectTransform content, Action close, Action restore, Action moreRooms, Action toggleDeveloper,
                Action helpers, Action toggleTyping, Action looks, Action reminders, Action toggleCrush, Action toggleSound, Action goodbye)
            {
                this.content = content;
                Root = content.parent.gameObject;
                Close = SheetTitle("Settings Heading", content, "For grown-ups", "Close settings", close).Close;
                detail = SheetNote("Settings Detail", content, 76, 122);

                // Every paid item in one place, each owned helper's switch, the look packs, and opt-in reminders.
                tiles = new[]
                {
                    CareTile("Settings more rooms", content, "Shop", "Bag", moreRooms),
                    CareTile("Settings helpers", content, "Helpers", "Robot", helpers),
                    CareTile("Settings looks", content, "Looks", "Onesie", looks),
                    CareTile("Settings reminders", content, "Notes", "Bell", reminders),
                };
                sound = new ListRow("Settings sound", content, "Speaker", "Sound", "", toggleSound, RowEnd.Switch);
                // Talk time: children may type a few words (off by default). The words are never saved.
                typing = new ListRow("Settings talk typing", content, "Talk", "Talk time typing", "",
                    toggleTyping, RowEnd.Switch);
                // Teens: the optional first-crush storyline (off by default; a shy crush and one dance, nothing more).
                crush = new ListRow("Settings teen crush", content, "Heart", "Teen first crush", "",
                    toggleCrush, RowEnd.Switch);
                // Developer mode: test builds only (the row stays hidden when there is no playtest toggle).
                developer = new ListRow("Developer mode", content, "Gear", "Developer mode", "",
                    toggleDeveloper, RowEnd.Switch);
                this.restore = ActionButton("Restore purchases", content, 0, 1, 0, 0, restore, Color.clear, Secondary);
                SetRole(this.restore.GetComponentInChildren<Text>(), TextRole.Strong);
                FitText(this.restore.GetComponentInChildren<Text>(), 20, 26);
                this.goodbye = ActionButton("Say goodbye", content, 0, 1, 0, 0, goodbye, Color.clear, Secondary);
                SetRole(this.goodbye.GetComponentInChildren<Text>(), TextRole.Strong);
                FitText(this.goodbye.GetComponentInChildren<Text>(), 20, 26);
                Feedback = SheetNote("Settings Feedback", content, 0, 60);
                Root.SetActive(false);
            }

            public void ShowSound(bool off) => sound.SetSwitch(!off);

            public void Show(HouseholdSession household, bool playtestOn, IPlaytestUnlocks playtest, bool soundOff, string leaving)
            {
                ShowSound(soundOff);
                // The look packs are mostly for babies.
                tiles[2].gameObject.SetActive(household.HasBabyThings);
                var shown = Array.FindAll(tiles, tile => tile.gameObject.activeSelf);
                for (var i = 0; i < shown.Length; i++)
                {
                    PlaceFromTop((RectTransform)shown[i].transform, i / (float)shown.Length, (i + 1f) / shown.Length, TilesTop, TilesTop + TileHeight,
                        i == 0 ? 3 : 7, i == shown.Length - 1 ? 3 : 7);
                    shown[i].GetComponent<TileFace>().Fit(644f / shown.Length - 14, TileHeight);
                }

                typing.SetSwitch(household.TalkTyping);
                crush.SetSwitch(household.TeenCrush);
                developer.Button.gameObject.SetActive(playtest != null);
                if (playtest != null)
                    developer.SetSwitch(playtest.DeveloperMode);
                typing.Button.gameObject.SetActive(household.HasBabyThings);
                crush.Button.gameObject.SetActive(household.HasBabyThings);
                var top = RowsTop;
                foreach (var row in new[] { sound, typing, crush, developer })
                {
                    if (!row.Button.gameObject.activeSelf)
                        continue;
                    row.Place(top);
                    top += ListRow.Step;
                }

                goodbye.gameObject.SetActive(leaving != null);
                PlaceFromTop((RectTransform)restore.transform, 0, leaving != null ? 0.5f : 1, top + 2, top + 78, 3, 3);
                if (leaving != null)
                {
                    goodbye.name = "Say goodbye to " + leaving;
                    goodbye.GetComponentInChildren<Text>().text = goodbye.name;
                    PlaceFromTop((RectTransform)goodbye.transform, 0.5f, 1, top + 2, top + 78, 3, 3);
                }

                PlaceFromTop(Feedback.rectTransform, 0, 1, top + 88, top + 148, 4, 4);
                SetSheetHeight(content, top + 148);
                Feedback.text = string.Empty;
                detail.text = household.HasResting
                    ? $"{household.Capacity} rooms. The others are resting, safe and sound."
                    : playtestOn ? "Playtest unlocks are on." : string.Empty;
            }
        }

        private sealed partial class JournalPanel
        {
            private readonly RectTransform content;
            private readonly Text heading;
            private readonly Text state;
            private readonly Text age;
            private readonly Text sitting;
            private readonly Text crawling;
            private readonly Text walking;
            private readonly Text favoriteToy;
            private readonly Text stories;
            private readonly Text blocks;
            private readonly Text connection;

            public GameObject Root { get; }
            public Button Close { get; }
            public Text Feedback { get; }

            public JournalPanel(RectTransform content, Action close, Func<BabyAppearance, int, bool, Sprite> photoSprite)
            {
                this.content = content;
                Root = content.parent.gameObject;
                this.photoSprite = photoSprite;
                (heading, Close) = SheetTitle("Journal Heading", content, "", "Close journal", close);
                state = SheetNote("Journal Status", content, 84, 120);
                // A pet's journal is a page of lines; a baby's has tabs and pages (NurseryPreview.Journal.cs).
                var lines = Box("Journal Pet Lines", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                petLines = lines.gameObject;
                age = Line("Journal Age", lines, 27, 118, 152);
                Line("Journal Milestones", lines, 34, 156, 200, FontStyle.Bold).text = "Milestones";
                sitting = Line("Journal Sitting", lines, 26, 200, 234);
                crawling = Line("Journal Crawling", lines, 26, 234, 268);
                walking = Line("Journal Walking", lines, 26, 268, 302);
                Line("Journal Interests", lines, 34, 306, 350, FontStyle.Bold).text = "Interests";
                favoriteToy = Line("Journal Favorite Toy", lines, 26, 350, 384);
                stories = Line("Journal Stories", lines, 26, 384, 418);
                blocks = Line("Journal Blocks", lines, 26, 418, 452);
                connection = Line("Journal Bond", lines, 27, 452, 490, FontStyle.Bold);
                connection.color = FernDeep;
                Feedback = SheetNote("Journal Feedback", content, PetHeight - 30, PetHeight);
                BuildPages(content);
                Root.SetActive(false);
            }

            private static Text Line(string name, Transform content, int size, float top, float bottom,
                FontStyle weight = FontStyle.Normal)
            {
                var text = Label(name, content, "", size, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one,
                    Vector2.zero, weight);
                FitText(text, 20, size);
                PlaceFromTop(text.rectTransform, 0, 1, top, bottom, 4, 4);
                return text;
            }
        }

        private sealed class WakePanel
        {
            private const float ChoicesTop = 190;

            private readonly RectTransform content;
            private readonly RectTransform choices;
            private readonly Text heading;
            private readonly Text detail;
            private readonly Button keepResting;
            private readonly Action<int> choose;
            private readonly Func<HouseholdCompanion, Sprite> portrait;

            public GameObject Root { get; }
            public Text Feedback { get; }

            public WakePanel(RectTransform content, Action cancel, Action<int> choose, Func<HouseholdCompanion, Sprite> portrait)
            {
                this.content = content;
                this.choose = choose;
                this.portrait = portrait;
                Root = content.parent.gameObject;
                (heading, keepResting) = SheetTitle("Wake Heading", content, "", "Keep resting", cancel);
                detail = SheetNote("Wake Detail", content, 80, 180);
                detail.alignment = TextAnchor.UpperLeft;
                choices = Box("Wake Choices", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                Feedback = SheetNote("Wake Feedback", content, 0, 44);
                Root.SetActive(false);
            }

            // Lists the awake companions, so the player chooses who rests. Returns the button to focus.
            public Button Ask(string name, int capacity, IReadOnlyList<HouseholdCompanion> awake)
            {
                for (var i = choices.childCount - 1; i >= 0; i--)
                {
                    var child = choices.GetChild(i);
                    child.gameObject.SetActive(false);
                    child.SetParent(null, false);
                    UnityEngine.Object.Destroy(child.gameObject);
                }

                Feedback.text = string.Empty;
                heading.text = $"Wake {name}?";
                detail.text = $"Your home has {capacity} rooms. Who would like a rest instead? " +
                    "Resting little ones are safe, and their needs don't drop.";

                for (var i = 0; i < awake.Count; i++)
                {
                    var slot = awake[i].Slot;
                    var label = awake[i].Name;
                    var row = new ListRow(label == null ? $"Rest slot {slot} instead" : $"Rest {label} instead", choices, "Moon",
                        label == null ? "The unopened save rests" : $"{label} rests", string.Empty, () => choose(slot));
                    if (portrait(awake[i]) is Sprite face)
                        row.Art.sprite = face;
                    row.Place(ChoicesTop + i * ListRow.Step);
                }

                SettleText(choices);
                var y = ChoicesTop + awake.Count * ListRow.Step;
                PlaceFromTop(Feedback.rectTransform, 0, 1, y, y + 44, 4, 4);
                SetSheetHeight(content, y + 44);
                return keepResting;
            }
        }
    }
}
