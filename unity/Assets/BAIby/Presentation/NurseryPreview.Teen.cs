using System;
using System.Collections.Generic;
using BAIby.Simulation;
using UnityEngine;

namespace BAIby.Presentation
{
    // The teen chapter (docs/life-journey.md, chapter 5): from day 90 a school kid is a teen. A passion, a first job,
    // a disagreement talked through and the school dance are moments of their own, one a day. The dance is with friends,
    // or a shy first crush only when a parent switched that storyline on in Grown-ups. Each goal pays stars once.
    public sealed partial class NurseryPreview
    {
        private string NoteTeen()
        {
            var slot = household?.Active?.Slot ?? -1;
            var state = session?.State;
            if (slot < 0 || state == null || !household.IsTeen(slot))
                return null;
            IReadOnlyList<TeenGoal> goals;
            try
            {
                goals = household.NoteTeen(slot);
            }
            catch (Exception error)
            {
                Debug.LogWarning("The teen chapter couldn't be saved: " + error.Message);
                return null;
            }

            if (goals.Count == 0)
                return null;
            var record = household.TeenOf(slot);
            var lines = new List<string>();
            foreach (var goal in goals)
                lines.Add(TeenGoalLine(state.Name, goal, record.Passion));
            FloatHearts(8, "Star");
            ShowProgressNews();
            return string.Join(" ", lines);
        }

        private static string TeenGoalLine(string name, TeenGoal goal, Passion passion)
        {
            switch (goal)
            {
                case TeenGoal.Passion:
                    return $"{name} has found a passion: {(passion == Passion.Sport ? "sport" : passion == Passion.Art ? "art" : "drama")}!";
                case TeenGoal.FirstJob: return $"{name}'s first job! Responsible and proud.";
                case TeenGoal.TalkedItThrough: return "You talked it through together. That's how trust grows.";
                case TeenGoal.SchoolDance: return $"{name} went to the school dance. A night to remember!";
                default: return string.Empty;
            }
        }

        // Growth's chapter line, for a teen.
        private string TeenLine(BabyState state)
        {
            var slot = household?.Active?.Slot ?? -1;
            if (slot < 0 || !TeenChapter.IsTeen(state))
                return string.Empty;
            var record = household.TeenOf(slot);
            var done = TeenChapter.DoneCount(record);
            var total = Enum.GetValues(typeof(TeenGoal)).Length;
            if (done == total)
                return "Teen chapter complete! ";
            var left = new List<string>();
            if (record.Passion == Passion.None)
                left.Add("a passion to find");
            if (!record.Job)
                left.Add("a first job");
            if (!record.Talked)
                left.Add("a talk to have");
            if (!record.Dance)
                left.Add("the school dance");
            return $"Teen chapter {done} of {total}: " + string.Join(", ", left) + ". ";
        }

        // Grown-ups: the optional first-crush storyline for teens (off by default, behind the gate).
        private void ToggleTeenCrush()
        {
            if (household == null)
                return;
            var on = !household.TeenCrush;
            try
            {
                household.SetTeenCrush(on);
            }
            catch (Exception error)
            {
                ReportFailure(error, "That couldn't be changed. Please try again.");
                return;
            }

            settings.Show(household, PlaytestOn, playtest);
            settings.Feedback.text = on
                ? "Teens may have a shy first crush before the school dance: a smile, a blush, one dance. Nothing more."
                : "Teens go to the school dance with friends. No crush storyline.";
        }
    }
}
