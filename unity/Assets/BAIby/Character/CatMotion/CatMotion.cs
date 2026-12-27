using System;

// Playback helper from the cat motion collection (art/cat-motion/CatMotion.cs), unchanged apart from the namespace and
// two things the game adds: Hold, to pick up a posture a moment ended in, and WashAgain, for a second wash in a row.
namespace BAIby.Character
{
    // One instance per cat. No frame allocations. Positive horizontal travel faces right.
    internal sealed class CatMotion
    {
        public enum Goal { Walk, Stand, Sit, Groom, Sleep }
        private static readonly float[] Holds = { .19f, .12f, .28f, .15f, .42f, .25f };
        private static readonly int[] Wash = { 38,39,40,41,40,41,40,41,42,43,42,43,42,39,38 };
        private static readonly float[] WashSeconds = {
            .16f,.19f,.14f,.18f,.20f,.17f,.22f,.17f,.18f,.24f,.18f,.26f,.17f,.15f,.15f
        };
        private readonly float strideFraction;
        private int posture;
        private int washing = -1;
        private bool washed;
        private float elapsed;
        private float phase;
        private Goal previousGoal;

        public CatMotion(float stridePx)
        {
            if (stridePx <= 0 || float.IsNaN(stridePx) || float.IsInfinity(stridePx))
                throw new ArgumentOutOfRangeException(nameof(stridePx));
            strideFraction = stridePx / 340f;
        }

        public int Frame { get; private set; } = 32;
        // Odd phases use Steps at Frame. Without Steps, Frame remains a valid base sprite.
        public bool UseHalfStep { get; private set; }
        public bool FlipX { get; private set; }
        public bool ReadyToWalk => posture == 0 && washing < 0;
        public bool GroomComplete => washed;
        public float HeightScale { get; private set; } = 1f;

        // Takes up a posture another drawing ended in (frames 32 to 37: standing, sitting, lying, asleep), so the next goal
        // carries on from it rather than jumping back to standing.
        public void Hold(int frame)
        {
            if (frame < 32 || frame > 37)
                return;
            posture = frame - 32;
            washing = -1;
            UseHalfStep = false;
            elapsed = 0;
            Frame = frame;
        }

        // Another wash straight after one that is done (Peekaboo asked twice): without this it counts as washed already.
        public void WashAgain() => washed = false;

        // Call once per update. Pass zero travel until ReadyToWalk, then the actual
        // signed displacement this tick. Use identical units for travel and width.
        public void Tick(Goal goal, float seconds, float travel, float canvasWidth)
        {
            if (canvasWidth <= 0) throw new ArgumentOutOfRangeException(nameof(canvasWidth));
            if (seconds < 0) throw new ArgumentOutOfRangeException(nameof(seconds));
            if (goal != previousGoal && washing < 0) elapsed = 0;
            previousGoal = goal;
            if (goal != Goal.Groom) washed = false;
            UseHalfStep = false;
            HeightScale = 1f;
            if (goal == Goal.Walk && ReadyToWalk && travel != 0)
            {
                FlipX = travel < 0;
                phase = (phase + Math.Abs(travel) / (canvasWidth * strideFraction)) % 1f;
                int step = (int)(phase * 64);
                Frame = step / 2;
                UseHalfStep = (step & 1) != 0;
                elapsed = 0;
                return;
            }
            elapsed += seconds;
            if (washing >= 0)
            {
                // A call over interrupts the wash by lowering the paw first.
                if (goal != Goal.Groom && washing < Wash.Length - 2)
                {
                    washing = Wash.Length - 2;
                    elapsed = 0;
                }
                while (washing < Wash.Length && elapsed >= WashSeconds[washing])
                {
                    elapsed -= WashSeconds[washing];
                    washing++;
                }
                if (washing < Wash.Length)
                {
                    Frame = Wash[washing];
                    return;
                }
                washing = -1;
                washed = goal == Goal.Groom;
                elapsed = 0;
            }
            int target = goal == Goal.Sleep ? 5 : goal == Goal.Sit || goal == Goal.Groom ? 2 : 0;
            while (posture != target && elapsed >= Holds[posture])
            {
                elapsed -= Holds[posture];
                posture += Math.Sign(target - posture);
                if (posture == target) elapsed = 0;
            }
            Frame = 32 + posture;
            if (posture == 2 && goal == Goal.Groom && !washed && elapsed >= Holds[2])
            {
                washing = 0;
                elapsed = 0;
                Frame = Wash[0];
            }
            if (posture == 5 && goal == Goal.Sleep)
                HeightScale = 1f + .012f * (float)Math.Sin(elapsed * Math.PI * .8);
        }
    }
}
