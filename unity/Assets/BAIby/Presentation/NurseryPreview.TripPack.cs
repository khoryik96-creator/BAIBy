using System;
using System.Collections.Generic;
using BAIby.Application;
using BAIby.Character;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // Packing the bag for a pet trip (docs/pet-trips.md): who goes, a snack that says how far, a toy that says which road, and
    // a little gift if you like. The bag at the top fills up with them, on the place they lead to, or in its mist while the
    // household hasn't been there.
    public sealed partial class NurseryPreview
    {
        // The open backpack: a toy, a snack and a little gift behind its front pocket.
        private sealed class TripBagPicture
        {
            // The bag's own size, and where the toy, the snack and the gift stand out of it: the middle of each, how far it leans
            // to the left and how large it is.
            private const float Wide = 140, High = 150;
            private const float DropTime = 0.42f;
            private static readonly (Vector2 At, float Lean, float Size)[] Places =
            {
                (new Vector2(102, -14), -12, 72), (new Vector2(40, -20), 12, 72), (new Vector2(71, -45), 0, 54)
            };

            private readonly float unit;
            private readonly (Vector2 At, float Lean, float Size)[] places;
            private readonly Image[] things = new Image[Places.Length];
            private readonly string[] shown = new string[Places.Length];
            private readonly float[] dropped = new float[Places.Length];

            // Placed by its lower left corner.
            public RectTransform Root { get; }

            // `standing`: where its three things stand, when it is not a bag being packed.
            public TripBagPicture(string objectName, Transform parent, Vector2 anchor, float width,
                (Vector2 At, float Lean, float Size)[] standing = null)
            {
                places = standing ?? Places;
                unit = width / Wide;
                Root = Box(objectName, parent, anchor, anchor, Vector2.zero, Vector2.zero);
                Root.pivot = Vector2.zero;
                Root.sizeDelta = new Vector2(width, High * unit);
                Part("Bag Back", "BagBack");
                for (var i = 0; i < things.Length; i++)
                {
                    things[i] = ArtAt("Bag Thing " + i, Root, "Trips/Apple", Vector2.up, places[i].At * unit, places[i].Size * unit);
                    things[i].enabled = false;
                }

                Part("Bag Front", "BagFront");
            }

            private void Part(string objectName, string picture)
            {
                var image = Surface(Box(objectName, Root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero), Color.white);
                image.sprite = PackedArt("Trips/" + picture);
                image.enabled = image.sprite != null;
            }

            // The pictures of what is in it (null for nothing); what is new drops in, unless it was there all along.
            public void Show(string toy, string snack, string gift, bool drops = true)
            {
                var next = new[] { toy, snack, gift };
                for (var i = 0; i < things.Length; i++)
                {
                    if (next[i] != null)
                        SetArt(things[i], next[i]);
                    things[i].enabled = next[i] != null;
                    if (next[i] != shown[i])
                        dropped[i] = drops ? Time.unscaledTime : -10;
                    shown[i] = next[i];
                }

                Tick();
            }

            // Every frame it shows.
            public void Tick()
            {
                for (var i = 0; i < things.Length; i++)
                {
                    if (!things[i].enabled)
                        continue;
                    var age = Mathf.Clamp01((Time.unscaledTime - dropped[i]) / DropTime);
                    // It falls a little too far, and settles.
                    var fall = age < 0.7f ? Mathf.Lerp(64, -5, age * age / 0.49f) : Mathf.Lerp(-5, 0, (age - 0.7f) / 0.3f);
                    var rect = things[i].rectTransform;
                    rect.anchoredPosition = (places[i].At + new Vector2(0, fall)) * unit;
                    rect.localRotation = Quaternion.Euler(0, 0, places[i].Lean + 14 * (1 - age));
                    things[i].color = new Color(1, 1, 1, Mathf.Clamp01(age * 5));
                }
            }
        }

        private sealed class TripPack
        {
            public const float HeaderHeight = PageHead.Top + StarChip.Size + 14;
            private const float Foot = 164;
            private const float WhoTop = 4, WhoHeight = 92, NameEnd = 32;
            private const float LargestPlace = 480;
            private const float RowHead = 46;
            private const float GiftWidth = 118, GiftGap = 17;
            private const int MostPets = 6;
            private static readonly Sizes Roomy = new Sizes(32, 300, 26, 32, 155, 24, 114);
            private static readonly Sizes Tight = new Sizes(20, 244, 16, 24, 118, 14, 96);

            private readonly NurseryPreview game;
            private readonly Page page;
            private readonly Who[] who = new Who[MostPets];
            private readonly RectTransform place;
            private readonly RoadScene road;
            private readonly GameObject roadBox;
            private readonly Image mist;
            private readonly Image clouds;
            private readonly Image picture;
            private readonly RectTransform question;
            private readonly RectTransform words;
            private readonly Text name;
            private readonly Text when;
            private readonly Image clock;
            private readonly TripBagPicture bag;
            private readonly RectTransform rows;
            private readonly Choice[] snacks = new Choice[PetTrips.Snacks.Count];
            private readonly Choice[] toys = new Choice[PetTrips.Toys.Count];
            private readonly FaceDisc friend;
            private readonly Text giftLine;
            private readonly Strip gifts;
            private readonly (Text Title, Text Line)[] heads = new (Text, Text)[3];
            private readonly List<Gift> giftTiles = new List<Gift>();
            private readonly RectTransform footGround;
            private readonly Button go;
            private readonly Text goText;
            private bool footRaised;
            private float questionSize;
            private float questionTop;
            private float laidOut = -1;
            private TripStop shown;

            public GameObject Root => page.Root;
            public Text Feedback => page.Feedback;
            public Button First => snacks[0].Button;

            // What the page's height is made of, from top to bottom: the gap under the pets, the place, the gap under that, and in
            // the rows the gap from a heading to its cards, the cards, the gap to the next heading and the gifts.
            private readonly struct Sizes
            {
                public readonly float WhoGap, Place, PlaceGap, HeadGap, Card, CardGap, Gift;

                public Sizes(float whoGap, float place, float placeGap, float headGap, float card, float cardGap, float gift) =>
                    (WhoGap, Place, PlaceGap, HeadGap, Card, CardGap, Gift) = (whoGap, place, placeGap, headGap, card, cardGap, gift);

                // From one row's heading to the next one.
                public float Step => RowHead + HeadGap + Card + CardGap;
                public float Rows => 2 * Step + RowHead + HeadGap + Gift + 10;
                public float Height => WhoTop + WhoHeight + WhoGap + Place + PlaceGap + Rows;

                public static Sizes Between(Sizes a, Sizes b, float t) => new Sizes(Mathf.Lerp(a.WhoGap, b.WhoGap, t),
                    Mathf.Lerp(a.Place, b.Place, t), Mathf.Lerp(a.PlaceGap, b.PlaceGap, t), Mathf.Lerp(a.HeadGap, b.HeadGap, t),
                    Mathf.Lerp(a.Card, b.Card, t), Mathf.Lerp(a.CardGap, b.CardGap, t), Mathf.Lerp(a.Gift, b.Gift, t));
            }

            private sealed class Who
            {
                public Button Button;
                public Image Dashes;
                public FaceDisc Face;
                public Text Name;
                public Text Why;
                public int Slot;
            }

            // A snack or a toy to choose.
            private sealed class Choice
            {
                public Button Button;
                public Image Dashes;
                public Image Art;
                public Text Name;
                public (Image Ground, Text Label, Image Star) Hours;
            }

            private sealed class Gift
            {
                public Button Button;
                public Image Art;
                public (Image Ground, Text Label, Image Star) Count;
                public PetGift Kind;
            }

            public TripPack(NurseryPreview game, Page page)
            {
                this.game = game;
                this.page = page;
                page.SetFoot(Foot);
                var title = Label("Pack Heading", page.Header, "Pack the bag", 55, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero,
                    FontStyle.Bold);
                PlaceFromTop(title.rectTransform, 0, 1, PageHead.Top, PageHead.Top + StarChip.Size, 0, 110);
                var close = IconButton("Close pack", page.Header, "Close", game.LeaveTrips, Paper);
                Place((RectTransform)close.transform, Vector2.one, new Vector2(0, -PageHead.Top), new Vector2(StarChip.Size, StarChip.Size));

                var content = page.Content;
                for (var i = 0; i < who.Length; i++)
                    who[i] = BuildWho(content, i);
                var map = ArtButton("Pack map", content, "Map", () => game.ShowTripAlbum(0), Paper);
                Place((RectTransform)map.transform, Vector2.one, new Vector2(0, -WhoTop), new Vector2(WhoHeight, WhoHeight));

                // Where the bag leads: a road, a place in its mist, or one the household knows.
                place = Box("Pack Place", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                var ground = Surface(place, Sky);
                var corner = Px(22);
                SoftShapes.Radius(ground, corner);
                Edge(ground, 3);
                var rim = Px(3) - 0.6f;
                RectTransform Inside(string objectName) =>
                    Box(objectName, place, Vector2.zero, Vector2.one, new Vector2(rim, rim), new Vector2(-rim, -rim));
                Image Cover(string objectName)
                {
                    var image = Surface(Inside(objectName), Color.white);
                    image.gameObject.AddComponent<PictureShape>().Set(corner - rim, new Vector2(0.5f, 0.5f));
                    return image;
                }

                var roads = Inside("Pack Road");
                roadBox = roads.gameObject;
                road = new RoadScene("Pack", roads, 0.62f, corner - rim) { Foot = Px(62) };
                mist = Cover("Pack Mist");
                clouds = Cover("Pack Clouds");
                clouds.sprite = PackedArt("Trips/Clouds");
                picture = Cover("Pack Picture");
                question = Box("Pack Question", place, Vector2.up, Vector2.up, Vector2.zero, Vector2.zero);
                var disc = Surface(question, Paper);
                SoftShapes.Disc(disc);
                Edge(disc, 3);
                var mark = ArtAt("Pack Question Art", question, "Trips/QuestionSpot", new Vector2(0.5f, 0.5f), Vector2.zero, 104).rectTransform;
                (mark.anchorMin, mark.anchorMax, mark.sizeDelta) = (Vector2.one * 0.13f, Vector2.one * 0.87f, Vector2.zero);

                bag = new TripBagPicture("Pack Bag", place, new Vector2(1, 0), Px(142));
                words = Box("Pack Words", place, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
                var paper = Surface(words, Paper);
                SoftShapes.Radius(paper, Px(16));
                Edge(paper, 3);
                name = Label("Pack Place Name", words, "", 36, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                name.horizontalOverflow = HorizontalWrapMode.Overflow;
                PlaceFromTop(name.rectTransform, 0, 1, 10, 56, 24, 0);
                when = Label("Pack Time", words, "", 27, Secondary, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero);
                when.horizontalOverflow = HorizontalWrapMode.Overflow;
                clock = ArtAt("Pack Clock", words, "Clock", Vector2.up, new Vector2(24 + 16, -72), 34);

                rows = Box("Pack Rows", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                for (var i = 0; i < snacks.Length; i++)
                {
                    var snack = PetTrips.Snacks[i];
                    snacks[i] = BuildChoice(PetTrips.Name(snack), SnackArt(snack), () => game.PickSnack(snack));
                    snacks[i].Hours = Tag("Snack Hours", snacks[i].Button.transform, "Snack Hours Label");
                    ShowTag(snacks[i].Hours, PetTrips.Hours(snack) + " h", Paper);
                }

                for (var i = 0; i < toys.Length; i++)
                {
                    var toy = PetTrips.Toys[i];
                    toys[i] = BuildChoice(PetTrips.Name(toy), ToyArt(toy), () => game.PickToy(toy));
                }

                heads[0] = RowTitle("Snack", "How far?");
                heads[1] = RowTitle("Toy", "Which road?");
                heads[2] = RowTitle("Little gift", "");
                giftLine = heads[2].Line;
                friend = new FaceDisc("Pack Friend", rows, Vector2.up, Vector2.zero, 56, Cream);
                gifts = new Strip("Pack Gifts", rows, 0, 0, PagePad);

                // The button stays put while the page scrolls away under it.
                var foot = Box("Pack Foot", page.Root.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-StackWidth / 2, 0),
                    new Vector2(StackWidth / 2, Foot - 20));
                foot.SetSiblingIndex(foot.GetSiblingIndex() - 1); // under the page's note
                footGround = Box("Foot Ground", foot, Vector2.zero, new Vector2(1, 0.8f), new Vector2(-1200, -800), new Vector2(1200, 0));
                Surface(footGround, Cream);
                go = ActionButton("Off you go", foot, 0, 1, 37, 137, game.SendOff, Fern, Ink);
                SoftShapes.Radius(go.image, Px(18));
                goText = go.GetComponentInChildren<Text>();
                FitText(goText, 26, 39);
                SettleText(page.Root.transform);
            }

            private Who BuildWho(RectTransform content, int index)
            {
                var one = new Who();
                one.Button = Chunk("Pack pet " + index, content, () => game.PickTraveller(one.Slot), Paper);
                SoftShapes.Pill(one.Button.image);
                one.Dashes = Surface(Box("Dashes", one.Button.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero), Hex(0xC9AD8C));
                SoftShapes.Dashed(one.Dashes, WhoHeight / 2);
                one.Face = new FaceDisc("Pack pet Face " + index, one.Button.transform, new Vector2(0, 0.5f), new Vector2(WhoHeight / 2, 0), 72, Cream);
                one.Name = Label("Pack pet Name " + index, one.Button.transform, "", 33, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero,
                    FontStyle.Bold);
                one.Name.horizontalOverflow = HorizontalWrapMode.Overflow;
                one.Why = Label("Pack pet Why " + index, one.Button.transform, "", 24, Secondary, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one,
                    Vector2.zero);
                one.Why.horizontalOverflow = HorizontalWrapMode.Overflow;
                return one;
            }

            private Choice BuildChoice(string label, string art, Action pick)
            {
                var one = new Choice { Button = ActionButton("Pack " + label, rows, 0, 1, 0, 0, pick, Paper, Ink) };
                SoftShapes.Radius(one.Button.image, Px(18));
                one.Dashes = Surface(Box("Dashes", one.Button.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero), Hex(0xC9AD8C));
                SoftShapes.Dashed(one.Dashes, Px(18));
                one.Art = ArtAt("Pack Art", one.Button.transform, art, new Vector2(0.5f, 1), Vector2.zero, 84);
                one.Name = one.Button.GetComponentInChildren<Text>();
                SetRole(one.Name, TextRole.Heading);
                FitText(one.Name, 22, 29);
                return one;
            }

            private (Text Title, Text Line) RowTitle(string title, string line)
            {
                var heading = Label("Pack " + title + " Title", rows, title, 34, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero,
                    FontStyle.Bold);
                var quiet = Label("Pack " + title + " Line", rows, line, 27, Secondary, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero);
                return (heading, quiet);
            }

            public void ScrollToTop() => page.ScrollToTop();

            // Everything as it is chosen now.
            public void Show()
            {
                ShowWho();
                var (snack, toy) = (game.packSnack, game.packToy);
                shown = snack.HasValue && toy.HasValue ? PetTrips.Stop(snack.Value, toy.Value) : null;
                var known = shown != null && game.household.Trips.Knows(shown.Place);
                roadBox.SetActive(shown == null);
                if (shown == null)
                    road.Rest(toy ?? TripToy.Ball, !toy.HasValue);
                mist.gameObject.SetActive(shown != null);
                clouds.gameObject.SetActive(shown != null && !known);
                question.gameObject.SetActive(shown != null && !known);
                if (shown != null)
                    mist.sprite = PackedArt("Trips/Mist" + shown.Place);
                name.text = shown == null ? "Where to?" : known ? shown.Name : "Somewhere new!";
                when.text = shown != null ? game.PackTimes(snack.Value) : snack.HasValue ? "Now a toy" : toy.HasValue ? "Now a snack"
                    : "A snack and a toy first";
                clock.enabled = shown != null;
                var lead = shown != null ? 24 + 42 : 24;
                PlaceFromTop(when.rectTransform, 0, 1, 54, 92, lead, 0);
                Place(words, Vector2.zero, new Vector2(Px(12), Px(12)),
                    new Vector2(Mathf.Max(24 + TextWidth(name), lead + TextWidth(when)) + 26, 104));

                bag.Show(toy.HasValue ? ToyArt(toy.Value) : null, snack.HasValue ? SnackArt(snack.Value) : null,
                    game.packGift == PetGift.None ? null : GiftArt(game.packGift));
                var built = game.household.TripRooms;
                for (var i = 0; i < snacks.Length; i++)
                    Paint(snacks[i], PetTrips.Snacks[i] == snack, PetTrips.Has(PetTrips.Snacks[i], built), PetTrips.Name(PetTrips.Snacks[i]));
                for (var i = 0; i < toys.Length; i++)
                    Paint(toys[i], PetTrips.Toys[i] == toy, PetTrips.Has(PetTrips.Toys[i], built), PetTrips.Name(PetTrips.Toys[i]));
                ShowGifts(known);

                var (text, ready) = game.PackButton();
                goText.text = text;
                goText.color = ready ? Ink : Secondary;
                go.image.color = ready ? Fern : Mist;
                Sticker(go.image, 3, ready ? 5 : 0);
                laidOut = -1;
                Tick(0);
            }

            // What the household has no room for yet stays an outline that names the room (never a lock).
            private static void Paint(Choice one, bool chosen, bool had, string label)
            {
                one.Button.image.color = !had ? WithAlpha(Paper, 0) : chosen ? Honey : Paper;
                Sticker(one.Button.image, had ? 3 : 0, had ? 4 : 0);
                one.Dashes.enabled = !had;
                one.Art.color = new Color(1, 1, 1, had ? 1 : 0.4f);
                one.Name.text = label;
                one.Name.color = had ? Ink : Secondary;
            }

            // Whoever is awake at home; those that can't go say why. The one that goes is yellow.
            private void ShowWho()
            {
                var pets = game.PetsAtHome();
                var width = StackWidth - WhoHeight - 24;
                // With more pets than fit, those that stay show their faces only; and the name of the one that goes is cut to the
                // room they leave (the button below tells why it can't go).
                for (var pass = 0; pass < 3; pass++)
                {
                    var small = pass > 0;
                    var cut = pass == 2;
                    var gap = cut ? 10 : 18;
                    var x = 0f;
                    for (var i = 0; i < who.Length; i++)
                    {
                        var one = who[i];
                        one.Button.gameObject.SetActive(i < pets.Count);
                        if (i >= pets.Count)
                            continue;
                        var pet = pets[i];
                        var chosen = pet.Slot == game.packSlot;
                        var wait = game.household.CanTravel(pet.Slot);
                        one.Slot = pet.Slot;
                        one.Face.ShowPet(game.PictureOf(game.PetPortrait(pet.PetState)));
                        one.Button.image.color = chosen ? Honey : wait == TripWait.None ? Paper : WithAlpha(Paper, 0);
                        Sticker(one.Button.image, chosen || wait == TripWait.None ? 3 : 0, chosen || wait == TripWait.None ? 4 : 0);
                        one.Dashes.enabled = !chosen && wait != TripWait.None;
                        var spoken = chosen || !small;
                        one.Name.enabled = spoken;
                        one.Why.enabled = spoken && !cut && wait != TripWait.None;
                        one.Name.text = pet.Name;
                        one.Name.color = chosen ? Ink : Secondary;
                        one.Name.fontSize = chosen ? 33 : 30;
                        if (cut && chosen)
                            Shorten(one.Name, 25, width - pets.Count * WhoHeight - (pets.Count - 1) * gap - NameEnd);
                        one.Why.text = TripWaitWord(wait);
                        one.Why.color = chosen ? Ink : Secondary;
                        PlaceFromTop(one.Name.rectTransform, 0, 1, one.Why.enabled ? 9 : 0, one.Why.enabled ? 51 : WhoHeight, WhoHeight, 0);
                        PlaceFromTop(one.Why.rectTransform, 0, 1, 47, 79, WhoHeight, 0);
                        var wide = spoken ? WhoHeight + Mathf.Max(TextWidth(one.Name), one.Why.enabled ? TextWidth(one.Why) : 0) + NameEnd : WhoHeight;
                        Place((RectTransform)one.Button.transform, Vector2.up, new Vector2(x, -WhoTop), new Vector2(wide, WhoHeight));
                        x += wide + gap;
                    }

                    if (x - gap <= width)
                        break;
                }
            }

            // Makes a line fit: smaller first, then with its end cut off.
            private static void Shorten(Text text, int smallest, float room)
            {
                while (text.fontSize > smallest && TextWidth(text) > room)
                    text.fontSize--;
                var words = text.text;
                for (var length = words.Length - 1; length > 0 && TextWidth(text) > room; length--)
                    if (!char.IsHighSurrogate(words[length - 1]))
                        text.text = words.Substring(0, length).TrimEnd() + "…";
            }

            private void ShowGifts(bool known)
            {
                var shelf = game.household.GiftsToPack;
                while (giftTiles.Count < shelf.Count)
                    giftTiles.Add(BuildGift(giftTiles.Count));
                for (var i = 0; i < giftTiles.Count; i++)
                {
                    var tile = giftTiles[i];
                    tile.Button.gameObject.SetActive(i < shelf.Count);
                    if (i >= shelf.Count)
                        continue;
                    tile.Kind = shelf[i].Gift;
                    SetArt(tile.Art, GiftArt(tile.Kind));
                    tile.Button.image.color = tile.Kind == game.packGift ? Honey : Paper;
                    ShowTag(tile.Count, "×" + shelf[i].Count, Paper);
                }

                gifts.SetWidth(shelf.Count * (GiftWidth + GiftGap) - GiftGap, false);
                friend.Ground.gameObject.SetActive(known);
                if (known)
                    friend.ShowPet(game.FriendPicture(shown));
                giftLine.text = known ? "“" + shown.Clue + "”" : shelf.Count > 0 ? "For a friend, if you meet one." : "Pets bring some home from trips.";
            }

            // A friend's face stands between the heading and its clue. A long clue takes two lines, about as long as each other.
            private void LayOutGiftLine(float top)
            {
                var after = TextWidth(heads[2].Title);
                friend.Ground.rectTransform.anchoredPosition = new Vector2(after + 18 + 28, -top - RowHead / 2);
                var left = after + (friend.Ground.gameObject.activeSelf ? 86 : 20);
                var room = StackWidth - left;
                giftLine.fontSize = 27;
                while (giftLine.fontSize > 25 && TextWidth(giftLine) > room)
                    giftLine.fontSize--;
                PlaceFromTop(giftLine.rectTransform, 0, 1, top, top + RowHead + 2, left, TextWidth(giftLine) > room ? room - Balance(giftLine, room) : 0);
            }

            private Gift BuildGift(int index)
            {
                var one = new Gift();
                one.Button = Chunk("Pack gift " + index, gifts.Cards, () => game.PickGift(one.Kind), Paper);
                SoftShapes.Radius(one.Button.image, Px(16));
                one.Art = ArtAt("Gift Art", one.Button.transform, "Trips/Leaf", new Vector2(0.5f, 0.5f), new Vector2(0, -5), 78);
                one.Count = Tag("Gift Count", one.Button.transform, "Gift Count Label");
                return one;
            }

            // Every frame.
            public void Tick(float delta)
            {
                page.Tick();
                if (!Root.activeSelf)
                    return;
                if (footRaised != page.NoteShows)
                {
                    // While there is a note over the button, the page goes under both and doesn't show between them.
                    footRaised = page.NoteShows;
                    footGround.offsetMax = new Vector2(1200, footRaised ? 80 : 0);
                }

                Layout();
                bag.Tick();
                if (roadBox.activeSelf)
                    road.Tick(delta);
                // A place the household knows, once its picture is painted.
                var sprite = shown != null && !question.gameObject.activeSelf ? game.TripArtist.Place(shown.Place, false).Look() : null;
                picture.sprite = sprite;
                picture.enabled = sprite != null;
                Place(question, new Vector2(0, 1), new Vector2(Px(122) - questionSize / 2,
                    -questionTop + Px(4) * Mathf.Cos(Time.unscaledTime * 1.96f)), new Vector2(questionSize, questionSize));
            }

            // The place takes the height that is left, so on most phones everything is in view at once. With too little of it (a
            // phone's browser keeps some for its bars) all of it moves closer together: the gaps and the pictures, never the words.
            private void Layout()
            {
                var height = ((RectTransform)Root.transform).rect.height;
                if (Mathf.Approximately(height, laidOut) || height <= 0)
                    return;
                laidOut = height;
                var spare = height - HeaderHeight - Foot - Roomy.Height;
                var sizes = Sizes.Between(Roomy, Tight, -spare / (Roomy.Height - Tight.Height));
                var tall = Mathf.Min(sizes.Place + Mathf.Max(0, spare), LargestPlace);
                var top = WhoTop + WhoHeight + sizes.WhoGap;
                PlaceFromTop(place, 0, 1, top, top + tall);
                var small = Mathf.Min(1, tall / Roomy.Place);
                bag.Root.localScale = new Vector3(small, small, 1);
                bag.Root.anchoredPosition = new Vector2(-Px(150), -Px(14)) * small;
                // The question mark floats over the words.
                var over = tall - Px(12) - 104;
                questionSize = Mathf.Min(Px(76), over - Px(20));
                questionTop = (over - questionSize) / 2;
                top += tall + sizes.PlaceGap;
                PlaceFromTop(rows, 0, 1, top, top + sizes.Rows);
                page.SetHeight(top + sizes.Rows);

                for (var i = 0; i < heads.Length; i++)
                {
                    PlaceFromTop(heads[i].Title.rectTransform, 0, 1, i * sizes.Step, i * sizes.Step + RowHead);
                    PlaceFromTop(heads[i].Line.rectTransform, 0, 1, i * sizes.Step, i * sizes.Step + RowHead + 2, TextWidth(heads[i].Title) + 16, 0);
                }

                LayOutGiftLine(2 * sizes.Step);
                LayOut(snacks, RowHead + sizes.HeadGap, sizes.Card);
                LayOut(toys, sizes.Step + RowHead + sizes.HeadGap, sizes.Card);
                // (their tags stand 24 over the gifts, their lips under them)
                var shelf = 2 * sizes.Step + RowHead + sizes.HeadGap;
                gifts.Move(shelf - 24, shelf + sizes.Gift + 14);
                for (var i = 0; i < giftTiles.Count; i++)
                {
                    Place((RectTransform)giftTiles[i].Button.transform, Vector2.up, new Vector2(i * (GiftWidth + GiftGap), -24), new Vector2(GiftWidth, sizes.Gift));
                    giftTiles[i].Art.rectTransform.sizeDelta = Vector2.one * Mathf.Min(78, sizes.Gift - 24);
                }
            }

            // A row of three cards, each with its name under its picture.
            private static void LayOut(Choice[] row, float top, float height)
            {
                for (var i = 0; i < row.Length; i++)
                {
                    PlaceFromTop((RectTransform)row[i].Button.transform, i / 3f, (i + 1) / 3f, top, top + height, i == 0 ? 3 : 9, i == 2 ? 3 : 9);
                    var art = row[i].Art.rectTransform;
                    art.sizeDelta = Vector2.one * Mathf.Min(84, height - 54);
                    art.anchoredPosition = new Vector2(0, -(height - 48) / 2 - 8.5f);
                    PlaceFromTop(row[i].Name.rectTransform, 0, 1, height - 48, height - 6, 8, 8);
                }
            }
        }
    }
}
