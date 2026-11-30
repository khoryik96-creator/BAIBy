using System.Collections.Generic;
using BAIby.Simulation;
using UnityEngine;

namespace BAIby.Presentation
{
    // The little kid chapter (docs/life-journey.md, chapter 3): from day 35 a toddler is a little kid. Its first school
    // day and choosing a hobby are moments of their own; playtime is hobby practice, five practices bring a recital, a
    // drawing on the fridge or a swimming badge; and a best friend completes the chapter. Each goal pays stars once.
    public sealed partial class NurseryPreview
    {
        // After playtime, a moment or a visit: counts it for the chapter and celebrates (null when nothing to say).
        private string NoteKid(bool played = false)
        {
            var slot = household?.Active?.Slot ?? -1;
            var state = session?.State;
            if (slot < 0 || state == null || !household.IsLittleKid(slot))
                return null;
            IReadOnlyList<KidGoal> goals;
            try
            {
                goals = household.NoteKid(slot, played);
            }
            catch (System.Exception error)
            {
                Debug.LogWarning("The little kid chapter couldn't be saved: " + error.Message);
                return null;
            }

            var record = household.KidOf(slot);
            string line = null;
            if (played && record.Hobby != Hobby.None && record.Practice < KidChapter.PracticeTimes)
                line = $"{state.Name} practises {HobbyWord(record.Hobby)}: {record.Practice} of {KidChapter.PracticeTimes}.";
            foreach (var goal in goals)
                line = (line == null ? string.Empty : line + " ") + KidGoalLine(state.Name, goal, record.Hobby);
            if (goals.Count > 0)
            {
                FloatHearts(8, "Star");
                ShowProgressNews();
            }

            return line;
        }

        private static string KidGoalLine(string name, KidGoal goal, Hobby hobby)
        {
            switch (goal)
            {
                case KidGoal.FirstSchoolDay: return $"First school day done! {name} has so much to tell you.";
                case KidGoal.PickedHobby: return $"{name} starts {HobbyWord(hobby)} lessons! Playtime is practice now.";
                case KidGoal.HobbyShowcase:
                    return hobby == Hobby.Music ? $"{name}'s first recital! Everyone claps and cheers."
                        : hobby == Hobby.Drawing ? $"{name}'s best drawing goes up on the fridge!"
                        : $"{name} earns a first swimming badge!";
                case KidGoal.BestFriend: return $"{name} has a best friend! Little kid chapter goal done.";
                default: return string.Empty;
            }
        }

        private static string HobbyWord(Hobby hobby) =>
            hobby == Hobby.Music ? "music" : hobby == Hobby.Drawing ? "drawing" : hobby == Hobby.Swimming ? "swimming" : "a hobby";

        // Growth's chapter line, for a little kid.
        private string KidLine(BabyState state)
        {
            var slot = household?.Active?.Slot ?? -1;
            if (slot < 0 || !KidChapter.IsLittleKid(state))
                return string.Empty;
            var record = household.KidOf(slot);
            var done = KidChapter.DoneCount(record);
            var total = System.Enum.GetValues(typeof(KidGoal)).Length;
            if (done == total)
                return "Little kid chapter complete! ";
            var left = new List<string>();
            if (!record.SchoolDay)
                left.Add("the first school day");
            else if (record.Hobby == Hobby.None)
                left.Add("a hobby to choose");
            else if (record.Practice < KidChapter.PracticeTimes)
                left.Add($"{HobbyWord(record.Hobby)} practice {record.Practice} of {KidChapter.PracticeTimes}");
            if (!record.BestFriend)
                left.Add("a best friend to make");
            return $"Little kid chapter {done} of {total}: " + string.Join(", ", left) + ". ";
        }
    }
}
