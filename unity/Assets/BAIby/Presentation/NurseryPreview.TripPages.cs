using System;
using System.Collections.Generic;
using System.Globalization;
using BAIby.Application;
using BAIby.Character;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // What trips add up to (docs/pet-trips.md): the map with its nine places, the postcards from them, a passport for every pet,
    // and a page for each place with the friend who lives there. A postcard opens large with a tap.
    public sealed partial class NurseryPreview
    {
        private const int MapTab = 0, CardsTab = 1, PassportTab = 2;

        private TripAlbum tripAlbum;
        private PlacePage placePage;
        private CardView cardView;
        // The tab that is open, or was when a place was opened from it.
        private int albumTab;
        // The trip screen the album was opened over, to go back to; null when it was opened from elsewhere.
        private TripScreen? albumFrom;
        // The pet whose passport is open.
        private int passportSlot = -1;
        // The postcard that is open large, over the page it is on.
        private Postcard cardShown;

        // The Pet trips page. Opened from a place, it is as it was left.
        private void ShowTripAlbum(int tab)
        {
            var back = view == HouseholdView.Trip && tripScreen == TripScreen.Place;
            if (!back)
                EnterAlbum();
            albumTab = tab;
            cardShown = null;
            SetTripScreen(TripScreen.Album);
            tripAlbum.Show(tab, !back);
            tripAlbum.Tabs[tab].Select();
        }

        // The Pet trips page or a place's is opened from elsewhere: where closing it leads back to, and whose passport it begins
        // with (whose bag was just opened, who is out, or whose room it is).
        private void EnterAlbum()
        {
            var unpacked = view == HouseholdView.Trip && tripScreen == TripScreen.Prize;
            if (view != HouseholdView.Trip || unpacked)
                albumFrom = null;
            else if (tripScreen == TripScreen.Pack || tripScreen == TripScreen.Way || tripScreen == TripScreen.Ask)
                albumFrom = tripScreen;
            passportSlot = unpacked ? openedBag.Trip.Slot : ShownTrip?.Slot ?? (household.Active?.PetState != null ? household.Active.Slot : -1);
        }

        private void CloseTripAlbum()
        {
            var from = albumFrom;
            albumFrom = null;
            if (from == TripScreen.Pack && ShownTrip == null && PetsAtHome().Count > 0)
            {
                // The bag, as it was left.
                SetTripScreen(TripScreen.Pack);
                tripPack.Show();
                tripPack.First.Select();
            }
            else if (from == TripScreen.Way || from == TripScreen.Ask)
                OpenTrip();
            else
                LeaveTrips();
        }

        // The page of a place. Opened from elsewhere than the map or the postcards, the way back leads to the map.
        private void ShowTripPlace(TripPlace place)
        {
            if (view != HouseholdView.Trip || tripScreen != TripScreen.Album)
            {
                EnterAlbum();
                albumTab = MapTab;
                tripAlbum.StartAt(place);
            }

            cardShown = null;
            SetTripScreen(TripScreen.Place);
            placePage.Show(PetTrips.Stop(place));
            placePage.Back.Select();
        }

        // A place on the map: its page, or a bag with what leads there while nobody has been there yet.
        private void PickPlace(TripStop stop)
        {
            if (household.Trips.Knows(stop.Place))
            {
                ShowTripPlace(stop.Place);
                return;
            }

            if (ShownTrip is TripRecord trip)
                tripAlbum.Feedback.text = trip.Stop.Place != stop.Place || !trip.Left || trip.IsHome ? OneAtATime(trip)
                    : trip.Share(household.Now) <= 0.5 ? $"{NameOf(trip)} is on the way there now!" : $"{NameOf(trip)} is on the way home from there!";
            else if (!PetTrips.Has(stop.Toy, household.HomeBuilt))
                tripAlbum.Feedback.text = ComesWith(PetTrips.Name(stop.Toy), PetTrips.BroughtBy(stop.Toy));
            else if (!PetTrips.Has(stop.Snack, household.HomeBuilt))
                tripAlbum.Feedback.text = ComesWith(PetTrips.Name(stop.Snack), PetTrips.BroughtBy(stop.Snack));
            else if (PetsAtHome().Count == 0)
                tripAlbum.Feedback.text = "Trips are for pets that are awake.";
            else
                ShowTripPack(stop.Snack, stop.Toy);
        }

        private string NameOf(TripRecord trip) => FindCompanion(trip.Slot).Name;

        private string OneAtATime(TripRecord trip) => trip.IsHome ? $"{NameOf(trip)} is home with a full bag!"
            : trip.Left ? $"One trip at a time. {NameOf(trip)} is out now." : $"One trip at a time. {NameOf(trip)} is all packed.";

        private void OpenCard(Postcard card)
        {
            cardShown = card;
            cardView.Show(card);
            ApplyHouseholdView();
            cardView.Close.Select();
        }

        private void CloseCard()
        {
            cardShown = null;
            ApplyHouseholdView();
        }

        // Rays that turn slowly over the whole screen, in the colours of what they are behind. A tap on them is the screen's.
        private sealed class RaySky
        {
            private readonly Image sky;
            private readonly RectTransform rays;
            private readonly Image rayImage;
            private readonly SunRays burst;

            public RaySky(Transform root, Action tap)
            {
                sky = Surface(Box("Sky", root, Vector2.zero, Vector2.one, new Vector2(-800, -800), new Vector2(800, 800)), Sky);
                sky.raycastTarget = true;
                var button = sky.gameObject.AddComponent<Button>();
                button.transition = Selectable.Transition.None;
                button.onClick.AddListener(() => tap());
                rays = Box("Rays", root, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-1500, -1500), new Vector2(1500, 1500));
                rayImage = Surface(rays, Paper);
                burst = rays.gameObject.AddComponent<SunRays>();
            }

            public void Paint(PrizeKind kind, TripToy road)
            {
                burst.Set(0);
                switch (kind)
                {
                    case PrizeKind.Lucky:
                        burst.Set(30, Hex(0xFFD0D9), Butter, Hex(0xCBE9BF), Hex(0xC5E5FB), Hex(0xDDD0FC));
                        sky.color = Butter;
                        break;
                    case PrizeKind.Friend:
                    case PrizeKind.Backpack:
                        (sky.color, rayImage.color) = (Hex(0xFFEDBC), Hex(0xFFE09A));
                        break;
                    case PrizeKind.Present:
                        (sky.color, rayImage.color) = (Hex(0xFFE3E8), Hex(0xFFD0D9));
                        break;
                    default:
                        (sky.color, rayImage.color) = road == TripToy.Ball ? (FernSoft, Hex(0xCBE9BF))
                            : road == TripToy.Bucket ? (Sky, Hex(0xC5E5FB)) : (Lilac, Hex(0xDDD0FC));
                        break;
                }
            }

            // How far down the screen they come from.
            public void SetMiddle(float down) => rays.anchoredPosition = new Vector2(0, -down);

            public void Turn(float now) => rays.localRotation = Quaternion.Euler(0, 0, now * 5 % 360);
        }

        // A postcard from the album, large: who was there, and when.
        private sealed class CardView
        {
            private readonly NurseryPreview game;
            private readonly RectTransform root;
            private readonly RaySky sky;
            private readonly RectTransform column;
            private readonly BigPostcard postcard;
            private readonly RectTransform said;
            private readonly Text words;
            private float shownAt;

            public GameObject Root => root.gameObject;
            public Button Close { get; }

            public CardView(NurseryPreview game, Transform layer)
            {
                this.game = game;
                root = Box("Trip Card", layer, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                sky = new RaySky(root, game.CloseCard);
                var middle = new Vector2(0.5f, 0.5f);
                column = Box("Column", root, middle, middle, Vector2.zero, Vector2.zero);
                said = Box("Trip Card Who", column, middle, middle, Vector2.zero, Vector2.zero);
                var pill = Surface(said, Paper);
                SoftShapes.Radius(pill, Px(18));
                Edge(pill, 3);
                words = Label("Trip Card Who Text", said, "", 30, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                SetRole(words, TextRole.Strong);
                words.horizontalOverflow = HorizontalWrapMode.Overflow;
                postcard = new BigPostcard("Open Postcard", column);
                postcard.Root.anchorMin = postcard.Root.anchorMax = middle;
                Close = IconButton("Close postcard", root, "Close", game.CloseCard, Paper);
                Place((RectTransform)Close.transform, new Vector2(0.5f, 1), Vector2.zero, new Vector2(StarChip.Size, StarChip.Size));
                ((RectTransform)Close.transform).anchoredPosition = new Vector2((StackWidth - StarChip.Size) / 2, -PageHead.Top);
                Root.SetActive(false);
                SettleText(root);
            }

            public void Show(Postcard card)
            {
                var met = card.Card == TripCard.Friend || card.Card == TripCard.BestFriends;
                sky.Paint(card.Card == TripCard.Lucky ? PrizeKind.Lucky : met ? PrizeKind.Friend : PrizeKind.Postcard, card.Stop.Toy);
                postcard.Show(card, game.TripArtist.Postcard(card, false), met ? game.FriendPicture(card.Stop) : default, false);
                words.text = $"{card.Name} · {game.household.TripClock(card.At).ToString("d MMMM yyyy", CultureInfo.InvariantCulture)}";
                shownAt = Time.unscaledTime;
                Tick();
            }

            public void Tick()
            {
                if (!Root.activeSelf && game.cardShown == null)
                    return;
                // The card with its line under it, in the middle of what the cross leaves.
                var gap = Px(34);
                var foot = Px(46);
                var tall = postcard.Height + gap + foot;
                var room = root.rect.height - PageHead.Bottom - Px(20);
                var scale = Mathf.Clamp(room / tall, 0.3f, 1);
                column.localScale = Vector3.one * scale;
                var lift = Mathf.Min(Px(30), (root.rect.height - tall * scale) / 2 - PageHead.Bottom * 0.5f);
                column.anchoredPosition = new Vector2(0, -PageHead.Bottom / 2 + Mathf.Max(0, lift));
                var age = Time.unscaledTime - shownAt;
                postcard.Tick(age);
                postcard.Root.anchoredPosition = new Vector2(0, (gap + foot) / 2 + postcard.Drop);
                var half = TextWidth(words) / 2 + Px(20);
                said.offsetMin = new Vector2(-half, -tall / 2);
                said.offsetMax = new Vector2(half, -tall / 2 + foot);
                said.localScale = Vector3.one * Spring((age - 0.3f) / 0.3f);
                sky.SetMiddle(root.rect.height / 2 - column.anchoredPosition.y - (gap + foot) / 2 * scale);
                sky.Turn(Time.unscaledTime);
            }
        }

        // A postcard's place among the five of its trip: the card, a little askew, or a dashed gap. A tap opens it large.
        private sealed class CardSlot
        {
            private static readonly float[] Turns = { 2, -1.5f, 1, -2, 1.5f };

            private readonly NurseryPreview game;
            private readonly TripCard card;
            private readonly GameObject gap;
            private readonly Button button;
            private readonly Image mist;
            private readonly Image photo;
            private readonly GameObject fresh;
            private Postcard postcard;
            private TripPictures.Page page;
            // When its picture was ready; below 0 while it is being painted.
            private float came;
            private bool waited;

            public CardSlot(NurseryPreview game, string objectName, Transform parent, TripCard card, Vector2 at, Vector2 size)
            {
                this.game = game;
                this.card = card;
                gap = Gap(objectName + " Gap", parent, at, size, Px(10)).gameObject;
                button = Chunk(objectName, parent, () => game.OpenCard(postcard), Color.white);
                SoftShapes.Radius(button.image, Px(10));
                Sticker(button.image, 2.5f, 0);
                var rect = (RectTransform)button.transform;
                Place(rect, Vector2.up, Vector2.zero, size);
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = at + new Vector2(size.x, -size.y) / 2;
                rect.localRotation = Quaternion.Euler(0, 0, Turns[(int)card - 1]);
                mist = Picture("Mist", rect);
                photo = Picture("Photo", rect);

                var chip = Box("New", rect, Vector2.one, Vector2.one, Vector2.zero, Vector2.zero);
                var pill = Surface(chip, Berry);
                SoftShapes.Pill(pill);
                Edge(pill);
                var label = Label("New Label", chip, "New!", 24, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                SetRole(label, TextRole.Strong);
                Place(chip, Vector2.one, new Vector2(Px(6), Px(11)), new Vector2(TextWidth(label) + Px(16), Px(22)));
                fresh = chip.gameObject;
            }

            private static Image Picture(string objectName, Transform card)
            {
                var rim = Px(6.5f);
                var image = Surface(Box(objectName, card, Vector2.zero, Vector2.one, new Vector2(rim, rim), new Vector2(-rim, -rim)), Color.white);
                image.gameObject.AddComponent<PictureShape>().Set(Px(5), new Vector2(0.5f, 0.5f));
                return image;
            }

            public void Show(TripStop stop)
            {
                postcard = game.household.Trips.CardOf(stop.Place, card);
                gap.SetActive(postcard == null);
                button.gameObject.SetActive(postcard != null);
                page = null;
                (came, waited) = (-1, false);
                photo.enabled = false;
                if (postcard == null)
                    return;
                button.image.color = card == TripCard.BestFriends ? Honey : Color.white;
                mist.sprite = PackedArt("Trips/Mist" + stop.Place);
                mist.enabled = mist.sprite != null;
                fresh.SetActive(game.freshCards.Contains((stop.Place, card)));
                page = game.TripArtist.Postcard(postcard, true);
            }

            // Every frame it is in view: the picture comes out of the mist once it is painted.
            public void Tick()
            {
                if (page == null)
                    return;
                var sprite = page.Look();
                if (sprite == null)
                {
                    (came, waited) = (-1, true);
                    photo.enabled = false;
                    mist.enabled = mist.sprite != null;
                    return;
                }

                if (came < 0)
                    came = Time.unscaledTime - (waited ? 0 : 1);
                photo.sprite = sprite;
                photo.enabled = true;
                var clear = Mathf.Clamp01((Time.unscaledTime - came) / 0.25f);
                photo.color = new Color(1, 1, 1, clear);
                mist.enabled = clear < 1 && mist.sprite != null;
            }
        }

        // Something still to find: a dashed outline with a question mark, or with a pale picture of what it could be.
        private static RectTransform Gap(string objectName, Transform parent, Vector2 at, Vector2 size, float radius, string art = null)
        {
            var root = Box(objectName, parent, Vector2.up, Vector2.up, Vector2.zero, Vector2.zero);
            Place(root, Vector2.up, at, size);
            Dashes(root, radius);
            if (art != null)
                ArtAt(objectName + " Art", root, art, new Vector2(0.5f, 0.5f), Vector2.zero, Px(42)).color = new Color(1, 1, 1, 0.42f);
            else
                SetRole(Label(objectName + " Mark", root, "?", 44, Hex(0x8A6A4F), TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero,
                    FontStyle.Bold), TextRole.Heading);
            return root;
        }

        private static void Dashes(RectTransform root, float radius)
        {
            Surface(root, Hex(0xC9AD8C));
            root.gameObject.AddComponent<DashShape>().Set(radius, Px(2.5f), Px(6), Px(4.5f));
        }

        // A place's round picture.
        private static Image Spot(string objectName, Transform parent, Vector2 anchor, Vector2 at, float size, float outline)
        {
            var ground = Surface(Box(objectName, parent, anchor, anchor, at - Vector2.one * size / 2, at + Vector2.one * size / 2), Paper);
            SoftShapes.Disc(ground);
            Edge(ground, outline);
            return SpotPicture(objectName + " Picture", ground.transform, size, outline);
        }

        private static Image SpotPicture(string objectName, Transform ground, float size, float outline)
        {
            var rim = Px(outline) - 0.6f;
            var picture = Surface(Box(objectName, ground, Vector2.zero, Vector2.one, new Vector2(rim, rim), new Vector2(-rim, -rim)), Color.white);
            picture.gameObject.AddComponent<PictureShape>().Set(size / 2 - rim, new Vector2(0.5f, 0.5f));
            return picture;
        }

        // The Pet trips page: a tab for the map, one for the postcards and one for the passports.
        private sealed class TripAlbum
        {
            private const float TabsHeight = 112;
            public const float HeaderHeight = PageHead.Bottom + TabsHeight + 22;
            private const float Foot = 60;

            private static readonly (string Name, string Label, string Icon)[] Names =
            {
                ("Trips Map Tab", "Map", "Map"), ("Trips Postcards Tab", "Postcards", "Postcard"), ("Trips Passport Tab", "Passport", "Passport")
            };

            private readonly Page page;
            private readonly TabBar tabs;
            private readonly GameObject mapEdge;
            private readonly TripMap map;
            private readonly TripBooks books;
            private readonly TripPassport passport;
            private readonly NurseryPreview game;
            // The tab that stands where it was left, and the place the map is to begin with.
            private int placed = -1;
            private TripPlace? startAt;

            public GameObject Root => page.Root;
            public Text Feedback => page.Feedback;
            public Button[] Tabs => tabs.Buttons;

            public TripAlbum(NurseryPreview game, Page page)
            {
                this.game = game;
                this.page = page;
                page.SetFoot(Foot);
                var head = new PageHead("Trips Heading", page.Header, "Close trips", game.CloseTripAlbum, null);
                head.Title.text = "Pet trips";
                head.Show();
                tabs = new TabBar("Trips Tabs", page.Header, Names, tab =>
                {
                    Clicked();
                    game.albumTab = tab;
                    Show(tab, true);
                });
                tabs.PlaceInHeader(PageHead.Bottom, TabsHeight);
                // The map starts at a line; the others are open at the top.
                var edge = Surface(Box("Map Edge", page.Header, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-360 - Px(3), 0),
                    new Vector2(360 + Px(3), Px(3))), Ink);
                mapEdge = edge.gameObject;
                map = new TripMap(game, page.Content);
                books = new TripBooks(game, page.Content);
                passport = new TripPassport(game, page.Content, () => Show(PassportTab, false));
                SettleText(page.Root.transform);
            }

            // The way back from the page of this place leads here for the first time.
            public void StartAt(TripPlace place) => (placed, startAt) = (-1, place);

            // `fresh`: from its start, not where it was left.
            public void Show(int tab, bool fresh)
            {
                tabs.Show(tab);
                mapEdge.SetActive(tab == MapTab);
                map.Root.SetActive(tab == MapTab);
                books.Root.SetActive(tab == CardsTab);
                passport.Root.SetActive(tab == PassportTab);
                var height = tab == MapTab ? map.Show() : tab == CardsTab ? books.Show() : passport.Show();
                page.SetHeight(tab == MapTab ? height - Foot : height);
                if (fresh)
                    startAt = null;
                else if (tab == placed)
                    return;
                placed = tab;
                page.Feedback.text = string.Empty;
                // Home is at the foot of the map, and the way out into the world leads up from there.
                if (tab == MapTab)
                    page.ScrollToEnd(map.Highest(startAt));
                else
                    page.ScrollToTop();
            }

            public void Tick()
            {
                page.Tick();
                if (!Root.activeSelf)
                    return;
                if (map.Root.activeSelf)
                    map.Tick();
                if (books.Root.activeSelf)
                    books.Tick(page);
            }
        }

        // The map: home at its foot, the three roads out of it, and three places along each. A place nobody has been to is in
        // mist, and the pet that is out is on its road.
        private sealed class TripMap
        {
            // In mockup pixels from the picture's upper left corner: a column for each road, a row for each snack, home.
            private const float High = 690;
            private static readonly float[] Columns = { 104, 211, 318 };
            private static readonly float[] Rows = { 462, 306, 150 };
            private static readonly Vector2 Home = new Vector2(211, 634);
            private const float Bend = 560, NodeSize = 84;

            private sealed class Node
            {
                public TripStop Stop;
                public Image Picture;
                public GameObject Clouds;
                public GameObject Mark;
                public GameObject Name;
            }

            private readonly NurseryPreview game;
            private readonly RectTransform root;
            private readonly Image picture;
            private readonly List<Node> nodes = new List<Node>();
            private readonly FaceDisc walker;

            public GameObject Root => root.gameObject;

            public TripMap(NurseryPreview game, RectTransform content)
            {
                this.game = game;
                root = Box("Trip Map", content, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-360, -Px(High)), new Vector2(360, 0));
                // On a wide screen the map has sides, and on a tall one its meadow goes on.
                Surface(Box("Map Sides", root, Vector2.zero, Vector2.one, new Vector2(-Px(3), -800), new Vector2(Px(3), 0)), Ink);
                Surface(Box("Map Meadow", root, Vector2.zero, Vector2.one, new Vector2(0, -800), Vector2.zero), Hex(0x84CB76));
                picture = Surface(Box("Map Picture", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero), Color.white);
                foreach (var stop in PetTrips.Stops)
                    nodes.Add(BuildNode(stop));
                for (var i = 0; i < Rows.Length; i++)
                    BuildSign(PetTrips.Snacks[i], Rows[i]);
                for (var i = 0; i < Columns.Length; i++)
                {
                    var disc = Surface(At("Map Toy " + i, Columns[i], 551, 46, 46), Paper);
                    SoftShapes.Disc(disc);
                    Edge(disc, 3);
                    ArtAt("Map Toy Art", disc.transform, ToyArt(PetTrips.Toys[i]), new Vector2(0.5f, 0.5f), Vector2.zero, Px(32));
                }

                ArtAt("Map Home", root, "House", Vector2.up, new Vector2(Px(Home.x), -Px(630)), Px(72));
                walker = new FaceDisc("Map Traveller", root, Vector2.up, Vector2.zero, Px(46), Honey);
            }

            // A part of the map around a point of it.
            private RectTransform At(string objectName, float x, float y, float width, float height) =>
                Box(objectName, root, Vector2.up, Vector2.up, new Vector2(Px(x - width / 2), -Px(y + height / 2)), new Vector2(Px(x + width / 2), -Px(y - height / 2)));

            private Node BuildNode(TripStop stop)
            {
                var (x, y) = (Columns[(int)stop.Toy - 1], Rows[(int)stop.Snack - 1]);
                var button = Chunk("Map " + stop.Place, root, () => game.PickPlace(stop), Paper);
                SoftShapes.Disc(button.image);
                Sticker(button.image);
                Place((RectTransform)button.transform, Vector2.up, new Vector2(Px(x - NodeSize / 2), -Px(y - NodeSize / 2)), Vector2.one * Px(NodeSize));
                var node = new Node { Stop = stop, Picture = SpotPicture("Map Place", button.transform, Px(NodeSize), 3) };
                var clouds = SpotPicture("Map Clouds", button.transform, Px(NodeSize), 3);
                clouds.sprite = PackedArt("Trips/Clouds");
                node.Clouds = clouds.gameObject;
                node.Mark = ArtAt("Map Question", button.transform, "Trips/QuestionSpot", new Vector2(0.5f, 0.5f), Vector2.zero, Px(46)).gameObject;

                var chip = Box("Map Name", button.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, Vector2.zero);
                var pill = Surface(chip, Paper);
                SoftShapes.Pill(pill);
                Edge(pill);
                var label = Label("Map Name Label", chip, stop.ShortName, 27, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
                SetRole(label, TextRole.Strong);
                var half = TextWidth(label) / 2 + Px(11);
                (chip.offsetMin, chip.offsetMax) = (new Vector2(-half, -Px(21)), new Vector2(half, Px(6)));
                node.Name = chip.gameObject;
                return node;
            }

            // What takes a pet this far, and for how long it is away.
            private void BuildSign(TripSnack snack, float y)
            {
                ArtAt("Map Snack " + snack, root, SnackArt(snack), Vector2.up, new Vector2(Px(29), -Px(y - 14)), Px(40));
                var chip = At("Map Hours " + snack, 29, y + 14, 40, 22);
                var pill = Surface(chip, Paper);
                SoftShapes.Pill(pill);
                Edge(pill);
                SetRole(Label("Map Hours Label", chip, PetTrips.Hours(snack) + " h", 24, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero,
                    FontStyle.Bold), TextRole.Strong);
            }

            public float Show()
            {
                foreach (var node in nodes)
                {
                    var known = game.household.Trips.Knows(node.Stop.Place);
                    node.Picture.sprite = PackedArt((known ? "Trips/Spot" : "Trips/Mist") + node.Stop.Place);
                    node.Clouds.SetActive(!known);
                    node.Mark.SetActive(!known);
                    node.Name.SetActive(known);
                }

                Tick();
                return Px(High);
            }

            // How far up the map there is something to look at now: the pet that is out, and this place.
            public float Highest(TripPlace? place)
            {
                var top = walker.Ground.gameObject.activeSelf ? -walker.Ground.rectTransform.anchoredPosition.y - Px(23) : Px(High);
                if (place is TripPlace one)
                    top = Mathf.Min(top, Px(Rows[(int)PetTrips.Stop(one).Snack - 1] - NodeSize / 2));
                return top - Px(16);
            }

            // Every frame it shows.
            public void Tick()
            {
                picture.sprite = Scenery("Map");
                picture.enabled = picture.sprite != null;
                var trip = game.ShownTrip;
                var away = trip != null && !trip.IsHome;
                walker.Ground.gameObject.SetActive(away);
                if (!away)
                    return;
                walker.ShowPet(game.PictureOf(game.PetPortrait(game.FindCompanion(trip.Slot).PetState)));
                var share = (float)trip.Share(game.household.Now);
                var at = OnRoad(trip.Stop, share <= 0.5f ? share * 2 : 2 - share * 2);
                walker.Ground.rectTransform.anchoredPosition = new Vector2(Px(at.x), -Px(at.y));
            }

            // How far out along the road to a place: 0 at the door, 1 beside the place.
            private static Vector2 OnRoad(TripStop stop, float share)
            {
                var place = new Vector2(Columns[(int)stop.Toy - 1], Rows[(int)stop.Snack - 1]);
                var bend = new Vector2(place.x, Bend);
                var beside = new Vector2(place.x + 32, place.y - 34);
                // Round the bend, up the road, and off it at the end.
                var round = Vector2.Distance(Home, bend);
                var up = bend.y - place.y - 50;
                var over = 60f;
                var gone = share * (round + up + over);
                if (gone < round)
                {
                    var t = gone / round;
                    var turn = new Vector2(place.x, Home.y);
                    return (1 - t) * (1 - t) * Home + 2 * t * (1 - t) * turn + t * t * bend;
                }

                if (gone >= round + up)
                    return Vector2.Lerp(new Vector2(place.x, place.y + 50), beside, (gone - round - up) / over);
                // Past the places before it on their right, so that nobody thinks it stopped there.
                var y = bend.y - (gone - round);
                var aside = 0f;
                foreach (var row in Rows)
                    if (row > place.y)
                        aside = Mathf.Max(aside, 1 - Mathf.Abs(y - row) / 78);
                return new Vector2(place.x + 44 * Mathf.SmoothStep(0, 1, aside * 1.6f), y);
            }
        }

        // The postcards, five for every place that was found, and how many there are in all.
        private sealed class TripBooks
        {
            private const float Top = 16 * PxUnits, SummaryHeight = 72 * PxUnits, BookGap = 20 * PxUnits;
            private const float HeadHeight = 36 * PxUnits, SlotWidth = 112 * PxUnits, SlotHeight = 80 * PxUnits, RowGap = 12 * PxUnits;
            private const float BookHeight = HeadHeight + 11 * PxUnits + 2 * SlotHeight + RowGap;

            private sealed class Book
            {
                public RectTransform Root;
                public Text Count;
                public CardSlot[] Slots;
                public float Top;
            }

            private readonly NurseryPreview game;
            private readonly RectTransform root;
            private readonly Text total;
            private readonly Image fill;
            private readonly Dictionary<TripPlace, Book> books = new Dictionary<TripPlace, Book>();
            private readonly RectTransform more;
            private readonly Text moreText;
            private readonly Image moreArt;

            public GameObject Root => root.gameObject;

            public TripBooks(NurseryPreview game, RectTransform content)
            {
                this.game = game;
                root = Box("Trip Postcards", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                var head = Box("Postcards Total", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(head, 0, 1, Top, Top + SummaryHeight);
                SoftShapes.Radius(Surface(head, Butter), Px(20));
                ArtAt("Postcards Art", head, "Trips/Postcard", new Vector2(0, 0.5f), new Vector2(Px(40), 0), Px(48));
                total = Label("Postcards Count", head, "", 37, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                FitText(total, 28, 37);
                PlaceFromTop(total.rectTransform, 0, 1, Px(11), Px(35), Px(77), Px(16));
                var track = Box("Track", head, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(track, 0, 1, Px(42), Px(57), Px(77), Px(16));
                fill = Bar("Fill", track, Honey);

                more = Box("More Places", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                Dashes(more, Px(18));
                moreArt = ArtAt("More Places Art", more, "Map", new Vector2(0.5f, 0.5f), Vector2.zero, Px(28));
                moreText = Label("More Places Text", more, "", 31, Secondary, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                SetRole(moreText, TextRole.Heading);
                moreText.horizontalOverflow = HorizontalWrapMode.Overflow;
            }

            private Book BuildBook(TripStop stop)
            {
                var book = new Book { Root = Box("Postcards " + stop.Place, root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero) };
                Spot("Book Place", book.Root, Vector2.up, new Vector2(HeadHeight / 2, -HeadHeight / 2), HeadHeight, 2.5f).sprite = PackedArt("Trips/Spot" + stop.Place);
                var name = Label("Book Name", book.Root, stop.Name, 35, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                PlaceFromTop(name.rectTransform, 0, 1, 0, HeadHeight, HeadHeight + Px(9), Px(70));
                book.Count = Label("Book Count", book.Root, "", 28, Secondary, TextAnchor.MiddleRight, Vector2.zero, Vector2.one, Vector2.zero);
                PlaceFromTop(book.Count.rectTransform, 0, 1, 0, HeadHeight, StackWidth - Px(70), 0);
                book.Slots = new CardSlot[PetTrips.Cards.Count];
                for (var i = 0; i < book.Slots.Length; i++)
                    book.Slots[i] = new CardSlot(game, $"Card {stop.Place} {PetTrips.Cards[i]}", book.Root, PetTrips.Cards[i],
                        new Vector2(i % 3 * (StackWidth - SlotWidth) / 2, -HeadHeight - Px(11) - i / 3 * (SlotHeight + RowGap)), new Vector2(SlotWidth, SlotHeight));
                SettleText(book.Root);
                return book;
            }

            // Returns how tall it is.
            public float Show()
            {
                var trips = game.household.Trips;
                var y = Top + SummaryHeight + BookGap;
                var found = 0;
                foreach (var stop in PetTrips.Stops)
                {
                    var known = trips.Knows(stop.Place);
                    if (!known)
                    {
                        if (books.TryGetValue(stop.Place, out var gone))
                            gone.Root.gameObject.SetActive(false);
                        continue;
                    }

                    if (!books.TryGetValue(stop.Place, out var book))
                        books[stop.Place] = book = BuildBook(stop);
                    book.Root.gameObject.SetActive(true);
                    book.Count.text = $"{trips.CardsOf(stop.Place)} of {PetTrips.Cards.Count}";
                    foreach (var slot in book.Slots)
                        slot.Show(stop);
                    book.Top = y;
                    PlaceFromTop(book.Root, 0, 1, y, y + BookHeight);
                    y += BookHeight + BookGap;
                    found++;
                }

                total.text = $"{trips.Postcards.Count} of {PetTrips.CardCount} postcards";
                SetBar(fill, trips.Postcards.Count == 0 ? 0 : Mathf.Max(0.03f, trips.Postcards.Count / (float)PetTrips.CardCount));
                var left = PetTrips.Stops.Count - found;
                more.gameObject.SetActive(left > 0);
                if (left > 0)
                {
                    moreText.text = found == 0 ? "Nine places to find" : left == 1 ? "One more place to find" : left + " more places to find";
                    var width = Px(36) + TextWidth(moreText);
                    moreArt.rectTransform.anchoredPosition = new Vector2(-width / 2 + Px(14), 0);
                    moreText.rectTransform.offsetMin = new Vector2(StackWidth / 2 - width / 2 + Px(36), 0);
                    PlaceFromTop(more, 0, 1, y, y + Px(58));
                    y += Px(58) + BookGap;
                }

                return y;
            }

            // Every frame: only what is in view is painted.
            public void Tick(Page page)
            {
                foreach (var book in books.Values)
                    if (book.Root.gameObject.activeSelf && page.InView(book.Top, BookHeight))
                        foreach (var slot in book.Slots)
                            slot.Tick();
            }
        }

        // A pet's passport: a stamp from every place it has been to. With more than one pet there is one for each.
        private sealed class TripPassport
        {
            private const float FaceSize = 50 * PxUnits, FacesTop = 9 * PxUnits;
            // A phone's screen holds the book, and a little closer together also the pets' faces over it.
            private const float BookHeight = 640 * PxUnits, RowStep = 124 * PxUnits, TightHeight = 614 * PxUnits, TightStep = 116 * PxUnits;
            private const float Edge0 = 12 * PxUnits, Inside = 31 * PxUnits;
            private static readonly float[] Turns = { 5, -4, 3, -6, 4, -3, -5, 6, -2 };

            private readonly NurseryPreview game;
            private readonly Action picked;
            private readonly RectTransform root;
            private readonly List<(Button Button, FaceDisc Face)> faces = new List<(Button, FaceDisc)>();
            private readonly List<int> slots = new List<int>();
            private readonly RectTransform book;
            private readonly RectTransform none;
            private readonly Image photo;
            private readonly PictureShape photoShape;
            private readonly Text name;
            private readonly Text line;
            private readonly (RectTransform Row, GameObject Found, GameObject Gap)[] stamps = new (RectTransform, GameObject, GameObject)[9];
            private readonly Text count;
            private readonly Text how;

            public GameObject Root => root.gameObject;

            public TripPassport(NurseryPreview game, RectTransform content, Action picked)
            {
                this.game = game;
                this.picked = picked;
                root = Box("Trip Passport", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                book = Box("Passport", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                var cover = Surface(book, Hex(0x7DB9F2));
                SoftShapes.Radius(cover, Px(26));
                Sticker(cover);
                var paper = Surface(Box("Passport Paper", book, Vector2.zero, Vector2.one, new Vector2(Edge0, Edge0), new Vector2(-Edge0, -Edge0)), Paper);
                SoftShapes.Radius(paper, Px(17));
                Edge(paper, 3);

                var frame = Box("Passport Photo", book, Vector2.up, Vector2.up, Vector2.zero, Vector2.zero);
                frame.sizeDelta = Vector2.one * Px(92);
                frame.anchoredPosition = new Vector2(Inside + Px(46), -Px(29 + 46));
                frame.localRotation = Quaternion.Euler(0, 0, 3);
                var ground = Surface(frame, Butter);
                SoftShapes.Radius(ground, Px(16));
                Edge(ground, 3);
                var rim = Px(3) - 0.6f;
                photo = Surface(Box("Passport Face", frame, Vector2.zero, Vector2.one, new Vector2(rim, rim), new Vector2(-rim, -rim)), Color.white);
                photoShape = photo.gameObject.AddComponent<PictureShape>();
                var words = Inside + Px(106);
                var title = Label("Passport Title", book, "Pet passport", 27, Secondary, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero);
                PlaceFromTop(title.rectTransform, 0, 1, Px(38), Px(58), words, Inside);
                name = Label("Passport Name", book, "", 52, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                FitText(name, 32, 52);
                PlaceFromTop(name.rectTransform, 0, 1, Px(58), Px(90), words, Inside);
                line = Label("Passport Line", book, "", 28, Secondary, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero);
                FitText(line, 23, 28);
                PlaceFromTop(line.rectTransform, 0, 1, Px(91), Px(112), words, Inside);
                const int dashes = 20;
                var step = (StackWidth - 2 * Inside + Px(6)) / dashes;
                for (var i = 0; i < dashes; i++)
                    PlaceFromTop(Surface(Box("Dash", book, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero), Divider).rectTransform, 0, 0, Px(135), Px(138),
                        Inside + i * step, -Inside - (i + 1) * step + Px(6));

                for (var i = 0; i < stamps.Length; i++)
                    stamps[i] = BuildStamp(i);

                var note = Box("Passport Goal", book, Vector2.zero, new Vector2(1, 0), new Vector2(Inside, Px(29)), new Vector2(-Inside, Px(29 + 76)));
                SoftShapes.Radius(Surface(note, Butter), Px(18));
                ArtAt("Passport Backpack", note, "Trips/BackpackGold", new Vector2(0, 0.5f), new Vector2(Px(37), 0), Px(50));
                count = Label("Passport Count", note, "", 34, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                SetRole(count, TextRole.Heading);
                FitText(count, 26, 34);
                PlaceFromTop(count.rectTransform, 0, 1, Px(8), Px(30), Px(73), Px(10));
                how = Label("Passport How", note, "", 27, Ink, TextAnchor.UpperLeft, Vector2.zero, Vector2.one, Vector2.zero);
                FitText(how, 22, 27);
                PlaceFromTop(how.rectTransform, 0, 1, Px(30), Px(70), Px(73), Px(10));

                none = Box("No Passport", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                Dashes(none, Px(18));
                SetRole(Label("No Passport Text", none, "Every pet gets a passport of its own.", 31, Secondary, TextAnchor.MiddleCenter, new Vector2(24, 0), Vector2.one,
                    new Vector2(-24, 0), FontStyle.Bold), TextRole.Heading);
            }

            private (RectTransform, GameObject, GameObject) BuildStamp(int index)
            {
                var stop = PetTrips.Stops[index];
                var wide = (StackWidth - 2 * Inside) / 3;
                // Its middle; Show has it in its row.
                var spot = Box("Stamp Place " + stop.Place, book, Vector2.up, Vector2.up, Vector2.zero, Vector2.zero);
                spot.anchoredPosition = new Vector2(Inside + (index % 3 + 0.5f) * wide, 0);
                var found = Box("Stamp " + stop.Place, spot, Vector2.up, Vector2.up, new Vector2(-wide / 2, -Px(66)), new Vector2(wide / 2, Px(47)));
                ArtAt("Stamp Art", found, "Trips/Stamp" + stop.Place, new Vector2(0.5f, 1), new Vector2(0, -Px(47)), Px(94)).rectTransform.localRotation =
                    Quaternion.Euler(0, 0, Turns[index]);
                var label = Label("Stamp Name", found, stop.ShortName, 29, Ink, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(1, 0), new Vector2(0, Px(20)), FontStyle.Bold);
                SetRole(label, TextRole.Heading);
                var gap = Gap("Stamp Gap " + stop.Place, spot, new Vector2(-Px(43), Px(43)), Vector2.one * Px(86), Px(43));
                return (spot, found.gameObject, gap.gameObject);
            }

            private void Pick(int index)
            {
                game.passportSlot = slots[index];
                picked();
            }

            // Returns how tall it is.
            public float Show()
            {
                slots.Clear();
                foreach (var companion in game.household.Companions)
                    if (companion.PetState != null)
                        slots.Add(companion.Slot);
                var y = Px(18);
                none.gameObject.SetActive(slots.Count == 0);
                book.gameObject.SetActive(slots.Count > 0);
                if (slots.Count == 0)
                {
                    PlaceFromTop(none, 0, 1, y, y + Px(80));
                    return y + Px(100);
                }

                if (!slots.Contains(game.passportSlot))
                    game.passportSlot = slots[0];
                // The faces of the pets to choose from.
                while (faces.Count < slots.Count)
                {
                    var index = faces.Count;
                    var button = Chunk("Passport pet " + index, root, () => Pick(index), Paper);
                    SoftShapes.Disc(button.image);
                    Sticker(button.image);
                    faces.Add((button, new FaceDisc("Passport pet Face", button.transform, new Vector2(0.5f, 0.5f), Vector2.zero, FaceSize - Px(12), Cream)));
                }

                for (var i = 0; i < faces.Count; i++)
                {
                    var shown = slots.Count > 1 && i < slots.Count;
                    faces[i].Button.gameObject.SetActive(shown);
                    if (!shown)
                        continue;
                    faces[i].Face.ShowPet(game.PictureOf(game.PetPortrait(game.FindCompanion(slots[i]).PetState)));
                    faces[i].Button.image.color = slots[i] == game.passportSlot ? Honey : Paper;
                    var row = slots.Count * FaceSize + (slots.Count - 1) * Px(12);
                    Place((RectTransform)faces[i].Button.transform, Vector2.up, new Vector2((StackWidth - row) / 2 + i * (FaceSize + Px(12)), -FacesTop), Vector2.one * FaceSize);
                }

                var tight = slots.Count > 1;
                if (tight)
                    y = FacesTop + FaceSize + Px(13);
                var tall = tight ? TightHeight : BookHeight;
                PlaceFromTop(book, 0, 1, y, y + tall);
                var pet = game.FindCompanion(game.passportSlot).PetState;
                var face = game.PictureOf(game.PetPortrait(pet));
                photo.sprite = face.Sprite;
                photo.enabled = face.Sprite != null;
                if (face.Sprite != null)
                {
                    var (focus, zoom) = face.Face();
                    photoShape.Set(Px(13), focus, zoom);
                }

                name.text = pet.Name;
                line.text = BreedName(pet.Breed);
                var mask = game.household.Trips.StampsOf(game.passportSlot);
                for (var i = 0; i < stamps.Length; i++)
                {
                    var found = (mask & PetTrips.Bit(PetTrips.Stops[i].Place)) != 0;
                    stamps[i].Row.anchoredPosition = new Vector2(stamps[i].Row.anchoredPosition.x, -Px(200) - i / 3 * (tight ? TightStep : RowStep));
                    stamps[i].Found.SetActive(found);
                    stamps[i].Gap.SetActive(!found);
                }

                var full = game.household.Trips.HasGoldenBackpack(game.passportSlot);
                count.text = full ? "All nine stamps!" : $"{PetTrips.Count(mask)} of {stamps.Length} stamps";
                how.text = full ? $"{pet.Name} takes the golden backpack on trips." : "Fill the page for a golden backpack.";
                return y + tall + Px(tight ? 0 : 20);
            }
        }

        // A place the household knows: its friend and what they would love, the postcards from it, and the way back there.
        private sealed class PlacePage
        {
            // In mockup pixels. The sheet's top on a phone, and where it stops on a low screen; then down from there.
            private const float SheetTop = 248, LeastTop = 138, Side = 24;
            private const float NameTop = 18, NameHigh = 42, FriendTop = 74, FriendSize = 72, CardsTop = 164, GridTop = 200;
            private const float SlotWide = 108, SlotHigh = 78, SlotStep = 92, FindsTop = 390, FindSize = 58, Body = 466;
            private const float Foot = 96 * PxUnits;
            // How far the picture goes on under the sheet's round corners.
            private const float UnderSheet = 25;

            private readonly NurseryPreview game;
            private readonly Page page;
            private readonly Image mist;
            private readonly Image picture;
            private readonly RectTransform sheet;
            // As wide as a phone, on the sheet.
            private readonly RectTransform inside;
            private readonly Text name;
            private readonly Image snack;
            private readonly Image toy;
            private readonly FaceDisc face;
            private readonly Text friend;
            private readonly Image[] hearts = new Image[PetTrips.BestHearts];
            private readonly Text clue;
            private readonly Text got;
            private readonly CardSlot[] slots;
            private readonly Button present;
            private readonly Image presentArt;
            private readonly GameObject noPresent;
            private readonly Image[] finds = new Image[2];
            private readonly RectTransform footGround;
            private readonly Button go;
            private readonly Text goText;
            private readonly Text wait;
            private TripStop stop;
            private float laidOut = -1;
            private bool footRaised;

            public GameObject Root => page.Root;
            public Text Feedback => page.Feedback;
            public Button Back { get; }

            public PlacePage(NurseryPreview game, Page page)
            {
                this.game = game;
                this.page = page;
                page.SetFoot(Foot);
                // One column, as wide as a phone, with sides where the screen is wider.
                var half = new Vector2(0.5f, 0);
                var column = Box("Place Column", page.Root.transform, half, new Vector2(0.5f, 1), new Vector2(-360 - Px(3), -800), new Vector2(360 + Px(3), 800));
                column.SetSiblingIndex(1);
                Surface(column, Ink);
                Surface(Box("Place Paper", column, Vector2.zero, Vector2.one, new Vector2(Px(3), 0), new Vector2(-Px(3), 0)), Paper);

                mist = Cover("Place Mist");
                picture = Cover("Place Picture");
                sheet = Box("Place Sheet", page.Content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                var paper = Surface(sheet, Paper);
                SoftShapes.Radius(paper, Px(28));
                Edge(paper, 3);

                inside = Box("Place Things", sheet, Vector2.up, Vector2.one, new Vector2(Px(3), -3000), new Vector2(-Px(3), 0));
                name = Label("Place Name", inside, "", 54, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                FitText(name, 34, 54);
                Lay(name.rectTransform, Side, NameTop, 236, NameHigh);
                var recipe = Box("Place Recipe", inside, Vector2.up, Vector2.up, Vector2.zero, Vector2.zero);
                Lay(recipe, 390 - Side - 100, NameTop, 100, NameHigh);
                var ground = Surface(recipe, Butter);
                SoftShapes.Radius(ground, Px(19));
                Edge(ground, 3);
                snack = ArtAt("Place Snack", recipe, "Trips/Apple", new Vector2(0.5f, 0.5f), new Vector2(-Px(25), 0), Px(29));
                toy = ArtAt("Place Toy", recipe, "Ball", new Vector2(0.5f, 0.5f), new Vector2(Px(25), 0), Px(29));
                SetRole(Label("Place And", recipe, "+", 32, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold), TextRole.Heading);

                face = new FaceDisc("Place Friend", inside, Vector2.up, new Vector2(Px(Side + FriendSize / 2), -Px(FriendTop + FriendSize / 2)), Px(FriendSize), Butter);
                const float words = Side + FriendSize + 13;
                friend = Label("Place Friend Name", inside, "", 37, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                SetRole(friend, TextRole.Heading);
                FitText(friend, 28, 37);
                Lay(friend.rectTransform, words, FriendTop + 2, 390 - words - Side - 84, 24);
                for (var i = 0; i < hearts.Length; i++)
                    hearts[i] = ArtAt("Place Heart " + i, inside, "HeartEmpty", Vector2.up, new Vector2(Px(390 - Side - 11 - (hearts.Length - 1 - i) * 26), -Px(FriendTop + 14)), Px(23));
                clue = Label("Place Clue", inside, "", 29, Secondary, TextAnchor.UpperLeft, Vector2.zero, Vector2.one, Vector2.zero);
                FitText(clue, 24, 29);
                Lay(clue.rectTransform, words, FriendTop + 28, 390 - words - Side, 46);

                Lay(Title("Postcards").rectTransform, Side, CardsTop, 200, 26);
                got = Label("Place Count", inside, "", 28, Secondary, TextAnchor.MiddleRight, Vector2.zero, Vector2.one, Vector2.zero);
                Lay(got.rectTransform, 390 - Side - 120, CardsTop, 120, 26);
                slots = new CardSlot[PetTrips.Cards.Count];
                for (var i = 0; i < slots.Length; i++)
                    slots[i] = new CardSlot(game, "Place card " + PetTrips.Cards[i], inside, PetTrips.Cards[i], Corner(i), new Vector2(Px(SlotWide), Px(SlotHigh)));
                noPresent = Gap("Place Present Gap", inside, Corner(5), new Vector2(Px(SlotWide), Px(SlotHigh)), Px(10), "Present").gameObject;
                present = Chunk("Place present", inside, TellPresent, Blush);
                SoftShapes.Radius(present.image, Px(12));
                Sticker(present.image, 2.5f, 0);
                Place((RectTransform)present.transform, Vector2.up, Corner(5), new Vector2(Px(SlotWide), Px(SlotHigh)));
                presentArt = ArtAt("Place Present Art", present.transform, "Trips/Medal", new Vector2(0.5f, 0.5f), Vector2.zero, Px(62));

                Lay(Title("Found here").rectTransform, Side, FindsTop, 200, FindSize);
                for (var i = 0; i < finds.Length; i++)
                {
                    var well = Box("Place Find " + i, inside, Vector2.up, Vector2.up, Vector2.zero, Vector2.zero);
                    Lay(well, 390 - Side - FindSize - (1 - i) * (FindSize + 10), FindsTop, FindSize, FindSize);
                    SoftShapes.Radius(Surface(well, Cream), Px(17));
                    finds[i] = ArtAt("Place Find Art " + i, well, "Trips/Leaf", new Vector2(0.5f, 0.5f), Vector2.zero, Px(42));
                }

                // The button stays put while the page scrolls away under it.
                var foot = Box("Place Foot", page.Root.transform, half, half, new Vector2(-StackWidth / 2, 0), new Vector2(StackWidth / 2, Foot - 10));
                foot.SetSiblingIndex(foot.GetSiblingIndex() - 1); // under the page's note
                footGround = Box("Foot Ground", foot, Vector2.zero, new Vector2(1, 0.8f), new Vector2(-PagePad, -800), new Vector2(PagePad, 0));
                Surface(footGround, Paper);
                go = ActionButton("Go again", foot, 0, 1, Px(24), Px(80), GoThere, Fern, Ink);
                SoftShapes.Radius(go.image, Px(18));
                goText = go.GetComponentInChildren<Text>();
                FitText(goText, 26, 39);
                wait = Label("Place Wait", foot, "", 29, Secondary, TextAnchor.MiddleCenter, Vector2.zero, new Vector2(1, 0), new Vector2(0, Px(84)));
                FitText(wait, 24, 29);

                Back = IconButton("Back to map", page.Header, "Back", game.TripBack, Paper);
                Place((RectTransform)Back.transform, Vector2.up, new Vector2(0, -PageHead.Top), new Vector2(StarChip.Size, StarChip.Size));
                SettleText(page.Root.transform);
            }

            private Text Title(string text)
            {
                var label = Label("Place " + text, inside, text, 37, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                SetRole(label, TextRole.Heading);
                return label;
            }

            private Image Cover(string objectName)
            {
                var image = Surface(Box(objectName, page.Content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero), Color.white);
                image.gameObject.AddComponent<PictureShape>().Set(0, new Vector2(0.5f, 0.3f));
                return image;
            }

            // A part of the sheet, in mockup pixels from the phone's left edge and down from the sheet's top.
            private static void Lay(RectTransform rect, float left, float top, float width, float height) =>
                Place(rect, Vector2.up, new Vector2(Px(left), -Px(top)), new Vector2(Px(width), Px(height)));

            private static Vector2 Corner(int index) =>
                new Vector2(Px(Side + index % 3 * (390 - 2 * Side - SlotWide) / 2), -Px(GridTop + index / 3 * SlotStep));

            public void Show(TripStop place)
            {
                stop = place;
                var trips = game.household.Trips;
                mist.sprite = PackedArt("Trips/Mist" + stop.Place);
                name.text = stop.Name;
                SetArt(snack, SnackArt(stop.Snack));
                SetArt(toy, ToyArt(stop.Toy));
                face.ShowPet(game.FriendPicture(stop));
                friend.text = stop.Friend;
                var known = trips.HeartsOf(stop.Place);
                for (var i = 0; i < hearts.Length; i++)
                    SetArt(hearts[i], i < known ? "Heart" : "HeartEmpty");
                clue.text = known >= PetTrips.BestHearts ? "You’re best friends now. Look out for a visit!" : "“" + stop.Clue + "”";
                got.text = $"{trips.CardsOf(stop.Place)} of {PetTrips.Cards.Count}";
                foreach (var slot in slots)
                    slot.Show(stop);
                var has = trips.HasPresent(stop.Present);
                present.gameObject.SetActive(has);
                noPresent.SetActive(!has);
                SetArt(presentArt, "Trips/" + stop.Present);
                for (var i = 0; i < finds.Length; i++)
                    SetArt(finds[i], GiftArt(stop.Finds[i]));
                page.Feedback.text = string.Empty;
                page.ScrollToTop();
                laidOut = -1;
                ShowFoot();
                Tick();
            }

            // The way back there, or why it has to wait.
            public void ShowFoot()
            {
                var trip = game.ShownTrip;
                var can = trip != null ? trip.IsHome : game.PetsAtHome().Count > 0;
                go.gameObject.SetActive(can);
                goText.text = trip != null ? "Open the bag" : "Go again";
                wait.gameObject.SetActive(!can);
                wait.text = trip != null ? game.OneAtATime(trip) : "Trips are for pets that are awake.";
            }

            private void GoThere()
            {
                if (game.ShownTrip != null)
                    game.OpenTrip();
                else
                    game.ShowTripPack(stop.Snack, stop.Toy);
            }

            private void TellPresent() => page.Feedback.text = $"{stop.PresentName}, from {stop.Friend}.";

            public void Tick()
            {
                page.Tick();
                if (stop == null || !Root.activeSelf)
                    return;
                if (footRaised != page.NoteShows)
                {
                    footRaised = page.NoteShows;
                    footGround.offsetMax = new Vector2(PagePad, footRaised ? 80 : 0);
                }

                Layout();
                var sprite = game.TripArtist.Place(stop.Place, false).Look();
                picture.sprite = sprite;
                picture.enabled = sprite != null;
                mist.enabled = sprite == null && mist.sprite != null;
                foreach (var slot in slots)
                    slot.Tick();
            }

            // The picture gives way on a low screen, so that everything is in view at once if it can be.
            private void Layout()
            {
                var height = ((RectTransform)Root.transform).rect.height;
                if (Mathf.Approximately(height, laidOut) || height <= 0)
                    return;
                laidOut = height;
                var top = Mathf.Clamp(height - Foot - Px(Body), Px(LeastTop), Px(SheetTop));
                // It goes on behind a phone's status bar.
                var over = Mathf.Max(0, (1 - game.safeArea.anchorMax.y) * ((RectTransform)game.safeArea.parent).rect.height);
                foreach (var image in new[] { mist, picture })
                    PlaceFromTop(image.rectTransform, 0, 1, -over, top + Px(UnderSheet), -PagePad, -PagePad);
                PlaceFromTop(sheet, 0, 1, top, top + 3000, -PagePad, -PagePad);
                (sheet.offsetMin, sheet.offsetMax) = (sheet.offsetMin - new Vector2(Px(3), 0), sheet.offsetMax + new Vector2(Px(3), 0));
                page.SetHeight(top + Px(Body));
            }
        }
    }
}
