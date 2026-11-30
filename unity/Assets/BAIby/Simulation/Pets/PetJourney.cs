using System;
using System.Collections.Generic;

namespace BAIby.Simulation.Pets
{
    // A grown pet's journey goals (docs/life-journey.md, the pet's whole journey). Saved as numbers: append only.
    public enum PetJourneyGoal { Adventure = 0, PetShow = 1, BestFriend = 2, GoldenYears = 3 }

    public sealed class PetJourneyRecord
    {
        public PetJourneyRecord(bool adventure, bool show, IEnumerable<PetJourneyGoal> celebrated)
        {
            Adventure = adventure;
            Show = show;
            var done = new List<PetJourneyGoal>();
            foreach (var goal in celebrated ?? Array.Empty<PetJourneyGoal>())
            {
                if (Enum.IsDefined(typeof(PetJourneyGoal), goal) && !done.Contains(goal))
                    done.Add(goal);
            }

            Celebrated = done.AsReadOnly();
        }

        public bool Adventure { get; }
        public bool Show { get; }
        public IReadOnlyList<PetJourneyGoal> Celebrated { get; }

        public static readonly PetJourneyRecord Empty = new PetJourneyRecord(false, false, null);

        public PetJourneyRecord With(bool? adventure = null, bool? show = null, IEnumerable<PetJourneyGoal> celebrated = null) =>
            new PetJourneyRecord(adventure ?? Adventure, show ?? Show, celebrated ?? Celebrated);
    }

    // The pet's journey after it grows up: an adventure in its own way (a dog's day at the beach, a cat's garden
    // expedition, a rabbit's meadow, a hamster's maze, a fish's tank makeover), then a pet show and its ribbon, a best
    // friend among the neighbourhood pets, and from day 150 its golden years: slower, cosier, loved just the same.
    // Pets never die of neglect, and in BAIby they simply grow old happily. Pure; the household keeps the record.
    public static class PetJourney
    {
        public static readonly TimeSpan SeniorAge = TimeSpan.FromDays(150);
        public const string ShowMoment = "pet.show";

        public static bool IsSenior(PetState state) => state != null && state.IsGrown && state.Age >= SeniorAge;

        public static string AdventureMoment(Species species) => "adventure." + species.ToString().ToLowerInvariant();

        public static string DueMoment(PetState state, PetJourneyRecord record)
        {
            if (state == null || !state.IsGrown)
                return null;
            if (!record.Adventure)
                return AdventureMoment(state.Species);
            return record.Show ? null : ShowMoment;
        }

        public static PetJourneyRecord Answered(PetJourneyRecord record, string id)
        {
            if (id == ShowMoment)
                return record.With(show: true);
            return id != null && id.StartsWith("adventure.", StringComparison.Ordinal) ? record.With(adventure: true) : record;
        }

        public static bool Done(PetJourneyGoal goal, PetJourneyRecord record, bool bestFriend, bool senior)
        {
            switch (goal)
            {
                case PetJourneyGoal.Adventure: return record.Adventure;
                case PetJourneyGoal.PetShow: return record.Show;
                case PetJourneyGoal.BestFriend: return bestFriend;
                case PetJourneyGoal.GoldenYears: return senior;
                default: return false;
            }
        }

        public static (IReadOnlyList<PetJourneyGoal> Goals, PetJourneyRecord Record) Celebrate(PetJourneyRecord record, bool bestFriend,
            bool senior)
        {
            var news = new List<PetJourneyGoal>();
            var celebrated = new List<PetJourneyGoal>(record.Celebrated);
            foreach (PetJourneyGoal goal in Enum.GetValues(typeof(PetJourneyGoal)))
            {
                if (Done(goal, record, bestFriend, senior) && !celebrated.Contains(goal))
                {
                    news.Add(goal);
                    celebrated.Add(goal);
                }
            }

            return (news, news.Count == 0 ? record : record.With(celebrated: celebrated));
        }
    }
}
