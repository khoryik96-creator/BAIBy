using System;
using System.Collections.Generic;
using BAIby.Character;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // While a pet is out (docs/pet-trips.md): the road it walks along, the screen that shows how far it is and what it has to
    // say, and the one question it asks when it gets there.
    public sealed partial class NurseryPreview
    {
        // Big pictures that only trips show, each with when a screen last used it: they go again soon after (LetPicturesGo).
        private static readonly Dictionary<string, float> TripScenery = new Dictionary<string, float>();

        // A trip's picture that is drawn anew in every frame it shows; `rolls` lets it start again where it ends.
        private static Sprite Scenery(string name, bool rolls = false)
        {
            TripScenery[name] = Time.unscaledTime;
            var sprite = PackedArt("Trips/" + name);
            if (sprite != null && rolls)
                sprite.texture.wrapModeU = TextureWrapMode.Repeat;
            return sprite;
        }

        private static void LetPicturesGo()
        {
            const float kept = 4;
            List<string> gone = null;
            foreach (var picture in TripScenery)
                if (Time.unscaledTime - picture.Value > kept)
                    (gone ??= new List<string>()).Add(picture.Key);
            if (gone == null)
                return;
            foreach (var name in gone)
            {
                TripScenery.Remove(name);
                PackedPictures.Release("Trips/" + name);
            }
        }

        // A shadow on the ground, placed from the middle of its parent's lower edge.
        private static Image Shadow(string objectName, Transform parent, float alpha)
        {
            var image = Surface(Box(objectName, parent, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, Vector2.zero), WithAlpha(Ink, alpha));
            SoftShapes.Disc(image);
            image.preserveAspect = false;
            return image;
        }

        // The hills and the road slide past a pet that goes along on the spot: to the right on its way there, to the left on
        // its way home.
        private sealed class RoadScene
        {
            // The pictures, in mockup pixels: how long they are before they start again, how high, and how far their top edge is
            // over the pet's feet.
            private const float Round = 780;
            private const float FarHeight = 340, FarTop = 388, NearHeight = 400, NearTop = 318;
            // How long one round of each takes to go by, in seconds.
            private const float FarTime = 26, NearTime = 6;
            private const float HopTime = 0.62f;
            // A pet is small in the wide world, about as high as a beach umbrella's pole: how much of its size in its own room one that
            // walks has here, and one that hops or rolls, whose picture is smaller already.
            private const float Walks = 0.52f, Hops = 0.7f;

            private readonly RectTransform root;
            // A mockup pixel of the full-size scene, in canvas units.
            private float unit;
            private readonly float corner;
            private readonly (Image Image, PictureShape Shape) far;
            private readonly (Image Image, PictureShape Shape) near;
            private readonly Image shadow;
            private readonly Image pet;
            private TripToy road = TripToy.Ball;
            private bool hillsOnly;
            private bool moving;
            private TripPictures.Walker walker;
            private float gone;
            // How long the pet has been in sight; it comes in from the side.
            private float shown = -1;

            // The road goes over the whole of root, whose corners are `corner` round; at a scale of 1 it is as large as on the
            // screen of a trip.
            public RoadScene(string objectName, RectTransform root, float scale, float corner = 0)
            {
                this.root = root;
                this.corner = corner;
                Scale = scale;
                far = Band(objectName + " Hills");
                near = Band(objectName + " Road");
                shadow = Shadow(objectName + " Shadow", root, 0.2f);
                pet = Surface(Box(objectName + " Pet", root, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, Vector2.zero), Color.white);
            }

            private (Image, PictureShape) Band(string objectName)
            {
                var image = Surface(Box(objectName, root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero), Color.white);
                return (image, image.gameObject.AddComponent<PictureShape>());
            }

            // How far over the scene's lower edge the pet walks, in canvas units.
            public float Foot { get; set; }

            // 1 for a road as large as on a phone's screen.
            public float Scale { set => unit = Px(value); }

            // How much larger than that the pet is drawn, where the road is only a small picture.
            public float Closer { get; set; } = 1;

            // A pet on its way along a road.
            public void Show(TripToy along, TripPictures.Walker who, bool homeward)
            {
                if (who != walker)
                    shown = -1;
                (walker, moving, hillsOnly) = (who, true, false);
                root.localScale = new Vector3(homeward ? -1 : 1, 1, 1);
                Lead(along);
            }

            // The road alone, standing still; or no road yet, only hills.
            public void Rest(TripToy along, bool hills = false)
            {
                (walker, moving, hillsOnly) = (null, false, hills);
                root.localScale = Vector3.one;
                Lead(along);
            }

            private void Lead(TripToy along)
            {
                if (road != along)
                    far.Image.sprite = near.Image.sprite = null;
                road = along;
                Tick(0);
            }

            // The pet runs in from the side again.
            public void RunIn() => shown = -1;

            // Every frame it shows.
            public void Tick(float delta)
            {
                var size = root.rect.size;
                if (size.x <= 0 || size.y <= 0)
                    return;
                if (moving)
                    gone += delta;
                Slide(far, "Far", FarHeight, FarTop, gone / FarTime, size);
                near.Image.gameObject.SetActive(!hillsOnly);
                if (!hillsOnly)
                    Slide(near, "Near", NearHeight, NearTop, gone / NearTime, size);
                Walk(delta, size);
            }

            private void Slide((Image Image, PictureShape Shape) band, string name, float height, float top, float rounds, Vector2 size)
            {
                band.Image.sprite = Scenery(name + road, true);
                band.Image.enabled = band.Image.sprite != null;
                // The middle of a phone's screen is a quarter of the way along when the pet sets out.
                var part = new Vector2(size.x / (Round * unit), size.y / (height * unit));
                band.Shape.Slide(corner, new Rect(new Vector2(0.25f + Mathf.Repeat(rounds, 1) - part.x / 2, (height - top - Foot / unit) / height), part));
            }

            private void Walk(float delta, Vector2 size)
            {
                var steps = walker?.Look();
                pet.enabled = shadow.enabled = steps != null;
                if (steps == null)
                {
                    shown = -1;
                    return;
                }

                // A pixel of the pet, in canvas units.
                var dot = unit * Closer * (walker.Way == RoadPet.Going.Walks ? Walks : Hops);
                shown = shown < 0 ? 0 : shown + delta;
                var late = 1 - Mathf.Clamp01(shown / 0.9f);
                var x = -late * late * late * (size.x / 2 + 150 * unit);
                float up = 0, turn = 0, wide = 150;
                switch (walker.Way)
                {
                    case RoadPet.Going.Hops:
                        var hop = Mathf.Repeat(gone / HopTime, 1);
                        up = 4 * hop * (1 - hop) * 15;
                        turn = Mathf.Lerp(5, -5, hop);
                        wide = 100 - up;
                        break;
                    case RoadPet.Going.Rolls:
                        up = Mathf.Abs(Mathf.Sin(gone * 7)) * 1.5f;
                        turn = Mathf.Sin(gone * 5) * 1.2f;
                        wide = 120;
                        break;
                }

                var step = steps[Mathf.FloorToInt(gone / walker.Round * steps.Count) % steps.Count];
                pet.sprite = step;
                var rect = pet.rectTransform;
                rect.pivot = new Vector2(step.pivot.x / step.rect.width, step.pivot.y / step.rect.height);
                rect.sizeDelta = step.rect.size * (dot / step.pixelsPerUnit);
                rect.anchoredPosition = new Vector2(x, Foot + up * dot);
                rect.localRotation = Quaternion.Euler(0, 0, turn);
                shadow.rectTransform.sizeDelta = new Vector2(wide, 15) * dot;
                shadow.rectTransform.anchoredPosition = new Vector2(x, Foot + 2 * dot);
            }
        }

        // How long something still takes: a clock and the time on a butter chip, placed from its parent's right edge.
        private sealed class TimeChip
        {
            private readonly RectTransform root;
            private readonly Text label;
            private readonly float height;

            public bool Shown => root.gameObject.activeSelf;

            public TimeChip(string objectName, Transform parent, float height, int size)
            {
                this.height = height;
                root = Box(objectName, parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                var ground = Surface(root, Butter);
                SoftShapes.Pill(ground);
                Edge(ground, 3);
                ArtAt(objectName + " Art", root, "Clock", new Vector2(0, 0.5f), new Vector2(height * 0.56f, 1), height * 0.63f);
                label = Label(objectName + " Label", root, "", size, Ink, TextAnchor.MiddleLeft, new Vector2(height * 0.97f, 0), Vector2.one,
                    Vector2.zero, FontStyle.Bold);
                SetRole(label, TextRole.Heading);
                label.horizontalOverflow = HorizontalWrapMode.Overflow;
            }

            // In the middle of its parent's height, or of a row at its top (`row` units high). Returns how much of the parent's
            // right end it takes, nothing without words.
            public float Show(string words, float right, float row = 0)
            {
                root.gameObject.SetActive(words != null);
                if (words == null)
                    return 0;
                label.text = words;
                var width = height * 0.97f + TextWidth(label) + height * 0.37f;
                Place(root, new Vector2(1, row > 0 ? 1 : 0.5f), new Vector2(-right, row > 0 ? -(row - height) / 2 : 0), new Vector2(width, height));
                return right + width + 14;
            }
        }

        // What a pet says: a white bubble, its tail towards the one who speaks.
        private sealed class SpeechBubble
        {
            public const float Side = 26;

            private readonly RectTransform tail;
            private readonly RectTransform join;

            public RectTransform Root { get; }
            public Text Words { get; }

            // The tail points left, right or down, `along` units from the top or from the left.
            public SpeechBubble(string objectName, Transform parent, Vector2 outward, float along)
            {
                Root = Box(objectName, parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                var edge = outward.y < 0 ? Vector2.zero : new Vector2(outward.x < 0 ? 0 : 1, 1);
                var from = outward.y < 0 ? new Vector2(along, 0) : new Vector2(0, -along);
                // The tail is a square on its corner behind the bubble; a patch of paper opens the outline where they meet.
                tail = Box("Tail", Root, edge, edge, from - outward * 2 - Vector2.one * 17, from - outward * 2 + Vector2.one * 17);
                tail.localRotation = Quaternion.Euler(0, 0, 45);
                var corner = Surface(tail, Color.white);
                SoftShapes.Radius(corner, 6);
                Edge(corner, 3);
                var body = Surface(Box("Bubble", Root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero), Color.white);
                SoftShapes.Radius(body, Px(18));
                Edge(body, 3);
                var gap = outward.y < 0 ? new Vector2(13, 4) : new Vector2(4, 13);
                join = Box("Tail Join", Root, edge, edge, from - outward * 2.8f - gap, from - outward * 2.8f + gap);
                Surface(join, Color.white);
                Words = Label("Words", body.transform, "", 30, Ink, TextAnchor.MiddleLeft, new Vector2(Side, 8), Vector2.one, new Vector2(-Side, -8),
                    FontStyle.Bold);
                SetRole(Words, TextRole.Strong);
            }

            // Moves a tail that points down to `along` units from the left.
            public void TailTo(float along)
            {
                tail.anchoredPosition = new Vector2(along, tail.anchoredPosition.y);
                join.anchoredPosition = new Vector2(along, join.anchoredPosition.y);
            }

            // Puts the words in and returns how tall the bubble has to be for them at this width.
            public float Say(string words, float width, float least)
            {
                Words.text = words;
                return Mathf.Max(least, Measure(Words, width - 2 * Side).y + 30);
            }
        }

        // The top of a trip's screens: the way Home, who is out and until when, and the map to look at meanwhile.
        private sealed class TripBar
        {
            private readonly Text name;
            private readonly Text line;
            private readonly Image bag;

            public Button Home { get; }

            public TripBar(string prefix, Transform root, Action home, Action map)
            {
                var top = Box(prefix + " Bar", root, new Vector2(0.5f, 1), new Vector2(0.5f, 1),
                    new Vector2(-StackWidth / 2, -HeaderTop - HeaderRow), new Vector2(StackWidth / 2, -HeaderTop));
                Home = ArtButton(prefix + " home", top, "House", home, Paper);
                PlaceInHeader((RectTransform)Home.transform, 0, 0, HeaderRow, HeaderRow, false);
                var album = ArtButton(prefix + " map", top, "Map", map, Paper);
                PlaceInHeader((RectTransform)album.transform, 0, 0, HeaderRow, HeaderRow, true);
                var room = HeaderRow + HeaderGap;
                var plate = Card(Box(prefix + " Plate", top, Vector2.zero, Vector2.one, new Vector2(room, 0), new Vector2(-room, 0)), Paper,
                    Px(18), 0).transform;
                name = Label(prefix + " Name", plate, "", 38, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                FitText(name, 22, 38);
                Stretch(name.rectTransform, 24, 92, 6, 54);
                line = Label(prefix + " Line", plate, "", 25, Secondary, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                FitText(line, 20, 25);
                Stretch(line.rectTransform, 24, 92, 49, 82);
                bag = ArtAt(prefix + " Backpack", plate, "Trips/Backpack", new Vector2(1, 0.5f), new Vector2(-50, 0), 64);
            }

            public void Show(string who, string where, bool golden)
            {
                name.text = who;
                line.text = where;
                SetArt(bag, golden ? "Trips/BackpackGold" : "Trips/Backpack");
            }
        }

        // The ground of a full screen that is a picture above and a sheet below, which holds what there is to do.
        private static (RectTransform Root, RectTransform Scene, RectTransform Sheet) PictureScreen(string objectName, Transform layer)
        {
            var root = Box(objectName, layer, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var scene = Box("Scene", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            // It takes every tap, so nothing behind the screen does.
            Surface(Box("Scene Ground", scene, Vector2.zero, Vector2.one, new Vector2(-800, -800), new Vector2(800, 800)), Sky).raycastTarget = true;
            var sheet = Box("Sheet", root, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-360, 0), new Vector2(360, 0));
            Sheet(sheet);
            var content = Box("Content", sheet, Vector2.zero, Vector2.one, new Vector2(SheetPad, SheetBottomPad), new Vector2(-SheetPad, -SheetTopPad));
            root.gameObject.SetActive(false);
            return (root, scene, content);
        }

        // On the way: the road, how far there and back again the pet is, what it says and what is in its bag. A bag packed for
        // the morning stands on the road beside its pet until then.
        private sealed class TripWay
        {
            private const float TitleRow = 82;
            private const float RoadTop = TitleRow + 32;
            private const float Disc = 100;
            private const float TalkTop = RoadTop + Disc + 38;
            private const float Face = 90;
            private const float Well = 107;
            // The pet walks this far over the sheet's edge, and is this tall, in mockup pixels.
            // (the pet that waits, and its bag, are as small in the wide world as on the road)
            private const float FootOver = 54, PetHeight = 100, BagSize = 0.62f;

            private readonly NurseryPreview game;
            private readonly RectTransform root;
            private readonly RectTransform scene;
            private readonly RectTransform sheet;
            private readonly RoadScene road;
            private readonly TripBar bar;
            private readonly Text title;
            private readonly TimeChip time;
            private readonly Image spot;
            private readonly GameObject unknown;
            private readonly RectTransform traveller;
            private readonly FaceDisc travellerFace;
            private readonly FaceDisc face;
            private readonly SpeechBubble bubble;
            private readonly RectTransform bagRow;
            private readonly Image[] wells = new Image[3];
            private readonly Image[] wellArt = new Image[3];
            private readonly RectTransform note;
            private readonly Text noteText;
            private readonly Button unpack;
            private readonly Image waiting;
            private readonly TripBagPicture bag;
            private PetPicture who;
            private float tall;
            private float laidOut = -1;

            public GameObject Root => root.gameObject;
            public Button Home => bar.Home;
            public Text Feedback { get; }

            public TripWay(NurseryPreview game, Transform layer)
            {
                this.game = game;
                (root, scene, sheet) = PictureScreen("Trip Way", layer);
                var wide = Box("Road", scene, Vector2.zero, Vector2.one, new Vector2(-800, 0), new Vector2(800, 200));
                road = new RoadScene("Trip", wide, 1);
                waiting = Surface(Box("Trip Waiting Pet", scene, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, Vector2.zero), Color.white);
                bag = new TripBagPicture("Trip Waiting Bag", scene, new Vector2(0.5f, 0), Px(112));
                bar = new TripBar("Trip", root, game.ShowHome, () => game.ShowTripAlbum(0));

                title = Label("Trip Title", sheet, "", 48, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                FitText(title, 32, 48);
                time = new TimeChip("Trip Time", sheet, 70, 29);

                // There and back again, on one line.
                var line = Box("Trip Road Line", sheet, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(line, 0, 1, RoadTop, RoadTop + Disc);
                var band = Surface(Box("Road Line", line, Vector2.zero, Vector2.one, new Vector2(Disc - 8, 0), new Vector2(8 - Disc, 0)), Hex(0xFBE5BC));
                var half = (SheetInside - 2 * Disc + 16) / 2;
                band.gameObject.AddComponent<RoadShape>().Set(new[] { new Vector2(-half, 0), new Vector2(half, 0) }, 26, 5.5f, Ink, Hex(0xD9A75F));
                RoundSpot("Road Home", line, 0, Paper);
                ArtAt("Road Home Art", line, "House", new Vector2(0, 0.5f), new Vector2(Disc / 2, 1), 66);
                var there = RoundSpot("Road Place", line, 1, Paper);
                spot = Surface(Box("Road Place Picture", there.transform, Vector2.zero, Vector2.one, new Vector2(5, 5), new Vector2(-5, -5)), Color.white);
                spot.gameObject.AddComponent<PictureShape>().Set(Disc, new Vector2(0.5f, 0.5f));
                unknown = ArtAt("Road Place Unknown", there.transform, "Trips/QuestionSpot", new Vector2(0.5f, 0.5f), Vector2.zero, 64).gameObject;
                traveller = Box("Traveller", line, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, Vector2.zero);
                var ring = Surface(Box("Traveller Ring", traveller, Vector2.zero, Vector2.zero, Vector2.one * -48, Vector2.one * 48), Honey);
                SoftShapes.Disc(ring);
                travellerFace = new FaceDisc("Traveller", traveller, Vector2.zero, Vector2.zero, 85, Paper);

                face = new FaceDisc("Trip Pet", sheet, Vector2.up, new Vector2(Face / 2, -TalkTop - Face / 2), Face, Cream);
                bubble = new SpeechBubble("Trip Says", sheet, Vector2.left, Face / 2);

                bagRow = Box("Trip Bag", sheet, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                Label("Trip Bag Label", bagRow, "In the bag", 32, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                for (var i = 0; i < wells.Length; i++)
                {
                    wells[i] = Surface(Box("In the bag " + i, bagRow, Vector2.one, Vector2.one, Vector2.zero, Vector2.zero), Cream);
                    SoftShapes.Radius(wells[i], Px(17));
                    wellArt[i] = ArtAt("In the bag Art " + i, wells[i].transform, "Trips/Apple", new Vector2(0.5f, 0.5f), Vector2.zero, 78);
                }

                note = Box("Trip Note", sheet, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                SoftShapes.Radius(Surface(note, FernSoft), Px(16));
                noteText = Label("Trip Note Text", note, "", 27, Ink, TextAnchor.MiddleLeft, new Vector2(26, 0), Vector2.one, new Vector2(-26, 0));
                FitText(noteText, 22, 27);
                unpack = ActionButton("Unpack the bag", sheet, 0, 1, 0, 0, game.UnpackTheBag, Paper, Ink);
                unpack.GetComponentInChildren<Text>().fontSize = 33;
                Feedback = noteText;
                SettleText(root);
            }

            private static Image RoundSpot(string objectName, RectTransform line, float side, Color colour)
            {
                var disc = Surface(Box(objectName, line, new Vector2(side, 0.5f), new Vector2(side, 0.5f), Vector2.zero, Vector2.zero), colour);
                Place(disc.rectTransform, new Vector2(side, 0.5f), Vector2.zero, new Vector2(Disc, Disc));
                SoftShapes.Disc(disc);
                Edge(disc, 3);
                return disc;
            }

            // The pet of the trip, once it changes; then Refresh.
            public void Show(Traveller pet, bool runIn)
            {
                travellerFace.ShowPet(pet.Picture);
                face.ShowPet(pet.Picture);
                if (runIn)
                    road.RunIn();
                Refresh(pet);
            }

            // What time changes, and what the bag holds.
            public void Refresh(Traveller pet)
            {
                var trip = game.household.Trip;
                var now = game.household.Now;
                if (trip == null)
                    return;
                var stop = trip.Stop;
                var share = (float)trip.Share(now);
                var homeward = trip.Picked.HasValue || share > 0.5f;
                bar.Show(pet.Name, game.TripLine(trip), game.household.Trips.HasGoldenBackpack(trip.Slot));
                title.text = !trip.Left ? "All packed!" : homeward ? "Coming home" : "On the way";
                var taken = time.Show(trip.Left ? game.TimeLeft(trip) + " left" : ClockTime(game.household.TripClock(trip.Leaves)), 0, TitleRow);
                PlaceFromTop(title.rectTransform, 0, 1, 0, TitleRow, 0, taken);

                // The place shows itself once the pet has been there, on this trip or an earlier one.
                var known = homeward || game.household.Trips.Knows(stop.Place);
                spot.sprite = PackedArt("Trips/" + (known ? "Spot" : "Mist") + stop.Place);
                spot.enabled = spot.sprite != null;
                unknown.SetActive(!known);
                var along = trip.Left ? homeward ? 2 - 2 * share : 2 * share : 0;
                traveller.anchoredPosition = new Vector2(Mathf.Lerp(Disc + 26, SheetInside - Disc - 26, along), 0);

                var words = game.TripSays(trip, pet.Species);
                const float talkLeft = Face + 32;
                var talk = bubble.Say(words, SheetInside - talkLeft, Face);
                PlaceFromTop(bubble.Root, 0, 1, TalkTop, TalkTop + talk, talkLeft, 0);

                var y = TalkTop + talk + 28;
                PlaceFromTop(bagRow, 0, 1, y, y + Well);
                var things = new[] { SnackArt(trip.Snack), ToyArt(trip.Toy), trip.Gift == PetGift.None ? null : "Trips/" + trip.Gift };
                var right = 0f;
                for (var i = wells.Length - 1; i >= 0; i--)
                {
                    wells[i].gameObject.SetActive(things[i] != null);
                    if (things[i] == null)
                        continue;
                    SetArt(wellArt[i], things[i]);
                    Place(wells[i].rectTransform, Vector2.one, new Vector2(-right, 0), new Vector2(Well, Well));
                    right += Well + 18;
                }

                y += Well + 26;
                note.gameObject.SetActive(trip.Left);
                unpack.gameObject.SetActive(!trip.Left);
                if (trip.Left)
                {
                    noteText.text = $"This is {pet.Name}’s {(pet.Species == Species.Dog ? "walk and playtime" : "playtime")} for today.";
                    PlaceFromTop(note, 0, 1, y, y + 68);
                    y += 68;
                }
                else
                {
                    PlaceFromTop((RectTransform)unpack.transform, 0, 1, y, y + 92, 3, 3);
                    y += 98;
                }

                SetSheetHeight(sheet, y);
                tall = y + SheetChrome;
                if (trip.Left)
                    road.Show(trip.Toy, pet.Walker, homeward);
                else
                    road.Rest(trip.Toy);
                waiting.gameObject.SetActive(!trip.Left);
                bag.Root.gameObject.SetActive(!trip.Left);
                if (!trip.Left)
                    bag.Show(ToyArt(trip.Toy), SnackArt(trip.Snack), things[2], false);
                who = pet.Picture;
                laidOut = -1;
                Tick(0);
            }

            public void Tick(float delta)
            {
                if (!Root.activeSelf || tall <= 0)
                    return;
                Layout();
                road.Tick(delta);
            }

            // The pet and its road take the room between the sheet and the bar at the top; in a short window all of it is smaller.
            private void Layout()
            {
                var height = scene.rect.height;
                if (Mathf.Approximately(height, laidOut) || height <= 0)
                    return;
                laidOut = height;
                var scale = Mathf.Clamp((height - tall - HeaderTop - HeaderRow - 12) / Px(FootOver + PetHeight), 0.5f, 1);
                road.Scale = scale;
                road.Foot = tall + Px(FootOver * scale);
                if (!waiting.gameObject.activeSelf)
                    return;
                who.Stand(waiting, new Vector2(-Px(40 * scale), road.Foot - Px(6 * scale)), Px(108 * scale), Px(PetHeight * scale));
                bag.Root.localScale = Vector3.one * (scale * BagSize);
                bag.Root.anchoredPosition = new Vector2(Px(16 * scale), road.Foot - Px(8 * scale));
            }
        }

        // A pet away from its own room, on the middle of its body's foot: a fish is in the bowl it travels in.
        private sealed class PetAway
        {
            // Where in the bowl's picture the fish swims, as shares of it.
            private static readonly Rect InBowl = new Rect(28 / 176f, 50 / 176f, 112 / 176f, 88 / 176f);

            private readonly Image bowlBack;
            private readonly Image picture;
            private readonly Image bowlFront;

            public RectTransform Body { get; }
            public PetPicture Look { get; private set; }
            public bool Swims { get; private set; }
            // Of the pet itself, or of its bowl.
            public Vector2 Size { get; private set; }

            public PetAway(string objectName, Transform parent)
            {
                Body = Box(objectName, parent, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, Vector2.zero);
                Body.pivot = new Vector2(0.5f, 0);
                bowlBack = Layer("Bowl Back", PackedArt("Trips/BowlBack"));
                picture = Layer("Picture", null);
                bowlFront = Layer("Bowl Front", PackedArt("Trips/BowlFront"));
            }

            private Image Layer(string objectName, Sprite sprite)
            {
                var image = Surface(Box(objectName, Body, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, Vector2.zero), Color.white);
                image.rectTransform.pivot = new Vector2(0.5f, 0);
                image.sprite = sprite;
                return image;
            }

            public void Show(PetPicture look, Species species)
            {
                (Look, Swims) = (look, species == Species.Fish);
                picture.enabled = look.Sprite != null;
                bowlBack.enabled = bowlFront.enabled = Swims;
            }

            // As large as fits.
            public void Fit(float width, float height)
            {
                if (Swims)
                {
                    Size = Vector2.one * Mathf.Min(width, height);
                    bowlBack.rectTransform.sizeDelta = bowlFront.rectTransform.sizeDelta = Size;
                    var fish = Look.Fit(InBowl.width * Size.x, InBowl.height * Size.y);
                    Look.Stand(picture, new Vector2((InBowl.center.x - 0.5f) * Size.x, InBowl.center.y * Size.y - fish.y / 2), fish.x, fish.y);
                }
                else
                {
                    Size = Look.Fit(width, height);
                    Look.Stand(picture, Vector2.zero, Size.x, Size.y);
                }

                Body.sizeDelta = Size;
            }

            // Which way it looks, and how high it stands as it breathes and hops; a bowl never turns.
            public void Pose(bool toTheRight, float tall)
            {
                var way = Look.LooksRight == toTheRight ? 1 : -1;
                Body.localScale = new Vector3((Swims ? 1 : way) * (2 - tall), tall, 1);
                picture.rectTransform.localScale = new Vector3(Swims ? way : 1, 1, 1);
            }
        }

        // Halfway: the pet is there, and asks what to do first. The answer is the postcard it brings home.
        private sealed class TripAsk
        {
            private const float ButtonHeight = 306;
            // The picture of a place (677 x 474 mockup pixels) under the sheet's round corners, and the pet on it.
            private const float PictureWidth = 677 * PxUnits, PictureHeight = 474 * PxUnits;
            private const float UnderSheet = 18 * PxUnits;

            private readonly NurseryPreview game;
            private readonly RectTransform root;
            private readonly RectTransform scene;
            private readonly RectTransform sheet;
            private readonly Image ground;
            private readonly Image picture;
            private readonly Image shadow;
            private readonly PetAway pet;
            private readonly TripBar bar;
            private readonly Text title;
            private readonly Text question;
            private readonly Text hurry;
            private readonly Button[] choices = new Button[2];
            private readonly Image[] art = new Image[2];
            private TripPictures.Page page;
            private TripStop stop;
            private float opened;
            private float laidOut = -1;
            private float tall;

            public GameObject Root => root.gameObject;
            public Button First => choices[0];
            public Text Feedback => hurry;

            public TripAsk(NurseryPreview game, Transform layer)
            {
                this.game = game;
                (root, scene, sheet) = PictureScreen("Trip Ask", layer);
                ground = Surface(Box("Trip Place Ground", scene, Vector2.zero, new Vector2(1, 0), new Vector2(-800, -800), new Vector2(800, 0)), Color.white);
                picture = Surface(Box("Trip Place", scene, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, Vector2.zero), Color.white);
                picture.rectTransform.pivot = new Vector2(0.5f, 0);
                shadow = Shadow("Trip Ask Shadow", scene, 0.16f);
                pet = new PetAway("Trip Ask Pet", scene);
                bar = new TripBar("Trip Ask", root, game.ShowHome, () => game.ShowTripAlbum(0));

                title = Label("Trip Place Title", sheet, "", 55, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                FitText(title, 32, 55);
                PlaceFromTop(title.rectTransform, 0, 1, 4, 74);
                question = Label("Trip Question", sheet, "", 31, Secondary, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero);
                FitText(question, 24, 31);
                PlaceFromTop(question.rectTransform, 0, 1, 76, 122);
                for (var i = 0; i < choices.Length; i++)
                {
                    var card = i == 0 ? TripCard.First : TripCard.Second;
                    var button = choices[i] = ActionButton("Trip choice " + (i + 1), sheet, 0, 1, 0, 0, () => game.AnswerTrip(card), i == 0 ? Butter : Sky, Ink);
                    SoftShapes.Radius(button.image, Px(24));
                    PlaceFromTop((RectTransform)button.transform, i * 0.5f, 0.5f + i * 0.5f, 146, 146 + ButtonHeight, i == 0 ? 3 : 13, i == 0 ? 13 : 3);
                    art[i] = ArtAt("Trip choice Art " + (i + 1), button.transform, "Trips/Spade", new Vector2(0.5f, 1), new Vector2(0, -124), 178);
                    var label = button.GetComponentInChildren<Text>();
                    FitText(label, 28, 41);
                    PlaceFromTop(label.rectTransform, 0, 1, ButtonHeight - 88, ButtonHeight - 18, 12, 12);
                }

                hurry = Label("Trip No Hurry", sheet, "", 27, Secondary, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero);
                FitText(hurry, 22, 27);
                PlaceFromTop(hurry.rectTransform, 0, 1, 146 + ButtonHeight + 36, 146 + ButtonHeight + 80);
                tall = 146 + ButtonHeight + 88;
                SetSheetHeight(sheet, tall);
                SettleText(root);
            }

            public void Show(Traveller view)
            {
                var trip = game.household.Trip;
                stop = trip.Stop;
                pet.Show(view.Picture, view.Species);
                page = game.TripArtist.Place(stop.Place, false);
                ground.color = Ground(stop.Place);
                opened = Time.unscaledTime;
                laidOut = -1;
                title.text = stop.Name + "!";
                question.text = $"What should {view.Name} do first?";
                hurry.text = $"No hurry. If you’re busy, {view.Name} will pick one.";
                for (var i = 0; i < choices.Length; i++)
                {
                    SetArt(art[i], FunArt(stop.Place, i));
                    choices[i].GetComponentInChildren<Text>().text = stop.Fun[i].Name;
                }

                Refresh(view);
                Tick(0);
            }

            public void Refresh(Traveller view) =>
                bar.Show(view.Name, game.TripLine(game.household.Trip), game.household.Trips.HasGoldenBackpack(game.household.Trip.Slot));

            public void Tick(float delta)
            {
                if (!Root.activeSelf || stop == null)
                    return;
                // The place comes out of the mist while its picture is being painted.
                var sprite = page.Look();
                picture.sprite = sprite != null ? sprite : PackedArt("Trips/Mist" + stop.Place);
                picture.enabled = picture.sprite != null;
                Layout();
                var age = Time.unscaledTime - opened;
                var k = Mathf.Clamp01(age / 0.36f) - 1;
                pet.Body.localScale = Vector3.one * (1 + 2.7f * k * k * k + 1.7f * k * k);
            }

            private void Layout()
            {
                var size = scene.rect.size;
                if (Mathf.Approximately(size.x * 7 + size.y, laidOut) || size.y <= 0)
                    return;
                laidOut = size.x * 7 + size.y;
                var over = tall + SheetChrome;
                var room = size.y - over + UnderSheet;
                // As large as covers the screen over the sheet, with the part of the place that a phone shows in the middle.
                var scale = Mathf.Max(room / PictureHeight, (size.x + 40) / PictureWidth);
                picture.rectTransform.sizeDelta = new Vector2(PictureWidth, PictureHeight) * scale;
                var spare = Mathf.Max(0, (PictureWidth * scale - size.x) / 2 - 10);
                picture.rectTransform.anchoredPosition = new Vector2(Mathf.Clamp((338.5f - 195 + PictureLeft(stop.Place)) * PxUnits * scale, -spare, spare),
                    over - UnderSheet);
                // Beside the sheet, in a wide window, the ground goes on below the picture.
                ground.rectTransform.offsetMax = new Vector2(800, over - UnderSheet + 4);
                var foot = over + Px(26);
                // (as small among the trees and the houses as on the road)
                shadow.rectTransform.sizeDelta = new Vector2(Px(82), Px(10));
                shadow.rectTransform.anchoredPosition = new Vector2(0, foot + Px(1));
                pet.Fit(Px(112), Mathf.Min(Px(112), size.y - over - HeaderTop - HeaderRow - Px(30)));
                pet.Body.anchoredPosition = new Vector2(0, foot);
            }

            // What the picture of a place is made of at its foot.
            private static Color Ground(TripPlace place)
            {
                switch (place)
                {
                    case TripPlace.Park: return Hex(0x8FD07C);
                    case TripPlace.Farm: return Hex(0xA3D478);
                    case TripPlace.Mountain: return Hex(0xD3E4F6);
                    case TripPlace.Pond: return Hex(0xA8DC94);
                    case TripPlace.Seaside:
                    case TripPlace.Island: return Hex(0xF6CF8A);
                    case TripPlace.Wood: return Hex(0x3E8759);
                    case TripPlace.Castle: return Hex(0x84C277);
                    default: return Hex(0x4C3C87);
                }
            }

            // How far to the left of a phone's screen the picture starts, so that what the place is known for is in view.
            private static float PictureLeft(TripPlace place)
            {
                switch (place)
                {
                    case TripPlace.Park:
                    case TripPlace.Mountain:
                    case TripPlace.Island: return -47;
                    case TripPlace.Farm: return -160;
                    case TripPlace.Seaside: return -58;
                    case TripPlace.Wood: return -32;
                    default: return -143;
                }
            }
        }
    }
}
