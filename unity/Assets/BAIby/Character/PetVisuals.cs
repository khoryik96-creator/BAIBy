using System.Collections.Generic;
using BAIby.Simulation;
using BAIby.Simulation.Pets;
using Unity.Collections;
using UnityEngine;

namespace BAIby.Character
{
    // Draws one pet in the nursery: its awake and rest poses for the current stage, composited from the
    // species art (base, breed markings, accessory) and recolored with the shared recolor math. Only the
    // shown pet's poses stay in memory: a new look or stage destroys the old textures and sprites, each
    // pose is built when it is first needed, and decoded art is not kept between builds. Missing or
    // broken art logs a warning and shows a calm placeholder shape instead of the pet.
    //
    // The health axis (care slice 7) shows as a small bubble over the pet, the same as the baby's (HealthBubble): a
    // thermometer when it is sick (it rests in its rest pose too), the medicine while it recovers. A shy skill (a setback) turns play (wand or wheel) into a quiet rest instead.
    //
    // A dog (P3) trots on a walk, bounds after the ball, settles in its basket for a rest, and gives a reunion welcome:
    // happy bounces whose number and height grow with the time away (PetReunion).
    //
    // A species whose layout has a habitat (the hamster's cage, P2) stands in it: one layer behind the pet and one in
    // front, drawn at the baby's pose-pixel scale on the room's floor line. Its textures follow the shown species.
    //
    // A fish (P4) swims in its tank: its habitat has a swim height, so the fish floats above the pebbles with a gentle
    // bob and a slow drift, and sinks down to rest among the plants when the lights are off. Following a finger it swims
    // up to the glass (a little bigger, with a happy wiggle), at a sprinkle of food it rises to nibble, and coming back
    // after a while it swims to the glass to say hello (its signature moment). The tank's haze layer, over the fish,
    // shows cloudy water at the strength the room sets (SetWater), and its castle layer stands behind the fish when the
    // fish has the tank castle.
    //
    // A rabbit (P5) sits in its pen (a habitat that stands on the floor). Floor time is a happy hop about, grooming a
    // gentle sway, greens and hay a little nibble. Its signature moment is binkies (PlayBinkies): joyful jumps with a
    // twist in the air, after a hop circuit round the pen once it has learned one. The pen's haze slot is the scattered
    // hay of a missed litter tidy, shown at the strength the room sets (SetMess).
    public sealed class PetVisuals : MonoBehaviour
    {
        private const string Art = "BAIby/Pets/";
        private const float PixelsPerUnit = 100;
        // Enough for the Pet Wish shortlist's cards (19 today) or the breed picker's cards (up to 15 breeds and 5 coats),
        // with Home's cards beside them. Screens that show portraits ask for them again each time they repaint, which
        // keeps theirs the newest, so only pictures no longer on screen are let go.
        private const int CachedPortraits = 48;
        private const float CueDuration = 2.2f;
        private const float NapDuration = 3.6f;

        private readonly List<Object> lookAssets = new List<Object>();
        private readonly List<Object> generatedAssets = new List<Object>();

        // The helpers' machines in the room (HelperMachines).
        private HelperMachines machines;
        // The dream home's gifts in the room (HomeProps).
        private HomeProps homeProps;
        private readonly List<Portrait> portraits = new List<Portrait>();
        private static readonly Rect WholePicture = new Rect(0, 0, 1, 1);
        // Of the portrait built last.
        private Rect portraitBox = WholePicture;
        private float portraitHead = 0.5f;
        private Vector2 portraitCrown;
        private Vector3 portraitEye;
        private readonly Dictionary<Species, PetLayout> layouts = new Dictionary<Species, PetLayout>();
        private readonly HashSet<Species> missingLayouts = new HashSet<Species>();
        private NurseryVisuals room;
        private Transform rig;
        private SpriteRenderer awake;
        private SpriteRenderer rest;
        private SpriteRenderer shade;
        private Sprite placeholder;
        private Texture2D decoder;
        private PetComposer composer;
        // How light each dyed breed's fur is (PaletteDye.FurLight).
        private static readonly Dictionary<PetBreed, double> furLight = new Dictionary<PetBreed, double>();
        // The dyes of the palette coats seen in side view, each with the colours it has mixed so far.
        private static readonly Dictionary<(PetBreed, PetCoat), SideDye> sideDyes = new Dictionary<(PetBreed, PetCoat), SideDye>();
        private string artFolder;
        private readonly Dictionary<string, bool> drawnArt = new Dictionary<string, bool>();
        private Look look;
        private Sprite awakeSprite;
        // Faces from the same eyes (PetEyes), in FaceOrder: closed for a blink, a content squint ("^ ^") while it is
        // stroked or booped, sparkling eyes when it is excited (playing, welcoming you, hopping for joy), a frown when it
        // is grumpy, heavy lids when it is tired, and drooping ones when it is sad.
        private static readonly PetEyes.Face[] FaceOrder =
        {
            PetEyes.Face.Closed, PetEyes.Face.Happy, PetEyes.Face.Excited, PetEyes.Face.Grumpy, PetEyes.Face.Sleepy,
            PetEyes.Face.Sad, PetEyes.Face.Shy, PetEyes.Face.Hurt, PetEyes.Face.Angry, PetEyes.Face.Scared,
        };
        private readonly Sprite[] faceSprites = new Sprite[10];
        // Feelings that come and go (PetFeelings): the stickers on the face, where the face is on the awake pose (its eye
        // boxes and canvas, when known), the health shown, and when a sick pet next winces.
        private PetFeelings feelings;
        // The crown it has earned, and the top of its head on the awake and the lying drawing, in their own units.
        private CrownOnHead crown;
        private Vector2 awakeTop, restTop;
        private PetEyes.Box[] faceEyes;
        private Vector2Int faceCanvas;
        private Vector3 faceSpot;
        private CareCondition condition;
        private float nextWince;
        private Sprite blinkSprite => faceSprites[0];
        private bool drowsy;
        private bool grumpy;
        // The drawings on soft grids (PetBody), so the head, feet and chest can move on their own.
        private PetBody awakeBody;
        private PetBody restBody;
        private Sprite restSprite;
        // Blinks: a drawn pet with known eyes (PetEyes) closes them for a moment every few seconds while awake; a cat
        // stroked gives a slow blink back.
        private static Dictionary<string, PetEyes.Box[]> eyes;
        // The drawn mouths and noses (PetMouths), read once.
        private static Dictionary<string, PetMouths.Spot> mouths;
        private float blinkStart = -100;
        private float blinkLength;
        private float blinkNext;
        private bool blinkTwice;
        private bool awakeFailed;
        private bool restFailed;
        private bool wantsRest;
        private float restBlend;
        // Woken to do a move (StayUp): until then a tired pet stays on its feet, then it lies down again.
        private float wokenUntil;
        // Long enough to get up and finish the longest move (5.8 seconds).
        private const float WokenForMove = 8f;
        private float floorY = -1.62f;
        private float pixelScale = .62f;
        private float visibleWidth = 5f;
        private PetVerb cue;
        private float cueStarted = -100;
        private float arrived = -100;
        // Idle life: every few seconds an awake, settled pet does one small thing on its own (a head tilt, a happy hop,
        // a stretch, a look the other way or a little wander), so the room never feels frozen.
        private enum IdleMove { None, Tilt, Hop, Stretch, Look, Wander }
        private IdleMove idleMove;
        private float idleStarted = -100;
        private float idleNext = 3;
        private float idleSide = 1;
        // Roaming: where the pet stands along the floor (a fraction of the visible width, 0 = its home spot), the walk
        // it is on (from, to, how long), and which way it faces (eased, so a turn squeezes through the middle).
        private float roamX;
        private float roamFrom;
        private float roamTo;
        private float roamTime = 1;
        private float facing = 1;
        private float facingShown = 1;
        // Which way the awake drawing looks (1 right or straight ahead, -1 left), so a walk never goes backwards.
        private float artFacing = 1;
        private float roamDir = 1;
        // Following a finger along the floor (until followUntil), a perk when it notices a touch, a purr when stroked,
        // and a happy hop owed at the end of a walk (a greeting).
        private float followTo;
        private float followUntil = -100;
        private float perkStarted = -100;
        private float purrStarted = -100;
        private bool hopOnArrival;
        // How much it trusts you (the bond tier: 0 acquainted, 1 trusting, 2 best friends). A new pet keeps a little
        // distance: called, it comes part of the way, and follows slowly from further back. Best friends run to you.
        private int trust = 1;
        // How it feels (-1 low: needs going unmet; 1 happy: everything looked after). A low pet droops, moves slowly
        // and sighs; a happy one sways, bounces in its steps and potters about more.
        private float mood;
        private readonly System.Random idleRandom = Dice.New();
        private float reunionStarted = -100;
        private int reunionBounces;
        private float reunionHeight;
        private bool shy;
        private HealthBubble healthBubble;
        // Which side of the pet the bubble is on: -1 its left, 1 its right, between them while it crosses over.
        private float healthSide = -1;
        private readonly List<Object> habitatAssets = new List<Object>();
        private SpriteRenderer habitatBack;
        private SpriteRenderer habitatFront;
        private SpriteRenderer habitatHaze;
        private SpriteRenderer habitatCastle;
        private Species? habitatFor;
        // A fish's tank: the swim height in pose pixels (0 for a pet that stands on the floor), the cloudy water's target
        // strength and shown strength, and when it last swam to the glass to say hello.
        private int swimHeight;
        private float hazeTarget;
        private float hazeShown;
        private float helloStarted = -100;
        // A rabbit's binkies: when they started, how many jumps and whether a hop circuit comes first.
        private float binkyStarted = -100;
        private int binkies;
        private bool binkyCircuit;
        private const float CircuitTime = 1.5f;
        private const float BinkyTime = .55f;
        // A drawn cat's side view (CatWalk, the cat motion collection): its everyday look while awake and left to itself.
        // It walks about, and when it stops it does the little things cats do (a wash, an ear scratch, a stretch, a yawn,
        // a loaf, a belly roll, chasing its tail, zoomies, pouncing on a toy mouse, watching a butterfly, kneading a quilt
        // and napping on it) or just sits a while; the wand brings out the yarn ball. Crossfaded with the front-facing
        // drawing, which comes back for care, a tap, a stroke or a feeling, and now and then to look at you.
        private enum Routine
        {
            None, Groom, Scratch, Stretch, Yawn, Loaf, Play, Nap,
            Pounce, Roll, Knead, TailChase, Zoomies, Butterfly,
            // A dog's activity (DogMotion, the kind in dogKind): moves it like a cat's moment.
            Dog,
        }

        private DogMotion.Kind dogKind;
        // A trick asked for (training or Show me), and when: done as soon as the side view can, or dropped if it cannot soon.
        private PetTrick? pendingTrick;
        private DogMotion.Kind? pendingDogKind; // a dog move asked for by ActOut that no trick draws (a sniff)
        private float pendingTrickAt;
        // How long an asked-for move waits for a feeling or care to finish: a trick briefly, a life-event choice longer
        // (the choice's own happy feeling plays first).
        private float pendingTrickWait = 2f;
        // The tricks the pet knows (PetProfile): a dog does Paw, Beg, Roll over and Sing on its own only once it knows them.
        private readonly HashSet<PetTrick> knownTricks = new HashSet<PetTrick>();
        // How far a dog has walked, in its sheet's pixels, for its walk frames.
        private float dogWalked;
        private DogMotion.Kind lastDogKind = DogMotion.Kind.Walk;
        private CatWalk catWalk;
        private CatMotion catMotion;
        private CatActivity catActivity;
        private CatWalk.Entry motionFor;
        private Routine routine;
        private bool routineBegun;
        private float side;
        private float sideX;
        private float sideHoldUntil = -100;
        private bool sideLeft;
        private Routine lastRoutine;
        private float routineTime;
        private float napUntil;
        // A moment moves the cat about on its own: from an origin on the floor, facing one way (momentLeft).
        private float momentOrigin;
        // A moment on a narrow screen may cover less ground than drawn (MomentAt): its start, and the share kept. Its prop
        // keeps the gap it has to the pet where the pet meets it (momentContact: the mouse under the paws, the ball at the
        // nose), and a butterfly flutters nearer the pet (momentFlight) so it stays on screen.
        private float momentStart, momentSqueeze = 1, momentContact, momentFlight = 1;
        // The least share of its ground a moment may cover: one asked for (a trick, a life-event choice, the ball), and one
        // of its own (a run that would otherwise never fit a phone).
        private const float AskedShare = .34f, OwnShare = .45f;
        // A cat's zoomies when asked for: a phone leaves a grown one about .3 of the run, still better than another trick.
        private const float AskedCatRunShare = .25f;
        // The least a butterfly's flight is drawn nearer the pet.
        private const float LeastFlight = .4f;
        private bool momentLeft;
        private float sideHome;
        private float sideShownX;
        private float playedCue = -100;
        // The prop on the floor (the mouse, the quilt, the butterfly) fades in and out with its moment.
        private string propName;
        private Vector2 propAt;
        private float propWidth;
        private bool propLeft;
        private float propAlpha;
        // How tall the standing side view is against the front drawing's height, when the drawn share is not known.
        private const float SideHeight = .82f;
        // The share of the awake drawing's height the pet takes up (its top over the picture's), 0 until built.
        private float awakeDrawnShare;
        // Where the pet is drawn in its resting picture, as shares of the picture (x from the left, y from the bottom).
        private Rect restDrawn;

        // The pet stands in the nursery's room: on its floor line, drawn at the layout's runtime scale
        // relative to the baby's pose pixels, following the room as the screen changes shape.
        public static PetVisuals Create(NurseryVisuals room)
        {
            var visuals = new GameObject("BAIby Pet").AddComponent<PetVisuals>();
            visuals.room = room;
            if (room != null)
                visuals.transform.SetParent(room.transform, false);
            visuals.Build();
            visuals.gameObject.SetActive(false);
            return visuals;
        }

        // The pose on screen (pixels from the bottom left), for hints that point at the pet; false when none is shown.
        public bool TryGetScreenRect(out Rect rect)
        {
            rect = default;
            var shown = side >= .5f && catWalk != null ? catWalk.Renderer : restBlend >= 0.5f ? rest : awake;
            if (isOut || room == null || shown == null || shown.sprite == null || !gameObject.activeInHierarchy)
                return false;
            var bounds = catWalk != null && shown == catWalk.Renderer && catWalk.IsHd ? catWalk.CellBounds() : shown.bounds;
            var min = room.ToScreen(bounds.min);
            var max = room.ToScreen(bounds.max);
            if (!min.HasValue || !max.HasValue)
                return false;
            rect = Rect.MinMaxRect(min.Value.x, min.Value.y, max.Value.x, max.Value.y);
            return rect.width > 1 && rect.height > 1;
        }

        // The pet's body on screen, tighter than TryGetScreenRect (whose drawing or side-view cell has room around the
        // pet for a leap or a tail): as tall as the pet stands, as wide as its side view's length or about its height;
        // lying down (asleep, poorly), as much of its resting picture as is drawn, which is wider than it is tall.
        public bool TryGetBodyScreenRect(out Rect rect)
        {
            rect = default;
            var shown = side >= .5f && catWalk != null ? catWalk.Renderer : restBlend >= 0.5f ? rest : awake;
            if (isOut || room == null || shown == null || shown.sprite == null || !gameObject.activeInHierarchy)
                return false;
            var sideView = catWalk != null && shown == catWalk.Renderer;
            var bounds = sideView && catWalk.IsHd ? catWalk.CellBounds() : shown.bounds;
            if (!sideView && shown == rest && restDrawn.width > 0 && restDrawn.height > 0)
            {
                // (lying down facing the other way, the drawing is mirrored)
                bool mirrored = rest.transform.lossyScale.x < 0;
                float from = mirrored ? 1 - restDrawn.xMax : restDrawn.xMin, to = mirrored ? 1 - restDrawn.xMin : restDrawn.xMax;
                var low = room.ToScreen(new Vector3(bounds.min.x + bounds.size.x * from,
                    bounds.min.y + bounds.size.y * restDrawn.yMin, 0));
                var high = room.ToScreen(new Vector3(bounds.min.x + bounds.size.x * to,
                    bounds.min.y + bounds.size.y * restDrawn.yMax, 0));
                if (!low.HasValue || !high.HasValue)
                    return false;
                rect = Rect.MinMaxRect(low.Value.x, low.Value.y, high.Value.x, high.Value.y);
                return rect.width > 1 && rect.height > 1;
            }

            float height = Mathf.Min(bounds.size.y, SeatedHeight());
            float width = Mathf.Min(bounds.size.x, sideView && catWalk.Ready
                ? catWalk.StandLength * SideSize() / CatWalk.PixelsPerUnit
                : height * .95f);
            if (height <= 0 || width <= 0)
                return false;
            var min = room.ToScreen(new Vector3(bounds.center.x - width * .5f, bounds.min.y, 0));
            var max = room.ToScreen(new Vector3(bounds.center.x + width * .5f, bounds.min.y + height, 0));
            if (!min.HasValue || !max.HasValue)
                return false;
            rect = Rect.MinMaxRect(min.Value.x, min.Value.y, max.Value.x, max.Value.y);
            return rect.width > 1 && rect.height > 1;
        }

        // How wide the pet is on screen in side view (as long as it stands), for spacing things it will walk up to.
        public bool TryGetSideBodyWidth(out float width)
        {
            width = 0;
            if (isOut || room == null || !SideReady || !gameObject.activeInHierarchy)
                return false;
            float length = catWalk.StandLength * SideSize() / CatWalk.PixelsPerUnit;
            var at = transform.position;
            var a = room.ToScreen(at);
            var b = room.ToScreen(at + new Vector3(length, 0, 0));
            if (!a.HasValue || !b.HasValue)
                return false;
            width = Mathf.Abs(b.Value.x - a.Value.x);
            return width > 1;
        }

        // Which end of the pet its head is at, seen from the side: -1 left, 1 right; 0 while it faces you.
        public int HeadSide => side < .5f || catWalk == null || catWalk.Renderer == null ? 0 : catWalk.Renderer.flipX ? -1 : 1;

        // How high on screen the floor is (pixels from the bottom), for what the interface stands beside the pet.
        public bool TryGetFloorScreenY(out float y)
        {
            var floor = room == null || !gameObject.activeInHierarchy ? (Vector3?)null : room.ToScreen(new Vector3(0, floorY, 0));
            y = floor.HasValue ? floor.Value.y : 0;
            return floor.HasValue;
        }

        private readonly List<Bounds> standing = new List<Bounds>();

        // The screen rectangles of the helper machines standing on the floor (feeder, ball launcher), so the room's
        // overlays (a present) can keep off them.
        public void PropScreenRects(List<Rect> into)
        {
            into.Clear();
            if (room == null || machines == null || !gameObject.activeInHierarchy)
                return;
            standing.Clear();
            machines.AddStanding(standing);
            foreach (var bounds in standing)
            {
                var min = room.ToScreen(bounds.min);
                var max = room.ToScreen(bounds.max);
                if (min.HasValue && max.HasValue)
                    into.Add(Rect.MinMaxRect(min.Value.x, min.Value.y, max.Value.x, max.Value.y));
            }
        }

        // A neighbourhood cat visiting (CatVisitor), or null.
        private CatVisitor visitor;

        // The visiting neighbourhood cat's name while it is here (still loading included), or null.
        public string Visitor => visitor != null && !visitor.Gone ? visitor.Name : null;

        // The visitor has arrived on screen (its sheets are in and it is walking in).
        public bool VisitorShown => visitor != null && visitor.Shown;

        // Asks a neighbourhood cat over to a cat's room: it walks in from the side away from the pet. False when it
        // can't come (not a cat, in a pen, another visitor here, or the pet is not shown).
        public bool Invite(string name, int seed)
        {
            if (isOut || visitor != null || look == null || look.Species != Species.Cat || swimHeight > 0 ||
                (habitatBack != null && habitatBack.enabled) || !isActiveAndEnabled)
                return false;
            visitor = new CatVisitor(this, transform, name, roamX > 0, Time.unscaledTime, seed);
            return true;
        }

        // The visitor heads home now (it walks off if it is in, or never arrives if still on its way).
        public void SendVisitorAway() => visitor?.Leave();

        private void SendVisitorHome()
        {
            visitor?.Clear();
            visitor = null;
        }

        // Whether a screen point is on the visiting cat, with the pet's slack for small fingers.
        public bool IsOnVisitor(Vector2 screen)
        {
            if (visitor == null || !visitor.Shown || room == null || visitor.Renderer.sprite == null)
                return false;
            var bounds = visitor.Renderer.bounds;
            var min = room.ToScreen(bounds.min);
            var max = room.ToScreen(bounds.max);
            if (!min.HasValue || !max.HasValue)
                return false;
            var rect = Rect.MinMaxRect(min.Value.x, min.Value.y, max.Value.x, max.Value.y);
            var pad = Mathf.Max(rect.width, rect.height) * .08f;
            return Rect.MinMaxRect(rect.xMin - pad, rect.yMin - pad, rect.xMax + pad, rect.yMax + pad).Contains(screen);
        }

        // Says hello to the visitor: it answers (a roll, or it stays a little longer).
        public void GreetVisitor() => visitor?.Greet(Time.unscaledTime);

        // Whether a screen point (pixels from the bottom left) is on the pet, with a little slack for small fingers.
        public bool IsOnPet(Vector2 screen)
        {
            if (!TryGetScreenRect(out var rect))
                return false;
            var pad = Mathf.Max(rect.width, rect.height) * .08f;
            return Rect.MinMaxRect(rect.xMin - pad, rect.yMin - pad, rect.xMax + pad, rect.yMax + pad).Contains(screen);
        }

        // Where the middle of the pet's walk about is, as a share of the visible width from the middle of the screen.
        private const float HomeShare = -.02f;
        private float? company;

        // A friend is visiting: the pet sits with it and faces you, with no walks about and no games of its own.
        private bool hosting;

        // How far a fish has swum aside for it (a share of the visible width).
        private float swimAside;

        // Where something begins that the interface stands on the floor beside the pet (its bag, a friend come to visit), as a
        // share of the screen's width from the left; null when there is nothing. The pet keeps to the left of it (a fish as far
        // as its tank goes).
        // `guest`: it comes in while you are in the room, so the pet walks over to make room and then sits with it.
        public void StandLeftOf(float? share, bool guest = false)
        {
            bool comes = share.HasValue && !company.HasValue;
            company = share;
            hosting = guest && share.HasValue;
            // What was there already when the room opened has the pet beside it from the start.
            if (comes && !hosting)
                swimAside = SwimAside();
            if (!comes || hosting || visitor != null || !VisitorEdge(out float edge, out _) || roamX <= edge)
                return;
            roamX = roamFrom = roamTo = Mathf.Max(edge, -WalkRange());
            idleMove = IdleMove.None;
        }

        // Where a fish has to swim to be seen beside it, as far as it stays in sight.
        private float SwimAside()
        {
            if (!company.HasValue || swimHeight <= 0 || visibleWidth <= 0)
                return 0;
            float half = PoseWidth() * pixelScale * (float)RuntimeScale() * .5f / visibleWidth + .035f;
            return Mathf.Clamp(company.Value - half, Mathf.Min(half, .5f), .5f) - .5f;
        }

        // How tall a guest would stand on this floor (pixels), were it a pet of the room: the height of its whole portrait.
        // 0 while the room isn't shown.
        public float GuestHeight(Sprite portrait, Species species, PetStage stage)
        {
            if (portrait == null || room == null || !gameObject.activeInHierarchy)
                return 0;
            var foot = room.ToScreen(new Vector3(0, floorY, 0));
            var scale = LayoutFor(species)?.RuntimeScale(stage) * RoomShare(species, stage) ?? RuntimeScale(stage);
            var head = room.ToScreen(new Vector3(0, floorY + portrait.bounds.size.y * pixelScale * (float)scale, 0));
            return foot.HasValue && head.HasValue ? head.Value.y - foot.Value.y : 0;
        }

        // A tap on the floor: an awake pet that walks about trots over to that spot. False when it can't (asleep, busy,
        // swimming, or in a pen or cage).
        public bool WalkToward(Vector2 screen)
        {
            var now = Time.unscaledTime;
            if (look == null || StaysPut || swimHeight > 0 || (habitatBack != null && habitatBack.enabled) || restBlend > .05f ||
                now - cueStarted < CueDuration || now - binkyStarted < 4f || now - reunionStarted < 2f ||
                !TryGetScreenRect(out var rect) || Screen.width <= 0)
                return false;
            float half = rect.width * .5f / Screen.width;
            float range = Mathf.Clamp(.5f - half - .03f, 0, .34f);
            float to = KeepFromVisitor(Mathf.Clamp(roamX + (screen.x - rect.center.x) / Screen.width, -range, range));
            // A shy pet comes only part of the way.
            if (trust == 0)
                to = roamX + (to - roamX) * .55f;
            if (Mathf.Abs(to - roamX) < .03f)
                return false;
            roamFrom = roamX;
            roamTo = to;
            roamDir = to > roamX ? 1 : -1;
            facing = roamDir * artFacing;
            // Called over, it hurries (a best friend most of all, with a happy hop when it gets there).
            roamTime = Mathf.Clamp(Mathf.Abs(to - roamX) / (Gait().Speed * Eagerness), .4f, 3.5f);
            idleMove = IdleMove.Wander;
            idleStarted = now;
            hopOnArrival = trust == 2;
            return true;
        }

        // It notices a touch: turns to look that way (when the touch is well to one side) and perks up.
        public void LookToward(Vector2 screen)
        {
            if (look == null || restBlend > .05f || !TryGetScreenRect(out var rect))
                return;
            perkStarted = Time.unscaledTime;
            // (one that sits still doesn't flip over to the other side)
            if (SitsStill || swimHeight > 0 || Mathf.Abs(screen.x - rect.center.x) < rect.width * .3f)
                return;
            roamDir = screen.x > rect.center.x ? 1 : -1;
            facing = roamDir * artFacing;
        }

        // Called each frame while a finger is held and dragged on the floor: it trots after it.
        public void Follow(Vector2 screen)
        {
            if (look == null || StaysPut || !TryGetScreenRect(out var rect) || Screen.width <= 0)
                return;
            float half = rect.width * .5f / Screen.width;
            float range = Mathf.Clamp(.5f - half - .03f, 0, .34f);
            followTo = Mathf.Clamp(roamX + (screen.x - rect.center.x) / Screen.width, -range, range);
            followUntil = Time.unscaledTime + .25f;
        }

        // Cats and dogs have drawings of all they do (CatWalk). The one of them sitting and facing you only breathes, blinks and
        // gives a little under a finger: rocked, hopped or slid along the floor, it looks like a paper cut-out.
        private bool SitsStill => look != null && (look.Species == Species.Cat || look.Species == Species.Dog);
        // So until its drawings are in, it stays where it is.
        private bool StaysPut => SitsStill && !SideReady;

        // Awake and not in the middle of a care's little scene: free to be coached or called.
        public bool IsFree => look != null && restBlend < .05f && Time.unscaledTime - cueStarted >= CueDuration && !IsAnswering;

        // Being stroked: a contented purr (a soft shiver and a lean into the hand).
        public void Purr() => purrStarted = Time.unscaledTime;

        public int Trust => trust;

        public void SetTrust(int tier) => trust = Mathf.Clamp(tier, 0, 2);

        public void SetMood(float value) => mood = Mathf.Clamp(value, -1, 1);

        // Tired but not yet asleep: heavy lids, and now and then the head nods as it dozes off.
        public void SetDrowsy(bool value) => drowsy = value;

        // Cross (fussy, or put out): a frown, with brows drawn down.
        public void SetGrumpy(bool value) => grumpy = value;

        // Shows the helpers' machines in the room (those switched on), with the feeder's stock of capacity portions.
        public void SetHelpers(bool feeder, bool play, bool tidy, bool rest, int stock, int capacity) =>
            machines?.Set(feeder, play, tidy, rest, stock, capacity);

        // Shows a prop for each of the dream home's areas built (the first `built` in building order).
        public void SetHomeProps(int built) => homeProps?.Set(built);

        public void SetKnownTricks(IEnumerable<PetTrick> tricks)
        {
            knownTricks.Clear();
            if (tricks != null)
                knownTricks.UnionWith(tricks);
        }

        // A tired or napping pet wakes and stays on its feet for a while. A sick one stays in bed.
        public void StayUp(float seconds = 1f)
        {
            if (condition != CareCondition.Sick)
                wokenUntil = Mathf.Max(wokenUntil, Time.unscaledTime + seconds);
        }

        // Does a trick's move now, in side view; a sleeping pet wakes for it. False when the pet has no side view to do it
        // in (its drawings are not in yet, or it is not a dog or cat) or is sick.
        public bool PerformTrick(PetTrick trick)
        {
            if (!SideReady || condition == CareCondition.Sick)
                return false;
            pendingDogKind = null;
            QueueMove(trick, 2f);
            return true;
        }

        // A life-event choice, acted out: a move that fits the trait it builds (a pounce for playful, kneading for
        // gentle, a curious sniff or bat); a sleeping pet wakes for it. False when there is no side view to do it in, or it
        // is sick.
        public bool ActOut(Trait trait)
        {
            // Its side view may still be loading (a choice made as the room opens): the move waits for it a little.
            if (catWalk == null || condition == CareCondition.Sick || look == null ||
                look.Species != Species.Cat && look.Species != Species.Dog)
                return false;
            if (look.Species == Species.Dog)
            {
                pendingDogKind = trait switch
                {
                    Trait.Playful => DogMotion.Kind.Zoomies,
                    Trait.Gentle => DogMotion.Kind.Roll,
                    Trait.Friendly => DogMotion.Kind.Paw,
                    Trait.Curious => DogMotion.Kind.Sniff,
                    _ => DogMotion.Kind.Play,
                };
                return ActOutTrick(PetTrick.DogSit);
            }

            return ActOutTrick(trait switch
            {
                Trait.Playful => PetTrick.CatPounce,
                Trait.Gentle => PetTrick.CatKnead,
                Trait.Friendly => PetTrick.CatRoll,
                Trait.Curious => PetTrick.CatCatch,
                _ => PetTrick.CatZoomies,
            });
        }

        private bool ActOutTrick(PetTrick trick)
        {
            QueueMove(trick, SideReady ? 6f : 12f);
            return true;
        }

        // The move UpdateSideView starts as soon as the pet is free; it is dropped after wait seconds. The pet is woken for it.
        private void QueueMove(PetTrick trick, float wait)
        {
            pendingTrick = trick;
            pendingTrickAt = Time.unscaledTime;
            pendingTrickWait = wait;
            StayUp(Mathf.Max(wait, WokenForMove));
            // A wand or ball game it slept through is over: woken, it does this move, not that one.
            playedCue = cueStarted;
            idleMove = IdleMove.None;
            hopOnArrival = false;
        }

        private float Low => Mathf.Max(0, -mood);
        private float Glad => Mathf.Max(0, mood);

        // Speed when called or following, by trust.
        private float Eagerness => trust == 0 ? .85f : trust == 2 ? 2.2f : 1.6f;

        // Opening its room: it comes over to its spot and gives a happy hop when it gets there.
        public void Greet()
        {
            hopOnArrival = false;
            // One with a present from a trip on greets you where it is, with the present on show.
            if (ShowsOff)
                FaceYou();
            // A shy pet only looks up, blushing; others come over, and a best friend bounces when it arrives.
            if (trust == 0)
            {
                perkStarted = Time.unscaledTime;
                Feel(PetFeeling.Shy);
                return;
            }

            if (!ShowsOff && Mathf.Abs(roamX) > .06f && WalkTowardSpot(0))
                hopOnArrival = true;
            else
                boopStarted = Time.unscaledTime;
        }

        // Turns round to you and stays so for a few seconds: what it wears is not drawn in its side view.
        public void FaceYou()
        {
            EndRoutine();
            idleMove = IdleMove.None;
            sideHoldUntil = -100;
            idleNext = Mathf.Max(idleNext, Time.unscaledTime + ShowsFor());
        }

        private bool WalkTowardSpot(float spot)
        {
            var now = Time.unscaledTime;
            if (look == null || StaysPut || swimHeight > 0 || (habitatBack != null && habitatBack.enabled) || restBlend > .05f)
                return false;
            roamFrom = roamX;
            roamTo = spot;
            roamDir = spot > roamX ? 1 : -1;
            facing = roamDir * artFacing;
            roamTime = Mathf.Clamp(Mathf.Abs(spot - roamX) / (Gait().Speed * Eagerness), .4f, 3.5f);
            idleMove = IdleMove.Wander;
            idleStarted = now;
            return true;
        }

        public void SetShown(bool shown)
        {
            if (gameObject.activeSelf != shown)
                gameObject.SetActive(shown);
        }

        // On a trip: its room stays as it is, with its pen, cage or tank and the things that stand in it, but nothing of the pet
        // is there to be seen or touched.
        private bool isOut;

        public bool IsOut => isOut;

        public void SetOut(bool gone)
        {
            if (isOut == gone)
                return;
            isOut = gone;
            rig.gameObject.SetActive(!gone);
            healthBubble.Root.gameObject.SetActive(!gone);
            // Back again, it is in the middle of its room.
            roamX = roamFrom = roamTo = 0;
            idleMove = IdleMove.None;
            if (!gone)
                return;
            shade.enabled = false;
            feelings.Clear();
            reactions.End();
            DropQueuedMove();
            EndRoutine();
            side = 0;
            HideSideView();
            SendVisitorHome();
        }

        // Shows a pet's look at a stage. resting shows the rest pose (napping or sleepy). Building happens
        // here and in Update, only for the poses that are about to be visible.
        // fur: how grown out a cat's or dog's coat is (CoatCare); a grown-out coat is drawn with tufts round the pose.
        public void Show(PetAppearance appearance, PetCatalog catalog, PetStage stage, bool resting,
            CoatState fur = CoatState.Neat)
        {
            if (appearance == null || catalog == null)
                return;

            crown?.Put(appearance.Hat);
            var next = Look.Of(appearance, catalog, stage, fur);
            if (habitatFor != next.Species)
                ShowHabitat(next.Species);
            // The tank castle is a layer of the tank, behind the fish, shown while the fish has it.
            if (habitatCastle != null)
                habitatCastle.enabled = habitatCastle.sprite != null && next.Accessory == PetAccessory.TankCastle;
            if (look == null || !look.Equals(next))
            {
                var grewUp = look != null && look.SameLook(next) && look.Stage != next.Stage;
                // Ends the last look's routine first: a moment leaves the cat where it showed, unless a new pet resets it.
                EndRoutine();
                if (look == null || look.Species != next.Species || look.Breed != next.Breed || look.Coat != next.Coat)
                {
                    roamX = roamFrom = roamTo = 0;
                    facing = facingShown = 1;
                    wokenUntil = 0;
                    // A visiting cat came to see the last pet.
                    SendVisitorHome();
                }
                DiscardLook();
                look = next;
                if (grewUp)
                    arrived = Time.unscaledTime;
                // New clothes or a trim while it is up for a trick: it stays up.
                restBlend = resting && Time.unscaledTime >= wokenUntil ? 1 : 0;
                catWalk?.Want(MotionOf(next, next.Stage, next.Fur));
                reactionPictures?.Want(CatReactionPack.Has(next.Breed) ? CatReactionPack.FileOf(next.Breed, next.Fur) : null);
                side = 0;
            }

            wantsRest = resting;
            EnsureSprites();
        }

        // Clears what belongs to the pet in a room (its health bubble, mess, a cue or a celebration in progress), for
        // the places that show a pet outside its room: the breed picker, rescue meetings and the certificate.
        public void ResetState()
        {
            SetOut(false);
            SetCondition(CareCondition.Well, false);
            SetCrown(false);
            hazeTarget = hazeShown = 0;
            cueStarted = reunionStarted = binkyStarted = helloStarted = -100;
            binkies = 0;
            reunionBounces = 0;
            // Another pet's feelings never carry over to a pet being met or signed for.
            mood = 0;
            trust = 0;
            drowsy = grumpy = false;
            feelings?.Clear();
            reactions?.End();
            // Nor does a move asked of another pet (a trick, a life-event choice still waiting).
            pendingTrick = null;
            pendingDogKind = null;
            wokenUntil = 0;
        }

        // Puts it in the middle of the floor, sitting: another page shows it next, closer up.
        public void ToMiddle()
        {
            if (look == null)
                return;
            EndRoutine();
            idleMove = IdleMove.None;
            roamX = roamFrom = roamTo = 0;
            side = 0;
            if (catWalk != null)
                HideSideView();
        }

        // Whether it wears the crown it has earned; a `fresh` one comes down onto its head.
        public void SetCrown(bool worn, bool fresh = false) => crown?.Wear(worn, fresh, Time.unscaledTime);

        // A feeling for a moment: shy, hurt, sore, angry, scared or unsure (PetFeelings), on its face and in its body.
        public void Feel(PetFeeling feeling, float seconds = 2.4f) => feelings?.Feel(feeling, Time.unscaledTime, seconds);

        public PetFeeling Feeling => feelings == null || feelings.Age(Time.unscaledTime) < 0 ? PetFeeling.None : feelings.Feeling;

        // The health condition shown (SetCondition).
        public CareCondition Condition => condition;

        // Lying down or asleep (a tap then startles it).
        public bool Resting => restBlend > .5f;

        // Doing something in side view (a move of its own, a trick, the ball) or about to (a trick asked for).
        public bool BusyWithMove => routine != Routine.None || pendingTrick.HasValue;

        // The health condition's bubble, and whether the newest skill is shy (play shows a quiet rest).
        public void SetCondition(CareCondition health, bool shySkill)
        {
            shy = shySkill;
            if (health != condition)
                nextWince = Time.unscaledTime + 3;
            condition = health;
            // Sick, it goes to bed at once, whatever it was up for.
            if (health == CareCondition.Sick)
            {
                wokenUntil = 0;
                DropQueuedMove();
            }

            healthBubble.Show(health == CareCondition.Sick ? 1 : 0,
                health == CareCondition.Recovering ? 1 : 0);
        }

        // A short body cue for a care action. A nap blends into the rest pose for a while.
        public void PlayCue(PetVerb verb)
        {
            cue = verb;
            cueStarted = Time.unscaledTime;
            // Looking after a cross cat makes up with it: it breaks off its swats and calms down.
            if (AngryCat)
            {
                reactions.Stop(cueStarted);
                feelings.EndBy(cueStarted + .4f);
            }

            // Put to bed just after a trick (or a shy pet's quiet rest): it lies down now, not when its wake (StayUp) is over.
            // A game while it is still up from one keeps it up until the game starts, then to its end (UpdateSideView).
            if (LiesDownFor(verb))
                wokenUntil = 0;
            else if (IsPlay(verb) && cueStarted < wokenUntil)
                StayUp(WokenForMove);
            // A pet that doesn't know you yet is shy about a stroke or a cuddle, though it likes it.
            if ((verb == PetVerb.Pet || verb == PetVerb.GentleHold) && trust == 0)
                Feel(PetFeeling.Shy);
            // A stroked cat answers with a slow blink: a cat's "I trust you".
            if (verb == PetVerb.Pet && look != null && look.Species == Species.Cat)
                StartBlink(cueStarted + .45f, .75f, false);
        }

        private static bool IsPlay(PetVerb verb) => verb == PetVerb.Wand || verb == PetVerb.Wheel || verb == PetVerb.Walk ||
            verb == PetVerb.Fetch || verb == PetVerb.FollowFinger || verb == PetVerb.FloorTime;

        // A nap, or play with a shy pet: it answers the wand, the wheel, a walk, fetch or a finger with a quiet rest instead.
        private bool LiesDownFor(PetVerb verb) => verb == PetVerb.Nap || verb == PetVerb.Rest || shy && IsPlay(verb);

        // A cat's slow blink ("I trust you"), for a few gentle strokes.
        public void SlowBlink()
        {
            if (look != null && look.Species == Species.Cat && Time.unscaledTime - blinkStart > 2f)
                StartBlink(Time.unscaledTime + .2f, .75f, false);
        }

        private void StartBlink(float start, float length, bool twice)
        {
            blinkStart = start;
            blinkLength = length;
            blinkTwice = twice;
            blinkNext = start + length + 2.2f + (float)idleRandom.NextDouble() * 3.8f;
        }

        // Swaps in the eyes-closed pose for a blink (or two in a row), only while the pet is awake; between blinks, the
        // happy or sleepy face when it feels that way.
        private void UpdateBlink(float now, float resting, bool content, bool excited)
        {
            if (awakeSprite == null)
                return;
            if (blinkSprite != null && now >= blinkNext && resting < .05f)
                StartBlink(now, .13f, idleRandom.Next(4) == 0);
            float t = now - blinkStart;
            bool closedNow = blinkSprite != null && resting < .05f &&
                ((t >= 0 && t < blinkLength) || (blinkTwice && t >= blinkLength + .12f && t < blinkLength * 2 + .12f));
            // A feeling of the moment shows first (hurt, scared and angry even over a blink), then a blink, then joy,
            // a frown, tiredness, and sadness.
            var moment = FeelingFace(Feeling);
            var feel = moment.HasValue && Feeling != PetFeeling.Shy ? moment
                : closedNow ? PetEyes.Face.Closed
                : moment.HasValue ? moment
                : content ? PetEyes.Face.Happy
                : excited ? PetEyes.Face.Excited
                : grumpy ? PetEyes.Face.Grumpy
                : drowsy ? PetEyes.Face.Sleepy
                : Low > .45f ? PetEyes.Face.Sad
                : (PetEyes.Face?)null;
            faceNow = feel is PetEyes.Face face ? System.Array.IndexOf(FaceOrder, face) : -1;
            var shown = faceNow >= 0 && faceSprites[faceNow] is Sprite drawn ? drawn : awakeSprite;
            if (awake.sprite != shown)
                awake.sprite = shown;
        }

        private static PetEyes.Face? FeelingFace(PetFeeling feeling)
        {
            switch (feeling)
            {
                // Shy and pleased (a liked hello, a first stroke): a happy squint under the blush. The lowered shy lids
                // read as unimpressed on most breeds.
                case PetFeeling.Shy: return PetEyes.Face.Happy;
                case PetFeeling.Hurt:
                case PetFeeling.Sore: return PetEyes.Face.Hurt;
                case PetFeeling.Angry: return PetEyes.Face.Angry;
                case PetFeeling.Scared: return PetEyes.Face.Scared;
                default: return null;
            }
        }

        // Where the face is on the awake pose, in the artwork's own units from its bottom middle: the middle between the
        // eyes and the span between them. Without known eyes, a guess from the pose's size.
        private (Vector2 Face, float Span) FaceSpot()
        {
            var sprite = awakeSprite;
            if (sprite == null)
                return (new Vector2(0, 1.5f), .3f);
            float width = sprite.rect.width, height = sprite.rect.height, ppu = sprite.pixelsPerUnit;
            if (faceEyes != null && faceEyes.Length >= 2 && faceCanvas.x > 0)
            {
                var scale = width / faceCanvas.x;
                float lx = (faceEyes[0].Left + faceEyes[0].Right) / 2f, rx = (faceEyes[1].Left + faceEyes[1].Right) / 2f;
                float y = (faceEyes[0].Top + faceEyes[0].Bottom + faceEyes[1].Top + faceEyes[1].Bottom) / 4f;
                var mid = new Vector2(((lx + rx) / 2f - faceCanvas.x / 2f) * scale, (faceCanvas.y - y) * scale) / ppu;
                return (mid, Mathf.Max(8, Mathf.Abs(rx - lx)) * scale / ppu);
            }

            if (faceSpot.z > 0 && faceCanvas.x > 0)
            {
                var scale = width / faceCanvas.x;
                return (new Vector2((faceSpot.x - faceCanvas.x / 2f) * scale, (faceCanvas.y - faceSpot.y) * scale) / ppu,
                    faceSpot.z * scale / ppu);
            }

            return (new Vector2(0, height * .7f / ppu), width * .16f / ppu);
        }

        // Where a fish's face is, for the feeling stickers only: fish have no line in Eyes.txt (no eyelids) and, drawn
        // side on, show one eye, so this is that eye in image pixels from the top-left and a span to suit its symbols.
        private static readonly Dictionary<string, Vector3> StickerFaces = new Dictionary<string, Vector3>
        {
            ["Fish/Angelfish/YoungAwake"] = new Vector3(334, 182, 77),
            ["Fish/Angelfish/GrownAwake"] = new Vector3(398, 189, 55),
            ["Fish/Betta/YoungAwake"] = new Vector3(364, 244, 77),
            ["Fish/Betta/GrownAwake"] = new Vector3(478, 191, 72),
            ["Fish/Clownfish/YoungAwake"] = new Vector3(352, 272, 77),
            ["Fish/Clownfish/GrownAwake"] = new Vector3(473, 247, 72),
            ["Fish/Discus/YoungAwake"] = new Vector3(351, 227, 80),
            ["Fish/Discus/GrownAwake"] = new Vector3(449, 207, 80),
            ["Fish/Goldfish/YoungAwake"] = new Vector3(353, 259, 77),
            ["Fish/Goldfish/GrownAwake"] = new Vector3(477, 244, 72),
            ["Fish/Guppy/YoungAwake"] = new Vector3(354, 272, 72),
            ["Fish/Guppy/GrownAwake"] = new Vector3(478, 258, 60),
            ["Fish/Koi/YoungAwake"] = new Vector3(350, 271, 75),
            ["Fish/Koi/GrownAwake"] = new Vector3(468, 251, 72),
            ["Fish/NeonTetraSchool/YoungAwake"] = new Vector3(447, 167, 48),
            ["Fish/NeonTetraSchool/GrownAwake"] = new Vector3(493, 175, 48),
        };

        // The eye boxes for a drawn pose, or null when its eyes are not known (it then never blinks).
        private static PetEyes.Box[] EyesOf(Look key, string pose)
        {
            if (eyes == null)
            {
                var asset = Resources.Load<TextAsset>(PetEyes.Path);
                try
                {
                    eyes = PetEyes.Parse(asset != null ? asset.text : null);
                }
                catch (System.FormatException exception)
                {
                    Debug.LogWarning("Pet eyes could not be read, so pets will not blink: " + exception.Message);
                    eyes = new Dictionary<string, PetEyes.Box[]>();
                }
                finally
                {
                    if (asset != null)
                        Resources.UnloadAsset(asset);
                }
            }

            return Measured(eyes, key, pose, out var box) ? box : null;
        }

        // The drawn mouth and nose for a pose (PetMouths), or null when they are not known (its faces then keep the
        // drawn smile).
        private static PetMouths.Spot? MouthOf(Look key, string pose)
        {
            if (mouths == null)
            {
                var asset = Resources.Load<TextAsset>(PetMouths.Path);
                try
                {
                    mouths = PetMouths.Parse(asset != null ? asset.text : null);
                }
                catch (System.FormatException exception)
                {
                    Debug.LogWarning("Pet mouths could not be read, so faces keep the drawn smile: " + exception.Message);
                    mouths = new Dictionary<string, PetMouths.Spot>();
                }
                finally
                {
                    if (asset != null)
                        Resources.UnloadAsset(asset);
                }
            }

            return Measured(mouths, key, pose, out var spot) ? spot : (PetMouths.Spot?)null;
        }

        // What a list of faces has for a pose, the closest first: the grown-out coat's own drawing
        // ("Species/Breed/Coat/Fur/Pose", where it was drawn a little elsewhere), one coat ("Species/Breed/Coat/Pose", for the
        // street cats, each drawn as a different cat), or the breed ("Species/Breed/Pose").
        private static bool Measured<T>(Dictionary<string, T> faces, Look key, string pose, out T found)
        {
            var species = key.Species.ToString();
            var coat = key.Breed + "/" + key.DrawnCoat;
            return key.Fur != CoatState.Neat && faces.TryGetValue(PetEyes.Key(species, coat + "/" + key.Fur, pose), out found) ||
                faces.TryGetValue(PetEyes.Key(species, coat, pose), out found) ||
                faces.TryGetValue(PetEyes.Key(species, key.Breed.ToString(), pose), out found);
        }

        // A little "new arrival" pop, for adoption and the breed picker.
        public void PlayArrival() => arrived = Time.unscaledTime;

        // A cat that was tapped too often is cross for a moment and answers each tap (CatReactions), harder each time: it swats
        // sitting down, stands up to swat, pounces, or wiggles and dashes at you. It begins with a swat or a bite (CatTap.Answer),
        // with the other one of the two every other time, and goes on from there.
        private static readonly CatReaction[] CrossAnswers =
        {
            CatReaction.SeatedTriple, CatReaction.StandingSix, CatReaction.HighPounce, CatReaction.WiggleDash,
        };
        private CatReactionShow reactions;
        // The answers of the breeds that GPT painted by hand.
        private CatReactionPictures reactionPictures;
        private int nextAnswer, swatMoods, biteMoods;
        // The seconds it is still cross after an answer: a tap then gets the next one.
        private const float StaysCross = 1.2f;
        // An answer needs room: a cat this far from the middle (a share of the visible width) gives it towards the middle.
        private const float AnswerRoom = .12f;

        private bool AngryCat => look != null && look.Species == Species.Cat && Feeling == PetFeeling.Angry;

        // A cat is in the middle of an answer: it minds nothing else on the screen...
        public bool IsAnswering => reactions != null && reactions.Playing;
        // ...until it sits down again: a tap on it then gets the next one.
        public bool AnswersAgain => reactions != null && reactions.Ending(Time.unscaledTime);

        // Tapped a few times in a row, a cat may soon have had enough: its answers are made ready meanwhile.
        public void ExpectAnswer()
        {
            if (look != null && look.Species == Species.Cat)
                reactions.Expect(FindReactionCat);
        }

        // Tapped too often: the cat gets cross, and answers this tap and the next ones with swats, or bites first.
        public void Annoy(bool bites)
        {
            nextAnswer = bites ? 2 + biteMoods++ % 2 : swatMoods++ % 2;
            Feel(PetFeeling.Angry, 2.6f);
        }

        // Whether a cross cat takes the tap; anyone else gets an ordinary one. `bite`: when it answers with a bite, how many
        // seconds it takes until it has you, else null.
        public bool TrySwat(Vector2 tap, out float? bite)
        {
            bite = null;
            if (!AngryCat)
                return false;
            if (IsAnswering && !AnswersAgain || wantsRest || restBlend >= .05f)
                return true;
            var answer = CrossAnswers[nextAnswer];
            float wait = 0;
            if (IsAnswering)
            {
                wait = reactions.Follow(answer, Time.unscaledTime);
                Feel(PetFeeling.Angry, wait + CatReactions.Whole(answer) + StaysCross);
            }
            else if (!Answer(answer, TryGetScreenRect(out var rect) && tap.x < rect.center.x))
            {
                return true;
            }

            nextAnswer = (nextAnswer + 1) % CrossAnswers.Length;
            if (answer == CatReaction.HighPounce || answer == CatReaction.WiggleDash)
                bite = wait + CatReactions.Hits(answer)[0];
            return true;
        }

        // Too grumpy to play: it swats the wand away. False when it cannot (it is resting, or not a cat).
        public bool SwatAway()
        {
            if (look == null || look.Species != Species.Cat || wantsRest || restBlend >= .05f)
                return false;
            return reactions.Playing || Answer(CatReaction.SeatedTriple, idleRandom.Next(2) == 0);
        }

        private bool Answer(CatReaction answer, bool toTheLeft)
        {
            boopStarted = perkStarted = purrStarted = followUntil = -100;
            idleMove = IdleMove.None;
            hopOnArrival = false;
            EndRoutine();
            if (Mathf.Abs(roamX) > AnswerRoom)
                toTheLeft = roamX > 0;
            ExpectAnswer();
            // The drawings go to the left; the pet may be turned round (or just be turning: then it is round at once).
            facingShown = facing;
            if (!reactions.Play(answer, Time.unscaledTime, toTheLeft == facing < 0))
                return false;
            Feel(PetFeeling.Angry, CatReactions.Whole(answer) + StaysCross);
            return true;
        }

        // Where the cats' faces lie in their portraits (CatReactionFaces), read once.
        private static Dictionary<string, CatReactionFace.Marks> reactionFaces;

        private static Dictionary<string, CatReactionFace.Marks> ReactionFaces()
        {
            if (reactionFaces != null)
                return reactionFaces;
            var asset = Resources.Load<TextAsset>(CatReactionFaces.Path);
            try
            {
                reactionFaces = CatReactionFaces.Parse(asset != null ? asset.text : null);
            }
            catch (System.FormatException exception)
            {
                Debug.LogWarning("The cats' faces could not be read, so cross cats only look cross: " + exception.Message);
                reactionFaces = new Dictionary<string, CatReactionFace.Marks>();
            }
            finally
            {
                if (asset != null)
                    Resources.UnloadAsset(asset);
            }

            return reactionFaces;
        }

        // The cat in the room for its answers: its portrait without anything on, what it wears, and its colours; or the pictures
        // of it, once they have come.
        private CatReactionShow.Cat FindReactionCat()
        {
            var layout = LayoutFor(look.Species);
            if (layout == null || !HasDrawnArt(look))
                return null;
            try
            {
                var pose = PetLayout.PoseName(look.Stage, false);
                var pixels = PaintPose(look.Undressed, layout, pose, false, true, out var width, out var height, out _, out var drawnFur);
                var design = look.Breed == PetBreed.StreetCat ? StreetCats.MotionId(look.DrawnCoat) : look.Breed + "/" + look.DrawnCoat;
                // (a coat without a grown-out drawing is the trimmed one, with a fringe that the reactions draw themselves)
                var key = CatReactionFaces.Key(design, drawnFur ? look.Fur : CoatState.Neat, look.Stage);
                System.Func<Tint, Tint> dye = null;
                if (look.IsDyed)
                {
                    var colour = PetPalette.FallbackCoat(look.Coat);
                    var light = FurLight(look);
                    dye = tint =>
                    {
                        var (r, g, b) = PaletteDye.Dyed(tint.R, tint.G, tint.B, look.Breed, colour, light);
                        return new Tint(r, g, b, tint.A);
                    };
                }

                if (!ReactionFaces().TryGetValue(key, out var marks))
                    return null;
                var grown = look.Stage != PetStage.Young;
                if (CatReactionPack.Has(look.Breed))
                    return reactionPictures.Pack == null ? null : new CatReactionShow.Cat
                    {
                        Width = width, Height = height, Young = !grown, Marks = marks, Pack = reactionPictures.Pack,
                        PackCoat = look.DrawnCoat.ToString(), PackDye = dye,
                    };
                var colours = CatReactionLook.For(design, dye);
                if (colours == null)
                    return null;
                return new CatReactionShow.Cat
                {
                    Portrait = pixels, Worn = WornAlone(look, layout, pose, pixels, width, height), Width = width, Height = height,
                    Coat = (int)look.Fur, Young = !grown, Look = colours, Marks = marks,
                    Angry = colours.Body.Drawn && grown ? ReadArt("BAIby/CatMotion/Oyen", width, height) : null,
                };
            }
            finally
            {
                ReleaseBuildScratch();
            }
        }

        // Tapped too often, but this cat likes it: it bats its yarn ball with you, the same side-view play as the wand
        // (the wand's cue also keeps it from wandering off meanwhile). False when it can't (no side view, resting, shy
        // or cross), so the caller falls back to a happy hop.
        public bool PlayWithYou()
        {
            if (look == null || look.Species != Species.Cat || !SideReady || catActivity == null || restBlend > .05f ||
                wantsRest || shy || AngryCat)
                return false;
            boopStarted = perkStarted = -100;
            idleMove = IdleMove.None;
            PlayCue(PetVerb.Wand);
            return true;
        }

        // A tap on the pet: a happy hop with a little head tilt; a cat or dog gives under the finger with its eyes closed (cosmetic).
        private float boopStarted = -100;

        public void Boop()
        {
            if (AngryCat)
                return;
            boopStarted = Time.unscaledTime;
            // Woken by a tap: a startled jump.
            if (restBlend > .6f && Feeling == PetFeeling.None)
                Feel(PetFeeling.Scared, 1.8f);
        }

        // How cloudy a fish's water looks, 0 (clear) to 1 (the haze layer at full strength). It eases in and out.
        public void SetWater(float cloudiness) => SetMess(cloudiness);

        // How strongly the habitat's haze layer shows, 0 to 1: a fish's cloudy water or a rabbit's scattered hay. It eases
        // in and out.
        public void SetMess(float strength) => hazeTarget = Mathf.Clamp01(strength);

        // A rabbit's binkies (P5): `count` joyful jump-twists, after a happy lap of the pen when `circuit` is set.
        public void PlayBinkies(int count, bool circuit)
        {
            binkies = Mathf.Max(0, count);
            binkyCircuit = circuit && binkies > 0;
            binkyStarted = Time.unscaledTime;
        }

        // A fish's hello: it swims up to the glass and back (its signature moment).
        public void PlaySwimToGlass() => helloStarted = Time.unscaledTime;

        // A dog's welcome home: `bounces` happy hops `height` pose-heights high (more and higher the longer the time away). A cat
        // or a dog has drawings for it: the dog's hello, and a cat rolls over for you, as soon as they are in.
        public void PlayReunion(int bounces, float height)
        {
            if (SitsStill && !ShowsOff && condition != CareCondition.Sick)
            {
                pendingDogKind = null;
                QueueMove(look.Species == Species.Dog ? PetTrick.DogSit : PetTrick.CatRoll, 6f);
            }

            reunionBounces = Mathf.Max(0, bounces);
            reunionHeight = Mathf.Max(0, height);
            reunionStarted = Time.unscaledTime;
        }

        // A portrait for a Home card: the awake pose of that look and stage at half size. Kept for the
        // few cards on Home and freed by ReleasePortraits. Null when the art could not be built. A journal
        // photo of a nap or a poorly day uses the rest pose. `large`: at full size, for a pet as big on screen as the one in
        // its room.
        public Sprite PortraitFor(PetAppearance appearance, PetCatalog catalog, PetStage stage, bool resting = false, bool large = false) =>
            PortraitWith(appearance, catalog, stage, resting, large, null);

        // Whether that portrait is there already, so asking for it costs nothing.
        public bool HasPortrait(PetAppearance appearance, PetCatalog catalog, PetStage stage)
        {
            if (appearance == null || catalog == null)
                return true;
            var key = Look.Of(appearance, catalog, stage);
            return portraits.Exists(kept => kept.Key.Equals(key) && !kept.Resting && !kept.Large && kept.Face == null);
        }

        // The same with the face it makes on a family photo.
        public Sprite PortraitFor(PetAppearance appearance, PetCatalog catalog, PetStage stage, PhotoFace face) =>
            PortraitWith(appearance, catalog, stage, face == PhotoFace.Asleep, false, face == PhotoFace.Wow ? PetEyes.Face.Excited
                : face == PhotoFace.Blink ? PetEyes.Face.Closed : (PetEyes.Face?)null);

        private Sprite PortraitWith(PetAppearance appearance, PetCatalog catalog, PetStage stage, bool resting, bool large, PetEyes.Face? face)
        {
            if (appearance == null || catalog == null)
                return null;

            var key = Look.Of(appearance, catalog, stage);
            for (int i = 0; i < portraits.Count; i++)
            {
                if (portraits[i].Key.Equals(key) && portraits[i].Resting == resting && portraits[i].Large == large && portraits[i].Face == face)
                {
                    // The newest use goes to the front, so the oldest unused portrait is the one let go.
                    var hit = portraits[i];
                    portraits.RemoveAt(i);
                    portraits.Insert(0, hit);
                    return hit.Sprite;
                }
            }

            Sprite sprite = null;
            try
            {
                sprite = BuildSprite(key, resting, large ? 1 : 2, resting ? "rest portrait" : "portrait", face: face);
            }
            catch (System.Exception exception)
            {
                Debug.LogWarning("The pet portrait could not be built: " + exception.Message);
            }
            finally
            {
                ReleaseBuildScratch();
            }

            portraits.Insert(0, sprite != null ? new Portrait(key, sprite, resting, large, face, portraitBox, portraitHead, portraitEye, portraitCrown)
                : new Portrait(key, null, resting, large, face, WholePicture, 0.5f, Vector3.zero, Vector2.zero));
            while (portraits.Count > CachedPortraits)
            {
                var evicted = portraits[portraits.Count - 1];
                portraits.RemoveAt(portraits.Count - 1);
                DestroySprite(evicted.Sprite);
            }

            return sprite;
        }

        // A pose at full size as a picture to paint with, trimmed and dressed (a postcard), and the boxes of its eyes where they
        // are known, else null.
        internal Picture PictureOf(PetAppearance appearance, PetCatalog catalog, PetStage stage, bool resting, out PetEyes.Box[] eyes)
        {
            var key = Look.Of(appearance, catalog, stage);
            var layout = LayoutFor(key.Species) ??
                throw new System.InvalidOperationException("There is no art for the " + key.Species + " yet.");
            var pose = PetLayout.PoseName(stage, resting);
            try
            {
                var pixels = PaintPose(key, layout, pose, false, HasDrawnArt(key), out var width, out var height, out _, out _);
                eyes = EyesOf(key, pose);
                return new Picture(pixels, width, height, PixelRowOrder.BottomUp);
            }
            finally
            {
                ReleaseBuildScratch();
            }
        }

        // The motion drawings of the pet on the stage, and the entry of any look's own in their catalog (trimmed; null when it
        // has none).
        internal CatWalk Motion => catWalk;

        internal static CatWalk.Entry MotionOf(PetAppearance appearance, PetCatalog catalog, PetStage stage,
            CoatState fur = CoatState.Neat) => MotionOf(Look.Of(appearance, catalog, stage), stage, fur);

        // A palette coat has the drawings of the coat its dye goes over, dyed like the portrait.
        private static CatWalk.Entry MotionOf(Look key, PetStage stage, CoatState fur)
        {
            var entry = CatWalk.EntryOf(key.Species, key.Breed, key.DrawnCoat, stage, fur);
            if (entry == null || !key.IsDyed)
                return entry;
            if (!sideDyes.TryGetValue((key.Breed, key.Coat), out var dye))
                sideDyes[(key.Breed, key.Coat)] = dye = new SideDye(key.Breed, key.Coat, FurLight(key));
            return entry.Dyed(dye);
        }

        // The tank's castle, for the card that puts it there; null outside a fish's room.
        public Sprite TankCastle => habitatCastle == null ? null : habitatCastle.sprite;

        // The part of a portrait its pet fills, as shares of the picture, and how far across its head is. Pets differ in how
        // much air they have above their ears, so a card sizes them by this box rather than by the picture. For a fish also
        // where its one eye is (x, y) and how large its face (z), since its head is not at its top; else zero.
        public (Rect Box, float Head, Vector3 Eye) PortraitBox(Sprite portrait)
        {
            if (portrait != null)
                foreach (var known in portraits)
                    if (known.Sprite == portrait)
                        return (known.Box, known.Head, known.Eye);
            return (WholePicture, 0.5f, Vector3.zero);
        }

        // Where a crown sits on a portrait, as shares of the picture.
        public Vector2 PortraitCrown(Sprite portrait)
        {
            if (portrait != null)
                foreach (var known in portraits)
                    if (known.Sprite == portrait)
                        return known.Crown;
            return Vector2.zero;
        }

        // Lets the portraits go, all but the ones still on screen.
        public void ReleasePortraits(params Sprite[] keep)
        {
            for (var i = portraits.Count - 1; i >= 0; i--)
            {
                var sprite = portraits[i].Sprite;
                if (sprite != null && System.Array.IndexOf(keep, sprite) >= 0)
                    continue;
                DestroySprite(sprite);
                portraits.RemoveAt(i);
            }
        }

        private void Build()
        {
            rig = new GameObject("Pet rig").transform;
            rig.SetParent(transform, false);
            shade = AddLayer(transform, "Pet contact shade", SoftShape(true), new Color32(89, 68, 56, 56), -5);
            awake = AddLayer(rig, "Pet awake artwork", null, Color.white, 1);
            rest = AddLayer(rig, "Pet rest artwork", null, Color.white, 2);
            awakeBody = new PetBody(awake);
            restBody = new PetBody(rest);
            feelings = new PetFeelings(rig);
            reactions = new CatReactionShow(rig, 5);
            placeholder = SoftShape(false);
            habitatBack = AddLayer(transform, "Pet habitat back", null, Color.white, -6);
            habitatCastle = AddLayer(transform, "Pet habitat castle", null, Color.white, -5);
            habitatHaze = AddLayer(transform, "Pet habitat haze", null, new Color(1, 1, 1, 0), 3);
            habitatFront = AddLayer(transform, "Pet habitat front", null, Color.white, 4);
            habitatBack.enabled = habitatFront.enabled = habitatHaze.enabled = habitatCastle.enabled = false;
            machines = new HelperMachines(transform, generatedAssets);
            homeProps = new HomeProps(transform, generatedAssets);
            healthBubble = new HealthBubble("Pet", transform, 10, generatedAssets);
            catWalk = new CatWalk(this, transform, 1);
            crown = new CrownOnHead(rig, catWalk.Renderer.transform);
            // (a cat that was asked for its answers before they were there is asked again)
            reactionPictures = new CatReactionPictures(this, () => reactions.Forget());
        }

        private void OnEnable()
        {
            catWalk?.Resume();
            reactionPictures?.Resume();
        }

        // Loads the species' habitat layers, or hides them for a species without one.
        private void ShowHabitat(Species species)
        {
            DiscardHabitat();
            habitatFor = species;
            var habitat = LayoutFor(species)?.Habitat;
            if (habitat == null)
                return;

            try
            {
                habitatBack.sprite = HabitatSprite(species, habitat.Back, habitat);
                habitatFront.sprite = HabitatSprite(species, habitat.Front, habitat);
                habitatBack.enabled = habitatFront.enabled = true;
                // A tank's optional layers: a missing one only leaves the water clear or the castle off.
                habitatHaze.sprite = habitat.Haze == null ? null : HabitatSprite(species, habitat.Haze, habitat);
                habitatCastle.sprite = habitat.Castle == null ? null : HabitatSprite(species, habitat.Castle, habitat);
                swimHeight = habitat.Swim;
            }
            catch (System.Exception exception)
            {
                Debug.LogWarning("The " + species + " habitat could not be loaded, so the pet stands in the room: " + exception.Message);
                DiscardHabitat();
                habitatFor = species;
            }
        }

        // One habitat layer: pivoted on its floor line, so it stands on the room's floor at any scale.
        private Sprite HabitatSprite(Species species, string path, PetHabitat habitat)
        {
            var asset = Resources.Load<TextAsset>(Art + species + "/" + path);
            if (asset == null)
                throw new System.InvalidOperationException("Missing Resources/" + Art + species + "/" + path + ".bytes.");
            try
            {
                var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                texture.name = species + " " + path;
                if (!ImageConversion.LoadImage(texture, asset.bytes, true))
                {
                    Destroy(texture);
                    throw new System.InvalidOperationException(path + " is not a readable PNG.");
                }

                texture.filterMode = FilterMode.Bilinear;
                texture.wrapMode = TextureWrapMode.Clamp;
                var sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                    new Vector2(.5f, (float)habitat.Floor / habitat.Height), PixelsPerUnit, 0, SpriteMeshType.FullRect, Vector4.zero, false);
                sprite.name = texture.name;
                habitatAssets.Add(texture);
                habitatAssets.Add(sprite);
                return sprite;
            }
            finally
            {
                Resources.UnloadAsset(asset);
            }
        }

        private void DiscardHabitat()
        {
            if (habitatBack != null)
            {
                habitatBack.sprite = null;
                habitatBack.enabled = false;
            }

            if (habitatFront != null)
            {
                habitatFront.sprite = null;
                habitatFront.enabled = false;
            }

            foreach (var layer in new[] { habitatHaze, habitatCastle })
            {
                if (layer == null)
                    continue;
                layer.sprite = null;
                layer.enabled = false;
            }

            swimHeight = 0;
            hazeShown = 0;
            foreach (var asset in habitatAssets)
                Destroy(asset);
            habitatAssets.Clear();
            habitatFor = null;
        }

        private void EnsureSprites()
        {
            if (look == null)
                return;

            bool built = false;
            try
            {
                if (awakeSprite == null && !awakeFailed && (restBlend < 1 || !wantsRest))
                {
                    built = true;
                    awakeSprite = TryBuild(false, ref awakeFailed);
                }

                if (restSprite == null && !restFailed && (wantsRest || restBlend > 0))
                {
                    built = true;
                    restSprite = TryBuild(true, ref restFailed);
                }
            }
            finally
            {
                if (built)
                    ReleaseBuildScratch();
            }

            awake.sprite = awakeSprite != null ? awakeSprite : placeholder;
            rest.sprite = restSprite != null ? restSprite : awake.sprite;
            var tint = awakeSprite == null ? PlaceholderTint() : Color.white;
            awake.color = new Color(tint.r, tint.g, tint.b, awake.color.a);
            var restTint = restSprite == null && awakeSprite == null ? PlaceholderTint() : Color.white;
            rest.color = new Color(restTint.r, restTint.g, restTint.b, rest.color.a);
        }

        private Sprite TryBuild(bool resting, ref bool failed)
        {
            try
            {
                return BuildSprite(look, resting, 1, resting ? "rest" : "awake", lookAssets);
            }
            catch (System.Exception exception)
            {
                failed = true;
                Debug.LogWarning("The pet's " + (resting ? "rest" : "awake") + " pose could not be built, so a placeholder is shown: " +
                    exception.Message);
                return null;
            }
        }

        private Sprite BuildSprite(Look key, bool resting, int downsample, string label, List<Object> owner = null, PetEyes.Face? face = null)
        {
            var layout = LayoutFor(key.Species);
            if (layout == null)
                throw new System.InvalidOperationException("There is no art for the " + key.Species + " yet.");

            var pose = PetLayout.PoseName(key.Stage, resting);
            var blink = !resting && downsample == 1 && owner == lookAssets;
            var drawn = HasDrawnArt(key);
            var pixels = PaintPose(key, layout, pose, blink || !resting && face != null, drawn, out var width, out var height,
                out var faces, out var drawnFur);

            // (a portrait has the one face, painted before it is made smaller)
            if (!blink && face is PetEyes.Face one && faces != null)
                pixels = PaintFace(faces, one);
            // The room's own awake pet has them all, painted over the next frames (PaintNextFace). The procedural fringe moves
            // the canvas, so a fringed coat does not blink.
            if (blink)
                facesDue = key.Fur == CoatState.Neat || drawnFur ? faces : null;
            if (key.Fur != CoatState.Neat && !drawnFur)
                pixels = CoatFringe.Grow(pixels, width, height, key.Fur == CoatState.Overgrown ? .06 : .035, (int)key.Breed,
                    out width, out height);

            if (downsample > 1)
                pixels = Downsample(pixels, ref width, ref height, downsample);
            // Transparent texels take their visible neighbours' colour (alpha stays 0), so filtering never darkens the
            // edge: the drawn art stores them as black, and Downsample writes black for empty blocks.
            AppearanceRecolor.BleedTransparentEdges(pixels, width, height);
            if (!resting && owner == lookAssets)
            {
                artFacing = FacingOf(pixels, width, height);
                // Where its face is, for the feeling stickers: the drawn eyes (Eyes.txt, or StickerFaces for a pose with
                // no eye line), unless the procedural fringe grew the canvas. Set for every room pose, blinking or not,
                // so a pet never borrows the last pet's face.
                faceCanvas = new Vector2Int(width * downsample, height * downsample);
                var known = drawn && (key.Fur == CoatState.Neat || drawnFur);
                faceEyes = known ? EyesOf(key, pose) : null;
                faceSpot = known && faceEyes == null &&
                    StickerFaces.TryGetValue(PetEyes.Key(key.Species.ToString(), key.Breed.ToString(), pose), out var spot)
                        ? spot : Vector3.zero;
            }

            if (owner == lookAssets)
            {
                // (a fish shows one eye in both its poses: its crown goes above that)
                var eye = StickerFaces.TryGetValue(PetEyes.Key(key.Species.ToString(), key.Breed.ToString(),
                    PetLayout.PoseName(key.Stage, false)), out var fish) ? fish.x / (width * downsample) : -1;
                var at = HeadTop(pixels, width, height, downsample, resting, eye, resting ? null : faceEyes) / PixelsPerUnit;
                if (resting)
                    restTop = at;
                else
                    awakeTop = at;
            }

            if (!resting && owner == lookAssets)
                awakeDrawnShare = DrawnShare(pixels, width, height);
            if (resting && owner == lookAssets)
                restDrawn = DrawnBox(pixels, width, height);
            if (owner == null)
            {
                portraitBox = DrawnBox(pixels, width, height);
                portraitEye = drawn && StickerFaces.TryGetValue(PetEyes.Key(key.Species.ToString(), key.Breed.ToString(), pose), out var eye)
                    ? new Vector3(eye.x / (width * downsample), 1 - eye.y / (height * downsample), eye.z / (width * downsample)) : Vector3.zero;
                portraitHead = portraitEye.z > 0 ? portraitEye.x : HeadAcross(pixels, width, height, portraitBox);
                var seat = HeadTop(pixels, width, height, downsample, resting, portraitEye.z > 0 ? portraitEye.x : -1,
                    !resting && drawn && (key.Fur == CoatState.Neat || drawnFur) ? EyesOf(key, pose) : null);
                portraitCrown = new Vector2(seat.x / width + .5f, seat.y / height);
            }

            return MakeSprite(pixels, width, height, downsample, key.Species + " " + pose + " " + label, owner);
        }

        // What a drawn pose's faces are painted from (PaintFace), one at a time.
        private sealed class FacePaint
        {
            public Look Key;
            public string Pose;
            public int Width, Height;
            public PetEyes.Box[] Boxes;
            // A grown-out coat is drawn apart: it has no closed-eyes or face drawings of its own.
            public bool Groomed;
            // The pose as drawn, and in its palette's colour (the same picture when it has none); neither is dressed.
            public byte[] Drawn, Shown;
            // Puts on what the pet wears, or null for nothing.
            public System.Action<byte[]> Dress;
            // Worked out for the first face: its eyes, and the cover over the drawn smile with the size of the mouths.
            public PetEyes.Reading Eyes;
            public PetMouths.Cover Smile;
            public int MouthWidth;
            // The frame the pose was painted in, and the faces the room's pet is still to get (FaceOrder's places).
            public readonly int Since = Time.frameCount;
            public readonly List<int> Left = new List<int>(System.Linq.Enumerable.Range(0, FaceOrder.Length));
        }

        // The faces the room's pet is still waiting for, and the one it would show now (its place in FaceOrder, -1 none).
        private FacePaint facesDue;
        private int faceNow = -1;

        // Paints the next of the room pet's faces, one a frame and the one it needs first: all ten with the pose froze the game
        // for most of a second each time a coat changed. Until a face is there, the pose shows as drawn.
        private void PaintNextFace()
        {
            var of = facesDue;
            if (of == null || Time.frameCount <= of.Since)
                return;

            try
            {
                // Reading the eyes is the longest part, so it has a frame of its own.
                if (of.Eyes == null)
                {
                    ReadFaces(of);
                    return;
                }

                var f = of.Left.Contains(faceNow) ? faceNow : of.Left[0];
                of.Left.Remove(f);
                var pixels = PaintFace(of, FaceOrder[f]);
                AppearanceRecolor.BleedTransparentEdges(pixels, of.Width, of.Height);
                faceSprites[f] = MakeSprite(pixels, of.Width, of.Height, 1, of.Key.Species + " " + of.Pose + " " + FaceOrder[f], lookAssets);
                if (of.Left.Count == 0)
                    facesDue = null;
            }
            catch (System.Exception exception)
            {
                facesDue = null;
                Debug.LogWarning("The pet's faces could not be painted, so it keeps the drawn one: " + exception.Message);
            }
            finally
            {
                ReleaseBuildScratch();
            }
        }

        // Works out what every face of a pose starts from.
        private void ReadFaces(FacePaint of)
        {
            artFolder = DrawnPetArt.Root;
            // The coat's own drawing of this pose with its eyes closed, if it has one.
            var closedPath = DrawnPetArt.ClosedPath(of.Key.Species, of.Key.Breed, of.Key.DrawnCoat, of.Pose);
            var closed = !of.Groomed && Exists(DrawnPetArt.Root + closedPath) ? LoadArt(closedPath, of.Width, of.Height) : null;
            of.Eyes = PetEyes.ReadEyes(of.Drawn, of.Width, of.Height, of.Boxes, true, closed);
            if (!(MouthOf(of.Key, of.Pose) is PetMouths.Spot spot))
                return;
            try
            {
                // The fur for the cover is read from the pose, before any face was painted.
                of.Smile = PetMouths.Prepare(of.Shown, of.Width, of.Height, spot, true, of.Boxes);
                if (of.Smile != null)
                    of.MouthWidth = PetMouths.InkWidth(LoadArt(PetMouths.StickerPath(of.Key.Species.ToString(), PetEyes.Face.Sad),
                        PetMouths.StickerSize, PetMouths.StickerSize));
            }
            catch (System.InvalidOperationException exception)
            {
                NoMouths(of, exception);
            }
        }

        private static void NoMouths(FacePaint of, System.Exception why)
        {
            of.Smile = null;
            Debug.LogWarning("A pet mouth could not be drawn, so its faces keep the drawn smile: " + why.Message);
        }

        // One face of a pose, dyed and dressed like it.
        private byte[] PaintFace(FacePaint of, PetEyes.Face face)
        {
            if (of.Eyes == null)
                ReadFaces(of);
            artFolder = DrawnPetArt.Root;
            // Its eyes drawn for this feeling, if they are (a breed whose painted lids can't follow its face).
            var facePath = DrawnPetArt.FacePath(of.Key.Species, of.Key.Breed, of.Key.DrawnCoat, of.Pose, face.ToString());
            var drawn = !of.Groomed && face != PetEyes.Face.Closed && Exists(DrawnPetArt.Root + facePath)
                ? LoadArt(facePath, of.Width, of.Height) : null;
            var pixels = PetEyes.PaintFace(of.Eyes, face, drawn);
            if (of.Key.IsDyed)
                PaletteDye.DyeFace(pixels, of.Drawn, of.Shown, of.Key.Breed, PetPalette.FallbackCoat(of.Key.Coat), FurLight(of.Key),
                    face == PetEyes.Face.Excited);
            // A mouth to match a feeling that is not a happy one (the pose is drawn smiling): the drawn smile is covered, and
            // that feeling's mouth laid under the nose.
            if (of.Smile != null && of.MouthWidth > 0 && PetMouths.Shows(face) && MouthOf(of.Key, of.Pose) is PetMouths.Spot spot)
            {
                try
                {
                    var sticker = LoadArt(PetMouths.StickerPath(of.Key.Species.ToString(), face), PetMouths.StickerSize, PetMouths.StickerSize);
                    PetMouths.Paint(pixels, of.Width, of.Height, spot, of.Smile, sticker, of.MouthWidth, true);
                }
                catch (System.InvalidOperationException exception)
                {
                    NoMouths(of, exception);
                }
            }

            of.Dress?.Invoke(pixels);
            return pixels;
        }

        // The pixels of a look's pose at full size, dressed. `faces`: what its faces are painted from, or null when none are
        // wanted (withFaces) or its eyes are not known. `drawnFur`: a grown-out coat has its own drawing.
        private byte[] PaintPose(Look key, PetLayout layout, string pose, bool withFaces, bool drawn, out int width, out int height,
            out FacePaint faces, out bool drawnFur)
        {
            byte[] pixels;
            faces = null;
            drawnFur = false;
            if (drawn)
            {
                // Hand-drawn art (DrawnPetArt): the coat's own pose, with the breed's wear laid on in the accent colour.
                if (!layout.TryGetPoseSize(layout.ShownPose(key.Breed, pose), out width, out height))
                    throw new System.InvalidOperationException("The " + key.Species + " layout has no " + pose + " canvas.");
                artFolder = DrawnPetArt.Root;
                // A grown-out coat has its own drawing of the pose; the fur is then already grown (no fringe on top).
                var groomed = key.Fur != CoatState.Neat &&
                    Exists(DrawnPetArt.Root + DrawnPetArt.GroomPath(key.Species, key.Breed, key.DrawnCoat, key.Fur, pose));
                var asDrawn = LoadArt(groomed ? DrawnPetArt.GroomPath(key.Species, key.Breed, key.DrawnCoat, key.Fur, pose)
                    : DrawnPetArt.PosePath(key.Species, key.Breed, key.DrawnCoat, pose), width, height);
                drawnFur = groomed;
                pixels = key.IsDyed ? Dyed(asDrawn, key, pose, width, height) : asDrawn;
                var dress = DressFor(pixels, key, layout, pose, width, height);
                if (withFaces && EyesOf(key, pose) is PetEyes.Box[] boxes)
                {
                    faces = new FacePaint
                    {
                        Key = key, Pose = pose, Width = width, Height = height, Boxes = boxes, Groomed = groomed,
                        Drawn = asDrawn, Shown = pixels, Dress = dress,
                    };
                    // The faces start from the undressed pose.
                    if (dress != null)
                        pixels = (byte[])pixels.Clone();
                }

                dress?.Invoke(pixels);
            }
            else
            {
                artFolder = Art + key.Species + "/";
                if (composer == null || composer.Layout != layout)
                    composer = new PetComposer(layout);
                pixels = composer.Compose(key.Breed, key.Coat, key.Accessory, key.Accent, pose, LoadArt, PixelRowOrder.BottomUp,
                    out width, out height);
            }

            return pixels;
        }

        // What puts a look's wear or present on a drawn pose and on its faces, or null when there is nothing to put on.
        private System.Action<byte[]> DressFor(byte[] pixels, Look key, PetLayout layout, string pose, int width, int height)
        {
            if (key.Accessory != PetAccessory.None && HasDrawnWear(key, pose))
            {
                var (wear, accent) = DrawnWear(key, layout, pose, width, height);
                return on => DrawnPetArt.Wear(on, wear, accent);
            }

            var present = PetTrips.IsPresent(key.Accessory) ? PresentFor(pixels, key, pose, width, height) : null;
            if (present == null)
                return null;
            return on => new Picture(on, width, height, PixelRowOrder.BottomUp).Lay(present, present.All, 0, 0);
        }

        // A look's collar, bandana or bow for a pose, and its colour.
        private (byte[] Wear, AppearanceColor Accent) DrawnWear(Look key, PetLayout layout, string pose, int width, int height) =>
            (LoadArt(DrawnPetArt.WearPath(key.Species, key.Breed, key.Accessory, pose), width, height),
                AppearancePalette.OutfitAccent(key.Accent, layout.Reference.Region(3)));

        // What a look wears in a drawn pose, alone on a clear picture; null when it wears nothing that shows.
        private byte[] WornAlone(Look key, PetLayout layout, string pose, byte[] pixels, int width, int height)
        {
            if (key.Accessory == PetAccessory.None)
                return null;
            if (!HasDrawnWear(key, pose))
                return PetTrips.IsPresent(key.Accessory) ? PresentFor(pixels, key, pose, width, height)?.Pixels : null;
            var (wear, accent) = DrawnWear(key, layout, pose, width, height);
            var alone = new byte[pixels.Length];
            DrawnPetArt.Wear(alone, wear, accent);
            return alone;
        }

        // How much of a pose's height is drawn: its highest opaque row over the picture's height (rows run from the bottom).
        private static float DrawnShare(byte[] pixels, int width, int height)
        {
            int channels = AppearanceRecolor.Channels;
            for (int y = height - 1; y >= 0; y--)
            {
                int row = y * width * channels;
                for (int x = 0; x < width; x++)
                    if (pixels[row + x * channels + 3] > 100)
                        return (y + 1) / (float)height;
            }

            return 0;
        }

        // The box that holds a picture's opaque pixels, as shares of the picture (rows run from the bottom).
        private static Rect DrawnBox(byte[] pixels, int width, int height)
        {
            int channels = AppearanceRecolor.Channels;
            int left = width, right = -1, top = -1, bottom = height;
            for (int y = 0; y < height; y++)
            {
                int row = y * width * channels;
                for (int x = 0; x < width; x++)
                {
                    if (pixels[row + x * channels + 3] <= 100)
                        continue;
                    left = Mathf.Min(left, x);
                    right = Mathf.Max(right, x);
                    bottom = Mathf.Min(bottom, y);
                    top = y;
                }
            }

            return right < 0 ? Rect.zero : Rect.MinMaxRect(left / (float)width, bottom / (float)height,
                (right + 1) / (float)width, (top + 1) / (float)height);
        }

        // How far across the picture the head is: the middle of what is drawn in the top third of the pet's box.
        private static float HeadAcross(byte[] pixels, int width, int height, Rect box)
        {
            int channels = AppearanceRecolor.Channels;
            long sum = 0, count = 0;
            int top = Mathf.Min(height, Mathf.RoundToInt(box.yMax * height));
            for (int y = Mathf.Max(0, Mathf.RoundToInt((box.yMax - box.height * 0.34f) * height)); y < top; y++)
            {
                int row = y * width * channels;
                for (int x = 0; x < width; x++)
                {
                    if (pixels[row + x * channels + 3] <= 100)
                        continue;
                    sum += x;
                    count++;
                }
            }

            return count == 0 ? 0.5f : (sum / (float)count + 0.5f) / width;
        }

        // Where a crown sits on a drawing, in pixels from the middle of its bottom edge: between the ears, above the eyes where
        // they are known, over a fish's eye (`eye`, as a share of the width), else over the top third's middle. Lying down, every pet's
        // head is at the left of its drawing. The eyes are places on the whole drawing, and a portrait is painted smaller (`downsample`).
        private static Vector2 HeadTop(byte[] pixels, int width, int height, int downsample, bool resting, float eye, PetEyes.Box[] eyes)
        {
            var box = DrawnBox(pixels, width, height);
            if (box.width <= 0)
                return new Vector2(0, height);
            float across = eye >= 0 ? eye
                : resting ? box.xMin + box.width * .26f
                : eyes != null && eyes.Length >= 2 ? (eyes[0].Left + eyes[0].Right + eyes[1].Left + eyes[1].Right) / 4f / (width * downsample)
                : HeadAcross(pixels, width, height, box);
            // Not the highest point, which is the tip of an ear: the middle one of the columns the crown stands on.
            float reach = box.width * .05f;
            int from = Mathf.Max(0, Mathf.RoundToInt((across - reach) * width)), to = Mathf.Min(width - 1, Mathf.RoundToInt((across + reach) * width));
            var tops = new List<int>();
            for (int x = from; x <= to; x++)
            {
                int y = Mathf.Min(height, Mathf.RoundToInt(box.yMax * height)) - 1;
                while (y >= 0 && pixels[(y * width + x) * AppearanceRecolor.Channels + 3] <= 100)
                    y--;
                tops.Add(y + 1);
            }

            tops.Sort();
            return new Vector2((across - .5f) * width, tops.Count == 0 ? box.yMax * height : tops[tops.Count / 2]);
        }

        private static Sprite MakeSprite(byte[] pixels, int width, int height, int downsample, string name, List<Object> owner)
        {
            int length = width * height * AppearanceRecolor.Channels;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.name = name;
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            var data = texture.GetPixelData<byte>(0);
            NativeArray<byte>.Copy(pixels, 0, data, 0, length);
            texture.Apply(false, true);

            // Pivot at the bottom center, so the pet stands on the floor line at any scale.
            var sprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(.5f, 0),
                PixelsPerUnit / downsample, 0, SpriteMeshType.FullRect, Vector4.zero, false);
            sprite.name = texture.name;
            if (owner != null)
            {
                owner.Add(texture);
                owner.Add(sprite);
            }

            return sprite;
        }

        // How light the fur of a dyed look's drawings is, measured on one of them the first time the breed is dyed.
        private static double FurLight(Look key)
        {
            if (!furLight.TryGetValue(key.Breed, out var light))
                furLight[key.Breed] = light = PaletteDye.FurLight(
                    TripArt.Read(DrawnPetArt.Root + DrawnPetArt.PosePath(key.Species, key.Breed, key.DrawnCoat, "YoungAwake")).Pixels,
                    key.Breed);
            return light;
        }

        // A pose in its palette's colour (PaletteDye). For a fish the middle of its one eye stands in.
        private static byte[] Dyed(byte[] pixels, Look key, string pose, int width, int height) =>
            PaletteDye.Dyed(pixels, width, height, key.Breed, PetPalette.FallbackCoat(key.Coat), FurLight(key),
                EyesOf(key, pose) ?? FishEye(key, pose, 3), true);

        // A present from a trip for a pose (PetPresents), alone on a clear picture: it goes round the neck or over the eyes. A
        // grown-out drawing wears it as far from its own eyes as the trimmed one does. Null when there is no place for it.
        private static Picture PresentFor(byte[] pixels, Look key, string pose, int width, int height)
        {
            var eyes = EyesOf(key, pose);
            var neck = TripArt.NeckOf(key.Species, key.Breed, key.DrawnCoat, pose);
            if (key.Fur != CoatState.Neat && neck != null)
                neck = neck.Follow(EyesOf(key.Trimmed, pose), eyes);
            return PetPresents.Draw(key.Accessory, new Picture(pixels, width, height, PixelRowOrder.BottomUp), TripArt.Presents,
                neck, eyes ?? FishEye(key, pose, 2));
        }

        // A fish has no line in Eyes.txt but shows one eye (StickerFaces): the box that reaches this part of its size to each
        // side (2 for a half), or null for a pet that is not known by one eye.
        private static PetEyes.Box[] FishEye(Look key, string pose, int part)
        {
            if (!StickerFaces.TryGetValue(PetEyes.Key(key.Species.ToString(), key.Breed.ToString(), pose), out var spot))
                return null;
            var reach = spot.z / part;
            return new[] { new PetEyes.Box((int)(spot.x - reach), (int)(spot.y - reach), (int)(spot.x + reach), (int)(spot.y + reach)) };
        }

        // Whether a breed and coat has hand-drawn poses (checked once per look and remembered).
        private bool HasDrawnArt(Look key) =>
            Exists(DrawnPetArt.Root + DrawnPetArt.PosePath(key.Species, key.Breed, key.DrawnCoat, "YoungAwake"));

        private bool HasDrawnWear(Look key, string pose) =>
            Exists(DrawnPetArt.Root + DrawnPetArt.WearPath(key.Species, key.Breed, key.Accessory, pose));

        private bool Exists(string path)
        {
            if (drawnArt.TryGetValue(path, out var known))
                return known;
            var asset = Resources.Load<TextAsset>(path);
            known = asset != null;
            if (asset != null)
                Resources.UnloadAsset(asset);
            drawnArt[path] = known;
            return known;
        }

        private PetLayout LayoutFor(Species species)
        {
            if (layouts.TryGetValue(species, out var cached))
                return cached;
            if (missingLayouts.Contains(species))
                return null;

            var asset = Resources.Load<TextAsset>(Art + species + "/layout");
            if (asset == null)
            {
                missingLayouts.Add(species);
                Debug.LogWarning("Missing Resources/" + Art + species + "/layout.json; the pet is shown as a placeholder.");
                return null;
            }

            try
            {
                var layout = PetLayout.FromData(JsonUtility.FromJson<PetLayoutData>(asset.text));
                layouts.Add(species, layout);
                return layout;
            }
            catch (System.Exception exception)
            {
                missingLayouts.Add(species);
                Debug.LogWarning("The " + species + " layout could not be read: " + exception.Message);
                return null;
            }
            finally
            {
                Resources.UnloadAsset(asset);
            }
        }

        // Decodes Resources/BAIby/Pets/{Species}/{path}.bytes into RGBA bytes with bottom-up rows, reusing
        // one decode texture for the whole build.
        private byte[] LoadArt(string path, int width, int height) => ReadArt(artFolder + path, width, height);

        private byte[] ReadArt(string path, int width, int height)
        {
            var asset = Resources.Load<TextAsset>(path);
            if (asset == null)
                throw new System.InvalidOperationException("Missing Resources/" + path + ".bytes.");

            try
            {
                if (decoder == null)
                {
                    decoder = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    decoder.name = "Pet art decoder";
                }

                if (!ImageConversion.LoadImage(decoder, asset.bytes, false))
                    throw new System.InvalidOperationException(path + " is not a readable PNG.");
                if (decoder.width != width || decoder.height != height)
                    throw new System.InvalidOperationException(path + " is " + decoder.width + "x" + decoder.height +
                        " but the layout expects " + width + "x" + height + ".");

                return NurseryVisuals.ReadRgba(decoder, width * height);
            }
            finally
            {
                Resources.UnloadAsset(asset);
            }
        }

        // Alpha-weighted box filter; the result is a new tightly packed buffer.
        private static byte[] Downsample(byte[] pixels, ref int width, ref int height, int factor)
        {
            int outWidth = Mathf.Max(1, width / factor);
            int outHeight = Mathf.Max(1, height / factor);
            var output = new byte[outWidth * outHeight * AppearanceRecolor.Channels];
            for (int y = 0; y < outHeight; y++)
            {
                for (int x = 0; x < outWidth; x++)
                {
                    int r = 0, g = 0, b = 0, a = 0, count = 0;
                    for (int dy = 0; dy < factor; dy++)
                    {
                        for (int dx = 0; dx < factor; dx++)
                        {
                            int source = ((y * factor + dy) * width + x * factor + dx) * AppearanceRecolor.Channels;
                            int alpha = pixels[source + 3];
                            r += pixels[source] * alpha;
                            g += pixels[source + 1] * alpha;
                            b += pixels[source + 2] * alpha;
                            a += alpha;
                            count++;
                        }
                    }

                    int target = (y * outWidth + x) * AppearanceRecolor.Channels;
                    if (a > 0)
                    {
                        output[target] = (byte)((r + a / 2) / a);
                        output[target + 1] = (byte)((g + a / 2) / a);
                        output[target + 2] = (byte)((b + a / 2) / a);
                    }

                    output[target + 3] = (byte)((a + count / 2) / count);
                }
            }

            width = outWidth;
            height = outHeight;
            return output;
        }

        private void Update()
        {
            if (look == null)
                return;

            PaintNextFace();
            if (room != null)
            {
                floorY = room.FloorY;
                pixelScale = room.PosePixelScale > 0 ? room.PosePixelScale : pixelScale;
                visibleWidth = room.VisibleWidth > 0 ? room.VisibleWidth : visibleWidth;
                room.SetPetHeight(isOut || swimHeight > 0 || awakeDrawnShare <= 0 ? 0 : SeatedHeight());
            }

            var now = Time.unscaledTime;
            if (isOut)
            {
                PlaceRoom(now);
                return;
            }

            var sinceCue = now - cueStarted;
            bool play = IsPlay(cue);
            bool swims = swimHeight > 0;
            bool napping = LiesDownFor(cue) && sinceCue < NapDuration;
            float targetRest = (wantsRest || napping) && now >= wokenUntil ? 1 : 0;
            restBlend = Mathf.MoveTowards(restBlend, targetRest, Time.unscaledDeltaTime * 1.6f);
            // Already asleep side-on (it kneaded its quilt and lay down): straight to the sleeping drawing, not by way of the
            // sitting one.
            if (targetRest > 0 && routine == Routine.Nap && side > .5f)
                restBlend = 1;
            if ((restBlend > 0 && restSprite == null && !restFailed) || (restBlend < 1 && awakeSprite == null && !awakeFailed))
            {
                // A nap cue can ask for the rest pose before Show did.
                bool previous = wantsRest;
                wantsRest = wantsRest || napping;
                EnsureSprites();
                wantsRest = previous;
            }

            float resting = Mathf.SmoothStep(0, 1, restBlend);
            // A cat's reaction hides its portrait, and holds the pet still for it: what moves the drawing in the room (its
            // breath, a tilt, a squash) comes back with the portrait.
            reactions.Prepare();
            if (!AngryCat || targetRest > 0)
                reactions.Stop(now);
            var (reacting, seated) = reactions.Shown(now);
            float still = 1 - reacting;
            SetAlpha(awake, (1 - resting) * seated);
            SetAlpha(rest, resting);

            float active = sinceCue < CueDuration ? Mathf.Sin(Mathf.Clamp01(sinceCue / CueDuration) * Mathf.PI) : 0;
            // A hamster's wheel run is a quicker, smaller bounce than a cat's pounce; a dog's walk is a brisk little trot, and
            // so is a rabbit's hop about on the floor.
            bool trot = cue == PetVerb.Wheel || cue == PetVerb.Walk || cue == PetVerb.FloorTime;
            bool sits = SitsStill;
            float hop = play && !shy && !swims
                ? Mathf.Abs(Mathf.Sin(sinceCue * (trot ? 13f : 7.5f))) * active * (trot ? .45f : 1f)
                : 0;
            // The reunion welcome: a run of happy bounces, each a little lower than the last.
            float sinceReunion = now - reunionStarted;
            const float bounceTime = .42f;
            if (reunionBounces > 0 && sinceReunion < reunionBounces * bounceTime)
            {
                int index = Mathf.FloorToInt(sinceReunion / bounceTime);
                float phase = (sinceReunion - index * bounceTime) / bounceTime;
                float height = reunionHeight * (1 - .18f * index) * Mathf.Sin(phase * Mathf.PI);
                hop = Mathf.Max(hop, height * PoseHeight() * pixelScale * (float)RuntimeScale() / .32f);
            }
            float purr = cue == PetVerb.Pet || cue == PetVerb.GentleHold ? Mathf.Sin(now * 30f) * active : 0;
            float eat = cue == PetVerb.Feed || cue == PetVerb.Bowl || cue == PetVerb.SprinkleFood || cue == PetVerb.Greens ||
                cue == PetVerb.Hay ? active : 0;
            float groom = cue == PetVerb.Brush || cue == PetVerb.FluffBedding || cue == PetVerb.Groom || cue == PetVerb.Litter
                ? Mathf.Sin(sinceCue * 5f) * active
                : 0;
            float pop = Mathf.Clamp01(1 - (now - arrived) / .45f);

            // Idle life, only while awake and nothing else is playing.
            // An angry cat stands its ground (and swats at a tap) instead of wandering off.
            bool angryCat = AngryCat;
            bool busy = angryCat || sinceCue < CueDuration || resting > .05f || now - reunionStarted < 2f || now - binkyStarted < 4f;
            // A cat with its side view is on the go: it walks about more, does its own things where it is, and now and
            // then turns to look at you; it never bounces about on the spot like the front drawing does.
            bool sideCat = SideReady && !swims && !hosting && !(habitatBack != null && habitatBack.enabled);
            // A neighbourhood cat coming in where the pet is: the pet stops what it is doing and makes room.
            if (!busy && idleMove == IdleMove.None && !IsMoment(routine) && Crowded() && StartWalk())
            {
                EndRoutine();
                idleMove = IdleMove.Wander;
                idleStarted = now;
            }

            if (!busy && idleMove == IdleMove.None && routine == Routine.None && now >= idleNext && sideCat)
            {
                var roll = idleRandom.Next(20);
                idleStarted = now;
                idleSide = idleRandom.Next(2) == 0 ? -1 : 1;
                if (roll < 11 && StartWalk())
                {
                    idleMove = IdleMove.Wander;
                }
                else if (roll < 17)
                {
                    StartRoutine(now);
                    idleNext = now + 2f;
                }
                else
                {
                    // It turns round to you for a few seconds.
                    sideHoldUntil = -100;
                    idleMove = IdleMove.Look;
                }
            }
            else if (!sits && !busy && idleMove == IdleMove.None && routine == Routine.None && now >= idleNext)
            {
                // Walking about is the most common thing a pet does on its own; a fish drifts in its tank instead.
                var roll = idleRandom.Next(10);
                idleMove = !swims && !hosting && roll < 5 ? IdleMove.Wander
                    : Glad > .5f && roll < 7 ? IdleMove.Hop
                    : (IdleMove)(1 + idleRandom.Next(4));
                idleStarted = now;
                idleSide = idleRandom.Next(2) == 0 ? -1 : 1;
                if (idleMove == IdleMove.Wander && !StartWalk())
                    idleMove = IdleMove.Tilt;
            }

            // Turned to you (a tap, a stroke, a feeling), it stops where it is and walks on after.
            bool pauses = sits && (!SideReady || TurnsToYou(now));
            if (pauses && idleMove == IdleMove.Wander)
                idleStarted += Time.unscaledDeltaTime;
            float idleLength = idleMove == IdleMove.Look ? 2.6f : idleMove == IdleMove.Wander ? roamTime : 1.3f;
            float idleT = idleMove == IdleMove.None ? 0 : Mathf.Clamp01((now - idleStarted) / idleLength);
            float idleBell = Mathf.Sin(idleT * Mathf.PI);
            // The walk: eased along the floor, with steps (a trot, a scurry or hops) and a lean into the direction.
            float stepHop = 0;
            float stepLean = 0;
            // The body's own bends (PetBody): the head turns about the neck, the feet swing, the top leans.
            float headTurn = 0;
            float feet = 0;
            float lean = 0;
            float moving = 0;
            float stepClock = 0;
            var gait = Gait();
            bool penned = habitatBack != null && habitatBack.enabled;
            if (now < followUntil && !busy && !swims && !penned && !pauses)
            {
                // Following a finger: straight after it at a hurry, no easing, until it stops.
                if (idleMove != IdleMove.None)
                    idleMove = IdleMove.None;
                idleNext = now + 2f;
                float delta = followTo - roamX;
                // A shy pet keeps a little way back from your finger.
                if (Mathf.Abs(delta) > (trust == 0 ? .1f : .008f))
                {
                    roamDir = delta > 0 ? 1 : -1;
                    facing = roamDir * artFacing;
                    roamX += roamDir * Mathf.Min(Mathf.Abs(delta), gait.Speed * (Eagerness + .3f) * Time.unscaledDeltaTime);
                    moving = 1;
                }

                stepClock = now;
            }
            else if (idleMove == IdleMove.Wander)
            {
                float ease = idleT * idleT * (3 - 2 * idleT);
                roamX = Mathf.Lerp(roamFrom, roamTo, ease);
                moving = pauses ? 0 : Mathf.Clamp01(Mathf.Min(idleT, 1 - idleT) * 8);
                stepClock = now - idleStarted;
            }

            // Most are longer lying down than sitting up: as it lies down it shifts over, so that all of it stays on screen.
            if (restBlend > 0 && restSprite != null && !swims && !penned && visibleWidth > 0)
            {
                float half = restSprite.bounds.size.x * pixelScale * (float)RuntimeScale() * .5f / visibleWidth;
                float reach = Mathf.Lerp(.5f, Mathf.Max(0, .5f - half), resting);
                roamX = Mathf.Clamp(roamX, -HomeShare - reach, -HomeShare + reach);
            }

            if (moving > 0)
            {
                float step = stepClock * gait.Steps * Mathf.PI;
                stepHop = Mathf.Abs(Mathf.Sin(step)) * gait.Bounce * moving * (1 - .5f * Low + .35f * Glad);
                stepLean = (Mathf.Sin(step * 2) * gait.Rock - 4f * roamDir) * moving;
                // A waddle: the feet swing out on each step under a steadier head, and the body leans forward.
                feet = Mathf.Sin(step) * .035f * moving;
                headTurn -= Mathf.Sin(step) * 3f * moving;
                lean += .03f * artFacing * moving;
            }

            if (idleMove != IdleMove.None && (idleT >= 1 || busy))
            {
                // Arriving, it hops or picks something to do, unless it is already doing something (a trick or a life-event
                // move asked for on the way).
                if (idleMove == IdleMove.Wander && idleT >= 1 && hopOnArrival && routine == Routine.None)
                    boopStarted = now;
                else if (idleMove == IdleMove.Wander && idleT >= 1 && side > .5f && routine == Routine.None && !hosting)
                    StartRoutine(now);
                // Beside a guest, it turns to it.
                if (hosting && idleMove == IdleMove.Wander)
                    facing = artFacing;
                hopOnArrival = false;
                idleMove = IdleMove.None;
                idleNext = now + (sideCat && ShowsOff ? ShowsFor() : sideCat ? 1.2f + (float)idleRandom.NextDouble() * 2.5f
                        : 2.5f + (float)idleRandom.NextDouble() * 3.5f) *
                    (1 + Low) * (1 - .3f * Glad);
            }

            // (a cat or dog turns round behind its side view)
            if (!sits)
                facingShown = Mathf.MoveTowards(facingShown, facing, Time.unscaledDeltaTime * 10f);
            else if (side >= .99f)
                facingShown = facing;
            // A turn is a quick flip, not a squash: the pose never gets thinner than about a third of its width.
            float turnScale = (facingShown < 0 ? -1 : 1) * (.35f + .65f * Mathf.Abs(facingShown));

            // A head tilt is mostly the head, turning on the neck.
            float idleTilt = idleMove == IdleMove.Tilt ? 2f * idleSide * idleBell : 0;
            headTurn += idleMove == IdleMove.Tilt ? 13f * idleSide * idleBell : 0;
            float idleHop = idleMove == IdleMove.Hop ? Mathf.Abs(Mathf.Sin(idleT * Mathf.PI * 2)) * .35f * idleBell : 0;
            float idleStretch = idleMove == IdleMove.Stretch ? idleBell : 0;
            // Looking the other way flips the pose for a moment, with a quick turn at each end.
            float idleFlip = idleMove == IdleMove.Look && !sits ? (idleT > .12f && idleT < .88f ? -1 : 1) : 1;
            // After any care: a happy little bounce at the end of the cue.
            float happy = sinceCue > CueDuration * .6f && sinceCue < CueDuration && !shy
                ? Mathf.Sin((sinceCue - CueDuration * .6f) / (CueDuration * .4f) * Mathf.PI) * .25f
                : 0;
            float boopT = Mathf.Clamp01((now - boopStarted) / .7f);
            float boop = boopT < 1 ? Mathf.Sin(boopT * Mathf.PI) : 0;
            float boopHop = boop * Mathf.Abs(Mathf.Sin(boopT * Mathf.PI * 2)) * .3f;
            idleTilt += boop * Mathf.Sin(boopT * Mathf.PI * 4) * 2f;
            headTurn += boop * Mathf.Sin(boopT * Mathf.PI * 4) * 8f;
            hop = Mathf.Max(hop, swims ? boopHop * .5f : Mathf.Max(Mathf.Max(Mathf.Max(idleHop, happy), boopHop), stepHop));
            idleTilt += stepLean;
            float breath = Mathf.Sin(now * 2.1f) * Mathf.Lerp(.010f, .005f, resting);
            // Mood in the body: a low pet sits lower and lets out a slow sigh now and then; a happy one sways gently.
            float sigh = Mathf.Pow(Mathf.Max(0, Mathf.Sin(now * .9f)), 12) * .035f * Low * (1 - resting);
            float droop = .035f * Low * (1 - resting);
            idleTilt += Mathf.Sin(now * 1.7f) * 2f * Glad * (1 - resting);
            // Noticing a touch: a quick stretch up (ears up). Being stroked: a soft shiver, leaning into the hand.
            float perkT = (now - perkStarted) / .35f;
            float perk = perkT >= 0 && perkT < 1 ? Mathf.Sin(perkT * Mathf.PI) : 0;
            float strokeT = (now - purrStarted) / .6f;
            float stroked = strokeT >= 0 && strokeT < 1 ? Mathf.Sin(strokeT * Mathf.PI) : 0;
            purr += Mathf.Sin(now * 30f) * stroked;
            idleTilt += stroked * 1.5f * -roamDir;
            // Leaning its head into the hand (the bend is in the drawing's own space, mirrored when it faces left).
            headTurn += stroked * 9f * -roamDir * (facing < 0 ? -1 : 1);

            float scale = pixelScale * (float)RuntimeScale();
            float squash = 1 - .05f * eat + .03f * Mathf.Sin(pop * Mathf.PI);
            float home = visibleWidth * HomeShare;
            float x = home + (swims ? 0 : roamX * visibleWidth);
            float ground = x;
            float lift = 0;
            float wiggle = 0;
            float closer = 0;
            // A rabbit's binkies: a happy lap of the pen (little hops out to one side and back), then jumps with a twist.
            float sinceBinky = now - binkyStarted;
            float circuit = binkyCircuit ? CircuitTime : 0;
            if (binkies > 0 && sinceBinky < circuit + binkies * BinkyTime)
            {
                float poseLift = PoseHeight() * pixelScale * (float)RuntimeScale() / .32f;
                if (sinceBinky < circuit)
                {
                    float lap = sinceBinky / circuit;
                    x += Mathf.Sin(lap * Mathf.PI * 2) * visibleWidth * .14f;
                    hop = Mathf.Max(hop, Mathf.Abs(Mathf.Sin(sinceBinky * 12f)) * .05f * poseLift);
                }
                else
                {
                    float t = sinceBinky - circuit;
                    int index = Mathf.FloorToInt(t / BinkyTime);
                    float phase = (t - index * BinkyTime) / BinkyTime;
                    hop = Mathf.Max(hop, .2f * (1 - .1f * index) * Mathf.Sin(phase * Mathf.PI) * poseLift);
                    // the twist: a quick turn of the body mid-air, alternating sides
                    wiggle += (index % 2 == 0 ? 1 : -1) * 22f * Mathf.Sin(phase * Mathf.PI * 2);
                }
            }
            if (swims)
            {
                // A fish floats above the pebbles with a gentle bob and a slow drift, and sinks to rest among the plants.
                float unit = pixelScale / PixelsPerUnit;
                lift = swimHeight * unit * Mathf.Lerp(1f, .3f, resting) + Mathf.Sin(now * 1.6f) * .05f * (1 - resting * .7f);
                swimAside = Mathf.MoveTowards(swimAside, SwimAside(), Time.unscaledDeltaTime * .3f);
                x += (swimAside + Mathf.Sin(now * .35f) * .035f * (1 - resting)) * visibleWidth;
                // Following a finger: up to the glass, a little bigger, with a happy wiggle. A shy fish only watches.
                float follow = cue == PetVerb.FollowFinger && !shy ? active : 0;
                // The hello: back after a while, it swims to the glass and back.
                float sinceHello = now - helloStarted;
                float hello = sinceHello < 1.6f ? Mathf.Sin(Mathf.Clamp01(sinceHello / 1.6f) * Mathf.PI) : 0;
                closer = Mathf.Max(follow, hello) * .12f;
                wiggle = Mathf.Sin(now * 14f) * Mathf.Max(follow, hello) * 4f;
                // A sprinkle of food: it rises towards the surface to nibble.
                lift += eat * 40 * unit;
                // A wipe or a water change: a happy little twirl in the fresh, clear water.
                bool fresh = cue == PetVerb.WipeGlass || cue == PetVerb.WaterChange;
                wiggle += fresh ? Mathf.Sin(sinceCue * 5f) * active * 6f : 0;
            }

            // A feeling in the body. Shy: tucked in, head down and turned away. Hurt or sore: a flinch, then trembling. Angry:
            // puffed up, two stomps and a shake of the head. Scared: a jump, then a crouch and a shiver. Unsure: a head tilt.
            if (condition == CareCondition.Sick && Feeling == PetFeeling.None && now > nextWince && resting < .05f)
            {
                Feel(PetFeeling.Sore, 1.8f);
                nextWince = now + 9 + (float)idleRandom.NextDouble() * 7;
            }

            float feelAge = feelings.Age(now);
            float feel = feelings.Strength(now);
            float feelWide = 0, feelTall = 0;
            if (feelAge >= 0 && !swims)
            {
                switch (feelings.Feeling)
                {
                    case PetFeeling.Shy:
                        headTurn -= artFacing * 10f * feel;
                        feelTall -= .04f * feel;
                        idleTilt += Mathf.Sin(now * 2f) * 1.5f * feel;
                        break;
                    case PetFeeling.Hurt:
                    case PetFeeling.Sore:
                    {
                        var flinch = feelAge < .35f ? Mathf.Sin(feelAge / .35f * Mathf.PI) : 0;
                        feelTall -= .1f * flinch + .03f * feel;
                        feelWide += .05f * flinch;
                        idleTilt += Mathf.Sin(now * 42f) * feel;
                        headTurn -= artFacing * 6f * feel;
                        break;
                    }
                    case PetFeeling.Angry:
                        if (angryCat)
                        {
                            hop = 0;
                            feelWide += .035f * feel;
                            feelTall -= .04f * feel;
                            headTurn -= artFacing * 5f * feel;
                            break;
                        }
                        feelWide += .05f * feel;
                        feelTall += .03f * feel;
                        if (feelAge < 1f)
                            hop = Mathf.Max(hop, Mathf.Abs(Mathf.Sin(feelAge * Mathf.PI * 4)) * .12f);
                        headTurn += Mathf.Sin(now * 18f) * 6f * feel;
                        break;
                    case PetFeeling.Scared:
                        if (feelAge < .45f)
                            hop = Mathf.Max(hop, Mathf.Sin(feelAge / .45f * Mathf.PI) * .4f);
                        else
                        {
                            feelTall -= .06f * feel;
                            idleTilt += Mathf.Sin(now * 48f) * 1.4f * feel;
                        }

                        break;
                    case PetFeeling.Unsure:
                        headTurn += artFacing * 14f * feel;
                        break;
                }
            }

            // A cat on the move or busy with a routine shows its side view instead of the front drawing.
            // The wand brings out the yarn ball for a cat in side view; anything else busy turns it to face you.
            // (For a dog, the ball: a fetch it runs after in side view; and its walk.)
            bool wand = SidePlay && sinceCue < CueDuration && !shy;
            bool sideBusy = (sinceCue < CueDuration && !wand) || resting > .05f || !sits && now - reunionStarted < 2f ||
                now - binkyStarted < 4f;
            // The ball or yarn may wait a moment for a happy feeling (the sparkle after a game) to finish first.
            bool ball = SidePlay && sinceCue < CueDuration + 3f && !shy;
            float sideShown = UpdateSideView(now, x, x - roamX * visibleWidth, moving, sideBusy, ball, swims, penned);
            if (visitor != null)
            {
                // A visitor is a grown cat: it is drawn at the grown scale beside a kitten too.
                visitor.Tick(now, Time.unscaledDeltaTime, floorY, x - roamX * visibleWidth, visibleWidth,
                    SeatedHeight(PetStage.Grown), awakeDrawnShare > 0);
                if (visitor.Gone)
                    visitor = null;
            }
            if (sideShown > 0)
            {
                // (its shadow goes along where a walk or a game takes it)
                ground = Mathf.Lerp(ground, sideShownX, sideShown);
                SetAlpha(awake, (1 - resting) * (1 - sideShown) * seated);
                SetAlpha(rest, resting * (1 - sideShown));
            }

            // Eating: leaning in to the food with munching nods of the head. Grooming turns the head side to side.
            float munch = Mathf.Abs(Mathf.Sin(sinceCue * 9f)) * eat;
            headTurn -= artFacing * munch * 8f;
            lean += .03f * artFacing * eat;
            headTurn += 6f * groom;
            // Drowsy: every few seconds the head drops as it nods off, then lifts again.
            if (drowsy && !swims)
                headTurn -= artFacing * Mathf.Pow(Mathf.Max(0, Mathf.Sin(now * .8f)), 10) * 10f * (1 - resting);
            float tilted = 1.5f * groom + .6f * purr + wiggle + (swims ? 0 : idleTilt);
            float press = stroked;
            if (sits)
            {
                // Both paws on the floor: a tap or a mouthful presses its soft fur down a little, and that is all. Hurt or
                // scared, it trembles.
                hop = headTurn = lean = feet = tilted = 0;
                press = Mathf.Max(stroked, Mathf.Max(.6f * boop, .4f * munch));
                x += feelings.Feeling == PetFeeling.Hurt || feelings.Feeling == PetFeeling.Sore || feelings.Feeling == PetFeeling.Scared
                    ? Mathf.Sin(now * 44f) * .012f * feel
                    : 0;
            }

            rig.localPosition = new Vector3(x, floorY + lift + .32f * hop - .02f * eat, 0);
            rig.localRotation = Quaternion.Euler(0, 0, still * tilted);
            float wide = 1 + closer + .02f * eat - .04f * idleStretch + feelWide;
            float tall = (1 + closer) * (squash + breath + .07f * idleStretch + .05f * perk - .04f * stroked - droop + sigh + feelTall);
            rig.localScale = new Vector3(idleFlip * turnScale * scale * Mathf.Lerp(1, wide, still), scale * Mathf.Lerp(1, tall, still), 1);
            reactions.Show(now, (1 - resting) * (1 - sideShown));

            // Content squint: stroked, booped, purring or held. Excited sparkle: playing, a welcome, binkies or a happy hop.
            bool cued = sinceCue > .25f && sinceCue < CueDuration;
            bool content = !shy && (now - boopStarted < .9f || now - purrStarted < 1f ||
                (cued && (cue == PetVerb.Pet || cue == PetVerb.GentleHold)));
            bool excited = !shy && ((cued && (cue == PetVerb.Wand || cue == PetVerb.Fetch || cue == PetVerb.Walk ||
                    cue == PetVerb.FloorTime)) || now - reunionStarted < reunionBounces * bounceTime ||
                sinceBinky < circuit + binkies * BinkyTime || idleMove == IdleMove.Hop);
            UpdateBlink(now, resting, content, excited);
            var (faceAt, span) = FaceSpot();
            var restFace = restSprite != null
                ? new Vector2(restSprite.rect.width * .2f, restSprite.rect.height * .95f) / restSprite.pixelsPerUnit
                : faceAt;
            feelings.Show(now, faceAt, span, restFace, resting > .9f, excited && resting < .05f,
                resting < .05f && (now - purrStarted < 1.2f || (cued && cue == PetVerb.Pet)), swims, still);
            var bend = new PetBody.Bend
            {
                Head = swims ? 0 : headTurn * still,
                Lean = swims ? 0 : lean * still,
                Feet = swims ? 0 : feet * still,
                Breath = Mathf.Sin(now * 2.1f) * .022f * still,
                Squish = press,
                Ripple = swims ? .012f : 0,
                RipplePhase = now * 5f,
            };
            awakeBody?.Draw(bend);
            var standing = bend;
            bend.Lying = true;
            bend.Head = bend.Lean = bend.Feet = 0;
            bend.Breath = (Mathf.Sin(now * 1.3f) * .5f + .5f) * .035f;
            restBody?.Draw(bend);
            // The crown is on whichever of the two shows more.
            bool lies = rest.enabled && (!awake.enabled || rest.color.a > awake.color.a);
            var pose = lies ? rest : awake;
            if (crown.Worn && pose.enabled && pose.sprite != null && pose.sprite != placeholder)
            {
                var (top, turned) = PetBody.Follow(pose.sprite, lies ? restTop : awakeTop, lies ? bend : standing);
                crown.ShowFront(now, top, turned, PoseWidth() * crown.Width, pose.color.a);
            }
            else
            {
                crown.ShowFront(now, Vector2.zero, 0, 1, 0);
            }

            PlaceRoom(now);

            // A swimming pet has no contact shade on the floor. A cat's leap or dash takes it along.
            shade.enabled = !swims;
            var leap = reactions.Moved(now) * scale;
            float shadeWidth = PoseWidth() * scale * Mathf.Lerp(.78f, .62f, hop + leap.y / .32f);
            shade.transform.localPosition = new Vector3(ground + (rig.localScale.x < 0 ? -leap.x : leap.x), floorY - .03f, 0);
            shade.transform.localScale = new Vector3(Mathf.Max(.4f, shadeWidth), .34f, 1);

            // The health bubble floats above the pet's head, a little lower when it rests, on the side its words leave free
            // (NurseryPreview.PlaceFeeling), and inside the room. With no space above, in a short window, it goes beside the head.
            if (condition != CareCondition.Well)
            {
                var height = PoseHeight() * scale * Mathf.Lerp(1f, .78f, resting);
                var width = PoseWidth() * scale;
                var reach = visibleWidth * .5f - HealthBubble.Reach;
                healthSide = Mathf.MoveTowards(healthSide, ground > visibleWidth * .1f ? 1 : -1, Time.unscaledDeltaTime * 5);
                var up = floorY + lift + height + .18f;
                var lower = room == null ? 0 : Mathf.Max(0, up - room.HealthBubbleCeiling);
                var aside = Mathf.Lerp(width * .32f, width * .5f + HealthBubble.Reach, lower / .3f);
                healthBubble.Root.localScale = Vector3.one * .8f;
                healthBubble.Root.localPosition = new Vector3(Mathf.Clamp(ground + healthSide * aside, -reach, reach),
                    up - lower + Mathf.Sin(now * 1.8f) * .03f, 0);
            }
        }

        // The pen, cage or tank and the things that stand in the room, on its floor.
        private void PlaceRoom(float now)
        {
            // The habitat's haze layer (a fish's cloudy water, a rabbit's scattered hay) eases towards its strength.
            hazeShown = Mathf.MoveTowards(hazeShown, hazeTarget, Time.unscaledDeltaTime * .5f);
            if (habitatBack.enabled)
            {
                var place = new Vector3(visibleWidth * -.02f, floorY, 0);
                var size = new Vector3(pixelScale, pixelScale, 1);
                habitatBack.transform.localPosition = place;
                habitatBack.transform.localScale = size;
                habitatFront.transform.localPosition = place;
                habitatFront.transform.localScale = size;
                foreach (var layer in new[] { habitatHaze, habitatCastle })
                {
                    layer.transform.localPosition = place;
                    layer.transform.localScale = size;
                }

                habitatHaze.enabled = habitatHaze.sprite != null && hazeShown > .01f;
                habitatHaze.color = new Color(1, 1, 1, hazeShown);
            }

            machines?.Place(now, visibleWidth, floorY, habitatBack.enabled, swimHeight > 0);
            homeProps?.Place(visibleWidth, floorY, habitatBack.enabled, swimHeight > 0);
        }

        // The side view's sheets are in and the pet is a cat (CatWalk).
        private bool SideReady => catWalk != null && catWalk.Ready && look != null &&
            (look.Species == Species.Cat && !catWalk.IsDog || look.Species == Species.Dog && catWalk.IsDog);

        private bool DogSide => catWalk != null && catWalk.IsDog;

        // A touch, a stroke or a feeling: it faces you for it.
        private bool TurnsToYou(float now) => Feeling != PetFeeling.None || now - perkStarted < .35f || now - purrStarted < 1f ||
            now - boopStarted < .7f;

        // Care that is a game in side view: the wand's yarn ball, and for a dog the ball and its walk.
        private bool SidePlay => cue == PetVerb.Wand ||
            (cue == PetVerb.Fetch || cue == PetVerb.Walk) && look != null && look.Species == Species.Dog;

        // The side view (CatWalk): walks with the steps the distance asks for, does its own things when it stops, and
        // sits a while before turning back to the front drawing, or straight away for care, a tap, a stroke or a feeling.
        // home is the floor's middle (where roamX is 0). Returns how much of it shows (0 when the front drawing is the
        // whole pet).
        private float UpdateSideView(float now, float x, float home, float moving, bool busy, bool wand, bool swims, bool penned)
        {
            var renderer = catWalk?.Renderer;
            if (renderer == null)
                return 0;
            // (a pet that sits with a guest faces you)
            bool can = SideReady && !swims && !penned && !(hosting && moving <= 0);
            if (can && motionFor != catWalk.Shown)
            {
                motionFor = catWalk.Shown;
                catMotion = new CatMotion(Mathf.Max(1, motionFor.stridePx));
                catActivity = new CatActivity(motionFor.pawX, motionFor.pawY, motionFor.stage == "Young");
                routine = Routine.None;
            }

            sideHome = home;
            bool interrupted = busy || TurnsToYou(now) || !SitsStill && reunionBounces > 0 && now - reunionStarted < 2f;
            if (!can || interrupted)
            {
                EndRoutine();
                sideHoldUntil = -100;
            }
            else if (wand && playedCue != cueStarted && DogSide)
            {
                // The ball: the dog runs after it and brings it back, if there is room. Its walk: off it trots, and back.
                playedCue = cueStarted;
                DropQueuedMove();
                EndRoutine();
                StayUp(WokenForMove);
                // With no room to run for it, a play bow at the ball instead, or at least a hello.
                if (motionFor != null && FitDog(AskedShare, cue == PetVerb.Walk ? DogMotion.Kind.Walk : DogMotion.Kind.Fetch,
                    DogMotion.Kind.Play, DogMotion.Kind.Greet))
                {
                    lastDogKind = dogKind;
                    Begin(Routine.Dog, now);
                }
                else
                    sideHoldUntil = now + 2.5f;
            }
            else if (wand && playedCue != cueStarted && catActivity != null)
            {
                // The wand (or a cat that liked being tapped, PlayWithYou): it sits and bats at the yarn ball.
                playedCue = cueStarted;
                DropQueuedMove();
                EndRoutine();
                StayUp(WokenForMove);
                Begin(Routine.Play, now);
            }
            else if (pendingTrick.HasValue && catMotion != null)
            {
                var trick = pendingTrick.Value;
                pendingTrick = null;
                // It stops where it is to do it (a walk about under way would slide it along the floor), unless it is
                // making room for a visiting cat (Begin then decides: a move drawn where the pet is rides along).
                if (!Crowded())
                    idleMove = IdleMove.None;
                hopOnArrival = false;
                EndRoutine();
                // It may have waited for its side view: up for the whole move, counted from here.
                StayUp(WokenForMove);
                StartTrick(trick, now);
            }

            // A trick asked for while something else was on (care, a feeling) is dropped after a moment.
            if (pendingTrick.HasValue && now - pendingTrickAt > pendingTrickWait)
                pendingTrick = null;
            if (!pendingTrick.HasValue)
                pendingDogKind = null;

            bool walking = can && !interrupted && moving > 0;
            bool wanted = can && !interrupted && (walking || routine != Routine.None || now < sideHoldUntil);
            float dt = Time.unscaledDeltaTime;
            side = Mathf.MoveTowards(side, wanted ? 1 : 0, dt * 7f);
            if (side <= 0 || catMotion == null)
            {
                HideSideView();
                sideX = sideShownX = x;
                // Shown again, it starts standing, ready to step off.
                if (catMotion != null && motionFor != null && !wanted)
                    catMotion = new CatMotion(Mathf.Max(1, motionFor.stridePx));
                return 0;
            }

            float size = SideSize();
            float unit = size / CatWalk.PixelsPerUnit;
            float cellWidth = CatWalk.Cell * unit;
            float travel = x - sideX;
            sideX = x;
            if (walking && Mathf.Abs(travel) > 1e-5f)
                sideLeft = travel < 0;
            int frame;
            bool halfStep = false;
            float height = 1, drawX = x, drawY = floorY, tilt = 0;
            bool flip = sideLeft;
            bool toy = false;
            bool propWanted = false;
            if (DogSide)
                frame = DogFrame(now, dt, walking, travel, unit, ref drawX, ref drawY, ref tilt, ref flip, ref height, ref propWanted);
            else
            switch (routine)
            {
                case Routine.Groom:
                    catMotion.Tick(CatMotion.Goal.Groom, dt, 0, cellWidth);
                    frame = catMotion.Frame;
                    halfStep = catMotion.UseHalfStep;
                    if (catMotion.GroomComplete)
                        FinishRoutine(now);
                    break;
                case Routine.Nap:
                    // Lies down and dozes, then gets up and sits.
                    catMotion.Tick(CatMotion.Goal.Sleep, dt, 0, cellWidth);
                    frame = catMotion.Frame;
                    halfStep = catMotion.UseHalfStep;
                    height = catMotion.HeightScale;
                    propWanted = propName == "Quilt";
                    if (now >= napUntil)
                        FinishRoutine(now);
                    break;
                case Routine.Pounce:
                case Routine.Roll:
                case Routine.Knead:
                case Routine.TailChase:
                case Routine.Zoomies:
                case Routine.Butterfly:
                {
                    routineTime += dt;
                    var pose = SampleMoment(routine, routineTime);
                    float sign = momentLeft ? -1 : 1;
                    frame = pose.Frame;
                    height = pose.Height;
                    drawX = momentOrigin + sign * MomentAt(pose.X) * unit;
                    drawY = floorY + pose.Y * unit;
                    tilt = sign * pose.TiltDegrees;
                    flip = momentLeft ^ pose.Left;
                    if (pose.Prop != CatMoment.Item.None)
                    {
                        propName = pose.Prop.ToString();
                        propAt = new Vector2(momentOrigin + sign * MomentPropAt(pose.X, pose.PropX) * unit, floorY + pose.PropY * unit);
                        propWidth = pose.PropWidth * unit;
                        propLeft = momentLeft;
                        propWanted = true;
                    }

                    if (pose.Finished)
                    {
                        // It carries on from where the moment left it: there on the floor, facing the way it ended.
                        sideShownX = drawX;
                        sideLeft = flip;
                        var ended = routine;
                        routine = Routine.None;
                        PlaceAfterMoment(drawX);
                        catMotion = new CatMotion(Mathf.Max(1, motionFor.stridePx));
                        catMotion.Hold(frame);
                        if (ended == Routine.Knead)
                        {
                            // Kneaded the quilt, it settles down on it for a nap.
                            Begin(Routine.Nap, now);
                            napUntil = now + 8f + (float)idleRandom.NextDouble() * 8f;
                        }
                        else
                        {
                            FinishRoutine(now);
                        }

                        drawX = sideShownX;
                        tilt = 0;
                    }

                    break;
                }
                case Routine.None:
                    // Stopped, it sits down: the front drawing it turns back into is sitting too.
                    catMotion.Tick(walking ? CatMotion.Goal.Walk : CatMotion.Goal.Sit, dt, walking ? travel : 0, cellWidth);
                    frame = catMotion.Frame;
                    halfStep = catMotion.UseHalfStep;
                    height = catMotion.HeightScale;
                    break;
                default:
                    // An action sheet routine starts from sitting (frame 34) and ends there.
                    if (!routineBegun)
                    {
                        catMotion.Tick(CatMotion.Goal.Sit, dt, 0, cellWidth);
                        frame = catMotion.Frame;
                        halfStep = catMotion.UseHalfStep;
                        if (frame == 34)
                        {
                            catActivity.Begin(routine == Routine.Play ? CatActivity.Kind.Play
                                : routine == Routine.Scratch ? CatActivity.Kind.Scratch
                                : routine == Routine.Stretch ? CatActivity.Kind.Stretch
                                : routine == Routine.Yawn ? CatActivity.Kind.Yawn : CatActivity.Kind.Loaf);
                            routineBegun = true;
                        }
                    }
                    else
                    {
                        catActivity.Tick(dt);
                        frame = catActivity.Frame;
                        height = catActivity.HeightScale;
                        toy = routine == Routine.Play && catActivity.ToyVisible;
                        if (!catActivity.Active)
                            FinishRoutine(now);
                    }

                    break;
            }

            sideShownX = drawX;
            var drawing = catWalk.Frame(frame, halfStep);
            if (drawing == null)
                drawing = catWalk.Frame(frame = DogSide ? 20 : 32);
            renderer.sprite = drawing;
            renderer.flipX = flip;
            renderer.transform.localPosition = new Vector3(drawX, drawY, 0);
            renderer.transform.localRotation = Quaternion.Euler(0, 0, tilt);
            renderer.transform.localScale = new Vector3(size, size * height, 1);
            SetAlpha(renderer, side);
            crown.ShowSide(now, dt, CrownSpots.Of(motionFor, frame), flip,
                PoseWidth() * crown.Width * pixelScale * (float)RuntimeScale() / Mathf.Max(.01f, size), side);
            ShowProp(propWanted, dt);
            ShowYarn(toy, drawX, unit);
            return side;
        }

        private static CatMoment.Kind MomentOf(Routine routine) =>
            routine == Routine.Pounce ? CatMoment.Kind.Pounce
            : routine == Routine.Roll ? CatMoment.Kind.Roll
            : routine == Routine.Knead ? CatMoment.Kind.Knead
            : routine == Routine.TailChase ? CatMoment.Kind.TailChase
            : routine == Routine.Zoomies ? CatMoment.Kind.Zoomies
            : CatMoment.Kind.Butterfly;

        private static bool IsMoment(Routine routine) => routine >= Routine.Pounce;

        // Where a moment (or a dog's activity) has moved the pet at a time, in sheet pixels from where it began.
        private float MomentX(Routine kind, float t) => kind == Routine.Dog ? SampleDog(t).X : SampleMoment(kind, t).X;

        private DogMotion.Pose SampleDog(float t) =>
            DogMotion.Sample(dogKind, t, motionFor.stage == "Young", motionFor.sniffEdge, motionFor.sleepEdge);

        private CatMoment.Pose SampleMoment(Routine kind, float t) =>
            CatMoment.Sample(MomentOf(kind), t, motionFor.stage == "Young", motionFor.landingX, motionFor.cheekX, motionFor.curlEdge);

        // The side view's scale: its seated drawing (frame 34, drawn from the front portrait) as tall as the cat in the
        // front drawing, so turning to face you keeps its size; or else the standing cat SideHeight of the front drawing.
        private float SideSize() => SeatedHeight() / Mathf.Max(.01f,
            (awakeDrawnShare > 0 && catWalk.SeatHeight > 0 ? catWalk.SeatHeight : catWalk.StandHeight) / CatWalk.PixelsPerUnit);

        // How tall the cat in the front drawing is (or SideHeight of the drawing, unmeasured), in room units, at a stage's scale.
        private float SeatedHeight(PetStage? stage = null) =>
            (awakeDrawnShare > 0 ? awakeDrawnShare : SideHeight) * PoseHeight() * pixelScale *
            (float)(stage.HasValue ? RuntimeScale(stage.Value) : RuntimeScale());

        // Where the cat may stand in side view: its middle stays half its length and a margin inside the screen.
        private float SideReach() =>
            Mathf.Max(0, visibleWidth * .45f - catWalk.StandLength * .5f * SideSize() / CatWalk.PixelsPerUnit);

        // A moment's drawn x, squeezed toward where it starts when it has to cover less ground (momentSqueeze).
        private float MomentAt(float x) => momentStart + (x - momentStart) * momentSqueeze;

        // A moment fits if the whole of it stays on screen, starting where the cat is now: facing the way it faces, or
        // else turned round. Sets the moment's origin and facing; false when neither way fits. On a screen too narrow for
        // its run it may cover less ground than drawn, down to `least` of it (1: all of it; AskedShare, OwnShare). A
        // butterfly's flight is fitted on its own (FlightShare), and the pet faces the side with the more room for it.
        private bool FitMoment(Routine kind, float least = 1)
        {
            float duration = kind == Routine.Dog ? DogMotion.Duration(dogKind) : CatMoment.Duration(MomentOf(kind));
            bool butterfly = kind == Routine.Butterfly || kind == Routine.Dog && dogKind == DogMotion.Kind.Butterfly;
            float min = float.MaxValue, max = float.MinValue, contact = 0;
            for (float t = 0; t <= duration + .001f; t += .1f)
            {
                float at = MomentX(kind, t);
                min = Mathf.Min(min, at);
                max = Mathf.Max(max, at);
                // Its prop's gap to the pet where the pet meets it (the last time it shows): kept when the run is squeezed.
                if (!butterfly && MomentProp(kind, t, out float propX))
                    contact = propX - at;
            }

            float start = MomentX(kind, 0);
            float end = MomentX(kind, duration);
            float unit = SideSize() / CatWalk.PixelsPerUnit;
            float reach = SideReach();
            // The floor it may use: within reach of the room's middle, or no further out than it already stands, and on
            // its own side of a visiting cat.
            float lo = Mathf.Min(sideHome - reach, sideShownX), hi = Mathf.Max(sideHome + reach, sideShownX);
            if (VisitorEdge(out float edge, out float visitorSide))
            {
                float limit = sideHome + edge * visibleWidth;
                if (visitorSide < 0)
                    lo = Mathf.Max(lo, Mathf.Min(limit, sideShownX));
                else
                    hi = Mathf.Min(hi, Mathf.Max(limit, sideShownX));
            }

            // Where it ends, the front drawing takes over (a tap, care): that spot stays within the walk about's range, or
            // no further out than the pet already is (a dog by the side of the room still runs for its ball and comes back).
            float walk = Mathf.Max(WalkRange() * visibleWidth, Mathf.Abs(sideShownX - sideHome) + .001f);
            bool first = butterfly ? sideShownX > sideHome : sideLeft;
            bool found = false;
            float bestFlight = -1;
            foreach (var left in new[] { first, !first })
            {
                float sign = left ? -1 : 1;
                // The share of its ground it can cover this way: all of it, or what the room allows.
                float share = 1;
                if (least < 1)
                {
                    float ahead = sign > 0 ? hi - sideShownX : sideShownX - lo;
                    float behind = sign > 0 ? sideShownX - lo : hi - sideShownX;
                    if (max - start > 0)
                        share = Mathf.Min(share, ahead / ((max - start) * unit));
                    if (start - min > 0)
                        share = Mathf.Min(share, behind / ((start - min) * unit));
                    // and where it ends stays within the walk about's range
                    float drift = sign * (end - start) * unit, from = sideShownX - sideHome;
                    if (drift > 0)
                        share = Mathf.Min(share, (walk - from) / drift);
                    else if (drift < 0)
                        share = Mathf.Min(share, (walk + from) / -drift);
                    share = Mathf.Min(1, share * .98f);
                    if (share < least)
                        continue;
                }

                float origin = sideShownX - sign * start * unit;
                float a = origin + sign * (start + (min - start) * share) * unit;
                float b = origin + sign * (start + (max - start) * share) * unit;
                float stop = origin + sign * (start + (end - start) * share) * unit;
                if (Mathf.Min(a, b) < lo - .001f || Mathf.Max(a, b) > hi + .001f || Mathf.Abs(stop - sideHome) > walk)
                    continue;
                float flight = butterfly ? FlightShare(kind, duration, origin, sign, start, share, unit) : 1;
                // A shorter run leaves its flight more room (a dog leaps toward where its butterfly flies). The run
                // stays inside the floor and the walk range at a smaller share, since it was inside at the larger one.
                while (butterfly && flight < LeastFlight && share > least)
                {
                    share = Mathf.Max(least, share - .05f);
                    flight = FlightShare(kind, duration, origin, sign, start, share, unit);
                }

                if (butterfly && (flight < LeastFlight || flight <= bestFlight))
                    continue;
                momentOrigin = origin;
                momentLeft = left;
                momentStart = start;
                momentSqueeze = share;
                momentContact = contact;
                momentFlight = flight;
                found = true;
                bestFlight = flight;
                // Any facing that fits will do, but a butterfly takes the one with the more room for its flight.
                if (!butterfly || flight >= 1)
                    break;
            }

            return found;
        }

        // The prop a moment shows at t, and its drawn x (false when it shows none, or none drawn beside the pet).
        private bool MomentProp(Routine kind, float t, out float propX)
        {
            if (kind == Routine.Dog)
            {
                var dog = SampleDog(t);
                propX = dog.PropX;
                return dog.Prop == DogMotion.Item.Ball || dog.Prop == DogMotion.Item.Open || dog.Prop == DogMotion.Item.Folded;
            }

            var cat = SampleMoment(kind, t);
            propX = cat.PropX;
            return cat.Prop != CatMoment.Item.None;
        }

        // How near the pet a butterfly flies so it stays on screen: 1 as drawn, less to bring its whole flight (its gap
        // to the pet and its flutter) in toward the pet.
        private float FlightShare(Routine kind, float duration, float origin, float sign, float start, float share, float unit)
        {
            float margin = 26 * unit;
            float near = sideHome - visibleWidth * .5f + margin, far = sideHome + visibleWidth * .5f - margin;
            float flight = 1;
            for (float t = 0; t <= duration + .001f; t += .1f)
            {
                float at = MomentX(kind, t);
                if (!MomentProp(kind, t, out float propX))
                    continue;
                float body = origin + sign * (start + (at - start) * share) * unit;
                float gap = sign * (propX - at) * unit;
                if (gap > 1e-4f)
                    flight = Mathf.Min(flight, (far - body) / gap);
                else if (gap < -1e-4f)
                    flight = Mathf.Min(flight, (near - body) / gap);
            }

            return Mathf.Max(0, flight);
        }

        // A moment's prop, drawn where the moment puts it: beside the squeezed pet as it meets it, or a butterfly nearer.
        private float MomentPropAt(float x, float propX) =>
            IsButterflyMoment
                ? MomentAt(x) + (propX - x) * momentFlight
                : MomentAt(propX - momentContact) + momentContact;

        private bool IsButterflyMoment =>
            routine == Routine.Butterfly || routine == Routine.Dog && dogKind == DogMotion.Kind.Butterfly;

        // Takes the first of these dog moves that fits (dogKind), from where it stands.
        private bool FitDog(float least, params DogMotion.Kind[] kinds)
        {
            foreach (var kind in kinds)
            {
                dogKind = kind;
                if (FitMoment(Routine.Dog, least))
                    return true;
            }

            return false;
        }

        // A trick or life-event move still waiting, dropped (the ball came first).
        private void DropQueuedMove()
        {
            pendingTrick = null;
            pendingDogKind = null;
        }

        // Hands the cat's place back to the walk about (roamX) after a moment moved it.
        private void PlaceAfterMoment(float at)
        {
            if (visibleWidth <= 0)
                return;
            roamX = roamFrom = roamTo = (at - sideHome) / visibleWidth;
            sideX = at;
        }

        private void HideSideView()
        {
            catWalk.Renderer.enabled = false;
            crown.HideSide();
            catWalk.Toy.enabled = catWalk.Cord.enabled = catWalk.Stick.enabled = false;
            catWalk.Prop.enabled = false;
            propAlpha = 0;
            if (routine != Routine.Nap && !IsMoment(routine))
                propName = null;
        }

        // The moment's prop, behind the cat at its own size, fading in and out (the butterfly flaps its wings).
        private void ShowProp(bool wanted, float dt)
        {
            var prop = catWalk.Prop;
            propAlpha = Mathf.MoveTowards(propAlpha, wanted ? 1 : 0, dt * 4f);
            var sprite = propName == null ? null : CatWalk.PropSprite(propName);
            if (propAlpha <= 0 || sprite == null)
            {
                prop.enabled = false;
                if (propAlpha <= 0)
                    propName = null;
                return;
            }

            prop.sprite = sprite;
            prop.flipX = propLeft;
            float scale = propWidth / Mathf.Max(.01f, sprite.bounds.size.x);
            prop.transform.localPosition = new Vector3(propAt.x, propAt.y, 0);
            prop.transform.localScale = new Vector3(scale, scale, 1);
            SetAlpha(prop, propAlpha * side);
        }

        // The yarn ball on its cord, swinging from a wand above, while the cat bats at it (CatActivity's toy).
        private void ShowYarn(bool shown, float catX, float unit)
        {
            var ball = catWalk.Toy;
            var sprite = shown ? CatWalk.PropSprite("Yarn") : null;
            if (sprite == null)
            {
                ball.enabled = catWalk.Cord.enabled = catWalk.Stick.enabled = false;
                return;
            }

            float sign = sideLeft ? -1 : 1;
            const float floorFromTop = CatWalk.CellHeight - 27f;
            var at = new Vector3(catX + sign * (catActivity.ToyX - CatWalk.Cell / 2f) * unit,
                floorY + (floorFromTop - catActivity.ToyY) * unit, 0);
            var anchor = new Vector3(catX + sign * (catActivity.StringX - CatWalk.Cell / 2f) * unit,
                floorY + (floorFromTop - catActivity.StringY) * unit, 0);
            ball.sprite = sprite;
            float diameter = catActivity.ToyDiameter * unit / Mathf.Max(.01f, sprite.bounds.size.x);
            ball.transform.localPosition = at;
            ball.transform.localScale = new Vector3(diameter, diameter, 1);
            ball.transform.localRotation = Quaternion.Euler(0, 0, sign * catActivity.ToyAngleRadians * Mathf.Rad2Deg);
            SetAlpha(ball, side);
            float thickness = Mathf.Max(.012f, 2.2f * unit);
            Segment(catWalk.Cord, at, anchor, thickness);
            Segment(catWalk.Stick, anchor, anchor + new Vector3(0, 6f, 0), thickness);
        }

        private void Segment(SpriteRenderer line, Vector3 from, Vector3 to, float thickness)
        {
            var along = to - from;
            line.sprite = CatWalk.Line;
            line.color = new Color(.42f, .27f, .2f, side);
            line.enabled = true;
            line.transform.localPosition = from;
            line.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg - 90f);
            line.transform.localScale = new Vector3(thickness, along.magnitude, 1);
        }

        private void Begin(Routine kind, float now)
        {
            // The yarn, or a move, is done where it stands: a walk about under way stops (it would slide it along),
            // except one making room for a visiting cat, which a move drawn where the pet is (a stretch, the yarn) rides
            // along on. A moment is drawn from its own spot, so the walk stops for it and starts again after.
            if (idleMove == IdleMove.Wander && (IsMoment(kind) || !Crowded()))
            {
                idleMove = IdleMove.None;
                hopOnArrival = false;
            }

            if (kind == Routine.Groom)
                catMotion?.WashAgain();
            routine = kind;
            routineBegun = false;
            routineTime = 0;
            lastRoutine = kind;
            sideHoldUntil = now + .7f;
        }

        // When it stops after a walk about, or now and then where it is: one of the things cats do, picked for how it
        // feels (sleepy, happy or neither) and never the same twice running, or just a sit.
        private void StartRoutine(float now)
        {
            // Beside its bag it turns to that, not to the wall.
            if (company.HasValue && visitor == null)
                sideLeft = false;
            if (DogSide)
            {
                StartDogRoutine(now);
                return;
            }

            var roll = idleRandom.NextDouble();
            var pick = drowsy
                ? roll < .22 ? Routine.Yawn : roll < .42 ? Routine.Loaf : roll < .64 ? Routine.Knead : roll < .86 ? Routine.Nap : Routine.None
                : Glad > .5f
                    ? roll < .14 ? Routine.Zoomies : roll < .28 ? Routine.TailChase : roll < .4 ? Routine.Pounce
                    : roll < .5 ? Routine.Roll : roll < .58 ? Routine.Butterfly : roll < .7 ? Routine.Groom
                    : roll < .78 ? Routine.Scratch : roll < .86 ? Routine.Stretch : Routine.None
                    : roll < .18 ? Routine.Groom : roll < .27 ? Routine.Scratch : roll < .36 ? Routine.Stretch
                    : roll < .46 ? Routine.Roll : roll < .53 ? Routine.TailChase : roll < .6 ? Routine.Pounce
                    : roll < .65 ? Routine.Zoomies : roll < .71 ? Routine.Butterfly : roll < .78 ? Routine.Loaf
                    : roll < .82 ? Routine.Yawn : roll < .86 ? Routine.Knead : Routine.None;
            if (pick != Routine.None && pick == lastRoutine)
                pick = pick == Routine.Groom ? Routine.Stretch : Routine.Groom;
            // A run wider than the room covers less ground (OwnShare); zoomies with no room for even that chase their
            // tail on the spot; anything else that does not fit becomes a wash (or a loaf), never the same twice running.
            bool canMoment = catWalk.HasMoments && motionFor != null;
            if (IsMoment(pick) && !(canMoment && FitMoment(pick, OwnShare)))
            {
                pick = pick == Routine.Zoomies && lastRoutine != Routine.TailChase && canMoment &&
                    FitMoment(Routine.TailChase, OwnShare)
                        ? Routine.TailChase
                        : drowsy ? Routine.Loaf : Routine.Groom;
                if (pick == lastRoutine)
                    pick = pick == Routine.Groom ? Routine.Stretch : Routine.Groom;
            }
            if (pick == Routine.None)
            {
                // Just sits a while, looking about.
                lastRoutine = Routine.None;
                sideHoldUntil = now + SitsSideways();
                return;
            }

            Begin(pick, now);
            if (pick == Routine.Nap)
                napUntil = now + 6f + (float)idleRandom.NextDouble() * 8f;
        }

        // A trick's move: the dog activity or cat routine it is drawn with. One that needs room the pet has not got falls
        // back to a move done on the spot (a dog's hello, a cat's stretch).
        private void StartTrick(PetTrick trick, float now)
        {
            if (DogSide)
            {
                var asked = pendingDogKind;
                pendingDogKind = null;
                dogKind = asked ?? trick switch
                {
                    PetTrick.DogPaw => DogMotion.Kind.Paw,
                    PetTrick.DogShake => DogMotion.Kind.Shake,
                    PetTrick.DogBeg => DogMotion.Kind.Beg,
                    PetTrick.DogRoll => DogMotion.Kind.Roll,
                    PetTrick.DogSing => DogMotion.Kind.Howl,
                    PetTrick.DogBow => DogMotion.Kind.Play,
                    PetTrick.DogFetch => DogMotion.Kind.Fetch,
                    PetTrick.DogZoomies => DogMotion.Kind.Zoomies,
                    // Showtime tricks, on the nearest drawn move until their own art arrives.
                    PetTrick.DogPlayDead => DogMotion.Kind.Roll,
                    PetTrick.DogSpin => DogMotion.Kind.Play,
                    PetTrick.DogHighFive => DogMotion.Kind.Paw,
                    PetTrick.DogWave => DogMotion.Kind.Paw,
                    PetTrick.DogDance => DogMotion.Kind.Beg,
                    PetTrick.DogPeekaboo => DogMotion.Kind.Wash,
                    _ => DogMotion.Kind.Greet,
                };
                // Without room for it: a lively run (zoomies, the ball) becomes a play bow, anything else (or a play bow
                // with no room either) a hello.
                var wanted = dogKind;
                bool lively = wanted == DogMotion.Kind.Zoomies || wanted == DogMotion.Kind.Fetch;
                if (motionFor != null && (lively
                        ? FitDog(AskedShare, wanted, DogMotion.Kind.Play, DogMotion.Kind.Greet)
                        : FitDog(AskedShare, wanted, DogMotion.Kind.Greet)))
                {
                    lastDogKind = dogKind;
                    Begin(Routine.Dog, now);
                }
                else
                {
                    sideHoldUntil = now + 2.5f;
                }

                return;
            }

            var pick = trick switch
            {
                PetTrick.CatLoaf => Routine.Loaf,
                PetTrick.CatYawn => Routine.Yawn,
                PetTrick.CatScratch => Routine.Scratch,
                PetTrick.CatRoll => Routine.Roll,
                PetTrick.CatPounce => Routine.Pounce,
                PetTrick.CatKnead => Routine.Knead,
                PetTrick.CatChase => Routine.TailChase,
                PetTrick.CatCatch => Routine.Butterfly,
                PetTrick.CatZoomies => Routine.Zoomies,
                // Showtime tricks, on the nearest drawn move until their own art arrives.
                PetTrick.CatPlayDead => Routine.Roll,
                PetTrick.CatSpin => Routine.TailChase,
                PetTrick.CatHighFive => Routine.Butterfly,
                PetTrick.CatWave => Routine.Butterfly,
                PetTrick.CatSitPretty => Routine.Groom,
                PetTrick.CatPeekaboo => Routine.Groom,
                _ => Routine.Stretch,
            };
            bool fitted = IsMoment(pick) && catWalk.HasMoments && motionFor != null &&
                FitMoment(pick, pick == Routine.Zoomies ? AskedCatRunShare : AskedShare);
            // Zoomies on a screen too narrow for the run: it chases its tail on the spot instead.
            if (IsMoment(pick) && !fitted && pick == Routine.Zoomies && catWalk.HasMoments && motionFor != null &&
                FitMoment(Routine.TailChase, AskedShare))
            {
                pick = Routine.TailChase;
                fitted = true;
            }

            if (IsMoment(pick) && !fitted)
                pick = Routine.Stretch;
            if (catActivity == null && !IsMoment(pick))
            {
                sideHoldUntil = now + 2.5f;
                return;
            }

            Begin(pick, now);
        }

        // The dog moves that are tricks: done on its own only once learned.
        private static PetTrick? TrickOf(DogMotion.Kind kind) =>
            kind == DogMotion.Kind.Paw ? PetTrick.DogPaw
            : kind == DogMotion.Kind.Beg ? PetTrick.DogBeg
            : kind == DogMotion.Kind.Roll ? PetTrick.DogRoll
            : kind == DogMotion.Kind.Howl ? PetTrick.DogSing
            : (PetTrick?)null;

        // A dog's turn of the same: something dogs do, for how it feels, never the same twice running, or just a sit.
        private void StartDogRoutine(float now)
        {
            var roll = idleRandom.NextDouble();
            DogMotion.Kind? pick = drowsy
                ? roll < .25 ? DogMotion.Kind.Wash : roll < .45 ? DogMotion.Kind.Chew : roll < .6 ? DogMotion.Kind.Roll : (DogMotion.Kind?)null
                : Glad > .5f
                    ? roll < .14 ? DogMotion.Kind.Zoomies : roll < .28 ? DogMotion.Kind.Play : roll < .4 ? DogMotion.Kind.Roll
                    : roll < .5 ? DogMotion.Kind.Butterfly : roll < .6 ? DogMotion.Kind.Greet : roll < .68 ? DogMotion.Kind.Shake
                    : roll < .76 ? DogMotion.Kind.Beg : roll < .84 ? DogMotion.Kind.Paw : roll < .9 ? DogMotion.Kind.Howl
                    : (DogMotion.Kind?)null
                    : roll < .16 ? DogMotion.Kind.Sniff : roll < .28 ? DogMotion.Kind.Scratch : roll < .4 ? DogMotion.Kind.Chew
                    : roll < .5 ? DogMotion.Kind.Greet : roll < .6 ? DogMotion.Kind.Wash : roll < .68 ? DogMotion.Kind.Shake
                    : roll < .76 ? DogMotion.Kind.Paw : roll < .82 ? DogMotion.Kind.Beg : roll < .86 ? DogMotion.Kind.Howl
                    : roll < .92 ? DogMotion.Kind.Roll : (DogMotion.Kind?)null;
            // A trick it has not learned yet: a sniff about instead.
            if (pick.HasValue && TrickOf(pick.Value) is PetTrick unlearned && !knownTricks.Contains(unlearned))
                pick = DogMotion.Kind.Sniff;
            if (pick == lastDogKind)
                pick = pick == DogMotion.Kind.Greet ? DogMotion.Kind.Shake : DogMotion.Kind.Greet;
            if (pick.HasValue && motionFor != null)
            {
                // A run wider than the room covers less ground (OwnShare); one with no room even for that is a play bow
                // (zoomies) or a hello on the spot, and a hello twice running a shake instead.
                bool fits = pick.Value == DogMotion.Kind.Zoomies
                    ? FitDog(OwnShare, pick.Value, DogMotion.Kind.Play, DogMotion.Kind.Greet)
                    : FitDog(OwnShare, pick.Value, DogMotion.Kind.Greet);
                if (fits && dogKind == lastDogKind && dogKind != pick.Value)
                    fits = FitDog(OwnShare, dogKind == DogMotion.Kind.Greet ? DogMotion.Kind.Shake : DogMotion.Kind.Greet);
                if (fits)
                {
                    lastDogKind = dogKind;
                    Begin(Routine.Dog, now);
                    return;
                }
            }

            // Just sits a while, looking at you.
            lastRoutine = Routine.None;
            sideHoldUntil = now + SitsSideways();
        }

        // A dog's side view for this frame: its walk while it moves, an activity, or sitting facing you (frame 20, its
        // portrait's own pose) when it stops. Returns the frame and sets where and how it is drawn.
        private int DogFrame(float now, float dt, bool walking, float travel, float unit, ref float drawX, ref float drawY,
            ref float tilt, ref bool flip, ref float height, ref bool propWanted)
        {
            bool young = motionFor != null && motionFor.stage == "Young";
            if (routine != Routine.Dog)
            {
                if (!walking)
                    return 20;
                dogWalked += Mathf.Abs(travel) / Mathf.Max(1e-5f, unit);
                return DogMotion.WalkFrame(dogWalked, young);
            }

            routineTime += dt;
            var pose = SampleDog(routineTime);
            float sign = momentLeft ? -1 : 1;
            height = pose.Height;
            drawX = momentOrigin + sign * MomentAt(pose.X) * unit;
            drawY += pose.Y * unit;
            tilt = sign * pose.TiltDegrees;
            flip = momentLeft ^ pose.Left;
            if (pose.Prop == DogMotion.Item.Ball || pose.Prop == DogMotion.Item.Open || pose.Prop == DogMotion.Item.Folded)
            {
                propName = pose.Prop.ToString();
                propAt = new Vector2(momentOrigin + sign * MomentPropAt(pose.X, pose.PropX) * unit, floorY + pose.PropY * unit);
                propWidth = pose.PropWidth * unit;
                propLeft = momentLeft;
                propWanted = true;
            }

            if (pose.Finished)
            {
                // It carries on from where it got to, facing the way it ended.
                sideShownX = drawX;
                sideLeft = flip;
                routine = Routine.None;
                PlaceAfterMoment(drawX);
                FinishRoutine(now);
                tilt = 0;
                drawY = floorY;
                height = 1;
                return 20;
            }

            return pose.Frame;
        }

        // A routine done: it sits on a while in side view, then turns back to the front drawing unless it has found
        // something else to do by then.
        private void FinishRoutine(float now)
        {
            routine = Routine.None;
            routineBegun = false;
            sideHoldUntil = now + SitsSideways();
            idleNext = Mathf.Max(idleNext, now + (ShowsOff ? ShowsFor() : 1.2f));
        }

        // Its side view is drawn without what it wears. With a present from a trip on, it turns round to you as soon as it
        // stops, and stays so for a while.
        private bool ShowsOff => look != null && PetTrips.IsPresent(look.Accessory);
        private float ShowsFor() => 4f + (float)idleRandom.NextDouble() * 4f;
        private float SitsSideways() => ShowsOff ? .4f : 2.5f + (float)idleRandom.NextDouble() * 3f;

        // Stopped short (care, a tap, a new look): an action is cancelled, and a moment that moved the cat leaves it where
        // it was showing.
        private void EndRoutine()
        {
            if (routine != Routine.None)
                catActivity?.Cancel();
            if (IsMoment(routine))
                PlaceAfterMoment(sideShownX);
            routine = Routine.None;
            routineBegun = false;
            routineTime = 0;
        }

        // While a neighbourhood cat is coming in or settled: the furthest the pet's middle may go towards it (roamX, a share
        // of the visible width from the middle), keeping the two cats apart, and the visitor's side (-1 left, 1 right). What
        // the interface stands in the room (StandLeftOf) is kept clear of in the same way.
        private bool VisitorEdge(out float edge, out float visitorSide)
        {
            edge = visitorSide = 0;
            bool calls = visitor != null && visitor.Settling;
            if (!calls && !company.HasValue || visibleWidth <= 0 || look == null || swimHeight > 0)
                return false;
            float front = PoseWidth() * pixelScale * (float)RuntimeScale() * .5f;
            float back = SideReady ? catWalk.StandLength * .5f * SideSize() / CatWalk.PixelsPerUnit : 0;
            float half = Mathf.Max(front, back);
            if (!calls)
            {
                // (the middle of its walk is a little to the left of the screen's)
                visitorSide = 1;
                edge = company.Value - .5f - HomeShare - half / visibleWidth - .01f;
                return true;
            }

            visitorSide = visitor.Side;
            edge = visitorSide * (CatVisitor.SpotShare - (visitor.HalfLength + half) / visibleWidth - .03f);
            return true;
        }

        private float KeepFromVisitor(float to)
        {
            if (!VisitorEdge(out float edge, out float visitorSide))
                return to;
            return visitorSide < 0 ? Mathf.Max(to, edge) : Mathf.Min(to, edge);
        }

        // The pet stands where a visiting cat is coming to settle.
        private bool Crowded()
        {
            if (!VisitorEdge(out float edge, out float visitorSide))
                return false;
            return visitorSide < 0 ? roamX < edge - .02f : roamX > edge + .02f;
        }

        // How far from the middle (a share of the visible width) the pet may roam with its front drawing on screen.
        private float WalkRange()
        {
            float half = PoseWidth() * pixelScale * (float)RuntimeScale() * .5f / Mathf.Max(.01f, visibleWidth);
            // (with a guest beside it, it moves up right to the edge)
            return habitatBack != null && habitatBack.enabled ? .07f : Mathf.Clamp(.5f - half - (hosting ? .01f : .05f), 0, .3f);
        }

        // Picks a new spot along the floor and starts walking there; false when there is no room to move. A pet in a
        // pen or cage (rabbit, hamster) potters about inside it; others cross the room, staying on screen.
        private bool StartWalk()
        {
            float range = WalkRange();
            if (range < .03f || StaysPut)
                return false;
            // While a neighbourhood cat is in, the pet keeps to its own side of the room.
            float lo = -range, hi = range;
            if (VisitorEdge(out float edge, out float visitorSide))
            {
                if (visitorSide < 0)
                    lo = Mathf.Min(Mathf.Max(lo, edge), hi);
                else
                    hi = Mathf.Max(Mathf.Min(hi, edge), lo);
            }

            float to = roamX;
            bool outOfBounds = roamX < lo - .01f || roamX > hi + .01f;
            for (int i = 0; i < 6 && (Mathf.Abs(to - roamX) < (hi - lo) * .225f || to < lo || to > hi); i++)
                to = lo + (float)idleRandom.NextDouble() * (hi - lo);
            to = Mathf.Clamp(to, lo, hi);
            if (Mathf.Abs(to - roamX) < .02f && !outOfBounds)
                return false;
            roamFrom = roamX;
            roamTo = to;
            roamDir = to > roamX ? 1 : -1;
            facing = roamDir * artFacing;
            roamTime = Mathf.Clamp(Mathf.Abs(to - roamX) / (Gait().Speed * (1 - .4f * Low)), 1.2f, 6f);
            return true;
        }

        // Where the head points: the top of the silhouette against the whole, in bottom-up RGBA rows. A head well to one
        // side means a three-quarter view facing that way; anything near the middle counts as facing right.
        private static float FacingOf(byte[] pixels, int width, int height)
        {
            int top = -1, bottom = height;
            for (int y = height - 1; y >= 0 && top < 0; y--)
                for (int x = 0; x < width; x++)
                    if (pixels[(y * width + x) * 4 + 3] > 128) { top = y; break; }
            for (int y = 0; y < height && bottom == height; y++)
                for (int x = 0; x < width; x++)
                    if (pixels[(y * width + x) * 4 + 3] > 128) { bottom = y; break; }
            if (top < 0 || top <= bottom)
                return 1;
            double headSum = 0, bodySum = 0;
            long headCount = 0, bodyCount = 0;
            int headFrom = top - (top - bottom) * 2 / 5;
            for (int y = bottom; y <= top; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    if (pixels[(y * width + x) * 4 + 3] <= 128)
                        continue;
                    bodySum += x;
                    bodyCount++;
                    if (y >= headFrom)
                    {
                        headSum += x;
                        headCount++;
                    }
                }
            }

            if (headCount == 0 || bodyCount == 0)
                return 1;
            var lean = (headSum / headCount - bodySum / bodyCount) / width;
            return lean < -.03 ? -1 : 1;
        }

        // How each kind of pet gets about: steps per second, bounce (in hops), side-to-side rock and speed (visible
        // widths per second). Cats pad, dogs trot, hamsters scurry, rabbits hop.
        private (float Steps, float Bounce, float Rock, float Speed) Gait()
        {
            // A smaller pet takes smaller steps, and hops less high.
            var share = look == null ? 1 : RoomShare(look.Species, look.Stage);
            switch (look?.Species ?? Species.Cat)
            {
                case Species.Dog: return (5.5f, .16f * share, 3f, .16f * share);
                case Species.Hamster: return (9f, .07f * share, 2f, .1f * share);
                case Species.Rabbit: return (2.2f, .55f * share, 1.5f, .12f * share);
                default: return (4.5f, .1f * share, 3.5f, .12f * share);
            }
        }

        // The awake pose's size; while only the rest pose is built (a pet shown resting), it is estimated from that
        // rest pose rather than the invisible placeholder blob.
        private float PoseHeight()
        {
            if (awakeSprite != null)
                return awakeSprite.bounds.size.y;
            if (restSprite != null)
                return restSprite.bounds.size.y / .78f;
            return awake.sprite == null ? 3f : awake.sprite.bounds.size.y;
        }

        // How large a pet is in its own room, as a share of how it is drawn: small enough to have the floor to move about on, and
        // once it is grown still no more than a quarter of what one sees. One in a pen, a cage or a tank is small already. On Home
        // it is as drawn, and the camera does the rest (NurseryVisuals.SetOpenBand).
        private const float YoungShare = .72f, GrownShare = .62f, PennedShare = .82f;
        private bool closeUp;

        public void SetCloseUp(bool near) => closeUp = near;

        private float RoomShare(Species species, PetStage stage) => closeUp ? 1
            : species != Species.Cat && species != Species.Dog ? PennedShare : stage == PetStage.Grown ? GrownShare : YoungShare;

        private double RuntimeScale() => RuntimeScale(look?.Stage ?? PetStage.Young);

        private double RuntimeScale(PetStage stage)
        {
            var share = RoomShare(look?.Species ?? Species.Cat, stage);
            if (look != null && layouts.TryGetValue(look.Species, out var layout))
                return layout.RuntimeScale(stage) * share;
            return (stage == PetStage.Grown ? .7 : .55) * share;
        }

        // The unscaled width of the shown pose (pose art is 100 pixels per unit).
        private float PoseWidth()
        {
            var sprite = awakeSprite != null ? awakeSprite : restSprite != null ? restSprite : awake.sprite;
            return sprite == null ? 4.2f : sprite.bounds.size.x;
        }

        private Color PlaceholderTint()
        {
            if (look == null)
                return Color.white;
            var coat = PetPalette.FallbackCoat(look.Coat);
            return new Color((float)coat.R / 255f, (float)coat.G / 255f, (float)coat.B / 255f, 1);
        }

        private static void SetAlpha(SpriteRenderer layer, float alpha)
        {
            layer.enabled = alpha > 0 && layer.sprite != null;
            var color = layer.color;
            layer.color = new Color(color.r, color.g, color.b, alpha);
        }

        private void DiscardLook()
        {
            foreach (var asset in lookAssets)
                Destroy(asset);
            lookAssets.Clear();
            reactions?.Forget();
            awakeSprite = null;
            awakeDrawnShare = 0;
            restDrawn = Rect.zero;
            facesDue = null;
            System.Array.Clear(faceSprites, 0, faceSprites.Length);
            restSprite = null;
            awakeFailed = false;
            restFailed = false;
            if (awake != null)
                awake.sprite = null;
            if (rest != null)
                rest.sprite = null;
        }

        private void ReleaseBuildScratch()
        {
            // Runtime textures are not assets, so they can be freed immediately.
            if (decoder != null)
                DestroyImmediate(decoder);
            decoder = null;
            composer?.Release();
        }

        private static void DestroySprite(Sprite sprite)
        {
            if (sprite == null)
                return;
            var texture = sprite.texture;
            Destroy(sprite);
            if (texture != null)
                Destroy(texture);
        }

        // A soft rounded blob: the contact shade (feathered) and the placeholder body.
        private Sprite SoftShape(bool feather)
        {
            const int size = 64;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + .5f) / size - .5f;
                    float dy = (y + .5f) / size - .5f;
                    float distance = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Mathf.Clamp01((.49f - distance) / (feather ? .49f : .03f));
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            // The shade is one unit across and centered; the placeholder is about as big as the pose art and
            // stands on the floor like it.
            var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, feather ? .5f : 0),
                feather ? size : size / 4.2f, 0, SpriteMeshType.FullRect, Vector4.zero, false);
            generatedAssets.Add(sprite);
            generatedAssets.Add(texture);
            return sprite;
        }

        private static SpriteRenderer AddLayer(Transform parent, string name, Sprite sprite, Color tint, int order)
        {
            var layer = new GameObject(name).AddComponent<SpriteRenderer>();
            layer.transform.SetParent(parent, false);
            layer.sprite = sprite;
            layer.color = tint;
            layer.sortingOrder = order;
            return layer;
        }

        private void OnDisable()
        {
            if (room != null)
                room.SetPetHeight(0);
            // Hiding the pet stops the side view's download; it starts again in OnEnable.
            catWalk?.Pause();
            reactionPictures?.Pause();
            reactions?.End();
            SendVisitorHome();
        }

        private void OnDestroy()
        {
            catWalk?.Clear();
            reactions?.Destroy();
            SendVisitorHome();
            awakeBody?.Destroy();
            restBody?.Destroy();
            DiscardHabitat();
            DiscardLook();
            ReleasePortraits();
            ReleaseBuildScratch();
            foreach (var asset in generatedAssets)
                Destroy(asset);
            generatedAssets.Clear();
        }

        // The parts of a look that change its pixels: breed, the coat actually rendered, the accessory
        // that has art, its accent and the stage.
        private sealed class Look : System.IEquatable<Look>
        {
            private Look(Species species, PetBreed breed, PetCoat coat, PetCoat drawnCoat, PetAccessory accessory, Outfit accent,
                PetStage stage, CoatState fur)
            {
                Fur = fur;
                Species = species;
                Breed = breed;
                Coat = coat;
                DrawnCoat = drawnCoat;
                Accessory = accessory;
                Accent = accent;
                Stage = stage;
            }

            public Species Species { get; }
            public PetBreed Breed { get; }
            public PetCoat Coat { get; }
            // The coat whose drawings it is made from: its own, or for a palette coat the one the dye goes over (PaletteDye).
            public PetCoat DrawnCoat { get; }
            public bool IsDyed => DrawnCoat != Coat;
            public PetAccessory Accessory { get; }
            public Outfit Accent { get; }
            public PetStage Stage { get; }
            public CoatState Fur { get; }

            // A saved coat or accessory the catalog no longer offers renders with the breed default.
            public static Look Of(PetAppearance appearance, PetCatalog catalog, PetStage stage, CoatState fur = CoatState.Neat)
            {
                var coat = appearance.Coat;
                var drawnCoat = coat;
                var accessory = appearance.Accessory;
                if (catalog.TryGet(appearance.Breed, out var breed))
                {
                    coat = catalog.EffectiveCoat(appearance);
                    drawnCoat = Drops.IsPaletteCoat(coat) ? PaletteDye.Over(breed.Breed, breed.Coats) : coat;
                    accessory = catalog.EffectiveAccessory(appearance);
                }

                return new Look(appearance.Species, appearance.Breed, coat, drawnCoat, accessory, appearance.AccessoryAccent, stage, fur);
            }

            // The same look with nothing on.
            public Look Undressed => new Look(Species, Breed, Coat, DrawnCoat, PetAccessory.None, Accent, Stage, Fur);

            // The same look with its coat trimmed.
            public Look Trimmed => new Look(Species, Breed, Coat, DrawnCoat, Accessory, Accent, Stage, CoatState.Neat);

            public bool SameLook(Look other) =>
                other != null && Species == other.Species && Breed == other.Breed && Coat == other.Coat &&
                Accessory == other.Accessory && Accent == other.Accent && Fur == other.Fur;

            public bool Equals(Look other) => SameLook(other) && Stage == other.Stage;

            public override bool Equals(object obj) => Equals(obj as Look);

            public override int GetHashCode() =>
                (((((int)Breed * 31 + (int)Coat) * 31 + (int)Accessory) * 31 + (int)Accent) * 31 + (int)Stage) * 31 + (int)Fur;
        }

        private readonly struct Portrait
        {
            public Portrait(Look key, Sprite sprite, bool resting, bool large, PetEyes.Face? face, Rect box, float head, Vector3 eye, Vector2 crown)
            {
                Crown = crown;
                Face = face;
                Key = key;
                Sprite = sprite;
                Resting = resting;
                Large = large;
                Box = box;
                Head = head;
                Eye = eye;
            }

            public Look Key { get; }
            public Sprite Sprite { get; }
            public bool Resting { get; }
            public bool Large { get; }
            // The face it makes; null as it is drawn.
            public PetEyes.Face? Face { get; }
            // The part of the picture the pet fills, how far across its head is, and a fish's eye (PortraitBox).
            public Rect Box { get; }
            public float Head { get; }
            public Vector3 Eye { get; }
            public Vector2 Crown { get; }
        }
    }
}
