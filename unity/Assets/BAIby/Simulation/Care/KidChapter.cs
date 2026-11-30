using System;
using System.Collections.Generic;

namespace BAIby.Simulation
{
    // A little kid's hobby. Saved as numbers: append only.
    public enum Hobby { None = 0, Music = 1, Drawing = 2, Swimming = 3 }

    // The little kid chapter's goals (docs/life-journey.md, chapter 3). Saved as numbers: append only.
    public enum KidGoal { FirstSchoolDay = 0, PickedHobby = 1, HobbyShowcase = 2, BestFriend = 3 }

    // A little kid's chapter so far: the first school day, the hobby and its practice, a best friend, and the goals
    // already celebrated (each pays once).
    public sealed class KidRecord
    {
        public KidRecord(bool schoolDay, Hobby hobby, int practice, bool bestFriend, IEnumerable<KidGoal> celebrated)
        {
            SchoolDay = schoolDay;
            Hobby = Enum.IsDefined(typeof(Hobby), hobby) ? hobby : Hobby.None;
            Practice = Math.Max(0, Math.Min(practice, KidChapter.PracticeTimes));
            BestFriend = bestFriend;
            var done = new List<KidGoal>();
            foreach (var goal in celebrated ?? Array.Empty<KidGoal>())
            {
                if (Enum.IsDefined(typeof(KidGoal), goal) && !done.Contains(goal))
                    done.Add(goal);
            }

            Celebrated = done.AsReadOnly();
        }

        public bool SchoolDay { get; }
        public Hobby Hobby { get; }
        public int Practice { get; }
        public bool BestFriend { get; }
        public IReadOnlyList<KidGoal> Celebrated { get; }

        public static readonly KidRecord Empty = new KidRecord(false, Hobby.None, 0, false, null);

        public KidRecord With(bool? schoolDay = null, Hobby? hobby = null, int? practice = null, bool? bestFriend = null,
            IEnumerable<KidGoal> celebrated = null) =>
            new KidRecord(schoolDay ?? SchoolDay, hobby ?? Hobby, practice ?? Practice, bestFriend ?? BestFriend, celebrated ?? Celebrated);
    }

    // The little kid chapter: a toddler from day 35 is a little kid. Its first school day comes first (a moment of its
    // own), then choosing a hobby (music, drawing or swimming), then five practices (playtime) for a recital, a drawing
    // on the fridge or a swimming badge, and a best friend. Each goal is celebrated once. Pure; the household keeps it.
    public static class KidChapter
    {
        public const int PracticeTimes = 5;
        public static readonly TimeSpan LittleKidAge = TimeSpan.FromDays(35);
        public const string SchoolMoment = "kid.school";
        public const string HobbyMoment = "kid.hobby";

        public static bool IsLittleKid(BabyState state) => ToddlerChapter.IsToddler(state) && state.Age >= LittleKidAge;

        public static bool Done(KidGoal goal, KidRecord record)
        {
            switch (goal)
            {
                case KidGoal.FirstSchoolDay: return record.SchoolDay;
                case KidGoal.PickedHobby: return record.Hobby != Hobby.None;
                case KidGoal.HobbyShowcase: return record.Hobby != Hobby.None && record.Practice >= PracticeTimes;
                case KidGoal.BestFriend: return record.BestFriend;
                default: return false;
            }
        }

        public static int DoneCount(KidRecord record)
        {
            var n = 0;
            foreach (KidGoal goal in Enum.GetValues(typeof(KidGoal)))
            {
                if (Done(goal, record))
                    n++;
            }

            return n;
        }

        // Playtime with a hobby chosen is practice.
        public static KidRecord AfterPlay(KidRecord record) =>
            record.Hobby == Hobby.None ? record : record.With(practice: record.Practice + 1);

        public static (IReadOnlyList<KidGoal> Goals, KidRecord Record) Celebrate(KidRecord record)
        {
            var news = new List<KidGoal>();
            var celebrated = new List<KidGoal>(record.Celebrated);
            foreach (KidGoal goal in Enum.GetValues(typeof(KidGoal)))
            {
                if (Done(goal, record) && !celebrated.Contains(goal))
                {
                    news.Add(goal);
                    celebrated.Add(goal);
                }
            }

            return (news, news.Count == 0 ? record : record.With(celebrated: celebrated));
        }

        // The hobby a choice of the hobby moment picks (its choices are in Hobby order).
        public static Hobby HobbyFor(int choice) => choice >= 0 && choice < 3 ? (Hobby)(choice + 1) : Hobby.None;
    }
}
