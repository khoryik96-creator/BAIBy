using System;

// Playback helper from the cat motion collection (art/cat-motion/CatActivity.cs), unchanged apart from the namespace.
namespace BAIby.Character
{
    // Optional layer for stationary actions. All coordinates are full-cell pixels
    // before flipX, measured from the top left. Draw the toy on a separate layer.
    internal sealed class CatActivity
    {
        public enum Kind { Play, Scratch, Stretch, Yawn, Loaf }
        public const int FirstExtra = 44;
        private static readonly float[] Hits = { .76f, 1.81f, 3.03f };
        private static readonly float[] Stops = { .17f, .36f, .48f, .60f, .7f, .81f, .92f,
            1.04f, 1.25f, 1.37f, 1.47f, 1.57f, 1.71f, 1.94f, 2.18f };
        private static readonly int[] Scratches = { 34,44,45,46,45,46,45,46,45,46,45,46,45,44,34 };
        private readonly float contactX, contactY, scale;
        private float time;
        public Kind Action { get; private set; }
        public int Frame { get; private set; } = 34;
        public bool Active { get; private set; }
        public bool ToyVisible { get; private set; }
        public float ToyX { get; private set; }
        public float ToyY { get; private set; }
        public float ToyAngleRadians { get; private set; }
        public float ToyDiameter => 39f * scale;
        public float StringX => contactX;
        public float StringY => contactY - 147f * scale;
        public float HeightScale { get; private set; } = 1;
        public int HitCount { get; private set; }

        public CatActivity(int pawX, int pawY, bool young)
        {
            scale = young ? .76f : 1f;
            contactX = pawX + 16f * scale;
            contactY = pawY - 2f * scale;
        }

        // Call only on arrival at rest. Pass a new random number in [0,1)
        // for each pause. Most short stops deliberately have no extra action.
        public static Kind? PickIdle(double roll, bool tired, bool justWoke)
        {
            if (justWoke) return roll < .7 ? Kind.Stretch : (Kind?)null;
            if (tired) return roll < .32 ? Kind.Yawn : roll < .62 ? Kind.Loaf : (Kind?)null;
            return roll < .12 ? Kind.Scratch : roll < .22 ? Kind.Loaf : (Kind?)null;
        }

        // Call when the base controller is on frame 34 and movement has stopped.
        public void Begin(Kind action)
        {
            time = 0;
            Action = action;
            Active = true;
            HitCount = 0;
            Tick(0);
        }

        public void Cancel()
        {
            Active = ToyVisible = false;
            HeightScale = 1;
            Frame = 34;
        }

        public void Tick(float seconds)
        {
            if (seconds < 0 || float.IsNaN(seconds) || float.IsInfinity(seconds))
                throw new ArgumentOutOfRangeException(nameof(seconds));
            if (!Active) return;
            time += seconds;
            HeightScale = 1;
            ToyVisible = false;
            switch (Action)
            {
                case Kind.Play:
                    Play();
                    return;
                case Kind.Scratch:
                    for (int n = 0; n < Stops.Length; n++)
                        if (time < Stops[n])
                        {
                            Frame = Scratches[n];
                            // Keep the paws anchored. Let the neck settle into the next contact.
                            if (n > 0 && n + 1 < Stops.Length)
                            {
                                float u = Ease((time - Stops[n-1]) / (Stops[n] - Stops[n-1]));
                                float a = Scratches[n] == 45 ? .009f : Scratches[n] == 46 ? -.012f : 0f;
                                float b = Scratches[n+1] == 45 ? .009f : Scratches[n+1] == 46 ? -.012f : 0f;
                                HeightScale = 1 + a + (b-a) * u;
                            }
                            return;
                        }
                    break;
                case Kind.Stretch:
                    if (time < 2.4f) {
                        Frame = time < .18f ? 34 : time < .39f ? 35 :
                            time < 1.83f ? 50 : time < 2.16f ? 35 : 34;
                        if (Frame == 50) HeightScale = 1 - .028f * (float)Math.Sin(Math.PI * (time - .39f) / 1.44f);
                        return;
                    }
                    break;
                case Kind.Yawn:
                    if (time < 1.88f) {
                        Frame = time < .29f || time >= 1.47f ? 34 : 51;
                        if (Frame == 51) HeightScale = 1 + .022f * (float)Math.Sin(Math.PI * (time - .29f) / 1.18f);
                        return;
                    }
                    break;
                case Kind.Loaf:
                    if (time < 5.25f) {
                        Frame = time < .18f ? 34 : time < .40f ? 35 : time < 4.81f ? 52 : time < 5.05f ? 35 : 34;
                        if (Frame == 52) HeightScale = 1 + .012f * (float)Math.Sin((time - .4f) * 2.85f);
                        return;
                    }
                    break;
            }
            Cancel();
        }

        private static float Ease(float v)
        {
            v = Math.Max(0f, Math.Min(1f, v));
            return v * v * (3 - 2 * v);
        }

        private void Play()
        {
            Frame = 34;
            float angle = 0;
            for (int i = 0; i < Hits.Length; i++) {
                float d = time - Hits[i];
                if (d >= -.38f && d < .5f)
                    Frame = d < -.10f ? 47 : d < 0 ? 48 : d < .14f ? 49 : d < .25f ? 48 : 47;
                if (d < 0) continue;
                HitCount = i + 1;
                float period = i == 2 ? 1.1f : Hits[i + 1] - Hits[i];
                angle = (float)((i == 1 ? .53 : .72) * Math.Sin(Math.PI * d / period) * Math.Exp(-.45 * d));
            }
            if (time >= 4.32f) { Cancel(); return; }
            float raised = 1 - Ease(time / .53f) + Ease((time - 3.74f) / .52f);
            ToyVisible = raised < .995f;
            ToyX = contactX + 147f * scale * (float)Math.Sin(angle);
            ToyY = StringY + 147f * scale * (float)Math.Cos(angle) - 215f * raised;
            ToyAngleRadians = -2.5f * angle;
        }
    }
}
