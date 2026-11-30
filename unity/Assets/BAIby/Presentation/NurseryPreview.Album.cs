using System.Collections.Generic;
using BAIby.Simulation;
using BAIby.Simulation.Pets;

namespace BAIby.Presentation
{
    // Moving on and the life album (docs/life-journey.md, chapter 6): after graduation the child is a Grown up and
    // stays in the home. From the toddler years on, the report's Interests become a life album: the chapters so far,
    // hobby, passion and who they are becoming, and friends and the path they chose.
    public sealed partial class NurseryPreview
    {
        private bool IsGrownUp(BabyState state)
        {
            var slot = household?.Active?.Slot ?? -1;
            return slot >= 0 && GrownUpChapter.IsGrownUp(state, household.PathOf(slot));
        }

        // The status after graduating.
        private static string GraduationLine(string name, LifePath path) =>
            $"Congratulations, {name}! Off to {GrownUpChapter.PathWords(path)}. A whole life of memories in the album, " +
            "and they'll always call this home.";

        // Three album lines for the report (null before the toddler years).
        private string[] AlbumLines(BabyState state)
        {
            var slot = household?.Active?.Slot ?? -1;
            if (slot < 0 || !ToddlerChapter.IsToddler(state))
                return null;
            var goals = ToddlerChapter.DoneCount(household.ToddlerOf(slot));
            var total = 4;
            var chapters = new List<string> { "toddler" };
            if (KidChapter.IsLittleKid(state))
            {
                chapters.Add("little kid");
                goals += KidChapter.DoneCount(household.KidOf(slot));
                total += 4;
            }

            if (SchoolChapter.IsSchoolKid(state))
            {
                chapters.Add("school kid");
                goals += SchoolChapter.DoneCount(household.SchoolOf(slot));
                total += 4;
            }

            if (TeenChapter.IsTeen(state))
            {
                chapters.Add("teen");
                goals += TeenChapter.DoneCount(household.TeenOf(slot));
                total += 4;
            }

            var first = $"Chapters: {string.Join(", ", chapters)} · {goals} of {total} goals";
            var kid = household.KidOf(slot);
            var teen = household.TeenOf(slot);
            var bits = new List<string>();
            if (kid.Hobby != Hobby.None)
                bits.Add("Hobby: " + HobbyWord(kid.Hobby));
            if (teen.Passion != Passion.None)
                bits.Add("Passion: " + (teen.Passion == Passion.Sport ? "sport" : teen.Passion == Passion.Art ? "art" : "drama"));
            var traits = TraitLine(slot).Trim();
            if (traits.Length > 0)
                bits.Add(traits.TrimEnd('.').Replace(" so far", string.Empty));
            var second = bits.Count > 0 ? string.Join(" · ", bits) : "Their story is just beginning";

            var friends = household.FriendsOf(slot);
            var day = PetCareDays.DayNumber(household.PetNow(slot));
            string closest = null;
            var best = -1;
            foreach (var pair in friends)
            {
                var level = Friends.LevelOn(pair.Value, day);
                if (level > best)
                {
                    best = level;
                    closest = Friends.ShortName(household.FriendName(slot, pair.Key)) + $" ({Friends.Closeness(level)})";
                }
            }

            var path = household.PathOf(slot);
            var third = (closest != null ? "Closest friend: " + closest : "Friends to make") +
                (path != LifePath.None ? " · Path: " + GrownUpChapter.PathWords(path) : string.Empty);
            return new[] { first, second, third };
        }
    }
}
