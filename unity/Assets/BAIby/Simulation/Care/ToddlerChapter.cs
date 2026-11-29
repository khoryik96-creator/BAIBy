using System;
using System.Collections.Generic;

namespace BAIby.Simulation
{
    // The toddler chapter's goals (docs/life-journey.md, chapter 2). Saved as numbers: append only.
    public enum ToddlerGoal { FirstSentence = 0, NewFoods = 1, PottyTrained = 2, FirstFriend = 3 }

    // A toddler's chapter so far: the foods tried, potty times, whether a first friend was made, and the goals already
    // celebrated (each pays once).
    public sealed class ToddlerRecord
    {
        public ToddlerRecord(IEnumerable<Food> foods, int potty, bool friend, IEnumerable<ToddlerGoal> celebrated)
        {
            var tried = new List<Food>();
            foreach (var food in foods ?? Array.Empty<Food>())
            {
                if (Enum.IsDefined(typeof(Food), food) && !tried.Contains(food))
                    tried.Add(food);
            }

            var done = new List<ToddlerGoal>();
            foreach (var goal in celebrated ?? Array.Empty<ToddlerGoal>())
            {
                if (Enum.IsDefined(typeof(ToddlerGoal), goal) && !done.Contains(goal))
                    done.Add(goal);
            }

            Foods = tried.AsReadOnly();
            Potty = Math.Max(0, Math.Min(potty, ToddlerChapter.PottyTimes));
            Friend = friend;
            Celebrated = done.AsReadOnly();
        }

        public IReadOnlyList<Food> Foods { get; }
        public int Potty { get; }
        public bool Friend { get; }
        public IReadOnlyList<ToddlerGoal> Celebrated { get; }

        public static readonly ToddlerRecord Empty = new ToddlerRecord(null, 0, false, null);
    }

    // The toddler chapter: once a baby walks and talks in little sentences, it is a toddler. The chapter's goals are
    // a first sentence (straight away), trying every food (picky eating, gently), potty training (five potty times
    // instead of nappy changes) and a first friend (a playdate moment). Each completed goal is celebrated once.
    // Pure; the household keeps the record.
    public static class ToddlerChapter
    {
        public const int PottyTimes = 5;
        public const int GoalStars = 25;

        public static bool IsToddler(BabyState state) =>
            state != null && state.CanWalk && state.HasFirstWords && TalkRules.TierOf(state.Age, state.Bond) == TalkTier.Toddler;

        public static int FoodCount => Enum.GetValues(typeof(Food)).Length;

        public static bool Done(ToddlerGoal goal, ToddlerRecord record)
        {
            switch (goal)
            {
                case ToddlerGoal.FirstSentence: return true;
                case ToddlerGoal.NewFoods: return record.Foods.Count >= FoodCount;
                case ToddlerGoal.PottyTrained: return record.Potty >= PottyTimes;
                case ToddlerGoal.FirstFriend: return record.Friend;
                default: return false;
            }
        }

        public static int DoneCount(ToddlerRecord record)
        {
            var n = 0;
            foreach (ToddlerGoal goal in Enum.GetValues(typeof(ToddlerGoal)))
            {
                if (Done(goal, record))
                    n++;
            }

            return n;
        }

        // Care a toddler was given: a meal adds its food, a nappy change becomes a potty time.
        public static ToddlerRecord AfterCare(ToddlerRecord record, CareAction action, Food food)
        {
            if (action == CareAction.Feed)
            {
                var foods = new List<Food>(record.Foods) { food };
                return new ToddlerRecord(foods, record.Potty, record.Friend, record.Celebrated);
            }

            if (action == CareAction.ChangeDiaper)
                return new ToddlerRecord(record.Foods, record.Potty + 1, record.Friend, record.Celebrated);
            return record;
        }

        public static ToddlerRecord WithFriend(ToddlerRecord record) =>
            new ToddlerRecord(record.Foods, record.Potty, true, record.Celebrated);

        // The goals done but not yet celebrated, and the record with them marked celebrated.
        public static (IReadOnlyList<ToddlerGoal> Goals, ToddlerRecord Record) Celebrate(ToddlerRecord record)
        {
            var news = new List<ToddlerGoal>();
            var celebrated = new List<ToddlerGoal>(record.Celebrated);
            foreach (ToddlerGoal goal in Enum.GetValues(typeof(ToddlerGoal)))
            {
                if (Done(goal, record) && !celebrated.Contains(goal))
                {
                    news.Add(goal);
                    celebrated.Add(goal);
                }
            }

            return (news, news.Count == 0 ? record : new ToddlerRecord(record.Foods, record.Potty, record.Friend, celebrated));
        }
    }
}
