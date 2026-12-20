using System;
using System.Collections.Generic;
using BAIby.Application;
using BAIby.Simulation;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // Decor: the room's theme, in the nursery (saved on the baby) and in a pet's room (one theme for every pet room,
    // saved in the household), and in a cat's room what the cat wears. Premium themes and wear carry a small "Special"
    // chip while locked; tapping one previews it in the room with a calm line that a grown-up can get it in Grown-ups.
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
            decor.ShowWear(next, Owned);
            decor.Feedback.text = string.Empty;
        }

        // Steps the pet's coat through its breed's colours, then the palette coats the household won (saved at once).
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

            var coats = new List<PetCoat>();
            if (household.PetCatalog.TryGet(pet.Appearance.Breed, out var breed))
                coats.AddRange(breed.Coats);
            foreach (var palette in household.Palettes)
            {
                if (!coats.Contains(palette))
                    coats.Add(palette);
            }

            if (coats.Count < 2)
            {
                ShowTopHint(household.Palettes.Count == 0
                    ? "Rare golden presents can hold a colour palette for a brand new coat."
                    : $"{pet.Name} has just the one coat for now.", "Star", 5);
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

        private static string WearName(PetAccessory wear)
        {
            switch (wear)
            {
                case PetAccessory.None: return "Nothing";
                case PetAccessory.TankCastle: return "Tank castle";
                default: return wear.ToString();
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

        private static Color ThemeSwatch(NurseryTheme theme)
        {
            switch (theme)
            {
                case NurseryTheme.Peach: return new Color32(236, 188, 162, 255);
                case NurseryTheme.CloudNursery: return new Color32(198, 220, 238, 255);
                case NurseryTheme.Starlight: return new Color32(104, 108, 160, 255);
                case NurseryTheme.GoldenHour: return new Color32(240, 206, 140, 255);
                case NurseryTheme.TidepoolStudio: return new Color32(142, 194, 177, 255);
                case NurseryTheme.OrchardCottage: return new Color32(238, 188, 153, 255);
                case NurseryTheme.RainyReadingRoom: return new Color32(163, 174, 142, 255);
                default: return new Color32(165, 181, 159, 255);
            }
        }

        private sealed class DecorPanel
        {
            private const float CardHeight = 96;
            private const float CardsTop = 86;

            private readonly RectTransform tray;
            private readonly Text heading;
            private readonly ThemeChoice[] choices = new ThemeChoice[Themes.Length];
            private readonly GameObject wearRow;
            private readonly PictureCaption wearPicture;
            private readonly PictureCaption colourPicture;
            private readonly PictureCaption coatPicture;
            private readonly Button wear;

            public GameObject Root { get; }
            public Text Feedback { get; }

            // Draws a portrait of a look for the wear and coat buttons (set by the game once the pet stage exists).
            public Func<PetAppearance, Sprite> Portrait { get; set; }

            public DecorPanel(RectTransform content, Action close, Action<NurseryTheme> choose, Action<bool> cycleWear, Action cycleCoat)
            {
                tray = (RectTransform)content.parent;
                Root = tray.gameObject;
                heading = SheetHeading("Decor Heading", content, "Nursery decor", 360);
                PlaceFromTop(heading.rectTransform, 0, 0.72f, 12, 78);
                var done = SheetClose("Close decor", "Done", content, 360, close);
                PlaceFromTop((RectTransform)done.transform, 0.74f, 1, 12, 78, 3, 3);
                for (var i = 0; i < Themes.Length; i++)
                {
                    var theme = Themes[i];
                    var row = i / 3;
                    var column = i % 3;
                    choices[i] = new ThemeChoice(theme, content, () => choose(theme));
                    var top = CardsTop + row * (CardHeight + 8);
                    PlaceFromTop((RectTransform)choices[i].Button.transform, column / 3f, (column + 1) / 3f, top, top + CardHeight,
                        column == 0 ? 0 : 5, column == 2 ? 0 : 5);
                }

                // A cat's room adds what the cat wears: the item and its colour, each a soft button that steps on.
                var wearTop = CardsTop + ((Themes.Length + 2) / 3) * (CardHeight + 8);
                var rowBox = Box("Decor Wear Row", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(rowBox, 0, 1, wearTop, wearTop + 82);
                wearRow = rowBox.gameObject;
                // Each shows its choice as a picture: the pet wearing it, the colour as a swatch, the pet in its coat.
                wear = ActionButton("Pet wear", rowBox, 0, 0.34f, 0, 82, () => cycleWear(false), Mist, Ink);
                wearPicture = new PictureCaption(wear);
                var colour = ActionButton("Pet wear colour", rowBox, 0.34f, 0.67f, 0, 82, () => cycleWear(true), Mist, Ink);
                colourPicture = new PictureCaption(colour);
                // The coat: the breed's own colours and any palette coats from rare presents.
                var coat = ActionButton("Pet coat", rowBox, 0.67f, 1, 0, 82, cycleCoat, Mist, Ink);
                coatPicture = new PictureCaption(coat);

                Feedback = Label("Decor Feedback", content, "", 23, Muted, TextAnchor.MiddleLeft,
                    Vector2.zero, Vector2.one, Vector2.zero);
                FitText(Feedback, 16, 23);
                Layout(false);
                Root.SetActive(false);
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

            // Nursery: the themes. A pet's room: "Pet room decor", the themes and, for a cat, what it wears.
            public void Layout(bool pet, bool wears = false)
            {
                heading.text = pet ? "Pet room decor" : "Nursery decor";
                wearRow.SetActive(wears);
                var top = CardsTop + ((Themes.Length + 2) / 3) * (CardHeight + 8) + (wears ? 90 : 0);
                PlaceFromTop(Feedback.rectTransform, 0, 1, top, top + 62);
                var height = top + 66;
                tray.offsetMax = new Vector2(tray.offsetMax.x, tray.offsetMin.y + height + SheetChrome);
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
                var wearLocked = look.Accessory != PetAccessory.None &&
                    !owned.IsCosmeticUnlocked(CosmeticCatalog.PetWearId(look.Species, look.Accessory));
                var portrait = Portrait?.Invoke(look);
                wearPicture.Show(WearName(look.Accessory) + (wearLocked ? " · Special" : string.Empty), portrait, null);
                var colourLocked = !CosmeticCatalog.IsPetAccentUnlocked(owned, look.AccessoryAccent);
                colourPicture.Show(OutfitName(look.AccessoryAccent) + (colourLocked ? " · Special" : string.Empty), null,
                    AccentColor(look.AccessoryAccent));
                // The coat's picture leaves out what it wears, so the coat itself shows.
                coatPicture.Show(Drops.IsPaletteCoat(look.Coat) ? Drops.PaletteName(look.Coat) : CoatName(look.Breed, look.Coat),
                    Portrait?.Invoke(look.WithAccessory(PetAccessory.None)), null);
            }

            // A room theme card: a rounded colour preview, its name, and "Selected" with a sage outline when chosen, or a
            // small butter "Special" chip while its pack is not owned.
            private sealed class ThemeChoice
            {
                private readonly GameObject selected;
                private readonly GameObject selectedPill;
                private readonly Image card;
                private readonly GameObject special;

                public NurseryTheme Theme { get; }
                public Button Button { get; }

                public ThemeChoice(NurseryTheme theme, Transform parent, Action choose)
                {
                    Theme = theme;
                    var name = ThemeName(theme);
                    Button = ActionButton(name, parent, 0, 1, 0, 0, choose, Mist, Ink);
                    card = Button.image;
                    SoftShapes.Radius(card, Px(18));
                    var title = Button.GetComponentInChildren<Text>();
                    title.alignment = TextAnchor.MiddleLeft;
                    title.rectTransform.anchorMin = Vector2.zero;
                    title.rectTransform.anchorMax = new Vector2(1, 0);
                    title.rectTransform.offsetMin = new Vector2(12, 4);
                    title.rectTransform.offsetMax = new Vector2(-8, 38);
                    FitText(title, 14, 21);
                    var swatchArea = Box(name + " Color", Button.transform, Vector2.zero, Vector2.one,
                        new Vector2(10, 40), new Vector2(-10, -8));
                    SoftShapes.Radius(Surface(swatchArea, ThemeSwatch(theme)), Px(12));

                    var chip = Box(name + " Special", swatchArea, Vector2.one, Vector2.one, new Vector2(-78, -30), new Vector2(-4, -4));
                    SoftShapes.Pill(Surface(chip, Butter));
                    var chipLabel = Label(name + " Special Label", chip, "Special", 15, ButterInk, TextAnchor.MiddleCenter,
                        new Vector2(4, 0), Vector2.one, new Vector2(-4, 0), FontStyle.Bold);
                    FitText(chipLabel, 11, 15);
                    special = chip.gameObject;

                    // "Selected": a sage outline round the card and a white pill on the swatch.
                    var selection = Box(name + " Selected", Button.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                    SoftShapes.Outline(Surface(selection, Fern), Px(18));
                    var pill = Box(name + " Selected Pill", swatchArea, Vector2.zero, Vector2.zero, new Vector2(4, 4), new Vector2(88, 28));
                    SoftShapes.Pill(Surface(pill, Paper));
                    var label = Label(name + " Selection", pill, "Selected", 16, FernDeep, TextAnchor.MiddleCenter,
                        new Vector2(4, 0), Vector2.one, new Vector2(-4, 0), FontStyle.Bold);
                    FitText(label, 11, 16);
                    selected = selection.gameObject;
                    selectedPill = pill.gameObject;
                }

                // previewing: the card being tried in the room (a locked theme), drawn soft sage without "Selected".
                public void Show(bool isSelected, bool previewing, bool locked)
                {
                    selected.SetActive(isSelected);
                    selectedPill.SetActive(isSelected);
                    card.color = isSelected || previewing ? FernSoft : Mist;
                    special.SetActive(locked);
                }
            }
        }
    }
}
