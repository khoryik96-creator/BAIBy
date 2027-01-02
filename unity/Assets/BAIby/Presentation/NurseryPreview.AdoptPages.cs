using System;
using System.Collections.Generic;
using BAIby.Simulation;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // The adoption sheets under the room; the flow is in NurseryPreview.Adopt.cs. A baby or a pet, which kind of pet, its breed
    // and coat while the pet itself stands in the room above, then its name. Every choice is a picture of who it is.
    public sealed partial class NurseryPreview
    {
        // The game's name in toy blocks, over the room until someone lives there.
        private sealed class Logo
        {
            private const float Block = 108;
            private const float Step = 116;

            public RectTransform Root { get; }

            public Logo(Transform parent)
            {
                var blocks = new[]
                {
                    (Letter: "B", Colour: Berry, Tilt: -6f, Lift: 0f), (Letter: "A", Colour: Honey, Tilt: 4f, Lift: 8f),
                    (Letter: "I", Colour: Honey, Tilt: -3f, Lift: -3f), (Letter: "b", Colour: Fern, Tilt: 6f, Lift: 5f),
                    (Letter: "y", Colour: Azure, Tilt: -5f, Lift: -1f),
                };
                var half = (Step * (blocks.Length - 1) + Block) / 2;
                Root = Box("Logo", parent, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-half, -HeaderTop - Block - 20),
                    new Vector2(half, -HeaderTop));
                Root.pivot = new Vector2(0.5f, 1);
                Root.anchoredPosition = new Vector2(0, -HeaderTop);
                for (var i = 0; i < blocks.Length; i++)
                {
                    var block = blocks[i];
                    var middle = new Vector2(Step * (i - (blocks.Length - 1) / 2f), block.Lift);
                    var root = Box("Block " + block.Letter, Root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                        middle - new Vector2(Block, Block) / 2, middle + new Vector2(Block, Block) / 2);
                    root.localRotation = Quaternion.Euler(0, 0, block.Tilt);
                    var face = Surface(root, block.Colour);
                    SoftShapes.Radius(face, Px(15));
                    Sticker(face, 3.5f, 5);
                    Label("Letter", root, block.Letter, 84, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero,
                        FontStyle.Bold);
                }
            }

            // Smaller in a short desktop window, to leave the baby its room.
            public void Fit(float height) =>
                Root.localScale = Vector3.one * Mathf.Lerp(0.62f, 1, Mathf.InverseLerp(1120, 1400, height));
        }

        // "Who's joining your home?" as two big cards: a baby, or a pet.
        private sealed class ChoicePanel
        {
            public const float Height = CardsTop + CardHeight + 46;
            private const float CardsTop = 98;
            private const float CardHeight = 356;
            private const float PictureHeight = 198;

            private readonly Text heading;
            private readonly Button back;
            private readonly Text babyDetail;
            private readonly Text petDetail;
            private readonly Image[] pets = new Image[3];
            private bool drawn;

            public GameObject Root { get; }
            public Button Baby { get; }
            public Button Pet { get; }
            public Text Feedback { get; }

            public ChoicePanel(RectTransform content, Action backToHome, Action baby, Action pet)
            {
                Root = content.parent.gameObject;
                (heading, back) = SheetTitle("Choice Heading", content, "Who's joining your home?", "Choice back to home", backToHome);

                RectTransform stage;
                (Baby, babyDetail, stage) = Card("Adopt a baby", "A baby", content, 0, baby, FernSoft);
                var newborn = Surface(Box("Newborn", stage, Vector2.zero, Vector2.one, new Vector2(8, 6), new Vector2(-8, -8)), Color.white);
                newborn.sprite = Resources.Load<Sprite>("BAIby/Baby/Newborn");
                newborn.preserveAspect = true;
                newborn.enabled = newborn.sprite != null;

                // Three friends side by side, the one in the middle a step in front.
                (Pet, petDetail, stage) = Card("Adopt a pet", "A pet", content, 1, pet, Peach);
                for (var i = 0; i < pets.Length; i++)
                {
                    pets[i] = Surface(Box("Pet " + i, stage, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, Vector2.zero), Color.white);
                    pets[i].enabled = false;
                }

                Feedback = SheetNote("Choice Feedback", content, CardsTop + CardHeight + 14, CardsTop + CardHeight + 74);
                SetSheetHeight(content, Height);
                Root.SetActive(false);
            }

            private static (Button Card, Text Detail, RectTransform Stage) Card(string name, string title, RectTransform content, int column,
                Action action, Color tint)
            {
                var card = ActionButton(name, content, 0, 1, 0, 0, action, Paper, Ink);
                PlaceFromTop((RectTransform)card.transform, column / 2f, (column + 1) / 2f, CardsTop, CardsTop + CardHeight,
                    column == 0 ? 0 : 10, column == 0 ? 10 : 0);
                SoftShapes.Radius(card.image, Px(22));
                var stage = Box("Picture Ground", card.transform, new Vector2(0, 1), Vector2.one, new Vector2(12, -12 - PictureHeight),
                    new Vector2(-12, -12));
                SoftShapes.Radius(Surface(stage, tint), Px(16));
                var label = card.GetComponentInChildren<Text>();
                label.text = title;
                label.fontSize = 42;
                PlaceFromTop(label.rectTransform, 0, 1, PictureHeight + 18, PictureHeight + 72);
                var detail = Label(name + " Detail", card.transform, "", 26, Secondary, TextAnchor.UpperCenter, Vector2.zero, Vector2.one,
                    Vector2.zero);
                PlaceFromTop(detail.rectTransform, 0, 1, PictureHeight + 70, CardHeight - 8, 16, 16);
                return (card, detail, stage);
            }

            public void Show(bool canGoHome, bool canAdoptBaby, bool canAdoptPet, Func<IReadOnlyList<PetPicture>> friends)
            {
                Feedback.text = string.Empty;
                back.gameObject.SetActive(canGoHome);
                PlaceFromTop(heading.rectTransform, 0, 1, 0, 78, 0, canGoHome ? CloseSize + 16 : 0);
                Baby.interactable = canAdoptBaby;
                Pet.interactable = canAdoptPet;
                babyDetail.text = canAdoptBaby ? "Raise a little one" : "No free nursery";
                petDetail.text = canAdoptPet ? "Kittens, puppies, bunnies and more" : "No free pet room";
                var pictures = friends();
                var places = new[] { new Vector2(-88, 22), new Vector2(88, 22), new Vector2(0, 8) };
                for (var i = 0; i < pets.Length; i++)
                    if (i < pictures.Count)
                        pictures[i].Stand(pets[i], places[i], i == 2 ? 136 : 118, i == 2 ? 150 : 140);
            }
        }

        // Choosing a pet: which kind, then its breed and coat, then its name.
        private sealed class PetAdoptionPanel
        {
            private const float SpeciesTop = 104;
            private const float SpeciesHeight = 242;
            private const float SpeciesStep = SpeciesHeight + 26;
            private const float BreedTop = 110;
            private const float BreedWidth = 166;
            private const float BreedHeight = 206;
            private const float CoatTop = BreedTop + BreedHeight + 26;
            private const float CoatWidth = 119;
            private const float CoatHeight = 142;
            private const float CardGap = 12;
            private const float DetailTop = CoatTop + CoatHeight + 14;
            private const float NextTop = DetailTop + 82;
            private const float ButtonHeight = 92;
            private const float FieldTop = 158;
            private const float WearTop = FieldTop + 114;
            private const float WearHeight = 148;

            private readonly RectTransform content;
            private readonly RectTransform speciesGroup;
            private readonly RectTransform breedGroup;
            private readonly RectTransform nameGroup;
            private readonly Strip breeds;
            private readonly Strip coats;
            private readonly Text heading;
            private readonly Text breedDetail;
            private readonly Button next;
            private readonly Text nextLabel;
            private readonly Button findIt;
            private readonly Text introduction;
            private readonly Text namePlaceholder;
            private readonly RectTransform wearRow;
            private readonly Button colour;
            private readonly PictureCaption wearPicture;
            private readonly PictureCaption colourPicture;
            private readonly RectTransform adoptRect;
            private readonly Action<PetBreed> chooseBreed;
            private readonly Action<PetCoat> chooseCoat;
            private readonly Dictionary<Species, (Button Card, Image Portrait)> species = new Dictionary<Species, (Button, Image)>();
            private readonly List<PetCard> breedCards = new List<PetCard>();
            private readonly List<PetCard> coatCards = new List<PetCard>();
            private string kind = string.Empty;
            private string introduced;
            private PetBreed? coatsOf;
            private bool wears;

            public Button Back { get; }
            public GameObject Root { get; }
            public InputField NameField { get; }
            public Text Feedback { get; }
            public int Page { get; private set; }

            public PetAdoptionPanel(RectTransform content, Action back, Action<Species> chooseSpecies, Action<PetBreed> chooseBreed,
                Action<PetCoat> chooseCoat, Action next, Action wish, Action<bool> cycleWear, Action adopt)
            {
                this.content = content;
                this.chooseBreed = chooseBreed;
                this.chooseCoat = chooseCoat;
                Root = content.parent.gameObject;
                (heading, Back) = SheetTitle("Pet Adoption Heading", content, "", "Pet adoption back", back);

                // Three cards, then the other two in the middle under them.
                speciesGroup = Group("Pet species page");
                for (var i = 0; i < SpeciesOrder.Length; i++)
                {
                    var one = SpeciesOrder[i];
                    var card = ActionButton("Species " + SpeciesName(one), speciesGroup, 0, 1, 0, 0, () => chooseSpecies(one), Paper, Ink);
                    var left = i < 3 ? i / 3f : (i - 3) / 3f + 1 / 6f;
                    var top = SpeciesTop + (i < 3 ? 0 : SpeciesStep);
                    PlaceFromTop((RectTransform)card.transform, left, left + 1 / 3f, top, top + SpeciesHeight, i == 0 ? 0 : 7, i == 2 ? 0 : 7);
                    SoftShapes.Radius(card.image, Px(20));
                    var stage = Box("Picture Ground", card.transform, new Vector2(0, 1), Vector2.one, new Vector2(10, -152), new Vector2(-10, -10));
                    SoftShapes.Radius(Surface(stage, Peach), Px(14));
                    var portrait = Surface(Box(card.name + " Portrait", stage, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, Vector2.zero),
                        Color.white);
                    portrait.enabled = false;
                    var label = card.GetComponentInChildren<Text>();
                    label.text = SpeciesName(one);
                    label.fontSize = 35;
                    PlaceFromTop(label.rectTransform, 0, 1, 154, 200, 6, 6);
                    var note = Label(card.name + " Note", card.transform, SpeciesLine(one), 24, Secondary, TextAnchor.MiddleCenter, Vector2.zero,
                        Vector2.one, Vector2.zero);
                    FitText(note, 20, 24);
                    PlaceFromTop(note.rectTransform, 0, 1, 196, SpeciesHeight - 8, 6, 6);
                    species.Add(one, (card, portrait));
                }

                breedGroup = Group("Pet breed page");
                breeds = new Strip("Pet breeds", breedGroup, BreedTop, BreedTop + BreedHeight);
                coats = new Strip("Pet coats", breedGroup, CoatTop, CoatTop + CoatHeight);
                breedDetail = SheetNote("Pet breed detail", breedGroup, DetailTop, DetailTop + 70);
                this.next = ActionButton("Breed next", breedGroup, 0, 1, 0, 0, next, Fern, Ink);
                nextLabel = this.next.GetComponentInChildren<Text>();
                findIt = ActionButton("Breed wish", breedGroup, 0, 1, 0, 0, wish, Honey, Ink);
                findIt.GetComponentInChildren<Text>().text = "Find it with Pet Wish";
                foreach (var button in new[] { this.next, findIt })
                    PlaceFromTop((RectTransform)button.transform, 0, 1, NextTop, NextTop + ButtonHeight, 3, 3);

                nameGroup = Group("Pet name page");
                introduction = SheetNote("Pet name prompt", nameGroup, 84, 148);
                var field = Box("Pet Name", nameGroup, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(field, 0, 1, FieldTop, FieldTop + 88, 3, 3);
                NameField = field.gameObject.AddComponent<InputField>();
                NameField.targetGraphic = TextField(field);
                NameField.colors = Pressable();
                NameField.characterLimit = 28;
                NameField.lineType = InputField.LineType.SingleLine;
                NameField.textComponent = Label("Entered Pet Name", field, "", 34, Ink, TextAnchor.MiddleLeft, new Vector2(28, 0), Vector2.one,
                    new Vector2(-28, 0), FontStyle.Bold);
                namePlaceholder = Label("Pet Name Placeholder", field, "Name", 30, Secondary, TextAnchor.MiddleLeft, new Vector2(28, 0), Vector2.one,
                    new Vector2(-28, 0));
                NameField.placeholder = namePlaceholder;

                // What it wears and in which colour: each tap is the next one, and the pet in the room tries it on.
                wearRow = Box("Pet wear", nameGroup, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(wearRow, 0, 1, WearTop, WearTop + WearHeight);
                var wear = ActionButton("Pet collar", wearRow, 0, 0.5f, 0, WearHeight, () => cycleWear(false), Paper, Ink);
                wearPicture = new PictureCaption(wear);
                colour = ActionButton("Pet collar colour", wearRow, 0.5f, 1, 0, WearHeight, () => cycleWear(true), Paper, Ink);
                colourPicture = new PictureCaption(colour);

                var welcome = ActionButton("Adopt pet", nameGroup, 0, 1, 0, 0, adopt, Fern, Ink);
                welcome.GetComponentInChildren<Text>().text = "Welcome home";
                adoptRect = (RectTransform)welcome.transform;
                Feedback = SheetNote("Pet Adoption Feedback", content, 0, 0);
                Root.SetActive(false);
            }

            private RectTransform Group(string name) => Box(name, content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);

            private static string SpeciesLine(Species species)
            {
                switch (species)
                {
                    case Species.Cat: return "Loves petting";
                    case Species.Hamster: return "Naps all day";
                    case Species.Dog: return "Loves a walk";
                    case Species.Fish: return "One visit a day";
                    default: return "Loves to hop";
                }
            }

            public void ShowPage(int page)
            {
                Page = Mathf.Clamp(page, 0, 2);
                Feedback.text = string.Empty;
                introduced = null;
                speciesGroup.gameObject.SetActive(Page == 0);
                breedGroup.gameObject.SetActive(Page == 1);
                nameGroup.gameObject.SetActive(Page == 2);
                Fit();
            }

            // The sheet is as tall as its page; a word about what went wrong has its place under the last thing on it.
            private void Fit()
            {
                heading.text = Page == 0 ? "Which pet?" : Page == 1 ? "Choose a breed" : "Name your " + kind;
                var adoptTop = wears ? WearTop + WearHeight + 28 : WearTop;
                PlaceFromTop(adoptRect, 0, 1, adoptTop, adoptTop + ButtonHeight, 3, 3);
                var bottom = Page == 0 ? SpeciesTop + SpeciesStep + SpeciesHeight : Page == 1 ? NextTop + ButtonHeight : adoptTop + ButtonHeight;
                PlaceFromTop(Feedback.rectTransform, 0, 1, bottom + 12, bottom + 68, 4, 4);
                SetSheetHeight(content, bottom + (Page == 2 ? 34 : 10));
            }

            public void FocusPage()
            {
                switch (Page)
                {
                    case 0: species[Species.Cat].Card.Select(); break;
                    case 1: breedCards.Find(card => card.Selected)?.Button.Select(); break;
                    default: NameField.Select(); break;
                }
            }

            public void SetSpeciesPortrait(Species of, PetPicture picture)
            {
                if (species.TryGetValue(of, out var card))
                    picture.Stand(card.Portrait, new Vector2(0, 6), 168, 128);
            }

            // The breeds in a row: the ones that can come home first, each with its tag (free, earned, a wish away...).
            public void ShowBreeds(IReadOnlyList<(PetBreed Breed, string Status, bool Mine)> list, PetBreed selected,
                Func<PetBreed, PetPicture?> picture)
            {
                var same = breedCards.Count == list.Count;
                for (var i = 0; same && i < list.Count; i++)
                    same = breedCards[i].Value == (int)list[i].Breed;
                if (!same)
                {
                    Clear(breedCards);
                    for (var i = 0; i < list.Count; i++)
                    {
                        var breed = list[i].Breed;
                        breedCards.Add(new PetCard("Breed " + BreedName(breed), BreedName(breed), breeds.Cards, i * (BreedWidth + CardGap),
                            BreedWidth, BreedHeight, 66, () => chooseBreed(breed), true) { Value = (int)breed });
                    }

                    breeds.SetWidth(list.Count * (BreedWidth + CardGap) - CardGap);
                    coatsOf = null;
                }

                for (var i = 0; i < list.Count; i++)
                {
                    breedCards[i].Show(list[i].Breed == selected, picture(list[i].Breed));
                    breedCards[i].ShowStatus(list[i].Status, list[i].Mine);
                    if (list[i].Breed == selected)
                        breeds.Reveal(i * (BreedWidth + CardGap), BreedWidth);
                }
            }

            public void ShowCoats(PetBreed breed, IReadOnlyList<PetCoat> list, PetCoat selected, Func<PetCoat, PetPicture?> picture)
            {
                // A Wish pet's coats grow as it is found again, so the same breed can offer more of them than before.
                var same = coatsOf == breed && coatCards.Count == list.Count;
                for (var i = 0; same && i < list.Count; i++)
                    same = coatCards[i].Value == (int)list[i];
                if (!same)
                {
                    Clear(coatCards);
                    for (var i = 0; i < list.Count; i++)
                    {
                        var coat = list[i];
                        coatCards.Add(new PetCard("Coat " + coat, CoatName(breed, coat), coats.Cards, i * (CoatWidth + CardGap), CoatWidth,
                            CoatHeight, 54, () => chooseCoat(coat), false) { Value = (int)coat });
                    }

                    coats.SetWidth(list.Count * (CoatWidth + CardGap) - CardGap);
                    coatsOf = breed;
                }

                for (var i = 0; i < list.Count; i++)
                {
                    coatCards[i].Show(list[i] == selected, picture(list[i]));
                    coatCards[i].Sparkle(list[i] == PetCoat.Shiny);
                    if (list[i] == selected)
                        coats.Reveal(i * (CoatWidth + CardGap), CoatWidth);
                }
            }

            // What there is to know about the breed, and the way on: a name for it, or the wish that can find it.
            public void ShowBreedDetail(string detail, bool adoptable, bool wish)
            {
                breedDetail.text = detail;
                next.interactable = adoptable;
                nextLabel.text = adoptable ? "Choose a name" : "Locked";
                next.gameObject.SetActive(!wish);
                findIt.gameObject.SetActive(wish);
            }

            // How the pet to name was found, in place of its breed and coat; until the page is shown again.
            public void Introduce(string line) => introduction.text = introduced = line;

            public void ShowName(string speciesName, string look)
            {
                kind = speciesName.ToLowerInvariant();
                namePlaceholder.text = speciesName + " name";
                introduction.text = introduced ?? look;
                Fit();
            }

            // What it can wear; a pet with nothing made for it, or one from a wish, comes home as it is.
            public void ShowWear(bool any, (string Name, bool Locked) wear, Sprite wearSprite, (string Name, bool Locked) tint, Color shade,
                bool colourShows)
            {
                wears = any;
                wearRow.gameObject.SetActive(any);
                wearPicture.Show(wear.Name, wearSprite, null, wear.Locked);
                colourPicture.Show(tint.Name, null, shade, tint.Locked);
                colour.interactable = colourShows;
                Fit();
            }

            private static void Clear(List<PetCard> cards)
            {
                foreach (var card in cards)
                {
                    var root = card.Button.transform;
                    root.gameObject.SetActive(false);
                    root.SetParent(null, false);
                    UnityEngine.Object.Destroy(root.gameObject);
                }

                cards.Clear();
            }
        }

        // A breed or a coat to choose: the pet itself with its name under it and, for a breed, a tag over it that says how it
        // comes home. The chosen one is yellow with a tick.
        private sealed class PetCard
        {
            private readonly Image picture;
            private readonly Image chosen;
            private readonly Vector2 room;
            private readonly float feet;
            private readonly (Image Ground, Text Label, Image Star) tag;

            public Button Button { get; }
            public int Value { get; set; }
            public bool Selected { get; private set; }

            public PetCard(string objectName, string name, RectTransform row, float left, float width, float height, float names, Action choose,
                bool tagged)
            {
                Button = ActionButton(objectName, row, 0, 0, 0, 0, choose, Paper, Ink);
                var rect = (RectTransform)Button.transform;
                rect.anchorMin = rect.anchorMax = Vector2.up;
                rect.offsetMin = new Vector2(left, -height);
                rect.offsetMax = new Vector2(left + width, 0);
                SoftShapes.Radius(Button.image, Px(18));
                feet = names;
                room = new Vector2(width - 24, height - names - (tagged ? 26 : 14));
                picture = Surface(Box("Picture", rect, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, Vector2.zero), Color.white);
                picture.enabled = false;
                var label = Button.GetComponentInChildren<Text>();
                label.text = name;
                label.horizontalOverflow = HorizontalWrapMode.Wrap;
                label.lineSpacing = 0.86f;
                FitText(label, 19, 25);
                label.rectTransform.anchorMax = new Vector2(1, 0);
                label.rectTransform.offsetMin = new Vector2(9, 6);
                label.rectTransform.offsetMax = new Vector2(-9, names - 2);
                if (tagged)
                    tag = Tag(objectName + " Status Chip", rect, objectName + " Status");
                // The tick sits on the card's corner, clear of its tag.
                chosen = ChosenMark(objectName + " Selection", rect, 38);
                Place(chosen.rectTransform, Vector2.one, new Vector2(9, tagged ? -24 : 9), new Vector2(38, 38));
                Show(false, null);
            }

            public void Show(bool selected, PetPicture? pet)
            {
                Selected = selected;
                chosen.gameObject.SetActive(selected);
                Button.image.color = selected ? Honey : Paper;
                if (pet is PetPicture shown)
                    shown.Stand(picture, new Vector2(0, feet), room.x, room.y);
            }

            // Glitter round the shiny one: it has the breed's first coat, so its picture alone looks like that one's.
            public void Sparkle(bool shiny)
            {
                if (!picture.TryGetComponent<Glitter>(out var glitter) && shiny)
                    glitter = picture.gameObject.AddComponent<Glitter>();
                if (glitter != null)
                    glitter.Shown = shiny;
            }

            public void ShowStatus(string status, bool mine) => ShowTag(tag, status,
                mine ? FernSoft : status == "Wish" || status == "Premium" ? Butter : Mist, status == "Wish");
        }
    }
}
