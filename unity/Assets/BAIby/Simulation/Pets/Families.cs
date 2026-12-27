using System;
using System.Collections.Generic;
using System.Linq;

namespace BAIby.Simulation.Pets
{
    // Two crowned pets of the same kind, a girl and a boy, can have a baby (docs/families.md). It costs crown coins and a room,
    // it comes the next day, and it takes after them: the breed of one, a colour of theirs, a character of theirs, and each gift
    // from one or the other, now and then a point better. So the grandchildren can be born better than any pet that was adopted.
    //
    // Plain C#: who the baby is comes from the household's seed and how many were born before it, and is saved with the nest, so
    // reloading never changes it.
    public static class Families
    {
        public const int Price = 10;
        public static readonly TimeSpan Nesting = TimeSpan.FromHours(24);
        // Between a pet's babies, from the day the nest was made.
        public static readonly TimeSpan Break = TimeSpan.FromDays(14);

        // One in so many is born a point better in a gift, and in a colour its parents don't have.
        public const int BetterOneIn = 4;
        public const int SurpriseOneIn = 8;

        // One in so many is shiny; shiny parents help. A street cat's coat is who it is, so none of its kittens is.
        public static int ShinyOneIn(PetCoat mother, PetCoat father) =>
            mother == PetCoat.Shiny && father == PetCoat.Shiny ? 4 : mother == PetCoat.Shiny || father == PetCoat.Shiny ? 8 : 32;

        // Mother or father, brother or sister, or further back: they can't have a baby together.
        public static bool AreFamily(FamilyPet one, FamilyPet other)
        {
            if (one.Id == other.Id || one.Kin.Contains(other.Id) || other.Kin.Contains(one.Id))
                return true;
            // The parents are the first two of the kin.
            return one.Kin.Take(2).Intersect(other.Kin.Take(2)).Any();
        }

        // The gifts a baby of these two can have, for each the least and the most.
        public static (int Least, int Most) GiftRange(BirthGifts mother, BirthGifts father, PetStat stat) =>
            (Math.Min(mother.Of(stat), father.Of(stat)), Math.Min(BirthGifts.Best, Math.Max(mother.Of(stat), father.Of(stat)) + 1));

        public static Newborn Draw(ulong seed, int born, PetCatalog catalog, FamilyPet mother, FamilyPet father)
        {
            int Roll(int salt, int count) => (int)(Mix(seed, born, salt) % (ulong)count);

            var breed = catalog.Get(Roll(1, 2) == 0 ? mother.Look.Breed : father.Look.Breed);
            PetCoat coat;
            if (breed.Breed == PetBreed.StreetCat)
            {
                coat = (mother.Look.Breed == PetBreed.StreetCat && (father.Look.Breed != PetBreed.StreetCat || Roll(3, 2) == 0) ? mother : father).Look.Coat;
            }
            else if (Roll(2, ShinyOneIn(mother.Look.Coat, father.Look.Coat)) == 0)
            {
                coat = PetCoat.Shiny;
            }
            else
            {
                // A dyed coat isn't born with: that parent hands on nothing.
                var theirs = new[] { mother.Look.Coat, father.Look.Coat }.Where(c => !Drops.IsDyed(c) && breed.OffersCoat(c)).ToList();
                coat = theirs.Count == 0 || Roll(4, SurpriseOneIn) == 0 ? breed.Coats[Roll(5, breed.Coats.Count)] : theirs[Roll(3, theirs.Count)];
            }

            int Gift(PetStat stat, int salt) => Math.Min(BirthGifts.Best,
                (Roll(salt, 2) == 0 ? mother : father).Gifts.Of(stat) + (Roll(salt + 1, BetterOneIn) == 0 ? 1 : 0));
            return new Newborn(breed.Breed, coat, Roll(6, 2) == 0 ? PetSex.Girl : PetSex.Boy, Roll(7, 2) == 0 ? mother.Trait : father.Trait,
                new BirthGifts(Gift(PetStat.Smarts, 8), Gift(PetStat.Energy, 10), Gift(PetStat.Charm, 12)));
        }

        private static ulong Mix(ulong seed, int born, int salt)
        {
            unchecked
            {
                // splitmix64, as the birth gifts are drawn
                var z = (seed ^ 0x46414D494C593031UL) + (ulong)((long)born * 32 + salt + 1) * 0x9E3779B97F4A7C15UL;
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                z ^= z >> 31;
                return z >> 1;
            }
        }
    }

    // A pet as its family sees it. Id: when it came home (UTC ticks), which stays the same and is never another pet's. Kin: its
    // parents, then theirs.
    public sealed class FamilyPet
    {
        public FamilyPet(long id, string name, PetAppearance look, PetSex sex, Trait trait, BirthGifts gifts, IReadOnlyList<long> kin)
        {
            Id = id;
            Name = name;
            Look = look;
            Sex = sex;
            Trait = trait;
            Gifts = gifts;
            Kin = kin ?? Array.Empty<long>();
        }

        public long Id { get; }
        public string Name { get; }
        public PetAppearance Look { get; }
        public PetSex Sex { get; }
        public Trait Trait { get; }
        public BirthGifts Gifts { get; }
        public IReadOnlyList<long> Kin { get; }
    }

    public sealed class Newborn
    {
        public Newborn(PetBreed breed, PetCoat coat, PetSex sex, Trait trait, BirthGifts gifts)
        {
            Breed = breed;
            Coat = coat;
            Sex = sex;
            Trait = trait;
            Gifts = gifts;
        }

        public PetBreed Breed { get; }
        public PetCoat Coat { get; }
        public PetSex Sex { get; }
        public Trait Trait { get; }
        public BirthGifts Gifts { get; }
        public bool IsShiny => Coat == PetCoat.Shiny;
    }

    // Whose baby a pet is.
    public sealed class Parents
    {
        public const int MostKin = 30;

        public Parents(string mother, string father, IReadOnlyList<long> kin)
        {
            Mother = mother ?? string.Empty;
            Father = father ?? string.Empty;
            Kin = (kin ?? Array.Empty<long>()).Distinct().Take(MostKin).ToArray();
        }

        // Their names when it was born.
        public string Mother { get; }
        public string Father { get; }
        // Mother, father, then their own kin (FamilyPet.Id).
        public IReadOnlyList<long> Kin { get; }

        public static Parents Of(FamilyPet mother, FamilyPet father) => new Parents(mother.Name, father.Name,
            new[] { mother.Id, father.Id }.Concat(mother.Kin.Take(2)).Concat(father.Kin.Take(2)).Concat(mother.Kin.Skip(2)).Concat(father.Kin.Skip(2)).ToList());
    }

    // A baby on its way.
    public sealed class Nest
    {
        public Nest(Newborn baby, Parents parents, long readyAt)
        {
            Baby = baby ?? throw new ArgumentNullException(nameof(baby));
            Parents = parents ?? throw new ArgumentNullException(nameof(parents));
            ReadyAt = readyAt;
        }

        public Newborn Baby { get; }
        public Parents Parents { get; }
        // UTC ticks. Whoever made it can't have made it later than now, so a clock set back never makes the wait longer.
        public long ReadyAt { get; }
        public long ComesAt(long now) => Math.Min(ReadyAt, now + Families.Nesting.Ticks);
        public bool IsHere(long now) => now >= ReadyAt;
    }

    // The household's families: the nest, whose baby each pet is and which pets have a break, by slot. Immutable.
    public sealed class FamilyRecord
    {
        public static FamilyRecord Empty { get; } = new FamilyRecord(0, null, null, null);

        private readonly Dictionary<int, Parents> children;
        private readonly Dictionary<int, long> breaks;

        public FamilyRecord(int born, Nest nest, IReadOnlyDictionary<int, Parents> children, IReadOnlyDictionary<int, long> breaks)
        {
            Born = Math.Max(0, born);
            Nest = nest;
            this.children = (children ?? new Dictionary<int, Parents>()).ToDictionary(pair => pair.Key, pair => pair.Value);
            this.breaks = (breaks ?? new Dictionary<int, long>()).ToDictionary(pair => pair.Key, pair => pair.Value);
        }

        // Nests made so far.
        public int Born { get; }
        public Nest Nest { get; }
        public IReadOnlyDictionary<int, Parents> Children => children;
        // Until when (UTC ticks) a pet has a break.
        public IReadOnlyDictionary<int, long> Breaks => breaks;
        public bool IsEmpty => Born == 0 && Nest == null && children.Count == 0 && breaks.Count == 0;

        public Parents ParentsOf(int slot) => children.TryGetValue(slot, out var its) ? its : null;

        // When a pet's break ends, or null.
        public long? BreakEnds(int slot, long now) =>
            breaks.TryGetValue(slot, out var until) && until > now ? Math.Min(until, now + Families.Break.Ticks) : (long?)null;

        public FamilyRecord Start(Nest nest, int mother, int father, long now) => new FamilyRecord(Born + 1, nest, children,
            new Dictionary<int, long>(breaks) { [mother] = now + Families.Break.Ticks, [father] = now + Families.Break.Ticks });

        // The baby has moved in.
        public FamilyRecord Welcome(int slot) => Nest == null ? this
            : new FamilyRecord(Born, null, new Dictionary<int, Parents>(children) { [slot] = Nest.Parents }, breaks);

        // The pet that lived there has gone. A baby on its way still comes.
        public FamilyRecord Without(int slot) => !children.ContainsKey(slot) && !breaks.ContainsKey(slot) ? this
            : new FamilyRecord(Born, Nest, children.Where(pair => pair.Key != slot).ToDictionary(pair => pair.Key, pair => pair.Value),
                breaks.Where(pair => pair.Key != slot).ToDictionary(pair => pair.Key, pair => pair.Value));

        // As if so much time had gone by, for a playtest that skips a day.
        public FamilyRecord Earlier(TimeSpan time) => new FamilyRecord(Born,
            Nest == null ? null : new Nest(Nest.Baby, Nest.Parents, Nest.ReadyAt - time.Ticks), children,
            breaks.ToDictionary(pair => pair.Key, pair => pair.Value - time.Ticks));
    }
}
