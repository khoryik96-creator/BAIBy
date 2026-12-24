using System;
using System.Collections.Generic;
using System.Linq;
using BAIby.Application;
using BAIby.Simulation;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // Decor: the room's theme, in the nursery (saved on the baby) and in a pet's room (one theme for every pet room,
    // saved in the household), and in a cat's room what the cat wears. Premium themes and wear carry a small crown
    // while locked; tapping one previews it in the room with a calm line that a grown-up can get it in Grown-ups.
    // Nothing here opens a shop or names a price.
    public sealed partial class NurseryPreview
    {
        // Cards in the order they show: the free rooms, the room packs, then the Founder pack's room.
        private static readonly NurseryTheme[] Themes =
            { NurseryTheme.Sage, NurseryTheme.Peach, NurseryTheme.CloudNursery, NurseryTheme.Starlight, NurseryTheme.GoldenHour,
                NurseryTheme.RainyReadingRoom, NurseryTheme.OrchardCottage, NurseryTheme.TidepoolStudio };
        // What a cat can wear, in the order the Wear button cycles.
        // The wear a pet steps through, skipping what its species cannot have: a cat's or a dog's neck wear, a hamster's bow,
        // a fish's tank castle.
        private static readonly PetAccessory[] PetWearOrder =
            { PetAccessory.None, PetAccessory.Collar, PetAccessory.Bandana, PetAccessory.Bow, PetAccessory.TankCastle };

        private Button decorButton;
        private DecorPanel decor;
        // A locked theme or pet wear previewed in the room (not saved); the saved look comes back when Decor closes.
        private bool decorPreview;
        private PetAppearance petWearDraft;

        private bool DecorForPet => view == HouseholdView.PetRoom;

        private void OpenDecor()
        {
            if (DecorForPet)
            {
                petWearDraft = FindCompanion(petSlot)?.PetState?.Appearance;
                ShowPetPanel(PetPanel.Decor);
            }
            else
            {
                ShowPanel(NurseryPanel.Decor);
            }
        }

        private void CloseDecor()
        {
            if (DecorForPet)
                ShowPetPanel(PetPanel.Care);
            else
                ShowPanel(NurseryPanel.Care);
        }

        // Puts the saved theme (or the free default, for a refunded one) back after a preview.
        private void EndDecorPreview()
        {
            if (!decorPreview)
                return;
            decorPreview = false;
            if (DecorForPet)
            {
                ApplyPetRoomTheme();
                var pet = FindCompanion(petSlot)?.PetState;
                petWearDraft = pet?.Appearance;
                if (pet != null)
                    petStage.Show(ShownPet(pet.Appearance), household.PetCatalog, pet.Stage, IsSleepy(pet) || IsPoorly(pet), FurOf(petSlot));
            }
            else if (session?.State != null)
            {
                ApplyNurseryTheme(session.State.NurseryTheme);
            }
        }

        private void ChooseRoomTheme(NurseryTheme theme)
        {
            if (!CosmeticCatalog.IsUnlocked(Owned, theme))
            {
                // A preview only: the room shows the theme, and nothing is saved.
                decorPreview = true;
                nursery.SetTheme(theme);
                decor.UpdateSelection(DecorForPet ? household.PetRoomTheme : session.State.NurseryTheme, theme, Owned);
                decor.Feedback.text = CosmeticCatalog.LockedLine(CosmeticCatalog.PackFor(CosmeticCatalog.RoomId(theme)));
                return;
            }

            try
            {
                if (DecorForPet)
                    household.SetPetRoomTheme(theme);
                else
                    session.SetNurseryTheme(theme, Owned);
            }
            catch (Exception error)
            {
                ReportFailure(error, "The decor couldn't be saved. Please try again.");
                return;
            }

            decorPreview = false;
            if (DecorForPet)
                ApplyPetRoomTheme();
            else
                ApplyNurseryTheme(session.State.NurseryTheme);
        }

        // The nursery shows the baby's saved theme, or Sage while a premium theme's pack is not owned.
        private void ApplyNurseryTheme(NurseryTheme theme)
        {
            nursery.SetTheme(ShownTheme(theme));
            decor.UpdateSelection(theme, theme, Owned);
        }

        private void ApplyPetRoomTheme()
        {
            if (household == null)
                return;
            nursery.SetTheme(ShownTheme(household.PetRoomTheme));
            decor.UpdateSelection(household.PetRoomTheme, household.PetRoomTheme, Owned);
        }

        // Steps what the pet wears (None, Collar, Bandana, Bow, or a fish's tank castle) or its colour. An open item is saved
        // at once; a locked one is previewed on the pet with the calm line, and the next tap carries on from it.
        private void CyclePetWear(bool colour)
        {
            var companion = FindCompanion(petSlot);
            var pet = companion?.PetState;
            if (pet == null)
                return;
            if (!StreetCats.HasWear(pet.Breed))
            {
                ShowTopHint($"Nothing is drawn for {pet.Name} to wear yet.", "Star", 4);
                return;
            }

            var draft = petWearDraft ?? pet.Appearance;
            var next = colour ? NextAccent(draft) : NextWear(draft, household.PetCatalog);
            petWearDraft = next;
            var locked = CosmeticCatalog.LockedPack(next, Owned);
            if (locked != null)
            {
                decorPreview = true;
                petStage.Show(next, household.PetCatalog, pet.Stage, IsSleepy(pet) || IsPoorly(pet), FurOf(petSlot));
                petStage.FaceYou();
                decor.ShowWear(next, Owned);
                decor.Feedback.text = CosmeticCatalog.LockedLine(locked);
                return;
            }

            try
            {
                household.SetPetAppearance(petSlot, next);
            }
            catch (Exception error)
            {
                ReportFailure(error, "That couldn't be saved. Please try again.");
                return;
            }

            decorPreview = false;
            petStage.Show(ShownPet(next), household.PetCatalog, pet.Stage, IsSleepy(pet) || IsPoorly(pet), FurOf(petSlot));
            petStage.FaceYou();
            decor.ShowWear(next, Owned);
            decor.Feedback.text = string.Empty;
        }

        // Steps the pet's coat through the ones it can change into (saved at once): its breed's, for a Wish pet the ones
        // unlocked so far, then the palette coats the household won.
        private void CyclePetCoat()
        {
            var pet = FindCompanion(petSlot)?.PetState;
            if (pet == null)
                return;
            // A street cat's coat is who it is (Oyen, Susu ...), so it keeps it.
            if (pet.Breed == PetBreed.StreetCat)
            {
                ShowTopHint($"{pet.Name} is one of a kind: a street cat keeps the coat it came with.", "Star", 5);
                return;
            }

            var coats = household.CoatChoices(petSlot).ToList();
            if (coats.Count < 2)
            {
                ShowTopHint(NextCoatLine(pet.Breed), "Star", 6);
                return;
            }

            var next = pet.Appearance.WithCoat(coats[(coats.IndexOf(pet.Appearance.Coat) + 1) % coats.Count]);
            try
            {
                household.SetPetAppearance(petSlot, next);
            }
            catch (Exception error)
            {
                ReportFailure(error, "That couldn't be saved. Please try again.");
                return;
            }

            petWearDraft = next;
            decorPreview = false;
            petStage.Show(ShownPet(next), household.PetCatalog, pet.Stage, IsSleepy(pet) || IsPoorly(pet), FurOf(petSlot));
            decor.ShowWear(next, Owned);
            decor.Feedback.text = string.Empty;
            if (Drops.IsPaletteCoat(next.Coat))
                ShowTopHint($"{Drops.PaletteName(next.Coat)}: a palette coat from a rare present!", "Star", 4);
        }

        // Where a pet with only one coat finds another: a Wish pet by finding it again, the others in a rare present.
        private string NextCoatLine(PetBreed breed)
        {
            var definition = household.PetCatalog.Get(breed);
            var open = household.CoatsFor(breed).Count;
            if (!household.IsWishOnly(breed) || open >= definition.Coats.Count)
                return "Rare golden presents can hold a colour palette for a brand new coat.";
            var left = PetWish.CopiesToNextSkin(household.Wish, definition);
            return left == 0
                ? "Find this pet in Pet Wish to earn new coats for it."
                : $"Find this pet {(left == 1 ? "once more" : $"{left} more times")} in Pet Wish for its {CoatName(breed, definition.Coats[open])} coat.";
        }

        private static PetAppearance NextWear(PetAppearance look, PetCatalog catalog)
        {
            var species = catalog.Get(look.Species);
            var at = Array.IndexOf(PetWearOrder, look.Accessory);
            for (var step = 1; step <= PetWearOrder.Length; step++)
            {
                var wear = PetWearOrder[(at + step + PetWearOrder.Length) % PetWearOrder.Length];
                if (species.Offers(wear))
                    return look.WithAccessory(wear);
            }

            return look;
        }

        // The free colours, then the pet pack's.
        private PetAppearance NextAccent(PetAppearance look)
        {
            var colours = AccentChoices();
            var at = Array.IndexOf(colours, look.AccessoryAccent);
            return look.WithAccessoryAccent(colours[(at + 1) % colours.Length]);
        }

        // The free colours, the pet pack's, then the Star Shop colours the household bought.
        private Outfit[] AccentChoices()
        {
            var colours = new List<Outfit>(CosmeticCatalog.FreeAccents);
            colours.AddRange(CosmeticCatalog.PackAccents);
            foreach (var item in StarShop.Items)
            {
                if (item.Kind == ShopKind.PetColour && household != null && household.OwnsShopItem(item.Id))
                    colours.Add(item.Look);
            }

            return colours.ToArray();
        }

        private static string WearName(PetAppearance look)
        {
            switch (look.Accessory)
            {
                case PetAccessory.None: return look.Species == Species.Fish ? "No castle" : "Nothing on";
                case PetAccessory.TankCastle: return "Tank castle";
                default: return PetTrips.Name(look.Accessory);
            }
        }

        private static string ThemeName(NurseryTheme theme)
        {
            switch (theme)
            {
                case NurseryTheme.CloudNursery: return "Cloud nursery";
                case NurseryTheme.GoldenHour: return "Golden hour";
                case NurseryTheme.TidepoolStudio: return "Tidepool studio";
                case NurseryTheme.OrchardCottage: return "Orchard cottage";
                case NurseryTheme.RainyReadingRoom: return "Rainy reading room";
                default: return theme.ToString();
            }
        }

        // A room theme's picture card (tools/ui/render_room_cards.py), cropped from its backdrop.
        private static Sprite ThemeCard(NurseryTheme theme)
        {
            if (!ThemeCards.TryGetValue(theme, out var sprite))
                ThemeCards[theme] = sprite = Resources.Load<Sprite>("BAIby/UI/Rooms/" + theme);
            return sprite;
        }

        private static readonly Dictionary<NurseryTheme, Sprite> ThemeCards = new Dictionary<NurseryTheme, Sprite>();

        // The rooms to choose from, each as a picture of it; in a pet's room, what it wears too.
        private sealed class DecorPanel
        {
            private const int Columns = 4;
            private const float CardHeight = 176;
            private const float CardStep = CardHeight + 38;
            private const float CardsTop = 112;
            private const float WearHeight = 148;

            private readonly RectTransform content;
            private readonly Text heading;
            private readonly ThemeChoice[] choices = new ThemeChoice[Themes.Length];
            private readonly GameObject wearRow;
            private readonly PictureCaption wearPicture;
            private readonly PictureCaption colourPicture;
            private readonly PictureCaption coatPicture;

            public GameObject Root { get; }
            public Text Feedback { get; }

            // Draws a portrait of a look for the wear and coat buttons (set by the game once the pet stage exists).
            public Func<PetAppearance, Sprite> Portrait { get; set; }

            public DecorPanel(RectTransform content, Action close, Action<NurseryTheme> choose, Action<bool> cycleWear, Action cycleCoat)
            {
                this.content = content;
                Root = content.parent.gameObject;
                heading = SheetTitle("Decor Heading", content, "Nursery decor", "Close decor", close).Title;
                for (var i = 0; i < Themes.Length; i++)
                {
                    var theme = Themes[i];
                    var column = i % Columns;
                    choices[i] = new ThemeChoice(theme, content, () => choose(theme));
                    var top = CardsTop + i / Columns * CardStep;
                    PlaceFromTop((RectTransform)choices[i].Button.transform, column / (float)Columns, (column + 1f) / Columns, top,
                        top + CardHeight, column == 0 ? 3 : 7, column == Columns - 1 ? 3 : 7);
                }

                // What the pet wears, its colour and its coat: each a picture of the choice that steps on.
                var wearTop = CardsTop + (Themes.Length + Columns - 1) / Columns * CardStep;
                var rowBox = Box("Decor Wear Row", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(rowBox, 0, 1, wearTop, wearTop + WearHeight);
                wearRow = rowBox.gameObject;
                wearPicture = Step("Pet wear", rowBox, 0, () => cycleWear(false));
                colourPicture = Step("Pet wear colour", rowBox, 1, () => cycleWear(true));
                // The coat: the breed's own colours and any palette coats from rare presents.
                coatPicture = Step("Pet coat", rowBox, 2, cycleCoat);
                Feedback = SheetNote("Decor Feedback", content, 0, 60);
                Layout(false);
                Root.SetActive(false);
            }

            private static PictureCaption Step(string name, RectTransform row, int column, Action action)
            {
                var button = ActionButton(name, row, column / 3f, (column + 1) / 3f, 0, WearHeight, action, Paper, Ink);
                var rect = (RectTransform)button.transform;
                rect.offsetMin = new Vector2(column == 0 ? 3 : 8, 0);
                rect.offsetMax = new Vector2(column == 2 ? -3 : -8, WearHeight);
                SoftShapes.Radius(button.image, Px(18));
                return new PictureCaption(button);
            }

            public Button ChoiceFor(NurseryTheme theme)
            {
                foreach (var choice in choices)
                {
                    if (choice.Theme == theme)
                        return choice.Button;
                }

                return choices[0].Button;
            }

            // Nursery: the themes. A pet's room: "Pet room decor", the themes and, for a pet that can wear things, what it wears.
            public void Layout(bool pet, bool wears = false)
            {
                heading.text = pet ? "Pet room decor" : "Nursery decor";
                wearRow.SetActive(wears);
                var top = CardsTop + (Themes.Length + Columns - 1) / Columns * CardStep + (wears ? WearHeight + 18 : 0);
                PlaceFromTop(Feedback.rectTransform, 0, 1, top - 6, top + 50, 4, 4);
                SetSheetHeight(content, top + 50);
            }

            // saved is the saved theme (its card says Selected); shown is the one in the room, which a preview changes.
            public void UpdateSelection(NurseryTheme saved, NurseryTheme shown, IEntitlements owned)
            {
                foreach (var choice in choices)
                    choice.Show(choice.Theme == saved, choice.Theme == shown && shown != saved,
                        !CosmeticCatalog.IsUnlocked(owned, choice.Theme));
                Feedback.text = string.Empty;
            }

            public void ShowWear(PetAppearance look, IEntitlements owned)
            {
                if (look == null)
                    return;
                var wearLocked = look.Accessory != PetAccessory.None && !PetTrips.IsPresent(look.Accessory) &&
                    !owned.IsCosmeticUnlocked(CosmeticCatalog.PetWearId(look.Species, look.Accessory));
                var portrait = Portrait?.Invoke(look);
                wearPicture.Show(WearName(look), portrait, null, wearLocked);
                var colourLocked = !CosmeticCatalog.IsPetAccentUnlocked(owned, look.AccessoryAccent);
                colourPicture.Show(OutfitName(look.AccessoryAccent), null, AccentColor(look.AccessoryAccent), colourLocked);
                // The coat's picture leaves out what it wears, so the coat itself shows.
                var coat = Drops.IsPaletteCoat(look.Coat) ? Drops.PaletteName(look.Coat) : CoatName(look.Breed, look.Coat);
                coatPicture.Show(Drops.IsPaletteCoat(look.Coat) || coat.Contains(' ') ? coat : coat + " coat",
                    Portrait?.Invoke(look.WithAccessory(PetAccessory.None)), null);
            }

            // A room as a picture with its name. The chosen one is yellow and says Selected; one whose pack is not owned
            // carries a crown.
            private sealed class ThemeChoice
            {
                private readonly GameObject selectedPill;
                private readonly GameObject special;

                public NurseryTheme Theme { get; }
                public Button Button { get; }

                public ThemeChoice(NurseryTheme theme, Transform parent, Action choose)
                {
                    Theme = theme;
                    var name = ThemeName(theme);
                    Button = ActionButton(name, parent, 0, 1, 0, 0, choose, Paper, Ink);
                    SoftShapes.Radius(Button.image, Px(18));
                    var title = Button.GetComponentInChildren<Text>();
                    // The one name too long for its card.
                    if (theme == NurseryTheme.RainyReadingRoom)
                        title.text = "Rainy room";
                    title.rectTransform.anchorMax = new Vector2(1, 0);
                    title.rectTransform.offsetMin = new Vector2(6, 10);
                    title.rectTransform.offsetMax = new Vector2(-6, 68);
                    title.lineSpacing = 0.8f;
                    FitText(title, 20, 25);
                    var frame = Box(name + " Picture", Button.transform, Vector2.zero, Vector2.one, new Vector2(10, 70), new Vector2(-10, -10));
                    var picture = Surface(frame, Color.white);
                    picture.sprite = ThemeCard(theme);
                    picture.enabled = picture.sprite != null;

                    special = CrownMark(name + " Special", Button.transform, name + " Special Label");
                    var chosen = Tag(name + " Selected Pill", Button.transform, name + " Selection");
                    ShowTag(chosen, "Selected", Fern);
                    selectedPill = chosen.Ground.gameObject;
                }

                // previewing: the card being tried in the room (a locked theme).
                public void Show(bool isSelected, bool previewing, bool locked)
                {
                    selectedPill.SetActive(isSelected);
                    Button.image.color = isSelected ? Honey : previewing ? Butter : Paper;
                    special.SetActive(locked && !isSelected);
                }
            }
        }
    }
}
