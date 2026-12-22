using System;
using System.Collections.Generic;

namespace BAIby.Simulation.Pets
{
    // One friend of a companion: which of its two friends, how close they are (0 to 100), the day they last played,
    // and how many fall-outs they have made up from.
    public sealed class FriendRecord
    {
        public FriendRecord(int index, int level, long lastDay, int madeUp)
        {
            Index = Math.Max(0, Math.Min(index, Friends.PerCompanion - 1));
            Level = Math.Max(0, Math.Min(level, Friends.MaxLevel));
            LastDay = lastDay;
            MadeUp = Math.Max(0, madeUp);
        }

        public int Index { get; }
        public int Level { get; }
        public long LastDay { get; }
        public int MadeUp { get; }
    }

    // Friends (docs/life-journey.md, relationships): each companion has two possible friends: little ones from the
    // street for a baby, neighbourhood pets for a pet. A playdate brings a friend closer (+12), making up after a
    // fall-out a little more (+6); after a week apart a friendship fades by 2 a day, never below a new friend's 10.
    // Little fall-outs only happen once a friendship is real (30 or more), and every one ends in making up.
    // 80 or more is best friends. Pure; the household keeps the records.
    public static class Friends
    {
        public const int PerCompanion = 2;
        public const int MaxLevel = 100;
        public const int PlaydateGain = 12;
        public const int MakeUpGain = 6;
        public const int FalloutFrom = 30;
        public const int BestFrom = 80;
        public const int Floor = 10;
        public const int FadeAfterDays = 7;

        private static readonly string[] Playmates = { "Sam", "Mia", "Leo", "Ava", "Noah", "Zara", "Theo", "Lily" };

        // The friend's name (and, for a pet, who they are): fixed for a companion by its seed. A friend never shares
        // the companion's own name (`avoid`; "Biscuit" the corgi has no "Biscuit, the beagle next door"), and the two
        // friends never share one: such a friend takes the next free name, and every other friend keeps theirs.
        public static string NameOf(long seed, int index, Species? species, string avoid = null)
        {
            // The first friend, moving off the companion's name, steps round the second friend's own name.
            var second = RawName(seed, 1, species);
            var keep = second != RawName(seed, 0, species) && !SameName(second, avoid) ? second : null;
            var first = Resolve(seed, 0, species, avoid, keep);
            return index <= 0 ? first : Resolve(seed, index, species, avoid, first);
        }

        private static string Resolve(long seed, int index, Species? species, string avoid, string taken)
        {
            var name = RawName(seed, index, species);
            if (!SameName(name, avoid) && name != taken)
                return name;
            var names = species == null ? Playmates : Pals(species.Value);
            var start = Array.IndexOf(names, name);
            for (var step = 1; step <= names.Length; step++)
            {
                var next = names[(start + step) % names.Length];
                if (!SameName(next, avoid) && next != taken)
                    return next;
            }

            foreach (var spare in Spares(species))
            {
                if (!SameName(spare, avoid) && spare != taken)
                    return spare;
            }

            return name;
        }

        private static string RawName(long seed, int index, Species? species)
        {
            var pick = (int)((ulong)(seed * 31 + index * 7919) % 1000);
            if (species == null)
                return Playmates[(pick + index * 3) % Playmates.Length];
            var pals = Pals(species.Value);
            return pals[(pick + index) % pals.Length];
        }

        private static bool SameName(string friend, string name) =>
            !string.IsNullOrWhiteSpace(name) &&
            string.Equals(ShortName(friend).Trim(), name.Trim(), StringComparison.OrdinalIgnoreCase);

        // Stand-ins for a friend whose name the companion already has, when the usual friends run out.
        private static string[] Spares(Species? species)
        {
            switch (species)
            {
                case null: return new[] { "Ruby", "Finn" };
                case Species.Dog: return new[] { "Waffles, the pug from the park", "Juno, the spaniel next door" };
                case Species.Cat: return new[] { "Pebble, the cat from the corner shop", "Ginger, the cat next door" };
                case Species.Rabbit: return new[] { "Bramble, the bunny from the farm", "Poppy, the bunny next door" };
                case Species.Hamster: return new[] { "Sesame, the hamster at school", "Crumble, the hamster next door" };
                default: return new[] { "Sunny, the guppy at the pet shop", "Ripple, a friend's goldfish" };
            }
        }

        private static string[] Pals(Species species)
        {
            switch (species)
            {
                case Species.Dog: return new[] { "Biscuit, the beagle next door", "Pepper, the poodle from the park", "Rocky, the collie down the road" };
                case Species.Cat: return new[] { "Luna, the cat across the road", "Mochi, the fluffy cat next door", "Tiger, the garden cat" };
                case Species.Rabbit: return new[] { "Clover, the bunny next door", "Thumper, the rabbit from the pet shop", "Daisy, the lop-eared bunny" };
                case Species.Hamster: return new[] { "Peanut, the hamster next door", "Nibbles, a friend's hamster" };
                default: return new[] { "Shelly, the snail in the tank", "Bubbles, a friend's goldfish" };
            }
        }

        // Just the name, for short lines ("Biscuit").
        public static string ShortName(string name)
        {
            var comma = name.IndexOf(',');
            return comma > 0 ? name.Substring(0, comma) : name;
        }

        // How close they are today, after any fading.
        public static int LevelOn(FriendRecord record, long day)
        {
            if (record == null)
                return 0;
            var apart = day - record.LastDay - FadeAfterDays;
            if (apart <= 0)
                return record.Level;
            var faded = record.Level - (int)Math.Min(apart * 2, MaxLevel);
            return Math.Max(Math.Min(record.Level, Floor), faded);
        }

        // Which friend today's playdate or fall-out is with: the first friend until it is a good friend, then now and
        // then the second.
        public static int FriendFor(IReadOnlyDictionary<int, FriendRecord> friends, long day, bool fallout)
        {
            friends.TryGetValue(0, out var first);
            friends.TryGetValue(1, out var second);
            if (fallout)
                return second != null && LevelOn(second, day) >= FalloutFrom && (first == null || LevelOn(first, day) < FalloutFrom || day % 2 == 1) ? 1 : 0;
            return first != null && LevelOn(first, day) >= 40 && day % 3 == 0 ? 1 : 0;
        }

        public static bool AnyFalloutReady(IReadOnlyDictionary<int, FriendRecord> friends, long day)
        {
            foreach (var friend in friends.Values)
            {
                if (LevelOn(friend, day) >= FalloutFrom)
                    return true;
            }

            return false;
        }

        // After a playdate (or making up after a fall-out): the friend's record, and whether they just became best friends.
        public static (FriendRecord Record, bool BecameBest) Played(FriendRecord record, int index, long day, bool madeUp)
        {
            var before = record == null ? 0 : LevelOn(record, day);
            var level = Math.Min(MaxLevel, Math.Max(before, Floor) + (madeUp ? MakeUpGain : PlaydateGain));
            var next = new FriendRecord(index, level, day, (record?.MadeUp ?? 0) + (madeUp ? 1 : 0));
            return (next, before < BestFrom && level >= BestFrom);
        }

        public static string Closeness(int level) =>
            level >= BestFrom ? "best friend" : level >= 50 ? "good friend" : level >= FalloutFrom ? "friend" : "new friend";
    }
}
