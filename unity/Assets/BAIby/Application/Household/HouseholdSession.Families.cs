using System;
using System.Collections.Generic;
using System.Linq;
using BAIby.Simulation;
using BAIby.Simulation.Pets;

namespace BAIby.Application
{
    // Why a pet can't have a baby now (None: it can).
    public enum FamilyWait { None, NoCrown, TooYoung, Break, Out, Poorly }

    // Why two pets can't have one together (None: they can).
    public enum PairWait { None, OtherKind, SameSex, Family, NotReady }

    // Why the nest can't be made (None: it can).
    public enum NestWait { None, Pair, Taken, NoRoom, NeedsCoins }

    // A cat or dog on the family page.
    public sealed class FamilyCard
    {
        public FamilyCard(int slot, FamilyPet pet, FamilyWait wait, DateTimeOffset? breakEnds, int daysToCrown)
        {
            Slot = slot;
            Pet = pet;
            Wait = wait;
            BreakEnds = breakEnds;
            DaysToCrown = daysToCrown;
        }

        public int Slot { get; }
        public FamilyPet Pet { get; }
        public FamilyWait Wait { get; }
        public DateTimeOffset? BreakEnds { get; }
        // On everyday food; 0 once it has its crown.
        public int DaysToCrown { get; }
    }

    // Babies of the pets that live here (docs/families.md), the household's side.
    public sealed partial class HouseholdSession
    {
        private FamilyRecord families = FamilyRecord.Empty;
        private bool babyReminder;

        // The baby on its way, or null.
        public Nest Nest => families.Nest;

        public DateTimeOffset? BabyComesAt
        {
            get
            {
                var at = now();
                return Nest == null ? (DateTimeOffset?)null : new DateTimeOffset(Nest.ComesAt(at.UtcTicks), TimeSpan.Zero).ToOffset(at.Offset);
            }
        }

        public bool BabyIsHere => Nest != null && Nest.IsHere(now().UtcTicks);

        // It is here, and a room is free for it.
        public bool CanWelcomeBaby => BabyIsHere && companions.Count < Capacity && FindFreeSlot(FirstPetSlot) != 0;

        // Whether a grown-up asked for a note when a kitten or a puppy is here (Grown-ups, behind the parental gate): off by default.
        public bool BabyReminder => babyReminder;

        public void SetBabyReminder(bool on)
        {
            if (on == babyReminder)
                return;
            babyReminder = on;
            try
            {
                WriteManifest();
            }
            catch
            {
                babyReminder = !on;
                throw;
            }
        }

        private Reminder BabyNote() => Nest == null ? null
            : Reminder.BabyIsHere(ReminderPlanner.BabyNoteAt(BabyComesAt.Value), PetIds.SpeciesOf(Nest.Baby.Breed) == Species.Dog ? "puppy" : "kitten");

        // Whose baby a pet is; null for one that was adopted.
        public Parents ParentsOf(int slot) => families.ParentsOf(slot);

        // The cats and dogs that live here, those that can have a baby first. Never one that rests.
        public IReadOnlyList<FamilyCard> FamilyPets => companions
            .Where(c => c.PetState != null && PetProfile.HasTricks(c.PetState.Species) && !IsResting(c.Slot)).Select(c => FamilyOf(c.Slot))
            .OrderBy(card => card.Wait == FamilyWait.None ? 0 : card.Wait == FamilyWait.NoCrown ? 2 : 1).ToList();

        public FamilyCard FamilyOf(int slot)
        {
            var companion = Find(slot);
            var state = companion?.PetState;
            var profile = ProfileOf(slot);
            if (profile == null)
                return null;
            var at = now();
            var breakEnds = families.BreakEnds(slot, at.UtcTicks);
            var crown = crowns.Of(slot);
            var wait = !crown.HasCrown ? FamilyWait.NoCrown
                : state.Stage != PetStage.Grown ? FamilyWait.TooYoung
                : breakEnds.HasValue ? FamilyWait.Break
                : IsAway(slot) ? FamilyWait.Out
                : PreviewPetState(slot).Care?.Condition == CareCondition.Sick ? FamilyWait.Poorly : FamilyWait.None;
            return new FamilyCard(slot, new FamilyPet(companion.AdoptedAt.UtcTicks, companion.Name, state.Appearance, profile.Sex, profile.Trait,
                    GiftsOf(slot), families.ParentsOf(slot)?.Kin), wait,
                breakEnds.HasValue ? new DateTimeOffset(breakEnds.Value, TimeSpan.Zero).ToOffset(at.Offset) : (DateTimeOffset?)null,
                crown.DaysLeft(PetFood.Everyday));
        }

        public static PairWait CanPair(FamilyCard one, FamilyCard other) =>
            one.Pet.Look.Species != other.Pet.Look.Species ? PairWait.OtherKind
            : one.Pet.Sex == other.Pet.Sex ? PairWait.SameSex
            : Families.AreFamily(one.Pet, other.Pet) ? PairWait.Family
            : one.Wait != FamilyWait.None || other.Wait != FamilyWait.None ? PairWait.NotReady : PairWait.None;

        public NestWait CanMakeNest(int one, int other)
        {
            if (Nest != null)
                return NestWait.Taken;
            var (a, b) = (IsResting(one) ? null : FamilyOf(one), IsResting(other) ? null : FamilyOf(other));
            if (a == null || b == null || CanPair(a, b) != PairWait.None)
                return NestWait.Pair;
            if (!CanAdoptPet)
                return NestWait.NoRoom;
            return CrownCoins < Families.Price ? NestWait.NeedsCoins : NestWait.None;
        }

        // Two pets make a nest: it costs crown coins, holds a room, and both have a break after. Who comes is saved with it.
        public bool MakeNest(int one, int other)
        {
            if (CanMakeNest(one, other) != NestWait.None)
                return false;
            var (a, b) = (FamilyOf(one), FamilyOf(other));
            var (mother, father) = a.Pet.Sex == PetSex.Girl ? (a, b) : (b, a);
            var at = now().UtcTicks;
            var (familiesBefore, crownsBefore) = (families, crowns);
            var baby = Families.Draw(Gate.Seed, families.Born, pets.Catalog, mother.Pet, father.Pet);
            families = families.Start(new Nest(baby, Parents.Of(mother.Pet, father.Pet), at + Families.Nesting.Ticks), mother.Slot, father.Slot, at);
            crowns = crowns.Paid(Families.Price);
            try
            {
                WriteManifest();
            }
            catch
            {
                (families, crowns) = (familiesBefore, crownsBefore);
                throw;
            }

            return true;
        }

        // The baby gets its name and moves in, with what it was born with.
        public HouseholdCompanion WelcomeBaby(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Enter a name for the pet.", nameof(name));
            if (!BabyIsHere)
                throw new InvalidOperationException("There is no baby to welcome yet.");
            if (!CanWelcomeBaby)
                throw new InvalidOperationException("The household is full.");
            var baby = Nest.Baby;
            var slot = FindFreeSlot(FirstPetSlot);
            var session = Wired(new PetSession(pets, store.Slot(slot), now));
            session.Adopt(name, new PetAppearance(baby.Breed, baby.Coat).Settled(pets.Catalog));
            return Welcome(new HouseholdCompanion(slot, session.State.TimeCheckpoint, CompanionKind.Pet, null, session), baby.Gifts, () =>
            {
                families = families.Welcome(slot);
                profiles[slot] = PetProfile.Born(PetProfile.SeedFor(session.State.TimeCheckpoint, slot)).As(baby.Sex, baby.Trait);
                // A shiny one gives every pet of its breed the coat, as one at the gate does.
                if (baby.IsShiny)
                    gate = Gate.WithShiny(baby.Breed);
            });
        }

        // Playtests: every pet has its crown, none has a break, there are coins for two nests, and the cats and dogs are grown.
        public void PreviewFamilies(bool grown = true)
        {
            if (grown)
                foreach (var companion in companions.Where(c => c.IsReadable && c.PetState != null && PetProfile.HasTricks(c.PetState.Species)))
                    companion.PetSession.PreviewGrown();
            var next = crowns.Given(Math.Max(0, 2 * Families.Price - crowns.Coins));
            foreach (var companion in companions.Where(c => c.PetState != null && !next.Of(c.Slot).HasCrown))
                next = next.With(companion.Slot, new PetCrown(PetCrown.Needed, 0, 0, now().UtcTicks, true));
            var before = families;
            families = new FamilyRecord(families.Born, families.Nest, families.Children, null);
            try
            {
                WriteCrowns(next);
            }
            catch
            {
                families = before;
                throw;
            }
        }
    }
}
