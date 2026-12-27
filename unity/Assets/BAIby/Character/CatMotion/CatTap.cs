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
}
