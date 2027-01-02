using System;
using System.Collections.Generic;
using System.Linq;
using BAIby.Simulation;
using BAIby.Simulation.Pets;

namespace BAIby.Application
{
    // What everyone in the Big House does together at one tap.
    public enum HouseTime { Dinner, Play, Nap }

    // How one pet took it: it joined in, there was no need (a full tummy), or it would not (poorly, or in a mood).
    public enum HouseAnswer { Joined, NoNeed, Refused }

    // The Big House (ProductIds.BigHouse): one large room where up to six of the household's pets are together. Fish stay in
    // their tank and babies in their nursery. Everything done there is the same care as in each pet's own room, by the same
    // rules, so it is a quicker way to look after many, never a better one.
    public static class BigHouse
    {
        public const int Places = 6;

        // From here on a rack or a bowl needs no topping up.
        private const double Plenty = 90;

        public static bool Welcomes(Species species) => species != Species.Fish;

        // The care a species gets at a time, in order; none when it has nothing of the kind (a rabbit's nap is only a nap).
        public static IReadOnlyList<PetVerb> CareAt(HouseTime time, Species species)
        {
            switch (time)
            {
                case HouseTime.Dinner:
                    switch (species)
                    {
                        case Species.Cat:
                        case Species.Dog: return Feed;
                        case Species.Rabbit: return HayAndGreens;
                        case Species.Hamster: return Bowl;
                    }

                    break;
                case HouseTime.Play:
                    switch (species)
                    {
                        case Species.Cat: return Wand;
                        case Species.Dog: return Fetch;
                        case Species.Rabbit: return FloorTime;
                        case Species.Hamster: return Wheel;
                    }

                    break;
                case HouseTime.Nap:
                    switch (species)
                    {
                        case Species.Cat:
                        case Species.Hamster: return Nap;
                        case Species.Dog: return Rest;
                    }

                    break;
            }

            return Array.Empty<PetVerb>();
        }

        // Whether a care would only be too much of a good thing now: a meal on a full tummy, hay on a full rack.
        internal static bool IsPlenty(PetSimulation pets, PetState state, PetVerb verb) =>
            verb == PetVerb.Hay ? state.Meter(PetMeter.Hay) >= Plenty
            : (verb == PetVerb.Feed || verb == PetVerb.Greens || verb == PetVerb.Bowl) && pets.IsFull(state);

        private static readonly PetVerb[] Feed = { PetVerb.Feed };
        private static readonly PetVerb[] HayAndGreens = { PetVerb.Hay, PetVerb.Greens };
        private static readonly PetVerb[] Bowl = { PetVerb.Bowl };
        private static readonly PetVerb[] Wand = { PetVerb.Wand };
        private static readonly PetVerb[] Fetch = { PetVerb.Fetch };
        private static readonly PetVerb[] FloorTime = { PetVerb.FloorTime };
        private static readonly PetVerb[] Wheel = { PetVerb.Wheel };
        private static readonly PetVerb[] Nap = { PetVerb.Nap };
        private static readonly PetVerb[] Rest = { PetVerb.Rest };
    }

    // What one pet of the Big House made of dinner, play or nap time.
    public readonly struct HouseOutcome
    {
        public HouseOutcome(HouseAnswer answer, PetCue cue, IReadOnlyList<PetVerb> given, bool completedCareDay,
            IReadOnlyList<PetBreed> unlockedBreeds)
        {
            Answer = answer;
            Cue = cue;
            Given = given ?? Array.Empty<PetVerb>();
            CompletedCareDay = completedCareDay;
            UnlockedBreeds = unlockedBreeds ?? Array.Empty<PetBreed>();
        }

        public HouseAnswer Answer { get; }
        // The last care's cue; Content when none was given.
        public PetCue Cue { get; }
        // The care it really had: not what it has plenty of, nor what it would not take.
        public IReadOnlyList<PetVerb> Given { get; }
        public bool CompletedCareDay { get; }
        // Breeds this care earned, announced once (as PetCareOutcome does).
        public IReadOnlyList<PetBreed> UnlockedBreeds { get; }
    }

    public sealed partial class HouseholdSession
    {
        public bool HasBigHouse => entitlements != null && entitlements.Owns(ProductIds.BigHouse);

        // Who is in the Big House now: the first six pets in Home order that are awake and at home. A pet beyond them is as
        // well off in its own room.
        public IReadOnlyList<HouseholdCompanion> HousePets
        {
            get
            {
                var inside = new List<HouseholdCompanion>();
                foreach (var companion in companions)
                    if (inside.Count < BigHouse.Places && companion.PetState != null && BigHouse.Welcomes(companion.PetState.Species) &&
                        !IsResting(companion.Slot) && !IsAway(companion.Slot))
                        inside.Add(companion);
                return inside.AsReadOnly();
            }
        }

        // Gives one pet its part of dinner, play or nap time. What it has plenty of is left out, so ringing the bell twice
        // never overfeeds anyone. A write that fails throws, as in ApplyPetCare.
        public HouseOutcome CareInHouse(int slot, HouseTime time)
        {
            var species = AwakePet(slot).PetState.Species;
            if (!BigHouse.Welcomes(species))
                throw new InvalidOperationException($"A {species} does not come to the Big House.");

            var verbs = BigHouse.CareAt(time, species);
            var answer = verbs.Count == 0 ? HouseAnswer.Joined : HouseAnswer.NoNeed;
            var cue = PetCue.Content;
            var completed = false;
            var given = new List<PetVerb>();
            var unlocked = new List<PetBreed>();
            foreach (var verb in verbs)
            {
                if (BigHouse.IsPlenty(pets, PreviewPetState(slot), verb))
                    continue;
                // The dinner bell serves each pet what is in its own bowl.
                var outcome = ApplyPetCare(slot, verb, verb == PetVerb.Feed ? BowlOf(slot) : PetFood.Everyday);
                cue = outcome.Cue;
                if (!Refused(cue))
                {
                    answer = HouseAnswer.Joined;
                    given.Add(verb);
                }
                else if (answer != HouseAnswer.Joined)
                {
                    answer = HouseAnswer.Refused;
                }

                completed |= outcome.CompletedCareDay;
                unlocked.AddRange(outcome.UnlockedBreeds);
            }

            return new HouseOutcome(answer, cue, given, completed, unlocked);
        }

        // How close the pets of the Big House are, two by two.
        public Housemates Housemates => housemates;

        // A playtest's clock for friendships: every playdate and every call counts at once, whatever the day has had.
        public bool QuickFriends { get; set; }

        private long FriendsDay => PetCareDays.DayNumber(now());

        // Whether a pet can still have a playdate today.
        public bool CanPlaydate(int slot) => QuickFriends || !housemates.HasPlayed(slot, FriendsDay);

        // How many more playdates there can be today in the Big House.
        public int PlaydatesLeft => HousePets.Count(pet => CanPlaydate(pet.Slot)) / 2;

        // Those who joined in at dinner, play or nap time: the first of a day brings two of them closer. Null when nobody came
        // closer. When it can't be saved it throws, and nothing changed.
        public FriendStep ShareInHouse(HouseTime time, IReadOnlyList<int> slots)
        {
            var bond = time == HouseTime.Dinner ? HouseBond.Dinner : time == HouseTime.Play ? HouseBond.Play : HouseBond.Nap;
            return Befriend(Today().Share(bond, slots, FriendsDay));
        }

        // Two pets of the Big House play together because the player asked them to. It is no care: nothing but their friendship
        // changes. When it can't be saved it throws, and they have not played.
        public FriendStep Playdate(int first, int second)
        {
            var here = HousePets;
            if (!here.Any(pet => pet.Slot == first) || !here.Any(pet => pet.Slot == second))
                throw new InvalidOperationException("Both have to be in the Big House.");
            return Befriend(Today().Playdate(first, second, FriendsDay));
        }

        private Housemates Today() => QuickFriends ? new Housemates(housemates.Pairs, 0, null, null) : housemates;

        private FriendStep Befriend((Housemates Next, FriendStep Step) change)
        {
            if (change.Step == null)
                return null;
            var before = housemates;
            housemates = change.Next;
            try
            {
                WriteManifest();
            }
            catch
            {
                housemates = before;
                throw;
            }

            return change.Step;
        }

        // The family photos the household has kept, the newest first.
        public FamilyAlbum FamilyAlbum => familyAlbum;

        // Keeps a family photo. The first few of a day count as a photo taken, as in a pet's own room. When it can't be saved
        // it throws, and nothing was kept.
        public void KeepFamilyPhoto(FamilyPhoto photo)
        {
            if (photo == null)
                throw new ArgumentNullException(nameof(photo));
            var (albumBefore, progressBefore, journeyBefore, newsBefore, streakBefore) =
                (familyAlbum, progress, journey, pendingNews, StreakBonusWaiting);
            var today = PetCareDays.DayNumber(now());
            // (one of best friends was not taken by the player)
            var counts = !photo.BestFriends && familyAlbum.Photos.Count(kept => !kept.BestFriends &&
                PetCareDays.DayNumber(TripClock(kept.At)) == today) < FamilyAlbum.CountedPerDay;
            familyAlbum = familyAlbum.With(photo);
            if (counts)
                NoteProgress(new[] { Deed.Photo }, 0, false);
            try
            {
                WriteManifest();
            }
            catch
            {
                (familyAlbum, progress, journey, pendingNews, StreakBonusWaiting) =
                    (albumBefore, progressBefore, journeyBefore, newsBefore, streakBefore);
                throw;
            }
        }
    }
}
