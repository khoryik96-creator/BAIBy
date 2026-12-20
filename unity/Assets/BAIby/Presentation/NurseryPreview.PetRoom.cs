using System;
using System.Collections.Generic;
using BAIby.Application;
using BAIby.Simulation;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // A pet's room: the nursery's top bar (name, age, Bond, the Home and switch chips) with the species'
    // meters, the pet on the floor at its layout scale, and care buttons for the verbs the species has.
    // The cue line answers each care action; a nap, or a sleepy pet, shows the rest pose, and growing up
    // swaps to the Grown poses with a celebration. A species with a care profile (the cat, care slice 7) adds the
    // nursery's care systems: see NurseryPreview.PetCare.cs.
    public sealed partial class NurseryPreview
    {
        private const double SleepyEnergy = 30;
        // Below this (and above SleepyEnergy) a pet is drowsy: heavy lids and a nodding head.
        private const double DrowsyEnergy = 45;

        // A property, not a static field: the tints live in another part of this partial class, and static fields
        // across partial files may initialise in either order, which left every pet tile transparent.
        private static Color[] TileTints => new[] { Peach, Lilac, Sky, Mint, Butter, Blush };

        private readonly NeedMeterSlot[] petMeters = new NeedMeterSlot[PetCatalog.MaxVisibleMeters];
        private readonly List<Button> petVerbButtons = new List<Button>();
        private GameObject petCare;
        private RectTransform petHead;
        private RectTransform petVerbArea;
        private Text petTitle;
        private Text petBond;
        private Text petStatus;
        private Image petBubble;
        private RectTransform petBubbleRect;
        private string petBubbleText;
        private Button petNextDay;
        private Button petDecorButton;
        private Button petArcadeButton;
        private Button petUpgradesButton;
        private Button petWishButton;
        private Species? petVerbsFor;
        private int petSlot;

        // The pet's room follows the nursery's pattern: its rings in the needs card, and a care sheet with one
        // pastel tile per care verb above Next day.
        private void BuildPetRoom()
        {
            for (var i = 0; i < petMeters.Length; i++)
            {
                petMeters[i] = new NeedMeterSlot(Meter("Pet need " + (i + 1), needsCard, "", Fern));
                petMeters[i].Root.gameObject.SetActive(false);
            }

            var panel = Tray("Pet Care Panel", false, 378);
            petCare = panel.parent.gameObject;
            petHead = Box("Pet Care Heading", panel, Vector2.zero, Vector2.right, Vector2.zero, Vector2.zero);
            petTitle = Label("Pet Care Title", petHead, "", 36, Ink, TextAnchor.MiddleLeft,
                Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
            FitText(petTitle, 26, 36);
            petBond = Label("Pet Bond", petHead, "", 22, Secondary, TextAnchor.MiddleLeft,
                Vector2.zero, Vector2.one, Vector2.zero);
            FitText(petBond, 16, 22);
            BuildBondHearts();
            petVerbArea = Box("Pet care buttons", panel, Vector2.zero, Vector2.right, Vector2.zero, Vector2.zero);
            petNextDay = CareTile("Pet preview next day", petVerbArea, "Next day", "NextDay", Mist, PreviewPetNextDay);
            BuildPetCareControls(panel);
            BuildGlassPanel();

            petBubbleRect = Box("Pet Speech Bubble", petCare.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1),
                Vector2.zero, Vector2.zero);
            petBubbleRect.pivot = Vector2.zero;
            petBubble = Surface(petBubbleRect, Paper);
            SoftShapes.Bubble(petBubble, true, Px(16));
            SoftShapes.Lift(petBubble.gameObject);
            petStatus = Label("Pet Reaction", petBubbleRect, "", 24, Ink, TextAnchor.MiddleLeft,
                Vector2.zero, Vector2.one, Vector2.zero);
            petStatus.rectTransform.offsetMin = new Vector2(Px(12), Px(8));
            petStatus.rectTransform.offsetMax = new Vector2(-Px(12), -Px(8));
            petCare.SetActive(false);
        }

        // Lays out the pet's care sheet like the nursery's: heading, tiles in two rows, Next day.
        private void LayoutPetSheet()
        {
            if (petVerbArea == null || safeArea == null)
                return;

            var metrics = Metrics();
            petTabBar.Place(metrics.Bottom, TabBarHeight);
            var y = metrics.Bottom + TabBarHeight + metrics.Gap;
            var all = new List<Button>(petVerbButtons) { petPhotoButton, petTrimButton, petHealthButton,
                petGrowthButton, petRoutineButton, petUpgradesButton, petNextDay, petDecorButton, petArcadeButton, petWishButton };
            y += LayoutTabTiles(petVerbArea, TabTiles(all, petHealthButton), y, metrics.Tile, metrics.Gap) + 20;
            petHead.offsetMin = new Vector2(0, y);
            petHead.offsetMax = new Vector2(0, y + metrics.Heading);
            var right = 0f;
            if (switchChip != null && switchChip.gameObject.activeSelf && switchChip.transform.parent == petHead)
                right = PlacePill((RectTransform)switchChip.transform, switchLabel, right, metrics.Heading, 260, 0);
            LayoutTitleBlock(petTitle, petBond, right, metrics.Heading);
            LayoutBondHearts(right, metrics.Heading);
            var sheet = (RectTransform)petCare.transform;
            sheet.offsetMax = new Vector2(sheet.offsetMax.x, y + metrics.Heading + SheetBottomPad + SheetTopPad);
            LayoutBubble(petBubble, petBubbleRect, petStatus, sheet, 0);
            petBubbleText = petStatus.text;
        }

        // The words fade away once read (longer lines stay longer), so the room is the pet, not a page of text.
        private string petBubbleSeen;
        private float petBubbleSince;
        private CanvasGroup petBubbleFade;

        private void UpdatePetBubble()
        {
            if (petStatus == null)
                return;
            UpdateBondHearts();
            if (petStatus.text != petBubbleText)
            {
                LayoutBubble(petBubble, petBubbleRect, petStatus, (RectTransform)petCare.transform, 0);
                petBubbleText = petStatus.text;
            }

            var now = Time.unscaledTime;
            if (petStatus.text != petBubbleSeen)
            {
                petBubbleSeen = petStatus.text;
                petBubbleSince = now;
            }

            if (petBubbleFade == null)
            {
                petBubbleFade = petBubbleRect.gameObject.AddComponent<CanvasGroup>();
                petBubbleFade.blocksRaycasts = false;
                petBubbleFade.interactable = false;
            }

            var stays = Mathf.Min(9f, 3f + (petBubbleSeen?.Length ?? 0) * 0.04f);
            var age = now - petBubbleSince;
            petBubbleFade.alpha = age < stays ? Mathf.Clamp01(age / 0.2f) : Mathf.Clamp01(1 - (age - stays) / 0.6f);
        }

        // Bond as three hearts beside the name: the first fills on the way to Trusting, the second on the way to Best
        // friends, the third as best friends grow closer still. A rise in bond makes them pulse.
        private readonly Image[] bondFills = new Image[3];
        private RectTransform bondHearts;
        private int bondHeartsSlot = -1;
        private double bondHeartsShown;
        private float bondPulseAt = -10;

        private void BuildBondHearts()
        {
            bondHearts = Box("Bond hearts", petHead, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, Vector2.zero);
            bondHearts.pivot = new Vector2(0, 0.5f);
            for (var i = 0; i < bondFills.Length; i++)
            {
                var slot = Box("Heart " + (i + 1), bondHearts, new Vector2(i / 3f, 0), new Vector2((i + 1) / 3f, 1),
                    new Vector2(2, 0), new Vector2(-2, 0));
                var back = Surface(slot, new Color(0.93f, 0.45f, 0.55f, 0.22f));
                back.sprite = Icon("Heart");
                back.preserveAspect = true;
                back.raycastTarget = false;
                var fillBox = Box("Fill", slot, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                var fill = Surface(fillBox, new Color(0.93f, 0.45f, 0.55f, 1));
                fill.sprite = Icon("Heart");
                fill.preserveAspect = true;
                fill.type = Image.Type.Filled;
                fill.fillMethod = Image.FillMethod.Vertical;
                fill.fillOrigin = (int)Image.OriginVertical.Bottom;
                fill.raycastTarget = false;
                bondFills[i] = fill;
            }
        }

        private void PaintBondHearts(int slot, double bond)
        {
            if (bondHearts == null)
                return;
            if (slot == bondHeartsSlot && bond > bondHeartsShown + 0.01)
                bondPulseAt = Time.unscaledTime;
            bondHeartsSlot = slot;
            bondHeartsShown = bond;
            var steps = new[] { 0.0, PetState.TrustingBond, PetState.BestFriendsBond, 100.0 };
            for (var i = 0; i < bondFills.Length; i++)
            {
                // Any progress on a heart shows: the fill starts a third of the way up (a heart's tip alone is too small
                // to see), then rises to the top as the bond grows towards the next tier.
                var k = Mathf.Clamp01((float)((bond - steps[i]) / (steps[i + 1] - steps[i])));
                bondFills[i].fillAmount = k <= 0 ? 0 : 0.3f + 0.7f * k;
            }
        }

        private void LayoutBondHearts(float right, float height)
        {
            if (bondHearts == null || petHead.rect.width <= 0)
                return;
            var size = Px(26);
            var width = size * 3 + Px(6);
            var room = Mathf.Max(0, petHead.rect.width - right - width - Px(12));
            var name = Mathf.Min(petTitle.preferredWidth, room);
            petTitle.rectTransform.offsetMax = new Vector2(-(petHead.rect.width - name - Px(4)), 0);
            bondHearts.sizeDelta = new Vector2(width, size);
            bondHearts.anchoredPosition = new Vector2(name + Px(12), 0);
        }

        private void UpdateBondHearts()
        {
            if (bondHearts == null)
                return;
            var age = Time.unscaledTime - bondPulseAt;
            var pulse = age < 0.6f ? 1 + 0.25f * Mathf.Sin(age / 0.6f * Mathf.PI) : 1;
            bondHearts.localScale = Vector3.one * pulse;
        }

        private void ShowPetRoom(HouseholdCompanion companion) => ShowPetRoom(companion, null);

        // Opens a pet's room. Switching never advances time; growing up while off screen is celebrated here, once.
        private void ShowPetRoom(HouseholdCompanion companion, string message)
        {
            if (companion?.PetState == null)
                return;

            if (petSlot != companion.Slot)
            {
                petTouch = false;
                boopTimes.Clear();
                petStage?.ResetState();
            }

            petSlot = companion.Slot;
            shownSpecies = companion.PetState.Species;
            view = HouseholdView.PetRoom;
            activePanel = NurseryPanel.Care;
            petPanel = PetPanel.Care;
            decorPreview = false;
            nursery.ResetPresentation();
            BuildPetVerbs(companion.PetState.Species);
            var celebration = TakePetCelebrations(out var failure);
            // The first week's story line, once a day, when nothing else has to be said.
            if (message == null && celebration == null && TryStory(companion, out var story))
                message = story;
            else if (message == null && celebration == null && TryRitual(companion, out var ritual))
                message = ritual;
            else if (message == null && celebration == null && TryRecall(companion, out var memory))
                message = memory;
            PaintPetRoom(Joined(ReunionLine(companion.PetState), celebration ?? message));
            // It comes over to say hello when you open its room.
            petStage.Greet();
            thoughtQuietUntil = Time.unscaledTime + 1.5f;
            // The pet's journey (golden years, a best friend) is celebrated on arrival, after whatever the room said.
            var journeyLine = celebration == null ? NotePetJourney(companion) : null;
            if (journeyLine != null)
                PaintPetRoom(message != null ? message + " " + journeyLine : journeyLine);
            // A little moment opens once a day unless something was celebrated; the room's words stay in its bubble
            // (a helper summary or a memory would otherwise hide every moment).
            else if (celebration == null)
                TryOpenLifeEvent(companion);
            var first = petVerbButtons.Count > 0 ? petVerbButtons[0] : null;
            if (first != null)
                first.Select();
            if (failure != null)
                Debug.LogException(failure);
            // A yearly gotcha day brings the certificate back, once that day.
            if (message == null && IsGotchaDay(companion) &&
                storiesShown.Add("gotcha:" + companion.AdoptedAt.UtcTicks + ":" + household.Now.Year))
                ShowCertificate(companion, false);
        }

        // The minute tick and resume: every companion advances, and the room shows any growth.
        private void RefreshPetRoom()
        {
            Exception failure = null;
            try
            {
                household.AdvanceAll(activeOnScreen: false);
            }
            catch (Exception error)
            {
                failure = error;
            }

            if (FindCompanion(petSlot)?.PetState == null || household.IsResting(petSlot))
            {
                ShowHome();
                return;
            }

            var celebration = TakePetCelebrations(out var celebrationFailure) ?? PetStickerLine(FindCompanion(petSlot)?.PetState);
            celebration = Joined(ReunionLine(FindCompanion(petSlot)?.PetState), celebration);
            PaintPetRoom(celebration, keepStatus: celebration == null);
            if (failure != null)
                ReportFailure(failure, "Your progress couldn't be saved. Please try again.");
            else if (celebrationFailure != null)
                Debug.LogException(celebrationFailure);
        }

        // A dog's welcome when the player comes back (its signature moment, PetReunion): the line and a happy bounce scale
        // with the time since the last hands-on care. Played once per return; any care ends it. Never guilt, always joy. A
        // fish's signature moment plays the same way: back after a while, it swims to the glass to say hello (awake only:
        // with the lights off it sleeps on).
        private string ReunionLine(PetState state)
        {
            if (state == null || household == null || household.IsResting(petSlot))
                return null;
            if (PetReunion.SwimsToGlass(state, household.PetCatalog) && !IsSleepy(state) && !IsPoorly(state))
            {
                var hello = (petSlot, state.Care.LastCareAt.UtcTicks);
                if (reunionPlayed == hello)
                    return null;
                reunionPlayed = hello;
                petStage.PlaySwimToGlass();
                return PetReunion.GlassLine(state.Name);
            }

            var scale = PetReunion.Of(state, household.PetCatalog);
            if (scale == ReunionScale.None || state.Care == null)
                return null;
            var key = (petSlot, state.Care.LastCareAt.UtcTicks);
            if (reunionPlayed == key)
                return null;
            reunionPlayed = key;
            petStage.PlayReunion(PetReunion.Bounces(scale), (float)PetReunion.BounceHeight(scale));
            var line = PetReunion.Line(scale, state.Name);
            // Away mode since the last care: a neighbour walked the dog.
            var neighbour = state.Care.AwayUntil > state.Care.AwayFrom && state.Care.AwayUntil > state.Care.LastCareAt;
            return neighbour ? line + $" The neighbour says {state.Name} was a very good dog on every walk." : line;
        }

        // The return already played for this pet (its slot and the last care it answered).
        private (int Slot, long LastCare) reunionPlayed = (-1, 0);

        private static string Joined(string first, string second) =>
            first == null ? second : second == null ? first : first + " " + second;

        private void CarePet(PetVerb verb)
        {
            NeedMeter.PopWindow = Time.unscaledTime + 1.5f;
            PetCareOutcome outcome;
            try
            {
                outcome = household.ApplyPetCare(petSlot, verb);
            }
            catch (Exception error)
            {
                // The pet's record may hold the care while the household index waits for the next write.
                PaintPetRoom(null, keepStatus: true);
                ReportFailure(error, "This care couldn't be saved. Please try again.");
                return;
            }

            ShowProgressNews();

            // A refused care plays nothing; a shy pet answers play with a quiet rest (PetVisuals).
            if (!RefusedCue(outcome.Cue))
            {
                petStage.PlayCue(verb);
                ShowCareProp(verb);
                FloatHearts();
                PetVoice(FindCompanion(petSlot)?.PetState?.Species ?? Species.Cat);
            }
            RememberPetMoment(verb, outcome.Cue);
            var state = FindCompanion(petSlot)?.PetState;
            if (state == null)
                return;

            // Everyday care that went well needs no words: the bowl, the toy, the hearts and the pet's own reaction say
            // it. The bubble speaks only for news (a want met, binkies, a dream, a full day, a new breed, growing up) and
            // to explain a care the pet turned down.
            var routine = outcome.Cue == PetCue.Content && CareCueText(state, verb, outcome.Cue) == null;
            var text = routine ? string.Empty : CueText(state, verb, outcome.Cue);
            // A rabbit's signature moment: floor time with a happy, well-cared rabbit ends in binkies (display only).
            if (verb == PetVerb.FloorTime && outcome.Cue == PetCue.Content)
            {
                var binkies = PetReunion.Binkies(state, household.PetCatalog);
                if (binkies > 0)
                {
                    var circuit = PetReunion.HopCircuit(state, household.PetCatalog);
                    petStage.PlayBinkies(binkies, circuit);
                    text = PetReunion.BinkyLine(state.Name, binkies, circuit) + " " + text;
                }
            }

            if (!RefusedCue(outcome.Cue))
            {
                var wanted = MeetWant(state.Name, verb);
                if (wanted != null)
                    text = wanted + " " + text;
            }
            // Settling down for a rest or a nap: a little dream from its memories.
            if (!RefusedCue(outcome.Cue) && (verb == PetVerb.Rest || verb == PetVerb.Nap))
            {
                var dream = DreamLine(FindCompanion(petSlot), true);
                if (dream != null)
                    text += " " + dream;
            }

            if (outcome.CompletedCareDay)
                text += $" That's a full day of care for {state.Name}.";
            foreach (var breed in AnnouncedBreeds(outcome))
                text += $" New breed to adopt: {BreedName(breed)}!";
            var grown = TakePetCelebrations(out _);
            PaintPetRoom((grown != null ? grown + " " + text : text).Trim());
        }

        private static string DaysOld(int days) => days == 1 ? "1 day" : $"{days} days";

        // Developer mode already opens every earned breed, so earning one there is not news.
        private IEnumerable<PetBreed> AnnouncedBreeds(PetCareOutcome outcome) =>
            household.UnlockEarnedBreeds ? Array.Empty<PetBreed>() : outcome.UnlockedBreeds;

        private void PreviewPetNextDay()
        {
            PetCareOutcome outcome;
            try
            {
                outcome = household.AdvancePetPreview(petSlot, TimeSpan.FromDays(1));
            }
            catch (Exception error)
            {
                PaintPetRoom(null, keepStatus: true);
                ReportFailure(error, "The next day couldn't be saved. Please try again.");
                return;
            }

            var state = FindCompanion(petSlot)?.PetState;
            var text = state == null ? null : $"A day later, {state.Name} is {DaysOld((int)state.Age.TotalDays)} old.";
            var sticker = state == null ? null : PetStickerLine(state);
            if (sticker != null)
                text += " " + sticker;
            foreach (var breed in AnnouncedBreeds(outcome))
                text += $" New breed to adopt: {BreedName(breed)}!";
            var grown = TakePetCelebrations(out _);
            var journey = NotePetJourney(FindCompanion(petSlot));
            PaintPetRoom(grown ?? (journey != null ? text + " " + journey : text));
        }

        // Plays this pet's pending celebrations once. Null when there is nothing to celebrate.
        private string TakePetCelebrations(out Exception failure)
        {
            failure = null;
            var state = FindCompanion(petSlot)?.PetState;
            if (state == null || !household.HasCelebrations(petSlot))
                return null;

            try
            {
                var lines = new List<string>();
                foreach (var milestone in household.TakeCelebrations(petSlot))
                {
                    var line = MilestoneLine(state, milestone);
                    if (line != null)
                        lines.Add(line);
                }

                if (lines.Count > 0)
                    return string.Join(" ", lines);
            }
            catch (Exception error)
            {
                // It stays pending and plays next time.
                failure = error;
            }

            return null;
        }

        private void PaintPetRoom(string message, bool keepStatus = false)
        {
            var companion = FindCompanion(petSlot);
            var state = companion?.PetState;
            if (state == null)
                return;

            shownSpecies = state.Species;
            ApplyHouseholdView();
            // Every pet room shows the household's pet room theme (Decor in a pet's room), unless one is being previewed.
            if (!decorPreview)
                ApplyPetRoomTheme();
            saveError.text = string.Empty;
            title.text = state.Name;
            age.text = DayLine(state.Age, PetLifeTitle(state));
            favorite.text = string.Empty;
            // The name and three hearts that fill as the bond grows; how it feels and what it wants show in the pet itself
            // (its walk, its thought bubble) rather than in words here.
            petTitle.text = state.Name;
            petBond.text = string.Empty;
            PaintBondHearts(petSlot, state.Bond);

            var species = household.PetCatalog.Get(state.Species);
            var shownMeters = new List<NeedMeter>();
            for (var i = 0; i < petMeters.Length; i++)
            {
                var shown = i < species.Meters.Count;
                petMeters[i].Shown = shown;
                petMeters[i].Root.gameObject.SetActive(shown);
                if (!shown)
                    continue;

                var meter = species.Meters[i].Meter;
                petMeters[i].Label.text = MeterName(meter);
                petMeters[i].Meter.SetIcon(NeedIcon(MeterName(meter)));
                petMeters[i].Meter.Tint(MeterColor(meter));
                petMeters[i].Set(state.Meter(meter));
                petMeters[i].Meter.SetFloor(PetFloor(state, meter));
                shownMeters.Add(petMeters[i].Meter);
            }

            PlaceMeters(shownMeters);

            foreach (var button in petVerbButtons)
                button.interactable = !household.IsResting(petSlot);

            petStage.Show(decorPreview && petWearDraft != null ? petWearDraft : ShownPet(state.Appearance), household.PetCatalog,
                state.Stage, IsSleepy(state) || IsPoorly(state), FurOf(petSlot));
            petStage.SetMess(state.Species == Species.Rabbit ? ScatteredHay(state) : Cloudiness(state));
            petStage.SetTrust((int)state.BondTier);
            petStage.SetMood(PetMoodOf(state));
            petStage.SetDrowsy(state.HasMeter(PetMeter.Energy) && state.Meter(PetMeter.Energy) < DrowsyEnergy);
            // A fussy pet (a need running low and not yet answered) frowns until it is seen to.
            petStage.SetGrumpy(state.Care?.Mood == BAIby.Simulation.CareMood.Fussy && !IsPoorly(state));
            // What the helpers did comes first; with nothing else to say, the return summary ends with the attention line.
            var helperLine = TakeHelperLine(petSlot, state.Name, true);
            if (helperLine != null)
                message = message == null ? HelperNoteFor(petSlot, DescribePetCondition(state)) : helperLine + " " + message;
            if (message != null)
                petStatus.text = message;
            else if (!keepStatus || string.IsNullOrEmpty(petStatus.text))
                petStatus.text = DescribePetCondition(state) ?? DreamLine(companion) ?? DescribePetNeeds(state);
            UpdateHelperMachines(state);
            PaintPetCare(companion);
            LayoutTopStack();
            LayoutPetSheet();
        }

        // One pastel tile per care verb the species has, in two rows above Next day.
        private void BuildPetVerbs(Species species)
        {
            if (petVerbsFor == species)
                return;

            petVerbButtons.Clear();
            petMealTiles.Clear();
            var kept = new HashSet<Transform> { petGrowthButton.transform, petRoutineButton.transform,
                petNextDay.transform, petDecorButton.transform, petArcadeButton.transform, petUpgradesButton.transform,
                petWishButton.transform };
            for (var i = petVerbArea.childCount - 1; i >= 0; i--)
            {
                var child = petVerbArea.GetChild(i);
                if (kept.Contains(child))
                    continue;
                tileTabs.Remove(child.GetComponent<Button>());
                child.gameObject.SetActive(false);
                child.SetParent(null, false);
                Destroy(child.gameObject);
            }

            var verbs = household.PetCatalog.Get(species).Verbs;
            for (var i = 0; i < verbs.Count && i < 6; i++)
            {
                var verb = verbs[i].Verb;
                // A fish's wipe of the glass is a little wipe gesture (with a one-tap Quick wipe); every other verb is a tap.
                Action act = verb == PetVerb.WipeGlass ? (Action)OpenGlassWipe : () => PetVerbTapped(verb);
                var button = CareTile("Pet care " + verb, petVerbArea, VerbTitle(verb, species), VerbIcon(verb),
                    TileTints[i % TileTints.Length], act);
                Tab(button, TabOf(verb));
                if (PetCareDays.KindOf(household.PetCatalog.Get(species), verb) == PetCareKind.Meal)
                    petMealTiles.Add(button);
                petVerbButtons.Add(button);
            }

            BuildPetCareTiles(species);
            petVerbsFor = species;
            SettleText(petVerbArea);
            LayoutPetSheet();
        }

        private static string VerbIcon(PetVerb verb)
        {
            switch (verb)
            {
                case PetVerb.Feed:
                case PetVerb.Bowl:
                case PetVerb.SprinkleFood:
                case PetVerb.Hay:
                    return "Bowl";
                case PetVerb.Pet:
                case PetVerb.FollowFinger:
                    return "Pet";
                case PetVerb.Wand:
                    return "Wand";
                case PetVerb.Brush:
                case PetVerb.Groom:
                    return "Brush";
                case PetVerb.Nap:
                case PetVerb.Rest:
                case PetVerb.FluffBedding:
                    return "Rest";
                case PetVerb.Fetch:
                case PetVerb.Wheel:
                    return "Play";
                case PetVerb.GentleHold:
                    return "Soothe";
                case PetVerb.WaterChange:
                    return "Bath";
                case PetVerb.WipeGlass:
                case PetVerb.Litter:
                    return "Wash";
                case PetVerb.Greens:
                    return "Growth";
                default:
                    return "Paw";
            }
        }

        private static Color MeterColor(PetMeter meter)
        {
            switch (meter)
            {
                case PetMeter.Fullness:
                    return FullnessRing;
                case PetMeter.Comfort:
                case PetMeter.Calm:
                case PetMeter.Bedding:
                    return ComfortRing;
                case PetMeter.Energy:
                case PetMeter.Exercise:
                // A rabbit's hay rack plays the Energy role.
                case PetMeter.Hay:
                    return EnergyRing;
                case PetMeter.Cleanliness:
                case PetMeter.Water:
                case PetMeter.Litter:
                    return CleanRing;
                default:
                    return HealthRing;
            }
        }

        // How cloudy a fish's water looks (0 to 1): it clouds as Water drops below 60 and a little more for each missed
        // wipe. Other species have no water.
        private static float Cloudiness(PetState state)
        {
            if (state == null || !state.HasMeter(PetMeter.Water))
                return 0;
            var low = Mathf.Clamp01((60f - (float)state.Meter(PetMeter.Water)) / 45f) * .65f;
            var messy = (state.Care?.Mess ?? 0) * .12f;
            return Mathf.Clamp01(Mathf.Min(.8f, low + messy));
        }

        // How much scattered hay shows in a rabbit's pen (0 to 1): a third more for each missed litter tidy.
        private static float ScatteredHay(PetState state) => Mathf.Clamp01((state?.Care?.Mess ?? 0) / 3f);

        // Low on Energy, or a hamster in its day nap (a cosy, normal sleep): the rest pose shows.
        private static bool IsSleepy(PetState state) =>
            (state.HasMeter(PetMeter.Energy) && state.Meter(PetMeter.Energy) < SleepyEnergy) || PetSimulation.IsNapping(state);

        private static string VerbTitle(PetVerb verb, Species species)
        {
            switch (verb)
            {
                case PetVerb.Rest when species == Species.Fish: return "Lights off";
                case PetVerb.FollowFinger: return "Follow finger";
                case PetVerb.Wand: return "Wand play";
                case PetVerb.Bowl: return "Dinner";
                case PetVerb.FluffBedding: return "Fluff bedding";
                case PetVerb.GentleHold: return "Gentle hold";
                case PetVerb.SprinkleFood: return "Sprinkle food";
                case PetVerb.WipeGlass: return "Wipe glass";
                case PetVerb.WaterChange: return "Water change";
                case PetVerb.FloorTime: return "Floor time";
                default: return verb.ToString();
            }
        }

        // The ring's label; Cleanliness reads "Clean", as on the baby's card.
        private static string MeterName(PetMeter meter) => meter == PetMeter.Cleanliness ? "Clean" : meter.ToString();

        private static string BondTierName(BondTier tier)
        {
            switch (tier)
            {
                case BondTier.BestFriends: return "Best friends";
                case BondTier.Trusting: return "Trusting";
                default: return "Acquainted";
            }
        }

        private static string PetStageTitle(Species species, PetStage stage)
        {
            if (species == Species.Cat)
                return stage == PetStage.Grown ? "Grown cat" : "Kitten";
            if (species == Species.Hamster)
                return stage == PetStage.Grown ? "Grown hamster" : "Hamster pup";
            if (species == Species.Dog)
                return stage == PetStage.Grown ? "Grown dog" : "Puppy";
            if (species == Species.Fish)
                return stage == PetStage.Grown ? "Grown fish" : "Little fish";
            if (species == Species.Rabbit)
                return stage == PetStage.Grown ? "Grown rabbit" : "Bunny";

            var name = SpeciesName(species).ToLowerInvariant();
            return stage == PetStage.Grown ? "Grown " + name : "Young " + name;
        }

        // Warm cue lines; the cat's signature moments (purring, slow blinks, kneading, bringing a toy) grow
        // with Bond.
        private static string CueText(PetState state, PetVerb verb, PetCue cue)
        {
            var name = state.Name;
            if (cue == PetCue.IgnoredFlakes)
                return $"{name} is full and ignores the extra flakes. They cloud the water a little.";
            if (CareCueText(state, verb, cue) is string care)
                return care;

            var tier = state.BondTier;
            switch (verb)
            {
                case PetVerb.Feed:
                    return $"{name} crunches happily and licks their whiskers.";
                case PetVerb.Pet:
                    return tier == BondTier.BestFriends ? $"{name} purrs and kneads the blanket beside you."
                        : tier == BondTier.Trusting ? $"{name} purrs and gives you a slow blink."
                        : $"{name} leans into your hand and starts to purr.";
                case PetVerb.Wand:
                    return tier == BondTier.BestFriends ? $"{name} pounces, then brings the toy back to you."
                        : $"{name} wiggles, pounces and bats the wand toy!";
                case PetVerb.Brush:
                    return $"{name}'s coat is soft and shiny after a gentle brush.";
                case PetVerb.Nap when state.Species == Species.Hamster:
                    return PetSimulation.IsNapping(state)
                        ? $"{name} is already snoozing in the nest. Peek quietly!"
                        : $"{name} curls into a little ball for a quick snooze and wakes up bright-eyed.";
                case PetVerb.Rest when state.Species == Species.Fish:
                    return state.Care != null && state.Care.LastReason == CareReason.BedtimeOnTime
                        ? $"Lights off. {name} drifts down among the plants and settles for the night, right on time."
                        : $"Lights off. {name} drifts down among the plants for a quiet rest.";
                case PetVerb.SprinkleFood:
                    return $"{name} zips up to the surface and gobbles the flakes.";
                case PetVerb.FollowFinger:
                    return tier == BondTier.BestFriends ? $"{name} follows your finger in a happy loop and gives the glass a little kiss."
                        : tier == BondTier.Trusting ? $"{name} swims to the glass and follows your finger up and down."
                        : $"{name} watches your finger, then swims over for a closer look.";
                case PetVerb.WipeGlass:
                    return $"Squeak, squeak! The glass is clean and {name} peeks out at you.";
                case PetVerb.WaterChange:
                    return $"Fresh, clear water! {name} swims a happy loop through it.";
                case PetVerb.Greens:
                    return $"{name} munches the greens, nose wiggling.";
                case PetVerb.Rest when state.Species == Species.Dog:
                    return state.Care != null && state.Care.LastReason == CareReason.BedtimeOnTime
                        ? $"{name} circles three times and settles in the basket for the night, right on time."
                        : $"{name} flops into the basket for a snooze and wakes up with a big stretch.";
                case PetVerb.Nap:
                case PetVerb.Rest:
                    return state.Care != null && state.Care.LastReason == CareReason.BedtimeOnTime
                        ? $"{name} curls up for the evening nap, right on time."
                        : $"{name} curls up for a nap and wakes up rested.";
                case PetVerb.Bowl:
                    return $"{name} stuffs the cheek pouches full of seeds.";
                case PetVerb.Wheel:
                    return tier == BondTier.BestFriends ? $"{name} runs on the wheel, then pops out to say hello."
                        : $"{name} hops on the wheel and runs, runs, runs!";
                case PetVerb.FluffBedding:
                    return $"{name} burrows into the fluffy bedding and rearranges the nest.";
                case PetVerb.GentleHold:
                    return tier == BondTier.BestFriends ? $"{name} climbs into your cupped hands and settles in for a cuddle."
                        : tier == BondTier.Trusting ? $"{name} sniffs your fingers and scrambles from hand to hand."
                        : $"{name} sniffs your hand curiously, whiskers twitching.";
                case PetVerb.Walk:
                    return tier == BondTier.BestFriends ? $"{name} trots right beside you, looking up every few steps."
                        : tier == BondTier.Trusting ? $"{name} sniffs everything and wags all the way round the block."
                        : $"{name} bounds along on the lead, tail held high.";
                case PetVerb.Fetch:
                    var trick = DogTricks.GamesToNext(state.Tricks);
                    return tier == BondTier.BestFriends ? $"{name} races after the ball, drops it at your feet and does a happy spin."
                        : trick > 0 && state.Tricks > 0 ? $"{name} races after the ball and brings it back! {trick} more " +
                          (trick == 1 ? "game" : "games") + " and a new trick clicks."
                        : $"{name} races after the ball and brings it back!";
                default:
                    return $"{name} enjoys your company.";
            }
        }

        private static string DescribePetNeeds(PetState state)
        {
            const double low = 45;
            var name = state.Name;
            if (state.Health < low)
                return $"{name} seems a little off and could use some gentle care.";
            if (state.Species == Species.Hamster)
            {
                if (PetSimulation.IsNapping(state))
                    return $"{name} is napping in the nest, as hamsters do by day. Tap any care to wake them gently.";
                if (IsSleepy(state))
                    return $"{name} is yawning. A little snooze would help.";
                if (state.Meter(PetMeter.Fullness) < low)
                    return $"{name} is sniffing around the food bowl.";
                if (state.Meter(PetMeter.Exercise) < low)
                    return $"{name} is scrabbling to run. Wheel time or a gentle hold will help.";
                if (state.Meter(PetMeter.Bedding) < low)
                    return $"{name}'s nest could use some fresh, fluffy bedding.";
                return state.IsGrown ? $"{name} is busy stashing seeds in a corner." : $"{name} is exploring the cage, nose twitching.";
            }
            if (state.Species == Species.Fish)
            {
                if (IsSleepy(state))
                    return $"{name} is drifting slowly by the plants. Lights off would help.";
                if (state.Meter(PetMeter.Fullness) < low)
                    return $"{name} is nosing at the surface, looking for flakes.";
                if (state.Meter(PetMeter.Water) < low)
                    return $"{name}'s water is getting cloudy. A water change will make it fresh.";
                if (state.Meter(PetMeter.Calm) < low)
                    return $"{name} is swimming in quick little circles. Glass time will help.";
                return state.IsGrown ? $"{name} is gliding slowly past the castle." : $"{name} is exploring the plants, fins fluttering.";
            }
            if (state.Species == Species.Rabbit)
            {
                if (PetSimulation.IsNapping(state))
                    return $"{name} is dozing in the hutch, as rabbits do through the middle of the day. Tap any care to wake them gently.";
                if (state.Meter(PetMeter.Hay) < low)
                    return $"{name} is nosing at the hay rack. It's nearly empty.";
                if (state.Meter(PetMeter.Fullness) < low)
                    return $"{name} is sniffing around for greens.";
                if (state.Meter(PetMeter.Comfort) < low)
                    return $"{name} is watching you from the hutch. Floor time together will help.";
                if (state.Meter(PetMeter.Litter) < low)
                    return $"{name}'s litter tray could use a tidy.";
                return state.IsGrown ? $"{name} is stretched out by the hay rack, nibbling." : $"{name} is hopping about, nose twitching.";
            }
            if (state.Species == Species.Dog)
            {
                if (IsSleepy(state))
                    return $"{name} is yawning by the basket. A rest would help.";
                if (state.Meter(PetMeter.Fullness) < low)
                    return $"{name} is nudging the food bowl with their nose.";
                if (state.Meter(PetMeter.Exercise) < low)
                    return $"{name} is restless, nose at the door. A walk will help.";
                if (state.Meter(PetMeter.Cleanliness) < low)
                    return $"{name}'s coat is a bit muddy and could use a brush.";
                return state.IsGrown ? $"{name} is snoozing by the door with one ear up." : $"{name} is chasing their tail round the room.";
            }
            if (IsSleepy(state))
                return $"{name} is curled up and sleepy. A nap would help.";
            if (state.HasMeter(PetMeter.Fullness) && state.Meter(PetMeter.Fullness) < low)
                return $"{name} is circling the food bowl.";
            if (state.HasMeter(PetMeter.Comfort) && state.Meter(PetMeter.Comfort) < low)
                return $"{name} would love some petting.";
            if (state.HasMeter(PetMeter.Cleanliness) && state.Meter(PetMeter.Cleanliness) < low)
                return $"{name}'s coat could use a brush.";
            return state.IsGrown ? $"{name} is lounging in a sunbeam." : $"{name} is exploring the room.";
        }

        // A short Home mood line for a pet. needsCare tints its dot.
        private static string PetMoodLine(PetState state, out bool needsCare)
        {
            const double low = 45;
            needsCare = true;
            if (CareMoodLine(state) is string care)
            {
                needsCare = state.Care.Condition != CareCondition.Well || state.Care.Mood != CareMood.Content;
                return care;
            }

            if (state.Health < low)
                return "Feeling a little off";
            if (state.Species == Species.Hamster)
            {
                needsCare = false;
                if (PetSimulation.IsNapping(state))
                    return "Napping · tap to wake";
                needsCare = true;
                if (IsSleepy(state))
                    return "Ready for a snooze";
                if (state.Meter(PetMeter.Fullness) < low)
                    return "A little peckish";
                if (state.Meter(PetMeter.Exercise) < low)
                    return "Wants a run on the wheel";
                if (state.Meter(PetMeter.Bedding) < low)
                    return "Could use fresh bedding";
                needsCare = false;
                return state.IsGrown ? "Stashing seeds" : "Happy and curious";
            }

            if (state.Species == Species.Fish)
            {
                if (IsSleepy(state))
                    return "Ready for lights off";
                if (state.Meter(PetMeter.Fullness) < low)
                    return "A little peckish";
                if (state.Meter(PetMeter.Water) < low)
                    return "Water getting cloudy";
                if (state.Meter(PetMeter.Calm) < low)
                    return "Would love glass time";
                needsCare = false;
                return state.IsGrown ? "Gliding round the tank" : "Bubbly and curious";
            }

            if (state.Species == Species.Rabbit)
            {
                needsCare = false;
                if (PetSimulation.IsNapping(state))
                    return "Dozing · tap to wake";
                needsCare = true;
                if (state.Meter(PetMeter.Hay) < low)
                    return "Hay rack nearly empty";
                if (state.Meter(PetMeter.Fullness) < low)
                    return "Hoping for greens";
                if (state.Meter(PetMeter.Comfort) < low)
                    return "Would love floor time";
                if (state.Meter(PetMeter.Litter) < low)
                    return "Tray could use a tidy";
                needsCare = false;
                return state.IsGrown ? "Nibbling hay" : "Hoppy and curious";
            }

            if (state.Species == Species.Dog)
            {
                if (IsSleepy(state))
                    return "Ready for a rest";
                if (state.Meter(PetMeter.Fullness) < low)
                    return "A little peckish";
                if (state.Meter(PetMeter.Exercise) < low)
                    return "Nose at the door";
                if (state.Meter(PetMeter.Cleanliness) < low)
                    return "Could use a brush";
                needsCare = false;
                return state.IsGrown ? "Snoozing by the door" : "Happy and waggy";
            }

            if (IsSleepy(state))
                return "Ready for a catnap";
            if (state.HasMeter(PetMeter.Fullness) && state.Meter(PetMeter.Fullness) < low)
                return "A little peckish";
            if (state.HasMeter(PetMeter.Comfort) && state.Meter(PetMeter.Comfort) < low)
                return "Would love some petting";
            if (state.HasMeter(PetMeter.Cleanliness) && state.Meter(PetMeter.Cleanliness) < low)
                return "Could use a brush";

            needsCare = false;
            return state.IsGrown ? "Napping in a sunbeam" : "Happy and curious";
        }

        // A header meter whose label follows the species.
        private sealed class NeedMeterSlot
        {
            public NeedMeterSlot(NeedMeter meter)
            {
                Meter = meter;
                Label = meter.Root.Find("Label").GetComponent<Text>();
            }

            public NeedMeter Meter { get; }
            public RectTransform Root => Meter.Root;
            public Text Label { get; }
            public bool Shown { get; set; }

            public void Set(double value) => Meter.Set(value);
        }

        private sealed partial class JournalPanel
        {
            // A pet's journal: warm phrasing only, the pet counterpart of the baby's.
            public void ShowPet(PetState pet, bool resting)
            {
                Feedback.text = string.Empty;
                SetHeight(PetHeight);
                pages.SetActive(false);
                petLines.SetActive(true);
                heading.text = $"{pet.Name}'s journal";
                state.text = resting
                    ? $"{pet.Name} is resting. They're safe, and their needs don't drop while they rest."
                    : $"{pet.Name} is awake in their room.";
                var days = (int)pet.Age.TotalDays;
                var stage = PetStageTitle(pet.Species, pet.Stage);
                age.text = days == 1 ? $"1 day old · {stage}" : $"{days} days old · {stage}";
                sitting.text = "All grown up · " + (pet.IsGrown ? "Yes" : "Not yet");
                crawling.text = pet.Breed == PetBreed.StreetCat && StreetCats.Name(pet.Appearance.Coat) != null
                    ? "Breed · street cat, like " + StreetCats.Name(pet.Appearance.Coat)
                    : "Breed · " + BreedName(pet.Breed) + ", " + pet.Appearance.Coat.ToString().ToLowerInvariant() + " coat";
                walking.text = "Bond · " + BondTierName(pet.BondTier);
                favoriteToy.text = "Temperament · " + Temperament(pet);
                stories.text = pet.Species == Species.Fish
                    ? pet.Appearance.Accessory == PetAccessory.TankCastle ? "Swims round a little castle" : "A tank of plants and pebbles"
                    : pet.Appearance.Accessory == PetAccessory.None ? "No collar"
                    : "Wears a " + OutfitName(pet.Appearance.AccessoryAccent).ToLowerInvariant() + " " +
                      WearName(pet.Appearance.Accessory).ToLowerInvariant();
                blocks.text = string.Empty;
                connection.text = $"Bond · {Mathf.RoundToInt((float)pet.Bond)} / 100";
            }

            private static string Temperament(PetState pet)
            {
                var lively = pet.Liveliness >= 15 ? "lively" : pet.Liveliness <= -15 ? "mellow" : "easygoing";
                var bold = pet.Boldness >= 15 ? "bold" : pet.Boldness <= -15 ? "a little shy" : "curious";
                return lively + " and " + bold;
            }
        }
    }
}
