using System;
using System.Collections.Generic;
using System.Linq;
using BAIby.Simulation;
using BAIby.Simulation.Pets;

namespace BAIby.Application
{
    // Pet trips (docs/pet-trips.md), the household's side: one pet out at a time, with a gift from the shelf in its bag. The
    // trip is saved with the home (the manifest) and moves on with the household's clock: SettleTrip lets the pet set off when
    // its time comes and brings it home, and a step whose write failed is simply taken again. While a pet is out its record is
    // left alone: nobody cares for it and no time passes for it, until the whole trip is counted at once.
    public sealed partial class HouseholdSession
    {
        private TripBook trips = TripBook.Empty;
        private bool tripReminder;
        private PetCareOutcome homecoming;

        // How long a trip's hour lasts: an hour, unless a playtest speeds trips up.
        public TimeSpan TripHour { get; set; } = TimeSpan.FromHours(1);

        // In such a playtest every trip is open from the start, and somebody visits every day, at any time.
        private bool QuickTrips => TripHour < TimeSpan.FromHours(1);

        // How many areas of the dream home count for trips.
        public int TripRooms => QuickTrips ? DreamHome.Count : homeBuilt;

        // Trips come with the garden.
        public bool TripsOpen => PetTrips.IsOpen(TripRooms);

        // The postcards, friends, places and passports so far.
        public TripBook Trips => trips;

        // The trip that is packed, under way, or home with its bag still closed; null when there is none.
        public TripRecord Trip => trips.Current;

        public bool IsOut(int slot) => trips.Current is TripRecord trip && trip.Slot == slot && trip.Left && !trip.IsHome;

        // Out, or due out: a step that could not be saved yet is taken before anything else happens to the pet.
        private bool IsAway(int slot) => trips.Current is TripRecord trip && trip.Slot == slot && !trip.IsHome &&
            (trip.Left || now().UtcTicks >= trip.Leaves);

        // Why a pet can't be packed for a trip now (None: it can).
        public TripWait CanTravel(int slot)
        {
            if (!TripsOpen)
                return TripWait.NotOpenYet;
            if (trips.Current != null)
                return TripWait.SomeoneIsOut;
            var state = PreviewPetState(slot) ?? throw new ArgumentException($"Slot {slot} has no pet.", nameof(slot));
            return IsResting(slot) ? TripWait.Resting : PetTrips.ReadyToGo(state);
        }

        // When a trip packed now would leave and be home again.
        public (DateTimeOffset Leaves, DateTimeOffset Home) TripTimes(TripSnack snack) => PetTrips.Times(snack, now(), TripHour);

        // A moment of a trip on the household's clock.
        public DateTimeOffset TripClock(long ticks) => new DateTimeOffset(ticks, TimeSpan.Zero).ToOffset(now().Offset);

        // The little gifts on the home's shelves: one of each kind, with how many there are.
        public IReadOnlyList<(PetGift Gift, int Count)> GiftsToPack =>
            gifts.GroupBy(gift => gift.Gift).Select(kind => (kind.Key, kind.Count())).ToList();

        // Whether the household ever had this gift, on a shelf now or given away since.
        public bool HasHadGift(PetGift gift) => trips.HasSeen(gift) || gifts.Exists(kept => kept.Gift == gift);

        // Packs a pet's bag. It sets off at once, or tomorrow morning when it would not be home by seven (TripTimes). The
        // snack and the toy stay the household's; a gift leaves its shelf, and comes home again when nobody wants it.
        public TripRecord PackTrip(int slot, TripSnack snack, TripToy toy, PetGift gift = PetGift.None)
        {
            AwakePet(slot);
            var wait = CanTravel(slot);
            if (wait != TripWait.None)
                throw new InvalidOperationException($"This pet can't set off now ({wait}).");
            if (!PetTrips.Has(snack, TripRooms) || !PetTrips.Has(toy, TripRooms))
                throw new InvalidOperationException("The household doesn't have this to pack yet.");
            // Its own gifts first, the oldest of that kind.
            var shelf = gifts.FindIndex(kept => kept.Gift == gift && kept.Slot == slot);
            if (shelf < 0)
                shelf = gifts.FindIndex(kept => kept.Gift == gift);
            if (gift != PetGift.None && shelf < 0)
                throw new InvalidOperationException("This gift isn't on a shelf.");

            var at = now();
            var (leaves, home) = PetTrips.Times(snack, at, TripHour);
            var trip = new TripRecord(slot, snack, toy, gift, at.UtcTicks, leaves.UtcTicks, home.UtcTicks);
            SaveTrips(() =>
            {
                trips = trips.WithSeen(gift).WithCurrent(trip);
                if (shelf >= 0)
                    gifts.RemoveAt(shelf);
            });
            SettleTrip();
            return trips.Current;
        }

        // A bag packed for tomorrow can be unpacked again. False once the pet has set off.
        public bool UnpackTrip()
        {
            if (trips.Current == null || IsAway(trips.Current.Slot) || trips.Current.IsHome)
                return false;
            SaveTrips(CallOff);
            return true;
        }

        // The answer to the pet's question, which stays open until it is home.
        public bool AnswerTrip(TripCard fun)
        {
            SettleTrip();
            var trip = trips.Current;
            if (trip == null || !trip.IsAsking(now()))
                return false;
            SaveTrips(() => trips = trips.WithCurrent(trip.WithPicked(fun)));
            return true;
        }

        // Moves the trip on to now: the pet sets off when its time comes, or stays home when it isn't well enough by then
        // (the trip is then gone), and comes home. Cheap when nothing is due, so the screens may ask every second.
        public void SettleTrip()
        {
            var trip = trips.Current;
            if (trip == null || trip.IsHome)
                return;

            var at = now().UtcTicks;
            if (at < trip.PackedAt)
            {
                // The clock was turned back: the trip still takes as long as it takes.
                trip = trip.Shifted(at - trip.PackedAt);
                SaveTrips(() => trips = trips.WithCurrent(trip));
            }

            if (!trip.Left && at >= trip.Leaves)
            {
                SetOff(trip);
                trip = trips.Current;
            }

            if (trip != null && trip.Left && at >= trip.Home)
                BringHome(trip);
        }

        private void SetOff(TripRecord trip)
        {
            var companion = Find(trip.Slot);
            var goes = companion?.PetState != null && !IsResting(trip.Slot);
            if (goes)
            {
                var grown = companion.PetSession.AdvanceTo(TripClock(trip.Leaves));
                AddPetCelebrations(trip.Slot, companion.PetSession.Reached, grown);
                goes = PetTrips.ReadyToGo(companion.PetState) == TripWait.None;
            }

            if (goes)
                SaveTrips(() => trips = trips.WithCurrent(trip.SetOff()));
            else
                SaveTrips(CallOff);
        }

        private void BringHome(TripRecord trip)
        {
            var companion = Find(trip.Slot);
            // A pet that began to rest while it was out (its home has fewer rooms now) stays as it is: only its bag comes home.
            if (companion?.PetState == null || IsResting(trip.Slot))
            {
                SaveTrips(() => trips = trips.WithCurrent(trip.CameHome()));
                return;
            }

            // The outing was the day's time together, on the day it ended.
            var species = companion.PetState.Species;
            var before = RecordFor(species);
            var home = TripClock(trip.Home);
            var grown = companion.PetSession.ComeHome(home);
            AddPetCelebrations(trip.Slot, companion.PetSession.Reached, grown);
            var rule = PetCareDays.RuleFor(species);
            var day = before.CareDays.Record(PetCareKind.Together, PetCareDays.DayNumber(home), rule.Meals, rule.Bedtime);
            var had = speciesRecords.TryGetValue(species, out var stored);
            speciesRecords[species] = before.WithCareDays(day.Days);
            try
            {
                SaveTrips(() => trips = trips.WithCurrent(trip.CameHome()));
            }
            catch
            {
                if (had)
                    speciesRecords[species] = stored;
                else
                    speciesRecords.Remove(species);
                throw;
            }

            homecoming = new PetCareOutcome(PetCue.Content, grown, day.Completed, NewlyUnlocked(species, before));
        }

        // What the last trip home did for the species, once: whether it made a full care day, and a breed earned by it.
        public PetCareOutcome TakeHomecoming()
        {
            var taken = homecoming;
            homecoming = default;
            return taken;
        }

        // Before a pet rests or says goodbye: a bag packed for tomorrow is unpacked, but one that is out, or home with a bag
        // to open, comes first.
        private void StayingIn(int slot)
        {
            if (trips.Current?.Slot != slot)
                return;
            SettleTrip();
            if (trips.Current != null && !UnpackTrip())
                throw new InvalidOperationException(trips.Current.IsHome ? "This pet's bag has to be opened first." : "This pet is out on a trip.");
        }

        // The bag is unpacked, and its gift is back on the shelf.
        private void CallOff()
        {
            var trip = trips.Current;
            trips = trips.WithCurrent(null);
            if (trip.Gift != PetGift.None && Find(trip.Slot) != null)
                AddGift(trip.Slot, trip.Gift, trip.PackedAt);
        }

        // What the closed bag of a trip holds, so that its pictures can be painted ahead; null when no bag waits.
        public TripBag PeekIntoBag()
        {
            var trip = trips.Current;
            var pet = trip == null ? null : Find(trip.Slot)?.PetState;
            return pet == null || !trip.IsHome ? null : trips.Open(pet.Name, pet.Stage, pet.Appearance).Bag;
        }

        // Opens the bag of the pet that came home: its finds go on its shelf and its stars to the carer (outside the daily
        // cap), and the outing counts toward today's goals as the walk or the game it was. Null when there is no bag to open.
        public TripBag OpenBag()
        {
            SettleTrip();
            var trip = trips.Current;
            var pet = trip == null ? null : Find(trip.Slot)?.PetState;
            if (pet == null || !trip.IsHome)
                return null;

            var (bag, book) = trips.Open(pet.Name, pet.Stage, pet.Appearance);
            var progressBefore = progress;
            var newsBefore = pendingNews;
            var journeyBefore = journey;
            var streakBefore = StreakBonusWaiting;
            try
            {
                SaveTrips(() =>
                {
                    trips = book;
                    foreach (var find in bag.Finds)
                        AddGift(trip.Slot, find, trip.Home);
                    if (bag.CameBack != PetGift.None)
                        AddGift(trip.Slot, bag.CameBack, trip.Home);
                    AwardStars(bag.Stars);
                    NoteProgress(ProgressRules.DeedsFor(PetCareProfile.For(pet.Species).TagsFor(PetWants.Favourites(pet.Species)[0]),
                        CareReason.TripHome), 0, false);
                });
            }
            catch
            {
                progress = progressBefore;
                pendingNews = newsBefore;
                journey = journeyBefore;
                StreakBonusWaiting = streakBefore;
                throw;
            }

            return bag;
        }

        // The best friend who drops by today, until it has been greeted; null when nobody does (PetTrips.VisitorOn).
        public TripStop VisitingFriend
        {
            get
            {
                var at = now();
                var day = PetCareDays.DayNumber(at);
                if (trips.LastVisitDay == day || !QuickTrips && (at.Hour < PetTrips.VisitFrom || at.Hour >= PetTrips.VisitUntil))
                    return null;
                return PetTrips.VisitorOn(trips, day, QuickTrips) is TripPlace place ? PetTrips.Stop(place) : null;
            }
        }

        // Says hello to the friend: the little gift it brought goes on the shelf of the pet it visits. None when nobody is here.
        public PetGift GreetFriend(int slot)
        {
            var friend = VisitingFriend;
            if (friend == null || Find(slot)?.PetState == null || IsAway(slot))
                return PetGift.None;

            var at = now();
            var day = PetCareDays.DayNumber(at);
            var gift = PetTrips.GiftFrom(friend.Place, day);
            SaveTrips(() =>
            {
                trips = trips.WithVisit(day);
                AddGift(slot, gift, at.UtcTicks);
            });
            return gift;
        }

        // One more gift on the shelf. A full shelf lets its oldest go, but the album remembers it (HasHadGift).
        private void AddGift(int slot, PetGift gift, long at)
        {
            gifts.Add(new GiftRecord(slot, gift, at));
            while (gifts.Count > PetWants.MaxGifts)
            {
                trips = trips.WithSeen(gifts[0].Gift);
                gifts.RemoveAt(0);
            }
        }

        // Stars outside the daily cap, waiting to be shown with the next news.
        private void AwardStars(int stars)
        {
            var (next, news) = ProgressRules.Award(progress, PetCareDays.DayNumber(now()), stars);
            pendingNews = new ProgressNews(news.StarsGained + (pendingNews?.StarsGained ?? 0),
                pendingNews?.GoalsCompleted ?? Array.Empty<GoalKind>(), pendingNews?.AllGoalsDone ?? false,
                pendingNews?.LevelBefore ?? progress.Level, next.Level);
            progress = next;
        }

        // Saves a change to the trips and the gift shelf, or puts both back when it can't be saved.
        private void SaveTrips(Action change)
        {
            var before = trips;
            var shelf = new List<GiftRecord>(gifts);
            try
            {
                change();
                WriteManifest();
            }
            catch
            {
                trips = before;
                gifts.Clear();
                gifts.AddRange(shelf);
                throw;
            }
        }

        // Whether a grown-up asked for a note when a pet is home again (Grown-ups, behind the parental gate): off by default.
        public bool TripReminder => tripReminder;

        public void SetTripReminder(bool on)
        {
            if (on == tripReminder)
                return;
            tripReminder = on;
            try
            {
                WriteManifest();
            }
            catch
            {
                tripReminder = !on;
                throw;
            }
        }

        // The travelling pet as it will be when it is home, for the reminders planned meanwhile; null when it stays in.
        private PetState HomeAgain()
        {
            var trip = trips.Current;
            var state = trip == null || trip.IsHome || IsResting(trip.Slot) ? null : Find(trip.Slot)?.PetState;
            if (state == null)
                return null;
            if (!trip.Left)
                state = pets.Step(state, TripClock(trip.Leaves), Helpers).State;
            return trip.Left || PetTrips.ReadyToGo(state) == TripWait.None ? pets.Trip(state, TripClock(trip.Home)).State : null;
        }
    }
}
