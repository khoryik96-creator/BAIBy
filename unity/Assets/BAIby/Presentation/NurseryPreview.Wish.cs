using System;
using System.Collections.Generic;
using System.Linq;
using BAIby.Simulation;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // Pet Wish (docs/gacha.md, PetWish): the gacha for cats and dogs, in one sheet under the room. A household's first cat
    // or dog starts with the welcome: shortlist 1 Super premium, 1 Exotic and 3 Rare pets, then one wish picks which comes
    // home. After that the sheet shows the stars, the guarantees and Wish buttons (one, or ten); a reveal shows each pet
    // found, new pets with Bring home, duplicates with their coat progress. The pet tapped stands in the room above.
    public sealed partial class NurseryPreview
    {
        private enum WishMode { Shortlist, Home, Reveal }

        private WishPanel wishPanel;
        private WishMode wishMode;
        private HouseholdView wishReturn = HouseholdView.Home;
        private readonly List<PetBreed> wishShortlist = new List<PetBreed>();
        private IReadOnlyList<WishResult> wishShown = Array.Empty<WishResult>();
        private int wishFocus;
        // Opened from choosing a cat or dog to adopt: Back and "adopt a free pet" return to that choice.
        private bool wishFromAdoption;
        private bool wishChancesShown;

        private void BuildWish() =>
            wishPanel = new WishPanel(Tray("Wish Panel", false, WishPanel.Height), WishBack, ToggleShortlist, MakeWelcomeWish,
                FocusWishResult, PullWish, BringWishHome, ToggleWishChances, AdoptFreeInstead);

        // Opens Pet Wish: the welcome shortlist until the household has had its welcome, then the wish page.
        private void ShowWish(bool fromAdoption = false)
        {
            if (household == null)
                return;
            if (view != HouseholdView.Wish)
            {
                wishReturn = view;
                wishFromAdoption = fromAdoption;
            }

            view = HouseholdView.Wish;
            ApplyHouseholdView();
            title.text = "Pet Wish";
            age.text = string.Empty;
            wishPanel.Feedback.text = string.Empty;
            if (!household.Wish.WelcomeDone)
                ShowShortlist();
            else
                ShowWishHome();
        }

        // The Wish breeds, Super premium first, as the shortlist and the reveal know them.
        private IReadOnlyList<BreedDefinition> WishPool() =>
            PetWish.Pool(household.PetCatalog).OrderByDescending(b => PetWish.TierOf(b.Breed)).ToList();

        private Sprite WishPortrait(PetBreed breed, PetCoat? coat = null)
        {
            var definition = household.PetCatalog.Get(breed);
            return petStage.PortraitFor(new PetAppearance(breed, coat ?? definition.DefaultCoat, null, PetAccessory.None, Outfit.Sage),
                household.PetCatalog, PetStage.Young);
        }

        private void PreviewWishPet(PetBreed breed, PetCoat? coat = null, bool arrive = false)
        {
            var definition = household.PetCatalog.Get(breed);
            petStage.ResetState();
            petStage.Show(new PetAppearance(breed, coat ?? definition.DefaultCoat, null, PetAccessory.None, Outfit.Sage),
                household.PetCatalog, PetStage.Young, false);
            if (arrive)
                petStage.PlayArrival();
        }

        private void ShowShortlist()
        {
            wishMode = WishMode.Shortlist;
            var pool = WishPool();
            wishPanel.ShowShortlist(pool, wishShortlist, b => WishPortrait(b), ShortlistLine(), wishFromAdoption);
            PreviewWishPet(wishShortlist.Count > 0 ? wishShortlist[wishShortlist.Count - 1] : pool[0].Breed);
        }

        private string ShortlistLine()
        {
            int Picked(WishTier tier) => wishShortlist.Count(b => PetWish.TierOf(b) == tier);
            return $"Super premium {Picked(WishTier.SuperPremium)}/1 · Exotic {Picked(WishTier.Exotic)}/1 · Rare {Picked(WishTier.Rare)}/3";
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
            PreviewWishPet(breed, null, true);
            wishPanel.Feedback.text = $"{BreedName(breed)}: {TierName(tier)}, {WelcomeChance(tier)} on the welcome wish.";
        }

        private static string WelcomeChance(WishTier tier) =>
            tier == WishTier.SuperPremium ? "5%" : tier == WishTier.Exotic ? "15%" : "about 27%";

        private void MakeWelcomeWish()
        {
            var problem = PetWish.ShortlistProblem(household.PetCatalog, wishShortlist);
            if (problem != null)
            {
                wishPanel.Feedback.text = problem;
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
            wishMode = WishMode.Home;
            var record = household.Wish;
            var listed = record.WishList.Count == 0 ? "none yet" : string.Join(", ", record.WishList.Select(BreedName));
            wishPanel.ShowHome(household.Progress.Stars, record.Sparkles, PetWish.SuperWithin(record), PetWish.ExoticWithin(record),
                listed, wishChancesShown ? ChancesText() : null, household.FreeWishes);
            var shown = record.WishList.FirstOrDefault(b => household.PetCatalog.TryGet(b, out _));
            PreviewWishPet(record.WishList.Count > 0 ? shown : WishPool()[0].Breed);
        }

        private static string ChancesText() =>
            "Each wish: Rare 80%, Exotic 17%, Super premium 3%, shared equally by the pets in a tier. " +
            "Pets on your Wish list get half of their tier's chance. Every 10th wish is Exotic or better. " +
            "After 44 wishes without a Super premium its chance grows by 6% a wish, and the 60th is always one. " +
            "Every 5 repeats of a pet unlock its next coat; after its last coat, a repeat gives 10 Paw sparkles. " +
            "One wish a day is free, and up to 3 wait for you if you miss a day.";

        private void ToggleWishChances()
        {
            wishChancesShown = !wishChancesShown;
            ShowWishHome();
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
                    wishPanel.Feedback.text = $"That needs {(ten ? PetWish.StarsPerTenPulls : PetWish.StarsPerPull)} stars. " +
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

        // The pets found: the best one stands in the room, with hearts and a sound to match its tier.
        private void ShowReveal(IReadOnlyList<WishResult> results, bool welcome)
        {
            wishMode = WishMode.Reveal;
            wishShown = results;
            wishFocus = 0;
            for (var i = 1; i < results.Count; i++)
            {
                var best = results[wishFocus];
                if (results[i].Tier > best.Tier || results[i].Tier == best.Tier && results[i].IsNew && !best.IsNew)
                    wishFocus = i;
            }

            var top = results[wishFocus];
            if (top.Tier == WishTier.SuperPremium)
            {
                Sfx("levelup", 0.9f);
                FloatHearts(10, "Star");
            }
            else
            {
                Sfx("chime", 0.8f);
                FloatHearts(top.Tier == WishTier.Exotic ? 7 : 4, top.IsNew ? "Heart" : "Star");
            }

            var heading = welcome ? $"Your wish found a {BreedName(top.Breed)}!"
                : results.Count == 1 ? $"{TierName(top.Tier)}! A {BreedName(top.Breed)}!"
                : $"Ten wishes: {results.Count(r => r.IsNew)} new";
            wishPanel.ShowReveal(results, r => WishPortrait(r.Breed, r.NewSkin), heading, welcome);
            FocusWishResult(wishFocus);
        }

        private void FocusWishResult(int index)
        {
            if (wishMode != WishMode.Reveal || index < 0 || index >= wishShown.Count)
                return;
            wishFocus = index;
            var result = wishShown[index];
            PreviewWishPet(result.Breed, result.NewSkin, true);
            var canBring = result.IsNew && household.CanAdoptPet && household.CanAdoptBreed(result.Breed);
            wishPanel.ShowFocus(index, ResultLine(index), canBring ? $"Bring {BreedName(result.Breed)} home" : null);
        }

        // The line for one found pet. Its coat progress is as it stood right after that draw: the household's copies now,
        // less the copies the later draws in the same reveal added.
        private string ResultLine(int index)
        {
            var result = wishShown[index];
            var name = BreedName(result.Breed);
            var tier = TierName(result.Tier);
            if (result.IsNew)
                return household.CanAdoptPet
                    ? $"{name} · {tier}. New! It comes home in its basic coat."
                    : $"{name} · {tier}. New! Your home is full, so it waits: adopt it from the breed picker when there's room.";
            if (result.NewSkin is PetCoat coat)
                return $"{name} again! New coat unlocked: {coat}.";
            if (result.Sparkles > 0)
                return $"{name} again! Every coat is yours, so it gives {result.Sparkles} Paw sparkles.";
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
                ? $"{name} again! {left} more to unlock its {definition.Coats[skins]} coat."
                : $"{name} again!";
        }

        // Takes the pet in focus to the name step, in its basic coat with nothing to wear.
        private void BringWishHome()
        {
            if (wishMode != WishMode.Reveal || wishFocus >= wishShown.Count)
                return;
            var result = wishShown[wishFocus];
            if (!household.CanAdoptPet)
            {
                wishPanel.Feedback.text = "Your home is full. Adopt it from the breed picker when there's room.";
                return;
            }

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
            petAdoption.Feedback.text = $"Your {BreedName(result.Breed)} is ready to come home. What will you call them?";
        }

        // The welcome can wait: a free pet from Little Paws Rescue instead.
        private void AdoptFreeInstead()
        {
            view = HouseholdView.PetAdoption;
            ShowRescue(draftSpecies);
        }

        private void WishBack()
        {
            if (wishMode == WishMode.Reveal && household.Wish.WelcomeDone)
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

        // The sheet: a heading with Back, a line, then one of three groups: the shortlist cards and Make my wish; the
        // stars, guarantees and Wish buttons; or the found pets with Bring home.
        private sealed class WishPanel
        {
            public const float Height = 860;
            private const int Columns = 5;
            private const int MaxCards = 20;
            private const float GridTop = 122;
            private const float CardHeight = 136;
            private const float CardGap = 6;
            private const int ResultColumns = 5;

            private readonly Text heading;
            private readonly Text line;
            private readonly Button back;

            private readonly RectTransform shortlist;
            private readonly Button[] cards = new Button[MaxCards];
            private readonly Image[] cardGrounds = new Image[MaxCards];
            private readonly Image[] cardPictures = new Image[MaxCards];
            private readonly Text[] cardNames = new Text[MaxCards];
            private readonly Image[] cardChips = new Image[MaxCards];
            private readonly Text[] cardTiers = new Text[MaxCards];
            private readonly Image[] cardChecks = new Image[MaxCards];
            private readonly PetBreed[] cardBreeds = new PetBreed[MaxCards];
            private readonly Button makeWish;
            private readonly Button freeInstead;

            private readonly RectTransform home;
            private readonly Text stars;
            private readonly Text guarantees;
            private readonly Text wishList;
            private readonly Text chances;
            private readonly Button chancesButton;
            private readonly Text chancesLabel;
            private readonly Text oneLabel;

            private readonly RectTransform reveal;
            private readonly Button[] results = new Button[10];
            private readonly Image[] resultGrounds = new Image[10];
            private readonly Image[] resultPictures = new Image[10];
            private readonly Text[] resultTags = new Text[10];
            private readonly Text resultLine;
            private readonly Button bringHome;
            private readonly Text bringHomeLabel;
            private readonly Button wishAgain;
            private WishTier[] tiers = Array.Empty<WishTier>();

            public GameObject Root { get; }
            public Text Feedback { get; }

            public WishPanel(RectTransform content, Action back, Action<PetBreed> toggle, Action makeWish, Action<int> focus,
                Action<bool> pull, Action bringHome, Action toggleChances, Action freeInstead)
            {
                Root = content.parent.gameObject;
                heading = Label("Wish Heading", content, "Pet Wish", 38, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one,
                    Vector2.zero, FontStyle.Bold);
                FitText(heading, 24, 38);
                PlaceFromTop(heading.rectTransform, 0, 0.72f, 8, 66);
                this.back = ActionButton("Wish back", content, 0.73f, 1, 0, 0, back, Mist, Ink);
                this.back.GetComponentInChildren<Text>().text = "Back";
                PlaceFromTop((RectTransform)this.back.transform, 0.73f, 1, 12, 66, 3, 3);
                SoftShapes.Pill(this.back.image);
                line = Label("Wish Line", content, "", 24, Secondary, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero,
                    FontStyle.Bold);
                FitText(line, 16, 24);
                PlaceFromTop(line.rectTransform, 0, 1, 70, 114);

                // The shortlist: up to 20 cards, five across.
                shortlist = Group("Wish Shortlist", content);
                for (var i = 0; i < MaxCards; i++)
                {
                    var index = i;
                    var column = i % Columns;
                    var top = GridTop + i / Columns * (CardHeight + CardGap);
                    var card = Box("Wish card " + i, shortlist, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                    PlaceFromTop(card, column / (float)Columns, (column + 1) / (float)Columns, top, top + CardHeight, 4, 4);
                    cardGrounds[i] = Surface(card, Color.white);
                    cardGrounds[i].raycastTarget = true;
                    SoftShapes.Radius(cardGrounds[i], Px(18));
                    var button = card.gameObject.AddComponent<Button>();
                    button.targetGraphic = cardGrounds[i];
                    button.colors = Pressable();
                    button.onClick.AddListener(Clicked);
                    button.onClick.AddListener(() => toggle(cardBreeds[index]));
                    card.gameObject.AddComponent<PressBounce>();
                    cardPictures[i] = Surface(Box("Picture", card, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero), Color.white);
                    PlaceFromTop(cardPictures[i].rectTransform, 0, 1, 6, 80, 8, 8);
                    cardPictures[i].preserveAspect = true;
                    cardNames[i] = Label("Name", card, "", 20, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero,
                        FontStyle.Bold);
                    FitText(cardNames[i], 13, 20);
                    PlaceFromTop(cardNames[i].rectTransform, 0, 1, 80, 106, 4, 4);
                    var chip = Box("Tier", card, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                    PlaceFromTop(chip, 0, 1, 108, 134, 12, 12);
                    cardChips[i] = Surface(chip, Sky);
                    SoftShapes.Pill(cardChips[i]);
                    cardTiers[i] = Label("Tier label", chip, "", 16, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero,
                        FontStyle.Bold);
                    FitText(cardTiers[i], 11, 16);
                    cardChecks[i] = IconAt("Picked", card, "Check", FernDeep, new Vector2(1, 1), new Vector2(-20, -20), 30);
                    cards[i] = button;
                }

                var buttonTop = GridTop + MaxCards / Columns * (CardHeight + CardGap) + 6;
                this.makeWish = BigButton("Make my wish", shortlist, makeWish, buttonTop, Coral, CoralEdge, 80);
                this.freeInstead = ActionButton("Wish free pet", shortlist, 0, 1, 0, 0, freeInstead, Color.clear, Fern);
                this.freeInstead.GetComponentInChildren<Text>().text = "Or adopt a free pet for now";
                PlaceFromTop((RectTransform)this.freeInstead.transform, 0, 1, 70, 114, 3, 3);

                // The wish page: stars and sparkles, the guarantees, the Wish list, two Wish buttons and the chances.
                home = Group("Wish Home", content);
                stars = Info("Stars", home, 126, 170, 28, Ink);
                guarantees = Info("Guarantees", home, 176, 250, 22, Secondary);
                wishList = Info("Wish list", home, 256, 300, 22, Secondary);
                var one = BigButton($"Wish · {PetWish.StarsPerPull} stars", home, () => pull(false), 320, Butter, WithAlpha(ShadowInk, 0.18f));
                oneLabel = one.GetComponentInChildren<Text>();
                oneLabel.color = ButterInk;
                BigButton($"Wish ×10 · {PetWish.StarsPerTenPulls} stars", home, () => pull(true), 432, Coral, CoralEdge);
                chancesButton = ActionButton("Wish chances", home, 0, 1, 0, 0, toggleChances, Color.clear, Fern);
                chancesLabel = chancesButton.GetComponentInChildren<Text>();
                PlaceFromTop((RectTransform)chancesButton.transform, 0, 1, 540, 590, 3, 3);
                chances = Info("Chances", home, 594, 740, 19, Secondary);
                chances.alignment = TextAnchor.UpperLeft;

                // The reveal: up to ten found pets, five across, with a line about the one in focus.
                reveal = Group("Wish Reveal", content);
                for (var i = 0; i < results.Length; i++)
                {
                    var index = i;
                    var column = i % ResultColumns;
                    var top = GridTop + i / ResultColumns * 170;
                    var tile = Box("Found " + i, reveal, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                    PlaceFromTop(tile, column / (float)ResultColumns, (column + 1) / (float)ResultColumns, top, top + 160, 4, 4);
                    resultGrounds[i] = Surface(tile, Color.white);
                    resultGrounds[i].raycastTarget = true;
                    SoftShapes.Radius(resultGrounds[i], Px(16));
                    var button = tile.gameObject.AddComponent<Button>();
                    button.targetGraphic = resultGrounds[i];
                    button.colors = Pressable();
                    button.onClick.AddListener(Clicked);
                    button.onClick.AddListener(() => focus(index));
                    resultPictures[i] = Surface(Box("Picture", tile, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero), Color.white);
                    PlaceFromTop(resultPictures[i].rectTransform, 0, 1, 6, 112, 6, 6);
                    resultPictures[i].preserveAspect = true;
                    resultTags[i] = Label("Tag", tile, "", 17, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero,
                        FontStyle.Bold);
                    FitText(resultTags[i], 11, 17);
                    PlaceFromTop(resultTags[i].rectTransform, 0, 1, 116, 152, 4, 4);
                    results[i] = button;
                }

                resultLine = Info("Found line", reveal, 470, 560, 24, Ink);
                this.bringHome = BigButton("Bring home", reveal, bringHome, 574, Coral, CoralEdge);
                bringHomeLabel = this.bringHome.GetComponentInChildren<Text>();
                wishAgain = ActionButton("Wish again", reveal, 0, 1, 0, 0, back, Color.clear, Fern);
                wishAgain.GetComponentInChildren<Text>().text = "Back to Pet Wish";
                PlaceFromTop((RectTransform)wishAgain.transform, 0, 1, 680, 730, 3, 3);

                Feedback = Info("Wish Feedback", content, 800, 856, 20, Ink);
                Root.SetActive(false);
            }

            private static RectTransform Group(string name, RectTransform content) =>
                Box(name, content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            private static Text Info(string name, RectTransform parent, float top, float bottom, int size, Color color)
            {
                var text = Label(name, parent, "", size, color, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                FitText(text, Math.Max(12, size - 8), size);
                PlaceFromTop(text.rectTransform, 0, 1, top, bottom, 4, 4);
                return text;
            }

            private static Button BigButton(string label, RectTransform parent, Action action, float top, Color background, Color edge,
                float height = 92)
            {
                var button = ActionButton(label, parent, 0, 1, 0, 0, action, background, Color.white);
                var text = button.GetComponentInChildren<Text>();
                text.text = label;
                SetRole(text, TextRole.Heading);
                FitText(text, 20, 32);
                PlaceFromTop((RectTransform)button.transform, 0, 1, top, top + height, 3, 3);
                SoftShapes.Pill(button.image);
                Chunky(button.gameObject, edge, 9);
                button.gameObject.AddComponent<PressBounce>();
                return button;
            }

            private void Only(RectTransform group)
            {
                shortlist.gameObject.SetActive(group == shortlist);
                home.gameObject.SetActive(group == home);
                reveal.gameObject.SetActive(group == reveal);
            }

            public void ShowShortlist(IReadOnlyList<BreedDefinition> pool, IReadOnlyList<PetBreed> picked, Func<PetBreed, Sprite> portrait,
                string counts, bool canAdoptFree)
            {
                Only(shortlist);
                heading.text = "Choose five to wish for";
                line.text = counts;
                line.gameObject.SetActive(!canAdoptFree || picked.Count > 0);
                freeInstead.gameObject.SetActive(canAdoptFree && picked.Count == 0);
                for (var i = 0; i < MaxCards; i++)
                {
                    var has = i < pool.Count;
                    cards[i].gameObject.SetActive(has);
                    if (!has)
                        continue;
                    var breed = pool[i].Breed;
                    var tier = PetWish.TierOf(breed) ?? WishTier.Rare;
                    var chosen = picked.Contains(breed);
                    cardBreeds[i] = breed;
                    cardPictures[i].sprite = portrait(breed);
                    cardPictures[i].enabled = cardPictures[i].sprite != null;
                    cardNames[i].text = BreedName(breed);
                    cardChips[i].color = TierTint(tier);
                    cardTiers[i].text = TierName(tier);
                    cardTiers[i].color = TileInk(TierTint(tier));
                    cardGrounds[i].color = chosen ? FernSoft : Color.white;
                    cardChecks[i].enabled = chosen;
                }

                var ready = picked.Count == PetWish.ShortlistSize;
                makeWish.interactable = ready;
                makeWish.image.color = ready ? Coral : Mist;
            }

            public void ShowHome(int starCount, int sparkles, int superWithin, int exoticWithin, string listed, string chanceText,
                int freeWishes)
            {
                // A free wish waiting turns the one-wish button into it; otherwise it costs stars.
                oneLabel.text = freeWishes > 0
                    ? (freeWishes > 1 ? $"Free wish · {freeWishes} waiting" : "Free wish today")
                    : $"Wish · {PetWish.StarsPerPull} stars";
                Only(home);
                heading.text = "Pet Wish";
                line.gameObject.SetActive(true);
                line.text = "Find a new cat or dog to love.";
                stars.text = $"{starCount} stars · {sparkles} Paw sparkles";
                guarantees.text = $"A Super premium in {superWithin} wishes at most. Exotic or better in {exoticWithin}.";
                wishList.text = "Wish list: " + listed;
                chancesLabel.text = chanceText == null ? "See the chances" : "Hide the chances";
                chances.text = chanceText ?? string.Empty;
            }

            public void ShowReveal(IReadOnlyList<WishResult> found, Func<WishResult, Sprite> portrait, string title, bool welcome)
            {
                Only(reveal);
                Feedback.text = string.Empty;
                tiers = found.Select(r => r.Tier).ToArray();
                heading.text = title;
                line.gameObject.SetActive(true);
                line.text = found.Count > 1 ? "Tap a pet to see it in the room." : TierName(found[0].Tier);
                wishAgain.gameObject.SetActive(!welcome);
                for (var i = 0; i < results.Length; i++)
                {
                    var has = i < found.Count;
                    results[i].gameObject.SetActive(has);
                    if (!has)
                        continue;
                    var result = found[i];
                    resultPictures[i].sprite = portrait(result);
                    resultPictures[i].enabled = resultPictures[i].sprite != null;
                    resultTags[i].text = result.IsNew ? "New!" : result.NewSkin.HasValue ? "New coat" : result.Sparkles > 0 ? $"+{result.Sparkles}" : TierName(result.Tier);
                    resultTags[i].color = TileInk(TierTint(result.Tier));
                }
            }

            public void ShowFocus(int index, string text, string bringLabel)
            {
                for (var i = 0; i < results.Length; i++)
                {
                    if (!results[i].gameObject.activeSelf)
                        continue;
                    resultGrounds[i].color = i == index ? TierTint(PetTierOf(i)) : Color.white;
                }

                resultLine.text = text;
                bringHome.gameObject.SetActive(bringLabel != null);
                if (bringLabel != null)
                    bringHomeLabel.text = bringLabel;
            }

            private WishTier PetTierOf(int index) => tiers.Length > index ? tiers[index] : WishTier.Rare;
        }
    }
}
