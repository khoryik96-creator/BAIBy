using System;
using System.Collections.Generic;
using BAIby.Application;
using BAIby.Character;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // Home again (docs/pet-trips.md): the bag stands beside the pet in its room, and what is in it comes out one thing at a
    // time over the whole screen: the postcard with the little finds, a lucky sight, the friend it met, a present to wear.
    public sealed partial class NurseryPreview
    {
        private enum PrizeKind { Postcard, Lucky, Friend, Present, Backpack }

        // One thing out of the bag. A postcard has a page, a friend and a present have a face to show.
        private sealed class Prize
        {
            public PrizeKind Kind;
            public Postcard Card;
            public TripPictures.Page Page;
            public PetPicture Friend;
            public PetPicture Wearer;
        }

        private HomeBag homeBag;
        private PrizeScreen prizeScreen;
        // What is in the bag that was opened last (or waits), and how far it has been shown.
        private TripBag openedBag;
        private readonly List<Prize> prizes = new List<Prize>();
        private int prizeShown;
        // The postcards of the last bag, which are marked as new until the next one.
        private readonly HashSet<(TripPlace Place, TripCard Card)> freshCards = new HashSet<(TripPlace, TripCard)>();
        // Said in the pet's room once its bag is empty, and whose room that is.
        private (int Slot, string Line) tripTale = (-1, null);
        // The trip's stars have not been shown yet: that waits for a room with a star pill.
        private bool tripStars;

        // Whether this pet is home with its bag still closed.
        private bool BagWaits(int slot) => household?.Trip is TripRecord trip && trip.Slot == slot && trip.IsHome;

        private void ApplyHomeBag()
        {
            homeBag.Root.SetActive(view == HouseholdView.PetRoom && petPanel == PetPanel.Bag && BagWaits(petSlot));
            presentsPanel.Root.SetActive(view == HouseholdView.PetRoom && petPanel == PetPanel.Presents);
            clothesPanel.Root.SetActive(view == HouseholdView.PetRoom && petPanel == PetPanel.Clothes);
            visit.Root.SetActive(view == HouseholdView.PetRoom && petPanel == PetPanel.Visit);
        }

        // The pet's room, with its bag to open.
        private void ShowHomeBag()
        {
            ShowPetPanel(PetPanel.Bag);
            var state = FindCompanion(petSlot)?.PetState;
            if (state == null || petPanel != PetPanel.Bag)
                return;
            var up = !IsSleepy(state) && !IsPoorly(state);
            homeBag.Show(household.Trip, state.Name, up);
            // Its pictures are painted while nobody waits for them yet.
            TripBag inside = null;
            try
            {
                inside = household.PeekIntoBag();
            }
            catch (Exception error)
            {
                Debug.LogWarning("The bag couldn't be looked into: " + error.Message);
            }

            FillPrizes(inside, state);
            if (up)
            {
                petStage.PlayReunion(2, 0.1f);
                PetVoice(state.Species);
            }

            homeBag.Open.Select();
        }

        private void FillPrizes(TripBag bag, PetState pet)
        {
            openedBag = bag;
            prizes.Clear();
            if (bag == null || pet == null)
                return;
            prizes.Add(CardPrize(PrizeKind.Postcard, bag, bag.Fun, pet));
            if (bag.Lucky)
                prizes.Add(CardPrize(PrizeKind.Lucky, bag, TripCard.Lucky, pet));
            if (bag.HeartsNow == PetTrips.PresentHearts)
                prizes.Add(new Prize
                {
                    Kind = PrizeKind.Present,
                    Friend = FriendPicture(bag.Stop),
                    Wearer = PictureOf(petStage.PortraitFor(ShownPet(pet.Appearance).WithAccessory(bag.Stop.Present), household.PetCatalog,
                        pet.Stage, large: true)),
                });
            else if (bag.HeartsNow > 0)
                prizes.Add(CardPrize(PrizeKind.Friend, bag, bag.HeartsNow >= PetTrips.BestHearts ? TripCard.BestFriends : TripCard.Friend, pet));
            if (bag.PassportFull)
                prizes.Add(new Prize { Kind = PrizeKind.Backpack });
        }

        // The card shows the pet that brought it, also when the album has it already from another one.
        private Prize CardPrize(PrizeKind kind, TripBag bag, TripCard card, PetState pet)
        {
            var postcard = new Postcard(bag.Stop.Place, card, bag.Trip.Home, pet.Name, pet.Stage, ShownPet(pet.Appearance));
            return new Prize
            {
                Kind = kind,
                Card = postcard,
                Page = TripArtist.Postcard(postcard, false),
                Friend = kind == PrizeKind.Friend ? FriendPicture(bag.Stop) : default,
            };
        }

        private void OpenTheBag()
        {
            var trip = ShownTrip;
            if (trip == null || !trip.IsHome)
                return;
            TripBag bag;
            try
            {
                bag = household.OpenBag();
            }
            catch (Exception error)
            {
                ReportFailure(error, "The bag couldn't be opened. Please try again.");
                return;
            }

            NoteTrip();
            if (bag == null)
                return;
            outings.Add((trip.Slot, PetCareDays.DayNumber(household.Now)));
            var pet = FindCompanion(trip.Slot).PetState;
            FillPrizes(bag, pet);
            tripStars = true;
            presentWaits |= bag.HeartsNow == PetTrips.PresentHearts;
            tripTale = (trip.Slot, HomecomingTale(trip.Slot, pet));
            freshCards.Clear();
            foreach (var prize in prizes)
                if (prize.Card != null && (prize.Kind != PrizeKind.Postcard || bag.IsNew))
                    freshCards.Add((prize.Card.Place, prize.Card.Card));
            Sfx("present", 0.9f);
            (albumFrom, albumTab) = (null, MapTab);
            SetTripScreen(TripScreen.Prize);
            prizeShown = 0;
            ShowPrize();
        }

        // What the trip did for the pet, or simply that it is back.
        private string HomecomingTale(int slot, PetState pet)
        {
            var outcome = household.TakeHomecoming();
            var line = outcome.CompletedCareDay ? $"That's a full day of care for {pet.Name}." : null;
            if (outcome.UnlockedBreeds != null)
                foreach (var breed in AnnouncedBreeds(outcome))
                    line = Joined(line, $"New breed to adopt: {BreedName(breed)}!");
            if (line != null)
                return line;
            foreach (var other in household.Companions)
                if (other.Slot != slot && other.IsReadable && !household.IsResting(other.Slot))
                    return $"{pet.Name} is telling {other.Name} all about it.";
            return $"{pet.Name} wants to tell you all about it.";
        }

        // The tale, once, in the room of the pet that tells it.
        private string TripTale(int slot)
        {
            if (tripTale.Slot != slot)
                return null;
            var line = tripTale.Line;
            tripTale = (-1, null);
            return line;
        }

        private void ShowPrize()
        {
            var prize = prizes[prizeShown];
            prizeScreen.Show(openedBag, prize, prizeShown + 1 < prizes.Count, !household.IsResting(openedBag.Trip.Slot));
            if (prize.Kind != PrizeKind.Postcard)
                Sfx(prize.Kind == PrizeKind.Present ? "present" : prize.Kind == PrizeKind.Friend ? "chime" : "levelup", 0.8f);
            prizeScreen.Go.Select();
        }

        private void NextPrize()
        {
            if (++prizeShown < prizes.Count)
                ShowPrize();
            else
                ShowTripPlace(openedBag.Stop.Place);
        }

        private void WearPresent()
        {
            if (!PutOn(openedBag.Trip.Slot, openedBag.Stop.Present))
                return;
            presentWaits = false;
            NextPrize();
        }

        // Once a second: what the trip brought besides, told where it can be seen.
        private void TellOfTrip()
        {
            if (!tripStars || RoomSlot() < 0)
                return;
            tripStars = false;
            ShowProgressNews();
        }

        // The narrowest a text can be without another line, so that its lines are about as long as each other.
        private static float Balance(Text text, float width)
        {
            var size = Measure(text, width);
            // (a word stays whole)
            var words = text.text;
            var low = 0f;
            foreach (var word in words.Split(' ', '\n'))
            {
                text.text = word;
                low = Mathf.Max(low, TextWidth(text) + 2);
            }

            text.text = words;
            var high = Mathf.Max(low, size.x);
            for (var i = 0; i < 7; i++)
            {
                var middle = (low + high) / 2;
                if (Measure(text, middle).y > size.y + 0.5f)
                    low = middle;
                else
                    high = middle;
            }

            return Mathf.Ceil(high) + 2;
        }

        // Home again: the bag stands on the floor beside the pet, a little nearer, and the pet can't wait to show it.
        private sealed class HomeBag
        {
            private const float Height = 262;
            // In mockup pixels: the bag's middle from the middle of the screen, how large it is, and how far nearer than the
            // pet's feet it stands.
            private const float Aside = 105, Wide = 148, High = 160, Nearer = 28;
            private const float SaysWidth = 196 * PxUnits, TailAt = 48;
            // It wiggles at the end of every round, in seconds.
            private const float Round = 2.4f;
            // Where a find, a postcard and another find look out of it, in a bag 140 wide.
            private static readonly (Vector2 At, float Lean, float Size)[] Looking =
            {
                (new Vector2(105, -31), 0, 46), (new Vector2(50, -28), 12, 84), (new Vector2(89, -49), -12, 50)
            };

            private readonly NurseryPreview game;
            private readonly RectTransform sheet;
            private readonly Text title;
            private readonly Text line;
            private readonly RectTransform spot;
            private readonly RectTransform swing;
            private readonly TripBagPicture bag;
            private readonly SpeechBubble bubble;
            private float opened;
            private bool says;

            public GameObject Root => sheet.parent.gameObject;
            public Button Open { get; }
            public Text Feedback => line;

            public HomeBag(NurseryPreview game)
            {
                this.game = game;
                sheet = game.Tray("Trip Bag Panel", false, Height);
                title = Label("Trip Home Title", sheet, "", 52, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                FitText(title, 32, 52);
                PlaceFromTop(title.rectTransform, 0, 1, 2, 74);
                line = Label("Trip Home Line", sheet, "", 30, Secondary, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero);
                FitText(line, 24, 30);
                PlaceFromTop(line.rectTransform, 0, 1, 74, 118);
                Open = ActionButton("Open the bag", sheet, 0, 1, 0, 0, game.OpenTheBag, Fern, Ink);
                Open.GetComponentInChildren<Text>().fontSize = 40;
                PlaceFromTop((RectTransform)Open.transform, 0, 1, 146, 146 + 107, 3, 3);

                var middle = new Vector2(0.5f, 0.5f);
                spot = Box("Trip Home Bag", game.safeArea, middle, middle, Vector2.zero, Vector2.zero);
                var shade = Shadow("Bag Shadow", spot, 0.16f);
                shade.rectTransform.sizeDelta = new Vector2(Px(140), Px(16));
                shade.rectTransform.anchoredPosition = new Vector2(0, Px(2));
                swing = Box("Trip bag", spot, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, Vector2.zero);
                swing.pivot = new Vector2(0.5f, 0.1f);
                swing.sizeDelta = new Vector2(Px(Wide), Px(High));
                swing.anchoredPosition = new Vector2(0, Px(High) * 0.1f);
                var tap = Surface(swing, Color.clear);
                tap.raycastTarget = true;
                bag = new TripBagPicture("Bag", swing, Vector2.zero, Px(Wide), Looking);
                var button = swing.gameObject.AddComponent<Button>();
                button.targetGraphic = tap;
                button.transition = Selectable.Transition.None;
                button.onClick.AddListener(Clicked);
                button.onClick.AddListener(game.OpenTheBag);
                bubble = new SpeechBubble("Trip Home Says", game.safeArea, Vector2.down, TailAt);
                spot.gameObject.SetActive(false);
                bubble.Root.gameObject.SetActive(false);
                Root.SetActive(false);
                SettleText(sheet);
            }

            public void Show(TripRecord trip, string name, bool up)
            {
                title.text = name + " is home!";
                line.text = "There’s something in the bag.";
                var finds = trip.Stop.Finds;
                bag.Show(GiftArt(finds[1]), "Trips/Postcard", GiftArt(finds[0]), false);
                says = up;
                opened = Time.unscaledTime;
            }

            // Every frame: the bag stays on the floor of the room, wherever the sheet leaves it, and the pet to the left of it.
            public void Tick(float now)
            {
                var here = Root.activeInHierarchy;
                if (spot.gameObject.activeSelf != here)
                    spot.gameObject.SetActive(here);
                if (!here)
                {
                    bubble.Root.gameObject.SetActive(false);
                    return;
                }

                foreach (var prize in game.prizes)
                    prize.Page?.Look();
                var (scale, foot) = game.BesideThePet();
                spot.localScale = Vector3.one * scale;
                spot.anchoredPosition = new Vector2(Px(Aside) * scale, foot - Px(Nearer) * scale);
                game.petStage.StandLeftOf(spot.TransformPoint(new Vector3(-Px(Wide / 2 - 8), 0)).x / Screen.width);
                var round = Mathf.Repeat(now - opened - 1, Round) / Round;
                swing.localRotation = Quaternion.Euler(0, 0, now - opened < 1 ? 0 : Wiggle(round));
                PlaceBubble(now - opened);
            }

            private static float Wiggle(float round)
            {
                if (round < 0.8f)
                    return 0;
                var at = (round - 0.8f) / 0.04f;
                var turns = new[] { 0f, 6, -6, 4, -3, 0 };
                var i = Mathf.Min(4, Mathf.FloorToInt(at));
                return Mathf.Lerp(turns[i], turns[i + 1], at - i);
            }

            private void PlaceBubble(float age)
            {
                var shown = says && age > 0.3f && game.TryGetFace(out _);
                if (shown)
                {
                    game.TryGetFace(out var face);
                    var height = bubble.Say("I’m home!\nLook what I found!", SaysWidth, 0);
                    shown = game.PlaceSpeech(bubble.Root, face, SaysWidth, height, TailAt, age - 0.3f);
                }

                bubble.Root.gameObject.SetActive(shown);
            }
        }

        // What stands beside the pet: how large it is in the room that the sheet leaves, and where the pet's feet are, from the
        // middle of the safe area.
        private (float Scale, float Foot) BesideThePet()
        {
            var sheet = HintLocal(new Vector2(0, stageBottom)).y;
            var floor = petStage.TryGetFloorScreenY(out var y) ? HintLocal(new Vector2(0, y)).y : sheet + Px(70);
            var open = safeArea.rect.yMax - HeaderTop - HeaderRow - sheet;
            var scale = Mathf.Clamp(open / Px(480), 0.45f, 1);
            // Its own foot is nearer than the pet's, and still on the floor.
            return (scale, Mathf.Max(floor, sheet + Px(36) * scale));
        }

        // Puts a bubble over the head of the pet, its tail `along` units from the bubble's left edge. False when the room is too
        // low for it. It pops up and then keeps with the pet.
        private bool PlaceSpeech(RectTransform bubble, Rect face, float width, float height, float along, float age) =>
            PlaceSpeech(bubble, HintLocal(new Vector2(face.center.x + face.width * 0.42f, face.yMax)),
                HintLocal(new Vector2(face.center.x, face.yMin)).y, width, height, along, age);

        // The same over anyone's head, its top and its chin counted from the middle of the safe area.
        private bool PlaceSpeech(RectTransform bubble, Vector2 tip, float chin, float width, float height, float along, float age)
        {
            const float tail = 26;
            var ceiling = safeArea.rect.yMax - HeaderTop - HeaderRow - 16;
            var foot = Mathf.Min(tip.y + tail, ceiling - height);
            if (foot < tip.y + tail - (tip.y - chin) * 0.45f)
                return false;
            var left = Mathf.Clamp(tip.x - along, safeArea.rect.xMin + 18, safeArea.rect.xMax - 18 - width);
            var middle = new Vector2(0.5f, 0.5f);
            bubble.anchorMin = bubble.anchorMax = middle;
            bubble.pivot = new Vector2(along / width, 0);
            bubble.sizeDelta = new Vector2(width, height);
            bubble.anchoredPosition = new Vector2(left + along, foot);
            var k = Mathf.Clamp01(age / 0.35f) - 1;
            bubble.localScale = Vector3.one * Mathf.Max(0.01f, 1 + 2.7f * k * k * k + 1.7f * k * k);
            return true;
        }

        // A postcard, large: what the pet did, what it wrote about it, and the stamp of the place or the face of a friend.
        private sealed class BigPostcard
        {
            private const float Width = 348 * PxUnits;
            private const float Pad = 14 * PxUnits;
            private const float PictureHeight = 224 * PxUnits;
            private const float WordsTop = Pad + PictureHeight + 10 * PxUnits;
            private const float LeastWords = 74 * PxUnits;
            private const float Stamp = 78 * PxUnits, Face = 66 * PxUnits;

            private readonly Image paper;
            private readonly Image mist;
            private readonly Image photo;
            private readonly Text title;
            private readonly Text note;
            private readonly Image stamp;
            private readonly FaceDisc face;
            private readonly RectTransform faceSpot;
            private readonly RectTransform badge;
            private readonly CanvasGroup fade;
            private TripPlace place;
            private TripPictures.Page page;
            private float came;

            // Turned about its middle; `Height` tall, its lip not counted.
            public RectTransform Root { get; }
            public float Height { get; private set; }

            public BigPostcard(string objectName, Transform parent)
            {
                Root = Box(objectName, parent, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, Vector2.zero);
                fade = Root.gameObject.AddComponent<CanvasGroup>();
                paper = Surface(Box("Paper", Root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero), Color.white);
                SoftShapes.Radius(paper, Px(20));
                Sticker(paper, 3, 5);
                var frame = Box("Picture", paper.transform, Vector2.up, Vector2.one, new Vector2(Pad, -Pad - PictureHeight), new Vector2(-Pad, -Pad));
                var ground = Surface(frame, Sky);
                SoftShapes.Radius(ground, Px(12));
                Edge(ground, 3);
                mist = Picture("Mist", frame);
                photo = Picture("Photo", frame);
                title = Label(objectName + " Title", paper.transform, "", 50, Ink, TextAnchor.UpperLeft, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                SetRole(title, TextRole.Heading);
                title.lineSpacing = 0.8f;
                note = Label(objectName + " Note", paper.transform, "", 30, Secondary, TextAnchor.UpperLeft, Vector2.zero, Vector2.one, Vector2.zero);
                SetRole(note, TextRole.Body);
                stamp = ArtAt("Stamp", paper.transform, "Trips/StampPark", Vector2.one, Vector2.zero, Stamp);
                faceSpot = Box("Friend", paper.transform, Vector2.one, Vector2.one, Vector2.zero, Vector2.zero);
                face = new FaceDisc("Friend Face", faceSpot, new Vector2(0.5f, 0.5f), Vector2.zero, Face, Butter);
                faceSpot.localRotation = Quaternion.Euler(0, 0, -6);
                badge = Box("New", Root, Vector2.one, Vector2.one, Vector2.zero, Vector2.zero);
                Place(badge, Vector2.one, Vector2.zero, Vector2.zero);
                badge.pivot = new Vector2(0.5f, 0.5f);
                badge.sizeDelta = Vector2.one * Px(74);
                badge.anchoredPosition = new Vector2(-Px(27), -Px(17));
                badge.localRotation = Quaternion.Euler(0, 0, -12);
                var disc = Surface(badge, Berry);
                SoftShapes.Disc(disc);
                Sticker(disc, 3, 4);
                Label("New Label", badge, "New!", 37, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
            }

            private static Image Picture(string objectName, RectTransform frame)
            {
                var rim = Px(3) - 0.6f;
                var image = Surface(Box(objectName, frame, Vector2.zero, Vector2.one, new Vector2(rim, rim), new Vector2(-rim, -rim)), Color.white);
                image.gameObject.AddComponent<PictureShape>().Set(Px(12) - rim, new Vector2(0.5f, 0.5f));
                return image;
            }

            public void Show(Postcard card, TripPictures.Page picture, PetPicture friend, bool isNew)
            {
                var stop = card.Stop;
                var met = card.Card == TripCard.Friend || card.Card == TripCard.BestFriends;
                (place, page, came) = (card.Place, picture, -1);
                paper.color = card.Card == TripCard.BestFriends ? Honey : Color.white;
                note.color = card.Card == TripCard.BestFriends ? Ink : Secondary;
                mist.sprite = PackedArt("Trips/Mist" + place);
                mist.enabled = mist.sprite != null;
                // (a friend's name keeps to one line)
                title.text = stop.TitleOf(card.Card).Replace(stop.Friend, stop.Friend.Replace(' ', '\u00a0'));
                note.text = PetTrips.Said(stop.NoteOf(card.Card, card.Look.Species), card.Look.Species);
                stamp.gameObject.SetActive(!met);
                faceSpot.gameObject.SetActive(met);
                if (met)
                    face.ShowPet(friend);
                else
                    SetArt(stamp, "Trips/Stamp" + place);
                badge.gameObject.SetActive(isNew);

                // The words beside the stamp, in the middle of what is left under the picture.
                var side = met ? Face : Stamp;
                var room = Width - 2 * Pad - Px(10) - side - Px(8);
                var head = Measure(title, room).y;
                var foot = Measure(note, room).y;
                var gap = Px(4);
                var words = Mathf.Max(LeastWords, head + gap + foot);
                var top = WordsTop + (words - head - gap - foot) / 2;
                var left = Pad + Px(6);
                PlaceFromTop(title.rectTransform, 0, 0, top, top + head, left, -left - Balance(title, room));
                PlaceFromTop(note.rectTransform, 0, 0, top + head + gap, top + head + gap + foot, left, -left - Balance(note, room));
                var middle = new Vector2(-Pad - Px(4) - side / 2, -WordsTop - words / 2);
                stamp.rectTransform.anchoredPosition = middle;
                faceSpot.anchoredPosition = middle;
                Height = WordsTop + words + Px(16);
                Root.sizeDelta = new Vector2(Width, Height);
                Tick(10);
            }

            // Every frame it shows; `age`: how long ago it came. It lands on the screen, its stamp is pressed on, and what is new
            // says so. The picture comes out of the mist when it is ready.
            public void Tick(float age)
            {
                var sprite = page?.Look();
                photo.enabled = sprite != null;
                photo.sprite = sprite;
                if (sprite != null && came < 0)
                    came = Time.unscaledTime - (age < 0.1f ? 1 : 0);
                photo.color = new Color(1, 1, 1, sprite == null ? 0 : Mathf.Clamp01((Time.unscaledTime - came) / 0.3f));
                mist.enabled = mist.sprite != null && photo.color.a < 1;

                // (a little too far, and back)
                var k = Mathf.Clamp01(age / 0.5f) - 1;
                var land = 1 + 2.2f * k * k * k + 1.2f * k * k;
                Root.localRotation = Quaternion.Euler(0, 0, Mathf.LerpUnclamped(-9, 2.5f, land));
                Root.localScale = Vector3.one * Mathf.LerpUnclamped(1.15f, 1, land);
                Drop = Mathf.LerpUnclamped(Px(120), 0, land);
                fade.alpha = Mathf.Clamp01(age / 0.15f);
                var ink = Mathf.Clamp01((age - 0.5f) / 0.35f);
                var press = ink * ink;
                stamp.color = new Color(1, 1, 1, ink);
                stamp.rectTransform.localScale = faceSpot.localScale = Vector3.one * Mathf.Lerp(2.2f, 1, press);
                stamp.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(-40, -10, press));
                if (faceSpot.gameObject.activeSelf)
                    faceSpot.localScale = Vector3.one * Spring((age - 0.4f) / 0.35f);
                badge.localScale = Vector3.one * Spring((age - 0.35f) / 0.35f);
            }

            // How far over its place it still is.
            public float Drop { get; private set; }
        }

        // From nothing to full size, with a little too much on the way.
        private static float Spring(float share)
        {
            if (share <= 0)
                return 0.001f;
            var k = Mathf.Clamp01(share) - 1;
            return Mathf.Max(0.001f, 1 + 2.7f * k * k * k + 1.7f * k * k);
        }

        // What a bag held, one thing on each screen, over turning rays.
        private sealed class PrizeScreen
        {
            private const float CardTop = 92 * PxUnits;
            private const float ButtonHeight = 58 * PxUnits, LaterHeight = 50 * PxUnits, ButtonGap = 14 * PxUnits, Foot = 34 * PxUnits;
            private const float Half = 171 * PxUnits;
            private const float TileHeight = 88 * PxUnits, TileGap = 10 * PxUnits, TilesWidth = 366 * PxUnits;
            private const int MostFinds = 4;

            private readonly NurseryPreview game;
            private readonly RectTransform root;
            private readonly RaySky sky;
            private readonly Confetti confetti;
            // Everything but the buttons, as on a phone 390 wide; smaller where the screen is too low for it.
            private readonly RectTransform column;
            private readonly RectTransform heading;
            private readonly Text headingText;
            private readonly BigPostcard postcard;
            private readonly RectTransform extras;
            private readonly CanvasGroup extrasFade;
            private readonly Text findsTitle;
            private readonly (RectTransform Root, Image Art, Text Label)[] tiles = new (RectTransform, Image, Text)[MostFinds];
            private readonly Text line;
            private readonly RectTransform luck;
            private readonly RectTransform hearts;
            private readonly Image[] heartArt = new Image[PetTrips.BestHearts];
            private readonly RectTransform present;
            private readonly Image shade;
            private readonly Image wearer;
            private readonly Image backpack;
            private readonly Text presentName;
            private readonly RectTransform giver;
            private readonly FaceDisc giverFace;
            private readonly Text giverText;
            private readonly Text goText;
            private readonly Button later;
            private readonly Text error;
            private Prize shown;
            private float needed;
            private float spare;
            private float extrasTop;
            private Vector2 extrasAt;
            private float shownAt;
            private float laidOut = -1;

            public GameObject Root => root.gameObject;
            public Button Go { get; }
            public Text Feedback => error;

            public PrizeScreen(NurseryPreview game, Transform layer)
            {
                this.game = game;
                root = Box("Trip Prize", layer, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                // A tap anywhere has everything in its place at once.
                sky = new RaySky(root, () => shownAt -= 5);
                confetti = new Confetti(root);

                var top = new Vector2(0.5f, 1);
                column = Box("Column", root, top, top, Vector2.zero, Vector2.zero);
                column.pivot = top;
                heading = Box("Trip Prize Heading", column, top, top, Vector2.zero, Vector2.zero);
                var pill = Surface(heading, Paper);
                SoftShapes.Radius(pill, Px(18));
                Edge(pill, 3);
                headingText = Label("Trip Prize Heading Text", heading, "", 35, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                headingText.horizontalOverflow = HorizontalWrapMode.Overflow;

                extras = Box("Extras", column, top, top, Vector2.zero, Vector2.zero);
                extrasFade = extras.gameObject.AddComponent<CanvasGroup>();
                extrasFade.blocksRaycasts = false;
                findsTitle = Label("Also in the bag", extras, "Also in the bag", 37, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                for (var i = 0; i < tiles.Length; i++)
                {
                    var tile = Box("Find " + i, extras, top, top, Vector2.zero, Vector2.zero);
                    var ground = Surface(tile, Paper);
                    SoftShapes.Radius(ground, Px(18));
                    Edge(ground, 3);
                    var art = ArtAt("Find Art " + i, tile, "Star", top, new Vector2(0, -Px(35)), Px(48));
                    var label = Label("Find Name " + i, tile, "", 27, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                    SetRole(label, TextRole.Strong);
                    FitText(label, 22, 27);
                    PlaceFromTop(label.rectTransform, 0, 1, Px(59), Px(82), 12, 12);
                    tiles[i] = (tile, art, label);
                }

                line = Label("Trip Prize Line", extras, "", 30, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                SetRole(line, TextRole.Strong);
                luck = Box("Luck", extras, top, top, Vector2.zero, Vector2.zero);
                var note = Surface(luck, Paper);
                SoftShapes.Radius(note, Px(22));
                Edge(note, 3);
                ArtAt("Clover", luck, "Trips/CloverLeaf", new Vector2(0, 0.5f), new Vector2(Px(37), 0), Px(44));
                var lucky = Label("Luck Text", luck, "You don’t see that every day!", 34, Ink, TextAnchor.MiddleLeft, new Vector2(Px(66), 0), Vector2.one,
                    new Vector2(-Px(12), 0), FontStyle.Bold);
                SetRole(lucky, TextRole.Heading);
                FitText(lucky, 26, 34);
                hearts = Box("Friendship hearts", extras, top, top, Vector2.zero, Vector2.zero);
                for (var i = 0; i < heartArt.Length; i++)
                    heartArt[i] = ArtAt("Heart " + i, hearts, "HeartEmpty", new Vector2(0.5f, 0.5f), new Vector2((i - 1) * Px(56), 0), Px(50));

                present = Box("Present", column, top, top, Vector2.zero, Vector2.zero);
                shade = Shadow("Present Shadow", present, 0.16f);
                wearer = Surface(Box("Wearing it", present, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, Vector2.zero), Color.white);
                backpack = ArtAt("Golden backpack", present, "Trips/BackpackGold", new Vector2(0.5f, 0), new Vector2(0, Px(140)), Px(260));
                presentName = Label("Present Name", column, "", 63, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                FitText(presentName, 38, 63);
                giver = Box("Giver", column, top, top, Vector2.zero, Vector2.zero);
                giverFace = new FaceDisc("Giver Face", giver, new Vector2(0, 0.5f), new Vector2(Px(20), 0), Px(40), Butter);
                giverText = Label("Giver Name", giver, "", 31, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero);
                giverText.horizontalOverflow = HorizontalWrapMode.Overflow;
                // Last, so that it lies over what it lands on.
                postcard = new BigPostcard("Postcard", column);

                Go = ActionButton("Trip prize next", root, 0, 1, 0, 0, Press, Fern, Ink);
                goText = Go.GetComponentInChildren<Text>();
                goText.fontSize = 40;
                later = ActionButton("Keep it for later", root, 0, 1, 0, 0, game.NextPrize, Paper, Ink);
                later.GetComponentInChildren<Text>().fontSize = 33;
                error = Label("Trip Prize Feedback", root, "", 27, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero);
                FitText(error, 22, 27);
                Root.SetActive(false);
                SettleText(root);
            }

            private void Press()
            {
                if (shown?.Kind == PrizeKind.Present && later.gameObject.activeSelf)
                    game.WearPresent();
                else
                    game.NextPrize();
            }

            public void Show(TripBag bag, Prize prize, bool more, bool canWear)
            {
                shown = prize;
                shownAt = Time.unscaledTime;
                laidOut = -1;
                error.text = string.Empty;
                var stop = bag.Stop;
                sky.Paint(prize.Kind, stop.Toy);
                var card = prize.Card != null;
                postcard.Root.gameObject.SetActive(card);
                present.gameObject.SetActive(!card);
                presentName.gameObject.SetActive(!card);
                giver.gameObject.SetActive(!card);
                extras.gameObject.SetActive(card);
                luck.gameObject.SetActive(prize.Kind == PrizeKind.Lucky);
                hearts.gameObject.SetActive(prize.Kind == PrizeKind.Friend);
                findsTitle.gameObject.SetActive(prize.Kind == PrizeKind.Postcard);
                foreach (var tile in tiles)
                    tile.Root.gameObject.SetActive(false);
                line.text = string.Empty;

                var best = bag.HeartsNow >= PetTrips.BestHearts;
                headingText.text = prize.Kind == PrizeKind.Postcard ? stop.Name : prize.Kind == PrizeKind.Lucky ? "What luck!"
                    : prize.Kind == PrizeKind.Friend ? best ? "Best friends!" : "A new friend!"
                    : prize.Kind == PrizeKind.Present ? "A present!" : "Passport full!";
                goText.text = prize.Kind == PrizeKind.Present && canWear ? "Wear it now"
                    : prize.Kind == PrizeKind.Friend || prize.Kind == PrizeKind.Backpack ? "Hooray!"
                    : more ? "There’s more!" : "Keep it";
                later.gameObject.SetActive(prize.Kind == PrizeKind.Present && canWear);
                Lay(heading, Px(16), Px(46), TextWidth(headingText) / 2 + Px(23));

                if (card)
                {
                    postcard.Show(prize.Card, prize.Page, prize.Friend, prize.Kind != PrizeKind.Postcard || bag.IsNew);
                    var y = 0f;
                    switch (prize.Kind)
                    {
                        case PrizeKind.Postcard:
                            y = ShowFinds(bag);
                            break;
                        case PrizeKind.Lucky:
                            Lay(luck, 0, Px(66), Px(175));
                            y = Px(66);
                            break;
                        default:
                            for (var i = 0; i < heartArt.Length; i++)
                                SetArt(heartArt[i], i < bag.HeartsNow ? "Heart" : "HeartEmpty");
                            Lay(hearts, 0, Px(50), Px(90));
                            line.fontSize = 31;
                            line.text = best ? "Now they come to visit your home too."
                                : $"They loved the {PetTrips.Name(bag.Trip.Gift).ToLowerInvariant()}! Bring another one next time.";
                            y = LayLine(Px(64));
                            break;
                    }

                    extrasTop = CardTop + postcard.Height + Px(5);
                    needed = extrasTop + y;
                    spare = prize.Kind == PrizeKind.Postcard ? Px(65) : Px(80);
                }
                else
                {
                    var foot = Px(356);
                    Lay(present, Px(150), foot, Px(195));
                    var golden = prize.Kind == PrizeKind.Backpack;
                    wearer.gameObject.SetActive(!golden);
                    backpack.gameObject.SetActive(golden);
                    if (!golden)
                        prize.Wearer.Stand(wearer, Vector2.zero, Px(320), Px(342));
                    shade.rectTransform.sizeDelta = new Vector2(Px(golden ? 190 : 230), Px(26));
                    shade.rectTransform.anchoredPosition = new Vector2(0, golden ? Px(8) : Px(2));
                    presentName.text = golden ? "A golden backpack" : stop.PresentName;
                    Lay(presentName.rectTransform, Px(150) + foot + Px(32), Px(48), Px(171));
                    giverFace.Ground.gameObject.SetActive(!golden);
                    if (!golden)
                        giverFace.ShowPet(prize.Friend);
                    giverText.text = golden ? "All nine stamps in one passport." : "A present from " + stop.Friend;
                    var lead = golden ? 0 : Px(50);
                    giverText.rectTransform.offsetMin = new Vector2(lead, 0);
                    Lay(giver, Px(150) + foot + Px(86), Px(40), (lead + TextWidth(giverText)) / 2);
                    needed = Px(150) + foot + Px(126);
                    spare = 0;
                }

                if (prize.Kind != PrizeKind.Postcard)
                    confetti.Start();
                else
                    confetti.Stop();
                Tick(0);
            }

            // The little finds, each kind once, a gift nobody wanted, and the stars.
            private float ShowFinds(TripBag bag)
            {
                var things = new List<(string Art, string Name)>();
                foreach (var find in bag.Finds)
                {
                    var name = PetTrips.Name(find);
                    var before = things.FindIndex(thing => thing.Art == GiftArt(find));
                    if (before < 0)
                        things.Add((GiftArt(find), name));
                    else
                        things[before] = (GiftArt(find), CountOf(bag.Finds, find) + " × " + name);
                }

                if (bag.CameBack != PetGift.None)
                    things.Add((GiftArt(bag.CameBack), "Came back"));
                things.Add(("Star", "+" + bag.Stars));
                var count = Mathf.Min(things.Count, tiles.Length);
                Lay(findsTitle.rectTransform, 0, Px(30), Half);
                var widths = new float[count];
                var total = (count - 1) * TileGap;
                for (var i = 0; i < count; i++)
                {
                    SetArt(tiles[i].Art, things[i].Art);
                    tiles[i].Label.text = things[i].Name;
                    widths[i] = Mathf.Max(Px(96), TextWidth(tiles[i].Label) + 34);
                    total += widths[i];
                }

                // Many of them stand closer: the short ones give way first.
                for (var i = 0; i < count && total > TilesWidth; i++)
                {
                    var least = Mathf.Max(Px(66), TextWidth(tiles[i].Label) + 34);
                    var give = Mathf.Min(widths[i] - least, total - TilesWidth);
                    widths[i] -= give;
                    total -= give;
                }

                if (total > TilesWidth)
                    for (var i = 0; i < count; i++)
                        widths[i] *= (TilesWidth - (count - 1) * TileGap) / (total - (count - 1) * TileGap);
                var x = -Mathf.Min(total, TilesWidth) / 2;
                for (var i = 0; i < count; i++)
                {
                    tiles[i].Root.gameObject.SetActive(true);
                    Lay(tiles[i].Root, Px(36), TileHeight, widths[i] / 2, x + widths[i] / 2);
                    x += widths[i] + TileGap;
                }

                var y = Px(36) + TileHeight;
                if (bag.IsNew)
                    return y;
                line.fontSize = 28;
                line.text = "You have this card, so here are 5 more stars.";
                return LayLine(y + Px(18));
            }

            private static int CountOf(IReadOnlyList<PetGift> finds, PetGift gift)
            {
                var count = 0;
                foreach (var find in finds)
                    if (find == gift)
                        count++;
                return count;
            }

            private float LayLine(float top)
            {
                var width = Balance(line, Px(320));
                var height = Measure(line, width).y;
                Lay(line.rectTransform, top, height, width / 2);
                return top + height;
            }

            // Puts a part of the column at a distance from its top, `half` to each side of its middle.
            private static void Lay(RectTransform rect, float top, float height, float half, float middle = 0)
            {
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1);
                rect.offsetMin = new Vector2(middle - half, -top - height);
                rect.offsetMax = new Vector2(middle + half, -top);
            }

            // The buttons keep to the foot of the screen. What is above them has the room of a phone, or is made to fit.
            private void Layout()
            {
                var height = root.rect.height;
                if (Mathf.Approximately(height, laidOut) || height <= 0)
                    return;
                laidOut = height;
                var foot = Mathf.Min(Foot, height * 0.05f);
                var over = foot;
                if (later.gameObject.activeSelf)
                {
                    PutButton(later, foot, LaterHeight);
                    over += LaterHeight + ButtonGap;
                }

                PutButton(Go, over, ButtonHeight);
                over += ButtonHeight;
                error.rectTransform.anchorMin = error.rectTransform.anchorMax = new Vector2(0.5f, 0);
                error.rectTransform.offsetMin = new Vector2(-Half, over + 6);
                error.rectTransform.offsetMax = new Vector2(Half, over + 46);
                var room = height - over - Px(24);
                var scale = Mathf.Min(1, room / (needed + Px(20)));
                column.localScale = Vector3.one * scale;
                // What is left goes between the card and what came with it. A taller phone than most has some over all of it too.
                var between = Mathf.Min(spare, Mathf.Max(0, room / scale - needed));
                var above = Mathf.Max(0, room / scale - Px(728)) * 0.4f;
                column.anchoredPosition = new Vector2(0, -above * scale);
                Lay(extras, extrasTop + between, 10, Px(195));
                extrasAt = extras.anchoredPosition;
                sky.SetMiddle((above + Px(shown.Card != null ? 330 : 370)) * scale);
            }

            private static void PutButton(Button button, float foot, float height)
            {
                var rect = (RectTransform)button.transform;
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0);
                rect.offsetMin = new Vector2(-Half, foot);
                rect.offsetMax = new Vector2(Half, foot + height);
            }

            public void Tick(float delta)
            {
                if (!Root.activeInHierarchy || shown == null)
                    return;
                Layout();
                var now = Time.unscaledTime;
                var age = now - shownAt;
                sky.Turn(now);
                confetti.Tick(delta);
                // What comes next is painted meanwhile.
                foreach (var prize in game.prizes)
                    prize.Page?.Look();
                heading.localScale = Vector3.one * Spring(age / 0.3f);
                if (shown.Card != null)
                {
                    postcard.Tick(age);
                    postcard.Root.anchoredPosition = new Vector2(0, -CardTop - postcard.Height / 2 + postcard.Drop);
                    var up = Mathf.Clamp01((age - 0.6f) / 0.4f);
                    var late = 1 - (1 - up) * (1 - up);
                    extrasFade.alpha = up;
                    extras.anchoredPosition = extrasAt - new Vector2(0, Px(36) * (1 - late));
                    // The hearts beat in one after the other; the newest last, and larger.
                    for (var i = 0; i < heartArt.Length; i++)
                        heartArt[i].rectTransform.localScale = Vector3.one * Spring((age - 0.6f - i * 0.14f) / 0.4f);
                }
                else
                {
                    present.localScale = Vector3.one * Spring(age / 0.45f);
                }
            }
        }
    }
}
