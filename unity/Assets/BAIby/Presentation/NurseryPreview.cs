using System;
using System.Collections.Generic;
using BAIby.Application;
using BAIby.Character;
using BAIby.Simulation;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    public sealed partial class NurseryPreview : MonoBehaviour
    {
        // The active companion's session; the household owns and caches every companion's session.
        private BabySession session;
        private NurseryVisuals nursery;
        private RectTransform safeArea;
        private Rect previousSafeArea;
        private Vector2Int previousScreen;
        private GameObject welcome;
        private GameObject controls;
        private Text title;
        private Text age;
        private Text status;
        private Text saveError;
        private Button adopt;
        private InputField nameField;
        private NeedMeter satiety;
        private NeedMeter comfort;
        private NeedMeter energy;
        private NeedMeter health;
        private NeedMeter cleanliness;
        private float refreshIn;
        // First words waiting as a celebration, announced by the next Paint.
        private bool firstWordsWaiting;
        private NurseryPanel activePanel;
        private Button washUpButton;

        private void Awake()
        {
            nursery = NurseryVisuals.Create();
            nursery.transform.SetParent(transform, true);
            nursery.Present(false, false, Reaction.None);
            petStage = PetVisuals.Create(nursery);
            BuildInterface();
        }

        public void ReportStartupFailure(Exception error)
        {
            ReportFailure(error, "The saved nursery couldn't be opened.");
            adopt.interactable = false;
        }

        private void Update()
        {
            FitSafeArea();
            FitInterface();
            FitTalkSheet();
            FrameStage();
            miniGame?.Tick(Time.unscaledDeltaTime);
            tricksPanel?.Tick(Time.unscaledDeltaTime);
            // A sleepy pet stays up while it is being trained, so every good try shows its move.
            if (tricksPanel != null && tricksPanel.Training)
                petStage.StayUp();
            UpdateHearts();
            UpdatePresent();
            UpdateMusic();
            UpdateBoop();
            UpdateVisitors();
            UpdateStarPillPop();
            UpdateTimers();
            UpdateArcade();
            UpdateJuice();
            UpdateThought();
            UpdateUpgrades();
            UpdateGesture();
            UpdateGoalGuide();
            ExpireTopHint();
            home.Tick();
            journeyPanel.Tick();
            shopPanel.Tick();
            premiumPanel.Tick();
            UpdateWish();
            UpdateTrips();
            UpdateWalk();
            UpdateBigHouse();
            if (Input.GetKeyDown(KeyCode.Escape) && !CloseGoalOverlays())
                GoBack();

            refreshIn -= Time.unscaledDeltaTime;
            if (refreshIn <= 0)
                Refresh();
        }

        private void GoBack()
        {
            switch (view)
            {
                case HouseholdView.Goodbye:
                case HouseholdView.MoreRooms:
                case HouseholdView.Settings:
                case HouseholdView.Journal:
                case HouseholdView.Wake:
                    ShowHome();
                    break;
                case HouseholdView.BigHouse:
                    if (!CloseHouseFriends() && !CloseHousePhoto())
                        ShowHome();
                    break;
                case HouseholdView.Goals:
                    CloseGoals();
                    break;
                case HouseholdView.Arcade:
                    CloseArcade();
                    break;
                case HouseholdView.Upgrades:
                    CloseUpgrades();
                    break;
                case HouseholdView.Badges:
                    CloseJourney();
                    break;
                case HouseholdView.Helpers:
                case HouseholdView.Looks:
                case HouseholdView.Reminders:
                    ShowSettings();
                    break;
                case HouseholdView.Premium:
                    ClosePremium();
                    break;
                case HouseholdView.Offer:
                    CloseOffer();
                    break;
                case HouseholdView.Gate:
                    CancelGate();
                    break;
                case HouseholdView.Home:
                    ShowActiveCompanion();
                    break;
                case HouseholdView.Adoption:
                    // The baby's name step goes back to the choice of a baby or a pet.
                    StartAdoption();
                    break;
                case HouseholdView.Choose:
                    if (household != null && household.Companions.Count > 0)
                        ShowHome();
                    break;
                case HouseholdView.PetAdoption:
                    PetAdoptionBack();
                    break;
                case HouseholdView.Rescue:
                    RescueBack();
                    break;
                case HouseholdView.Wish:
                    WishBack();
                    break;
                case HouseholdView.Trip:
                    TripBack();
                    break;
                case HouseholdView.Friends:
                    CloseFriends();
                    break;
                case HouseholdView.Fame:
                    ShowHome();
                    break;
                case HouseholdView.Show:
                    CloseRibbonShow();
                    break;
                case HouseholdView.Family:
                    CloseFamily();
                    break;
                case HouseholdView.Shop:
                    CloseShop();
                    break;
                case HouseholdView.HomeReady:
                    HomeReadyBack();
                    break;
                case HouseholdView.Certificate:
                    CloseCertificate();
                    break;
                case HouseholdView.PetRoom:
                    // A game or a training session that is over counts, also when Back comes before its last word has gone.
                    if (petPanel == PetPanel.Game && miniGame.Finish())
                        break;
                    if (petPanel == PetPanel.Tricks)
                        tricksPanel.Finish();
                    if (petPanel == PetPanel.Walk)
                        LeaveWalk();
                    else if (petPanel == PetPanel.Visit)
                        LeaveVisit();
                    else if (petPanel != PetPanel.Care)
                        ShowPetPanel(petPanel == PetPanel.Journal ? PetPanel.Growth : PetPanel.Care);
                    break;
                default:
                    if (activePanel == NurseryPanel.Game && miniGame.Finish())
                        break;
                    if (activePanel != NurseryPanel.Care)
                        ShowPanel(activePanel switch
                        {
                            NurseryPanel.Diaper => NurseryPanel.Hygiene,
                            NurseryPanel.Blocks or NurseryPanel.Report or NurseryPanel.Journal => NurseryPanel.Development,
                            _ => NurseryPanel.Care
                        });
                    break;
            }
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                ScheduleReminderNotifications();
                return;
            }

            ClearShownReminderNotifications();
            Resume();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (focused)
                Resume();
        }

        private void Resume()
        {
            if (household == null)
                return;
            Refresh(resumed: true);
            OfferHearts();
            if (LetVisitorsIn())
                TellVisitor();
        }

        // Advances every companion on resume and on the minute tick. Milestones of companions that are
        // not on screen wait as pending celebrations. On Home the minute tick is a preview that makes no
        // writes; resuming or leaving Home commits it.
        private void Refresh(bool resumed = false)
        {
            refreshIn = 60;
            if (household == null)
                return;

            UpdateReminderHint();

            if (view == HouseholdView.Home && !resumed)
            {
                home.Refresh(household);
                return;
            }

            if (view == HouseholdView.PetRoom)
            {
                RefreshPetRoom();
                return;
            }

            var onScreen = view == HouseholdView.Nursery && session?.State != null;
            (bool UnlockedSitting, bool UnlockedCrawling, bool UnlockedWalking) unlocked = default;
            Exception failure = null;
            try
            {
                unlocked = household.AdvanceAll(onScreen);
            }
            catch (Exception error)
            {
                // The on-screen companion's unlocks were kept as a pending celebration; play them now.
                failure = error;
                var active = household.Active;
                if (onScreen && active != null)
                    TakeCelebrations(active.Slot, ref unlocked);
            }

            // A settled little one plays by themselves for a moment now and then.
            if (onScreen)
                Paint(Reaction.None, unlocked, idle: PlaysAlone(session.State));
            else
                RefreshPage();

            if (failure != null)
                ReportUnlessAnnounced(failure, "Your progress couldn't be saved. Please try again.", unlocked);
        }

        // What the hours change on a page or sheet left open: who needs something, today's goals, the free wish, the streak
        // and the visit to Little Paws.
        private void RefreshPage()
        {
            switch (view)
            {
                case HouseholdView.Home:
                    home.Refresh(household);
                    break;
                case HouseholdView.Goals:
                    goalsPanel.Show(household.Progress, household.Now);
                    break;
                case HouseholdView.Wish when wishMode == WishMode.Home:
                    RefreshWishHome();
                    break;
                case HouseholdView.Trip:
                    RefreshTrips();
                    break;
                case HouseholdView.BigHouse:
                    RefreshBigHouse();
                    break;
                case HouseholdView.Badges:
                    ShowBadges();
                    ShowShelter();
                    break;
            }
        }

        // An announced milestone stays on screen. The failed write is logged, retried on the next tick
        // and reported then.
        private void ReportUnlessAnnounced(Exception error, string message,
            (bool UnlockedSitting, bool UnlockedCrawling, bool UnlockedWalking) announced)
        {
            if (announced.UnlockedSitting || announced.UnlockedCrawling || announced.UnlockedWalking)
                Debug.LogException(error);
            else
                ReportFailure(error, message);
        }

        private void Adopt()
        {
            if (string.IsNullOrWhiteSpace(nameField.text))
            {
                saveError.text = "Give your baby a name to begin.";
                return;
            }

            if (household == null)
                return;

            var before = household.Companions.Count;
            try
            {
                ShowCompanion(household.Adopt(nameField.text), default);
            }
            catch (Exception error)
            {
                // The record is written before the manifest, so an adopted baby is opened even when
                // the manifest write fails; the next launch lists it again.
                if (household.Companions.Count > before && view == HouseholdView.Adoption)
                    ShowCompanion(household.Active, default);
                ReportFailure(error, "The nursery couldn't be saved. Please try again.");
            }
        }

        private bool Care(CareAction action, Toy toy = Toy.Rattle, Food food = Food.Milk)
        {
            NeedMeter.PopWindow = Time.unscaledTime + 1.5f;
            (Reaction Reaction, bool UnlockedSitting, bool UnlockedCrawling, bool UnlockedWalking) result;
            try
            {
                result = session.ApplyCare(action, toy, food);
            }
            catch (Exception error)
            {
                ReportFailure(error, "This action couldn't be saved. Please try again.");
                return false;
            }

            RememberMoment(result.Reaction);
            if (Enjoyed(result.Reaction))
                FloatHearts();
            household?.NoteBabyCare(action, Milestones(result.UnlockedSitting, result.UnlockedCrawling, result.UnlockedWalking));
            ShowProgressNews();
            if (activePanel == NurseryPanel.Blocks)
                ShowPanel(NurseryPanel.Development);
            else if (activePanel == NurseryPanel.Diaper || activePanel == NurseryPanel.Hygiene ||
                (activePanel == NurseryPanel.NewSound && !session.State.HasPendingNewSound))
                ShowPanel(NurseryPanel.Care);
            Paint(result.Reaction, (result.UnlockedSitting, result.UnlockedCrawling, result.UnlockedWalking),
                action == CareAction.Play ? toy : (Toy?)null, food);
            if (Enjoyed(result.Reaction) || action == CareAction.ChangeDiaper)
            {
                var chapter = NoteToddler(action, food);
                var kid = NoteKid(action == CareAction.Play && Enjoyed(result.Reaction));
                var school = NoteSchool(action == CareAction.ReadStory && Enjoyed(result.Reaction));
                var lines = new System.Collections.Generic.List<string>();
                foreach (var line in new[] { chapter, kid, school })
                    if (line != null)
                        lines.Add(line);
                if (lines.Count > 0)
                    status.text = string.Join(" ", lines);
            }

            // A story or a block tower, from Growth: what happened is said there, because the care sheet is behind it.
            if (activePanel == NurseryPanel.Development)
                development.Say(status.text);
            return true;
        }

        // Care the baby enjoyed (not a refusal, a too-full tummy or a medicine that waits).
        private static bool Enjoyed(Reaction reaction) =>
            reaction != Reaction.None && reaction != Reaction.PushesToyAway && reaction != Reaction.TooFull &&
            reaction != Reaction.TooPoorly && reaction != Reaction.Bored && reaction != Reaction.MedicineNotNow;

        private static int Milestones(bool sitting, bool crawling, bool walking) =>
            (sitting ? 1 : 0) + (crawling ? 1 : 0) + (walking ? 1 : 0);

        private void OpenDiaperExercise()
        {
            diaper.ResetActivity();
            ShowPanel(NurseryPanel.Diaper);
        }

        private bool CompleteDiaper() =>
            activePanel == NurseryPanel.Diaper && Care(CareAction.ChangeDiaper);

        private void NextPreviewDay()
        {
            try
            {
                Paint(Reaction.None, session.AdvancePreview(TimeSpan.FromDays(1)));
                var chapter = NoteToddler() ?? NoteKid() ?? NoteSchool() ?? NoteTeen();
                if (chapter != null)
                    status.text = chapter;
            }
            catch (Exception error)
            {
                ReportFailure(error, "The next day couldn't be saved. Please try again.");
            }
        }

        private void Paint(Reaction reaction,
            (bool UnlockedSitting, bool UnlockedCrawling, bool UnlockedWalking) unlocked = default,
            Toy? playedToy = null, Food food = Food.Milk, bool idle = false)
        {
            var state = view == HouseholdView.Nursery ? session?.State : null;
            var adopted = state != null;
            ApplyHouseholdView();
            saveError.text = string.Empty;
            ApplyNurseryTheme(state?.NurseryTheme ?? NurseryTheme.Sage);
            var ambientToy = state?.FavoriteToy ?? Toy.Rattle;
            var visibleToy = playedToy ?? ambientToy;
            // A shy skill (a setback) shows the stage before it; the walking-again celebration plays the skill.
            var shown = idle && reaction == Reaction.None ? Reaction.TracksToy : VisualReaction(state, reaction);
            nursery.Present(adopted, state?.ShowsSitting ?? false, shown, visibleToy, ambientToy,
                canCrawl: state?.ShowsCrawling ?? false, food: food, canWalk: state?.ShowsWalking ?? false);
            nursery.SetCondition(state?.Care.Mood ?? CareMood.Content, state?.Care.Mess ?? 0,
                state?.Care.Condition ?? CareCondition.Well);
            // After Present, so the look is built first for the stage that is actually shown; with the hair as grown
            // out as it is today (HairCare).
            PaintHair(state);
            ApplyBabyAppearance(state?.Appearance ?? BabyAppearance.Default);

            if (!adopted)
            {
                NameScreen(household != null && household.Companions.Count > 0 ? "A new arrival" : "Your nursery");
                return;
            }

            title.text = state.Name;
            age.text = DayLine(state.Age, StageName(state));
            ShowFavorite(state.FavoriteToy);
            var jump = BarsChangeHands(household?.Active);
            satiety.Set(state.Satiety, jump);
            comfort.Set(state.Comfort, jump);
            energy.Set(state.Energy, jump);
            health.Set(state.Health, jump);
            cleanliness.Set(state.Cleanliness, jump);
            ApplyBabyFloors(state);
            var reactionText = DescribeHealthReaction(state, reaction) ?? DescribeGrowthReaction(state, reaction) ??
                DescribeReaction(state.Name, reaction, visibleToy, food);
            // What the helpers did comes first; the return summary waits in the sheet until the player cares.
            var slot = household?.Active?.Slot ?? 0;
            var helperLine = TakeHelperLine(slot, state.Name, false);
            if (reaction != Reaction.None)
            {
                ClearHelperNote();
                if (helperLine != null)
                    reactionText = helperLine + " " + reactionText;
            }
            // Milestones are celebrated as before, and each has a page in the journal now. A new sticker waits for a
            // refresh without a milestone to celebrate.
            var milestone = unlocked.UnlockedSitting || unlocked.UnlockedCrawling || unlocked.UnlockedWalking;
            var sticker = milestone ? null : StickerLine(state);
            if (unlocked.UnlockedWalking)
                status.text = $"{state.Name} can take a few steps now, and it's in the journal. " +
                    (reaction == Reaction.None ? "Try offering a familiar toy." : reactionText);
            else if (unlocked.UnlockedCrawling)
                status.text = $"{state.Name} can crawl now, and it's in the journal. " +
                    (reaction == Reaction.None ? "Try offering a familiar toy." : reactionText);
            else if (unlocked.UnlockedSitting)
                status.text = $"{state.Name} can sit up now, and it's in the journal. " +
                    (reaction == Reaction.None ? "Try playing with the toy." : reactionText);
            else if (sticker != null)
                status.text = sticker;
            else
                status.text = reaction == Reaction.None
                    ? HelperNoteFor(slot, DescribeCondition(state)) ?? DescribeCondition(state) ??
                      DescribeNeeds(state, TemperamentMoment(state))
                    : reactionText;
            // First words, reached on screen or waiting as a celebration: Talk time opens.
            var firstWords = session.TakeFirstWords() | firstWordsWaiting;
            firstWordsWaiting = false;
            if (firstWords)
            {
                var words = $"{state.Name} said their first words, and it's in the journal! Talk time is open: tap Talk " +
                    "to share how you feel.";
                status.text = milestone ? status.text + " " + words : words;
            }

            UpdateRoutineSlots(session.Routine, state.Care.Preset);
            routine.UpdateDetails(state, DescribeCondition(state) ??
                $"{state.Name} is settled. Meals, play, bed and a wash each day keep the routine.");
            UpdateRoutineHelpers(state.Name, false);
            var growth = session.Growth;
            var babySlot = household?.Active?.Slot ?? -1;
            development.UpdateDetails(state, age.text, growth, session.Bonding, GrowthChips(babySlot, state, null),
                ChapterNext(state, babySlot));
            report.UpdateDetails(BabyReport.From(state), growth,
                TemperamentLine(session.Security, session.Curiosity, state.Bond));
            report.ShowAlbum(AlbumLines(state));
            UpdatePhotoTile();
            UpdateTalkTile(state);
            feeding.UpdateDetails(state, status.text);
            UpdateHealthControls(state, reaction, reactionText);
            LayoutTopStack();
            LayoutCareSheet();
        }

        // Whose needs the bars last showed.
        private (int Slot, long Arrived) barsOf = (-1, 0);

        // Whether the bars are about to show someone else's needs; they then jump there instead of gliding over from the
        // last one's.
        private bool BarsChangeHands(HouseholdCompanion companion)
        {
            var next = companion == null ? (-1, 0L) : (companion.Slot, companion.AdoptedAt.UtcTicks);
            if (barsOf == next)
                return false;
            barsOf = next;
            return true;
        }

        // "Day 1" is the day a little one arrives.
        private static string DayLine(TimeSpan age, string stage) => $"Day {(int)age.TotalDays + 1} · {stage}";

        private string StageName(BabyState state)
        {
            if (IsGrownUp(state))
                return "Grown up";
            if (TeenChapter.IsTeen(state))
                return "Teen";
            if (SchoolChapter.IsSchoolKid(state))
                return "School kid";
            if (KidChapter.IsLittleKid(state))
                return "Little kid";
            if (ToddlerChapter.IsToddler(state))
                return "Toddler";
            if (state.CanWalk)
                return "Early walker";
            if (state.CanCrawl)
                return "Crawler";

            return state.CanSitAndReach ? "Early sitter" : "Newborn";
        }

        private static string ToyName(Toy toy) => toy == Toy.Plush ? "Plush" : "Rattle";

        private static string DescribeReaction(string name, Reaction reaction, Toy toy, Food food)
        {
            switch (reaction)
            {
                case Reaction.Satisfied: return $"{name} looks satisfied after their {FoodName(food).ToLowerInvariant()}.";
                case Reaction.Calmed: return $"{name} relaxes as you soothe them.";
                case Reaction.Rested: return $"{name} settled for a nap and woke up rested.";
                case Reaction.FreshDiaper: return $"{name} is clean and dry after a fresh diaper.";
                case Reaction.FreshBath: return $"{name} splashed in the bath and feels fresh and relaxed.";
                case Reaction.EnjoysStory: return $"{name} watches the pages as you read together.";
                case Reaction.StackedBlocks: return $"{name} beams at the block tower you built together.";
                case Reaction.NewSoundComforted: return $"{name} settles in your arms as the sound fades.";
                case Reaction.NewSoundExplored: return $"{name} listens closely as you explore the sound together.";
                case Reaction.TracksToy: return $"{name} follows the {ToyName(toy).ToLowerInvariant()} with their eyes.";
                case Reaction.ReachesForToy: return $"{name} sits up and reaches for the {ToyName(toy).ToLowerInvariant()}.";
                case Reaction.CrawlsToToy: return $"{name} crawls toward the {ToyName(toy).ToLowerInvariant()}.";
                case Reaction.WalksToToy: return $"{name} takes a few steps toward the {ToyName(toy).ToLowerInvariant()}.";
                case Reaction.PushesToyAway: return $"{name} is too upset to play and pushes it away. Soothing will help.";
                case Reaction.TooFull:
                    return $"{name} is too full for the {FoodName(food).ToLowerInvariant()} and spits up a little. Try again later.";
                default: return string.Empty;
            }
        }

        // What the baby needs, or (when nothing does) where temperament stands, or a quiet line.
        private static string DescribeNeeds(BabyState state, string temperament = null)
        {
            const double low = 45;
            if (state.Health < low)
                return $"{state.Name} looks a little pale and could use some care.";
            if (state.Cleanliness < low)
                return $"{state.Name} could use a fresh diaper.";
            if (state.Energy < low && state.Energy <= state.Satiety && state.Energy <= state.Comfort)
                return $"{state.Name} rubs their eyes. It might be time for a nap.";
            if (state.Satiety < low && state.Satiety <= state.Comfort)
                return $"{state.Name} seems hungry.";
            if (state.Comfort < low)
                return $"{state.Name} is unsettled and might like some soothing.";
            return temperament ?? $"{state.Name} is looking around the nursery.";
        }

        private void ReportFailure(Exception error, string message)
        {
            Debug.LogException(error);
            if (HouseholdFeedback() is Text householdFeedback)
                householdFeedback.text = message;
            else if (goodbye.Root.activeSelf)
                goodbye.Feedback.text = message;
            else if (view == HouseholdView.Home)
                home.Feedback.text = message;
            else if (blocks.Root.activeSelf)
                blocks.Feedback.text = message;
            else if (decor.Root.activeSelf)
                decor.Feedback.text = message;
            else if (clothesPanel.Root.activeSelf)
                clothesPanel.Feedback.text = message;
            else if (routine.Root.activeSelf)
                routine.Summary.text = message;
            else if (style.Root.activeSelf)
                style.Feedback.text = message;
            else if (diaper.Root.activeSelf)
                diaper.Feedback.text = message;
            else if (hygiene.Root.activeSelf)
                hygiene.Feedback.text = message;
            else if (newSound.Root.activeSelf)
                newSound.Scene.text = message;
            else if (feeding.Root.activeSelf)
                feeding.Feedback.text = message;
            else if (development.Root.activeSelf)
                development.Say(message);
            else if (journal.Root.activeSelf)
                journal.Say(message);
            else if (doctor.Root.activeSelf)
                doctor.Say(message);
            else if (lifeEvent.Root.activeSelf)
                lifeEvent.Say(message);
            else if (talk.Root.activeSelf)
                talk.ShowNote(message);
            else if (controls.activeSelf)
                status.text = message;
            else if (welcome.activeSelf)
                saveError.text = message;
            else
                // A screen with no line of its own for it.
                ShowTopHint(message, "FeelingWorried", 6);
        }

        private void BuildInterface()
        {
            if (FindFirstObjectByType<EventSystem>() == null)
            {
                var input = new GameObject("Nursery Input", typeof(EventSystem), typeof(StandaloneInputModule));
                input.transform.SetParent(transform, false);
            }

            var canvasObject = new GameObject("Nursery Overlay", typeof(RectTransform),
                typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(720, 1120);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            safeArea = Box("Safe Area", canvas.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            FitSafeArea();

            BuildHeader();

            const float welcomeHeight = 316;
            var starter = Tray("Welcome", false, welcomeHeight);
            welcome = starter.parent.gameObject;
            SheetHeading("Prompt", starter, "What’s your baby’s name?", welcomeHeight);
            backToHome = SheetClose("Back to home", starter, welcomeHeight, ShowHome);
            backToHome.gameObject.SetActive(false);
            var field = Box("Name", starter, Vector2.zero, Vector2.right, new Vector2(3, 134), new Vector2(-3, 222));
            nameField = field.gameObject.AddComponent<InputField>();
            nameField.targetGraphic = TextField(field);
            nameField.colors = Pressable();
            nameField.characterLimit = 28;
            nameField.lineType = InputField.LineType.SingleLine;
            nameField.textComponent = Label("Entered Name", field, "", 34, Ink, TextAnchor.MiddleLeft,
                new Vector2(28, 0), Vector2.one, new Vector2(-28, 0), FontStyle.Bold);
            nameField.placeholder = Label("Placeholder", field, "Baby name", 30, Secondary,
                TextAnchor.MiddleLeft, new Vector2(28, 0), Vector2.one, new Vector2(-28, 0));
            adopt = ActionButton("Start raising", starter, 0, 1, 8, 104, Adopt, Fern, Ink);
            adopt.interactable = false;
            saveError = Label("Save Message", starter, "", 24, BlushInk, TextAnchor.MiddleLeft,
                new Vector2(4, 106), Vector2.right, new Vector2(0, 134));

            var panel = Tray("Care", false, 378);
            controls = panel.parent.gameObject;
            BuildCareSheet(panel);
            development = new DevelopmentPanel(Tray("Development Panel", false, DevelopmentPanel.Height),
                CloseGrowth, () => Care(CareAction.ReadStory), OpenBlocks,
                () => ShowPanel(NurseryPanel.Report), OpenGrowthJournal);
            report = new ReportPanel(Tray("Report Panel", false, ReportPanel.Height), () => ShowPanel(NurseryPanel.Development));
            blocks = new StackBlocksPanel(Tray("Blocks Panel", false, 378),
                () => ShowPanel(NurseryPanel.Development), CompleteBlocks);
            feeding = new FeedingPanel(Tray("Feeding Panel", false, 360),
                () => ShowPanel(NurseryPanel.Care), food => Care(CareAction.Feed, food: food));
            newSound = new NewSoundPanel(Tray("New Sound Panel", false, 360),
                () => ShowPanel(NurseryPanel.Care), action => Care(action));
            hygiene = new HygienePanel(Tray("Hygiene Panel", false, 360),
                () => ShowPanel(NurseryPanel.Care), OpenDiaperExercise, () => BabyGameTapped(CareAction.Bath));
            diaper = new DiaperPanel(Tray("Diaper Panel", false, 378),
                () => ShowPanel(NurseryPanel.Hygiene), CompleteDiaper);
            decor = new DecorPanel(Tray("Decor Panel", false, 360), CloseDecor, ChooseRoomTheme);
            style = new StylePanel(Tray("Style Panel", false, 378), () => ShowPanel(NurseryPanel.Care), ChooseAppearance);
            BuildHealth(panel);
            BuildTalk();
            BuildRoutine();
            BuildBigHouse();
            BuildHome();
            controls.SetActive(false);
            SettleText(canvas.transform);
            LayoutTopStack();
            LayoutCareSheet();
        }

        private enum NurseryPanel { Care, Development, Blocks, Report, Feeding, NewSound, Hygiene, Diaper, Decor, Style, Routine, Doctor, Journal, Talk, Game, Moment }

        private void ShowPanel(NurseryPanel next)
        {
            var previous = activePanel;
            activePanel = next;
            // Leaving Decor or Style ends a preview of a locked look: the saved one (or its free default) comes back.
            if (previous == NurseryPanel.Decor && next != NurseryPanel.Decor)
                EndDecorPreview();
            if (previous == NurseryPanel.Style && next != NurseryPanel.Style && session?.State != null)
                ApplyBabyAppearance(session.State.Appearance);
            UpdatePanelVisibility(true);
            switch (next)
            {
                case NurseryPanel.Development:
                    var developmentFocus = previous switch
                    {
                        NurseryPanel.Blocks => development.StackBlocks,
                        NurseryPanel.Report => development.OpenReport,
                        NurseryPanel.Journal => development.OpenJournal,
                        _ => development.ReadStory
                    };
                    developmentFocus.Select();
                    break;
                case NurseryPanel.Report:
                    report.Done.Select();
                    break;
                case NurseryPanel.Journal:
                    journal.Close.Select();
                    break;
                case NurseryPanel.Blocks:
                    blocks.FirstBlock.Select();
                    break;
                case NurseryPanel.Feeding:
                    feeding.Milk.Select();
                    break;
                case NurseryPanel.NewSound:
                    newSound.Comfort.Select();
                    break;
                case NurseryPanel.Hygiene:
                    hygiene.Feedback.text = string.Empty;
                    hygiene.ChangeDiaper.Select();
                    break;
                case NurseryPanel.Diaper:
                    diaper.StartControl.Select();
                    break;
                case NurseryPanel.Decor:
                    decor.Layout(false);
                    ApplyNurseryTheme(session.State.NurseryTheme);
                    decor.ChoiceFor(session.State.NurseryTheme).Select();
                    break;
                case NurseryPanel.Routine:
                    (session.State.Care.Style == CareStyle.Gentle ? routine.GentleButton : routine.StandardButton).Select();
                    break;
                case NurseryPanel.Doctor:
                    (doctor.Visit.gameObject.activeSelf ? doctor.Visit : doctor.Done).Select();
                    break;
                case NurseryPanel.Talk:
                    talk.FirstChip.Select();
                    break;
                case NurseryPanel.Style:
                    style.Open(session.State.Appearance);
                    // Shows the failure note again if the saved look's art could not be built.
                    ApplyBabyAppearance(session.State.Appearance);
                    break;
                default:
                    switch (previous)
                    {
                        case NurseryPanel.Feeding: feedButton.Select(); break;
                        case NurseryPanel.Development: developmentButton.Select(); break;
                        case NurseryPanel.Diaper:
                        case NurseryPanel.Hygiene: washUpButton.Select(); break;
                        case NurseryPanel.Decor: decorButton.Select(); break;
                        case NurseryPanel.Style: styleButton.Select(); break;
                        case NurseryPanel.Routine: routineButton.Select(); break;
                        case NurseryPanel.Talk:
                            (talkButton.gameObject.activeSelf ? talkButton : developmentButton).Select();
                            break;
                        case NurseryPanel.Doctor:
                            (healthButton.gameObject.activeSelf && healthButton.interactable ? healthButton : developmentButton).Select();
                            break;
                        case NurseryPanel.NewSound:
                            (newSoundNotice.gameObject.activeSelf ? newSoundNotice : feedButton).Select();
                            break;
                    }
                    break;
            }
        }

        private void UpdatePanelVisibility(bool adopted)
        {
            controls.SetActive(adopted && activePanel == NurseryPanel.Care);
            development.Root.SetActive(adopted && activePanel == NurseryPanel.Development);
            blocks.Root.SetActive(adopted && activePanel == NurseryPanel.Blocks);
            report.Root.SetActive(adopted && activePanel == NurseryPanel.Report);
            feeding.Root.SetActive(adopted && activePanel == NurseryPanel.Feeding);
            hygiene.Root.SetActive(adopted && activePanel == NurseryPanel.Hygiene);
            diaper.Root.SetActive(adopted && activePanel == NurseryPanel.Diaper);
            decor.Root.SetActive(adopted && activePanel == NurseryPanel.Decor);
            style.Root.SetActive(adopted && activePanel == NurseryPanel.Style);
            routine.Root.SetActive(adopted && activePanel == NurseryPanel.Routine);
            doctor.Root.SetActive(adopted && activePanel == NurseryPanel.Doctor);
            talk.Root.SetActive(adopted && activePanel == NurseryPanel.Talk);
            ApplyMiniGame();
            ApplyLifeEvent();
            // The journal opens from Growth here, or from Home for any companion.
            journal.Root.SetActive(view == HouseholdView.Journal || (adopted && activePanel == NurseryPanel.Journal));
            UpdateHouseholdChips(adopted && activePanel == NurseryPanel.Care);
            var hasPendingSound = adopted && session.State.HasPendingNewSound;
            newSound.Root.SetActive(hasPendingSound && activePanel == NurseryPanel.NewSound);
            UpdateNewSoundNotice(hasPendingSound);
            LayoutTopStack();
            LayoutCareSheet();
        }

        // A bottom sheet as wide as a phone screen, with a Content box height units tall whose bottom sits SheetBottomPad
        // above the safe area's bottom edge.
        private RectTransform Tray(string label, bool top, float height)
        {
            var root = Box(label, safeArea, new Vector2(0.5f, 0), new Vector2(0.5f, 0),
                new Vector2(-360, 0), new Vector2(360, height + SheetChrome));
            sheets.Add(root);
            Sheet(root);
            return Box("Content", root, Vector2.zero, Vector2.one, new Vector2(SheetPad, SheetBottomPad),
                new Vector2(-SheetPad, -SheetTopPad));
        }

        // Every bottom sheet, so the stage can keep the baby or pet above whichever one is open.
        private readonly List<RectTransform> sheets = new List<RectTransform>();
        private readonly Vector3[] stageCorners = new Vector3[4];
        private float stageBottom; // the open sheet's upper edge, in screen pixels
        private float stageSide; // and its left edge: a wide window shows the room beside it

        // Tells the stage which part of the screen is open: above the tallest open sheet and below the header. The overlay
        // canvas reports corners in screen pixels.
        private void FrameStage()
        {
            if (nursery == null || Screen.height < 1)
                return;

            // On Home the pet has the room from its name up to the chips, close up, whatever lies over the page.
            if (PageShown(HouseholdView.Home))
            {
                home.Room.GetWorldCorners(stageCorners);
                stageBottom = 0;
                var pet = HomeCompanion?.PetState;
                var species = pet?.Species;
                nursery.SetOpenBand(stageCorners[0].y / Screen.height, stageCorners[1].y / Screen.height,
                    species == BAIby.Simulation.Pets.Species.Cat || species == BAIby.Simulation.Pets.Species.Dog ? pet.Stage == BAIby.Simulation.Pets.PetStage.Young ? 1.5f : 1.2f : species.HasValue ? 1.15f : 1, true);
                return;
            }

            var bottom = 0f;
            foreach (var sheet in sheets)
            {
                if (sheet == null || !sheet.gameObject.activeInHierarchy)
                    continue;
                sheet.GetWorldCorners(stageCorners);
                bottom = Mathf.Max(bottom, stageCorners[1].y);
                stageSide = stageCorners[1].x;
            }

            stageBottom = bottom;
            var top = (float)Screen.height;
            var over = logo != null && logo.Root.gameObject.activeInHierarchy ? logo.Root
                : header != null && header.activeInHierarchy ? (RectTransform)header.transform : null;
            if (over != null)
            {
                over.GetWorldCorners(stageCorners);
                top = Mathf.Min(top, stageCorners[0].y);
            }

            nursery.SetOpenBand(bottom / Screen.height, top / Screen.height);
        }

        // The sheet's paper: solid from edge to edge with round top corners, outlined like the art. It runs on below the
        // screen and a little past its sides, so there is never a seam around it.
        private static void Sheet(RectTransform root)
        {
            var surface = Surface(Box("Sheet Surface", root, Vector2.zero, Vector2.one, new Vector2(-Px(3), -600),
                new Vector2(Px(3), 0)), Paper);
            SoftShapes.Radius(surface, Px(30));
            Sticker(surface, 3, 0, false);
            // Taps on the paper stay off the room behind it (InOpenRoom).
            surface.raycastTarget = true;
        }

        // An entry field: an outlined well to write in.
        private static Image TextField(RectTransform field)
        {
            var image = Surface(field, Color.white);
            image.raycastTarget = true;
            SoftShapes.Radius(image, Px(16));
            Edge(image, 3);
            return image;
        }

        private void FitSafeArea()
        {
            var area = Screen.safeArea;
            var screen = new Vector2Int(Screen.width, Screen.height);
            if (screen.x < 1 || screen.y < 1 || (area == previousSafeArea && screen == previousScreen))
                return;
            safeArea.anchorMin = new Vector2(area.xMin / screen.x, area.yMin / screen.y);
            safeArea.anchorMax = new Vector2(area.xMax / screen.x, area.yMax / screen.y);
            previousSafeArea = area;
            previousScreen = screen;
        }

        // A need's bar in its own colour. It sits on the tile of the care that fills it, so what is low and what helps are
        // one thing; health, which every care helps, sits beside the name. Under LowNeed its tile asks for attention.
        private const float LowNeed = 30;

        private static NeedMeter Meter(string objectName, Transform parent, Color color)
        {
            var root = Box(objectName, parent, Vector2.zero, Vector2.right, Vector2.zero, Vector2.zero);
            var track = Box("Bar", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            return new NeedMeter(root, track, Bar("Fill", track, color));
        }

        private sealed class NeedMeter
        {
            public readonly RectTransform Root;
            private readonly RectTransform track;
            private readonly Image fill;
            private TileFace tile;
            private Image floor;

            public NeedMeter(RectTransform root, RectTransform track, Image fill)
            {
                Root = root;
                this.track = track;
                this.fill = fill;
            }

            // The tile whose care fills this need; it turns yellow and wears a "!" while the need is low.
            public void On(TileFace face)
            {
                tile = face;
                face.Need = Root;
            }

            // A small mark on the bar at a helper's floor while that helper is active; null hides it.
            public void SetFloor(double? value)
            {
                if (value == null)
                {
                    if (floor != null)
                        floor.gameObject.SetActive(false);
                    return;
                }

                if (floor == null)
                    floor = Surface(Box("Helper floor", track, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero), Ink);
                var at = Mathf.Lerp(0.07f, 0.96f, Mathf.Clamp01((float)(value.Value / 100)));
                var rect = floor.rectTransform;
                rect.anchorMin = new Vector2(at, 0);
                rect.anchorMax = new Vector2(at, 1);
                rect.offsetMin = new Vector2(-2, 2);
                rect.offsetMax = new Vector2(2, -2);
                floor.gameObject.SetActive(true);
            }

            // Bars glide to a new value; within a moment of care (PopWindow) a rise also shows "+25" over the bar and gives
            // it a little pulse.
            private static readonly List<NeedMeter> Gliding = new List<NeedMeter>();
            public static float PopWindow = -10;
            private float shown = -1;
            private float target;
            private Text pop;
            private float popAt = -10;

            public void Set(double amount, bool jump = false)
            {
                target = Mathf.Clamp((float)amount, 0, 100);
                if (jump || shown < 0 || !Root.gameObject.activeInHierarchy)
                {
                    shown = target;
                    Apply();
                    return;
                }

                var rise = Mathf.RoundToInt(target - shown);
                if (rise >= 3 && Time.unscaledTime < PopWindow)
                    ShowPop("+" + rise);
                if (!Gliding.Contains(this))
                    Gliding.Add(this);
            }

            private void Apply()
            {
                // A sliver always shows, so an empty bar still reads as a bar.
                fill.fillAmount = Mathf.Lerp(0.07f, 1, shown / 100);
                if (tile != null)
                    tile.SetLow(shown < LowNeed);
            }

            private void ShowPop(string text)
            {
                if (pop == null)
                {
                    pop = NurseryPreview.Label("Need pop", Root, "", 34, FernDeep, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one,
                        Vector2.zero, FontStyle.Bold);
                    pop.rectTransform.offsetMin = new Vector2(-20, 24);
                    pop.rectTransform.offsetMax = new Vector2(20, 44);
                }

                pop.text = text;
                pop.gameObject.SetActive(true);
                popAt = Time.unscaledTime;
            }

            public static void TickAll(float dt)
            {
                var now = Time.unscaledTime;
                for (var i = Gliding.Count - 1; i >= 0; i--)
                {
                    var meter = Gliding[i];
                    if (meter.Root == null)
                    {
                        Gliding.RemoveAt(i);
                        continue;
                    }

                    var gap = meter.target - meter.shown;
                    meter.shown = Mathf.Abs(gap) < 0.3f ? meter.target : meter.shown + gap * Mathf.Min(1, dt * 7);
                    meter.Apply();
                    var age = now - meter.popAt;
                    var pulse = age < 0.35f ? 1 + 0.12f * Mathf.Sin(age / 0.35f * Mathf.PI) : 1;
                    meter.track.localScale = new Vector3(pulse, pulse, 1);
                    if (meter.pop != null && meter.pop.gameObject.activeSelf)
                    {
                        if (age > 1.1f)
                        {
                            meter.pop.gameObject.SetActive(false);
                        }
                        else
                        {
                            meter.pop.rectTransform.anchoredPosition = new Vector2(0, 34 + age * 60);
                            var c = meter.pop.color;
                            meter.pop.color = new Color(c.r, c.g, c.b, Mathf.Clamp01((1.1f - age) / 0.4f));
                        }
                    }

                    if (meter.shown == meter.target && age > 1.1f)
                        Gliding.RemoveAt(i);
                }
            }
        }

        // A button: a sticker in the colour of what it means (Fern for the main thing to do, Paper for the rest, Honey for
        // what is chosen). With a clear background it draws nothing and only takes taps.
        private static Button ActionButton(string label, Transform parent, float left, float right,
            float bottom, float top, Action action, Color background, Color foreground)
        {
            var root = Box(label, parent, new Vector2(left, 0), new Vector2(right, 0),
                new Vector2(3, bottom), new Vector2(-3, top));
            var image = Surface(root, background);
            image.raycastTarget = true;
            SoftShapes.Radius(image, Px(16));
            if (background.a > 0)
            {
                Sticker(image);
                root.gameObject.AddComponent<PressBounce>();
            }

            var button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.colors = Pressable();
            button.onClick.AddListener(Clicked);
            button.onClick.AddListener(() => action());
            var text = Label("Label", root, label, 31, foreground, TextAnchor.MiddleCenter,
                new Vector2(14, 0), Vector2.one, new Vector2(-14, 0), FontStyle.Bold);
            FitText(text, 22, 31);
            return button;
        }

        // A square button with an icon, 44 px or more on the phone target.
        private static Button IconButton(string objectName, Transform parent, string icon, Action action,
            Color background)
        {
            var button = Chunk(objectName, parent, action, background);
            IconAt(objectName + " Icon", button.transform, icon, Ink, new Vector2(0.5f, 0.5f), Vector2.zero, Px(24));
            return button;
        }

        // The same with a picture (Art) on it, such as the house that leads Home.
        private static Button ArtButton(string objectName, Transform parent, string art, Action action,
            Color background, float size = 60)
        {
            var button = Chunk(objectName, parent, action, background);
            ArtAt(objectName + " Art", button.transform, art, new Vector2(0.5f, 0.5f), Vector2.zero, size);
            return button;
        }

        private static Button Chunk(string objectName, Transform parent, Action action, Color background)
        {
            var root = Box(objectName, parent, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            var image = Surface(root, background);
            image.raycastTarget = true;
            SoftShapes.Radius(image, Px(17));
            Sticker(image);
            root.gameObject.AddComponent<PressBounce>();
            var button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.colors = Pressable();
            button.onClick.AddListener(() => action());
            button.onClick.AddListener(Clicked);
            return button;
        }

        private static ColorBlock Pressable()
        {
            var colors = ColorBlock.defaultColorBlock;
            colors.normalColor = Color.white;
            // A warm touch of light, never grey: grey reads as switched off.
            colors.highlightedColor = new Color(1, 0.985f, 0.94f, 1);
            colors.selectedColor = new Color(1, 0.985f, 0.94f, 1);
            colors.pressedColor = new Color(0.93f, 0.90f, 0.84f, 1);
            colors.disabledColor = new Color(1, 1, 1, 0.5f);
            colors.fadeDuration = 0.08f;
            return colors;
        }

        private static Image Surface(RectTransform target, Color color)
        {
            var image = target.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        // Bold labels of 30 units and up are headings (Baloo 2); other bold labels are strong (Nunito ExtraBold);
        // the rest are body text (Nunito Bold).
        private static Text Label(string objectName, Transform parent, string value, int size,
            Color color, TextAnchor alignment, Vector2 inset, Vector2 anchorMax, Vector2 end,
            FontStyle weight = FontStyle.Normal)
        {
            var root = Box(objectName, parent, Vector2.zero, anchorMax, inset, end);
            var text = root.gameObject.AddComponent<Text>();
            SetRole(text, weight == FontStyle.Normal ? TextRole.Body : size >= 30 ? TextRole.Heading : TextRole.Strong);
            text.text = value;
            text.color = color;
            text.alignment = alignment;
            text.fontSize = size;
            text.raycastTarget = false;
            text.supportRichText = false;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        private static RectTransform Box(string label, Transform parent, Vector2 anchorMin,
            Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var rect = new GameObject(label, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
            return rect;
        }
    }
}
