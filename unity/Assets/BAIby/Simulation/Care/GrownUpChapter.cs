using System;

namespace BAIby.Simulation
{
    // The path a grown-up child chooses at 18. Saved as numbers: append only.
    public enum LifePath { None = 0, University = 1, ArtSchool = 2, Trade = 3 }

    // Moving on (docs/life-journey.md, chapter 6): from day 120, once the teen chapter's moments are done, the teen
    // finishes school and chooses a path (university, art or drama school, or learning a trade). That is a graduation:
    // celebrated once with 50 stars, and the child is a Grown up. They stay in the home (nobody has to leave), and
    // the life album on their report tells the whole story. Pure; the household keeps the path.
    public static class GrownUpChapter
    {
        public static readonly TimeSpan GrownUpAge = TimeSpan.FromDays(120);
        public const string PathMoment = "grown.path";
        public const int GraduationStars = 50;

        // Ready to graduate: a teen old enough whose teen moments are all answered.
        public static bool Ready(BabyState state, TeenRecord teen) =>
            TeenChapter.IsTeen(state) && state.Age >= GrownUpAge && teen != null && TeenChapter.DoneCount(teen) == 4;

        public static bool IsGrownUp(BabyState state, LifePath path) => TeenChapter.IsTeen(state) && path != LifePath.None;

        public static LifePath PathFor(int choice) => choice >= 0 && choice < 3 ? (LifePath)(choice + 1) : LifePath.None;

        public static string PathWords(LifePath path)
        {
            switch (path)
            {
                case LifePath.University: return "university";
                case LifePath.ArtSchool: return "art and drama school";
                case LifePath.Trade: return "learning a trade";
                default: return "what comes next";
            }
        }
    }
}
