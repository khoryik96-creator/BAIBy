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
    // Adoption: "Who's joining your home?" (a baby or a pet), then for a pet the species, a breed picker with a live
    // preview in the room, and a name. Locked breeds can be previewed; they say how they are earned, found or that they are
    // premium, and only adoptable breeds can be chosen. The sheets are in NurseryPreview.AdoptPages.cs.
    public sealed partial class NurseryPreview
    {
        // Every species, in the order they arrived (docs/pet-mode.md decision 5).
        private static readonly Species[] SpeciesOrder = { Species.Cat, Species.Dog, Species.Rabbit, Species.Hamster, Species.Fish };

        private PetVisuals petStage;
        private Logo logo;
        private ChoicePanel choice;
        private PetAdoptionPanel petAdoption;
        private Species draftSpecies = Species.Cat;
        private PetBreed draftBreed = PetBreed.DomesticShorthair;
        private PetCoat draftCoat = PetCoat.Ginger;
        // What the new pet wears: a collar in an outfit accent by default, so it can match a baby's outfit. The bandana,
        // the bow and three more colours come with "Cat bandanas & bows"; locked ones carry a crown and preview only.
        private PetAccessory draftWear = PetAccessory.Collar;
        private Outfit draftAccent = Outfit.Sage;

        private void BuildAdoptionPanels()
        {
            logo = new Logo(safeArea);
            choice = new ChoicePanel(Tray("Adopt Choice Panel", false, ChoicePanel.Height), ShowHome, StartBabyAdoption, StartPetAdoption);
            petAdoption = new PetAdoptionPanel(Tray("Pet Adoption Panel", false, 600), PetAdoptionBack, ChooseSpecies,
                ChooseBreed, ChooseCoat, () => ShowPetAdoptionPage(2), () => ShowWish(fromAdoption: true), CycleAdoptionWear, AdoptPet);
            BuildRescuePanel();
            BuildStoryPanels();
        }

        // "+ Adopt" and the first launch: choose a baby or a pet.
        private void StartAdoption()
        {
            if (household == null || (!household.CanAdopt && !household.CanAdoptPet))
                return;
            // Nothing to choose between while babies are locked.
            if (!household.CanAdopt)
            {
                StartPetAdoption();
                return;
            }

            view = HouseholdView.Choose;
            nursery.ResetPresentation();
            Paint(Reaction.None);
            choice.Show(household.Companions.Count > 0, household.CanAdopt, household.CanAdoptPet, ChoicePets);
            choice.Baby.Select();
        }

        // The pets on the "A pet" card, the one in front last.
        private IReadOnlyList<PetPicture> ChoicePets()
        {
            var pets = new List<PetPicture>();
            foreach (var species in new[] { Species.Cat, Species.Rabbit, Species.Dog })
            {
                var breed = FirstBreed(species);
                if (PickerPicture(breed, household.PetCatalog.Get(breed).DefaultCoat) is PetPicture picture)
                    pets.Add(picture);
            }

            return pets;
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
            else if (household.CanAdopt)
                StartAdoption();
            else if (household.Companions.Count > 0)
                ShowHome();
        }

        private void ChooseSpecies(Species species)
        {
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
            // The very first pet: there is nothing to go back to.
            petAdoption.Back.gameObject.SetActive(page > 0 || household.CanAdopt || household.Companions.Count > 0);
            ApplyHouseholdView();
            if (page == 0)
                ShowSpeciesPortraits();
            NameScreen("A new arrival");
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
            var breeds = new List<(PetBreed Breed, string Status, bool Mine)>();
            foreach (var breed in catalog.BreedsOf(draftSpecies).OrderByDescending(b => household.CanAdoptBreed(b.Breed)))
            {
                if (breed.AvailableNow || draftSpecies == Species.Dog)
                    breeds.Add((breed.Breed, BreedStatus(breed, household.IsBreedUnlocked(breed.Breed)), household.CanAdoptBreed(breed.Breed)));
            }

            // A Wish pet offers only the coats the household has unlocked (its basic coat at first).
            var coats = household.HomecomingCoats(draftBreed);
            if (coats.Count == 0)
                coats = new[] { catalog.Get(draftBreed).DefaultCoat };
            if (IndexOfCoat(coats, draftCoat) < 0)
                draftCoat = coats[0];
            // Every card shows the pet itself: each breed in its first coat (the chosen breed in the chosen coat), and each
            // coat on the chosen breed.
            petAdoption.ShowBreeds(breeds, draftBreed, breed => PickerPicture(breed, breed == draftBreed ? draftCoat : catalog.Get(breed).DefaultCoat));
            petAdoption.ShowCoats(draftBreed, coats, draftCoat, coat => PickerPicture(draftBreed, coat));
            var adoptable = household.CanAdoptBreed(draftBreed);
            petAdoption.ShowBreedDetail(DescribeBreed(catalog.Get(draftBreed), adoptable), adoptable,
                !adoptable && catalog.Get(draftBreed).AvailableNow && household.IsWishOnly(draftBreed));
            var look = DraftLook();
            var wearLocked = look.Accessory != PetAccessory.None &&
                !Owned.IsCosmeticUnlocked(CosmeticCatalog.PetWearId(look.Species, look.Accessory));
            var colourLocked = !CosmeticCatalog.IsPetAccentUnlocked(Owned, look.AccessoryAccent);
            petAdoption.ShowName(SpeciesName(draftSpecies), $"{BreedName(draftBreed)} · {CoatName(draftBreed, draftCoat)}");
            petAdoption.ShowWear(CanWear(draftBreed), (WearName(look), wearLocked), WearPortrait(look, PetStage.Young),
                (OutfitName(look.AccessoryAccent), colourLocked), AccentColor(look.AccessoryAccent), look.Accessory != PetAccessory.None);
            // Said where it is worn, on the name page; the pages before it have no room for it.
            var locked = petAdoption.Page == 2 ? CosmeticCatalog.LockedPack(look, Owned) : null;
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

        // Whether there is anything to choose for a new pet to wear: a Wish pet comes home in its basic look (docs/gacha.md),
        // the street cats have no neck wear drawn yet, and some species have none at all.
        private bool CanWear(PetBreed breed) => !household.IsWishOnly(breed) && StreetCats.HasWear(breed) &&
            household.PetCatalog.Get(PetIds.SpeciesOf(breed)).Accessories.Any(wear => wear != PetAccessory.None);

        private PetAppearance DraftLook()
        {
            var wear = CanWear(draftBreed) && household.PetCatalog.Get(PetIds.SpeciesOf(draftBreed)).Offers(draftWear)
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
            ApplyWish();
            ApplyTrips();
            homeReady.Root.SetActive(view == HouseholdView.HomeReady);
            certificate.Root.SetActive(view == HouseholdView.Certificate);
            petCare.SetActive(view == HouseholdView.PetRoom && petPanel == PetPanel.Care);
            glass?.Root.SetActive(view == HouseholdView.PetRoom && petPanel == PetPanel.Glass);
            ApplyMiniGame();
            ApplyLifeEvent();
            ApplyHomeBag();
            ApplyPetPanels();
            foreach (var meter in petMeters)
                meter.Root.gameObject.SetActive(view == HouseholdView.PetRoom);

            // Behind the pages stands whoever is on Home, and behind a sheet over a room the one whose room it is.
            var active = !PageShown(HouseholdView.Nursery) && view != HouseholdView.PetRoom && HomeCompanion is HouseholdCompanion atHome &&
                (atHome.PetState != null || atHome == household.Active) ? atHome : household?.Active;
            // The certificate always shows the pet it is for: the draft while it is signed, then the adopted pet (never the
            // household's active pet, which may be another one).
            var petInRoom = view == HouseholdView.PetRoom || view == HouseholdView.PetAdoption || view == HouseholdView.Rescue ||
                view == HouseholdView.HomeReady || view == HouseholdView.Certificate;
            var inHouse = PageShown(HouseholdView.BigHouse);
            var petBehindHome = !inHouse && view != HouseholdView.Nursery && view != HouseholdView.Adoption && view != HouseholdView.Choose &&
                active?.PetState != null;
            if (petInRoom || petBehindHome)
            {
                nursery.Present(false, false, Reaction.None);
                nursery.SetCondition(CareMood.Content, 0);
            }

            // Nobody stands behind the Big House: its pets are its own.
            nursery.SetBabyShown(!petInRoom && !petBehindHome && !inHouse);
            petStage.SetShown(petInRoom || petBehindHome);
            petStage.SetOut(view == HouseholdView.PetRoom ? PetIsOut(petSlot) : !petInRoom && active != null && PetIsOut(active.Slot));
            // (close up on Home, and with the room to itself everywhere else)
            petStage.SetCloseUp(PageShown(HouseholdView.Home));
            if (petBehindHome && !petInRoom)
            {
                StageHomePet(active);
                if (PageShown(HouseholdView.Home))
                    ApplyPetRoomTheme();
            }

            if (view == HouseholdView.Certificate)
            {
                petStage.ResetState();
                if (certificateDraft)
                    petStage.Show(DraftLook(), household.PetCatalog, PetStage.Young, false);
                else if (FindCompanion(petSlot)?.PetState is PetState certified)
                    petStage.Show(ShownPet(certified.Appearance), household.PetCatalog, certified.Stage, false, FurOf(petSlot));
            }
            // Portraits are let go only in a room that shows none of its own: every page has some, a sheet may stand over one
            // that does (an offer over the shelf it came from), a pet's journal and its Clothes sheet are full of them, a walk meets
            // friends and ends in the tub, and a
            // bag about to be opened has its own ready. The faces on the switch button and the road stay even then, and so does a
            // friend that is visiting. The babies' pictures go by the same rule; their journal is full of them too.
            if ((view == HouseholdView.Nursery ||
                view == HouseholdView.PetRoom && petPanel != PetPanel.Journal && petPanel != PetPanel.Clothes && petPanel != PetPanel.Bag &&
                petPanel != PetPanel.Walk) &&
                !HeartsCardShown && !MeetCardShown && !CrownMomentShown)
                petStage.ReleasePortraits(switchFace.sprite, road?.WalkerFace, visit.Sprite);
            if (view == HouseholdView.Nursery && activePanel != NurseryPanel.Journal ||
                view == HouseholdView.PetRoom && petPanel != PetPanel.Journal)
                nursery.ReleasePhotos(switchFace.sprite, road?.WalkerFace);

            if (view == HouseholdView.PetRoom)
            {
                UpdateHouseholdChips(petPanel == PetPanel.Care || petPanel == PetPanel.Bag || petPanel == PetPanel.Presents ||
                    petPanel == PetPanel.Clothes || petPanel == PetPanel.Visit || petPanel == PetPanel.Power || petPanel == PetPanel.Food || petPanel == PetPanel.Crown);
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
                    : $"{name} · {TierName(tier)}. Pet Wish can find it.";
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
            Drops.IsPaletteCoat(coat) || coat == PetCoat.Shiny ? Drops.PaletteName(coat) :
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

        // A young portrait of a breed in a coat for the adoption's cards; null when it can't be drawn.
        private PetPicture? PickerPicture(PetBreed breed, PetCoat coat)
        {
            try
            {
                var portrait = petStage.PortraitFor(new PetAppearance(breed, coat, null, PetAccessory.None, Outfit.Sage), household.PetCatalog,
                    PetStage.Young);
                return portrait == null ? (PetPicture?)null : PictureOf(portrait);
            }
            catch (Exception error)
            {
                Debug.LogWarning($"No portrait for {breed} {coat}: {error.Message}");
                return null;
            }
        }

        // Each species' first breed in its first coat, young, on the species cards.
        private void ShowSpeciesPortraits()
        {
            foreach (var species in SpeciesOrder)
            {
                var breed = FirstBreed(species);
                if (PickerPicture(breed, household.PetCatalog.Get(breed).DefaultCoat) is PetPicture picture)
                    petAdoption.SetSpeciesPortrait(species, picture);
            }
        }
    }
}
