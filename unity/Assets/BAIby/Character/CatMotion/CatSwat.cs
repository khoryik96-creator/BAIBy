using System;

namespace BAIby.Character
{
    // How a cat answers being tapped too often: annoyed (a swat, or now and then a bite) or, sometimes, glad of it.
    public enum CatTapAnswer { Swat, Bite, Play }

    public static class CatTap
    {
        // Most cats have had enough of so many taps, the more so one that hardly knows you: 85% at Bond 0, about 70%
        // once it trusts you (Bond 40), 55% for best friends (Bond 75). The rest take it as a game.
        public static float AnnoyedChance(double bond) => .85f - .4f * (float)Math.Max(0, Math.Min(100, bond)) / 100f;

        // `roll` and `how` are uniform in [0, 1): an annoyed cat swats seven times in ten and bites the rest.
        public static CatTapAnswer Answer(double bond, double roll, double how) =>
            roll >= AnnoyedChance(bond) ? CatTapAnswer.Play : how < .7 ? CatTapAnswer.Swat : CatTapAnswer.Bite;
    }

    // One warning, reach and recoil. All lengths are fractions of the seated cat's height.
    internal sealed class CatSwat
    {
        private const float Cooldown = .78f;
        private float started = -100;
        public bool Left { get; private set; }

        public void Start(float now, bool left)
        {
            if (now - started < Cooldown)
                return;
            started = now;
            Left = left;
        }

        public void Cancel() => started = -100;

        public (float X, float Y, float Width, float Angle, float Alpha) Sample(float now)
        {
            float t = now - started;
            if (t <= .12f || t >= .60f)
                return default;
            float lift = Ease((t - .12f) / .16f) * Ease((.60f - t) / .18f);
            float push = Ease((t - .234f) / .103f) * Ease((.474f - t) / .094f);
            float sweep = Ease((t - .245f) / .195f);
            float x = .09f + lift * (.255f - .185f * sweep) - .105f * push;
            float y = .075f + (.41f - .14f * sweep) * lift + .055f * push;
            return (x, y, .25f * lift + .345f * push, -32f + 58f * sweep, Ease((lift - .2f) * 2));
        }

        private static float Ease(float t)
        {
            t = Math.Max(0, Math.Min(1, t));
            return t * t * (3 - 2 * t);
        }

        // Sample the front socks just above the toes in the bottom-up awake art.
        // Only the white part of the paw takes the coat colour.
        public static byte[] MatchFur(byte[] paw, byte[] body, int width, int height)
        {
            int floor = 0;
            while (floor < width * height && body[4 * floor + 3] < 160)
                floor++;
            int r = 0, g = 0, b = 0, n = 0;
            for (int y = floor / width + height / 32; y < Math.Min(height, floor / width + height / 12); y += 2)
                for (int x = width * 42 / 100; x < width * 58 / 100; x += 2)
                {
                    int i = (y * width + x) * 4;
                    if (body[i + 3] < 220 || body[i] + body[i + 1] + body[i + 2] < 110)
                        continue;
                    r += body[i];
                    g += body[i + 1];
                    b += body[i + 2];
                    n++;
                }
            if (n == 0)
                return Foreleg(255, 255, 255);
            r /= n;
            g /= n;
            b /= n;
            for (int i = 0; i < paw.Length; i += 4)
            {
                float fur = Ease((paw[i + 1] - 165) / 65f) * Ease((30 - (paw[i] - paw[i + 1])) / 22f);
                paw[i] = (byte)(.5f + paw[i] * (1 - fur * (1 - r / 255f)));
                paw[i + 1] = (byte)(.5f + paw[i + 1] * (1 - fur * (1 - g / 255f)));
                paw[i + 2] = (byte)(.5f + paw[i + 2] * (1 - fur * (1 - b / 255f)));
            }
            return Foreleg(r, g, b);
        }

        // Rounded elbow at one fifth of the texture, open wrist hidden behind the pad.
        private static byte[] Foreleg(int r, int g, int b)
        {
            var arm = new byte[64 * 160 * 4];
            for (int y = 0; y < 160; y++)
                for (int x = 0; x < 64; x++)
                {
                    float v = Math.Min(0, y - 31.5f);
                    float u = (x - 31.5f) * (1 + .16f * Ease((y - 34) / 110f));
                    float d = (float)Math.Sqrt(u * u + v * v);
                    float fill = Ease(27 - d);
                    float shade = fill * (1 - .16f * Ease((u - v - 9) / 14));
                    int i = (y * 64 + x) * 4;
                    arm[i] = (byte)(70 * (1 - fill) + r * shade);
                    arm[i + 1] = (byte)(34 * (1 - fill) + g * shade);
                    arm[i + 2] = (byte)(22 * (1 - fill) + b * shade);
                    arm[i + 3] = (byte)(255 * Ease(32 - d));
                }
            return arm;
        }
    }
}
