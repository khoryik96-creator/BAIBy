using System;
using BAIby.Simulation;
using BAIby.Simulation.Pets;
using UnityEngine;

namespace BAIby.Character
{
    // What a pet in the Big House does once it is where it was asked to be. Romp: it plays with a friend in front of it, a
    // cat with its paw and a dog with a bow.
    public enum HouseAct { Sit, Eat, Sleep, Pose, Romp }

    // One small pet in the Big House: where it is on the floor plan (HousePlan), what it is up to and how it is drawn just
    // now. Left alone it strolls about, sits, washes, stretches and dozes; asked, it goes to its bowl or into the big bed, or
    // runs after the ball. It walks with its own side-view drawings (HouseArt). A rabbit, a hamster and any look without them
    // keeps to its place as it is drawn in its own room, awake or asleep, and is carried to bed and to a family photo: a still
    // picture that slid over the floor would look like cardboard.
    public sealed class HousePet
    {
        private enum Mode { Roam, Go, Stay, Chase, Swat }
        private enum Idle { Sit, Face, Doze, Wash, Stretch, Yawn, Loaf, Scratch, Roll, Greet, Chew, Shake }

        // Units of the plan a second, at depth 1.
        private const float WalkSpeed = 118;
        private const float HurrySpeed = 205;
        private const float RunSpeed = 430;

        private readonly MonoBehaviour host;
        private readonly System.Random random;
        private HouseArt art;
        private CatWalk.Entry entry;
        private CatMotion motion;
        private CatActivity activity;
        private float build = 1;
        private float seat = 178;
        private Sprite awake, rest;
        private Rect awakeBox, restBox;

        private Mode mode = Mode.Roam;
        private Vector2 spot;
        private HouseAct act;
        private bool? spotLeft;
        private bool hurries;
        private bool dashes;
        private float wait;
        private Idle idle = Idle.Sit;
        private float idleTime, idleFor = 2;
        private bool strolling;
        private bool offFirst;
        // Has caught up with what it chases; it sets off again once that is a few steps away.
        private bool settling;
        private float actTime;
        private float swatTime;

        // A dog's posture: standing 0, sitting 1, lying 2, asleep 3.
        private int posture;
        private float postureTime;
        private float walked;
        private float runPhase;
        // Shown asleep (a still pet), and where in the move to or from the bed it is: down to 0 and up again.
        private bool dozing;
        private Vector2? carryTo;
        private bool carryAsleep;
        // The portrait lets go over a moment once the walking drawings are there.
        private bool drawnOnce;

        public HousePet(MonoBehaviour host, int slot, int seed)
        {
            this.host = host;
            Slot = slot;
            random = new System.Random(seed);
            idleFor = Seconds(1, 4);
        }

        public int Slot { get; }
        public Species Species { get; private set; }

        // Where its feet are on the plan.
        public Vector2 At { get; set; }
        public bool FacesLeft { get; set; }

        // It has walking drawings, whether or not they have come yet; else it keeps to its place.
        public bool Walks => entry != null;
        public bool Ready => art != null && art.Ready;
        public bool IsDog => entry != null && entry.dog;

        // Rests more than it strolls: tired, or not well.
        public bool Drowsy { get; set; }

        // Where a chaser is running to, and what it keeps its eyes on when it is there.
        public Vector2 Chased { get; set; }
        public Vector2 Watched { get; set; }

        // A dog on its way with the ball in its mouth: it runs all the way.
        public bool Carries { get; set; }

        // Whether nobody else is resting at a place it would stroll to.
        public Func<HousePet, Vector2, bool> IsFree { get; set; }

        // Left to itself, so a friend may come by.
        public bool Idles => mode == Mode.Roam;

        // At its spot and doing what it was sent for.
        public bool Settled => mode == Mode.Stay;
        // In its place for the photo, sitting and all there.
        public bool Posed => mode == Mode.Stay && act == HouseAct.Pose && (Ready ? actTime > .6f : carryTo == null && Alpha >= 1);
        // How long it has been at it.
        public float SettledFor => mode == Mode.Stay ? actTime : 0;
        public bool Asleep { get; private set; }

        // How it is drawn now: the picture, the point of it that stands at At, plan units to a pixel of it (x may be mirrored),
        // how far above the floor it is, how it is turned and how much of it shows.
        public Sprite Picture { get; private set; }
        public Vector2 Pivot { get; private set; }
        public Vector2 Scale { get; private set; }
        public float Lift { get; private set; }
        public float Tilt { get; private set; }
        public float Alpha { get; private set; } = 1;
        // Where the top of its head is in the picture, in the picture's pixels from Pivot, for what it has on its head; null where
        // the head isn't seen. HeadScale is the width of its portrait in the same pixels (PetHats.WidthOf is a share of it).
        public Vector2? Head { get; private set; }
        public float HeadScale { get; private set; }
        // Whether the picture is one of its portraits: its head is where the portrait has it.
        public bool IsPortrait { get; private set; }

        // About how large it is on the plan, for its shadow, a tap and what floats over it.
        public float Tall { get; private set; } = 140;
        public float Long { get; private set; } = 110;

        private float Unit => HousePlan.PerPixel * build * HousePlan.Depth(At.y);
        private float Seconds(float least, float most) => least + (most - least) * (float)random.NextDouble();

        // Dresses it as a look at a stage and fur; the same again changes nothing. The portraits are those of its own room,
        // with the part of each it fills.
        public void Show(PetAppearance look, PetCatalog catalog, PetStage stage, CoatState fur, Sprite awakePicture, Rect awakePart,
            Sprite restPicture, Rect restPart)
        {
            (awake, awakeBox, rest, restBox) = (awakePicture, awakePart, restPicture, restPart);
            Species = look.Species;
            build = HousePlan.Build(look.Breed);
            seat = HousePlan.SeatOf(look.Breed, look.Species, stage);
            var next = PetVisuals.MotionOf(look, catalog, stage, fur);
            if (next == entry && (art != null || next == null))
                return;
            art?.Dispose();
            entry = next;
            motion = null;
            activity = null;
            drawnOnce = false;
            posture = 0;
            art = next == null ? null : new HouseArt(host, next);
            // It grew up, or its fur did, in the middle of something: it goes on with it.
            if (mode == Mode.Go || mode == Mode.Stay)
                Go(spot, act, spotLeft, hurries);
        }

        public void Dispose()
        {
            art?.Dispose();
            art = null;
        }

        // Left to itself again, after a moment.
        public void Roam(float after = 0)
        {
            Asleep = false;
            if (!Ready)
            {
                Wake();
                return;
            }

            if (mode == Mode.Roam)
                return;
            // After a photo they stand close together: a walk comes before anything else.
            offFirst = act == HouseAct.Pose;
            Begin(mode == Mode.Stay && act == HouseAct.Sleep ? Idle.Stretch : Idle.Sit, after + Seconds(.5f, 2.5f));
        }

        private void Begin(Idle next, float seconds)
        {
            mode = Mode.Roam;
            strolling = false;
            idle = next;
            idleTime = 0;
            idleFor = seconds;
            activity?.Cancel();
        }

        // Goes to a place, on its own four feet when it can, and settles there facing one way (null: as it came). A dash is
        // at a run all the way.
        public void Go(Vector2 place, HouseAct then, bool? left = null, bool hurry = true, float after = 0, bool dash = false)
        {
            spot = place;
            act = then;
            spotLeft = left;
            hurries = hurry;
            dashes = dash;
            wait = after;
            actTime = 0;
            Asleep = false;
            strolling = false;
            activity?.Cancel();
            if (!Ready)
            {
                // Still waiting for its drawings, or it has none: it is there after a blink.
                mode = Mode.Stay;
                carryTo = then == HouseAct.Sleep || then == HouseAct.Pose || Walks ? place : home;
                carryAsleep = then == HouseAct.Sleep;
                return;
            }

            mode = Mode.Go;
        }

        // Settles where it is.
        public void Stay(HouseAct doing, bool? left = null)
        {
            Go(At, doing, left);
            wait = 0;
        }

        // Runs after Chased from now on.
        public void Chase(float after = 0)
        {
            if (!Ready)
                return;
            mode = Mode.Chase;
            Asleep = false;
            strolling = false;
            wait = after;
            activity?.Cancel();
        }

        // Bats at the ball in front of it (a cat), or takes it in its mouth (a dog).
        public void Swat()
        {
            if (!Ready)
                return;
            FacesLeft = Watched.x < At.x;
            mode = Mode.Swat;
            swatTime = 0;
        }

        // A still picture wakes where it is, or is carried home to its place.
        private void Wake()
        {
            mode = Mode.Roam;
            carryAsleep = false;
            carryTo = home;
        }

        private Vector2 home;

        // Its place: where one that does not walk keeps to, and any other goes back to until its drawings have come.
        public void Settle(Vector2 place)
        {
            home = At = place;
            if (!Walks)
                idleFor = Seconds(12, 24);
        }

        public void Tick(float now, float dt)
        {
            Lift = Tilt = 0;
            wait -= dt;
            if (mode == Mode.Stay)
                actTime += dt;
            if (!Ready)
            {
                TickStill(now, dt);
                return;
            }

            if (motion == null)
            {
                motion = new CatMotion(Mathf.Max(1, entry.stridePx));
                activity = new CatActivity(entry.pawX, entry.pawY, art.Young);
                // Its drawings came while it was on its way somewhere, or already there.
                carryTo = null;
                dozing = false;
                if (mode == Mode.Stay)
                {
                    var (place, doing, side) = (spot, act, spotLeft);
                    Go(place, doing, side);
                }
            }

            Alpha = drawnOnce ? Mathf.MoveTowards(Alpha, 1, dt * 5) : 1;
            drawnOnce = true;
            var height = 1f;
            var frame = art.IsDog ? TickDog(dt, ref height) : TickCat(dt, ref height);
            Picture = art.Frame(frame) ?? art.Frame(art.IsDog ? 4 : CatWalk.StandFrame);
            if (Picture == null)
                return;
            var unit = Unit;
            Pivot = new Vector2(Picture.pivot.x / Picture.rect.width, Picture.pivot.y / Picture.rect.height);
            IsPortrait = false;
            Head = CrownSpots.Of(entry, frame) * CatWalk.PixelsPerUnit;
            HeadScale = awake == null ? 0 : seat / Mathf.Max(1, awake.rect.height * awakeBox.height) * awake.rect.width;
            Scale = new Vector2(FacesLeft ? -unit : unit, unit * height);
            Tall = Picture.rect.height * unit;
            Long = Picture.rect.width * unit;
        }

        // Waiting for its drawings, or without any: its portrait, awake or asleep. Going to another place it is gone for a
        // blink and there again.
        private void TickStill(float now, float dt)
        {
            if (carryTo is Vector2 place)
            {
                if ((place - At).sqrMagnitude < 1 && carryAsleep == dozing)
                {
                    carryTo = null;
                }
                else if (wait <= 0)
                {
                    Alpha = Mathf.MoveTowards(Alpha, 0, dt * 4);
                    if (Alpha <= 0)
                    {
                        At = place;
                        dozing = carryAsleep;
                        // One that does not walk turns only for a photo.
                        if (!Walks)
                            FacesLeft = mode == Mode.Stay && act == HouseAct.Pose && spotLeft is bool side && side != PhotoPlan.DrawnLeft(Species);
                        carryTo = null;
                    }
                }
            }
            else
            {
                Alpha = Mathf.MoveTowards(Alpha, 1, dt * 4);
                // Between times it dozes where it is, longer when it is tired.
                if (mode == Mode.Roam && !Walks && rest != null)
                {
                    idleTime += dt;
                    if (idleTime > idleFor)
                    {
                        idleTime = 0;
                        carryTo = At;
                        carryAsleep = !dozing;
                        idleFor = carryAsleep == Drowsy ? Seconds(16, 30) : Seconds(7, 14);
                    }
                }
            }

            Asleep = dozing && carryTo == null;
            var asleep = dozing && rest != null;
            Picture = asleep ? rest : awake;
            if (Picture == null)
                return;
            // Both portraits are drawn to one scale, so the size comes from the one that sits.
            var measure = awake != null ? awake.rect.height * awakeBox.height : Picture.rect.height;
            var unit = Unit * seat / Mathf.Max(1, measure);
            var box = asleep ? restBox : awakeBox;
            Pivot = new Vector2(box.center.x, box.yMin);
            IsPortrait = true;
            HeadScale = Picture.rect.width;
            Scale = new Vector2(FacesLeft ? -unit : unit, unit * (asleep ? 1 + .012f * Mathf.Sin(now * 2.2f) : 1));
            Tall = Picture.rect.height * box.height * unit;
            Long = Picture.rect.width * box.width * unit;
        }

        // Towards a place on the floor; true once there. A step this frame has the length it returns in `gone`.
        private bool Towards(Vector2 place, float speed, float dt, out float gone)
        {
            var way = place - At;
            var far = way.magnitude;
            gone = Mathf.Min(far, speed * HousePlan.Depth(At.y) * dt);
            if (far < .5f)
            {
                gone = 0;
                return true;
            }

            At += way / far * gone;
            if (Mathf.Abs(way.x) > 3)
                FacesLeft = way.x < 0;
            return false;
        }

        // The next thing to do when left alone: mostly a rest, then a stroll to somewhere else.
        private void NextIdle()
        {
            if (idle != Idle.Doze || !Drowsy)
            {
                if (!strolling && (offFirst || random.NextDouble() < (Drowsy ? .25 : .62)))
                {
                    var floor = HousePlan.Floor;
                    for (var tries = offFirst ? -18 : 0; tries < 6; tries++)
                    {
                        // Two in three stay about the middle, where a phone looks.
                        var middle = random.NextDouble() < .66;
                        spot = new Vector2(middle ? Seconds(HousePlan.Centre - HousePlan.HalfPhone, HousePlan.Centre + HousePlan.HalfPhone)
                            : Seconds(floor.xMin, floor.xMax), Seconds(floor.yMin, floor.yMax));
                        // Mostly along the room: the drawings are from the side.
                        var way = spot - At;
                        if (Mathf.Abs(way.x) > 160 && Mathf.Abs(way.x) < 760 && Mathf.Abs(way.x) > 1.6f * Mathf.Abs(way.y) &&
                            (IsFree == null || IsFree(this, spot)))
                        {
                            strolling = true;
                            offFirst = false;
                            return;
                        }
                    }
                }
            }

            var roll = random.NextDouble();
            idleTime = 0;
            strolling = false;
            if (roll < (Drowsy ? .6 : .13))
                (idle, idleFor) = (Idle.Doze, Seconds(8, 16));
            else if (art.IsDog)
                (idle, idleFor) = roll < .45 ? (Idle.Sit, Seconds(2.5f, 6)) : roll < .62 ? (Idle.Face, Seconds(2.5f, 5))
                    : roll < .78 ? (Idle.Greet, 3.4f) : roll < .9 ? (Idle.Chew, 4f) : roll < .95 ? (Idle.Shake, 3f) : (Idle.Scratch, 3.6f);
            else
                (idle, idleFor) = roll < .42 ? (Idle.Sit, Seconds(2.5f, 6)) : roll < .6 ? (Idle.Wash, 4.2f)
                    : roll < .7 ? (Idle.Stretch, 3.2f) : roll < .78 ? (Idle.Yawn, 2.8f) : roll < .88 ? (Idle.Loaf, 6)
                    : roll < .94 ? (Idle.Scratch, 3f) : (Idle.Roll, 4.4f);
        }

        // Moves by mode; true while it is on its feet and stepping, with the length of the step.
        private bool OnTheMove(float dt, bool ready, out float gone, out bool runs)
        {
            gone = 0;
            runs = false;
            switch (mode)
            {
                case Mode.Roam:
                    if (!strolling)
                    {
                        idleTime += dt;
                        if (idleTime < idleFor)
                            return false;
                        NextIdle();
                        if (!strolling)
                            return false;
                    }

                    if (!ready)
                        return true;
                    if (!Towards(spot, WalkSpeed, dt, out gone))
                        return true;
                    strolling = false;
                    (idle, idleTime, idleFor) = (Idle.Sit, 0, Seconds(1.2f, 4));
                    return false;
                case Mode.Go:
                    if (wait > 0)
                        return false;
                    if (!ready)
                        return true;
                    var far = (spot - At).magnitude;
                    runs = Carries || dashes || hurries && far > 260;
                    if (!Towards(spot, runs ? RunSpeed * .8f : hurries ? HurrySpeed : WalkSpeed, dt, out gone))
                        return true;
                    mode = Mode.Stay;
                    actTime = 0;
                    runs = false;
                    FacesLeft = spotLeft ?? FacesLeft;
                    return false;
                case Mode.Chase:
                    if (wait > 0 || (Chased - At).magnitude < (settling ? 60 : 14))
                    {
                        settling = true;
                        FacesLeft = Watched.x < At.x;
                        return false;
                    }

                    settling = false;
                    if (!ready)
                        return true;
                    runs = true;
                    Towards(Chased, RunSpeed, dt, out gone);
                    return true;
                default:
                    return false;
            }
        }

        private int TickCat(float dt, ref float height)
        {
            var cell = CatWalk.Cell * Unit;
            var moving = OnTheMove(dt, motion.ReadyToWalk && !activity.Active, out var gone, out var runs);
            if (moving)
            {
                Asleep = false;
                if (activity.Active)
                    activity.Cancel();
                if (runs && art.HasMoments)
                {
                    // The two running drawings, a leap and a landing.
                    motion.Tick(CatMotion.Goal.Stand, dt, 0, cell);
                    if (gone <= 0)
                        return motion.Frame;
                    var scale = art.Young ? .76f : 1;
                    runPhase = (runPhase + gone / (97 * scale * Unit)) % 1;
                    Lift = Unit * scale * (runPhase < .49f ? 11 * Mathf.Sin(6.28f * runPhase) : 3);
                    return runPhase < .49f ? 57 : 58;
                }

                motion.Tick(CatMotion.Goal.Walk, dt, FacesLeft ? -gone : gone, cell);
                return motion.Frame;
            }

            switch (mode)
            {
                case Mode.Go:
                    motion.Tick(CatMotion.Goal.Stand, dt, 0, cell);
                    return motion.Frame;
                case Mode.Chase:
                    // Low on its paws, eyes on the ball.
                    motion.Tick(CatMotion.Goal.Stand, dt, 0, cell);
                    return motion.ReadyToWalk && art.HasMoments ? 54 : motion.Frame;
                case Mode.Swat:
                    swatTime += dt;
                    motion.Tick(CatMotion.Goal.Sit, dt * 3, 0, cell);
                    if (motion.Frame != 34 || !art.HasActions)
                        return motion.Frame;
                    return Pat(swatTime);
                case Mode.Stay:
                    switch (act)
                    {
                        case HouseAct.Sleep:
                            motion.Tick(CatMotion.Goal.Sleep, dt, 0, cell);
                            Asleep = motion.Frame == 37;
                            height = motion.HeightScale;
                            return Asleep && art.HasMoments && Slot % 2 == 0 ? 68 : motion.Frame;
                        case HouseAct.Eat:
                            motion.Tick(CatMotion.Goal.Sit, dt, 0, cell);
                            return motion.Frame == 34 && actTime > .3f && actTime < EatFor ? (int)(actTime * 4.4f) % 2 == 0 ? 42 : 43 : motion.Frame;
                        case HouseAct.Romp:
                            motion.Tick(CatMotion.Goal.Sit, dt, 0, cell);
                            var turn = actTime % 1.7f;
                            return motion.Frame != 34 || !art.HasActions || turn > 1.1f ? motion.Frame : Pat(turn);
                        default:
                            motion.Tick(CatMotion.Goal.Sit, dt, 0, cell);
                            return motion.Frame;
                    }
            }

            return CatIdle(dt, cell, ref height);
        }

        // A paw up, out and back.
        private static int Pat(float time)
        {
            var beat = time % .62f;
            return beat < .16f ? 47 : beat < .24f ? 48 : beat < .42f ? 49 : beat < .5f ? 48 : 47;
        }

        // How long a dinner takes.
        public const float EatFor = 4.2f;

        private int CatIdle(float dt, float cell, ref float height)
        {
            Asleep = false;
            if (activity.Active)
            {
                activity.Tick(dt);
                height = activity.HeightScale;
                if (activity.Active)
                    return activity.Frame;
                idle = Idle.Sit;
            }

            switch (idle)
            {
                case Idle.Doze:
                    motion.Tick(CatMotion.Goal.Sleep, dt, 0, cell);
                    Asleep = motion.Frame == 37;
                    height = motion.HeightScale;
                    return motion.Frame;
                case Idle.Wash:
                    motion.Tick(CatMotion.Goal.Groom, dt, 0, cell);
                    if (motion.GroomComplete)
                        idle = Idle.Sit;
                    return motion.Frame;
                case Idle.Stretch:
                case Idle.Yawn:
                case Idle.Loaf:
                case Idle.Scratch:
                    motion.Tick(CatMotion.Goal.Sit, dt, 0, cell);
                    if (motion.Frame != 34 || !art.HasActions)
                        return motion.Frame;
                    activity.Begin(idle == Idle.Stretch ? CatActivity.Kind.Stretch : idle == Idle.Yawn ? CatActivity.Kind.Yawn
                        : idle == Idle.Loaf ? CatActivity.Kind.Loaf : CatActivity.Kind.Scratch);
                    return activity.Frame;
                case Idle.Roll when art.HasMoments:
                    var roll = CatMoment.Sample(CatMoment.Kind.Roll, idleTime, art.Young, entry.landingX, entry.cheekX, entry.curlEdge);
                    height = roll.Height;
                    Lift = roll.Y * Unit;
                    Tilt = (FacesLeft ? -1 : 1) * roll.TiltDegrees;
                    motion.Hold(35);
                    return roll.Frame;
                default:
                    motion.Tick(CatMotion.Goal.Sit, dt, 0, cell);
                    return motion.Frame;
            }
        }

        private static readonly int[] Postures = { 4, 7, 12, 13 };

        // Moves a dog's posture a step at a time towards one, and gives its drawing.
        private int Pose(int to, float dt)
        {
            postureTime += dt;
            if (posture != to && postureTime > .24f)
            {
                posture += Math.Sign(to - posture);
                postureTime = 0;
            }

            return Postures[posture];
        }

        private int TickDog(float dt, ref float height)
        {
            var moving = OnTheMove(dt, posture == 0, out var gone, out var runs);
            Asleep = false;
            if (moving)
            {
                var frame = Pose(0, dt);
                if (gone <= 0)
                    return frame;
                if (runs)
                {
                    runPhase = (runPhase + gone / ((art.Young ? 53 : 71) * Unit)) % 1;
                    Lift = Unit * (art.Young ? 8 : 11) * 4 * runPhase * (1 - runPhase);
                    return Carries ? runPhase < .54f ? 17 : 18 : runPhase < .54f ? 8 : 9;
                }

                walked += gone / Unit;
                return DogMotion.WalkFrame(walked, art.Young);
            }

            switch (mode)
            {
                case Mode.Go:
                    return Pose(0, dt) == 4 && Carries ? 16 : Postures[posture];
                case Mode.Chase:
                    // A play bow: ready to go.
                    return Pose(0, dt) == 4 ? 6 : Postures[posture];
                case Mode.Swat:
                    swatTime += dt;
                    return Pose(0, dt) == 4 ? 16 : Postures[posture];
                case Mode.Stay:
                    switch (act)
                    {
                        case HouseAct.Sleep:
                            Pose(3, dt);
                            Asleep = posture == 3;
                            if (Asleep)
                                height = 1 + .018f * Mathf.Sin(3 * actTime);
                            return Postures[posture];
                        case HouseAct.Eat when actTime < EatFor:
                            if (Pose(0, dt) != 4)
                                return Postures[posture];
                            height = 1 + .023f * Mathf.Sin(13 * actTime);
                            return 5;
                        case HouseAct.Romp:
                            return Pose(0, dt) == 4 && actTime % 1.5f < 1.05f ? 6 : Postures[posture];
                        default:
                            return Pose(1, dt) == 7 ? 20 : Postures[posture];
                    }
            }

            switch (idle)
            {
                case Idle.Doze:
                    Pose(3, dt);
                    Asleep = posture == 3;
                    if (Asleep)
                        height = 1 + .018f * Mathf.Sin(3 * idleTime);
                    return Postures[posture];
                case Idle.Face:
                    return Pose(1, dt) == 7 ? 20 : Postures[posture];
                case Idle.Greet:
                    return Pose(1, dt) == 7 ? Sample(DogMotion.Kind.Greet, .3f, ref height) : Postures[posture];
                case Idle.Chew:
                    return Pose(2, dt) == 12 ? Sample(DogMotion.Kind.Chew, 0, ref height) : Postures[posture];
                case Idle.Scratch:
                    return Pose(1, dt) == 7 ? Sample(DogMotion.Kind.Scratch, 0, ref height) : Postures[posture];
                case Idle.Shake:
                    return Pose(0, dt) == 4 ? Sample(DogMotion.Kind.Shake, 0, ref height) : Postures[posture];
                default:
                    return Pose(1, dt);
            }
        }

        private int Sample(DogMotion.Kind kind, float from, ref float height)
        {
            var pose = DogMotion.Sample(kind, Mathf.Min(from + idleTime, DogMotion.Duration(kind) - .01f), art.Young, entry.sniffEdge, entry.sleepEdge);
            height = pose.Height;
            return pose.Frame;
        }

        // How far in front of its feet a dog's nose is when it eats, on the plan: at the place it will eat, not where it is now.
        public float NoseReach(float y) =>
            IsDog ? (entry.sniffEdge - CatWalk.Cell / 2 - 14) * HousePlan.PerPixel * build * HousePlan.Depth(y) : 0;

        // How far in front of its feet, and how high, a dog carries the ball.
        public Vector2 Mouth => new Vector2((FacesLeft ? -1 : 1) * 62, 62) * Unit;
    }
}
