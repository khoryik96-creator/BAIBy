using System;
using System.Collections.Generic;
using BAIby.Application;
using BAIby.Character;
using BAIby.Simulation;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // Pet trips outside their own screens (docs/pet-trips.md): the Trip tile in a pet's room and the backpack a pet that would
    // like to go thinks of, the room of a pet that is out with a sign that says when it is back, the card on Home, and a line at
    // the top of whatever else is open when a trip moves on.
    public sealed partial class NurseryPreview
    {
        private Button petTripButton;
        private TripThought tripThought;
        private EmptyBed emptyBed;
        // The pet of the trip that is on, or was last.
        private int tripPet = -1;
        // Something about the trip is still to be said, as soon as there is a place for it.
        private bool tripNews;
        // Which pets have been out on which day since the game was opened: they don't ask to go again on that day.
        private readonly HashSet<(int Slot, long Day)> outings = new HashSet<(int, long)>();
        // The pet whose room is open would like to go out (checked twice a second).
        private bool tripWished;
        private float tripWishCheckAt;

        private void BuildTripRoom()
        {
            emptyBed = new EmptyBed(this);
            tripThought = new TripThought(safeArea, OpenTrip);
            presentsPanel = new PresentsPanel(this);
            clothesPanel = new ClothesPanel(this);
            visit = new Visit(this);
        }

        // A playtest flag on a Web preview URL (?trips=fast): a trip's hour takes half a minute, at any time of day, and every
        // trip is open.
        private static bool QuickTrips
        {
            get
            {
#if UNITY_WEBGL || UNITY_EDITOR || DEVELOPMENT_BUILD
                var url = UnityEngine.Application.absoluteURL ?? string.Empty;
                var at = url.IndexOf("trips=fast", StringComparison.Ordinal);
                return at > 0 && (url[at - 1] == '?' || url[at - 1] == '&');
#else
                return false;
#endif
            }
        }

        // What a room of the dream home brings for trips besides its own gift: the thing for the bag, the trips it opens and its
        // picture. Null for the rooms that bring nothing for them.
        private static (string Thing, string Trips, string Art)? TripGift(HomeArea area) =>
            area == PetTrips.BroughtBy(TripSnack.Apple) ? ("a backpack for pet trips", "pet trips", "Trips/Backpack")
            : area == PetTrips.BroughtBy(TripToy.Lantern) ? ("a lantern for pet trips", "lantern trips", ToyArt(TripToy.Lantern))
            : area == PetTrips.BroughtBy(TripSnack.Picnic) ? ("a picnic for pet trips", "picnic trips", SnackArt(TripSnack.Picnic))
            : ((string, string, string)?)null;

        // The game was opened: a trip may have moved on while nobody looked.
        private void MeetTrip()
        {
            tripPet = -1;
            NoteTrip();
            tripNews = TripCalls;
            outings.Clear();
        }

        // What is on screen has caught up with the trip.
        private void NoteTrip()
        {
            tripShown = TripNow();
            tripNews = false;
            if (household.Trip != null)
                tripPet = household.Trip.Slot;
        }

        // The pet has a question, or a bag to open.
        private bool TripCalls => tripShown.Step == TripStep.Asking || tripShown.Step == TripStep.Home;

        // Away, or home with its bag still closed: it can't rest or say goodbye now.
        private bool OnTrip(int slot) => household?.Trip is TripRecord trip && trip.Slot == slot && trip.Left;

        // A pet that set off, or came back with its bag, while a sheet still asked about it: Home says so instead.
        private bool LeftMeanwhile(int slot)
        {
            if (!OnTrip(slot))
                return false;
            var name = FindCompanion(slot).Name;
            ShowHome();
            home.Feedback.text = household.Trip.IsHome ? $"{name} is just back, with a bag to open first." : $"{name} has just set off on a trip.";
            return true;
        }

        // The trip has moved on, under whatever is on screen.
        private void TripMoved(TripStep before)
        {
            if (household.Trip != null)
                tripPet = household.Trip.Slot;
            tripNews = TripCalls || before == TripStep.Packed && (tripShown.Step == TripStep.Out || tripShown.Step == TripStep.None);
            if (view == HouseholdView.Trip)
            {
                if (tripScreen == TripScreen.Way || tripScreen == TripScreen.Ask)
                    FollowOnScreen();
                else if (tripScreen == TripScreen.Place)
                    placePage.ShowFoot();
            }
            else if (view == HouseholdView.Home)
            {
                home.FollowTrip(household);
            }
            else if (view == HouseholdView.PetRoom && petSlot == tripPet)
            {
                // It leaves in the middle of anything; when it comes back, a room being done up is finished first.
                if (petPanel == PetPanel.Care || tripShown.Step == TripStep.Out && before == TripStep.Packed)
                    ShowPetRoom(FindCompanion(petSlot));
                else
                    PaintPetRoom(null, keepStatus: true);
            }
            else if (view == HouseholdView.BigHouse)
            {
                // It walks out of the house, or is back in it.
                RefreshBigHouse();
            }

            UpdateHomeDot();
            UpdateMenuDots();
        }

        // Whether what is on screen says by itself how the trip stands.
        private bool TripIsSeen => tripShown.Step != TripStep.None && (view == HouseholdView.Home ||
            view == HouseholdView.Trip && tripScreen != TripScreen.Album && tripScreen != TripScreen.Pack ||
            view == HouseholdView.PetRoom && petSlot == tripPet && tripShown.Step != TripStep.Out);

        // Once a second: how the trip moved on, at the top of any place that has room for it. A tap goes there.
        private void TellTripNews()
        {
            if (hintIsTrip && reminderHintSince >= 0 && TripIsSeen)
                HideReminderHint();
            if (!tripNews)
                return;
            var words = TripIsSeen ? null : TripNews();
            if (words == null)
            {
                tripNews = false;
                return;
            }

            if (!ReminderFits || reminderHintSince >= 0 && !hintIsTrip || road?.Shown == true || unlockCard?.Shown == true || HeartsCardShown || CrownMomentShown)
                return;
            tripNews = false;
            ShowTopHint(words, "Trips/Backpack", 12, tripShown.Step == TripStep.None ? (Action)null : OpenTrip);
            hintIsReminder = hintIsTrip = true;
            if (TripCalls)
                Sfx("chime", 0.8f);
        }

        private string TripNews()
        {
            var pet = FindCompanion(tripPet)?.PetState;
            if (pet == null)
                return null;
            switch (tripShown.Step)
            {
                case TripStep.None:
                    return IsPoorly(pet) ? $"{pet.Name} isn’t feeling well, so the trip can wait."
                        : $"{pet.Name} is too sleepy, so the trip can wait.";
                case TripStep.Out: return $"{pet.Name} is off! Home {TripTime(household.Trip.Home)}.";
                case TripStep.Asking: return $"{pet.Name} has a question for you!";
                case TripStep.Home: return $"{pet.Name} is home with a full bag!";
                default: return null;
            }
        }

        // The pet's room ---------------------------------------------------------------------------------------------------------

        // Trips come with the garden; until then a room says nothing of them.
        private bool TripTileShown => household != null && (household.TripsOpen || household.Trip != null);

        // What hangs on the Trip tile: that it is new, when the pet is back, or that it has something to tell.
        private (string Text, Color Ground) TripChip()
        {
            switch (TripNow().Step)
            {
                case TripStep.None: return (household.TripsOpen && household.Trips.Trips == 0 ? "New!" : null, Berry);
                case TripStep.Packed: return ("Packed", Butter);
                case TripStep.Asking: return ("?", Berry);
                case TripStep.Home: return ("Home!", Berry);
                default: return (ClockTime(household.TripClock(household.Trip.Home)), Butter);
            }
        }

        // The room of a pet that is out: nothing in it is about the pet but when it is back.
        private void PaintEmptyRoom(PetState state)
        {
            var step = TripNow().Step;
            petStatus.text = step == TripStep.Asking ? $"{state.Name} has a question for you!"
                : step == TripStep.Homeward ? "On the way home, with a full bag!"
                : $"{state.Name} is home {TripTime(household.Trip.Home)}.";
            HideHealthChip();
            UpdateHelperMachines(state);
            LayoutTopStack();
            LayoutPetSheet();
        }

        // What can be done there meanwhile: look after the trip, play, wish, and do up the room.
        private List<(Button Button, float Weight)> EmptyRoomTiles(IEnumerable<Button> tiles)
        {
            var open = new[] { petTripButton, petArcadeButton, petWishButton, petDecorButton, petShopButton };
            foreach (var tile in tiles)
                if (tile != null)
                    SetTileShown(tile, Array.IndexOf(open, tile) >= 0);
            var shown = new List<(Button Button, float Weight)>();
            foreach (var tile in open)
                if (tile.gameObject.activeSelf)
                    shown.Add((tile, 1));
            return shown;
        }

        // Well, wanting for nothing, and not out yet today: a pet that would like to go, while nobody else is out.
        private bool LongsForTrip(HouseholdCompanion companion)
        {
            var state = companion?.PetState;
            return state != null && household.TripsOpen && household.Trip == null && !IsSleepy(state) && !PetSimulation.IsNapping(state) &&
                !outings.Contains((companion.Slot, PetCareDays.DayNumber(household.Now))) && PetWantedTile(out _, out _) == null &&
                household.CanTravel(companion.Slot) == TripWait.None;
        }

        // The line of a room whose pet has nothing else to say.
        private string TripWishLine(HouseholdCompanion companion) =>
            LongsForTrip(companion) ? $"{companion.Name} keeps looking at the door." : null;

        // Every frame: the backpack the pet thinks of. Everything else comes first, and it only shows once the room is quiet.
        private void UpdateTripThought(float now)
        {
            var room = view == HouseholdView.PetRoom ? RoomSlot() : -1;
            if (now >= tripWishCheckAt || room < 0)
            {
                tripWishCheckAt = now + 0.5f;
                tripWished = room >= 0 && LongsForTrip(FindCompanion(room));
            }

            var body = default(Rect);
            var show = tripWished && wantedTile == null && !PetIsCross && now >= feelingQuietUntil && now - lastRoomTouch > 2.5f && reminderHintSince < 0 &&
                petStage.Visitor == null && !petStage.Resting && !(coach != null && coach.gameObject.activeSelf) && petStage.TryGetBodyScreenRect(out body);
            tripThought.Show(show && PlaceTripThought(body), now);
        }

        // From the pet's head up to the side with more room. False where the room is too low for it.
        private bool PlaceTripThought(Rect pet)
        {
            var side = pet.center.x > Screen.width * (tripThought.Side < 0 ? 0.45f : 0.6f) ? -1 : 1;
            var head = pet.center.x + petStage.HeadSide * pet.width * 0.26f;
            var tip = HintLocal(new Vector2(head + side * pet.height * 0.3f, pet.yMax - pet.height * 0.02f));
            var cheek = HintLocal(new Vector2(head + side * pet.height * 0.44f, pet.yMax - pet.height * 0.3f));
            var scale = Mathf.Clamp(BesideThePet().Scale * 1.05f, 0.62f, 1);
            var drop = tip.y + TripThought.High * scale - RoomCeiling();
            if (drop > (tip.y - cheek.y) * 1.2f)
                return false;
            // Where the header is in the way it stands beside the head instead.
            if (drop > 0)
                tip = new Vector2(Mathf.Lerp(tip.x, cheek.x, drop / (tip.y - cheek.y)), tip.y - drop);
            var edge = safeArea.rect.width / 2 - 14 - TripThought.Wide * scale;
            tip.x = side > 0 ? Mathf.Min(tip.x, edge) : Mathf.Max(tip.x, -edge);
            tripThought.Place(tip, side, scale);
            return true;
        }

        // The backpack in a thought: two small discs lead up to it from the pet's head. A tap packs it.
        private sealed class TripThought
        {
            // The middle of each disc from the first one's, and how large it is.
            private static readonly (Vector2 At, float Size)[] Discs =
            {
                (Vector2.zero, 12 * PxUnits), (new Vector2(11.5f, 17.5f) * PxUnits, 17 * PxUnits), (new Vector2(41, 62) * PxUnits, 80 * PxUnits)
            };

            // How far it goes up and to the side.
            public const float High = 104 * PxUnits, Wide = 82 * PxUnits;

            private readonly RectTransform root;
            private readonly RectTransform[] discs = new RectTransform[Discs.Length];
            private Vector2 at;
            private float leans = 1;
            private float scale = 1;
            private float shownAt;

            // Where it goes from the pet's head: -1 left, 1 right.
            public int Side { get; private set; } = 1;

            public TripThought(Transform parent, Action tap)
            {
                root = Box("Thought", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                for (var i = 0; i < discs.Length; i++)
                {
                    var disc = Surface(Box("Thought " + (i + 1), root, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero), Paper);
                    disc.rectTransform.sizeDelta = Vector2.one * Discs[i].Size;
                    SoftShapes.Disc(disc);
                    Edge(disc, 3);
                    discs[i] = disc.rectTransform;
                }

                var last = discs[discs.Length - 1].GetComponent<Image>();
                ArtAt("Thought Backpack", last.transform, "Trips/Backpack", new Vector2(0.5f, 0.5f), Vector2.zero, Px(56));
                last.name = "Trip thought";
                last.raycastTarget = true;
                var button = last.gameObject.AddComponent<Button>();
                button.targetGraphic = last;
                button.transition = Selectable.Transition.None;
                button.onClick.AddListener(Clicked);
                button.onClick.AddListener(() => tap());
                root.gameObject.SetActive(false);
            }

            // Every frame before it shows: it drifts after a pet that walks or turns round.
            public void Place(Vector2 tip, int side, float size)
            {
                var follow = root.gameObject.activeSelf ? 1 - Mathf.Exp(-7 * Time.unscaledDeltaTime) : 1;
                (Side, scale) = (side, size);
                at = Vector2.Lerp(at, tip, follow);
                leans = Mathf.Lerp(leans, side, follow);
                for (var i = 0; i < discs.Length; i++)
                    discs[i].anchoredPosition = new Vector2(Discs[i].At.x * leans, Discs[i].At.y);
            }

            public void Show(bool shown, float now)
            {
                if (root.gameObject.activeSelf != shown)
                {
                    shownAt = now;
                    root.gameObject.SetActive(shown);
                    if (shown)
                        root.SetAsLastSibling();
                }

                if (!shown)
                    return;
                root.anchoredPosition = at + new Vector2(0, Px(3) * (1 - Mathf.Cos(now * 2.1f)) * scale);
                // One disc after the other, each with a little spring.
                for (var i = 0; i < discs.Length; i++)
                    discs[i].localScale = Vector3.one * Mathf.Max(0.01f, Spring((now - shownAt - 0.16f * i) / 0.36f));
                root.localScale = Vector3.one * scale;
            }
        }

        // Home's first card while a pet is on a trip: the pet on its road and how long it still takes. In yellow it has news: a
        // question, or a bag to open.
        private sealed class HomeTrip
        {
            public const float Height = 178 * PxUnits;
            private const float SceneHeight = 108 * PxUnits, Line = 3 * PxUnits;
            // The pet walks this far over the line under the road; at half its size on a trip's own screen.
            private const float Foot = 8 * PxUnits, Scale = 0.5f;
            private const float Corner = 24 * PxUnits, Face = 44 * PxUnits;

            private readonly NurseryPreview game;
            private readonly RectTransform root;
            private readonly Image surface;
            private readonly RectTransform window;
            private readonly RoadScene road;
            private readonly Image place;
            private readonly Image shadow;
            private readonly Image pet;
            private readonly TripBagPicture bag;
            private readonly FaceDisc face;
            private readonly Text title;
            private readonly Text line;
            private readonly TimeChip time;
            private readonly GameObject arrow;
            private readonly Image dot;
            private TripPictures.Page page;
            private TripPlace there;
            private long told = -1;

            public Button Button { get; }

            public HomeTrip(NurseryPreview game, RectTransform parent)
            {
                this.game = game;
                root = Box("Home trip", parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                surface = Card(root, Paper, Corner);
                surface.name = "Look at the trip";
                surface.raycastTarget = true;
                surface.gameObject.AddComponent<PressBounce>();
                Button = surface.gameObject.AddComponent<Button>();
                Button.targetGraphic = surface;
                Button.colors = Pressable();
                Button.onClick.AddListener(Clicked);
                Button.onClick.AddListener(game.OpenTrip);

                // The scenes are as round below as above, and go on under the line, where the window ends.
                var rim = Px(3) - 0.6f;
                window = Box("Window", surface.transform, Vector2.up, Vector2.one, new Vector2(rim, -SceneHeight), new Vector2(-rim, -rim));
                window.gameObject.AddComponent<RectMask2D>();
                var under = new Vector2(0, -Corner);
                road = new RoadScene("Home", Box("Road", window, Vector2.zero, Vector2.one, under, Vector2.zero), Scale, Corner - rim)
                {
                    Foot = Foot + Corner,
                    Closer = 1.3f
                };
                place = Surface(Box("Place", window, Vector2.zero, Vector2.one, under, Vector2.zero), Color.white);
                place.gameObject.AddComponent<PictureShape>().Set(Corner - rim, new Vector2(0.5f, 0.42f));
                shadow = Shadow("Trip Shadow", window, 0.18f);
                pet = Surface(Box("Trip Pet", window, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, Vector2.zero), Color.white);
                bag = new TripBagPicture("Trip Bag Picture", window, new Vector2(0.5f, 0), Px(48));
                Surface(Box("Line", surface.transform, Vector2.up, Vector2.one, new Vector2(rim, -SceneHeight - Line),
                    new Vector2(-rim, -SceneHeight)), Ink);

                var row = Box("Row", surface.transform, Vector2.zero, Vector2.one, new Vector2(0, Px(3)), new Vector2(0, -SceneHeight - Line));
                face = new FaceDisc("Trip Face", row, new Vector2(0, 0.5f), new Vector2(Px(13) + Face / 2, 0), Face, Cream);
                title = Label("Trip Card Title", row, "", 35, Ink, TextAnchor.LowerLeft, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                FitText(title, 24, 35);
                line = Label("Trip Card Line", row, "", 27, Secondary, TextAnchor.UpperLeft, Vector2.zero, Vector2.one, Vector2.zero);
                FitText(line, 22, 27);
                time = new TimeChip("Trip Card Time", row, 60, 26);
                arrow = IconAt("Trip Card Arrow", row, "Back", Ink, new Vector2(1, 0.5f), new Vector2(-Px(26), 0), Px(24)).gameObject;
                arrow.transform.localRotation = Quaternion.Euler(0, 0, 180);
                dot = Dot("Trip Card Dot", surface.transform);
                root.gameObject.SetActive(false);
            }

            public void Place(float top) => PlaceFromTop(root, 0, 1, top, top + Height);

            public void Hide() => root.gameObject.SetActive(false);

            // False when nobody is on a trip.
            public bool Show()
            {
                var trip = game.ShownTrip;
                root.gameObject.SetActive(trip != null);
                if (trip == null)
                    return false;

                var step = game.TripNow().Step;
                var who = game.WhoGoes(trip);
                var news = step == TripStep.Asking || step == TripStep.Home;
                var stands = news || step == TripStep.Packed;
                surface.color = news ? Honey : Paper;
                title.text = step == TripStep.Packed ? who.Name + " is all packed" : step == TripStep.Asking ? trip.Stop.Name + "!"
                    : step == TripStep.Home ? who.Name + " is home!" : step == TripStep.Homeward ? who.Name + " is coming home" : who.Name + " is out";
                line.text = step == TripStep.Packed ? "Sets off " + game.TripTime(trip.Leaves) : step == TripStep.Asking ? who.Name + " has a question!"
                    : step == TripStep.Home ? "Open the bag" : "Home " + game.TripTime(trip.Home);
                line.color = news ? Ink : Secondary;
                face.ShowPet(who.Picture);

                there = trip.Stop.Place;
                page = step == TripStep.Asking ? game.TripArtist.Place(there, false) : null;
                place.gameObject.SetActive(page != null);
                if (stands)
                    road.Rest(trip.Toy);
                else
                    road.Show(trip.Toy, who.Walker, step == TripStep.Homeward);
                pet.gameObject.SetActive(stands);
                shadow.gameObject.SetActive(stands);
                bag.Root.gameObject.SetActive(stands && step != TripStep.Asking);
                if (stands)
                    Stand(trip, step, who.Picture);

                arrow.SetActive(news);
                dot.gameObject.SetActive(news);
                told = -1;
                Tell(trip, !news && trip.Left);
                return true;
            }

            // The pet on the road, or at the place, with its bag beside it.
            private void Stand(TripRecord trip, TripStep step, PetPicture picture)
            {
                var beside = step != TripStep.Asking;
                var foot = new Vector2(beside ? -Px(26) : 0, Foot);
                picture.Stand(pet, foot, Px(78), Px(64));
                shadow.rectTransform.sizeDelta = new Vector2(Px(56), Px(7));
                shadow.rectTransform.anchoredPosition = foot + new Vector2(0, Px(1));
                if (!beside)
                    return;
                bag.Root.anchoredPosition = new Vector2(Px(16), Foot - Px(4));
                if (step == TripStep.Home)
                    bag.Show(GiftArt(trip.Stop.Finds[1]), "Trips/Postcard", null, false);
                else
                    bag.Show(ToyArt(trip.Toy), SnackArt(trip.Snack), trip.Gift == PetGift.None ? null : "Trips/" + trip.Gift, false);
            }

            // How long it still takes, beside the words.
            private void Tell(TripRecord trip, bool counts)
            {
                const float left = 13 * PxUnits + Face + 11 * PxUnits;
                var words = counts ? game.TimeLeft(trip) : null;
                var right = time.Show(counts ? words + " left" : null, Px(12));
                // (a longer title gets more room)
                if (counts && TextWidth(title) > root.rect.width - left - right)
                    right = time.Show(words, Px(12));
                if (!counts)
                    right = arrow.activeSelf ? Px(46) : Px(14);
                Stretch(title.rectTransform, left, right, Px(5), Px(33));
                Stretch(line.rectTransform, left, right, Px(33), Px(56));
            }

            // Every frame while Home shows.
            public void Tick(float delta)
            {
                if (!root.gameObject.activeInHierarchy)
                    return;
                var trip = game.ShownTrip;
                if (trip == null)
                    return;
                if (page != null)
                {
                    // The place comes out of the mist while its picture is being painted.
                    var sprite = page.Look();
                    place.sprite = sprite != null ? sprite : PackedArt("Trips/Mist" + there);
                    place.enabled = place.sprite != null;
                }
                else
                {
                    road.Tick(delta);
                }

                var second = (long)Time.unscaledTime;
                if (second == told)
                    return;
                told = second;
                Tell(trip, time.Shown);
            }
        }

        // While a pet is out: its bed is empty, and a sign says when it is back. A pet with a pen, a cage or a tank of its own
        // has only the sign. A tap goes to the trip.
        private sealed class EmptyBed
        {
            // In mockup pixels: how wide and high they are, and how far over the pet's floor their feet stand.
            private const float BedWide = 236, BedHigh = 127, BedFoot = 5;
            private const float SignWide = 154, SignHigh = 125, SignFoot = 105;
            // The sign alone: beside the pen, and nearer than it.
            private const float AloneAside = 0, AloneFoot = -14;

            private readonly NurseryPreview game;
            private readonly RectTransform root;
            private readonly Image shade;
            private readonly Image bed;
            private readonly RectTransform sign;
            private readonly Text back;
            private readonly Text time;
            private bool? spelled;

            public EmptyBed(NurseryPreview game)
            {
                this.game = game;
                var middle = new Vector2(0.5f, 0.5f);
                root = Box("Empty bed", game.safeArea, middle, middle, Vector2.zero, Vector2.zero);
                // Every sheet, page and note lies over it.
                root.SetAsFirstSibling();
                shade = Shadow("Bed Shadow", root, 0.16f);
                sign = Stand("Back sign", "Sign", SignWide, SignHigh);
                bed = Stand("Bed", "Bed", BedWide, BedHigh).GetComponent<Image>();
                bed.rectTransform.anchoredPosition = new Vector2(0, Px(BedFoot));

                back = Label("Back at", sign, "Back at", 25, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                SetRole(back, TextRole.Strong);
                PlaceFromTop(back.rectTransform, 0, 1, Px(13), Px(31), Px(4), Px(6));
                time = Label("Back time", sign, "", 46, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                SetRole(time, TextRole.Heading);
                root.gameObject.SetActive(false);
                SettleText(root);
            }

            private RectTransform Stand(string objectName, string picture, float wide, float high)
            {
                var image = Surface(Box(objectName, root, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero), Color.white);
                image.rectTransform.pivot = new Vector2(0.5f, 0);
                image.rectTransform.sizeDelta = new Vector2(Px(wide), Px(high));
                image.sprite = PackedArt("Trips/" + picture);
                image.enabled = image.sprite != null;
                image.raycastTarget = true;
                var button = image.gameObject.AddComponent<Button>();
                button.targetGraphic = image;
                button.transition = Selectable.Transition.None;
                button.onClick.AddListener(Clicked);
                button.onClick.AddListener(game.OpenTrip);
                return image.rectTransform;
            }

            // Every frame: it stays on the floor of the room, wherever the sheet leaves it.
            public void Tick()
            {
                var trip = game.ShownTrip;
                var here = trip != null && !trip.IsHome && game.petStage.IsOut && game.HintPlace == HouseholdView.Nursery;
                if (root.gameObject.activeSelf != here)
                    root.gameObject.SetActive(here);
                if (!here)
                    return;
                var species = game.FindCompanion(trip.Slot).PetState.Species;
                var alone = species != Species.Cat && species != Species.Dog;
                bed.gameObject.SetActive(!alone);
                sign.anchoredPosition = alone ? new Vector2(Px(AloneAside), Px(AloneFoot)) : new Vector2(0, Px(SignFoot));
                shade.rectTransform.sizeDelta = alone ? new Vector2(Px(80), Px(12)) : new Vector2(Px(250), Px(26));
                shade.rectTransform.anchoredPosition = alone ? sign.anchoredPosition + new Vector2(0, Px(3)) : new Vector2(0, Px(10));
                time.text = ClockTime(game.household.TripClock(trip.Home));
                var (scale, foot) = game.BesideThePet();
                // (as large as suits the pet that sleeps in it)
                root.localScale = Vector3.one * (scale * 0.8f);
                root.anchoredPosition = new Vector2(0, foot);
                // Where the room is small the sign has only the time on it, as large as it goes.
                var words = scale > 0.9f;
                if (spelled == words)
                    return;
                spelled = words;
                back.gameObject.SetActive(words);
                time.fontSize = words ? 48 : 64;
                PlaceFromTop(time.rectTransform, 0, 1, Px(words ? 29 : 11), Px(words ? 63 : 67), Px(4), Px(6));
            }
        }
    }
}
