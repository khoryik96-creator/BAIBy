using System;
using System.Collections.Generic;

namespace BAIby.Simulation
{
    // The school kid chapter's goals (docs/life-journey.md, chapter 4). Saved as numbers: append only.
    public enum SchoolGoal { ReportCard = 0, RodeABike = 1, TalentShow = 2, MadeUp = 3 }

    // A school kid's chapter so far: homework sessions, the bike and the talent show, making up after a fall-out, and
    // the goals already celebrated (each pays once).
    public sealed class SchoolRecord
    {
        public SchoolRecord(int homework, bool bike, bool talentShow, bool madeUp, IEnumerable<SchoolGoal> celebrated)
        {
            Homework = Math.Max(0, Math.Min(homework, SchoolChapter.HomeworkTimes));
            Bike = bike;
            TalentShow = talentShow;
            MadeUp = madeUp;
            var done = new List<SchoolGoal>();
            foreach (var goal in celebrated ?? Array.Empty<SchoolGoal>())
            {
                if (Enum.IsDefined(typeof(SchoolGoal), goal) && !done.Contains(goal))
                    done.Add(goal);
            }

            Celebrated = done.AsReadOnly();
        }

        public int Homework { get; }
        public bool Bike { get; }
        public bool TalentShow { get; }
        public bool MadeUp { get; }
        public IReadOnlyList<SchoolGoal> Celebrated { get; }

        public static readonly SchoolRecord Empty = new SchoolRecord(0, false, false, false, null);

        public SchoolRecord With(int? homework = null, bool? bike = null, bool? talentShow = null, bool? madeUp = null,
            IEnumerable<SchoolGoal> celebrated = null) =>
            new SchoolRecord(homework ?? Homework, bike ?? Bike, talentShow ?? TalentShow, madeUp ?? MadeUp, celebrated ?? Celebrated);
    }

    // The school kid chapter: a little kid from day 60 is a school kid. Story time is homework (five sessions bring a
    // report card that praises effort, never "cleverness"), learning to ride a bike and the talent show are moments
    // of their own (the show once there is some homework done), and making up after a fall-out with a friend is the
    // chapter's kindness goal. Each goal is celebrated once. Pure; the household keeps the record.
    public static class SchoolChapter
    {
        public const int HomeworkTimes = 5;
        public const int ShowAfterHomework = 2;
        public static readonly TimeSpan SchoolKidAge = TimeSpan.FromDays(60);
        public const string BikeMoment = "school.bike";
        public const string ShowMoment = "school.talentshow";

        public static bool IsSchoolKid(BabyState state) => KidChapter.IsLittleKid(state) && state.Age >= SchoolKidAge;

        public static bool Done(SchoolGoal goal, SchoolRecord record)
        {
            switch (goal)
            {
                case SchoolGoal.ReportCard: return record.Homework >= HomeworkTimes;
                case SchoolGoal.RodeABike: return record.Bike;
                case SchoolGoal.TalentShow: return record.TalentShow;
                case SchoolGoal.MadeUp: return record.MadeUp;
                default: return false;
            }
        }

        public static int DoneCount(SchoolRecord record)
        {
            var n = 0;
            foreach (SchoolGoal goal in Enum.GetValues(typeof(SchoolGoal)))
            {
                if (Done(goal, record))
                    n++;
            }

            return n;
        }

        public static SchoolRecord AfterHomework(SchoolRecord record) => record.With(homework: record.Homework + 1);

        // The chapter moment due today, if any: the bike first, then the talent show after a little homework.
        public static string DueMoment(SchoolRecord record) =>
            !record.Bike ? BikeMoment : !record.TalentShow && record.Homework >= ShowAfterHomework ? ShowMoment : null;

        public static (IReadOnlyList<SchoolGoal> Goals, SchoolRecord Record) Celebrate(SchoolRecord record)
        {
            var news = new List<SchoolGoal>();
            var celebrated = new List<SchoolGoal>(record.Celebrated);
            foreach (SchoolGoal goal in Enum.GetValues(typeof(SchoolGoal)))
            {
                if (Done(goal, record) && !celebrated.Contains(goal))
                {
                    news.Add(goal);
                    celebrated.Add(goal);
                }
            }

            return (news, news.Count == 0 ? record : record.With(celebrated: celebrated));
        }
    }
}
