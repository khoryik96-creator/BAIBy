using System;
using System.Collections.Generic;

namespace BAIby.Simulation
{
    // A teen's passion. Saved as numbers: append only.
    public enum Passion { None = 0, Sport = 1, Art = 2, Drama = 3 }

    // The teen chapter's goals (docs/life-journey.md, chapter 5). Saved as numbers: append only.
    public enum TeenGoal { Passion = 0, FirstJob = 1, TalkedItThrough = 2, SchoolDance = 3 }

    public sealed class TeenRecord
    {
        public TeenRecord(Passion passion, bool job, bool talked, bool dance, IEnumerable<TeenGoal> celebrated)
        {
            Passion = Enum.IsDefined(typeof(Passion), passion) ? passion : Passion.None;
            Job = job;
            Talked = talked;
            Dance = dance;
            var done = new List<TeenGoal>();
            foreach (var goal in celebrated ?? Array.Empty<TeenGoal>())
            {
                if (Enum.IsDefined(typeof(TeenGoal), goal) && !done.Contains(goal))
                    done.Add(goal);
            }

            Celebrated = done.AsReadOnly();
        }

        public Passion Passion { get; }
        public bool Job { get; }
        public bool Talked { get; }
        public bool Dance { get; }
        public IReadOnlyList<TeenGoal> Celebrated { get; }

        public static readonly TeenRecord Empty = new TeenRecord(Passion.None, false, false, false, null);

        public TeenRecord With(Passion? passion = null, bool? job = null, bool? talked = null, bool? dance = null,
            IEnumerable<TeenGoal> celebrated = null) =>
            new TeenRecord(passion ?? Passion, job ?? Job, talked ?? Talked, dance ?? Dance, celebrated ?? Celebrated);
    }

    // The teen chapter: a school kid from day 90 is a teen. Its moments come one a day in order: finding a passion
    // (sport, art or drama), a first job (walking the neighbour's dog), a disagreement with you talked through, and
    // the school dance. The dance goes with a group of friends, unless a parent has switched on the optional first-crush
    // storyline in Grown-ups: then it is a shy, sweet crush moment (no dating, nothing beyond a dance). Each goal is
    // celebrated once. Pure; the household keeps the record and the parent's choice.
    public static class TeenChapter
    {
        public static readonly TimeSpan TeenAge = TimeSpan.FromDays(90);
        public const string PassionMoment = "teen.passion";
        public const string JobMoment = "teen.job";
        public const string TalkMoment = "teen.curfew";
        public const string DanceMoment = "teen.dance";
        public const string CrushMoment = "teen.crush";

        public static bool IsTeen(BabyState state) => SchoolChapter.IsSchoolKid(state) && state.Age >= TeenAge;

        public static bool Done(TeenGoal goal, TeenRecord record)
        {
            switch (goal)
            {
                case TeenGoal.Passion: return record.Passion != Passion.None;
                case TeenGoal.FirstJob: return record.Job;
                case TeenGoal.TalkedItThrough: return record.Talked;
                case TeenGoal.SchoolDance: return record.Dance;
                default: return false;
            }
        }

        public static int DoneCount(TeenRecord record)
        {
            var n = 0;
            foreach (TeenGoal goal in Enum.GetValues(typeof(TeenGoal)))
            {
                if (Done(goal, record))
                    n++;
            }

            return n;
        }

        // The chapter moment due next (null when the chapter's moments are done).
        public static string DueMoment(TeenRecord record, bool crushAllowed) =>
            record.Passion == Passion.None ? PassionMoment
            : !record.Job ? JobMoment
            : !record.Talked ? TalkMoment
            : !record.Dance ? (crushAllowed ? CrushMoment : DanceMoment)
            : null;

        // What answering a chapter moment records (the passion choices are in Passion order).
        public static TeenRecord Answered(TeenRecord record, string id, int choice)
        {
            switch (id)
            {
                case PassionMoment: return choice >= 0 && choice < 3 ? record.With(passion: (Passion)(choice + 1)) : record;
                case JobMoment: return record.With(job: true);
                case TalkMoment: return record.With(talked: true);
                case DanceMoment:
                case CrushMoment: return record.With(dance: true);
                default: return record;
            }
        }

        public static (IReadOnlyList<TeenGoal> Goals, TeenRecord Record) Celebrate(TeenRecord record)
        {
            var news = new List<TeenGoal>();
            var celebrated = new List<TeenGoal>(record.Celebrated);
            foreach (TeenGoal goal in Enum.GetValues(typeof(TeenGoal)))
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
