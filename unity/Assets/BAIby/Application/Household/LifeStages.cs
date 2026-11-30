using System;
using System.Collections.Generic;
using BAIby.Simulation;
using BAIby.Simulation.Pets;

namespace BAIby.Application
{
    // Where a companion is on its whole life path, for the Journey's Life path tab: a baby from Newborn to Grown up,
    // a pet from Young to its golden years, with a short line about what comes next.
    public static class LifeStages
    {
        public static readonly IReadOnlyList<string> Baby =
            new[] { "Newborn", "Sitter", "Crawler", "Walker", "Toddler", "Little kid", "School kid", "Teen", "Grown up" };

        public static readonly IReadOnlyList<string> Pet = new[] { "Young", "Grown", "Golden years" };

        public static int BabyIndex(BabyState state, bool grownUp)
        {
            if (state == null)
                throw new ArgumentNullException(nameof(state));
            if (grownUp && TeenChapter.IsTeen(state))
                return 8;
            if (TeenChapter.IsTeen(state))
                return 7;
            if (SchoolChapter.IsSchoolKid(state))
                return 6;
            if (KidChapter.IsLittleKid(state))
                return 5;
            if (ToddlerChapter.IsToddler(state))
                return 4;
            return (int)HouseholdRules.StageOf(state);
        }

        public static int PetIndex(PetState state)
        {
            if (state == null)
                throw new ArgumentNullException(nameof(state));
            return PetJourney.IsSenior(state) ? 2 : state.IsGrown ? 1 : 0;
        }

        // What comes next: a day for the later chapters, the skill for the early ones, or a resting note at the end.
        public static string BabyNext(int index)
        {
            switch (index)
            {
                case 0: return "Next: sitting up";
                case 1: return "Next: crawling";
                case 2: return "Next: first steps";
                case 3: return "Next: first words make a toddler";
                case 4: return $"Next: little kid from day {(int)KidChapter.LittleKidAge.TotalDays}";
                case 5: return $"Next: school kid from day {(int)SchoolChapter.SchoolKidAge.TotalDays}";
                case 6: return $"Next: teen from day {(int)TeenChapter.TeenAge.TotalDays}";
                case 7: return $"Next: graduation from day {(int)GrownUpChapter.GrownUpAge.TotalDays}";
                default: return "All grown up!";
            }
        }

        public static string PetNext(int index) =>
            index == 0 ? "Next: all grown up" : index == 1 ? $"Golden years from day {(int)PetJourney.SeniorAge.TotalDays}" : "A cosy, happy senior";
    }
}
