using System;
using System.Collections.Generic;
using System.Linq;
using BAIby.Simulation;
using BAIby.Simulation.Pets;

namespace BAIby.Application
{
    // A pet's Paw Power as its sheet shows it.
    public sealed class PawCard
    {
        public PawCard(BirthGifts gifts, int level, int power, int next, int cost)
        {
            Gifts = gifts;
            Level = level;
            Power = power;
            Next = next;
            Cost = cost;
        }

        public BirthGifts Gifts { get; }
        public int Level { get; }
        public int Power { get; }
        // Its Paw Power a level up; the same as Power at the last level.
        public int Next { get; }
        // Hearts for that level; 0 at the last one.
        public int Cost { get; }
        public bool IsTop => Level >= PawPower.MaxLevel;
    }

    // Hearts and Paw Power (docs/paw-power.md), the household's side. Every pet that lives here fills the jar by the hour, a
    // happy one up to twice as fast, and hearts raise a pet's level. How happy a pet is is read before its needs move on, so a
    // night counts at how it was tucked in. The jar is written with the home whenever something else is; its own clock tells
    // the next launch what is still to be added.
    public sealed partial class HouseholdSession
    {
        private HeartRecord hearts = HeartRecord.Empty;

        // Hearts to spend.
        public long Hearts => hearts.Hearts;

        // The jar as it is now, without a write.
        public HeartRecord HeartJar => FilledHearts();

        // When the jar is full; null while nobody fills it.
        public DateTimeOffset? HeartsFullAt
        {
            get
            {
                var jar = FilledHearts();
                return jar.IsFull ? now() : jar.FilledTo.HasValue ? now().AddHours(HeartRecord.FullAfter - jar.Hours) : (DateTimeOffset?)null;
            }
        }

        // A pet's birth gifts, level and Paw Power; null for a baby or an empty slot.
        public PawCard PawOf(int slot)
        {
            var companion = Find(slot);
            if (companion?.PetState == null)
                return null;
            var gifts = GiftsOf(slot);
            var level = hearts.LevelOf(slot);
            var power = PowerOf(slot, gifts, level);
            return new PawCard(gifts, level, power, level >= PawPower.MaxLevel ? power : PowerOf(slot, gifts, level + 1),
                PawPower.Cost(level));
        }

        // The pets that could be raised a level now, the cheapest first.
        public IReadOnlyList<int> CanRaise => companions.Where(c => c.PetState != null && !IsResting(c.Slot))
            .Select(c => (c.Slot, Cost: PawPower.Cost(hearts.LevelOf(c.Slot)))).Where(c => c.Cost > 0 && c.Cost <= hearts.Hearts)
            .OrderBy(c => c.Cost).Select(c => c.Slot).ToList();

        // Empties the jar. Returns what each pet had put in it (none: it was empty).
        public IReadOnlyList<(int Slot, long Hearts)> CollectHearts()
        {
            var before = hearts;
            var full = FilledHearts();
            var found = companions.Where(c => full.Jar.ContainsKey(c.Slot)).Select(c => (c.Slot, (long)Math.Floor(full.Jar[c.Slot])))
                .Where(c => c.Item2 > 0).ToList();
            if (found.Count == 0)
                return found;
            hearts = full.Collect();
            WriteHearts(before);
            return found;
        }

        // Raises a pet a level. False when there are too few hearts, or no level left.
        public bool RaisePaw(int slot)
        {
            if (Find(slot)?.PetState == null || IsResting(slot))
                return false;
            var before = hearts;
            // The hours so far were earned at the level it had.
            var next = FilledHearts().Raise(slot);
            if (next == null)
                return false;
            hearts = next;
            WriteHearts(before);
            return true;
        }

        private void WriteHearts(HeartRecord before)
        {
            try
            {
                WriteManifest();
            }
            catch
            {
                hearts = before;
                throw;
            }
        }

        // What its adoption drew, unless treats made them grow or it came from the gate.
        private BirthGifts GiftsOf(int slot) => hearts.Gifts.TryGetValue(slot, out var its) ? its
            : BirthGifts.Born(PetProfile.SeedFor(Find(slot).AdoptedAt, slot));

        private int PowerOf(int slot, BirthGifts gifts, int level)
        {
            var profile = ProfileOf(slot);
            if (profile != null)
                return PawPower.Of(gifts, profile.Points(PetStat.Smarts), profile.Points(PetStat.Energy), profile.Points(PetStat.Charm), level);
            // The others learn no tricks: how close they have grown counts instead (its best, so the number never drops).
            var bond = (int)(Find(slot)?.PetState?.HighestBond ?? 0);
            return PawPower.Of(gifts, bond, bond, bond, level);
        }

        // Fills the jar up to now with every pet as it was last seen. Called before anything moves a pet's needs on.
        private void SettleHearts() => hearts = FilledHearts();

        private HeartRecord FilledHearts()
        {
            var perHour = HeartsPerHour();
            // The first pet to come home started the jar.
            var since = perHour.Count == 0 ? now().UtcTicks
                : companions.Where(c => perHour.ContainsKey(c.Slot)).Min(c => c.AdoptedAt.UtcTicks);
            return perHour.Count == 0 && hearts.FilledTo == null ? hearts : hearts.Fill(perHour, since, now().UtcTicks);
        }

        private Dictionary<int, double> HeartsPerHour()
        {
            var perHour = new Dictionary<int, double>();
            foreach (var companion in companions)
            {
                var state = companion.PetState;
                if (state == null || IsResting(companion.Slot))
                    continue;
                var happiness = state.Meters.Count == 0 ? 0 : state.Meters.Values.Average() / 100;
                perHour[companion.Slot] = PawPower.HeartsPerHour(PowerOf(companion.Slot, GiftsOf(companion.Slot), hearts.LevelOf(companion.Slot)), happiness);
            }

            return perHour;
        }
    }
}
