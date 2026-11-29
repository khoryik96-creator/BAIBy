using System;

namespace BAIby.Simulation
{
    // A few looks are earned with a care rhythm, never sold (docs/care-and-growth.md, Earned collections): the Daisy
    // clip at 3 days, the Midnight outfit at 7 and the Bucket hat at 14. Earned for good once the longest rhythm reaches
    // them. A look already worn stays wearable, so an older save never loses what it has on.
    public static class EarnedLooks
    {
        public static int RhythmFor(Headwear headwear)
        {
            switch (headwear)
            {
                case Headwear.DaisyClip: return 3;
                case Headwear.BucketHat: return 14;
                default: return 0;
            }
        }

        public static int RhythmFor(Outfit outfit) => outfit == Outfit.Midnight ? 7 : 0;

        // The carer level (ProgressRules) that earns an outfit; 0 for one a level never gates.
        public static int LevelFor(Outfit outfit)
        {
            switch (outfit)
            {
                case Outfit.Peach: return 3;
                case Outfit.Seafoam: return 5;
                case Outfit.Plum: return 7;
                case Outfit.Sunny: return 10;
                default: return 0;
            }
        }

        // Whether the look can be put on: every earned part is earned, or already worn.
        public static bool CanWear(BabyAppearance current, BabyAppearance next, int longestRhythm) =>
            CanWear(current, next, longestRhythm, ProgressRules.MaxLevel);

        // With the household's carer level: a level outfit also needs its level (or is already worn).
        public static bool CanWear(BabyAppearance current, BabyAppearance next, int longestRhythm, int carerLevel) =>
            CanWear(current, next, longestRhythm, carerLevel, null);

        // And a Star Shop outfit needs to be bought (bought null: every shop look counts as bought).
        public static bool CanWear(BabyAppearance current, BabyAppearance next, int longestRhythm, int carerLevel,
            Func<Outfit, bool> bought)
        {
            if (next == null)
                throw new ArgumentNullException(nameof(next));

            current = current ?? BabyAppearance.Default;
            return (next.Headwear == current.Headwear || RhythmFor(next.Headwear) <= longestRhythm) &&
                (next.Outfit == current.Outfit || (RhythmFor(next.Outfit) <= longestRhythm && LevelFor(next.Outfit) <= carerLevel &&
                    (StarShop.ForOutfit(next.Outfit) == null || bought == null || bought(next.Outfit))));
        }
    }
}
