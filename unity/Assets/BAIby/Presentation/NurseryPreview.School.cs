using System.Collections.Generic;
using BAIby.Simulation;
using UnityEngine;

namespace BAIby.Presentation
{
    // The school kid chapter (docs/life-journey.md, chapter 4): from day 60 a little kid is a school kid. Story time is
    // homework, and five sessions bring a report card that praises effort; riding a bike and the talent show are
    // moments of their own; making up after a fall-out with a friend is the kindness goal. Each goal pays stars once.
    public sealed partial class NurseryPreview
    {
        private string NoteSchool(bool homework = false)
        {
            var slot = household?.Active?.Slot ?? -1;
            var state = session?.State;
            if (slot < 0 || state == null || !household.IsSchoolKid(slot))
                return null;
            IReadOnlyList<SchoolGoal> goals;
            try
            {
                goals = household.NoteSchool(slot, homework);
            }
            catch (System.Exception error)
            {
                Debug.LogWarning("The school kid chapter couldn't be saved: " + error.Message);
                return null;
            }

            var record = household.SchoolOf(slot);
            string line = null;
            if (homework && record.Homework < SchoolChapter.HomeworkTimes)
                line = $"Homework time! {state.Name} works on spelling and sums: {record.Homework} of {SchoolChapter.HomeworkTimes}.";
            foreach (var goal in goals)
                line = (line == null ? string.Empty : line + " ") + SchoolGoalLine(state.Name, goal);
            if (goals.Count > 0)
            {
                FloatHearts(8, "Star");
                ShowProgressNews();
            }

            return line;
        }

        private static string SchoolGoalLine(string name, SchoolGoal goal)
        {
            switch (goal)
            {
                case SchoolGoal.ReportCard: return $"Report card day! \"{name} tries so hard and is kind to everyone.\" Proud moment.";
                case SchoolGoal.RodeABike: return $"{name} can ride a bike!";
                case SchoolGoal.TalentShow: return $"{name} was a star at the talent show!";
                case SchoolGoal.MadeUp: return $"{name} made up after a fall-out, kindly and bravely. That takes heart.";
                default: return string.Empty;
            }
        }

    }
}
