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
    // Adoption: "Who's joining your home?" (a baby or a pet), then for a pet the species, a breed picker
    // with a live preview in the room, and a name. Unshipped species are dimmed "Arriving soon" tiles with
    // no lock or price. Locked breeds can be previewed; they say how they are earned, or that they are
    // premium, and only adoptable breeds can be chosen.
    public sealed partial class NurseryPreview
    {
        // Species in the order they arrive (docs/pet-mode.md decision 5). Only shipped species can be chosen: the cat (P1) and
        // the hamster (P2), the dog (P3), the fish (P4) and the rabbit (P5): every species is here now.
        private static readonly Species[] SpeciesOrder = { Species.Cat, Species.Hamster, Species.Dog, Species.Fish, Species.Rabbit };
        private static readonly Species[] ShippedSpecies = { Species.Cat, Species.Hamster, Species.Dog, Species.Fish, Species.Rabbit };

        private PetVisuals petStage;
        private ChoicePanel choice;
        private PetAdoptionPanel petAdoption;
        private Species draftSpecies = Species.Cat;
        private PetBreed draftBreed = PetBreed.DomesticShorthair;
        private PetCoat draftCoat = PetCoat.Ginger;
        // What the new pet wears: a collar in an outfit accent by default, so it can match a baby's outfit. The bandana,
        // the bow and three more colours come with "Cat bandanas & bows"; locked ones carry "Special" and preview only.
        private PetAccessory draftWear = PetAccessory.Collar;
        private Outfit draftAccent = Outfit.Sage;

        private void BuildAdoptionPanels()
        {
            choice = new ChoicePanel(Tray("Adopt Choice Panel", false, 378), ShowHome, StartBabyAdoption, StartPetAdoption);
            petAdoption = new PetAdoptionPanel(Tray("Pet Adoption Panel", false, 378), PetAdoptionBack, ChooseSpecies,
                ChooseBreed, ChooseCoat, () => ShowPetAdoptionPage(2), CycleAdoptionWear, AdoptPet);
            BuildRescuePanel();
            BuildStoryPanels();
        }

        // "+ Adopt" and the first launch: choose a baby or a pet.
        private void StartAdoption()
        {
            if (household == null || (!household.CanAdopt && !household.CanAdoptPet))
                return;

            view = HouseholdView.Choose;
            nursery.ResetPresentation();
            Paint(Reaction.None);
            choice.Show(household.Companions.Count > 0, household.CanAdopt, household.CanAdoptPet);
            (household.CanAdopt ? choice.Baby : choice.Pet).Select();
        }

        private void StartPetAdoption()
        {
            if (household == null)
                return;
            if (!household.CanAdoptPet)
            {
                choice.Feedback.text = "There's no free room for a pet right now.";
                return;
            }

            draftSpecies = Species.Cat;
            draftBreed = PetBreed.DomesticShorthair;
            draftCoat = household.PetCatalog.Get(draftBreed).DefaultCoat;
            draftWear = PetAccessory.Collar;
            draftAccent = Outfit.Sage;
            petAdoption.NameField.text = string.Empty;
            view = HouseholdView.PetAdoption;
            petStage.PlayArrival();
            ShowPetAdoptionPage(0);
        }

        private void PetAdoptionBack()
        {
            if (petAdoption.Page > 0)
                ShowPetAdoptionPage(petAdoption.Page - 1);
            else
                StartAdoption();
        }

        private void ChooseSpecies(Species species)
        {
            if (Array.IndexOf(ShippedSpecies, species) < 0)
                return;

            if (species != draftSpecies)
            {
                draftSpecies = species;
                draftBreed = FirstBreed(species);
                draftCoat = household.PetCatalog.Get(draftBreed).DefaultCoat;
            }

            // A household's first cat or dog starts with the Pet Wish welcome (docs/gacha.md); otherwise Little Paws Rescue
            // first, whose "choose a breed yourself" opens the breed picker.
            if ((species == Species.Cat || species == Species.Dog) && !household.Wish.WelcomeDone)
            {
                ShowWish(fromAdoption: true);
                return;
            }

            ShowRescue(species);
        }

        private void ChooseBreed(PetBreed breed)
        {
            draftBreed = breed;
            draftCoat = household.PetCatalog.Get(breed).DefaultCoat;
            shownSpecies = PetIds.SpeciesOf(breed);
            petStage.PlayArrival();
            RefreshPetAdoption();
        }

        private void ChooseCoat(PetCoat coat)
        {
            draftCoat = coat;
            RefreshPetAdoption();
        }

        private void CycleAdoptionWear(bool colour)
        {
            if (household.IsWishOnly(draftBreed))
            {
                petAdoption.Feedback.text = "Pets from Pet Wish come home in their basic look. New coats come from finding them again.";
                return;
            }

            var next = colour ? NextAccent(DraftLook()) : NextWear(DraftLook(), household.PetCatalog);
            draftWear = next.Accessory;
            draftAccent = next.AccessoryAccent;
            RefreshPetAdoption();
        }

        private void ShowPetAdoptionPage(int page)
        {
            if (page == 2 && !household.CanAdoptBreed(draftBreed))
                page = 1;

            petAdoption.ShowPage(page);
            ApplyHouseholdView();
            if (page == 0)
                ShowSpeciesPortraits();
            title.text = "A new arrival";
            age.text = string.Empty;
            favorite.text = string.Empty;
            RefreshPetAdoption();
            petAdoption.FocusPage();
        }

        // Updates the picker and the live preview from the draft look.
        private void RefreshPetAdoption()
        {
            if (household == null || view != HouseholdView.PetAdoption)
                return;

            var catalog = household.PetCatalog;
            // A dog breed whose art is not ready (the Dachshund) is listed as arriving soon; other species list what ships.
            var breeds = new List<BreedDefinition>();
            foreach (var breed in catalog.BreedsOf(draftSpecies))
            {
                if (breed.AvailableNow || draftSpecies == Species.Dog)
                    breeds.Add(breed);
            }

            var statuses = new List<string>();
            var unlocked = new List<bool>();
            foreach (var breed in breeds)
            {
                var isUnlocked = household.IsBreedUnlocked(breed.Breed);
                unlocked.Add(isUnlocked);
                statuses.Add(BreedStatus(breed, isUnlocked));
            }

            petAdoption.ShowSpecies(draftSpecies);
            petAdoption.ShowBreeds(draftSpecies, breeds, statuses, unlocked, draftBreed);
            // A Wish pet offers only the coats the household has unlocked (its basic coat at first).
            var coats = household.CoatsFor(draftBreed);
            if (coats.Count == 0)
                coats = new[] { catalog.Get(draftBreed).DefaultCoat };
            if (IndexOfCoat(coats, draftCoat) < 0)
                draftCoat = coats[0];
            petAdoption.ShowCoats(coats, draftCoat);
            // Every card shows the pet itself: each breed in its first coat (the chosen breed in the chosen coat), and
            // each coat on the chosen breed.
            petAdoption.ShowPictures(
                breed => PickerPortrait(breed, breed == draftBreed ? draftCoat : catalog.Get(breed).DefaultCoat),
                coat => PickerPortrait(draftBreed, coat));
            var adoptable = household.CanAdoptBreed(draftBreed);
            petAdoption.ShowBreedDetail(DescribeBreed(catalog.Get(draftBreed), adoptable), adoptable);
            var look = DraftLook();
            var wearLocked = look.Accessory != PetAccessory.None &&
                !Owned.IsCosmeticUnlocked(CosmeticCatalog.PetWearId(look.Species, look.Accessory));
            var colourLocked = !CosmeticCatalog.IsPetAccentUnlocked(Owned, look.AccessoryAccent);
            petAdoption.ShowName(SpeciesName(draftSpecies),
                WearName(look.Accessory) + (wearLocked ? " · Special" : string.Empty), WearPortrait(look, PetStage.Young),
                OutfitName(look.AccessoryAccent) + (colourLocked ? " · Special" : string.Empty), AccentColor(look.AccessoryAccent));
            var locked = CosmeticCatalog.LockedPack(look, Owned);
            if (locked != null)
                petAdoption.Feedback.text = CosmeticCatalog.LockedLine(locked);
            else if (petAdoption.Feedback.text.StartsWith("Part of the", StringComparison.Ordinal))
                petAdoption.Feedback.text = string.Empty;
            var shown = DraftLook();
            // A breed still arriving has no art: the preview keeps the species' free breed in its colours.
            if (!catalog.Get(draftBreed).AvailableNow)
                shown = PetAppearance.Default(catalog, FirstBreed(draftSpecies));
            petStage.ResetState();
            petStage.Show(shown, catalog, PetStage.Young, false);
        }

        private PetAppearance DraftLook()
        {
            // A Wish pet comes home with nothing to wear (docs/gacha.md).
            var wear = !household.IsWishOnly(draftBreed) && household.PetCatalog.Get(PetIds.SpeciesOf(draftBreed)).Offers(draftWear)
                ? draftWear : PetAccessory.None;
            return new PetAppearance(draftBreed, draftCoat, null, wear, draftAccent);
        }

        private PetBreed FirstBreed(Species species)
        {
            foreach (var breed in household.PetCatalog.BreedsOf(species))
            {
                if (breed.Unlock == BreedUnlock.Free)
                    return breed.Breed;
            }

            return household.PetCatalog.BreedsOf(species)[0].Breed;
        }

        private void AdoptPet()
        {
            var name = petAdoption.NameField.text;
            if (string.IsNullOrWhiteSpace(name))
            {
                petAdoption.Feedback.text = $"Give your {SpeciesName(draftSpecies).ToLowerInvariant()} a name to welcome them home.";
                return;
            }

            if (!PetState.IsSavableName(name))
            {
                petAdoption.Feedback.text = "That name has a character that can't be saved. Please try another.";
                return;
            }

            if (!household.CanAdoptBreed(draftBreed))
            {
                ShowPetAdoptionPage(1);
                return;
            }

            var locked = CosmeticCatalog.LockedPack(DraftLook(), Owned);
            if (locked != null)
            {
                // A special item was only previewed: choose another to welcome the pet home.
                petAdoption.Feedback.text = CosmeticCatalog.LockedLine(locked) + " Choose another to welcome them home.";
                return;
            }

            // Everything checks out: get the home ready, then bring the pet home (BringPetHome).
            ShowHomeReady();
        }

        // Adopts the draft pet and opens its room; null when it could not be saved.
        private HouseholdCompanion AdoptPetNow()
        {
            var name = petAdoption.NameField.text;
            var before = household.Companions.Count;
            var paidPerfect = false;
            try
            {
                var companion = household.AdoptPet(name, DraftLook());
                if (rescuedPersonality.HasValue && rescuedPersonality.Value.Breed == draftBreed)
                {
                    try
                    {
                        household.SetPersonality(companion.Slot, rescuedPersonality.Value.Personality);
                    }
                    catch (Exception error)
                    {
                        Debug.LogWarning("The rescue personality couldn't be saved: " + error.Message);
                    }

                    paidPerfect = rescuedPerfect;
                    if (paidPerfect)
                        household.NoteRescueMeet(true);
                }

                rescuedPersonality = null;
                rescuedPerfect = false;
                petStage.PlayArrival();
                ShowPetRoom(companion, $"Welcome home, {companion.Name}! Have a look around your new room.");
                if (paidPerfect)
                    ShowProgressNews();
                return companion;
            }
            catch (Exception error)
            {
                // The record is written before the manifest, so an adopted pet opens even when the manifest
                // write fails; the next launch lists it again.
                if (household.Companions.Count > before && view == HouseholdView.PetAdoption && household.Active?.PetSession != null)
                    ShowPetRoom(household.Active);
                ReportFailure(error, "Your new pet couldn't be saved. Please try again.");
                return null;
            }
        }

        // Shows the adoption, pet room and pet stage pieces for the current view. The pet stands in the room
        // while its room, the picker or Home (with a pet active) is shown; the baby stands there otherwise.
        private void ApplyPetViews()
        {
            choice.Root.SetActive(view == HouseholdView.Choose);
            petAdoption.Root.SetActive(view == HouseholdView.PetAdoption);
            rescue.Root.SetActive(view == HouseholdView.Rescue);
            wishPanel?.Root.SetActive(view == HouseholdView.Wish);
            homeReady.Root.SetActive(view == HouseholdView.HomeReady);
            certificate.Root.SetActive(view == HouseholdView.Certificate);
            petCare.SetActive(view == HouseholdView.PetRoom && petPanel == PetPanel.Care);
            glass?.Root.SetActive(view == HouseholdView.PetRoom && petPanel == PetPanel.Glass);
            ApplyMiniGame();
            ApplyLifeEvent();
            ApplyPetPanels();
            foreach (var meter in petMeters)
                meter.Root.gameObject.SetActive(view == HouseholdView.PetRoom && meter.Shown);

            var active = household?.Active;
            // The certificate always shows the pet it is for: the draft while it is signed, then the adopted pet (never the
            // household's active pet, which may be another one).
            var petInRoom = view == HouseholdView.PetRoom || view == HouseholdView.PetAdoption || view == HouseholdView.Rescue ||
                view == HouseholdView.HomeReady || view == HouseholdView.Certificate || view == HouseholdView.Wish;
            var petBehindHome = view != HouseholdView.Nursery && view != HouseholdView.Adoption && view != HouseholdView.Choose &&
                active?.PetState != null;
            if (petInRoom || petBehindHome)
            {
                nursery.Present(false, false, Reaction.None);
                nursery.SetCondition(CareMood.Content, 0);
            }

            nursery.SetBabyShown(!petInRoom && !petBehindHome);
            petStage.SetShown(petInRoom || petBehindHome);
            if (petBehindHome && !petInRoom)
                petStage.Show(ShownPet(active.PetState.Appearance), household.PetCatalog, active.PetState.Stage, IsSleepy(active.PetState),
                    FurOf(active.Slot));
            if (view == HouseholdView.Certificate)
            {
                petStage.ResetState();
                if (certificateDraft)
                    petStage.Show(DraftLook(), household.PetCatalog, PetStage.Young, false);
                else if (FindCompanion(petSlot)?.PetState is PetState certified)
                    petStage.Show(ShownPet(certified.Appearance), household.PetCatalog, certified.Stage, false, FurOf(petSlot));
            }
            // Portraits stay while Home, the pet picker or a pet's journal (its photos) is on screen.
            if (view != HouseholdView.Home && view != HouseholdView.Journal && view != HouseholdView.PetAdoption && view != HouseholdView.Wish &&
                !(view == HouseholdView.PetRoom && petPanel == PetPanel.Journal))
                petStage.ReleasePortraits();
            if (petInRoom)
            {
                satiety.Root.gameObject.SetActive(false);
                comfort.Root.gameObject.SetActive(false);
                energy.Root.gameObject.SetActive(false);
                health.Root.gameObject.SetActive(false);
                cleanliness.Root.gameObject.SetActive(false);
            }

            if (view == HouseholdView.PetRoom)
            {
                UpdateHouseholdChips(petPanel == PetPanel.Care);
                LayoutTopStack();
            }
        }

        private Sprite PetPortrait(PetState state) =>
            state == null || household == null ? null : petStage.PortraitFor(ShownPet(state.Appearance), household.PetCatalog, state.Stage);

        private static int IndexOfCoat(IReadOnlyList<PetCoat> coats, PetCoat coat)
        {
            for (var i = 0; i < coats.Count; i++)
                if (coats[i] == coat)
                    return i;
            return -1;
        }

        private string BreedStatus(BreedDefinition breed, bool unlocked)
        {
            if (!breed.AvailableNow)
                return "Soon";
            if (household.IsWishOnly(breed.Breed))
                return unlocked ? "Owned" : "Wish";
            switch (breed.Unlock)
            {
                case BreedUnlock.Free: return "Free";
                case BreedUnlock.Earned: return unlocked ? "Earned" : "Locked";
                default: return unlocked ? "Owned" : "Premium";
            }
        }

        private string DescribeBreed(BreedDefinition breed, bool adoptable)
        {
            var name = BreedName(breed.Breed);
            if (!breed.AvailableNow)
                return $"{name} · Arriving soon. Its long, low body needs new art, so it's still on its way.";
            if (household.IsWishOnly(breed.Breed) && PetWish.TierOf(breed.Breed) is WishTier tier)
                return adoptable
                    ? $"{name} · {TierName(tier)}, from Pet Wish. New coats come from finding it again."
                    : $"{name} · {TierName(tier)}. Find it with Pet Wish, in a room's Play tab.";
            switch (breed.Unlock)
            {
                case BreedUnlock.Free:
                    return $"{name} · Always free. Every breed is cared for the same way.";
                case BreedUnlock.Earned:
                    if (adoptable)
                        return $"{name} · Earned. Ready to welcome home.";
                    return $"{name} · Locked. {GoalText(breed)}";
                default:
                    return adoptable
                        ? $"{name} · A premium breed you own."
                        : $"{name} · Premium. Preview it here; it isn't sold in this build.";
            }
        }

        private string GoalText(BreedDefinition breed)
        {
            var progress = household.ProgressFor(breed.Species);
            var kind = SpeciesName(breed.Species).ToLowerInvariant();
            switch (breed.Goal)
            {
                case EarnedGoal.FirstFullCareDay:
                    return breed.Species == Species.Hamster
                        ? $"Earn it with a full care day for a {kind}: dinner, and wheel time or a gentle hold."
                        : breed.Species == Species.Dog
                            ? $"Earn it with a full care day for a {kind}: 2 meals, a walk or fetch, and an evening rest."
                        : breed.Species == Species.Fish
                            ? $"Earn it with a full care day for a {kind}: a sprinkle of food, glass time and lights off."
                        : breed.Species == Species.Rabbit
                            ? $"Earn it with a full care day for a {kind}: greens and hay, and floor time or a groom."
                            : $"Earn it with a full care day for a {kind}: 2 meals, petting or play, and a nap.";
                case EarnedGoal.Bond40:
                    return $"Earn it by reaching Bond {PetUnlocks.BondGoal:0} with any {kind} (best so far {progress.HighestBond:0}).";
                case EarnedGoal.RaisedToGrown:
                    return $"Earn it by raising a {kind} until they're grown.";
                case EarnedGoal.SevenOnTimeCareDays:
                    return $"Earn it with a care rhythm of {PetUnlocks.OnTimeCareDaysGoal} days for your {kind}s " +
                        $"(best so far {progress.OnTimeCareDays}).";
                default:
                    return "Earn it through care.";
            }
        }

        private static string SpeciesName(Species species)
        {
            switch (species)
            {
                case Species.Cat: return "Cat";
                case Species.Dog: return "Dog";
                case Species.Fish: return "Fish";
                case Species.Rabbit: return "Rabbit";
                case Species.Hamster: return "Hamster";
                default: return "Pet";
            }
        }

        // "DomesticShorthair" reads as "Domestic shorthair".
        // A coat's name; a street cat's coat is the cat itself (Oyen, Susu, ...).
        private static string CoatName(PetBreed breed, PetCoat coat) =>
            breed == PetBreed.StreetCat && StreetCats.Name(coat) != null ? StreetCats.Name(coat) : PremiumCatalog.Words(coat.ToString());

        private static string BreedName(PetBreed breed)
        {
            var raw = breed.ToString();
            var builder = new System.Text.StringBuilder(raw.Length + 4);
            for (var i = 0; i < raw.Length; i++)
            {
                var character = raw[i];
                if (i > 0 && char.IsUpper(character))
                {
                    builder.Append(' ');
                    builder.Append(char.ToLowerInvariant(character));
                }
                else
                {
                    builder.Append(character);
                }
            }

            return builder.ToString();
        }

        // The paw line icon, filling the given square.
        // A portrait of a look as it is (what it wears included) for a wear or coat button; null when it can't be drawn.
        private Sprite WearPortrait(PetAppearance look, PetStage stage)
        {
            try
            {
                return look == null ? null : petStage.PortraitFor(look, household.PetCatalog, stage);
            }
            catch (Exception error)
            {
                Debug.LogWarning("No wear portrait: " + error.Message);
                return null;
            }
        }

        private static Color AccentColor(Outfit outfit) => ToColor(AppearancePalette.OutfitAccent(outfit, SageAccent));

        // A young portrait of a breed in a coat for the picker's cards; null when it can't be drawn.
        private Sprite PickerPortrait(PetBreed breed, PetCoat coat)
        {
            try
            {
                return petStage.PortraitFor(new PetAppearance(breed, coat, null, PetAccessory.None, Outfit.Sage), household.PetCatalog,
                    PetStage.Young);
            }
            catch (Exception error)
            {
                Debug.LogWarning($"No portrait for {breed} {coat}: {error.Message}");
                return null;
            }
        }

        // Each species' first breed in its first coat, young, on the species tiles.
        private void ShowSpeciesPortraits()
        {
            foreach (var species in ShippedSpecies)
            {
                try
                {
                    var breed = FirstBreed(species);
                    var look = PetAppearance.Default(household.PetCatalog, breed);
                    petAdoption.SetSpeciesPortrait(species, petStage.PortraitFor(look, household.PetCatalog, PetStage.Young));
                }
                catch (Exception error)
                {
                    Debug.LogWarning($"No portrait for {species}: {error.Message}");
                }
            }
        }

        private static void PawGlyph(RectTransform area, string name, Color color)
        {
            var paw = Surface(Box(name, area, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero), color);
            paw.sprite = Icon("Paw");
            paw.preserveAspect = true;
            paw.enabled = paw.sprite != null;
        }

        // "Who's joining your home?" as two big pastel cards.
        private sealed class ChoicePanel
        {
            private readonly Button back;
            private readonly Text babyDetail;
            private readonly Text petDetail;

            public GameObject Root { get; }
            public Button Baby { get; }
            public Button Pet { get; }
            public Text Feedback { get; }

            public ChoicePanel(RectTransform content, Action backToHome, Action baby, Action pet)
            {
                Root = content.parent.gameObject;
                var heading = Label("Choice Heading", content, "Who's joining your home?", 38, Ink, TextAnchor.MiddleLeft,
                    Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                FitText(heading, 26, 38);
                PlaceFromTop(heading.rectTransform, 0, 0.72f, 4, 70);
                back = ActionButton("Choice back to home", content, 0.74f, 1, 0, 0, backToHome, Mist, Ink);
                back.GetComponentInChildren<Text>().text = "Home";
                PlaceFromTop((RectTransform)back.transform, 0.74f, 1, 4, 70, 3, 3);

                Baby = Card("Adopt a baby", "A baby", "Raise a little one", content, 0, 0.5f, baby, FernSoft,
                    out babyDetail, out var babyIcon);
                var portrait = Surface(babyIcon, Color.white);
                portrait.sprite = Resources.Load<Sprite>("BAIby/Baby/Newborn");
                portrait.preserveAspect = true;
                portrait.enabled = portrait.sprite != null;
                Pet = Card("Adopt a pet", "A pet", "Kittens, puppies, bunnies and more", content, 0.5f, 1, pet, Peach,
                    out petDetail, out var petIcon);
                var paw = Box("Adopt a pet paw area", petIcon, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(-30, -30), new Vector2(30, 30));
                PawGlyph(paw, "Adopt a pet paw", Ink);

                Feedback = Label("Choice Feedback", content, "", 22, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero);
                FitText(Feedback, 15, 22);
                PlaceFromTop(Feedback.rectTransform, 0, 1, 326, 376);
                Root.SetActive(false);
            }

            public void Show(bool canGoHome, bool canAdoptBaby, bool canAdoptPet)
            {
                Feedback.text = string.Empty;
                back.gameObject.SetActive(canGoHome);
                Baby.interactable = canAdoptBaby;
                Pet.interactable = canAdoptPet;
                babyDetail.text = canAdoptBaby ? "Raise a little one" : "No free nursery";
                petDetail.text = canAdoptPet ? "Kittens, puppies, bunnies and more" : "No free pet room";
            }

            private static Button Card(string name, string title, string detail, RectTransform content, float left, float right,
                Action action, Color tint, out Text detailText, out RectTransform icon)
            {
                var card = ActionButton(name, content, left, right, 0, 0, action, tint, Ink);
                PlaceFromTop((RectTransform)card.transform, left, right, 82, 320, left == 0 ? 0 : 9, left == 0 ? 9 : 0);
                SoftShapes.Radius(card.image, Px(26));
                var label = card.GetComponentInChildren<Text>();
                label.text = title;
                label.fontSize = 37;
                SetRole(label, TextRole.Heading);
                PlaceFromTop(label.rectTransform, 0, 1, 150, 194);
                detailText = Label(name + " Detail", card.transform, detail, 22, Muted, TextAnchor.MiddleCenter,
                    Vector2.zero, Vector2.one, Vector2.zero);
                FitText(detailText, 15, 22);
                PlaceFromTop(detailText.rectTransform, 0, 1, 196, 230, 12, 12);
                icon = Box(name + " Icon", card.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1),
                    new Vector2(-60, -140), new Vector2(60, -20));
                SoftShapes.Disc(Surface(Box(name + " Icon Ground", card.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1),
                    new Vector2(-60, -140), new Vector2(60, -20)), new Color(1, 1, 1, 0.8f)));
                icon.SetAsLastSibling();
                return card;
            }
        }

        private sealed class PetAdoptionPanel
        {
            private const int BreedColumns = 5;

            private readonly RectTransform speciesGroup;
            private readonly RectTransform breedGroup;
            private readonly RectTransform nameGroup;
            private readonly RectTransform breedGrid;
            private readonly RectTransform coatRow;
            private readonly Text heading;
            private readonly Text breedDetail;
            private readonly Button back;
            private readonly Button next;
            private readonly Button adopt;
            private readonly PictureCaption wearPicture;
            private readonly PictureCaption colourPicture;
            private readonly Text nameHeading;
            private readonly Text namePlaceholder;
            private readonly Action<PetBreed> chooseBreed;
            private readonly Action<PetCoat> chooseCoat;
            private readonly Dictionary<Species, Button> speciesTiles = new Dictionary<Species, Button>();
            private readonly Dictionary<Species, (Image Portrait, GameObject Paw)> speciesFaces =
                new Dictionary<Species, (Image Portrait, GameObject Paw)>();
            private readonly List<PickerTile> breedTiles = new List<PickerTile>();
            private readonly List<PickerTile> coatTiles = new List<PickerTile>();
            private Species? builtSpecies;
            private PetBreed? builtCoatsFor;
            // The sheet's height before the breed cards add to it, and the heights of a row of breed cards and of the
            // coat row: every choice is a picture of the pet, with its name small underneath.
            private readonly RectTransform sheetRoot;
            private readonly float baseSheetTop;
            private const float BreedRow = 104;
            private const float CoatRowHeight = 88;
            private float breedExtra;

            public GameObject Root { get; }
            public InputField NameField { get; }
            public Text Feedback { get; }
            public int Page { get; private set; }

            public PetAdoptionPanel(RectTransform content, Action back, Action<Species> chooseSpecies, Action<PetBreed> chooseBreed,
                Action<PetCoat> chooseCoat, Action next, Action<bool> cycleWear, Action adopt)
            {
                this.chooseBreed = chooseBreed;
                this.chooseCoat = chooseCoat;
                Root = content.parent.gameObject;
                sheetRoot = (RectTransform)content.parent;
                baseSheetTop = sheetRoot.offsetMax.y;
                heading = Label("Pet Adoption Heading", content, "", 38, Ink, TextAnchor.MiddleLeft,
                    Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                FitText(heading, 26, 38);
                PlaceFromTop(heading.rectTransform, 0, 0.72f, 0, 62);
                this.back = ActionButton("Pet adoption back", content, 0.74f, 1, 0, 0, back, Mist, Ink);
                this.back.GetComponentInChildren<Text>().text = "Back";
                PlaceFromTop((RectTransform)this.back.transform, 0.74f, 1, 0, 62, 3, 3);

                // Rounded species tiles: every species is here (peach). A species listed but not shipped would be dimmed
                // with "Arriving soon".
                speciesGroup = Group("Pet species page", content);
                for (var i = 0; i < SpeciesOrder.Length; i++)
                {
                    var species = SpeciesOrder[i];
                    var shipped = Array.IndexOf(ShippedSpecies, species) >= 0;
                    var left = i / (float)SpeciesOrder.Length;
                    var right = (i + 1) / (float)SpeciesOrder.Length;
                    var tile = ActionButton("Species " + SpeciesName(species), speciesGroup, left, right, 0, 0,
                        () => chooseSpecies(species), shipped ? Peach : Mist, shipped ? Ink : Muted);
                    PlaceFromTop((RectTransform)tile.transform, left, right, 78, 252, i == 0 ? 0 : 6, i == SpeciesOrder.Length - 1 ? 0 : 6);
                    SoftShapes.Radius(tile.image, Px(20));
                    var label = tile.GetComponentInChildren<Text>();
                    label.text = SpeciesName(species);
                    FitText(label, 15, 24);
                    PlaceFromTop(label.rectTransform, 0, 1, 100, 134, 4, 4);
                    var ground = Box(tile.name + " Glyph Ground", tile.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1),
                        new Vector2(-34, -90), new Vector2(34, -22));
                    SoftShapes.Disc(Surface(ground, new Color(1, 1, 1, shipped ? 0.8f : 0.6f)));
                    var glyph = Box(tile.name + " Glyph", tile.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1),
                        new Vector2(-18, -74), new Vector2(18, -38));
                    PawGlyph(glyph, tile.name + " paw", shipped ? Ink : WithAlpha(Secondary, 0.5f));
                    // The species' own young portrait, once it is drawn (SetSpeciesPortrait); the paw until then.
                    var face = Box(tile.name + " Portrait", tile.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1),
                        new Vector2(-40, -96), new Vector2(40, -16));
                    var portrait = Surface(face, Color.white);
                    portrait.preserveAspect = true;
                    portrait.raycastTarget = false;
                    portrait.enabled = false;
                    speciesFaces[species] = (portrait, glyph.gameObject);
                    var chip = Box(tile.name + " Note Chip", tile.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                    PlaceFromTop(chip, 0, 1, 140, 168, 8, 8);
                    SoftShapes.Pill(Surface(chip, shipped ? FernSoft : new Color(1, 1, 1, 0.7f)));
                    chip.gameObject.SetActive(!shipped);
                    var note = Label(tile.name + " Note", chip, shipped ? "Here now" : "Arriving soon", 16,
                        shipped ? FernDeep : Muted, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                    FitText(note, 11, 16);
                    if (!shipped)
                    {
                        // Dimmed, with no lock or price: these friends simply haven't arrived yet.
                        tile.interactable = false;
                        label.color = WithAlpha(Muted, 0.7f);
                    }

                    speciesTiles.Add(species, tile);
                }

                var speciesNote = Label("Pet species detail", speciesGroup,
                    "Hamsters nap all day, dogs love a walk, a fish needs one visit a day, and rabbits love floor time.", 22,
                    Secondary, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero);
                FitText(speciesNote, 15, 22);
                PlaceFromTop(speciesNote.rectTransform, 0, 1, 262, 304);

                breedGroup = Group("Pet breed page", content);
                breedGrid = Box("Pet breed grid", breedGroup, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                coatRow = Box("Pet coat row", breedGroup, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                breedDetail = Label("Pet breed detail", breedGroup, "", 21, Muted, TextAnchor.MiddleLeft,
                    Vector2.zero, Vector2.one, Vector2.zero);
                FitText(breedDetail, 14, 21);
                this.next = ActionButton("Breed next", breedGroup, 0.5f, 1, 0, 0, next, Fern, Color.white);
                this.next.GetComponentInChildren<Text>().text = "Choose a name";
                PlaceBreedPage(2);

                nameGroup = Group("Pet name page", content);
                nameHeading = Label("Pet name prompt", nameGroup, "", 24, Muted, TextAnchor.MiddleLeft,
                    Vector2.zero, Vector2.one, Vector2.zero);
                PlaceFromTop(nameHeading.rectTransform, 0, 1, 68, 104);
                var field = Box("Pet Name", nameGroup, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(field, 0, 1, 108, 190);
                NameField = field.gameObject.AddComponent<InputField>();
                NameField.targetGraphic = TextField(field);
                NameField.characterLimit = 28;
                NameField.lineType = InputField.LineType.SingleLine;
                NameField.textComponent = Label("Entered Pet Name", field, "", 30, Ink, TextAnchor.MiddleLeft,
                    new Vector2(26, 0), Vector2.one, new Vector2(-26, 0), FontStyle.Bold);
                namePlaceholder = Label("Pet Name Placeholder", field, "Name", 30, Secondary, TextAnchor.MiddleLeft,
                    new Vector2(26, 0), Vector2.one, new Vector2(-26, 0));
                NameField.placeholder = namePlaceholder;
                // What the pet wears and its colour, each a soft button that steps on, tall enough for the picture to read.
                // Each shows its choice as a picture: the pet wearing it, and the colour as a swatch.
                var wear = ActionButton("Pet collar", nameGroup, 0, 0.29f, 0, 0, () => cycleWear(false), Mist, Ink);
                wearPicture = new PictureCaption(wear);
                PlaceFromTop((RectTransform)wear.transform, 0, 0.29f, 200, 306, 0, 5);
                var colour = ActionButton("Pet collar colour", nameGroup, 0.29f, 0.58f, 0, 0, () => cycleWear(true), Mist, Ink);
                colourPicture = new PictureCaption(colour);
                PlaceFromTop((RectTransform)colour.transform, 0.29f, 0.58f, 200, 306, 5, 5);
                this.adopt = ActionButton("Adopt pet", nameGroup, 0.58f, 1, 0, 0, adopt, Fern, Color.white);
                this.adopt.GetComponentInChildren<Text>().text = "Welcome home";
                FitText(this.adopt.GetComponentInChildren<Text>(), 18, 26);
                PlaceFromTop((RectTransform)this.adopt.transform, 0.58f, 1, 200, 306, 5, 0);

                Feedback = Label("Pet Adoption Feedback", content, "", 21, Ink, TextAnchor.MiddleLeft,
                    Vector2.zero, Vector2.one, Vector2.zero);
                FitText(Feedback, 14, 21);
                Root.SetActive(false);
            }

            public void ShowPage(int page)
            {
                Page = Mathf.Clamp(page, 0, 2);
                Feedback.text = string.Empty;
                speciesGroup.gameObject.SetActive(Page == 0);
                breedGroup.gameObject.SetActive(Page == 1);
                nameGroup.gameObject.SetActive(Page == 2);
                heading.text = Page == 0 ? "Which pet?" : Page == 1 ? "Choose a breed" : "Welcome home";
                // On the breed page the feedback shares the bottom row with the Next button.
                FitSheet();
            }

            public void FocusPage()
            {
                switch (Page)
                {
                    case 0: speciesTiles[Species.Cat].Select(); break;
                    case 1:
                        foreach (var tile in breedTiles)
                        {
                            if (tile.Selected)
                                tile.Button.Select();
                        }
                        break;
                    default: NameField.Select(); break;
                }
            }

            public void SetSpeciesPortrait(Species species, Sprite sprite)
            {
                if (!speciesFaces.TryGetValue(species, out var face) || sprite == null)
                    return;
                face.Portrait.sprite = sprite;
                face.Portrait.enabled = true;
                face.Paw.SetActive(false);
            }

            public void ShowSpecies(Species species)
            {
                foreach (var pair in speciesTiles)
                    pair.Value.image.color = pair.Key == species ? Peach : Mist;
            }

            // Rows of breed cards, then the coat cards, the line about the breed and Next. The sheet grows with the rows
            // (the cats' and dogs' breeds take three), so every card keeps room for its picture, name and status.
            private void PlaceBreedPage(int rows)
            {
                var gridBottom = 66 + rows * BreedRow;
                var coatBottom = gridBottom + 4 + CoatRowHeight;
                var detailBottom = coatBottom + 50;
                var nextTop = Mathf.Max(312, detailBottom + 6);
                var extra = Mathf.Max(0, nextTop - 312);
                PlaceFromTop(breedGrid, 0, 1, 66, gridBottom);
                PlaceFromTop(coatRow, 0, 1, gridBottom + 4, coatBottom);
                PlaceFromTop(breedDetail.rectTransform, 0, 1, coatBottom + 2, detailBottom);
                PlaceFromTop((RectTransform)next.transform, 0.5f, 1, nextTop, nextTop + 66, 3, 0);
                breedExtra = extra;
                FitSheet();
            }

            // The pictures on the cards: a portrait for each breed card (by its value) and each coat card.
            public void ShowPictures(Func<PetBreed, Sprite> breedPicture, Func<PetCoat, Sprite> coatPicture)
            {
                foreach (var tile in breedTiles)
                    tile.SetPicture(breedPicture((PetBreed)tile.Value));
                foreach (var tile in coatTiles)
                    tile.SetPicture(coatPicture((PetCoat)tile.Value));
            }

            // Only the breed page is taller; the species and name pages keep the standard sheet.
            private void FitSheet()
            {
                var extra = Page == 1 ? breedExtra : 0;
                sheetRoot.offsetMax = new Vector2(sheetRoot.offsetMax.x, baseSheetTop + extra);
                if (Feedback != null)
                    PlaceFromTop(Feedback.rectTransform, 0, Page == 1 ? 0.49f : 1, Page == 2 ? 312 : 314 + extra, 378 + extra);
            }

            public void ShowBreeds(Species species, IReadOnlyList<BreedDefinition> breeds, IReadOnlyList<string> statuses,
                IReadOnlyList<bool> unlocked, PetBreed selected)
            {
                if (builtSpecies != species)
                {
                    Clear(breedGrid, breedTiles);
                    builtCoatsFor = null;
                    var rows = Mathf.Max(1, (breeds.Count + BreedColumns - 1) / BreedColumns);
                    PlaceBreedPage(rows);
                    for (var i = 0; i < breeds.Count; i++)
                    {
                        var breed = breeds[i].Breed;
                        var column = i % BreedColumns;
                        var row = i / BreedColumns;
                        var tile = new PickerTile("Breed " + BreedName(breed), BreedName(breed), breedGrid,
                            new Vector2(column / (float)BreedColumns, 1 - (row + 1) / (float)rows),
                            new Vector2((column + 1) / (float)BreedColumns, 1 - row / (float)rows), () => chooseBreed(breed), null, true);
                        tile.Value = (int)breed;
                        breedTiles.Add(tile);
                    }

                    builtSpecies = species;
                }

                for (var i = 0; i < breedTiles.Count && i < breeds.Count; i++)
                    breedTiles[i].Show(breedTiles[i].Value == (int)selected, statuses[i], unlocked[i]);
            }

            public void ShowCoats(IReadOnlyList<PetCoat> coats, PetCoat selected)
            {
                var forBreed = breedTiles.Find(tile => tile.Selected)?.Value;
                // A Wish pet's coats grow as its skins unlock, so the same breed can offer a different list.
                var sameCoats = coatTiles.Count == coats.Count;
                for (var i = 0; sameCoats && i < coats.Count; i++)
                    sameCoats = coatTiles[i].Value == (int)coats[i];
                if (builtCoatsFor == null || forBreed == null || (int)builtCoatsFor.Value != forBreed.Value || !sameCoats)
                {
                    Clear(coatRow, coatTiles);
                    var count = Mathf.Max(5, coats.Count);
                    for (var i = 0; i < coats.Count; i++)
                    {
                        var coat = coats[i];
                        var tile = new PickerTile("Coat " + coat, CoatName(forBreed.HasValue ? (PetBreed)forBreed.Value : default, coat), coatRow,
                            new Vector2(i / (float)count, 0), new Vector2((i + 1) / (float)count, 1), () => chooseCoat(coat),
                            ToColor(PetPalette.FallbackCoat(coat)), true);
                        tile.Value = (int)coat;
                        coatTiles.Add(tile);
                    }

                    builtCoatsFor = forBreed == null ? (PetBreed?)null : (PetBreed)forBreed.Value;
                }

                foreach (var tile in coatTiles)
                    tile.Show(tile.Value == (int)selected, null, true);
            }

            public void ShowBreedDetail(string detail, bool adoptable)
            {
                breedDetail.text = detail;
                next.interactable = adoptable;
                next.GetComponentInChildren<Text>().text = adoptable ? "Choose a name" : "Locked";
            }

            public void ShowName(string species, string wearText, Sprite wearSprite, string colourText, Color colour)
            {
                nameHeading.text = $"What's your {species.ToLowerInvariant()}'s name?";
                namePlaceholder.text = species + " name";
                wearPicture.Show(wearText, wearSprite, null);
                colourPicture.Show(colourText, null, colour);
            }

            private static RectTransform Group(string name, RectTransform content) =>
                Box(name, content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            private static void Clear(RectTransform parent, List<PickerTile> tiles)
            {
                tiles.Clear();
                for (var i = parent.childCount - 1; i >= 0; i--)
                {
                    var child = parent.GetChild(i);
                    child.gameObject.SetActive(false);
                    child.SetParent(null, false);
                    UnityEngine.Object.Destroy(child.gameObject);
                }
            }
        }

        // A soft button that shows its choice as a picture (a portrait, or a colour as a round swatch) with a short caption
        // under it, so a choice reads at a glance rather than as words.
        private sealed class PictureCaption
        {
            private readonly Image picture;
            private readonly Image swatch;
            private readonly Text caption;

            public PictureCaption(Button button)
            {
                caption = button.GetComponentInChildren<Text>();
                caption.alignment = TextAnchor.MiddleCenter;
                caption.rectTransform.anchorMin = Vector2.zero;
                caption.rectTransform.anchorMax = new Vector2(1, 0);
                caption.rectTransform.offsetMin = new Vector2(4, 2);
                caption.rectTransform.offsetMax = new Vector2(-4, 24);
                FitText(caption, 10, 17);
                var frame = Box(button.name + " Picture", button.transform, Vector2.zero, Vector2.one, new Vector2(6, 24), new Vector2(-6, -3));
                picture = Surface(frame, Color.white);
                picture.preserveAspect = true;
                picture.raycastTarget = false;
                picture.enabled = false;
                var disc = Box(button.name + " Swatch", button.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(-17, -6), new Vector2(17, 28));
                swatch = Surface(disc, Color.white);
                SoftShapes.Disc(swatch);
                swatch.raycastTarget = false;
                SoftShapes.Edge(Surface(Box(button.name + " Swatch Edge", disc, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero),
                    WithAlpha(ShadowInk, 0.16f)));
                disc.gameObject.SetActive(false);
            }

            public void Show(string text, Sprite sprite, Color? colour)
            {
                caption.text = text;
                picture.sprite = sprite;
                picture.enabled = sprite != null && colour == null;
                swatch.gameObject.SetActive(colour.HasValue);
                if (colour is Color shade)
                    swatch.color = shade;
            }
        }

        // One rounded choice in the pet picker: a breed tile (with its unlock status as a small chip) or a coat pill
        // (with a colour disc). The chosen one turns soft sage with a sage outline. A picture card shows the pet itself:
        // its portrait fills the card, with the name small underneath (and a breed's status as a chip over the picture;
        // a coat's colour disc stands in until its portrait is drawn).
        private sealed class PickerTile
        {
            private readonly Image ring;
            private readonly Text label;
            private readonly Image statusChip;
            private readonly Text status;
            private readonly Image lockMark;
            private readonly Image picture;
            private readonly GameObject swatchDisc;
            private bool unlockedShown = true;

            public PickerTile(string name, string title, RectTransform parent, Vector2 anchorMin, Vector2 anchorMax, Action choose,
                Color? chip, bool pictureCard = false)
            {
                Button = ActionButton(name, parent, 0, 1, 0, 0, choose, Mist, Ink);
                var rect = (RectTransform)Button.transform;
                rect.anchorMin = anchorMin;
                rect.anchorMax = anchorMax;
                rect.offsetMin = new Vector2(5, 4);
                rect.offsetMax = new Vector2(-5, -4);
                label = Button.GetComponentInChildren<Text>();
                label.text = title;
                FitText(label, 13, 21);
                var radius = chip.HasValue && !pictureCard ? 26f : Px(16);
                if (pictureCard)
                {
                    SoftShapes.Radius(Button.image, radius);
                    // The name, small, along the bottom; the picture above it.
                    label.alignment = TextAnchor.MiddleCenter;
                    label.rectTransform.anchorMin = Vector2.zero;
                    label.rectTransform.anchorMax = new Vector2(1, 0);
                    label.rectTransform.offsetMin = new Vector2(2, 2);
                    label.rectTransform.offsetMax = new Vector2(-2, 26);
                    // A long name (Domestic shorthair, Norwegian forest cat) takes two lines rather than spilling out.
                    label.horizontalOverflow = HorizontalWrapMode.Wrap;
                    label.lineSpacing = 0.85f;
                    FitText(label, 8, 15);
                    var frame = Box(name + " Picture", Button.transform, Vector2.zero, Vector2.one, new Vector2(4, 26), new Vector2(-4, -4));
                    picture = Surface(frame, Color.white);
                    picture.preserveAspect = true;
                    picture.raycastTarget = false;
                    picture.enabled = false;
                    if (chip is Color disc)
                    {
                        var swatch = Box(name + " Color", Button.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                            new Vector2(-15, -3), new Vector2(15, 27));
                        SoftShapes.Disc(Surface(swatch, disc));
                        SoftShapes.Edge(Surface(Box(name + " Edge", swatch, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero),
                            WithAlpha(ShadowInk, 0.16f)));
                        swatchDisc = swatch.gameObject;
                    }
                    else
                    {
                        // The status (Free, Earned, Locked...) as a small chip over the top of the picture.
                        var chipRect = Box(name + " Status Chip", Button.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1),
                            new Vector2(-34, -22), new Vector2(34, -3));
                        statusChip = Surface(chipRect, Paper);
                        SoftShapes.Pill(statusChip);
                        status = Label(name + " Status", chipRect, "", 12, Secondary, TextAnchor.MiddleCenter,
                            new Vector2(4, 0), Vector2.one, new Vector2(-4, 0), FontStyle.Bold);
                        FitText(status, 9, 12);
                        lockMark = IconAt(name + " Lock", chipRect, "Lock", Muted, new Vector2(0, 0.5f), new Vector2(9, 0), 12);
                    }
                }
                else if (chip is Color color)
                {
                    SoftShapes.Pill(Button.image);
                    label.rectTransform.anchorMin = Vector2.zero;
                    label.rectTransform.anchorMax = Vector2.one;
                    label.rectTransform.offsetMin = new Vector2(40, 2);
                    label.rectTransform.offsetMax = new Vector2(-6, -2);
                    label.alignment = TextAnchor.MiddleLeft;
                    var swatch = Box(name + " Color", Button.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f),
                        new Vector2(9, -13), new Vector2(35, 13));
                    SoftShapes.Disc(Surface(swatch, color));
                    SoftShapes.Edge(Surface(Box(name + " Edge", swatch, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero),
                        WithAlpha(ShadowInk, 0.16f)));
                }
                else
                {
                    SoftShapes.Radius(Button.image, radius);
                    label.rectTransform.offsetMin = new Vector2(4, 30);
                    label.rectTransform.offsetMax = new Vector2(-4, -4);
                    var chipRect = Box(name + " Status Chip", Button.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0),
                        new Vector2(-48, 6), new Vector2(48, 32));
                    statusChip = Surface(chipRect, Paper);
                    SoftShapes.Pill(statusChip);
                    status = Label(name + " Status", chipRect, "", 16, Secondary, TextAnchor.MiddleCenter,
                        new Vector2(6, 0), Vector2.one, new Vector2(-6, 0), FontStyle.Bold);
                    FitText(status, 11, 16);
                    lockMark = IconAt(name + " Lock", chipRect, "Lock", Muted, new Vector2(0, 0.5f), new Vector2(12, 0), 16);
                }

                var selection = Box(name + " Selection", Button.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                ring = Surface(selection, Fern);
                SoftShapes.Outline(ring, radius);
            }

            public Button Button { get; }
            public int Value { get; set; }
            public bool Selected { get; private set; }

            // A picture card's portrait; null keeps what stands in for it (the colour disc, or nothing).
            public void SetPicture(Sprite sprite)
            {
                if (picture == null)
                    return;
                picture.sprite = sprite;
                picture.enabled = sprite != null;
                if (swatchDisc != null)
                    swatchDisc.SetActive(sprite == null);
                picture.color = unlockedShown ? Color.white : new Color(1, 1, 1, 0.55f);
            }

            public void Show(bool selected, string statusText, bool unlocked)
            {
                Selected = selected;
                unlockedShown = unlocked;
                if (picture != null)
                    picture.color = unlocked ? Color.white : new Color(1, 1, 1, 0.55f);
                ring.gameObject.SetActive(selected);
                Button.image.color = selected ? FernSoft : Mist;
                SetRole(label, selected ? TextRole.Strong : TextRole.Body);
                label.color = unlocked ? (selected ? FernDeep : Ink) : Muted;
                if (status == null)
                    return;

                status.text = statusText ?? string.Empty;
                var premium = statusText == "Premium";
                statusChip.color = premium ? Butter : unlocked ? Paper : new Color(1, 1, 1, 0.7f);
                status.color = premium ? ButterInk : unlocked ? Muted : Muted;
                lockMark.gameObject.SetActive(!unlocked && !premium);
                var inset = picture != null ? 4 : 6;
                status.rectTransform.offsetMin = new Vector2(lockMark.gameObject.activeSelf ? (picture != null ? 16 : 22) : inset, 0);
            }
        }
    }
}
