using System;
using System.Collections.Generic;
using System.Linq;
using BAIby.Simulation.Pets;

namespace BAIby.Application
{
    // What saying hello at the gate gave.
    public sealed class GateMeeting
    {
        public GateMeeting(GateVisitor visitor, bool isNew, int treats, bool unlocked, bool shinyCoat, WishResult wish)
        {
            Visitor = visitor;
            IsNew = isNew;
            Treats = treats;
            Unlocked = unlocked;
            ShinyCoat = shinyCoat;
            Wish = wish;
        }

        public GateVisitor Visitor { get; }
        // The first of its breed in the friends book.
        public bool IsNew { get; }
        // The treats it left.
        public int Treats { get; }
        // Its breed can come and live here from now on.
        public bool Unlocked { get; }
        // Its breed's shiny coat is new to the household.
        public bool ShinyCoat { get; }
        // For a Wish pet, what one more copy of it gave (a coat, sparkles); null for the others.
        public WishResult Wish { get; }
    }

    // The next point of a pet's gifts, for treats of its breed.
    public sealed class TreatCard
    {
        public TreatCard(int have, int cost, PetStat raises, int power)
        {
            Have = have;
            Cost = cost;
            Raises = raises;
            Power = power;
        }

        public int Have { get; }
        // 0 for a perfect pet.
        public int Cost { get; }
        public PetStat Raises { get; }
        // Its Paw Power after.
        public int Power { get; }
        public bool CanGive => Cost > 0 && Have >= Cost;
    }

    // The garden gate (docs/garden-gate.md), the household's side.
    public sealed partial class HouseholdSession
    {
        private GateRecord gate;

        // Until somebody has come it is a fresh one with a new seed; from then on the saved seed and count decide who comes.
        public GateRecord Gate => gate ?? (gate = GateRecord.Start(NewWishSeed()));

        // Visitors come to pets: null while none lives here, and while the gate is full.
        public DateTimeOffset? NextVisitorAt
        {
            get
            {
                if (GateHosts().Count == 0)
                    return null;
                var next = GardenGate.NextAt(Gate, GateSince());
                return next.HasValue ? new DateTimeOffset(next.Value, TimeSpan.Zero).ToOffset(now().Offset) : (DateTimeOffset?)null;
            }
        }

        // Whether there is a gate to look at: a pet lives here, or somebody is still waiting.
        public bool GateOpen => GateHosts().Count > 0 || Gate.Waiting.Count > 0;

        // Lets in whoever has come by now, and saves them before anybody sees their shadow. True when somebody came.
        public bool SettleGate()
        {
            var hosts = GateHosts();
            if (hosts.Count == 0)
                return false;
            var before = Gate;
            var next = GardenGate.Arrive(before, pets.Catalog, hosts.Select(c => c.PetState.Breed).ToList(),
                hosts.Max(c => PawOf(c.Slot).Power), Wish.WelcomeDone, GateSince(), now().UtcTicks);
            if (next == before)
                return false;
            gate = next;
            if (next.Count == before.Count)
                return false;
            WriteGate(before, wish);
            return true;
        }

        // Says hello to somebody waiting. Saved before it is returned.
        public GateMeeting MeetVisitor(int index)
        {
            if (index < 0 || index >= Gate.Waiting.Count)
                return null;
            var before = Gate;
            var wishBefore = wish;
            var visitor = before.Waiting[index];
            var could = CanAdoptBreed(visitor.Breed);
            gate = GardenGate.Meet(before, index, now().UtcTicks);
            WishResult found = null;
            if (Wish.WelcomeDone && PetWish.IsWish(visitor.Breed))
                (wish, found) = PetWish.Found(Wish, pets.Catalog, visitor.Breed);
            WriteGate(before, wishBefore);
            return new GateMeeting(visitor, !before.HasMet(visitor.Breed), GardenGate.TreatsFrom(visitor), !could && CanAdoptBreed(visitor.Breed),
                visitor.IsShiny && !before.HasShiny(visitor.Breed), found);
        }

        // The treats a pet could have; null for a baby or an empty slot.
        public TreatCard TreatOf(int slot)
        {
            var card = PawOf(slot);
            if (card == null)
                return null;
            var have = Gate.FriendOf(Find(slot).PetState.Breed)?.Treats ?? 0;
            return new TreatCard(have, GardenGate.TreatCost(card.Gifts), GardenGate.TreatRaises(card.Gifts),
                card.Gifts.IsPerfect ? card.Power : PowerOf(slot, GardenGate.Treated(card.Gifts), card.Level));
        }

        // Gives a pet its breed's treats for one more point of its smallest gift. False when there are too few, or it is perfect.
        public bool GiveTreat(int slot)
        {
            var pet = Find(slot)?.PetState;
            if (pet == null || IsResting(slot))
                return false;
            var gifts = GiftsOf(slot);
            var paid = GardenGate.Pay(Gate, pet.Breed, gifts);
            if (paid == null)
                return false;
            var before = Gate;
            var heartsBefore = hearts;
            // The hours so far were earned with the gifts it had.
            hearts = FilledHearts().WithGifts(slot, GardenGate.Treated(gifts));
            gate = paid;
            try
            {
                WriteManifest();
            }
            catch
            {
                gate = before;
                hearts = heartsBefore;
                throw;
            }

            return true;
        }

        // The breeds that have come to the gate can live here. A Wish pet needs its copy, which it brings.
        private bool MetAtGate(PetBreed breed) => gate != null && !PetWish.IsWish(breed) && gate.HasMet(breed);

        private void WriteGate(GateRecord before, WishRecord wishBefore)
        {
            try
            {
                WriteManifest();
            }
            catch
            {
                gate = before;
                wish = wishBefore;
                throw;
            }
        }

        private List<HouseholdCompanion> GateHosts() => companions.Where(c => c.PetState != null && !IsResting(c.Slot)).ToList();

        // The gate opened with the first pet that lives here.
        private long GateSince()
        {
            var hosts = GateHosts();
            return hosts.Count == 0 ? now().UtcTicks : hosts.Min(c => c.AdoptedAt.UtcTicks);
        }
    }
}
