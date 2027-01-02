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
    // The Big House as it is drawn (NurseryPreview.BigHouse has its rules and words): one wide room that a swipe moves along,
    // on a floor plan of its own units (HousePlan), and the pets in it, whoever is nearer in front. It also runs what happens
    // when everyone is called: the bowls come out, the ball is thrown, the lights go down over the big bed, or they line up for
    // a photo. What two friends do together is in NurseryPreview.HouseDuo.
    public sealed partial class NurseryPreview
    {
        private sealed partial class HouseStage
        {
            private const float FloatLife = 1.5f;
            // How long everyone sleeps before the first one stirs.
            private const float NapFor = 60;
            private const int Throws = 6;

            private static readonly Color FloorColour = Hex(0xF0B86C);
            private static readonly Color Unseen = new Color(1, 1, 1, 0);

            // Something that stands on the floor: the lower its foot on the plan, the further in front it is drawn.
            private sealed class Thing
            {
                public RectTransform Place;
                public CanvasGroup Group;
                public float Foot;
                // A pet turns about its middle; every other thing only ever stands.
                public float Shown = 1;
                public float Wanted = 1;
                public bool Goes;
            }

            private sealed class Dweller
            {
                public int Slot;
                public string Name;
                public HousePet Pet;
                public Thing Thing;
                public Image Body;
                public Image Hat;
                public PetHat Wears;
                public bool Crowned;
                public Image Shadow;
                public RectTransform Touch;
                public Glitter Glitter;
                public RectTransform Thought;
                public Image ThoughtArt;
                public string Wants;
                // Picked for a playdate: a heart is on its cloud meanwhile.
                public bool Chosen;
                public Vector2 Bowl;
                // At this dinner, game or nap: how it took it, and whether its hearts have flown.
                public HouseAnswer Answer;
                public bool Thanked;
                // Where it waits while another has its turn with the ball.
                public Vector2 Beside;
            }

            private readonly NurseryPreview game;
            private readonly ScrollRect scroll;
            private readonly RectTransform content;
            private readonly RectTransform world;
            private readonly RectTransform actors;
            private readonly RectTransform overhead;
            private readonly Image[] rooms = new Image[3];
            private readonly Image night;
            private readonly List<Thing> machines = new List<Thing>();
            private readonly List<Thing> things = new List<Thing>();
            private readonly List<Dweller> dwellers = new List<Dweller>();
            private readonly List<Thing> homes = new List<Thing>();
            private readonly List<Thing> bowls = new List<Thing>();
            private readonly List<(RectTransform Rect, Image Image, float Born, float Drift, float Life)> floating =
                new List<(RectTransform, Image, float, float, float)>();
            private readonly System.Random random = Dice.New();

            private Vector2 fitted;
            private float scale = 1;
            private float roomWidth;
            private float glide = -1;
            private float glideFrom, glideTo;

            private HouseTime? now;
            private float since;
            private Thing bed, bedFront;
            private float darkness;
            private float nextZ;

            // The ball: where it is on the floor and above it, and the throw it is on.
            private Thing ball;
            private Image ballShadow;
            private RectTransform ballPicture;
            private Vector2 ballAt, ballFrom, ballTo;
            private float ballUp, ballTime, ballFlight, ballTurn;
            private int throwsLeft;
            private Dweller fetcher;
            private float fetching = -1;
            private readonly List<Dweller> players = new List<Dweller>();

            // The photo: how long ago everyone was asked to line up (below 0 when nobody is), how long they have all been ready,
            // what the camera does then, and what it looks through meanwhile.
            private const float PosingAtMost = 9, Beat = 0.62f;
            private const int Beats = 3;
            private float posing = -1, ready = -1;
            private Action click;
            private RectTransform finder;
            private CanvasGroup finderFade;
            private RectTransform countdown;
            private Text beat;

            public GameObject Root { get; }
            public bool Shown => Root.activeSelf;
            public HouseTime? Now => now;
            // Lined up for a photo, or on the way there; so they stay until Rest.
            public bool Posing => posing >= 0;
            // Everyone who came to bed is asleep.
            public bool AllAsleep { get; private set; }
            // The dinner, the game or the nap is over.
            public Action Over { get; set; }

            public HouseStage(NurseryPreview game, Transform canvas)
            {
                this.game = game;
                var root = Box("Big House Room", canvas, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                Root = root.gameObject;
                root.SetAsFirstSibling();
                // Its own canvas: what moves here every frame would otherwise lay out the whole interface again.
                Root.AddComponent<Canvas>();
                Root.AddComponent<GraphicRaycaster>();
                var ground = Surface(root, FloorColour);
                ground.raycastTarget = true;
                scroll = Root.AddComponent<ScrollRect>();
                content = Box("Big House Floor", root, Vector2.zero, Vector2.up, Vector2.zero, Vector2.zero);
                content.pivot = new Vector2(0, 1);
                scroll.content = content;
                scroll.viewport = root;
                scroll.vertical = false;
                scroll.movementType = ScrollRect.MovementType.Clamped;
                scroll.decelerationRate = 0.08f;

                world = Box("Big House Plan", content, Vector2.up, Vector2.up, Vector2.zero, Vector2.zero);
                world.pivot = Vector2.up;
                world.sizeDelta = new Vector2(HousePlan.Width, HousePlan.Height);
                // The room, and its reflection at either side for a window wider than it.
                for (var i = 0; i < rooms.Length; i++)
                {
                    var picture = Box("Big House Picture " + i, world, Vector2.up, Vector2.up, Vector2.zero, Vector2.zero);
                    picture.pivot = Vector2.up;
                    picture.sizeDelta = new Vector2(HousePlan.Width, HousePlan.Height);
                    picture.anchoredPosition = new Vector2(i == 2 ? 2 * HousePlan.Width : 0, 0);
                    picture.localScale = new Vector3(i == 0 ? 1 : -1, 1, 1);
                    rooms[i] = Surface(picture, Color.white);
                }

                actors = Box("Big House Things", world, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                night = Surface(Box("Big House Night", world, Vector2.up, Vector2.up, Vector2.zero, Vector2.zero), Unseen);
                night.rectTransform.sizeDelta = new Vector2(2 * HousePlan.Width, 1760);
                night.rectTransform.anchoredPosition = new Vector2(HousePlan.Centre, 20 - 880);
                overhead = Box("Big House Overhead", world, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                Root.SetActive(false);
            }

            // Opens the door: the room's pictures are only in memory while it is on screen.
            public void Open()
            {
                if (Root.activeSelf)
                    return;
                var picture = PackedPictures.Load("House/Room");
                foreach (var room in rooms)
                {
                    room.sprite = picture;
                    room.enabled = picture != null;
                }

                night.sprite = PackedPictures.Load("House/Night");
                Root.SetActive(true);
                if (things.Count == 0)
                {
                    Stand("Cat Tree", "Pets/Helpers/CatTree", new Vector2(262, 792), 215);
                    Stand("Plant", "Pets/Helpers/Plant", new Vector2(66, 786), 84);
                    Stand("Toy Chest", "Pets/Helpers/ToyChest", new Vector2(1108, 790), 136);
                }

                // The helpers that are on have their machines here, along the wall; a pet's own room has none of them.
                var helpers = game.household.Helpers;
                if (helpers.Feeder)
                {
                    var feeder = Stand("Auto Feeder", "Pets/Helpers/FeederBody", new Vector2(1262, 792), 118);
                    // Its food, behind the glass of its window.
                    var body = PackedPictures.Load("Pets/Helpers/FeederBody");
                    var window = HelperMachines.FeederWindow;
                    var unit = 118 / (body == null ? 300 : body.rect.width);
                    foreach (var part in new[] { "FeederKibble", "FeederGlass" })
                        if (body != null && PackedPictures.Load("Pets/Helpers/" + part) is Sprite sprite)
                            Picture(feeder.Place, sprite, window.width * unit, (body.rect.height - window.y - window.height) * unit).rectTransform.anchoredPosition +=
                                new Vector2((window.x + window.width / 2f - body.rect.width / 2) * unit, 0);
                    machines.Add(feeder);
                }

                // So have the dream home's gifts, beside the tree, the plant and the chest that are always here.
                var built = game.GuideBuilt;
                if (built > (int)HomeArea.Kitchen)
                    machines.Add(Stand("Treat Jar", "Pets/Helpers/TreatJar", new Vector2(1348, 796), 58));
                if (built > (int)HomeArea.Bedroom)
                    machines.Add(Stand("Night Lamp", "Pets/Helpers/Lamp", new Vector2(1545, 788), 96));
                if (built > (int)HomeArea.Pool)
                    machines.Add(Stand("Paddling Pool", "Pets/Helpers/Pool", new Vector2(300, 884), 210, false));
                if (helpers.Play)
                    machines.Add(Stand("Ball Launcher", "Pets/Helpers/Launcher", new Vector2(452, 790), 104));
                if (helpers.Tidy)
                    machines.Add(Stand("Tidy Robot", "Pets/Helpers/TidyBot", new Vector2(1420, 806), 104));

                fitted = Vector2.zero;
                Fit();
                Look(HousePlan.Centre);
            }

            public void Close()
            {
                if (!Root.activeSelf)
                    return;
                foreach (var one in dwellers)
                    Forget(one);
                dwellers.Clear();
                foreach (var home in homes)
                    Drop(home);
                homes.Clear();
                foreach (var machine in machines)
                    Drop(machine);
                machines.Clear();
                Clean();
                foreach (var (rect, _, _, _, _) in floating)
                    Destroy(rect.gameObject);
                floating.Clear();
                EndDuo(false);
                HideBond();
                now = null;
                posing = -1;
                click = null;
                darkness = 0;
                night.color = Unseen;
                foreach (var room in rooms)
                    room.sprite = null;
                Root.SetActive(false);
                PackedPictures.Release("House/Room");
            }

            private void Clean()
            {
                foreach (var bowl in bowls)
                    Drop(bowl);
                bowls.Clear();
                foreach (var one in new[] { bed, bedFront, ball })
                    if (one != null)
                        Drop(one);
                bed = bedFront = ball = null;
                // (and what was still fading away)
                foreach (var one in things.FindAll(thing => thing.Goes))
                    Drop(one);
                players.Clear();
                fetcher = null;
                AllAsleep = false;
            }

            private void Drop(Thing thing)
            {
                things.Remove(thing);
                Destroy(thing.Place.gameObject);
            }

            private void Forget(Dweller one)
            {
                one.Pet.Dispose();
                Drop(one.Thing);
                Destroy(one.Thought.gameObject);
            }

            // ---- The room and its things

            private Thing Add(string objectName, Vector2 foot)
            {
                var place = Box(objectName, actors, Vector2.up, Vector2.up, Vector2.zero, Vector2.zero);
                var thing = new Thing { Place = place, Group = place.gameObject.AddComponent<CanvasGroup>(), Foot = foot.y };
                place.anchoredPosition = new Vector2(foot.x, -foot.y);
                things.Add(thing);
                return thing;
            }

            // A picture that stands on the floor at a point, this wide, over a soft shadow.
            private Thing Stand(string objectName, string picture, Vector2 foot, float width, bool shadow = true, float lift = 0)
            {
                var thing = Add(objectName, foot);
                if (shadow)
                    ShadowUnder(thing, width * 1.1f);
                var sprite = PackedPictures.Load(picture);
                if (sprite != null)
                    Picture(thing.Place, sprite, width, lift);
                return thing;
            }

            private static Image Picture(RectTransform parent, Sprite sprite, float width, float lift = 0)
            {
                var image = Surface(Box("Picture", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero), Color.white);
                image.sprite = sprite;
                image.rectTransform.pivot = new Vector2(0.5f, 0);
                image.rectTransform.sizeDelta = new Vector2(width, width * sprite.rect.height / Mathf.Max(1, sprite.rect.width));
                image.rectTransform.anchoredPosition = new Vector2(0, lift);
                return image;
            }

            private static Image ShadowUnder(Thing thing, float width)
            {
                var shadow = Surface(Box("Shadow", thing.Place, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero),
                    new Color(1, 1, 1, 0.5f));
                shadow.sprite = PackedPictures.Load("House/Shadow");
                Spread(shadow, width);
                return shadow;
            }

            // The soft oval has air around it.
            private static void Spread(Image shadow, float width) => shadow.rectTransform.sizeDelta = new Vector2(width * 1.4f, width * 0.36f);

            // The screen's size or the buttons' height changed: how large the room is drawn. The floor ends at the buttons; the
            // ceiling is cut off on a short screen before the pets get too small to know apart.
            public void Fit()
            {
                var area = ((RectTransform)Root.transform).rect.size;
                if (area.x < 1 || area.y < 1)
                    return;
                var dock = game.HouseDockTop;
                var wanted = new Vector2(area.x, area.y * 4 + dock);
                if (wanted == fitted)
                    return;
                var looked = fitted == Vector2.zero ? HousePlan.Centre : Looking;
                fitted = wanted;
                scale = Mathf.Max((area.y - dock) / HousePlan.FloorEnd, 0.8f);
                var end = HousePlan.FloorEnd;
                if (area.x > 724)
                {
                    // The floor shows beside the buttons too.
                    scale = Mathf.Max(scale, area.y / HousePlan.Height);
                    end = Mathf.Min(end, HousePlan.Height - dock / scale);
                }

                roomWidth = HousePlan.Width * scale;
                var spare = Mathf.Max(0, area.x - roomWidth);
                content.offsetMin = Vector2.zero;
                content.offsetMax = new Vector2(roomWidth + spare, 0);
                world.localScale = new Vector3(scale, scale, 1);
                world.anchoredPosition = new Vector2(spare / 2, end * scale - (area.y - dock));
                scroll.horizontal = spare <= 0;
                rooms[1].gameObject.SetActive(spare > 0);
                rooms[2].gameObject.SetActive(spare > 0);
                Look(looked);
            }

            private float Wide => ((RectTransform)Root.transform).rect.width;
            private float Looking => (Wide / 2 - content.anchoredPosition.x) / Mathf.Max(0.01f, scale);

            private float LookingAt(float x) => Mathf.Clamp(Wide / 2 - x * scale, Mathf.Min(0, Wide - roomWidth), 0);

            private void Look(float x)
            {
                glide = -1;
                content.anchoredPosition = new Vector2(LookingAt(x), 0);
            }

            // Moves the view to the middle, where everyone is going.
            private void Gather()
            {
                scroll.StopMovement();
                glideFrom = content.anchoredPosition.x;
                glideTo = LookingAt(HousePlan.Centre);
                glide = 0;
            }

            // ---- Who is here

            public bool Holds(IReadOnlyList<HouseholdCompanion> pets)
            {
                if (pets.Count != dwellers.Count)
                    return false;
                for (var i = 0; i < pets.Count; i++)
                    if (pets[i].Slot != dwellers[i].Slot)
                        return false;
                return true;
            }

            // Everyone who lives here now, each in a place of its own.
            public void Settle(IReadOnlyList<HouseholdCompanion> pets)
            {
                Rest();
                foreach (var one in dwellers)
                    Forget(one);
                dwellers.Clear();
                foreach (var home in homes)
                    Drop(home);
                homes.Clear();

                var taken = new HashSet<int>();
                var hamsters = 0;
                foreach (var companion in pets)
                {
                    var slot = companion.Slot;
                    var one = new Dweller
                    {
                        Slot = slot, Name = companion.Name, Pet = new HousePet(game, slot, random.Next()) { IsFree = IsFree },
                        Thing = Add("Pet in the house " + companion.Name, HousePlan.Starts[dwellers.Count])
                    };
                    one.Shadow = ShadowUnder(one.Thing, 100);
                    one.Body = Surface(Box("Body", one.Thing.Place, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero),
                        Color.white);
                    one.Hat = Surface(Box("Hat", one.Body.transform, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero), Color.white);
                    one.Touch = Box("Go to " + companion.Name, one.Thing.Place, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
                        Vector2.zero);
                    one.Touch.pivot = new Vector2(0.5f, 0);
                    var touch = Surface(one.Touch, Color.clear);
                    touch.raycastTarget = true;
                    one.Glitter = one.Touch.gameObject.AddComponent<Glitter>();
                    var button = one.Touch.gameObject.AddComponent<Button>();
                    button.targetGraphic = touch;
                    button.transition = Selectable.Transition.None;
                    button.onClick.AddListener(() =>
                    {
                        // (beside a sheet on a wide screen it can be seen, but the sheet comes first)
                        if (game.view != HouseholdView.BigHouse || Posing)
                            return;
                        Clicked();
                        if (game.PickingFriends)
                            game.PickFriend(slot);
                        else
                            game.OpenCompanion(slot);
                    });
                    BuildThought(one);
                    dwellers.Add(one);
                    Dress(one, companion);
                    if (!one.Pet.Walks && one.Pet.Species == Species.Hamster)
                    {
                        // Two hamsters share a home, side by side.
                        var home = HousePlan.Habitats[Mathf.Min(hamsters / HousePlan.InHabitat, HousePlan.Habitats.Length - 1)];
                        if (hamsters % HousePlan.InHabitat == 0)
                            Habitat(home);
                        one.Bowl = home + new Vector2(hamsters % 2 == 0 ? -46 : 62, 44);
                        one.Pet.Settle(home + new Vector2(hamsters % 2 == 0 ? -30 : 44, -20));
                        hamsters++;
                    }
                    else
                    {
                        one.Pet.Settle(HousePlan.Starts[dwellers.Count - 1]);
                        one.Pet.FacesLeft = one.Pet.Walks && random.Next(2) == 0;
                    }
                }

                // Those that keep to their place first: the bowls at the sides are theirs.
                foreach (var one in dwellers)
                    if (!one.Pet.Walks && one.Pet.Species != Species.Hamster)
                    {
                        one.Bowl = HousePlan.Bowls[Free(HousePlan.StillBowls)];
                        one.Pet.Settle(one.Bowl + new Vector2(0, -36));
                    }

                foreach (var one in dwellers)
                    if (one.Pet.Walks)
                        one.Bowl = HousePlan.Bowls[Free(null)];
                SettleText(world);

                int Free(int[] order)
                {
                    for (var i = 0; i < HousePlan.Bowls.Length; i++)
                    {
                        var bowl = order == null ? i : order[i];
                        if (taken.Add(bowl))
                            return bowl;
                    }

                    return 0;
                }
            }

            private void Habitat(Vector2 at)
            {
                homes.Add(Stand("Hamster Home", "Pets/Hamster/Habitat/Back", at + new Vector2(0, -34), HousePlan.HabitatWidth, true, -34));
                homes.Add(Stand("Hamster Home Front", "Pets/Hamster/Habitat/Front", at, HousePlan.HabitatWidth, false));
            }

            // Brings a pet's looks and mood up to date.
            public void Refresh(IReadOnlyList<HouseholdCompanion> pets)
            {
                for (var i = 0; i < pets.Count && i < dwellers.Count; i++)
                    Dress(dwellers[i], pets[i]);
            }

            private void Dress(Dweller one, HouseholdCompanion companion)
            {
                var state = companion.PetState;
                one.Glitter.Shown = state.Appearance.IsShiny;
                var look = game.ShownPet(state.Appearance);
                one.Wears = look.Hat;
                one.Crowned = game.WearsCrown(one.Slot);
                SetArt(one.Hat, PetHats.ArtOf(one.Wears));
                var catalog = game.household.PetCatalog;
                var stage = game.petStage;
                var awake = stage.PortraitFor(look, catalog, state.Stage);
                var rest = stage.PortraitFor(look, catalog, state.Stage, resting: true);
                one.Name = companion.Name;
                one.Pet.Show(look, catalog, state.Stage, game.FurOf(one.Slot), awake, stage.PortraitBox(awake).Box, rest, stage.PortraitBox(rest).Box);
                one.Pet.Drowsy = IsSleepy(state) || state.Care != null && state.Care.IsUnwell || PetSimulation.IsNapping(state);
                one.Wants = HouseWant(state);
                if (one.Wants != null && !one.Chosen)
                    SetArt(one.ThoughtArt, one.Wants);
            }

            private bool IsFree(HousePet who, Vector2 place)
            {
                foreach (var other in dwellers)
                {
                    var gap = other.Pet.At - place;
                    if (other.Pet != who && Mathf.Abs(gap.x) < 150 && Mathf.Abs(gap.y) < 70)
                        return false;
                }

                return true;
            }

            // What it wants, on a little cloud over its head.
            private void BuildThought(Dweller one)
            {
                one.Thought = Box("Thought of " + one.Name, overhead, Vector2.up, Vector2.up, Vector2.zero, Vector2.zero);
                one.Thought.pivot = new Vector2(0.5f, 0);
                foreach (var (at, size) in new[] { (new Vector2(-22, 6), 10f), (new Vector2(-14, 20), 16f), (new Vector2(0, 62), 74f) })
                {
                    var disc = Surface(Box("Puff", one.Thought, new Vector2(0.5f, 0), new Vector2(0.5f, 0), at - Vector2.one * size / 2,
                        at + Vector2.one * size / 2), Paper);
                    SoftShapes.Disc(disc);
                    Edge(disc, size > 40 ? 2.5f : 1.5f);
                }

                one.ThoughtArt = ArtAt("Wish", one.Thought, "Heart", new Vector2(0.5f, 0), new Vector2(0, 62), 48);
                one.Thought.gameObject.SetActive(false);
            }

            // ---- Dinner, play and nap time

            // `closer`: the two that this brings closer, if it does.
            public void Call(HouseTime time, IReadOnlyDictionary<int, HouseAnswer> answers, FriendStep closer = null)
            {
                Rest(false);
                now = time;
                Expect(closer);
                since = nextZ = 0;
                foreach (var one in dwellers)
                {
                    one.Answer = answers.TryGetValue(one.Slot, out var answer) ? answer : HouseAnswer.Refused;
                    one.Thanked = false;
                }

                Gather();
                switch (time)
                {
                    case HouseTime.Dinner:
                        Serve();
                        break;
                    case HouseTime.Play:
                        Throw();
                        break;
                    default:
                        TurnIn();
                        break;
                }
            }

            // Ends whatever is on; everyone goes back to what they like.
            public void Rest(bool release = true)
            {
                EndDuo(release);
                HideBond();
                if (now == null && !Posing)
                    return;
                now = null;
                posing = -1;
                click = null;
                AllAsleep = false;
                foreach (var bowl in bowls)
                    Leave(bowl);
                bowls.Clear();
                foreach (var thing in new[] { bed, bedFront, ball })
                    if (thing != null)
                        Leave(thing);
                bed = bedFront = ball = null;
                fetcher = null;
                players.Clear();
                foreach (var one in dwellers)
                {
                    one.Pet.Carries = false;
                    if (release)
                        one.Pet.Roam((float)random.NextDouble() * 1.5f);
                }
            }

            // Everyone comes to a place of its own on the rug and looks up; when they are all there the camera counts to three
            // and clicks.
            public void Pose(IReadOnlyList<(int Slot, Vector2 Spot)> places, Rect frame, Action whenReady)
            {
                Rest(false);
                (posing, ready, click) = (0, -1, whenReady);
                Gather();
                BuildFinder();
                finder.anchoredPosition = new Vector2(frame.xMin, -frame.yMin);
                finder.sizeDelta = frame.size;
                foreach (var one in dwellers)
                    for (var i = 0; i < places.Count; i++)
                        if (places[i].Slot == one.Slot)
                            one.Pet.Go(places[i].Spot, HouseAct.Pose, PhotoPlan.FacesLeft(places[i].Spot), true, 0.07f * i);
            }

            private void BuildFinder()
            {
                if (finder != null)
                    return;
                finder = Box("Photo Finder", overhead, Vector2.up, Vector2.up, Vector2.zero, Vector2.zero);
                finder.pivot = Vector2.up;
                finderFade = finder.gameObject.AddComponent<CanvasGroup>();
                finderFade.alpha = 0;
                finderFade.blocksRaycasts = false;
                const float far = 3000;
                var shade = WithAlpha(Ink, 0.34f);
                foreach (var (from, to, least, most) in new[]
                         {
                             (Vector2.up, Vector2.one, new Vector2(-far, 0), new Vector2(far, far)),
                             (Vector2.zero, Vector2.right, new Vector2(-far, -far), new Vector2(far, 0)),
                             (Vector2.zero, Vector2.up, new Vector2(-far, 0), Vector2.zero),
                             (Vector2.right, Vector2.one, Vector2.zero, new Vector2(far, 0)),
                         })
                    Surface(Box("Photo Shade", finder, from, to, least, most), shade);
                foreach (var corner in new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one })
                {
                    const float reach = 62, thick = 11;
                    var inward = new Vector2(corner.x > 0 ? -1 : 1, corner.y > 0 ? -1 : 1);
                    foreach (var size in new[] { new Vector2(reach, thick), new Vector2(thick, reach) })
                    {
                        var arm = Surface(Box("Photo Corner", finder, corner, corner, Vector2.zero, Vector2.zero), Paper);
                        arm.rectTransform.sizeDelta = size;
                        arm.rectTransform.anchoredPosition = Vector2.Scale(size / 2 - Vector2.one * thick / 2, inward);
                        SoftShapes.Pill(arm);
                    }
                }

                countdown = Box("Photo Countdown", finder, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-62, -62), new Vector2(62, 62));
                var disc = Surface(countdown, Paper);
                SoftShapes.Disc(disc);
                Sticker(disc, 3, 5);
                beat = Label("Photo Count", countdown, "", 74, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                SetRole(beat, TextRole.Heading);
                SettleText(finder);
            }

            private void Aim(float dt)
            {
                posing += dt;
                if (click == null)
                    return;
                if (ready < 0)
                {
                    var all = true;
                    foreach (var one in dwellers)
                        all &= one.Pet.Posed;
                    // (one that does not get there is on the photo all the same)
                    if ((!all || posing < 0.8f) && posing < PosingAtMost)
                        return;
                    ready = 0;
                }

                var shown = Mathf.FloorToInt(ready / Beat);
                ready += dt;
                var next = Mathf.FloorToInt(ready / Beat);
                if (next >= Beats)
                {
                    var take = click;
                    click = null;
                    take();
                    return;
                }

                if (next != shown || ready <= dt)
                {
                    beat.text = (Beats - next).ToString(System.Globalization.CultureInfo.InvariantCulture);
                    Sfx("pop", 0.5f);
                }
            }

            private void ShowFinder(float dt)
            {
                if (finder == null)
                    return;
                var looks = Posing && click != null;
                finderFade.alpha = Mathf.MoveTowards(finderFade.alpha, looks ? 1 : 0, dt * (looks ? 4 : 12));
                finder.gameObject.SetActive(finderFade.alpha > 0);
                countdown.localScale = Vector3.one * (ready < 0 || !looks ? 0.001f : 0.85f + 0.15f * Spring(ready % Beat / 0.2f));
            }

            private static void Leave(Thing thing)
            {
                thing.Wanted = 0;
                thing.Goes = true;
            }

            private static Thing Arrive(Thing thing)
            {
                thing.Shown = 0;
                thing.Group.alpha = 0;
                return thing;
            }

            // Everyone comes to its own bowl; one that is full comes for the company.
            private void Serve()
            {
                SeatTogether();
                foreach (var one in dwellers)
                {
                    if (one.Answer == HouseAnswer.Refused)
                    {
                        one.Pet.Roam();
                        continue;
                    }

                    var pet = one.Pet;
                    var art = pet.Species == Species.Rabbit ? "Hay" : pet.Species == Species.Hamster ? "SeedBowl" : "KibbleBowl";
                    if (one.Answer == HouseAnswer.Joined)
                    {
                        var bowl = Arrive(Add("Bowl of " + one.Name, one.Bowl));
                        var width = (pet.Species == Species.Hamster ? 58 : pet.Species == Species.Rabbit ? 92 : 84) * HousePlan.Depth(one.Bowl.y);
                        ShadowUnder(bowl, width);
                        // (the sticker has air under it)
                        Picture(bowl.Place, Art(art), width, -width * 0.1f);
                        bowls.Add(bowl);
                    }

                    if (!pet.Walks)
                    {
                        pet.Go(pet.At, HouseAct.Eat);
                        continue;
                    }

                    var left = one.Bowl.x > HousePlan.Centre;
                    var place = one.Bowl + new Vector2(0, -34);
                    if (one.Answer == HouseAnswer.Joined)
                        place.x -= (left ? -1 : 1) * pet.NoseReach(place.y);
                    pet.Go(place, one.Answer == HouseAnswer.Joined ? HouseAct.Eat : HouseAct.Sit, left, true, 0.15f * dwellers.IndexOf(one));
                }
            }

            // Dogs chase the ball and bring it back; a cat that gets to it bats it on.
            private void Throw()
            {
                players.Clear();
                foreach (var one in dwellers)
                {
                    if (one.Answer != HouseAnswer.Refused && one.Pet.Ready)
                        players.Add(one);
                    else if (one.Answer != HouseAnswer.Refused || one.Pet.Walks)
                        one.Pet.Stay(HouseAct.Sit);
                    else
                        one.Pet.Roam();
                }

                ball = Add("Ball", new Vector2(HousePlan.Centre, 1400));
                ballShadow = ShadowUnder(ball, 34);
                ballPicture = Picture(ball.Place, PackedPictures.Load("House/Ball"), 38).rectTransform;
                ballPicture.pivot = new Vector2(0.5f, 0.5f);
                throwsLeft = Throws;
                ballAt = new Vector2(HousePlan.Centre, 1400);
                Send(Somewhere(), 1.1f);
                var wait = 0.1f;
                foreach (var one in players)
                {
                    one.Pet.Watched = ballAt;
                    one.Pet.Chase(wait);
                    wait += 0.18f;
                }
            }

            // Along the floor of the middle of the room, a good run from where the ball is.
            private Vector2 Somewhere()
            {
                var to = ballAt.x > HousePlan.Centre ? -1 : ballAt.x < HousePlan.Centre ? 1 : random.Next(2) * 2 - 1;
                return new Vector2(HousePlan.Centre + to * (110 + 170 * (float)random.NextDouble()), 1010 + 220 * (float)random.NextDouble());
            }

            // The place on the floor nearest to one that nobody has taken yet; it is taken now.
            private static Vector2 Clear(Vector2 near, List<Vector2> taken)
            {
                var floor = HousePlan.Floor;
                var best = near;
                var nearest = float.MaxValue;
                for (var x = -2; x <= 2; x++)
                    for (var y = -2; y <= 2; y++)
                    {
                        var place = new Vector2(Mathf.Clamp(near.x + x * 85, HousePlan.Centre - HousePlan.HalfPhone + 85,
                            HousePlan.Centre + HousePlan.HalfPhone - 85), Mathf.Clamp(near.y + y * 62, floor.yMin, floor.yMax));
                        var way = (place - near).sqrMagnitude;
                        foreach (var other in taken)
                            if (Mathf.Abs(other.x - place.x) < 140 && Mathf.Abs(other.y - place.y) < 58)
                                way += 1e6f;
                        if (way < nearest)
                            (nearest, best) = (way, place);
                    }

                taken.Add(best);
                return best;
            }

            private void Send(Vector2 to, float flight)
            {
                throwsLeft--;
                (ballFrom, ballTo, ballTime, ballFlight) = (ballAt, to, 0, flight);
                fetching = -1;
                Sfx("pop", 0.4f);
                fetcher = players.Count == 0 ? null : players[(Throws - throwsLeft - 1) % players.Count];
                var taken = new List<Vector2>();
                foreach (var one in dwellers)
                    if (!players.Contains(one))
                        taken.Add(one.Pet.At);
                taken.Add(to);
                for (var i = 0; i < players.Count; i++)
                {
                    var angle = 0.5f + i * 6.283f / players.Count;
                    if (players[i] != fetcher)
                        players[i].Beside = Clear(to + new Vector2(Mathf.Cos(angle) * 235, Mathf.Sin(angle) * 130), taken);
                }
            }

            private void Play(float dt)
            {
                var carried = fetching >= 0 && fetcher != null && fetcher.Pet.IsDog;
                if (!carried)
                {
                    ballTime += dt;
                    var t = Mathf.Clamp01(ballTime / ballFlight);
                    var along = 1 - (1 - t) * (1 - t);
                    var before = ballAt;
                    ballAt = Vector2.Lerp(ballFrom, ballTo, along);
                    ballUp = 150 * (1 - t) * Mathf.Abs(Mathf.Cos(Mathf.PI * (0.5f + 3 * t)));
                    ballTurn -= (ballAt.x - before.x) * 3.2f;
                }

                // The one whose turn it is goes for the ball; the others come along, each on its own side.
                for (var i = 0; i < players.Count; i++)
                {
                    var pet = players[i].Pet;
                    pet.Watched = ballAt;
                    if (players[i] == fetcher)
                    {
                        pet.Chased = Vector2.Lerp(ballAt, ballTo, 0.5f) + new Vector2(pet.At.x > ballAt.x ? 40 : -40, -6);
                        continue;
                    }

                    pet.Chased = players[i].Beside;
                }

                if (fetcher == null)
                {
                    // Nobody here runs after a ball: it rolls by a few times for them to watch.
                    if (ballTime > ballFlight + 0.9f)
                        Next();
                }
                else if (fetching < 0)
                {
                    var gap = fetcher.Pet.At - ballAt;
                    if (ballTime > ballFlight * 0.7f && Mathf.Abs(gap.x) < 70 && Mathf.Abs(gap.y) < 40)
                    {
                        fetching = 0;
                        if (fetcher.Pet.IsDog)
                        {
                            fetcher.Pet.Carries = true;
                            fetcher.Pet.Go(new Vector2(HousePlan.Centre + (fetcher.Pet.At.x > HousePlan.Centre ? 45 : -45), 1235), HouseAct.Sit);
                        }
                        else
                        {
                            fetcher.Pet.Swat();
                        }

                        Thank(fetcher);
                    }
                    else if (ballTime > ballFlight + 4)
                    {
                        Next();
                    }
                }
                else
                {
                    fetching += dt;
                    if (fetcher.Pet.IsDog)
                    {
                        // It is in the dog's mouth, and drawn there.
                        var mouth = fetcher.Pet.Mouth;
                        ballAt = fetcher.Pet.At + new Vector2(mouth.x, 2);
                        ballUp = mouth.y;
                        if (fetcher.Pet.Settled || fetching > 5)
                        {
                            fetcher.Pet.Carries = false;
                            fetcher.Pet.Chase(0.5f);
                            Next();
                        }
                    }
                    else if (fetching > 0.62f)
                    {
                        fetcher.Pet.Chase(0.25f);
                        Next();
                    }
                }

                // (a dog that is done has put it down again)
                ball.Wanted = carried && fetching >= 0 ? 0 : 1;
                ball.Foot = ballAt.y;
                ball.Place.anchoredPosition = new Vector2(ballAt.x, -ballAt.y);
                var depth = HousePlan.Depth(ballAt.y);
                ballPicture.anchoredPosition = new Vector2(0, ballUp + 17 * depth);
                ballPicture.localScale = Vector3.one * depth;
                ballPicture.localRotation = Quaternion.Euler(0, 0, ballTurn);
                Spread(ballShadow, 34 * depth * (1 - Mathf.Min(0.5f, ballUp / 320)));
            }

            private void Next()
            {
                fetching = -1;
                ballUp = 0;
                if (throwsLeft > 0)
                {
                    Send(Somewhere(), 1);
                    return;
                }

                // Everyone sits down where there is room.
                var taken = new List<Vector2>();
                foreach (var one in dwellers)
                    if (!players.Contains(one))
                        taken.Add(one.Pet.At);
                foreach (var one in players)
                    one.Pet.Go(Clear(one.Pet.At, taken), HouseAct.Sit);
                throwsLeft = -1;
                since = 0;
            }

            // The lights go down and everyone finds a place in the big bed, the large ones at the back and friends side by side.
            private void TurnIn()
            {
                bed = Arrive(Add("Big Bed", new Vector2(HousePlan.Bed.x, HousePlan.Bed.y - HousePlan.BedSize.y / 2)));
                Lay(bed, "House/Bed", HousePlan.Bed.y - bed.Foot);
                bedFront = Arrive(Add("Big Bed Front", new Vector2(HousePlan.Bed.x, HousePlan.Bed.y + HousePlan.BedSize.y / 2)));
                Lay(bedFront, "House/BedFront", HousePlan.Bed.y - bedFront.Foot);

                var order = HousePlan.BedOrder(dwellers.Count, i => Size(dwellers[i]), (i, j) => HeartsOf(dwellers[i], dwellers[j]) +
                    (IsBetween(dwellers[i], dwellers[j]) ? 1 : 0));
                for (var i = 0; i < order.Length; i++)
                {
                    var spot = HousePlan.InBed[i];
                    dwellers[order[i]].Pet.Go(spot, HouseAct.Sleep, spot.x > HousePlan.Centre, true, 0.3f + 0.2f * i);
                }

                static int Size(Dweller one) => one.Pet.Species == Species.Dog ? 0 : one.Pet.Species == Species.Cat ? 1
                    : one.Pet.Species == Species.Rabbit ? 2 : 3;

                static void Lay(Thing thing, string picture, float down)
                {
                    var image = Picture(thing.Place, PackedPictures.Load(picture), HousePlan.BedSize.x);
                    image.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                    image.rectTransform.anchoredPosition = new Vector2(0, -down);
                }
            }

            // ---- Every frame

            public void Tick(float dt)
            {
                if (!Root.activeSelf)
                    return;
                dt = Mathf.Min(dt, 0.1f);
                Fit();
                if (glide >= 0)
                {
                    glide += dt / 0.7f;
                    content.anchoredPosition = new Vector2(Mathf.Lerp(glideFrom, glideTo, Mathf.SmoothStep(0, 1, glide)), 0);
                    if (glide >= 1)
                        glide = -1;
                }

                var time = Time.unscaledTime;
                if (Posing)
                    Aim(dt);
                else
                    Direct(dt, time);
                TickDuo(dt);
                ShowFinder(dt);
                foreach (var one in dwellers)
                {
                    one.Pet.Tick(time, dt);
                    Draw(one, time);
                }

                DrawBond(dt);

                for (var i = things.Count - 1; i >= 0; i--)
                {
                    var thing = things[i];
                    if (thing.Shown == thing.Wanted && !thing.Goes)
                        continue;
                    thing.Shown = Mathf.MoveTowards(thing.Shown, thing.Wanted, dt * (thing == ball ? 30 : 3));
                    thing.Group.alpha = thing.Shown;
                    if (thing.Goes && thing.Shown <= 0)
                        Drop(thing);
                }

                Sort();
                var dark = now == HouseTime.Nap ? 1 : 0;
                darkness = Mathf.MoveTowards(darkness, dark, dt / 1.2f);
                night.color = new Color(1, 1, 1, Mathf.SmoothStep(0, 1, darkness));
                night.enabled = darkness > 0;
                Float(dt, time);
            }

            // Moves on what is happening, and ends it.
            private void Direct(float dt, float time)
            {
                if (now == null)
                    return;
                since += dt;
                switch (now)
                {
                    case HouseTime.Dinner:
                    {
                        var eating = false;
                        foreach (var one in dwellers)
                        {
                            if (one.Answer != HouseAnswer.Joined)
                                continue;
                            if (one.Pet.SettledFor > HousePet.EatFor)
                                Thank(one);
                            else
                                eating = true;
                        }

                        if (eating && since < 18)
                            nextZ = since;
                        else if (since > 2)
                            ShowExpected();
                        if (since > nextZ + 2.6f && since > 4 && !Bonding)
                            Finish();
                        break;
                    }
                    case HouseTime.Play:
                        if (throwsLeft >= 0)
                        {
                            Play(dt);
                            break;
                        }

                        foreach (var one in dwellers)
                            if (one.Answer != HouseAnswer.Refused)
                                Thank(one);
                        ShowExpected();
                        if (since > 2.4f && !Bonding)
                            Finish();
                        break;
                    default:
                    {
                        var all = true;
                        foreach (var one in dwellers)
                            all &= one.Pet.Asleep;
                        if (all && !AllAsleep)
                        {
                            AllAsleep = true;
                            ShowExpected();
                            game.TellHouse();
                        }

                        if (AllAsleep && time > nextZ)
                        {
                            nextZ = time + 1.5f;
                            var one = dwellers[random.Next(dwellers.Count)];
                            Rise("Sleep", PetSticker("SleepZs"), one.Pet.At + new Vector2(20, -one.Pet.Tall - 6), 54, 2.6f);
                        }

                        if (since > NapFor)
                            Finish();
                        break;
                    }
                }
            }

            private void Finish()
            {
                Rest();
                Over?.Invoke();
            }

            private static Sprite PetSticker(string art) => Resources.Load<Sprite>("BAIby/Pets/Stickers/" + art);

            // Hearts over a pet that had a good time, once each time.
            private void Thank(Dweller one)
            {
                if (one.Thanked)
                    return;
                one.Thanked = true;
                for (var i = 0; i < 3; i++)
                    Rise("Heart", Art("Heart"), one.Pet.At + new Vector2(random.Next(-34, 35), -one.Pet.Tall * 0.8f), 34, FloatLife, 0.14f * i);
            }

            private void Rise(string objectName, Sprite sprite, Vector2 at, float size, float life, float after = 0)
            {
                if (sprite == null)
                    return;
                var image = Surface(Box(objectName, overhead, Vector2.up, Vector2.up, Vector2.zero, Vector2.zero), Unseen);
                image.sprite = sprite;
                image.preserveAspect = true;
                image.rectTransform.sizeDelta = new Vector2(size, size);
                image.rectTransform.anchoredPosition = new Vector2(at.x, -at.y);
                floating.Add((image.rectTransform, image, Time.unscaledTime + after, random.Next(-14, 15), life));
            }

            private void Float(float dt, float time)
            {
                for (var i = floating.Count - 1; i >= 0; i--)
                {
                    var (rect, image, born, drift, life) = floating[i];
                    var t = (time - born) / life;
                    if (t >= 1)
                    {
                        Destroy(rect.gameObject);
                        floating.RemoveAt(i);
                        continue;
                    }

                    if (t < 0)
                        continue;
                    rect.anchoredPosition += new Vector2(drift, 90 / life) * dt;
                    image.color = new Color(1, 1, 1, Mathf.Clamp01(Mathf.Min(t * 6, 2.4f * (1 - t))));
                    rect.localScale = Vector3.one * Mathf.Lerp(0.6f, 1, Mathf.Clamp01(t * 5));
                }
            }

            private void Draw(Dweller one, float time)
            {
                var pet = one.Pet;
                var body = one.Body.rectTransform;
                one.Body.enabled = pet.Picture != null;
                if (one.Body.sprite != pet.Picture)
                    one.Body.sprite = pet.Picture;
                if (pet.Picture != null)
                {
                    body.pivot = pet.Pivot;
                    body.sizeDelta = pet.Picture.rect.size;
                    body.localScale = new Vector3(pet.Scale.x, pet.Scale.y, 1);
                    body.anchoredPosition = new Vector2(0, pet.Lift);
                    body.localRotation = Quaternion.Euler(0, 0, pet.Tilt);
                    DrawHat(one, pet);
                }

                one.Thing.Foot = pet.At.y;
                one.Thing.Place.anchoredPosition = new Vector2(pet.At.x, -pet.At.y);
                one.Thing.Group.alpha = pet.Alpha;
                Spread(one.Shadow, pet.Long * 0.92f);
                // At least a fingertip; in the pile only the pet itself, so a tap finds the one it lands on.
                one.Touch.sizeDelta = pet.Asleep
                    ? new Vector2(Mathf.Max(84, pet.Long * 0.8f), Mathf.Clamp(pet.Tall * 0.8f, 76, 88))
                    : new Vector2(Mathf.Max(96, pet.Long), Mathf.Max(96, pet.Tall));

                var chosen = game.IsPicked(one.Slot);
                if (one.Chosen != chosen)
                {
                    one.Chosen = chosen;
                    SetArt(one.ThoughtArt, chosen || one.Wants == null ? "Heart" : one.Wants);
                }

                var wants = (one.Wants != null && !game.PickingFriends && !InDuo(one) || chosen) && now == null && !Posing && pet.Alpha > 0.9f;
                if (one.Thought.gameObject.activeSelf != wants)
                    one.Thought.gameObject.SetActive(wants);
                if (wants)
                    one.Thought.anchoredPosition = new Vector2(pet.At.x + 30, -pet.At.y + pet.Tall + 4 + 4 * Mathf.Sin(time * 2.4f + one.Slot));
            }

            // Its hat or its crown, where its head is in this picture.
            private void DrawHat(Dweller one, HousePet pet)
            {
                var head = pet.IsPortrait ? Vector2.Scale(game.petStage.PortraitCrown(pet.Picture) - pet.Pivot, pet.Picture.rect.size) : pet.Head;
                one.Hat.enabled = (one.Crowned || one.Wears != PetHat.None) && head.HasValue && pet.HeadScale > 0;
                if (!one.Hat.enabled)
                    return;
                var size = pet.HeadScale * PetHats.WidthOf(one.Wears);
                var rect = one.Hat.rectTransform;
                rect.anchorMin = rect.anchorMax = pet.Pivot;
                rect.sizeDelta = Vector2.one * size;
                rect.anchoredPosition = head.Value + new Vector2(0, size * PetHats.RiseOf(one.Wears));
            }

            private void Sort()
            {
                var moved = false;
                for (var i = 1; i < things.Count; i++)
                {
                    var thing = things[i];
                    var j = i - 1;
                    while (j >= 0 && things[j].Foot > thing.Foot)
                    {
                        things[j + 1] = things[j];
                        j--;
                    }

                    if (j + 1 == i)
                        continue;
                    things[j + 1] = thing;
                    moved = true;
                }

                if (!moved && actors.childCount == things.Count && sorted == things.Count)
                    return;
                sorted = things.Count;
                for (var i = 0; i < things.Count; i++)
                    things[i].Place.SetSiblingIndex(i);
            }

            private int sorted;
        }
    }
}
