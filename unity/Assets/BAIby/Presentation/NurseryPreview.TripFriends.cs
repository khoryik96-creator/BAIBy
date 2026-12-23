using System;
using System.Collections.Generic;
using BAIby.Application;
using BAIby.Character;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // The friends pets make on their trips, back at home (docs/pet-trips.md): the presents they gave, to put on in a pet's room,
    // and a best friend that comes to visit with something for the shelf.
    public sealed partial class NurseryPreview
    {
        // Presents to wear ------------------------------------------------------------------------------------------------------

        private Button petPresentsButton;
        private PresentsPanel presentsPanel;
        // What a pet wore before a present took its place: it is back on when the present comes off (while the game is open).
        private readonly Dictionary<int, PetAccessory> wornBefore = new Dictionary<int, PetAccessory>();
        // A present out of the last bag that nobody has put on yet.
        private bool presentWaits;

        private void OpenPresents()
        {
            presentWaits = false;
            ShowPetPanel(PetPanel.Presents);
        }

        // On the tile: what the pet wears, when it is a present.
        private void PaintPresentsTile(PetState state) =>
            SetArt(petPresentsButton.GetComponent<TileFace>().Art,
                PetTrips.IsPresent(state.Appearance.Accessory) ? "Trips/" + state.Appearance.Accessory : "Present");

        // A present goes on, or, when the pet wears it already, comes off again.
        private void WearOrTakeOff(PetAccessory present)
        {
            var pet = FindCompanion(petSlot)?.PetState;
            if (pet == null)
                return;
            var before = pet.Appearance.Accessory;
            var next = present;
            if (before == present && !(wornBefore.TryGetValue(petSlot, out next) && CanWearAgain(pet.Appearance, next)))
                next = PetAccessory.None;
            if (!PutOn(petSlot, next))
                return;
            PaintPetRoom(null, keepStatus: true);
            presentsPanel.Show(FindCompanion(petSlot).PetState);
            Sfx("pop", 0.8f);
            if (!IsSleepy(pet) && !IsPoorly(pet))
                petStage.PlayReunion(1, 0.05f);
        }

        // (a pack may have gone in the meantime)
        private bool CanWearAgain(PetAppearance look, PetAccessory accessory) =>
            CosmeticCatalog.CanWear(look, look.WithAccessory(accessory), Owned);

        private bool PutOn(int slot, PetAccessory accessory)
        {
            var look = FindCompanion(slot)?.PetState?.Appearance;
            if (look == null)
                return false;
            try
            {
                household.SetPetAppearance(slot, look.WithAccessory(accessory));
            }
            catch (Exception error)
            {
                ReportFailure(error, "The new look couldn't be saved. Please try again.");
                return false;
            }

            if (PetTrips.IsPresent(accessory) && !PetTrips.IsPresent(look.Accessory))
                wornBefore[slot] = look.Accessory;
            return true;
        }

        // A present still to come: who has it, and a tap goes to where to find out more.
        private void TellOfPresent(TripStop stop)
        {
            var trips = household.Trips;
            if (trips.Knows(stop.Place))
                ShowTopHint(trips.HeartsOf(stop.Place) > 0 ? $"One more gift for {stop.Friend}, and this is yours!"
                    : $"{stop.Friend} has this one. Bring a gift!", "Trips/Stamp" + stop.Place, 6, () => ShowTripPlace(stop.Place));
            else
                ShowTopHint("This one waits at a place you haven’t found yet.", "Trips/QuestionSpot", 6, () => ShowTripAlbum(MapTab));
        }

        // Everything the nine friends give, to put on with a tap; what is still to come is a question mark.
        private sealed class PresentsPanel
        {
            private const int Columns = 3;
            private const float Top = 112, TileHeight = 88 * PxUnits, Across = 10 * PxUnits, Down = 13 * PxUnits;
            private const float Height = Top + 3 * TileHeight + 2 * Down + 8;
            private const float Corner = 18 * PxUnits, Picture = 48 * PxUnits;

            private readonly NurseryPreview game;
            private readonly List<(TripStop Stop, Button Tile, GameObject Gap)> places = new List<(TripStop, Button, GameObject)>();

            public GameObject Root { get; }
            public Button Close { get; }

            public PresentsPanel(NurseryPreview game)
            {
                this.game = game;
                var content = game.Tray("Presents Panel", false, Height);
                Root = content.parent.gameObject;
                Close = SheetTitle("Presents Heading", content, "Presents", "Close presents", () => game.ShowPetPanel(PetPanel.Care)).Close;
                for (var i = 0; i < PetTrips.Stops.Count; i++)
                {
                    var stop = PetTrips.Stops[i];
                    var column = i % Columns;
                    var top = Top + i / Columns * (TileHeight + Down);
                    var gap = Box("Present to come " + (i + 1), content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                    InGrid(gap, column, top);
                    Dashes(gap, Corner);
                    var edge = gap.GetComponent<Image>();
                    edge.raycastTarget = true;
                    var mark = Label("Mark", gap, "?", 48, Hex(0x8A6A4F), TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                    SetRole(mark, TextRole.Heading);
                    var ask = gap.gameObject.AddComponent<Button>();
                    ask.targetGraphic = edge;
                    ask.transition = Selectable.Transition.None;
                    ask.onClick.AddListener(Clicked);
                    ask.onClick.AddListener(() => game.TellOfPresent(stop));

                    var tile = ActionButton("Present " + stop.Present, content, 0, 1, 0, 0, () => game.WearOrTakeOff(stop.Present), Paper, Ink);
                    InGrid((RectTransform)tile.transform, column, top);
                    SoftShapes.Radius(tile.image, Corner);
                    var name = tile.GetComponentInChildren<Text>();
                    name.text = PetTrips.Name(stop.Present);
                    FitText(name, 22, 28);
                    PlaceFromTop(name.rectTransform, 0, 1, Px(58), Px(82), 8, 8);
                    ArtAt("Art", tile.transform, "Trips/" + stop.Present, new Vector2(0.5f, 1), new Vector2(0, -Px(9) - Picture / 2), Picture);
                    places.Add((stop, tile, gap.gameObject));
                }

                Root.SetActive(false);
            }

            private static void InGrid(RectTransform rect, int column, float top)
            {
                // Three units at both ends keep the outlines of the outer ones inside the sheet's margins.
                var step = (Across - 6) / Columns;
                PlaceFromTop(rect, column / (float)Columns, (column + 1f) / Columns, top, top + TileHeight, 3 + column * step,
                    3 + (Columns - 1 - column) * step);
            }

            public void Show(PetState pet)
            {
                foreach (var (stop, tile, gap) in places)
                {
                    var given = game.household.Trips.HasPresent(stop.Present);
                    tile.gameObject.SetActive(given);
                    gap.SetActive(!given);
                    tile.image.color = pet.Appearance.Accessory == stop.Present ? Honey : Paper;
                }
            }
        }

        // A best friend at the door ---------------------------------------------------------------------------------------------

        private Visit visit;
        // The friend comes in once the room has been quiet until then.
        private float visitAfter;
        // It was sent away again before it could say hello: it waits until a pet's room is opened anew.
        private bool visitPut;
        // The day whose visitor was told of at the top of another place.
        private long visitTold = long.MinValue;

        // A pet that can have visitors now: at home, up and well.
        private bool CanHost(HouseholdCompanion companion)
        {
            var state = companion?.PetState;
            return state != null && !household.IsResting(companion.Slot) && !OnTrip(companion.Slot) && !IsSleepy(state) && !IsPoorly(state);
        }

        // The pet to visit from elsewhere: the one last seen, or else the first that can have a visitor.
        private int HostSlot()
        {
            if (CanHost(household.Active))
                return household.Active.Slot;
            foreach (var companion in household.Companions)
                if (CanHost(companion))
                    return companion.Slot;
            return -1;
        }

        // Once a second, while a best friend is at the door: it comes in where a pet sits quietly in its room; elsewhere a line at
        // the top tells of it, once.
        private void LetFriendIn()
        {
            var friend = household.VisitingFriend;
            if (friend == null || visit.Here)
                return;
            var room = RoomSlot();
            if (room < 0 && view != HouseholdView.Home || reminderHintSince >= 0)
                return;
            if (view == HouseholdView.PetRoom && CanHost(FindCompanion(petSlot)))
            {
                if (!visitPut && Time.unscaledTime >= visitAfter && petStage.Visitor == null && !petStage.BusyWithMove && !(coach != null && coach.gameObject.activeSelf))
                    ShowVisit(friend);
                return;
            }

            var day = PetCareDays.DayNumber(household.Now);
            var host = HostSlot();
            if (host < 0 || visitTold == day || road?.Shown == true || unlockCard?.Shown == true)
                return;
            visitTold = day;
            ShowTopHint($"{friend.Friend} is at the door!", "House", 10, () =>
            {
                OpenCompanion(host);
                visitAfter = Time.unscaledTime + 0.8f;
            });
            Sfx("chime", 0.6f);
        }

        private void ShowVisit(TripStop friend)
        {
            var pet = FindCompanion(petSlot).PetState;
            visit.Come(friend, pet.Name);
            ShowPetPanel(PetPanel.Visit);
            Sfx("chime", 0.8f);
        }

        // Hello! and out comes what it brought; or, once that is seen, goodbye.
        private void GreetGuest()
        {
            var friend = visit.Friend;
            if (friend == null || petPanel != PetPanel.Visit)
                return;
            if (visit.Gave)
            {
                EndVisit($"What a nice visit! {friend.Friend} waves goodbye.");
                return;
            }

            PetGift gift;
            try
            {
                gift = household.GreetFriend(petSlot);
            }
            catch (Exception error)
            {
                ReportFailure(error, "The gift couldn't be saved. Please try again.");
                return;
            }

            if (gift == PetGift.None)
            {
                // The door stood open too long.
                EndVisit($"{friend.Friend} had to go home. Maybe tomorrow!");
                return;
            }

            visit.Give(gift);
            FloatHearts(6);
            petStage.PlayReunion(2, 0.06f);
            PetVoice(household.PetCatalog.Get(friend.FriendBreed).Species);
            Sfx("present", 0.8f);
            visit.Go.Select();
        }

        // The phone's Back key: a guest that has given its gift is seen off, one that hasn't said hello yet waits outside.
        private void LeaveVisit()
        {
            if (visit.Gave)
            {
                GreetGuest();
                return;
            }

            visitPut = true;
            EndVisit(visit.Friend == null ? null : $"{visit.Friend.Friend} waits by the door.");
        }

        private void EndVisit(string line)
        {
            ShowPetPanel(PetPanel.Care);
            if (line != null)
                PaintPetRoom(line);
        }

        // The friend in the pet's room: it hops in from the right, sits down beside the pet, and leaves the same way.
        private sealed class Visit
        {
            private const float Height = 318, Inside = 720 - 2 * SheetPad;
            private const float LineTop = 80, LineFoot = 166;
            private const float SaysWidth = 212 * PxUnits;
            // Seconds: until it is at the door, on its way in and out, and how long its gift takes to the floor.
            private const float Knock = 0.4f, Way = 1.3f, Toss = 0.55f;
            // The koi's bowl, in mockup pixels, and where in it the fish swims (shares of the bowl).
            private const float Bowl = 158;
            private static readonly Rect InBowl = new Rect(28 / 176f, 50 / 176f, 112 / 176f, 88 / 176f);

            private readonly NurseryPreview game;
            private readonly RectTransform sheet;
            private readonly Text title;
            private readonly Text line;
            private readonly RectTransform spot;
            private readonly Image shade;
            private readonly RectTransform body;
            private readonly Image bowlBack;
            private readonly Image picture;
            private readonly Image bowlFront;
            private readonly Image giftShade;
            private readonly Image gift;
            private readonly SpeechBubble bubble;
            private PetPicture look;
            private Species species;
            private string host;
            private string says;
            private float saidAt;
            private float saysWidth;
            private float came;
            private float gave;
            private float left;
            private Vector2 size;

            public GameObject Root => sheet.parent.gameObject;
            public Button Go { get; }
            public Text Feedback => line;
            // Who is in the room, from the first hop to the last; null when nobody is.
            public TripStop Friend { get; private set; }
            public bool Here => Friend != null;
            public bool Gave => gave >= 0;
            public Sprite Sprite => Friend != null ? look.Sprite : null;

            public Visit(NurseryPreview game)
            {
                this.game = game;
                sheet = game.Tray("Visit Panel", false, Height);
                title = Label("Visit Title", sheet, "", 52, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                FitText(title, 32, 52);
                PlaceFromTop(title.rectTransform, 0, 1, 2, 74);
                line = Label("Visit Line", sheet, "", 30, Secondary, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero);
                SetRole(line, TextRole.Body);
                PlaceFromTop(line.rectTransform, 0, 1, LineTop, LineFoot);
                Go = ActionButton("Say hello", sheet, 0, 1, 0, 0, game.GreetGuest, Fern, Ink);
                Go.GetComponentInChildren<Text>().fontSize = 40;
                PlaceFromTop((RectTransform)Go.transform, 0, 1, 200, 200 + 107, 3, 3);

                var middle = new Vector2(0.5f, 0.5f);
                spot = Box("Visiting friend", game.safeArea, middle, middle, Vector2.zero, Vector2.zero);
                // Every sheet, page and note lies over it.
                spot.SetAsFirstSibling();
                shade = Shadow("Friend Shadow", spot, 0.16f);
                body = Box("Friend", spot, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, Vector2.zero);
                body.pivot = new Vector2(0.5f, 0);
                bowlBack = Layer("Bowl Back", PackedArt("Trips/BowlBack"));
                picture = Layer("Friend Picture", null);
                bowlFront = Layer("Bowl Front", PackedArt("Trips/BowlFront"));
                var tap = Surface(Box("Friend Touch", body, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero), Color.clear);
                tap.raycastTarget = true;
                var button = tap.gameObject.AddComponent<Button>();
                button.targetGraphic = tap;
                button.transition = Selectable.Transition.None;
                button.onClick.AddListener(Clicked);
                button.onClick.AddListener(game.GreetGuest);
                giftShade = Shadow("Visit Gift Shadow", spot, 0.16f);
                gift = ArtAt("Visit Gift", spot, "Present", new Vector2(0.5f, 0), Vector2.zero, Px(62));
                gift.rectTransform.pivot = new Vector2(0.5f, 0);
                bubble = new SpeechBubble("Visit Says", game.safeArea, Vector2.down, 0);
                bubble.Words.alignment = TextAnchor.MiddleCenter;
                Root.SetActive(false);
                Leave();
                SettleText(sheet);
            }

            private Image Layer(string objectName, Sprite sprite)
            {
                var image = Surface(Box(objectName, body, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, Vector2.zero), Color.white);
                image.rectTransform.pivot = new Vector2(0.5f, 0);
                image.sprite = sprite;
                return image;
            }

            public void Come(TripStop friend, string petName)
            {
                Friend = friend;
                host = petName;
                species = game.household.PetCatalog.Get(friend.FriendBreed).Species;
                look = game.FriendPicture(friend, true);
                came = Time.unscaledTime;
                gave = left = -1;
                Say(friend.Hello, came + Knock + Way);
                title.text = "Look who’s here!";
                Tell($"It’s {friend.Friend}! Best friends never come with empty {(species == Species.Fish ? "fins" : "paws")}.");
                Go.GetComponentInChildren<Text>().text = "Say hello";
                bowlBack.enabled = bowlFront.enabled = species == Species.Fish;
                gift.enabled = giftShade.enabled = false;
                spot.gameObject.SetActive(true);
            }

            // Every sentence on a line of its own, in a bubble as wide as they need.
            private void Say(string words, float at)
            {
                (says, saidAt) = (words.Replace("! ", "!\n").Replace("? ", "?\n").Replace(". ", ".\n"), at);
                bubble.Words.text = says;
                saysWidth = Balance(bubble.Words, SaysWidth - 2 * SpeechBubble.Side) + 2 * SpeechBubble.Side;
            }

            // Its lines are about as long as each other.
            private void Tell(string words)
            {
                line.text = words;
                var beside = Mathf.Max(0, (Inside - Balance(line, Inside)) / 2);
                PlaceFromTop(line.rectTransform, 0, 1, LineTop, LineFoot, beside, beside);
            }

            // (once it has come in)
            public void Give(PetGift found)
            {
                gave = Mathf.Max(Time.unscaledTime, came + Knock + Way);
                Say("This is for you!", gave + 0.1f);
                title.text = $"{Friend.Friend} brought {PetWants.GiftName(found)}!";
                Tell($"It’s on {host}’s gift shelf now.");
                Go.GetComponentInChildren<Text>().text = "Thank you!";
                SetArt(gift, GiftArt(found));
            }

            // Every frame while it is there.
            public void Tick(float now)
            {
                if (Friend == null)
                    return;
                var inRoom = game.view == HouseholdView.PetRoom;
                if (left < 0 && !(inRoom && game.petPanel == PetPanel.Visit))
                    left = now;
                if (left >= 0 && (now - left > Way || !inRoom || game.petPanel != PetPanel.Care) || look.Sprite == null)
                {
                    Leave();
                    return;
                }

                // As large as a pet of the room would be there, and on its floor.
                var (scale, foot) = game.BesideThePet();
                Fit(scale);
                var penned = shownSpecies != Species.Cat && shownSpecies != Species.Dog;
                var half = game.safeArea.rect.width / 2;
                var place = Mathf.Min(size.x / 2 + (penned ? Px(70) : Px(6)) * scale, half - size.x / 2 - Px(10));
                spot.anchoredPosition = new Vector2(place, foot - Px(penned ? 22 : 3) * scale);
                if (left < 0)
                    game.petStage.StandLeftOf(spot.TransformPoint(new Vector3(-size.x / 2, 0)).x / Screen.width, true);

                Move(now, half + size.x / 2 - place, scale);
                PlaceBubble(now);
            }

            private void Fit(float scale)
            {
                if (species == Species.Fish)
                {
                    size = Vector2.one * Px(Bowl) * scale;
                    foreach (var part in new[] { bowlBack, bowlFront })
                        part.rectTransform.sizeDelta = size;
                    var fish = look.Fit(InBowl.width * size.x, InBowl.height * size.y);
                    look.Stand(picture, new Vector2((InBowl.center.x - 0.5f) * size.x, InBowl.center.y * size.y - fish.y / 2), fish.x, fish.y);
                }
                else
                {
                    var pixels = game.petStage.GuestHeight(look.Sprite, species, PetStage.Grown);
                    var tall = game.HintLocal(new Vector2(0, pixels)).y - game.HintLocal(Vector2.zero).y;
                    size = look.Fit(Mathf.Max(Px(172), game.safeArea.rect.width * 0.3f), tall * look.Box.height);
                    look.Stand(picture, Vector2.zero, size.x, size.y);
                }

                body.sizeDelta = size;
            }

            // In from the right in three hops, and out again the same way; two hops for a hello; and it breathes. It looks at the
            // pet beside it, and where it goes.
            private void Move(float now, float away, float scale)
            {
                var into = Mathf.Clamp01((now - came - Knock) / Way);
                var outOf = left < 0 ? 0 : Mathf.Clamp01((now - left) / Way);
                var share = left < 0 ? 1 - into : outOf;
                var hop = share > 0 && share < 1 ? Mathf.Abs(Mathf.Sin(share * Mathf.PI * 4)) * Px(24) : 0;
                var hello = Gave && now > gave && left < 0 ? (now - gave) / 0.9f : 1;
                if (hello < 1)
                    hop = Mathf.Max(hop, Mathf.Abs(Mathf.Sin(hello * Mathf.PI * 2)) * Px(20));
                var breath = 1 + 0.012f * Mathf.Sin(now * 2.1f) - 0.05f * Mathf.Clamp01(1 - hop / Px(5)) * (share > 0 && share < 1 || hello < 1 ? 1 : 0);
                var turned = look.LooksRight == (left < 0) ? -1 : 1;
                body.localScale = new Vector3((species == Species.Fish ? 1 : turned) * (2 - breath), breath, 1);
                body.anchoredPosition = new Vector2(away * share, hop * scale);
                picture.rectTransform.localScale = new Vector3(species == Species.Fish ? turned : 1, 1, 1);
                shade.rectTransform.sizeDelta = new Vector2(size.x * 0.84f, Px(18) * scale) * (1 - 0.25f * hop / Px(24));
                shade.rectTransform.anchoredPosition = new Vector2(away * share, Px(3) * scale);

                // What it brought drops out in front of it, between the two.
                var toss = Gave ? Mathf.Clamp01((now - gave - 0.25f) / Toss) : 0;
                gift.enabled = giftShade.enabled = toss > 0 && outOf <= 0;
                if (!gift.enabled)
                    return;
                var landed = Mathf.Clamp01((now - gave - 0.25f - Toss) / 0.3f);
                var bounce = toss < 1 ? 0 : Mathf.Abs(Mathf.Sin(landed * Mathf.PI)) * Px(9) * (1 - landed);
                var from = new Vector2(-size.x * 0.15f, size.y * 0.42f);
                var to = new Vector2(-size.x / 2 - Px(4) * scale, -Px(20) * scale);
                gift.rectTransform.anchoredPosition = Vector2.Lerp(from, to, toss) +
                    new Vector2(0, Mathf.Sin(toss * Mathf.PI) * Px(56) * scale + bounce);
                gift.rectTransform.localScale = Vector3.one * scale * Mathf.Lerp(0.3f, 1, toss * 2);
                gift.rectTransform.localRotation = Quaternion.Euler(0, 0, 200 * (1 - toss));
                giftShade.rectTransform.sizeDelta = new Vector2(Px(50), Px(9)) * (scale * toss);
                giftShade.rectTransform.anchoredPosition = to + new Vector2(0, Px(3) * scale);
            }

            private void PlaceBubble(float now)
            {
                var shown = left < 0 && now > saidAt;
                if (shown)
                {
                    // Over its head, which is on the side it looks to, and no further over the pet beside it than it must.
                    var head = species == Species.Fish ? 0.5f : look.LooksRight ? 1 - look.Head : look.Head;
                    var at = spot.anchoredPosition + new Vector2((head - 0.5f) * size.x, size.y * (species == Species.Fish ? 1 : 0.95f));
                    var right = Mathf.Min(game.safeArea.rect.xMax - 18, spot.anchoredPosition.x + size.x / 2 + Px(14));
                    var along = Mathf.Clamp(at.x - right + saysWidth, Px(34), saysWidth - Px(34));
                    var height = bubble.Say(says, saysWidth, 0);
                    bubble.TailTo(along);
                    shown = game.PlaceSpeech(bubble.Root, at, at.y - size.y * 0.5f, saysWidth, height, along, now - saidAt);
                }

                bubble.Root.gameObject.SetActive(shown);
            }

            private void Leave()
            {
                Friend = null;
                look = default;
                spot.gameObject.SetActive(false);
                bubble.Root.gameObject.SetActive(false);
            }
        }
    }
}
