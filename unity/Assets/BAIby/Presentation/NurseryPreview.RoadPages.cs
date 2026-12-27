using System;
using System.Collections.Generic;
using BAIby.Simulation;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // The dream home's two full screens (docs/ui-and-progression-plan.md, long-term goals): the road to it, and the moment a
    // room of it opens.
    public sealed partial class NurseryPreview
    {
        // Hills under a sky, and a road that winds up through the six rooms. Whoever walks it stands as far along as their
        // goals have brought them. A sheet says what the next room needs, or the room last tapped.
        private sealed class GoalRoad
        {
            private const float HeadBottom = 24 + StarChip.Size + 56;
            private const float SheetHeight = 292;
            private const float Node = 128;
            private const float Walker = 104;
            private const float RoadWidth = 58;
            // How tall the map is on a phone; on a shorter screen its stops shrink.
            private const float FullMap = 980;

            private sealed class Stop
            {
                public RectTransform Root;
                public Image Disc;
                public Image Art;
                public Image Lock;
                public Image Tick;
                public RectTransform Tag;
                public Image TagGround;
                public Text Name;
            }

            private readonly RectTransform root;
            private readonly RectTransform map;
            private readonly RoadShape road;
            private readonly RectTransform halo;
            private readonly Stop[] stops = new Stop[DreamHome.Count];
            private readonly FaceDisc walker;
            private readonly Image walkerPaw;
            private readonly Text title;
            private readonly Text count;
            private readonly Image fill;
            private readonly Text tip;
            private readonly List<Vector2> through = new List<Vector2>();
            private int target = -1;
            private float share;
            private float laidOut = -1;

            public bool Shown => root.gameObject.activeSelf;

            // The picture of the pet walking it, while it shows.
            public Sprite WalkerFace { get; private set; }

            public GoalRoad(RectTransform safeArea, Action close, Action<HomeArea> tapArea, Action goals)
            {
                root = Box("Dream Home Road", safeArea, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                Surface(Box("Sky", root, Vector2.zero, Vector2.one, new Vector2(-800, -800), new Vector2(800, 800)), Hex(0xCDE9FF))
                    .raycastTarget = true;
                ArtAt("Cloud", root, "Cloud", new Vector2(0.5f, 1), new Vector2(-250, -248), 190);
                ArtAt("Cloud", root, "Cloud", new Vector2(0.5f, 0.765f), new Vector2(310, 0), 170);
                Hill(0.745f, 0.2f, Hex(0xD9F4DF));
                Hill(0.6f, 0.86f, Hex(0xCBEED4));
                Hill(0.46f, 0.12f, Hex(0xBDE8C9));
                Hill(0.31f, 0.88f, Hex(0xAFE1BD));
                foreach (var (x, y, size) in new[]
                         {
                             (-296, 0.66f, 40), (266, 0.55f, 46), (-40, 0.605f, 34), (-306, 0.4f, 50), (306, 0.39f, 38), (52, 0.45f, 36),
                             (-236, 0.31f, 40), (276, 0.275f, 50)
                         })
                    ArtAt("Daisy", root, "Daisy", new Vector2(0.5f, y), new Vector2(x, 0), size);

                var head = Box("Road Header", root, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-StackWidth / 2, -HeadBottom),
                    new Vector2(StackWidth / 2, 0));
                var name = Label("Road Heading", head, "Dream home", 55, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero,
                    FontStyle.Bold);
                FitText(name, 32, 55);
                PlaceFromTop(name.rectTransform, 0, 1, PageHead.Top, PageHead.Top + StarChip.Size, 0, StarChip.Size + 20);
                var shut = IconButton("Close road", head, "Close", close, Paper);
                Place((RectTransform)shut.transform, Vector2.one, new Vector2(0, -PageHead.Top), new Vector2(StarChip.Size, StarChip.Size));
                var rule = Label("Road Rule", head, "Every goal you meet is a step along the road.", 28, Ink, TextAnchor.MiddleLeft,
                    Vector2.zero, Vector2.one, Vector2.zero);
                FitText(rule, 22, 28);
                PlaceFromTop(rule.rectTransform, 0, 1, PageHead.Top + StarChip.Size + 4, HeadBottom - 4, 2);

                map = Box("Path", root, new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(-360, SheetHeight + SheetChrome),
                    new Vector2(360, -HeadBottom));
                var way = Surface(Box("Road", map, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero), Hex(0xFFF3D6));
                road = way.gameObject.AddComponent<RoadShape>();
                halo = Box("Next Glow", map, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                SoftShapes.Disc(Surface(halo, WithAlpha(Paper, 0.75f)));
                for (var i = 0; i < stops.Length; i++)
                    stops[i] = BuildStop(DreamHome.Areas[i], tapArea);

                walker = new FaceDisc("You", map, new Vector2(0.5f, 0.5f), Vector2.zero, Walker, Paper);
                walkerPaw = ArtAt("You Paw", walker.Ground.transform, "Paw", new Vector2(0.5f, 0.5f), Vector2.zero, 64);

                var sheet = Box("Road Sheet", root, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-360, 0),
                    new Vector2(360, SheetHeight + SheetChrome));
                Sheet(sheet);
                var content = Box("Content", sheet, Vector2.zero, Vector2.one, new Vector2(SheetPad, SheetBottomPad),
                    new Vector2(-SheetPad, -SheetTopPad));
                title = Label("Road Next", content, "", 42, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                FitText(title, 28, 42);
                PlaceFromTop(title.rectTransform, 0, 0.68f, 0, 54, 2);
                count = Label("Road Count", content, "", 28, Secondary, TextAnchor.MiddleRight, Vector2.zero, Vector2.one, Vector2.zero,
                    FontStyle.Bold);
                FitText(count, 22, 28);
                PlaceFromTop(count.rectTransform, 0.6f, 1, 0, 54, 0, 4);
                var track = Box("Road Track", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(track, 0, 1, 64, 92);
                fill = Bar("Road Fill", track, Fern);
                tip = Label("Tip", content, "", 28, Secondary, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero);
                FitText(tip, 22, 28);
                PlaceFromTop(tip.rectTransform, 0, 1, 100, 180, 4, 4);
                var today = ActionButton("Today's goals", content, 0, 1, 0, 0, goals, Mist, Ink);
                PlaceFromTop((RectTransform)today.transform, 0, 0.5f, SheetHeight - 96, SheetHeight - 4, 0, 11);
                var lets = ActionButton("Let's go!", content, 0, 1, 0, 0, close, Fern, Ink);
                PlaceFromTop((RectTransform)lets.transform, 0.5f, 1, SheetHeight - 96, SheetHeight - 4, 11);
                foreach (var button in new[] { today, lets })
                    FitText(button.GetComponentInChildren<Text>(), 24, 34);
                root.gameObject.SetActive(false);
            }

            // A hill across the whole screen: how high its top is, and where along the width.
            private void Hill(float top, float peak, Color colour) =>
                Surface(Box("Hill", root, Vector2.zero, new Vector2(1, top), new Vector2(0, -800), Vector2.zero), colour)
                    .gameObject.AddComponent<HillShape>().Set(peak, 210);

            private Stop BuildStop(HomeArea area, Action<HomeArea> tapArea)
            {
                var stop = new Stop
                {
                    Root = Box(DreamHome.Name(area), map, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero)
                };
                stop.Disc = Surface(stop.Root, Mist);
                stop.Disc.raycastTarget = true;
                SoftShapes.Disc(stop.Disc);
                Sticker(stop.Disc, 3, 4);
                stop.Art = Surface(Box("Art", stop.Root, new Vector2(0.17f, 0.2f), new Vector2(0.83f, 0.86f), Vector2.zero, Vector2.zero),
                    Color.white);
                stop.Art.sprite = AreaArt(area);
                stop.Art.preserveAspect = true;
                stop.Art.enabled = stop.Art.sprite != null;
                stop.Lock = ArtAt("Lock", stop.Root, "Lock", Vector2.one, new Vector2(-16, -16), 46);
                stop.Tick = ChosenMark("Tick", stop.Root, 44);
                Place(stop.Tick.rectTransform, Vector2.one, new Vector2(2, 2), new Vector2(44, 44));
                // Its name, across the foot of the disc.
                stop.Tag = Box("Sign", stop.Root, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, Vector2.zero);
                stop.TagGround = Surface(stop.Tag, Paper);
                SoftShapes.Pill(stop.TagGround);
                Edge(stop.TagGround, 2);
                stop.Name = Label("Name", stop.Tag, "", 26, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                SetRole(stop.Name, TextRole.Heading);
                stop.Name.horizontalOverflow = HorizontalWrapMode.Overflow;
                stop.Root.gameObject.AddComponent<PressBounce>();
                var button = stop.Root.gameObject.AddComponent<Button>();
                button.targetGraphic = stop.Disc;
                button.colors = Pressable();
                button.onClick.AddListener(Clicked);
                button.onClick.AddListener(() => tapArea(area));
                return stop;
            }

            // What the sheet says: a room, how far it is and how to get there.
            public void Tell(string heading, string goals, float full, string words)
            {
                title.text = heading;
                count.text = goals;
                SetBar(fill, full);
                tip.text = words;
            }

            // Whoever walks the road is a baby or a pet.
            public void Show(int built, (HomeArea Area, long Goals, long Need, float Share, bool Ready)? aim, Sprite baby, PetPicture pet)
            {
                target = aim.HasValue ? (int)aim.Value.Area : -1;
                share = aim.HasValue ? aim.Value.Share : 1;
                for (var i = 0; i < stops.Length; i++)
                {
                    var area = DreamHome.Areas[i];
                    var stop = stops[i];
                    var done = DreamHome.IsBuilt(built, area);
                    var next = i == target;
                    var ready = next && aim.Value.Ready;
                    stop.Disc.color = done ? DreamHomePage.Tint(area) : next ? Butter : Mist;
                    // A room still to come is a shadow of its thing, as in the house.
                    stop.Art.color = done || next ? Color.white : WithAlpha(Ink, 0.2f);
                    stop.Lock.gameObject.SetActive(!done && !next);
                    stop.Tick.gameObject.SetActive(done);
                    stop.Name.text = ready ? "Build it!" : DreamHome.Name(area);
                    stop.TagGround.color = ready ? Fern : next ? Honey : Paper;
                    Sticker(stop.TagGround, 2, ready ? 4 : 0);
                    var width = TextWidth(stop.Name) + 40;
                    stop.Tag.offsetMin = new Vector2(-width / 2, -30);
                    stop.Tag.offsetMax = new Vector2(width / 2, 14);
                }

                WalkerFace = baby != null ? baby : pet.Sprite;
                walkerPaw.enabled = baby == null && pet.Sprite == null;
                if (baby != null)
                    walker.ShowBaby(baby);
                else
                    walker.ShowPet(pet);
                halo.gameObject.SetActive(target >= 0);
                laidOut = -1;
                root.SetAsLastSibling();
                root.gameObject.SetActive(true);
            }

            public void Hide()
            {
                WalkerFace = null;
                root.gameObject.SetActive(false);
            }

            public void Tick(float now)
            {
                if (!Shown)
                    return;
                // Above the present and the hand hints, which lift themselves to the top every frame.
                root.SetAsLastSibling();
                var size = map.rect.size;
                if (!Mathf.Approximately(size.y, laidOut))
                    Layout(size.y);
                if (target >= 0)
                    halo.localScale = Vector3.one * (1 + 0.06f * Mathf.Sin(now * 2.6f));
                walker.Ground.rectTransform.anchoredPosition = standing + new Vector2(0, 5 * Mathf.Abs(Mathf.Sin(now * 2.2f)));
            }

            private Vector2 standing;

            // The stops zigzag up from the foot of the map, and the road bends through them all.
            private void Layout(float height)
            {
                laidOut = height;
                var scale = Mathf.Clamp(height / FullMap, 0.56f, 1);
                Vector2 Spot(int index) => index < 0 ? new Vector2(-30, -0.43f * height)
                    : new Vector2(index % 2 == 0 ? -158 : 158, (-0.29f + index * 0.142f) * height);

                through.Clear();
                through.Add(new Vector2(60, -0.5f * height - 90));
                for (var i = -1; i < stops.Length; i++)
                    through.Add(Spot(i));
                road.Set(through, RoadWidth * scale, Px(3) * Mathf.Max(0.8f, scale), Ink, Hex(0xE7C38C));

                for (var i = 0; i < stops.Length; i++)
                {
                    var node = Node * (i == target ? 1.16f : 1) * scale;
                    stops[i].Root.anchoredPosition = Spot(i);
                    stops[i].Root.sizeDelta = Vector2.one * node;
                    var small = Vector3.one * Mathf.Max(0.8f, scale);
                    stops[i].Tag.localScale = stops[i].Lock.rectTransform.localScale = stops[i].Tick.rectTransform.localScale = small;
                }

                if (target >= 0)
                {
                    halo.anchoredPosition = Spot(target);
                    halo.sizeDelta = Vector2.one * (Node * 1.16f * scale + 40);
                }

                // Point 1 of the road is its foot and point 2 the first room. Between two rooms there is room to stand; at the
                // very start only the foot is behind.
                var along = target < 0 ? stops.Length + 0.5f : target == 0 ? 1 + 0.5f * share : target + 1 + Mathf.Lerp(0.34f, 0.5f, share);
                standing = road.At(along);
                walker.Ground.rectTransform.localScale = Vector3.one * Mathf.Max(0.7f, scale);
            }
        }

        // A room of the dream home opens: turning sunrays and falling paper, a card with the thing it brings in the room's own
        // colours, and the room that comes next.
        private sealed class UnlockCard
        {
            private const float CardWidth = 592;
            private const float Padding = 30;
            private const float PictureHeight = 372;
            private const float CardHeight = Padding + PictureHeight + 160;
            private const float NextTop = CardHeight + 40;
            private const float NextHeight = 128;
            private const float ButtonTop = NextTop + NextHeight + 26;
            private const float Height = ButtonTop + 100;

            private readonly RectTransform root;
            private readonly RectTransform rays;
            private readonly Confetti confetti;
            private readonly RectTransform stack;
            private readonly RectTransform card;
            private readonly Image panel;
            private readonly Image art;
            private readonly Image extra;
            private readonly Text title;
            private readonly Text gift;
            private readonly GameObject next;
            private readonly Text nextName;
            private readonly Text nextCount;
            private readonly Image nextFill;
            private readonly Text seeLabel;
            private float shownAt;

            public bool Shown => root.gameObject.activeSelf;

            public UnlockCard(RectTransform safeArea, Action see)
            {
                root = Box("Unlock", safeArea, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                Surface(Box("Sky", root, Vector2.zero, Vector2.one, new Vector2(-800, -800), new Vector2(800, 800)), Butter).raycastTarget = true;
                rays = Box("Rays", root, new Vector2(0.5f, 0.64f), new Vector2(0.5f, 0.64f), new Vector2(-1500, -1500), new Vector2(1500, 1500));
                Surface(rays, Hex(0xFFF1C4));
                rays.gameObject.AddComponent<SunRays>();
                confetti = new Confetti(root);

                stack = Box("Celebration", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-StackWidth / 2, -Height / 2),
                    new Vector2(StackWidth / 2, Height / 2));
                card = Box("Card", stack, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-CardWidth / 2, -CardHeight),
                    new Vector2(CardWidth / 2, 0));
                card.localRotation = Quaternion.Euler(0, 0, 2);
                var paper = Surface(card, Paper);
                SoftShapes.Radius(paper, Px(28));
                Sticker(paper, 3, 6);
                var picture = Box("Picture", card, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(picture, 0, 1, Padding, Padding + PictureHeight, Padding, Padding);
                panel = Surface(picture, Mint);
                SoftShapes.Radius(panel, Px(20));
                Edge(panel, 3);
                var rim = Px(3) - 0.6f;
                var floor = Surface(Box("Floor", picture, Vector2.zero, Vector2.one, new Vector2(rim, rim), new Vector2(-rim, -rim)),
                    Hex(0xF0C894));
                SetArt(floor, "RoomFloor");
                floor.gameObject.AddComponent<PictureShape>().Set(Px(20) - rim, new Vector2(0.5f, 0));
                ArtAt("Star", picture, "Star", Vector2.up, new Vector2(70, -84), 88);
                ArtAt("Star", picture, "Star", Vector2.one, new Vector2(-60, -196), 58);
                art = Surface(Box("Art", picture, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-140, 46), new Vector2(140, 326)),
                    Color.white);
                art.preserveAspect = true;
                extra = ArtAt("Trip Gift", picture, "Trips/Backpack", new Vector2(0.5f, 0), new Vector2(178, 88), 132);
                title = Label("Title", card, "", 70, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                FitText(title, 38, 70);
                PlaceFromTop(title.rectTransform, 0, 1, Padding + PictureHeight + 8, Padding + PictureHeight + 92, 24, 24);
                gift = Label("Gift Name", card, "", 28, Secondary, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                FitText(gift, 22, 28);
                PlaceFromTop(gift.rectTransform, 0, 1, Padding + PictureHeight + 92, Padding + PictureHeight + 136, 24, 24);
                var stamp = Box("Stamp", card, Vector2.one, Vector2.one, new Vector2(-98, -176), new Vector2(32, -46));
                var stampGround = Surface(stamp, Berry);
                SoftShapes.Disc(stampGround);
                Sticker(stampGround, 3, 4);
                stamp.localRotation = Quaternion.Euler(0, 0, -14);
                SetRole(Label("Stamp Label", stamp, "New!", 38, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero,
                    FontStyle.Bold), TextRole.Heading);

                // The next room: its name, how many goals it needs and how far they are.
                var room = Box("Next", stack, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(room, 0, 1, NextTop, NextTop + NextHeight);
                next = room.gameObject;
                var ground = Surface(room, Paper);
                SoftShapes.Radius(ground, Px(22));
                Edge(ground);
                nextName = Label("Next Name", room, "", 34, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                FitText(nextName, 24, 34);
                PlaceFromTop(nextName.rectTransform, 0, 0.66f, 14, 62, 28);
                nextCount = Label("Next Count", room, "", 27, Secondary, TextAnchor.MiddleRight, Vector2.zero, Vector2.one, Vector2.zero,
                    FontStyle.Bold);
                PlaceFromTop(nextCount.rectTransform, 0.5f, 1, 14, 62, 0, 28);
                var track = Box("Track", room, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(track, 0, 1, 72, 100, 26, 26);
                nextFill = Bar("Fill", track, Fern);

                var button = ActionButton("See it", stack, 0, 1, 0, 0, see, Fern, Ink);
                PlaceFromTop((RectTransform)button.transform, 0.12f, 0.88f, ButtonTop, ButtonTop + 100);
                seeLabel = button.GetComponentInChildren<Text>();
                FitText(seeLabel, 28, 40);
                root.gameObject.SetActive(false);
            }

            // canSee: there is a pet's room to see the new thing in.
            public void Show(HomeArea area, (HomeArea Area, long Goals, long Need, float Share, bool Ready)? following, bool canSee)
            {
                seeLabel.text = canSee ? "See it" : "Great!";
                panel.color = DreamHomePage.Tint(area);
                art.sprite = AreaArt(area);
                art.enabled = art.sprite != null;
                title.text = DreamHome.Name(area) + " open!";
                var trips = TripGift(area);
                gift.text = DreamHome.Gift(area) + (trips == null ? " for your pets' rooms" : ", and " + trips.Value.Thing + "!");
                extra.gameObject.SetActive(trips != null);
                if (trips != null)
                    SetArt(extra, trips.Value.Art);
                next.SetActive(following.HasValue);
                if (following is (HomeArea Area, long Goals, long Need, float Share, bool Ready) then)
                {
                    nextName.text = "Next: " + DreamHome.Name(then.Area);
                    nextCount.text = then.Ready ? "Ready!" : $"{then.Goals} of {then.Need} goals";
                    SetBar(nextFill, then.Share);
                }

                shownAt = Time.unscaledTime;
                root.SetAsLastSibling();
                root.gameObject.SetActive(true);
                confetti.Start();
            }

            public void Hide()
            {
                confetti.Stop();
                root.gameObject.SetActive(false);
            }

            public void Tick(float now, float delta)
            {
                if (!Shown)
                    return;
                root.SetAsLastSibling();
                rays.localRotation = Quaternion.Euler(0, 0, now * 5 % 360);
                confetti.Tick(delta);
                // The card springs in.
                var k = Mathf.Clamp01((now - shownAt) / 0.35f) - 1;
                stack.localScale = Vector3.one * Mathf.Max(0.01f, 1 + 2.7f * k * k * k + 1.7f * k * k);
            }
        }
    }
}
