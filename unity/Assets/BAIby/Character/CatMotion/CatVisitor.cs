using UnityEngine;

namespace BAIby.Character
{
    // A neighbourhood cat dropping by (the cat motion collection's Neighborhood set): drawn only from the side, it walks
    // in from one edge of the room, settles a little way in, does something (a wash, a stretch, a yawn, a belly roll or
    // just a sit), and walks back out the way it came. Tapped, it is greeted: it rolls over, or sits on a moment longer.
    // PetVisuals drives it each frame with the room's floor, middle, width and the size a standing cat is drawn at.
    internal sealed class CatVisitor
    {
        private enum Step { Loading, In, Stay, Out, Gone }

        private readonly CatWalk walk;
        private readonly bool fromLeft;
        private readonly float startedAt;
        private readonly System.Random random;
        private CatMotion motion;
        private CatActivity activity;
        private Step step;
        private float x;
        private float stayUntil;
        private float alpha;
        private int doing; // 0 sit, 1 groom, 2 stretch, 3 yawn, 4 roll (the moment's own clock below)
        private float momentTime;
        private bool begun;
        private bool placed;

        public CatVisitor(MonoBehaviour host, Transform parent, string name, bool fromLeft, float now, int seed)
        {
            Name = name;
            this.fromLeft = fromLeft;
            startedAt = now;
            random = new System.Random(seed);
            walk = new CatWalk(host, parent, -2);
            walk.WantDesign("Neighborhood/" + name);
        }

        public string Name { get; }
        public bool Greeted { get; private set; }
        public bool Gone => step == Step.Gone;
        public SpriteRenderer Renderer => walk.Renderer;
        public bool Shown => step != Step.Loading && step != Step.Gone && walk.Renderer.enabled;

        // Where it settles: this share of the room's width out from the middle, on its own side.
        public const float SpotShare = .3f;

        // The side of the room it keeps to: -1 left, 1 right.
        public float Side => fromLeft ? -1 : 1;

        // Coming in or settled (not loading or leaving): the pet gives it room on its side.
        public bool Settling => (step == Step.In || step == Step.Stay) && placed;

        // Half its standing length, in room units (known once it is drawn).
        public float HalfLength { get; private set; }

        // A tap on it: hello back. A cat that has settled rolls over for you (if its moments came), otherwise it stays a
        // little longer.
        public void Greet(float now)
        {
            Greeted = true;
            if (step == Step.Stay && doing == 0 && walk.HasMoments)
            {
                doing = 4;
                momentTime = 0;
            }

            if (step == Step.Stay)
                stayUntil = Mathf.Max(stayUntil, now + 4f);
        }

        public void Leave()
        {
            // Still on its way: stop its download and free its renderers now, as nothing will Tick it again.
            if (step == Step.Loading)
                Clear();
            else if (step != Step.Gone)
                step = Step.Out;
        }

        // Gone: its sheets and renderers are freed.
        public void Clear()
        {
            walk.Dispose();
            step = Step.Gone;
        }

        // drawnHeight: how tall the cat is drawn, in room units: seated (frame 34) when seated is true, else standing (frame 32);
        // home: the floor's middle; width: the room's.
        public void Tick(float now, float dt, float floorY, float home, float width, float drawnHeight, bool seated)
        {
            if (step == Step.Gone)
                return;
            if (step == Step.Loading)
            {
                if (!walk.Ready)
                {
                    // The sheets never came (offline): it does not visit after all.
                    if (now - startedAt > 25f)
                        Clear();
                    return;
                }

                var entry = walk.Shown;
                motion = new CatMotion(Mathf.Max(1, entry.stridePx));
                activity = new CatActivity(entry.pawX, entry.pawY, entry.stage == "Young");
                step = Step.In;
                placed = false;
            }

            float drawn = seated && walk.SeatHeight > 0 ? walk.SeatHeight : walk.StandHeight;
            float size = drawnHeight / Mathf.Max(.01f, drawn / CatWalk.PixelsPerUnit);
            float unit = size / CatWalk.PixelsPerUnit;
            float length = walk.StandLength * unit;
            HalfLength = length * .5f;
            float side = Side;
            float outside = home + side * (width * .5f + length * .7f);
            float spot = home + side * width * SpotShare;
            float speed = width * .17f;
            if (!placed)
            {
                // It starts just out of sight, on its own side.
                x = outside;
                placed = true;
            }

            int frame;
            bool halfStep = false;
            float height = 1, drawX = x, drawY = floorY, tilt = 0;
            bool facingLeft = !fromLeft;
            switch (step)
            {
                case Step.In:
                case Step.Out:
                {
                    float target = step == Step.In ? spot : outside;
                    float travel = Mathf.MoveTowards(x, target, speed * dt) - x;
                    bool walking = Mathf.Abs(travel) > 1e-6f;
                    if (walking && !motion.ReadyToWalk)
                        travel = 0;
                    x += travel;
                    facingLeft = step == Step.In ? !fromLeft : fromLeft;
                    motion.Tick(walking ? CatMotion.Goal.Walk : CatMotion.Goal.Sit, dt, travel, CatWalk.Cell * unit);
                    frame = motion.Frame;
                    halfStep = motion.UseHalfStep;
                    drawX = x;
                    if (step == Step.In && Mathf.Abs(x - spot) < 1e-4f)
                    {
                        step = Step.Stay;
                        stayUntil = now + 7f + (float)random.NextDouble() * 5f;
                        doing = random.Next(4);
                        begun = false;
                    }
                    else if (step == Step.Out && Mathf.Abs(x - outside) < 1e-4f)
                    {
                        Clear();
                        return;
                    }

                    break;
                }
                default:
                    frame = Stay(now, dt, unit, ref drawX, ref drawY, ref tilt, ref facingLeft, ref height);
                    if (now >= stayUntil && doing == 0)
                        step = Step.Out;
                    break;
            }

            var renderer = walk.Renderer;
            alpha = Mathf.MoveTowards(alpha, 1, dt * 4f);
            renderer.enabled = true;
            renderer.sprite = walk.Frame(frame, halfStep) ?? walk.Frame(32);
            renderer.flipX = facingLeft;
            renderer.color = new Color(1, 1, 1, alpha);
            renderer.transform.localPosition = new Vector3(drawX, drawY, 0);
            renderer.transform.localRotation = Quaternion.Euler(0, 0, tilt);
            renderer.transform.localScale = new Vector3(size, size * height, 1);
        }

        // Settled: sits, or does its one thing and then sits until it is time to go.
        private int Stay(float now, float dt, float unit, ref float drawX, ref float drawY, ref float tilt, ref bool facingLeft,
            ref float height)
        {
            float cell = CatWalk.Cell * unit;
            switch (doing)
            {
                case 1:
                    motion.Tick(CatMotion.Goal.Groom, dt, 0, cell);
                    if (motion.GroomComplete)
                        doing = 0;
                    return motion.Frame;
                case 2:
                case 3:
                    if (!begun)
                    {
                        motion.Tick(CatMotion.Goal.Sit, dt, 0, cell);
                        if (motion.Frame == 34)
                        {
                            activity.Begin(doing == 2 ? CatActivity.Kind.Stretch : CatActivity.Kind.Yawn);
                            begun = true;
                        }

                        return motion.Frame;
                    }

                    activity.Tick(dt);
                    height = activity.HeightScale;
                    if (!activity.Active)
                    {
                        doing = 0;
                        begun = false;
                    }

                    return activity.Frame;
                case 4:
                {
                    // A belly roll for a hello, on the spot.
                    momentTime += dt;
                    var entry = walk.Shown;
                    var pose = CatMoment.Sample(CatMoment.Kind.Roll, momentTime, entry.stage == "Young", entry.landingX,
                        entry.cheekX, entry.curlEdge);
                    float sign = facingLeft ? -1 : 1;
                    drawX += sign * pose.X * unit;
                    drawY += pose.Y * unit;
                    tilt = sign * pose.TiltDegrees;
                    height = pose.Height;
                    facingLeft ^= pose.Left;
                    if (pose.Finished)
                    {
                        doing = 0;
                        motion.Hold(pose.Frame);
                    }

                    return pose.Frame;
                }
                default:
                    motion.Tick(CatMotion.Goal.Sit, dt, 0, cell);
                    return motion.Frame;
            }
        }
    }
}
