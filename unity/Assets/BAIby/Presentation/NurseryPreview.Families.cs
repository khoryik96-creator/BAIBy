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
    // Kittens and puppies (docs/families.md): a page where a girl and a boy make a nest for crown coins, the nest's wait, and the
    // day the baby comes out from under its blanket and gets its name. Home has a card for the nest while there is one.
    public sealed partial class NurseryPreview
    {
        private FamilyPage familyPage;
        private HouseholdView familyReturn = HouseholdView.Home;
        private float familyCheckAt;
        private bool babyTold;

        // The baby is here and nobody has welcomed it yet.
        private bool BabyCalls => household != null && household.BabyIsHere;

        private static string KidWord(PetBreed breed) => PetIds.SpeciesOf(breed) == Species.Dog ? "puppy" : "kitten";

        // The nest with somebody under the blanket: a kitten's ears stand up, a puppy's hang down.
        private static string NestArt(PetBreed breed) => PetIds.SpeciesOf(breed) == Species.Dog ? "NestPup" : "NestFull";

        private static string Brief(string name, int most = 11) => name.Length <= most ? name : name.Substring(0, most - 1).TrimEnd() + "…";

        private void BuildFamilies() =>
            familyPage = new FamilyPage(this, new Page("Family Panel", pageLayer, "Family Feedback", PageHead.Bottom), CloseFamily);

        private void ShowFamily() => ShowFamily(-1);

        // With this pet as one of the parents, when there is one.
        private void ShowFamily(int slot)
        {
            familyReturn = WayBack();
            view = HouseholdView.Family;
            ApplyHouseholdView();
            familyPage.Open(slot);
        }

        private void CloseFamily()
        {
            if (!familyPage.LeaveNaming())
                ReturnTo(familyReturn);
        }

        // Every frame.
        private void UpdateFamilies()
        {
            familyPage?.Tick(Time.unscaledTime);
            if (household == null || Time.unscaledTime < familyCheckAt)
                return;
            familyCheckAt = Time.unscaledTime + 1;
            PreviewFamilies();
            if (!household.BabyIsHere)
                babyTold = false;
            else if (!babyTold && !HeartsCardShown && !CrownMomentShown && !MeetCardShown && ReminderFits && reminderHintSince < 0 && RoomSlot() >= 0)
            {
                babyTold = true;
                ShowTopHint($"Your {KidWord(household.Nest.Baby.Breed)} is here!", NestArt(household.Nest.Baby.Breed), 8, ShowFamily);
                UpdateHomeDot();
            }
        }

        private bool MakeNest(int girl, int boy)
        {
            try
            {
                if (!household.MakeNest(girl, boy))
                    return false;
            }
            catch (Exception error)
            {
                ReportFailure(error, "The nest couldn't be saved. Please try again.");
                return false;
            }

            Sfx("levelup");
            FloatHearts(8);
            return true;
        }

        // Out from under the blanket: who it is. It moves in once it has its name, so it can be met again until then.
        private void MeetBaby()
        {
            if (!household.BabyIsHere)
                return;
            var (baby, parents) = (household.Nest.Baby, household.Nest.Parents);
            var kid = KidWord(baby.Breed);
            var lines = new List<(string, string, string)>
            {
                ("Present", $"Gifts {baby.Gifts.Total}/{BirthGifts.Perfect}", GiftsWord(baby.Gifts)),
                ("Heart", $"A {baby.Trait.ToString().ToLowerInvariant()} little {(baby.Sex == PetSex.Girl ? "girl" : "boy")}", null),
                ("Nest", $"{Brief(parents.Mother)} and {Brief(parents.Father)}'s {kid}", null)
            };
            if (baby.IsShiny)
                lines.Insert(1, ("Twinkle", "A shiny coat, very rare!", null));
            meetCard ??= new MeetCard(safeArea);
            meetCard.Born(baby, WishPicture(baby.Breed, baby.Coat), baby.Sex == PetSex.Girl ? "It's a girl!" : "It's a boy!", BreedName(baby.Breed), lines);
            meetCard.Offer(("Choose a name", () =>
            {
                CloseMeeting();
                familyPage.StartNaming();
            }), ("Later", CloseMeeting));
        }

        // False when the name won't do or it couldn't be saved.
        private void WelcomeBaby(string name)
        {
            var kid = KidWord(household.Nest.Baby.Breed);
            if (string.IsNullOrWhiteSpace(name))
            {
                familyPage.Feedback.text = $"Give your {kid} a name first.";
                return;
            }

            if (!PetState.IsSavableName(name))
            {
                familyPage.Feedback.text = "That name has a character that can't be saved. Please try another.";
                return;
            }

            var before = household.Companions.Count;
            try
            {
                var companion = household.WelcomeBaby(name);
                petStage.PlayArrival();
                ShowPetRoom(companion, $"Welcome home, {companion.Name}! Everyone wants to meet you.");
                Sfx("present");
            }
            catch (Exception error)
            {
                // As for an adoption: its own record is written first, so it lives here even when the household's couldn't be.
                if (household.Companions.Count > before && household.Active?.PetSession != null)
                    ShowPetRoom(household.Active);
                ReportFailure(error, $"Your {kid} couldn't be saved. Please try again.");
            }
        }

#if UNITY_WEBGL || UNITY_EDITOR || DEVELOPMENT_BUILD
        private static bool previewFamilyDone;
#endif

        // Web and development builds only, in developer mode: "?dev=1&family=1" gives every pet its crown, makes the cats and
        // dogs grown, ends every break and fills the purse for two nests. The Grow tab's Next day brings the baby.
        private void PreviewFamilies()
        {
#if UNITY_WEBGL || UNITY_EDITOR || DEVELOPMENT_BUILD
            if (previewFamilyDone || household == null || !DeveloperModeOn)
                return;
            previewFamilyDone = true;
            var url = UnityEngine.Application.absoluteURL ?? string.Empty;
            if (url.Contains("?family=1") || url.Contains("&family=1"))
                household.PreviewFamilies();
#endif
        }

        // Home's card while there is a nest: who comes when, and the way to it.
        private sealed class NestCard
        {
            public const float Height = 128;
            private readonly NurseryPreview game;
            private readonly Button button;
            private readonly RectTransform art;
            private readonly Image picture;
            private readonly Text title;
            private readonly Text detail;
            private readonly RectTransform go;
            private float nextAt;

            public NestCard(NurseryPreview game, RectTransform parent)
            {
                this.game = game;
                button = ActionButton("Nest", parent, 0, 1, 0, 0, game.ShowFamily, Blush, Ink);
                SoftShapes.Radius(button.image, Px(22));
                button.GetComponentInChildren<Text>().text = string.Empty;
                var root = (RectTransform)button.transform;
                picture = ArtAt("Nest Art", root, "NestFull", new Vector2(0, 0.5f), new Vector2(74, 1), 104);
                art = picture.rectTransform;
                art.pivot = new Vector2(0.5f, 0);
                art.anchoredPosition = new Vector2(74, -51);
                title = Label("Nest Title", root, "", 36, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                FitText(title, 24, 36);
                detail = Label("Nest Detail", root, "", 26, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero);
                FitText(detail, 19, 26);
                go = Box("Nest Go", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                NurseryPreview.Place(go, new Vector2(1, 0.5f), new Vector2(-20, 1), new Vector2(150, 74));
                var green = Surface(go, Fern);
                SoftShapes.Pill(green);
                Edge(green, 3);
                Label("Nest Go Label", go, "Meet", 31, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                button.gameObject.SetActive(false);
            }

            public bool Show()
            {
                nextAt = Time.unscaledTime + 1;
                var home = game.household;
                var nest = home.Nest;
                button.gameObject.SetActive(nest != null);
                if (nest == null)
                    return false;
                var here = home.BabyIsHere;
                var kid = KidWord(nest.Baby.Breed);
                SetArt(picture, NestArt(nest.Baby.Breed));
                title.text = here ? $"Your {kid} is here!" : $"A {kid} is on its way!";
                detail.text = here ? "Who is under the blanket?" : "Here in " + ActionClock.Countdown(home.BabyComesAt.Value - home.Now);
                button.image.color = here ? Honey : Blush;
                go.gameObject.SetActive(here);
                var right = here ? 186 : 24;
                PlaceFromTop(title.rectTransform, 0, 1, 18, 70, 142, right);
                PlaceFromTop(detail.rectTransform, 0, 1, 70, 108, 142, right);
                return true;
            }

            public void Place(float top) => PlaceFromTop((RectTransform)button.transform, 0, 1, top, top + Height);

            public void Tick(float now)
            {
                if (!button.gameObject.activeInHierarchy)
                    return;
                if (now >= nextAt)
                    Show();
                Wriggle(art, now, go.gameObject.activeSelf);
            }
        }

        // Somebody moves under the blanket: now and then, and all the time once it wants out.
        private static void Wriggle(RectTransform nest, float now, bool eager)
        {
            var beat = now % (eager ? 1.6f : 4.2f);
            var k = beat < 0.9f ? Mathf.Sin(beat / 0.9f * Mathf.PI) * Mathf.Sin(beat * 24) : 0;
            nest.localRotation = Quaternion.Euler(0, 0, (eager ? 6 : 3) * k);
            nest.localScale = new Vector3(1 - 0.03f * k, 1 + 0.04f * Mathf.Abs(k), 1);
        }

        private sealed class FamilyPage
        {
            private enum Mode { Choose, Nest, Name }

            private const float StageHeight = 410;
            private const float Below = StageHeight + 22;
            private const int Columns = 3;
            private const float TileHeight = 210, TileBetween = 14, TileStep = TileHeight + 24;
            private const float CouldHeight = 250, ButtonHeight = 100;
            private const float ParentAt = 208, FeetAt = 84;

            private sealed class Parent
            {
                public RectTransform Root;
                public Image Pet;
                public Image Crown;
                public Image Nobody;
                public PriceTag Tag;
                public float Side;
            }

            private sealed class Tile
            {
                public Button Button;
                public FaceDisc Face;
                public Text Name;
                public PriceTag State;
                public PriceTag Sex;
                public int Slot;
            }

            private readonly NurseryPreview game;
            private readonly Page page;
            private readonly PageHead head;
            private readonly PriceTag purse;
            private readonly Parent mother, father;
            private readonly RectTransform nest;
            private readonly Image nestArt;
            private readonly Image heart;
            private readonly Image baby;
            private readonly Text heading;
            private readonly List<Tile> tiles = new List<Tile>();
            private readonly RectTransform could;
            private readonly Text couldTitle;
            private readonly Text couldNote;
            private readonly Image[] couldPets = new Image[2];
            private readonly Text couldOr;
            private readonly (Text Range, RectTransform Bar, RectTransform Fill)[] gifts = new (Text, RectTransform, RectTransform)[3];
            private readonly Button go;
            private readonly Text goLabel;
            private readonly PriceTag price;
            private readonly Text status;
            private readonly Text clock;
            private readonly RectTransform track;
            private readonly Image fill;
            private readonly RectTransform field;
            private readonly InputField name;
            private Mode mode;
            private int girl = -1, boy = -1;
            private bool wasHere;
            private float nextAt, saidAt = -10;

            public GameObject Root => page.Root;
            public Text Feedback => page.Feedback;

            public FamilyPage(NurseryPreview game, Page page, Action close)
            {
                this.game = game;
                this.page = page;
                page.SetFoot(48);
                head = new PageHead("Family Heading", page.Header, "Close Family", close, null);
                purse = new PriceTag("Family Coins", page.Header, Vector2.one, new Vector2(-StarChip.Size - 18, -PageHead.Top - StarChip.Size / 2));
                var content = page.Content;

                var stage = Box("Family Stage", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(stage, 0, 1, 0, StageHeight);
                var ground = Surface(stage, Blush);
                SoftShapes.Radius(ground, Px(24));
                Edge(ground, 3);
                var light = ArtAt("Family Light", stage, "Glow", new Vector2(0.5f, 0.5f), new Vector2(0, 4), 620);
                light.color = new Color(1, 1, 1, 0.55f);
                mother = NewParent(stage, "Mother", -ParentAt);
                father = NewParent(stage, "Father", ParentAt);
                heart = ArtAt("Family Heart", stage, "Heart", new Vector2(0.5f, 1), new Vector2(0, -108), 104);
                nest = Box("Family Nest", stage, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, Vector2.zero);
                nest.pivot = new Vector2(0.5f, 0);
                nest.sizeDelta = new Vector2(196, 196);
                nest.anchoredPosition = new Vector2(0, 40);
                nestArt = Surface(nest, Color.white);
                baby = Surface(Box("Family Baby", stage, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, Vector2.zero), Color.white);

                heading = Label("Family Question", content, "", 36, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                FitText(heading, 25, 36);
                PlaceFromTop(heading.rectTransform, 0, 1, Below, Below + 56);

                could = Box("Family Could Be", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                SoftShapes.Radius(Surface(could, Mist), Px(20));
                couldTitle = Label("Could Be Title", could, "", 30, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                FitText(couldTitle, 22, 30);
                PlaceFromTop(couldTitle.rectTransform, 0, 1, 14, 58, 26, 26);
                for (var i = 0; i < couldPets.Length; i++)
                    couldPets[i] = Surface(Box("Could Be " + i, could, Vector2.up, Vector2.up, Vector2.zero, Vector2.zero), Color.white);
                couldOr = Label("Could Be Or", could, "or", 28, Secondary, TextAnchor.MiddleCenter, Vector2.up, Vector2.up, Vector2.zero, FontStyle.Bold);
                PlaceFromTop(couldOr.rectTransform, 0, 0, 104, 148, 138, -198);
                for (var s = 0; s < 3; s++)
                {
                    var top = 66 + s * 46;
                    var row = Box("Could Be " + (PetStat)s, could, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                    PlaceFromTop(row, 0, 1, top, top + 46, 344, 26);
                    Label("Name", row, ((PetStat)s).ToString(), 25, Secondary, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                    var range = Label("Range", row, "", 27, Ink, TextAnchor.MiddleRight, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                    var bar = Box("Bar", row, Vector2.zero, Vector2.one, new Vector2(100, 14), new Vector2(-82, -14));
                    var line = Surface(bar, Color.white);
                    SoftShapes.Pill(line);
                    Edge(line, 1.5f);
                    var part = Box("Part", bar, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                    var paint = Surface(part, Honey);
                    SoftShapes.Pill(paint);
                    Edge(paint, 1.5f);
                    gifts[s] = (range, bar, part);
                }

                couldNote = Label("Could Be Note", could, "Sometimes even better than both!", 25, Secondary, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero,
                    FontStyle.Bold);
                FitText(couldNote, 20, 25);
                PlaceFromTop(couldNote.rectTransform, 0, 1, 204, 242, 20, 20);

                go = ActionButton("Family Go", content, 0, 1, 0, 0, Go, Fern, Ink);
                goLabel = go.GetComponentInChildren<Text>();
                FitText(goLabel, 28, 42);
                price = new PriceTag("Nest Price", go.transform, new Vector2(1, 0.5f), new Vector2(-26, 0));
                status = Label("Family Status", content, "", 29, Secondary, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                FitText(status, 22, 29);

                clock = Label("Family Clock", content, "", 84, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                FitText(clock, 40, 84);
                PlaceFromTop(clock.rectTransform, 0, 1, Below + 60, Below + 160);
                track = Box("Family Wait", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(track, 0.1f, 0.9f, Below + 172, Below + 204);
                fill = Bar("Fill", track, Honey);

                field = Box("Family Name", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(field, 0, 1, Below + 72, Below + 164, 3, 3);
                name = field.gameObject.AddComponent<InputField>();
                name.targetGraphic = TextField(field);
                name.colors = Pressable();
                name.characterLimit = 28;
                name.lineType = InputField.LineType.SingleLine;
                name.textComponent = Label("Entered Baby Name", field, "", 34, Ink, TextAnchor.MiddleLeft, new Vector2(28, 0), Vector2.one, new Vector2(-28, 0), FontStyle.Bold);
                name.placeholder = Label("Baby Name Placeholder", field, "Name", 30, Secondary, TextAnchor.MiddleLeft, new Vector2(28, 0), Vector2.one, new Vector2(-28, 0));
            }

            private static Parent NewParent(RectTransform stage, string name, float side)
            {
                var parent = new Parent { Side = side };
                // The pet and its crown turn together to look at the other one.
                parent.Root = Box(name, stage, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(side, FeetAt), new Vector2(side, FeetAt));
                parent.Nobody = ArtAt("Nobody", parent.Root, "Paw", new Vector2(0.5f, 0), new Vector2(0, 104), 132);
                parent.Nobody.color = new Color(1, 1, 1, 0.45f);
                parent.Pet = Surface(Box("Pet", parent.Root, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, Vector2.zero), Color.white);
                parent.Crown = ArtAt("Crown", parent.Root, "Crown", new Vector2(0.5f, 0), Vector2.zero, 60);
                parent.Tag = new PriceTag(name + " Tag", stage, new Vector2(0.5f, 0), new Vector2(side, 44));
                return parent;
            }

            // With this pet as one of the two; without one, the two that suit best.
            public void Open(int slot)
            {
                Feedback.text = string.Empty;
                mode = game.household.Nest == null ? Mode.Choose : Mode.Nest;
                (girl, boy) = (-1, -1);
                var pets = game.household.FamilyPets;
                if (pets.FirstOrDefault(card => card.Slot == slot) is FamilyCard chosen)
                    Take(chosen, pets);
                else if (BestPair(pets) is (FamilyCard, FamilyCard) pair)
                    (girl, boy) = (pair.Girl.Slot, pair.Boy.Slot);
                else if (pets.Count > 0)
                    // Nobody is ready: rather two that suit than one alone.
                    Take(pets.FirstOrDefault(card => pets.Any(one => Suits(card, one))) ?? pets[0], pets);
                Paint();
                page.ScrollToTop();
            }

            public void StartNaming()
            {
                mode = Mode.Name;
                name.text = string.Empty;
                Paint();
                page.ScrollToTop();
                name.Select();
            }

            // Back from the name goes to the nest first.
            public bool LeaveNaming()
            {
                if (mode != Mode.Name)
                    return false;
                mode = Mode.Nest;
                Paint();
                return true;
            }

            private static (FamilyCard Girl, FamilyCard Boy)? BestPair(IReadOnlyList<FamilyCard> pets)
            {
                (FamilyCard, FamilyCard)? best = null;
                var most = -1;
                foreach (var she in pets)
                foreach (var he in pets)
                {
                    if (she.Pet.Sex != PetSex.Girl || HouseholdSession.CanPair(she, he) != PairWait.None)
                        continue;
                    var total = she.Pet.Gifts.Total + he.Pet.Gifts.Total;
                    if (total > most)
                        (best, most) = ((she, he), total);
                }

                return best;
            }

            private static bool Suits(FamilyCard one, FamilyCard other) => HouseholdSession.CanPair(one, other) is PairWait.None or PairWait.NotReady;

            // This one, with the other it had if they suit, or the best there is.
            private void Take(FamilyCard card, IReadOnlyList<FamilyCard> pets)
            {
                var isGirl = card.Pet.Sex == PetSex.Girl;
                var other = pets.FirstOrDefault(one => one.Slot == (isGirl ? boy : girl));
                if (other == null || !Suits(card, other))
                    other = pets.Where(one => Suits(card, one)).OrderBy(one => one.Wait == FamilyWait.None ? 0 : 1).ThenByDescending(one => one.Pet.Gifts.Total)
                        .FirstOrDefault();
                (girl, boy) = isGirl ? (card.Slot, other?.Slot ?? -1) : (other?.Slot ?? -1, card.Slot);
            }

            private void Choose(int slot)
            {
                var pets = game.household.FamilyPets;
                if (mode != Mode.Choose || !(pets.FirstOrDefault(card => card.Slot == slot) is FamilyCard chosen))
                    return;
                Take(chosen, pets);
                Paint();
            }

            private void Paint()
            {
                var household = game.household;
                nextAt = Time.unscaledTime + 1;
                head.Show();
                purse.Show("CrownCoin", Number(household.CrownCoins), Butter);
                head.Title.rectTransform.offsetMax = new Vector2(-StarChip.Size - 190, head.Title.rectTransform.offsetMax.y);
                var its = household.Nest;
                wasHere = household.BabyIsHere;
                var pets = mode == Mode.Choose ? household.FamilyPets : Array.Empty<FamilyCard>();
                var she = pets.FirstOrDefault(card => card.Slot == girl);
                var he = pets.FirstOrDefault(card => card.Slot == boy);
                head.Title.text = mode == Mode.Choose ? "Family" : "Your " + KidWord(its.Baby.Breed);

                var naming = mode == Mode.Name;
                foreach (var parent in new[] { mother, father })
                {
                    var isMother = parent == mother;
                    parent.Root.gameObject.SetActive(!naming);
                    parent.Tag.Root.SetActive(!naming);
                    if (naming)
                        continue;
                    if (mode == Mode.Choose)
                        Stand(parent, isMother ? she?.Slot ?? -1 : he?.Slot ?? -1, isMother ? "A girl?" : "A boy?");
                    else
                        Stand(parent, ParentSlot(its.Parents, isMother ? 0 : 1), isMother ? its.Parents.Mother : its.Parents.Father);
                }

                nest.gameObject.SetActive(!naming);
                SetArt(nestArt, mode == Mode.Choose ? "Nest" : NestArt(its.Baby.Breed));
                heart.gameObject.SetActive(mode == Mode.Nest || she != null && he != null);
                baby.gameObject.SetActive(naming);
                if (naming)
                    game.WishPicture(its.Baby.Breed, its.Baby.Coat).Stand(baby, new Vector2(0, 40), 460, 330);

                float y;
                if (mode == Mode.Choose)
                {
                    heading.text = pets.Count == 0 ? "Kittens and puppies" : "Who makes a nest?";
                    y = Below + 66;
                    PaintTiles(pets, ref y);
                    PaintCould(she, he, ref y);
                }
                else
                {
                    y = 0;
                    PaintTiles(pets, ref y);
                    could.gameObject.SetActive(false);
                    var kid = KidWord(its.Baby.Breed);
                    heading.text = naming ? $"Name your {kid}" : wasHere ? "Who is under the blanket?" : $"A {kid} is on its way!";
                    y = Below + (naming ? 190 : wasHere ? 76 : 224);
                }

                clock.gameObject.SetActive(mode == Mode.Nest && !wasHere);
                track.gameObject.SetActive(mode == Mode.Nest && !wasHere);
                field.gameObject.SetActive(naming);
                PaintClock();

                var words = Words(she, he, out var can);
                var acts = mode == Mode.Choose ? she != null && he != null : naming || household.CanWelcomeBaby;
                go.gameObject.SetActive(acts);
                go.image.color = can ? Fern : Mist;
                Sticker(go.image, 3, can ? 4 : 0);
                goLabel.text = mode == Mode.Choose ? "Make a nest" : naming ? "Welcome home!" : "Meet your " + KidWord(its.Baby.Breed);
                goLabel.color = can ? Ink : Secondary;
                goLabel.rectTransform.offsetMax = new Vector2(mode == Mode.Choose ? -136 : -14, 0);
                price.Root.SetActive(mode == Mode.Choose);
                price.Show("CrownCoin", Families.Price.ToString(), can ? Paper : Cream, !can);
                if (acts)
                {
                    PlaceFromTop((RectTransform)go.transform, 0.06f, 0.94f, y, y + ButtonHeight);
                    y += ButtonHeight + 16;
                }

                status.text = words;
                status.gameObject.SetActive(words.Length > 0);
                PlaceFromTop(status.rectTransform, 0, 1, y, y + 80, 20, 20);
                page.SetHeight(y + 90);
            }

            // The parent's slot when it still lives here.
            private int ParentSlot(Parents parents, int which)
            {
                if (which >= parents.Kin.Count)
                    return -1;
                var companion = game.household.Companions.FirstOrDefault(c => c.PetState != null && c.AdoptedAt.UtcTicks == parents.Kin[which]);
                return companion == null || game.household.IsResting(companion.Slot) ? -1 : companion.Slot;
            }

            private void Stand(Parent parent, int slot, string words)
            {
                var companion = slot < 0 ? null : game.FindCompanion(slot);
                var picture = companion?.PetState == null ? default : game.PictureOf(game.CompanionPortrait(companion));
                parent.Nobody.enabled = picture.Sprite == null;
                picture.Stand(parent.Pet, Vector2.zero, 214, 236);
                if (picture.Sprite != null && game.WearsCrown(slot))
                    game.CrownOn(parent.Crown, picture, Vector2.zero, picture.Fit(214, 236));
                else
                    parent.Crown.enabled = false;
                // They look at each other.
                var turned = picture.Sprite != null && picture.LooksRight != parent.Side < 0 && Mathf.Abs(picture.Head - 0.5f) > 0.08f;
                parent.Root.localScale = new Vector3(turned ? -1 : 1, 1, 1);
                parent.Tag.Show(null, Brief(companion?.Name ?? words), companion == null && mode == Mode.Choose ? Cream : Paper, companion == null && mode == Mode.Choose);
            }

            private void PaintTiles(IReadOnlyList<FamilyCard> pets, ref float y)
            {
                const float width = (StackWidth - (Columns - 1) * TileBetween) / Columns;
                for (var i = 0; i < pets.Count; i++)
                {
                    if (i == tiles.Count)
                        tiles.Add(NewTile(i));
                    var (tile, card) = (tiles[i], pets[i]);
                    tile.Slot = card.Slot;
                    tile.Button.gameObject.SetActive(true);
                    var left = i % Columns * (width + TileBetween);
                    var top = y + i / Columns * TileStep;
                    PlaceFromTop((RectTransform)tile.Button.transform, 0, 0, top, top + TileHeight, left, -left - width);
                    tile.Button.image.color = card.Slot == girl || card.Slot == boy ? Honey : Paper;
                    tile.Face.ShowPet(game.PictureOf(game.CompanionPortrait(game.FindCompanion(card.Slot))));
                    tile.Name.text = card.Pet.Name;
                    tile.Sex.Show(null, card.Pet.Sex == PetSex.Girl ? "Girl" : "Boy", card.Pet.Sex == PetSex.Girl ? Blush : Sky);
                    switch (card.Wait)
                    {
                        case FamilyWait.None: tile.State.Show("Heart", "Ready", Fern); break;
                        case FamilyWait.NoCrown: tile.State.Show("Crown", card.DaysToCrown + "d", Cream, true); break;
                        case FamilyWait.TooYoung: tile.State.Show(null, "Too young", Cream, true); break;
                        case FamilyWait.Break: tile.State.Show("Moon", BreakDays(card) + "d", Cream, true); break;
                        case FamilyWait.Out: tile.State.Show(null, "Out", Cream, true); break;
                        default: tile.State.Show(null, "Poorly", Cream, true); break;
                    }
                }

                for (var i = pets.Count; i < tiles.Count; i++)
                    tiles[i].Button.gameObject.SetActive(false);
                y += (pets.Count + Columns - 1) / Columns * TileStep + 4;
            }

            private int BreakDays(FamilyCard card) => Mathf.Max(1, Mathf.CeilToInt((float)(card.BreakEnds.Value - game.household.Now).TotalDays));

            private Tile NewTile(int index)
            {
                var tile = new Tile();
                tile.Button = ActionButton("Family pet " + index, page.Content, 0, 1, 0, 0, () => Choose(tile.Slot), Paper, Ink);
                SoftShapes.Radius(tile.Button.image, Px(18));
                tile.Face = new FaceDisc("Face", tile.Button.transform, new Vector2(0.5f, 1), new Vector2(0, -74), 96, Cream);
                tile.Name = tile.Button.GetComponentInChildren<Text>();
                FitText(tile.Name, 20, 29);
                PlaceFromTop(tile.Name.rectTransform, 0, 1, 124, 160, 8, 8);
                tile.State = new PriceTag("State", tile.Button.transform, new Vector2(0.5f, 0), new Vector2(0, 28));
                tile.Sex = new PriceTag("Sex", tile.Button.transform, Vector2.one, new Vector2(4, -6));
                return tile;
            }

            // What their baby could be: a picture of each breed, and how good its gifts can get.
            private void PaintCould(FamilyCard she, FamilyCard he, ref float y)
            {
                could.gameObject.SetActive(she != null && he != null);
                if (she == null || he == null)
                    return;
                PlaceFromTop(could, 0, 1, y, y + CouldHeight);
                y += CouldHeight + 22;
                couldTitle.text = $"Their {KidWord(she.Pet.Look.Breed)} could be";
                var looks = new[] { she.Pet.Look, he.Pet.Look };
                var alike = looks[0].Breed == looks[1].Breed && looks[0].Coat == looks[1].Coat;
                for (var i = 0; i < 2; i++)
                {
                    couldPets[i].gameObject.SetActive(i == 0 || !alike);
                    var coat = Drops.IsDyed(looks[i].Coat) ? (PetCoat?)null : looks[i].Coat;
                    if (i == 0 || !alike)
                        game.WishPicture(looks[i].Breed, coat).Stand(couldPets[i], new Vector2(alike ? 168 : i == 0 ? 88 : 248, -196), alike ? 230 : 124, 126);
                }

                couldOr.gameObject.SetActive(!alike);
                for (var s = 0; s < 3; s++)
                {
                    var (least, most) = Families.GiftRange(she.Pet.Gifts, he.Pet.Gifts, (PetStat)s);
                    gifts[s].Range.text = least == most ? most.ToString() : $"{least}–{most}";
                    gifts[s].Fill.anchorMin = new Vector2(Mathf.Min(0.86f, least / (float)BirthGifts.Best), 0);
                    gifts[s].Fill.anchorMax = new Vector2(Mathf.Max(0.14f, most / (float)BirthGifts.Best), 1);
                }
            }

            private void PaintClock()
            {
                var household = game.household;
                if (mode != Mode.Nest || wasHere)
                    return;
                var left = household.BabyComesAt.Value - household.Now;
                clock.text = ActionClock.Countdown(left);
                SetBar(fill, 1 - (float)(left.TotalHours / Families.Nesting.TotalHours));
            }

            // What is missing, or what comes next.
            private string Words(FamilyCard she, FamilyCard he, out bool can)
            {
                var household = game.household;
                can = mode != Mode.Choose;
                if (mode == Mode.Name)
                    return string.Empty;
                if (mode == Mode.Nest)
                    return !wasHere ? $"{Brief(household.Nest.Parents.Mother)} and {Brief(household.Nest.Parents.Father)} keep it warm. Come back soon!"
                        : household.CanWelcomeBaby ? string.Empty : "It waits for you. It moves in when a room is free.";
                if (she == null && he == null)
                    return "A girl and a boy with crowns can have a baby. Only cats and dogs do.";
                if (she == null || he == null)
                {
                    var one = (she ?? he).Pet;
                    return $"{Brief(one.Name)} needs a {(she == null ? "girl" : "boy")} {(one.Look.Species == Species.Dog ? "dog" : "cat")} who isn't family.";
                }

                foreach (var card in new[] { she, he })
                {
                    var name = Brief(card.Pet.Name);
                    switch (card.Wait)
                    {
                        case FamilyWait.NoCrown: return $"{name}'s crown is {DaysOld(card.DaysToCrown)} of meals away.";
                        case FamilyWait.TooYoung: return $"{name} has to grow up first.";
                        case FamilyWait.Break: return $"{name} takes a break for {DaysOld(BreakDays(card))}.";
                        case FamilyWait.Out: return $"{name} is out exploring.";
                        case FamilyWait.Poorly: return $"{name} feels poorly today.";
                    }
                }

                switch (household.CanMakeNest(she.Slot, he.Slot))
                {
                    case NestWait.NoRoom: return "Your home is full. A baby needs a room of its own.";
                    case NestWait.NeedsCoins:
                        var missing = Families.Price - household.CrownCoins;
                        return $"{missing} more {CoinsWord(missing)} to go! Crowned pets give them.";
                    case NestWait.None:
                        can = true;
                        return $"It comes in a day. Then they rest {(int)Families.Break.TotalDays} days.";
                    default: return string.Empty;
                }
            }

            private void Go()
            {
                if (mode == Mode.Name)
                {
                    game.WelcomeBaby(name.text);
                    return;
                }

                if (mode == Mode.Nest)
                {
                    game.MeetBaby();
                    return;
                }

                if (!game.MakeNest(girl, boy))
                {
                    // Why not is under the button already.
                    saidAt = Time.unscaledTime;
                    return;
                }

                mode = Mode.Nest;
                Paint();
                page.ScrollToTop();
            }

            public void Tick(float now)
            {
                if (!Root.activeInHierarchy)
                    return;
                page.Tick();
                if (now >= nextAt && mode != Mode.Name)
                {
                    nextAt = now + 1;
                    if (mode == Mode.Nest && game.household.BabyIsHere != wasHere)
                        Paint();
                    else
                        PaintClock();
                }

                var beat = 1 + 0.08f * Mathf.Sin(now * 3.4f);
                heart.rectTransform.localScale = new Vector3(beat, beat, 1);
                if (mode == Mode.Nest)
                    Wriggle(nest, now, wasHere);
                else
                    (nest.localRotation, nest.localScale) = (Quaternion.identity, Vector3.one);
                var hop = Mathf.Clamp01((now - saidAt) / 0.5f);
                status.rectTransform.localScale = Vector3.one * (1 + 0.1f * Mathf.Sin(hop * Mathf.PI));
                if (baby.gameObject.activeSelf)
                {
                    var breath = 0.014f * Mathf.Sin(now * 2.4f);
                    baby.rectTransform.localScale = new Vector3(1 - breath, 1 + breath, 1);
                }
            }
        }
    }
}
