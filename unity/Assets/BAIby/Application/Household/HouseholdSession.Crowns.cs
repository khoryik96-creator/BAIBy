using System;
using System.Collections.Generic;
using System.Linq;
using BAIby.Simulation;
using BAIby.Simulation.Pets;

namespace BAIby.Application
{
    // A pet's crown as its sheet shows it.
    public sealed class CrownCard
    {
        public CrownCard(PetCrown crown, bool hasChoice, bool fedToday, PetFood todaysBest, int waiting, DateTimeOffset? nextCoinAt)
        {
            Crown = crown;
            HasChoice = hasChoice;
            FedToday = fedToday;
            TodaysBest = todaysBest;
            Waiting = waiting;
            NextCoinAt = nextCoinAt;
        }

        public PetCrown Crown { get; }
        public bool HasCrown => Crown.HasCrown;
        // Whether it has a choice of food (PetFoods).
        public bool HasChoice { get; }
        // Whether today counts already, and at which food.
        public bool FedToday { get; }
        public PetFood TodaysBest { get; }
        // Its coins that wait, and when the next one comes (null without a crown).
        public int Waiting { get; }
        public DateTimeOffset? NextCoinAt { get; }
    }

    public enum FeedResult { Fed, NoChoice, NeedsBag }

    // Better food, crowns and crown coins (docs/crowns.md), the household's side. A pet that ate on enough days gets its crown,
    // sooner on better food, and then gives a coin every three days. The auto feeder's meals count like the player's own.
    public sealed partial class HouseholdSession
    {
        private CrownRecord crowns = CrownRecord.Empty;
        private Pantry pantry = Pantry.Empty;

        // Crown coins to spend.
        public int CrownCoins => crowns.Coins;

        // Those the crowned pets are holding for the household.
        public int CrownCoinsWaiting => crowns.Waiting(now().UtcTicks);

        // A pet's crown or its way there; null for a baby or an empty slot.
        public CrownCard CrownOf(int slot)
        {
            var state = Find(slot)?.PetState;
            if (state == null)
                return null;
            var its = crowns.Of(slot);
            var at = now();
            var next = its.NextAt(at.UtcTicks);
            return new CrownCard(its, PetFoods.HasChoice(state.Species), its.Day == PetCareDays.DayNumber(at),
                its.DayPoints >= PetFoods.CrownPoints(PetFood.Royal) ? PetFood.Royal
                    : its.DayPoints >= PetFoods.CrownPoints(PetFood.Special) ? PetFood.Special : PetFood.Everyday,
                its.Waiting(at.UtcTicks), next.HasValue ? new DateTimeOffset(next.Value, TimeSpan.Zero).ToOffset(at.Offset) : (DateTimeOffset?)null);
        }

        public bool HasCrown(int slot) => crowns.Of(slot).HasCrown;

        // The pets whose crown the household has not been told about.
        public IReadOnlyList<int> NewCrowns => companions.Where(c => c.PetState != null && crowns.Of(c.Slot).HasCrown && !crowns.Of(c.Slot).Seen)
            .Select(c => c.Slot).ToList();

        // The household has been told.
        public void SeeCrown(int slot)
        {
            var its = crowns.Of(slot);
            if (its.HasCrown && !its.Seen)
                WriteCrowns(crowns.With(slot, its.AsSeen()));
        }

        // Every coin that waits, by the pet that gave it (none: none waits).
        public IReadOnlyList<(int Slot, int Coins)> CollectCrownCoins()
        {
            var at = now().UtcTicks;
            var found = companions.Select(c => (c.Slot, crowns.Of(c.Slot).Waiting(at))).Where(c => c.Item2 > 0).ToList();
            if (found.Count > 0)
                WriteCrowns(crowns.Collect(at));
            return found;
        }

        // Playtests: every pet is one meal from its crown, and every crowned one has a coin more.
        public void PreviewCrowns()
        {
            var next = crowns;
            foreach (var companion in companions.Where(c => c.PetState != null))
            {
                var its = next.Of(companion.Slot);
                next = next.With(companion.Slot, its.HasCrown ? its.Later(3)
                    : new PetCrown(PetCrown.Needed - PetFoods.CrownPoints(PetFood.Everyday), 0, 0, null));
            }

            WriteCrowns(next);
        }

        // Playtests: on each day that is skipped the pet had what is in its bowl, and today it has eaten too, so "Day 60" brings the
        // crown. A pet whose days were skipped before that counted catches up: it has been fed on every day of its life.
        private void SkipCrownDays(int slot, int days)
        {
            var at = now();
            for (var i = 0; i <= days; i++)
            {
                if (i > 0)
                    crowns = crowns.Later(1);
                Ate(slot, PetCareDays.DayNumber(at));
            }

            var lived = Find(slot)?.PetState?.Age.TotalDays ?? 0;
            crowns = crowns.With(slot, crowns.Of(slot).AtLeast((int)Math.Floor(lived) + 1, at.UtcTicks));
        }

        // It ate from its bowl on a local day, without the player's hand. A better bowl is taken from its bag once that day.
        private bool Ate(int slot, int day)
        {
            var its = crowns.Of(slot);
            if (its.HasCrown || day <= its.Day)
                return false;
            var food = BowlOf(slot);
            pantry = pantry.Served(food);
            crowns = crowns.With(slot, its.Fed(food, day, now().UtcTicks));
            return true;
        }

        // The auto feeder gives what is in the pet's bowl, which keeps it full for as long as that food does, and a day it fed the
        // pet counts. True when something changed.
        private bool NoteFeeder(HouseholdCompanion companion)
        {
            var served = companion.PetState?.Care?.Helpers.LastServe ?? 0;
            var food = BowlOf(companion.Slot);
            if (served <= 0 || !Ate(companion.Slot, PetCareDays.DayNumber(new DateTimeOffset(served, TimeSpan.Zero).ToOffset(now().Offset))))
                return false;
            companion.PetSession.NoteFood(food);
            return true;
        }

        // So full that a meal now would only be a nibble (a better bowl stays in its bag).
        public bool IsTooFull(int slot) => PreviewPetState(slot) is PetState state && pets.IsFull(state);

        // Whether there is a bowl of it in the house.
        public bool HasFood(PetFood food) => !PetFoods.ComesInBags(food) || pantry.Left(food) > 0;

        // Bowls of pellets left.
        public int BowlsOf(PetFood food) => pantry.Left(food);

        // What a pet was switched to, and what its bowl holds now: everyday food while that bag is empty, and for every pet that
        // has no choice.
        public PetFood FoodOf(int slot) => HasChoice(slot) ? pantry.FoodOf(slot) : PetFood.Everyday;
        public PetFood BowlOf(int slot) => HasChoice(slot) ? pantry.InBowl(slot) : PetFood.Everyday;

        private bool HasChoice(int slot) => Find(slot)?.PetState is PetState state && PetFoods.HasChoice(state.Species);

        // Switches a pet's food, for every meal from now on.
        public void SwitchFood(int slot, PetFood food)
        {
            if (!Enum.IsDefined(typeof(PetFood), food))
                throw new ArgumentOutOfRangeException(nameof(food));
            if (!HasChoice(slot) || pantry.FoodOf(slot) == food)
                return;
            var before = pantry;
            pantry = pantry.Switch(slot, food);
            try
            {
                WriteManifest();
            }
            catch
            {
                pantry = before;
                throw;
            }
        }

        // The pellets a bag holds; null for every other product.
        public static PetFood? PelletsIn(string productId) => productId == ProductIds.RoyalPellets ? PetFood.Royal
            : productId == ProductIds.SpecialPellets ? PetFood.Special : (PetFood?)null;

        // A paid bag arrives. True once it is saved, also when this payment's bag arrived before: only then is the store told
        // that it was handed over. False: nothing changed, and the store will bring it again.
        public bool ReceiveBag(string productId, string payment)
        {
            if (!(PelletsIn(productId) is PetFood food) || manifestFromNewerBuild)
                return false;
            var receipt = Pantry.Receipt(payment);
            if (pantry.Has(receipt))
                return true;
            var before = pantry;
            pantry = pantry.WithBag(food, receipt);
            try
            {
                WriteManifest();
                return true;
            }
            catch (Exception)
            {
                pantry = before;
                return false;
            }
        }

        // A meal of the player's choice for a cat or dog. A bowl goes from the bag only when it eats: for a pet that is too full it
        // stays.
        public (FeedResult Result, PetCareOutcome Outcome) FeedPet(int slot, PetFood food)
        {
            if (!Enum.IsDefined(typeof(PetFood), food))
                throw new ArgumentOutOfRangeException(nameof(food));
            if (!PetFoods.HasChoice(AwakePet(slot).PetState.Species))
                return (FeedResult.NoChoice, default);
            if (!HasFood(food))
                return (FeedResult.NeedsBag, default);
            return (FeedResult.Fed, ApplyPetCare(slot, PetVerb.Feed, food));
        }

        // A meal from the player's hand: the day counts, and better food costs a bowl from its bag. One it was too full for is
        // everyday food, so that a pet seen once a day, still full from the day before, gets there too. Saved with the care itself.
        private void NoteMeal(int slot, PetFood food)
        {
            var at = now();
            pantry = pantry.Served(food);
            crowns = crowns.With(slot, crowns.Of(slot).Fed(food, PetCareDays.DayNumber(at), at.UtcTicks));
        }

        private static bool WasTooFull(PetState state, PetVerb verb) => state.Care?.LastReason == CareReason.MealTooFull &&
            (PetCareProfile.For(state.Species).TagsFor(verb) & CareTags.Meal) != 0;

        // A pet from before crowns starts with the days it has been fully cared for: the most faithful ones have theirs at once.
        private void CreditCrowns()
        {
            foreach (var companion in companions)
            {
                if (companion.PetState != null && !crowns.Pets.ContainsKey(companion.Slot))
                    crowns = crowns.With(companion.Slot, PetCrown.For(companion.PetState.Bonding?.TotalCareDays ?? 0, now().UtcTicks));
            }
        }

        private void WriteCrowns(CrownRecord next)
        {
            var before = crowns;
            crowns = next;
            try
            {
                WriteManifest();
            }
            catch
            {
                crowns = before;
                throw;
            }
        }
    }
}
