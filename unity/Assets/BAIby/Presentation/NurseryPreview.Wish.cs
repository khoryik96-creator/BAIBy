using System;
using System.Collections.Generic;
using System.Linq;
using BAIby.Simulation;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // Pet Wish (docs/gacha.md, PetWish): the gacha for cats and dogs, one of the main pages. A household's first cat or dog
    // starts with the welcome: shortlist 1 Super premium, 1 Exotic and 3 Rare pets on a page of their own, then one wish picks
    // which comes home. After that the page shows the pets wished for, the Wish buttons (one, or ten) and the guarantees; a
    // reveal over sunrays shows each pet found, new pets with Bring home, repeats with their coat progress. The pages are in
    // NurseryPreview.WishPages.cs; choosing a pet or a coat with Paw sparkles is in NurseryPreview.WishSparkles.cs.
    public sealed partial class NurseryPreview
    {
        private enum WishMode { Shortlist, Home, Reveal, Sparkles }

        private WishHome wishHome;
        private WishPicker wishPicker;
        private WishReveal wishReveal;
        private WishMode wishMode = WishMode.Home;
        private HouseholdView wishReturn = HouseholdView.Home;
        private readonly List<PetBreed> wishShortlist = new List<PetBreed>();
        private IReadOnlyList<WishResult> wishShown = Array.Empty<WishResult>();
        private int wishFocus;
        // What is in the reveal was chosen with Paw sparkles, not found by a wish.
        private bool wishBought;
        // Opened from choosing a cat or dog to adopt: closing and "adopt a free pet" return to that choice.
        private bool wishFromAdoption;
        private bool wishChancesShown;

        private void BuildWish()
        {
            wishHome = new WishHome(new Page("Wish Panel", pageLayer, "Wish Feedback", PageHead.Bottom), WishBack, ShowGoals, PullWish,
                ShowSparkles, ToggleWishChances);
            wishPicker = new WishPicker(new Page("Wish Shortlist", pageLayer, "Shortlist Feedback", WishPicker.HeaderHeight), WishBack,
                ToggleShortlist, MakeWelcomeWish, AdoptFreeInstead);
            wishReveal = new WishReveal(pageLayer, WishBack, OpenWish, OpenEveryWish, index => FocusWishResult(index, false),
                BringWishHome, () => PullWish(false));
            BuildWishSparkles();
        }

        // Opens Pet Wish: the welcome shortlist until the household has had its welcome, then the wish page.
        private void ShowWish(bool fromAdoption = false)
        {
            if (household == null)
                return;
            if (view != HouseholdView.Wish)
            {
                wishReturn = WayBack();
                wishFromAdoption = fromAdoption;
                wishChancesShown = false;
            }

            if (!household.Wish.WelcomeDone)
            {
                ShowShortlist();
                wishPicker.ScrollToTop();
            }
            else
            {
                ShowWishHome();
                wishHome.ScrollToTop();
            }
        }

        private void SetWishMode(WishMode mode)
        {
            view = HouseholdView.Wish;
            wishMode = mode;
            wishPicker.Feedback.text = wishHome.Feedback.text = wishSparkles.Feedback.text = string.Empty;
            ApplyHouseholdView();
        }

        // The page of Pet Wish on screen; its own page stays behind a sheet opened from it.
        private void ApplyWish()
        {
            wishHome.Root.SetActive(PageShown(HouseholdView.Wish) && wishMode == WishMode.Home);
            wishPicker.Root.SetActive(view == HouseholdView.Wish && wishMode == WishMode.Shortlist);
            wishReveal.Root.SetActive(view == HouseholdView.Wish && wishMode == WishMode.Reveal);
            wishSparkles.Root.SetActive(view == HouseholdView.Wish && wishMode == WishMode.Sparkles);
        }

        private void UpdateWish()
        {
            wishHome?.Tick();
            wishPicker?.Tick();
            wishSparkles?.Tick();
            wishReveal?.Tick(Time.unscaledTime, Time.unscaledDeltaTime);
        }

        // The Wish breeds, Super premium first, as the shortlist and the reveal know them.
        private IReadOnlyList<BreedDefinition> WishPool() =>
            PetWish.Pool(household.PetCatalog).OrderByDescending(b => PetWish.TierOf(b.Breed)).ToList();

        private PetPicture WishPicture(PetBreed breed, PetCoat? coat = null)
        {
            var definition = household.PetCatalog.Get(breed);
            return PictureOf(petStage.PortraitFor(new PetAppearance(breed, coat ?? definition.DefaultCoat, null, PetAccessory.None, Outfit.Sage),
                household.PetCatalog, PetStage.Young));
        }

        private void ShowShortlist()
        {
            SetWishMode(WishMode.Shortlist);
            wishPicker.Show(WishPool(), wishShortlist, b => WishPicture(b), wishFromAdoption);
        }

        // A tap on a shortlist card: picks it, or lets it go. A full tier swaps its earlier pick for this one.
        private void ToggleShortlist(PetBreed breed)
        {
            if (wishMode != WishMode.Shortlist)
                return;
            if (wishShortlist.Remove(breed))
            {
                ShowShortlist();
                return;
            }

            var tier = PetWish.TierOf(breed) ?? WishTier.Rare;
            var room = tier == WishTier.Rare ? 3 : 1;
            var same = wishShortlist.Where(b => PetWish.TierOf(b) == tier).ToList();
            if (same.Count >= room)
                wishShortlist.Remove(same[0]);
            wishShortlist.Add(breed);
            ShowShortlist();
            wishPicker.Feedback.text = $"{BreedName(breed)}: {TierName(tier)}, {WelcomeChance(tier)} on this wish.";
        }

        private static string WelcomeChance(WishTier tier) =>
            tier == WishTier.SuperPremium ? "5%" : tier == WishTier.Exotic ? "15%" : "about 27%";

        private void MakeWelcomeWish()
        {
            var problem = PetWish.ShortlistProblem(household.PetCatalog, wishShortlist);
            if (problem != null)
            {
                wishPicker.Feedback.text = problem;
                return;
            }

            PetBreed won;
            try
            {
                won = household.WishWelcome(wishShortlist);
            }
            catch (Exception error)
            {
                ReportFailure(error, "Your wish couldn't be saved. Please try again.");
                return;
            }

            wishShortlist.Clear();
            ShowReveal(new[] { new WishResult(won, PetWish.TierOf(won) ?? WishTier.Rare, true, null, 0) }, true);
        }

        private void ShowWishHome()
        {
            SetWishMode(WishMode.Home);
            wishHome.ShowPets(household.Wish.WishList.Where(b => household.PetCatalog.TryGet(b, out _)).ToList(), WishPool(),
                b => WishPicture(b));
            RefreshWishHome();
        }

        private void RefreshWishHome()
        {
            var canClose = wishFromAdoption || NeedsClose(wishReturn);
            wishHome.Show(household.Progress.Stars, household.Wish, household.FreeWishes, SparklesReach(), wishChancesShown, canClose);
            UpdateMenuDots();
        }

        private void ToggleWishChances()
        {
            wishChancesShown = !wishChancesShown;
            RefreshWishHome();
        }

        private void PullWish(bool ten)
        {
            WishPull pull;
            try
            {
                pull = !ten && household.FreeWishes > 0 ? household.PullFree() : household.PullWithStars(ten);
            }
            catch (Exception error)
            {
                ReportFailure(error, "Your wish couldn't be saved. Please try again.");
                return;
            }

            switch (pull.Status)
            {
                case WishPullStatus.NotEnoughStars:
                    if (wishMode == WishMode.Reveal)
                        ShowWishHome();
                    wishHome.Feedback.text = $"That needs {(ten ? PetWish.StarsPerTenPulls : PetWish.StarsPerPull)} stars. " +
                        "Care, goals, presents and the Arcade earn more.";
                    return;
                case WishPullStatus.NoWelcome:
                    ShowShortlist();
                    return;
                case WishPullStatus.NoFreeWish:
                    ShowWishHome();
                    return;
            }

            UpdateStarPill();
            ShowReveal(pull.Results, false);
        }

        // The pets found, one after another: a shaking capsule, then the card of the pet inside.
        private void ShowReveal(IReadOnlyList<WishResult> results, bool welcome, bool bought = false)
        {
            wishShown = results;
            wishBought = bought;
            SetWishMode(WishMode.Reveal);
            wishReveal.Begin(results, r => WishPicture(r.Breed, r.NewSkin), welcome, bought);
            OpenWish(0);
        }

        // Opens the capsule of one found pet; the sound and the stars come with the card.
        private void OpenWish(int index)
        {
            FocusWishResult(index, true);
        }

        // Every capsule at once.
        private void OpenEveryWish()
        {
            var found = wishShown.Count(r => r.IsNew);
            wishReveal.ShowAll(found == 0 ? "Old friends again!" : found == 1 ? "1 new pet!" : $"{found} new pets!",
                found == 0 ? string.Empty
                : household.CanAdoptPet ? "Tap a new pet to bring it home."
                : "Your home is full. They wait in the breed picker.");
        }

        private void FocusWishResult(int index, bool open)
        {
            if (wishMode != WishMode.Reveal || index < 0 || index >= wishShown.Count)
                return;
            wishFocus = index;
            var result = wishShown[index];
            var (name, coat) = (BreedName(result.Breed), CoatName(result.Breed, result.NewSkin ?? household.PetCatalog.Get(result.Breed).DefaultCoat));
            // A new pet comes home from its own card, once the others are open.
            var canBring = result.IsNew && household.CanAdoptPet && household.CanAdoptBreed(result.Breed);
            var canAgain = wishShown.Count == 1 && !wishBought && (household.FreeWishes > 0 || household.Progress.Stars >= PetWish.StarsPerPull);
            Action arrived = null;
            if (open)
                arrived = () =>
                {
                    Sfx(result.Tier == WishTier.SuperPremium ? "levelup" : "chime", 0.9f);
                    FloatHearts(result.Tier == WishTier.SuperPremium ? 10 : result.Tier == WishTier.Exotic ? 7 : 4, result.IsNew ? "Heart" : "Star");
                };
            wishReveal.ShowCard(index, name, result.IsNew ? $"Comes home in its {coat} coat" : result.NewSkin.HasValue ? $"In its new {coat} coat" : $"{coat} coat",
                ResultLine(index), canBring, canAgain, arrived);
        }

        // The line for one found pet. Its coat progress is as it stood right after that draw: the household's copies now,
        // less the copies the later draws in the same reveal added.
        private string ResultLine(int index)
        {
            var result = wishShown[index];
            if (result.IsNew && !household.CanAdoptPet)
                return "Your home is full. It waits in the breed picker.";
            if (result.NewSkin is PetCoat coat && wishBought)
                return $"Its {CoatName(result.Breed, coat)} coat is yours! Put it on in Style.";
            if (result.NewSkin is PetCoat found)
                return $"Found often enough: its {CoatName(result.Breed, found)} coat is yours!";
            if (result.Sparkles > 0)
                return $"It has every coat, so it brings {result.Sparkles} Paw sparkles.";
            var definition = household.PetCatalog.Get(result.Breed);
            var copies = household.Wish.CopiesOf(result.Breed);
            for (var i = index + 1; i < wishShown.Count; i++)
                if (wishShown[i].Breed == result.Breed)
                    copies--;
            var skins = PetWish.SkinsUnlocked(copies, definition.Coats.Count);
            var left = copies <= 0 || skins >= definition.Coats.Count
                ? 0
                : PetWish.CopiesPerSkin - (copies - 1) % PetWish.CopiesPerSkin;
            return left > 0 && skins < definition.Coats.Count
                ? $"Find it {(left == 1 ? "once more" : $"{left} more times")} for its {CoatName(result.Breed, definition.Coats[skins])} coat."
                : "A new friend for your home!";
        }

        // Takes the pet in focus to the name step, in its basic coat with nothing to wear.
        private void BringWishHome()
        {
            if (wishMode != WishMode.Reveal || wishFocus >= wishShown.Count)
                return;
            var result = wishShown[wishFocus];
            if (!household.CanAdoptPet)
                return;

            draftSpecies = PetIds.SpeciesOf(result.Breed);
            draftBreed = result.Breed;
            draftCoat = household.PetCatalog.Get(result.Breed).DefaultCoat;
            draftWear = PetAccessory.None;
            draftAccent = Outfit.Sage;
            rescuedPersonality = null;
            rescuedPerfect = false;
            petAdoption.NameField.text = string.Empty;
            view = HouseholdView.PetAdoption;
            ShowPetAdoptionPage(2);
            petAdoption.Introduce($"Your {BreedName(result.Breed)} is ready to come home!");
        }

        // The welcome can wait: a free pet from Little Paws Rescue instead.
        private void AdoptFreeInstead()
        {
            view = HouseholdView.PetAdoption;
            ShowRescue(draftSpecies);
        }

        private void WishBack()
        {
            if (wishMode == WishMode.Reveal && wishBought)
            {
                ShowSparkles();
                return;
            }

            if (wishMode == WishMode.Sparkles || wishMode == WishMode.Reveal && household.Wish.WelcomeDone)
            {
                ShowWishHome();
                return;
            }

            if (wishFromAdoption)
            {
                wishFromAdoption = false;
                view = HouseholdView.PetAdoption;
                ShowPetAdoptionPage(0);
                return;
            }

            var back = wishReturn;
            wishReturn = HouseholdView.Home;
            ReturnTo(back);
        }

        private static string TierName(WishTier tier)
        {
            switch (tier)
            {
                case WishTier.SuperPremium: return "Super premium";
                case WishTier.Exotic: return "Exotic";
                case WishTier.Rare: return "Rare";
                default: return "Basic";
            }
        }

        private static Color TierTint(WishTier tier)
        {
            switch (tier)
            {
                case WishTier.SuperPremium: return Butter;
                case WishTier.Exotic: return Lilac;
                default: return Sky;
            }
        }

        // The same three, at full strength: what a found pet stands on.
        private static Color TierColour(WishTier tier) =>
            tier == WishTier.SuperPremium ? Honey : tier == WishTier.Exotic ? Grape : Azure;

        private static int TierStars(WishTier tier) => tier == WishTier.SuperPremium ? 3 : tier == WishTier.Exotic ? 2 : 1;
    }
}
