using System.Collections.Generic;
using BAIby.Simulation;
using UnityEngine;

namespace BAIby.Presentation
{
    // The toddler chapter (docs/life-journey.md, chapter 2): a baby who walks and talks in little sentences is a
    // toddler. Its chapter goals (a first sentence, trying every food, potty training, a first friend) are counted
    // from care and moments, celebrated once each with stars, and shown on Growth. It uses the walker art until the
    // toddler illustrations arrive.
    public sealed partial class NurseryPreview
    {
        // After care or a moment: counts it for the chapter and celebrates what it completed (null when nothing did).
        private string NoteToddler(CareAction? action = null, Food food = Food.Milk, bool friend = false)
        {
            var slot = household?.Active?.Slot ?? -1;
            var state = session?.State;
            if (slot < 0 || state == null || !household.IsToddler(slot))
                return null;
            IReadOnlyList<ToddlerGoal> goals;
            try
            {
                goals = household.NoteToddler(slot, action, food, friend);
            }
            catch (System.Exception error)
            {
                Debug.LogWarning("The toddler chapter couldn't be saved: " + error.Message);
                return null;
            }

            var record = household.ToddlerOf(slot);
            string line = null;
            if (action == CareAction.ChangeDiaper)
                line = record.Potty >= ToddlerChapter.PottyTimes
                    ? $"Potty time! {state.Name} did it all by themselves."
                    : $"Potty time! {state.Name} is learning: {record.Potty} of {ToddlerChapter.PottyTimes}.";
            foreach (var goal in goals)
                line = (line == null ? string.Empty : line + " ") + GoalLine(state.Name, goal, record);
            if (goals.Count > 0)
            {
                FloatHearts(8, "Star");
                ShowProgressNews();
            }

            return line;
        }

        private static string GoalLine(string name, ToddlerGoal goal, ToddlerRecord record)
        {
            switch (goal)
            {
                case ToddlerGoal.FirstSentence:
                    return $"{name} is a toddler now! First little sentence: \"More banana, please!\" A new chapter begins.";
                case ToddlerGoal.NewFoods:
                    return $"{name} has tried every food! Picky eater no more (well, mostly).";
                case ToddlerGoal.PottyTrained:
                    return $"Potty trained! Big {name} doesn't need nappies any more.";
                case ToddlerGoal.FirstFriend:
                    return $"{name} made a first friend! Playdates are the best.";
                default:
                    return string.Empty;
            }
        }

        // Growth's chapter line: "Toddler chapter 2 of 4: foods 2 of 3, potty 3 of 5, a first friend to make."
        private string ToddlerLine(BabyState state)
        {
            var slot = household?.Active?.Slot ?? -1;
            if (slot < 0 || !ToddlerChapter.IsToddler(state))
                return string.Empty;
            var record = household.ToddlerOf(slot);
            var done = ToddlerChapter.DoneCount(record);
            var total = System.Enum.GetValues(typeof(ToddlerGoal)).Length;
            if (done == total)
                return "Toddler chapter complete! ";
            var left = new List<string>();
            if (!ToddlerChapter.Done(ToddlerGoal.NewFoods, record))
                left.Add($"foods {record.Foods.Count} of {ToddlerChapter.FoodCount}");
            if (!ToddlerChapter.Done(ToddlerGoal.PottyTrained, record))
                left.Add($"potty {record.Potty} of {ToddlerChapter.PottyTimes}");
            if (!ToddlerChapter.Done(ToddlerGoal.FirstFriend, record))
                left.Add("a first friend to make");
            return $"Toddler chapter {done} of {total}: " + string.Join(", ", left) + ". ";
        }
    }
}
