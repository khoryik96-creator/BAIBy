using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using BAIby.Application;
using BAIby.Simulation;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // Style → Clothes in a pet's room: what the pet can wear, each as a picture of this very pet wearing it, the colours it
    // comes in, and the pet's coat. A tap puts it on and saves it; a piece or colour from a pack the household doesn't have
    // carries a crown and is only tried on. Nothing here opens a shop or names a price.
    public sealed partial class NurseryPreview
    {
        private Button petClothesButton;
        private ClothesPanel clothesPanel;
        // A piece or colour being tried on (decorPreview): not saved, and off again when the sheet closes.
        private PetAppearance petWearDraft;

        // Hamsters and fish have one thing each; a street cat has nothing drawn for it yet, but the presents from trips fit it.
        private void OpenClothes()
        {
            var pet = FindCompanion(petSlot)?.PetState;
            if (pet == null)
                return;
            if (StreetCats.HasWear(pet.Breed))
            {
                ShowPetPanel(PetPanel.Clothes);
                // What it has on shows only from the front.
                petStage.FaceYou();
            }
            else if (TripTileShown)
                ShowTopHint($"No clothes for {pet.Name} yet, but trip presents fit!", "Present", 6, OpenPresents);
            else
                ShowTopHint($"Nothing is drawn for {pet.Name} to wear yet.", "Collar", 5);
        }

        // On the tile and over the sheet: a fish's castle is no clothes.
        private static string ClothesTitle(Species species) => species == Species.Fish ? "Castle" : "Clothes";

        private void ShowClothes(PetState pet)
        {
            petWearDraft = pet.Appearance;
            clothesPanel.Show(pet.Appearance);
        }

        private void ChooseWear(PetAccessory accessory) => TryOn(look => look.WithAccessory(accessory));

        private void ChooseWearColour(Outfit colour) => TryOn(look => look.WithAccessoryAccent(colour));

        // An open choice is saved at once; a locked one is tried on with the calm line, and the next tap carries on from it.
        private void TryOn(Func<PetAppearance, PetAppearance> change)
        {
            var pet = FindCompanion(petSlot)?.PetState;
            if (pet == null)
                return;

            var next = change(petWearDraft ?? pet.Appearance);
            var locked = CosmeticCatalog.LockedPack(next, Owned);
            if (locked == null && !SaveLook(next))
                return;

            petWearDraft = next;
            decorPreview = locked != null;
            petStage.Show(locked != null ? next : ShownPet(next), household.PetCatalog, pet.Stage, IsSleepy(pet) || IsPoorly(pet), FurOf(petSlot));
            petStage.FaceYou();
            clothesPanel.Show(next);
            clothesPanel.Feedback.text = locked == null ? string.Empty : CosmeticCatalog.LockedLine(locked);
        }

        private bool SaveLook(PetAppearance next)
        {
            try
            {
                household.SetPetAppearance(petSlot, next);
                return true;
            }
            catch (Exception error)
            {
                ReportFailure(error, "That couldn't be saved. Please try again.");
                return false;
            }
        }

        // Steps the pet's coat through the ones it can change into (saved at once): its breed's, for a Wish pet the ones
        // unlocked so far, then the palette coats the household won. Once a shiny one of its breed was met the round goes on
        // through the same coats with glitter.
        private void CyclePetCoat()
        {
            var pet = FindCompanion(petSlot)?.PetState;
            if (pet == null)
                return;

            var coats = household.CoatChoices(petSlot).ToList();
            var shines = household.CanShine(petSlot);
            if (coats.Count < 2 && !shines)
            {
                ShowTopHint(NextCoatLine(pet.Breed), "Star", 6);
                return;
            }

            var at = coats.IndexOf(pet.Appearance.Coat) + 1;
            var next = pet.Appearance.WithCoat(coats[at % coats.Count]);
            if (at == coats.Count && shines)
                next = next.WithShiny(!pet.Appearance.IsShiny);
            if (!SaveLook(next))
                return;

            petWearDraft = next;
            decorPreview = false;
            petStage.Show(ShownPet(next), household.PetCatalog, pet.Stage, IsSleepy(pet) || IsPoorly(pet), FurOf(petSlot));
            petStage.FaceYou();
            clothesPanel.Show(next);
            clothesPanel.Feedback.text = string.Empty;
            if (next.IsShiny && !pet.Appearance.IsShiny)
                ShowTopHint("Shiny! A friend at the garden gate brought the glitter.", "Twinkle", 4);
            else if (Drops.IsPaletteCoat(next.Coat))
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

        // The parts of a portrait a card shows: a pet's head and neck, where its clothes are, or all of a fish.
        private Rect HeadAndNeck(Sprite portrait)
        {
            var (box, head, _) = petStage.PortraitBox(portrait);
            var height = box.height * 0.74f;
            return new Rect(head - 0.01f, box.yMax - height, 0.02f, height * 1.03f);
        }

        private Rect WholePet(Sprite portrait) => petStage.PortraitBox(portrait).Box;

        // Cards of the pet in each piece, a row of colours under them, and its coat.
        private sealed class ClothesPanel
        {
            private const float CardsTop = 112, CardHeight = 90 * PxUnits, ColoursTop = CardsTop + CardHeight + 24;
            private const float DotHeight = 46 * PxUnits, CoatHeight = 48 * PxUnits, Across = 10 * PxUnits;
            // More colours than this take two rows.
            private const int DotsInRow = 8;

            private readonly NurseryPreview game;
            private readonly RectTransform content;
            private readonly Text heading;
            private readonly List<Piece> pieces = new List<Piece>();
            private readonly List<Dot> dots = new List<Dot>();
            private readonly Button coat;
            private readonly Image coatFace;
            private readonly Glitter glitter;
            // The pictures being drawn, and the pet they are of.
            private Coroutine drawing;
            private (Species, PetBreed)? drawn;

            public GameObject Root { get; }
            public Button Close { get; }
            public Text Feedback { get; }

            public ClothesPanel(NurseryPreview game)
            {
                this.game = game;
                content = game.Tray("Clothes Panel", false, 500);
                Root = content.parent.gameObject;
                (heading, Close) = SheetTitle("Clothes Heading", content, "Clothes", "Close clothes", () => game.ShowPetPanel(PetPanel.Care));
                foreach (var wear in PetWearOrder)
                    pieces.Add(new Piece(wear, content, () => game.ChooseWear(wear)));
                foreach (var colour in AllAccents())
                    dots.Add(new Dot(colour, content, () => game.ChooseWearColour(colour)));

                coat = ActionButton("Pet coat", content, 0, 1, 0, 0, game.CyclePetCoat, Paper, Ink);
                SoftShapes.Radius(coat.image, Px(16));
                var name = coat.GetComponentInChildren<Text>();
                name.rectTransform.offsetMin = new Vector2(Px(58), 0);
                name.rectTransform.offsetMax = new Vector2(-Px(58), 0);
                FitText(name, 24, 30);
                coatFace = Surface(Box("Pet coat Picture", coat.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f),
                    new Vector2(Px(10), -Px(20)), new Vector2(Px(50), Px(20))), Color.white);
                coatFace.preserveAspect = true;
                glitter = coatFace.gameObject.AddComponent<Glitter>();
                IconAt("Swap", coat.transform, "Swap", Ink, new Vector2(1, 0.5f), new Vector2(-Px(28), 0), Px(22));
                Feedback = SheetNote("Clothes Feedback", content, 0, 60);
                Root.SetActive(false);
            }

            // Every colour there is, free ones first; one from the Star Shop shows once it is the household's.
            private static IEnumerable<Outfit> AllAccents() => CosmeticCatalog.FreeAccents.Concat(CosmeticCatalog.PackAccents)
                .Concat(StarShop.Items.Where(item => item.Kind == ShopKind.PetColour).Select(item => item.Look));

            public void Show(PetAppearance look)
            {
                if (look == null)
                    return;

                heading.text = ClothesTitle(look.Species);
                var species = game.household.PetCatalog.Get(look.Species);
                var offered = pieces.Where(piece => species.Offers(piece.Wear)).ToList();
                foreach (var piece in pieces)
                    piece.Button.gameObject.SetActive(offered.Contains(piece));
                for (var i = 0; i < offered.Count; i++)
                {
                    var piece = offered[i];
                    InRow((RectTransform)piece.Button.transform, i, Math.Max(offered.Count, 3), offered.Count, CardsTop, CardHeight);
                    var worn = look.WithAccessory(piece.Wear);
                    piece.Show(WearName(worn), look.Accessory == piece.Wear, piece.Wear != PetAccessory.None &&
                            !game.Owned.IsCosmeticUnlocked(CosmeticCatalog.PetWearId(look.Species, piece.Wear)));
                }

                // The castle comes as it is.
                var colours = look.Species == Species.Fish ? new Outfit[0] : game.AccentChoices();
                var open = dots.Where(dot => Array.IndexOf(colours, dot.Colour) >= 0).ToList();
                foreach (var dot in dots)
                    dot.Button.gameObject.SetActive(open.Contains(dot));
                var columns = Math.Max(1, open.Count > DotsInRow ? (open.Count + 1) / 2 : open.Count);
                for (var i = 0; i < open.Count; i++)
                {
                    var row = i / columns;
                    InRow((RectTransform)open[i].Button.transform, i % columns, Math.Max(columns, 7), Math.Min(columns, open.Count - row * columns),
                        ColoursTop + row * (DotHeight + 6), DotHeight);
                    open[i].Show(look.AccessoryAccent == open[i].Colour, !CosmeticCatalog.IsPetAccentUnlocked(game.Owned, open[i].Colour));
                }

                var top = ColoursTop + (open.Count == 0 ? 0 : (open.Count + columns - 1) / columns * (DotHeight + 6) + 14);
                PlaceFromTop((RectTransform)coat.transform, 0, 1, top, top + CoatHeight, 3, 3);
                var coatName = CoatName(look.Breed, look.Coat);
                glitter.Shown = look.IsShiny;
                coat.GetComponentInChildren<Text>().text = look.IsShiny ? coatName + ", shiny" : Drops.IsPaletteCoat(look.Coat) || coatName.Contains(' ') ? coatName : coatName + " coat";
                top += CoatHeight + 8;
                PlaceFromTop(Feedback.rectTransform, 0, 1, top, top + 70, 4, 4);
                SetSheetHeight(content, top + 70);

                // Another pet's pictures don't stay while this one's are drawn; the same pet's do, in its last coat.
                if (drawn != (look.Species, look.Breed))
                {
                    coatFace.enabled = false;
                    foreach (var piece in pieces)
                        piece.Draw(null, null);
                }

                drawn = (look.Species, look.Breed);
                if (drawing != null)
                    game.StopCoroutine(drawing);
                drawing = game.StartCoroutine(DrawPictures(look, offered));
            }

            // The coat's picture, then one of each thing to wear. Those made before show at once; a new one takes a frame of
            // its own, as five together held the game up.
            private IEnumerator DrawPictures(PetAppearance look, List<Piece> offered)
            {
                var stage = game.FindCompanion(game.petSlot)?.PetState?.Stage ?? PetStage.Young;
                // It leaves out what the pet wears, so the coat itself shows.
                var bare = look.WithAccessory(PetAccessory.None);
                if (!Ready(bare, stage))
                    yield return null;
                coatFace.sprite = game.WearPortrait(bare, stage);
                coatFace.enabled = coatFace.sprite != null;
                foreach (var piece in offered)
                {
                    if (piece.Wear == PetAccessory.TankCastle)
                    {
                        piece.Draw(game.petStage.TankCastle, CastlePart);
                        continue;
                    }

                    var worn = look.WithAccessory(piece.Wear);
                    if (!Ready(worn, stage))
                        yield return null;
                    piece.Draw(game.WearPortrait(worn, stage), look.Species == Species.Fish ? (Func<Sprite, Rect>)game.WholePet : game.HeadAndNeck);
                }

                drawing = null;
            }

            private bool Ready(PetAppearance look, PetStage stage) => game.petStage.HasPortrait(look, game.household.PetCatalog, stage);

            // Where the castle stands in the tank's picture.
            private static Rect CastlePart(Sprite tank) => new Rect(0.12f, 0.11f, 0.275f, 0.43f);

            // One of `count` things in the middle of a row with room for `columns`.
            private static void InRow(RectTransform rect, int index, int columns, int count, float top, float height)
            {
                var column = index + (columns - count) / 2f;
                var step = (Across - 6) / columns;
                PlaceFromTop(rect, column / columns, (column + 1) / columns, top, top + height, 3 + column * step, 3 + (columns - 1 - column) * step);
            }

            private sealed class Piece
            {
                private const float NameHeight = 44, Rim = 7;

                private readonly Image picture;
                private readonly PictureShape shape;
                private readonly GameObject crown;

                public PetAccessory Wear { get; }
                public Button Button { get; }

                public Piece(PetAccessory wear, Transform parent, Action choose)
                {
                    Wear = wear;
                    Button = ActionButton("Pet wear " + wear, parent, 0, 1, 0, 0, choose, Paper, Ink);
                    SoftShapes.Radius(Button.image, Px(18));
                    var name = Button.GetComponentInChildren<Text>();
                    name.rectTransform.anchorMax = new Vector2(1, 0);
                    name.rectTransform.offsetMin = new Vector2(12, 10);
                    name.rectTransform.offsetMax = new Vector2(-12, NameHeight);
                    FitText(name, 18, 26);
                    picture = Surface(Box(Button.name + " Picture", Button.transform, Vector2.zero, Vector2.one, new Vector2(Rim, NameHeight + 2),
                        new Vector2(-Rim, -Rim)), Color.white);
                    shape = picture.gameObject.AddComponent<PictureShape>();
                    crown = CrownMark(Button.name + " Special", Button.transform, Button.name + " Special Label");
                }

                // The part of a picture that matters, as large as the card allows.
                public void Draw(Sprite sprite, Func<Sprite, Rect> partOf)
                {
                    picture.sprite = sprite;
                    picture.enabled = sprite != null;
                    if (sprite == null)
                        return;
                    var part = partOf(sprite);
                    var size = sprite.rect.size;
                    var card = picture.rectTransform.rect.size;
                    var scale = Mathf.Max(part.width * size.x / card.x, part.height * size.y / card.y);
                    var shown = new Vector2(card.x * scale / size.x, card.y * scale / size.y);
                    shape.Slide(Px(12), new Rect(part.center.x - shown.x / 2, part.yMax - shown.y, shown.x, shown.y));
                }

                public void Show(string name, bool on, bool locked)
                {
                    Button.GetComponentInChildren<Text>().text = name;
                    Button.image.color = on ? Honey : Paper;
                    crown.SetActive(locked);
                }
            }

            private sealed class Dot
            {
                private readonly Image tick;
                private readonly GameObject crown;

                public Outfit Colour { get; }
                public Button Button { get; }

                public Dot(Outfit colour, Transform parent, Action choose)
                {
                    Colour = colour;
                    Button = ActionButton("Pet wear colour " + colour, parent, 0, 1, 0, 0, choose, Color.clear, Ink);
                    var name = Button.GetComponentInChildren<Text>();
                    name.text = OutfitName(colour);
                    name.enabled = false;
                    var half = Px(19);
                    var disc = Surface(Box("Colour", Button.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-half, -half),
                        new Vector2(half, half)), AccentColor(colour));
                    SoftShapes.Disc(disc);
                    Edge(disc);
                    tick = ChosenMark("Chosen", disc.transform, Px(18));
                    crown = CrownMark(Button.name + " Special", disc.transform, Button.name + " Special Label");
                }

                public void Show(bool on, bool locked)
                {
                    tick.gameObject.SetActive(on);
                    crown.SetActive(locked);
                }
            }
        }
    }
}
