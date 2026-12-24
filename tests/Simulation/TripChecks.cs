using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BAIby.Application;
using BAIby.Simulation;
using BAIby.Simulation.Pets;

// Pet trips (PetTrips, PetCare.Trip, HouseholdSession.Trips; docs/pet-trips.md): the nine places and their words, when a
// trip leaves and is home, what an outing does to every kind of pet, what comes home in the bag, and the household's side
// through failed writes, restarts in the middle of a trip and clocks that move.
static class TripChecks
{
    // A Monday morning.
    private static readonly DateTimeOffset Morning = new DateTimeOffset(2026, 3, 2, 9, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan Hour = TimeSpan.FromHours(1);
    private static readonly PetSimulation Pets = new PetSimulation();
    private static readonly BabySimulation Babies =
        new BabySimulation(TimeSpan.FromDays(3), TimeSpan.FromHours(4), TimeSpan.FromDays(7), TimeSpan.FromDays(12));

    private static readonly Dictionary<Species, PetBreed> Breeds = new Dictionary<Species, PetBreed>
    {
        [Species.Cat] = PetBreed.DomesticShorthair, [Species.Dog] = PetBreed.MixedBreed, [Species.Rabbit] = PetBreed.Dutch,
        [Species.Hamster] = PetBreed.SyrianGolden, [Species.Fish] = PetBreed.Goldfish,
    };

    public static void Run()
    {
        Places();
        Times();
        Luck();
        Records();
        Bags();
        Visits();
        Outings();
        Packing();
        ThereAndBack();
        FriendsAndPresents();
        StaysHome();
        OverNight();
        FailedWrites();
        MovingClocks();
        GoodbyesAndRests();
        Playtests();
        Saved();
        Reminders();
        Console.WriteLine("Trip checks passed.");
    }

    private static void Places()
    {
        Ensure(PetTrips.Stops.Count == 9 && PetTrips.CardCount == 45, "nine places, forty-five postcards");
        foreach (var snack in PetTrips.Snacks)
        foreach (var toy in PetTrips.Toys)
            Ensure(PetTrips.Stops.Count(stop => stop.Snack == snack && stop.Toy == toy) == 1, $"{snack} and {toy} lead to one place");

        var brought = Breeds.Keys.SelectMany(species => PetWants.Gifts(species)).ToHashSet();
        for (var i = 0; i < PetTrips.Stops.Count; i++)
        {
            var stop = PetTrips.Stops[i];
            Ensure((int)stop.Place == i + 1 && PetTrips.Stop(stop.Place) == stop && PetTrips.Stop(stop.Snack, stop.Toy) == stop,
                stop.Name + " is found by its number and by its bag");
            Ensure(stop.Finds.Count == 2 && stop.Fun.Count == 2 && stop.Hints.Count == 2, stop.Name + " has two of everything");
            Ensure(stop.Loves.Count > 0 && stop.Loves.All(gift => gift != PetGift.None && brought.Contains(gift)),
                stop.Friend + " loves gifts pets bring home");
            Ensure(stop.Loves.All(gift => PetTrips.Stops.Any(other => other != stop && other.Finds.Contains(gift))),
                stop.Friend + "'s gifts are found at another place");
            Ensure(!stop.Loves.Intersect(stop.Finds).Any(), "nobody loves what lies about at home: " + stop.Name);
            Ensure(PetTrips.IsPresent(stop.Present) && PetTrips.StopOf(stop.Present) == stop, stop.Friend + " gives its own present");
            Ensure(Pets.Catalog.TryGet(stop.FriendBreed, out var breed) && breed.Coats.Contains(stop.FriendCoat),
                stop.Friend + " looks like a pet of the game");
            foreach (var line in Words(stop))
            {
                Ensure(!string.IsNullOrWhiteSpace(line) && line.Length <= 48 && line.IndexOf('\'') < 0 && line.Trim() == line,
                    "a trip's words are short and typeset: " + line);
            }

            foreach (var card in PetTrips.Cards)
                Ensure(stop.TitleOf(card).Length > 0 && stop.NoteOf(card, Species.Cat).Length > 0, "every postcard says something");
        }

        Ensure(PetTrips.Stops.SelectMany(Words).GroupBy(line => line).All(group => group.Count() == 1 || group.Key.Length < 3),
            "no two places say the same");
        Ensure(PetTrips.Stops.Select(stop => stop.Present).Distinct().Count() == 9, "nine presents");
        foreach (var species in Breeds.Keys)
        {
            var look = new PetAppearance(Breeds[species], Pets.Catalog.Get(Breeds[species]).DefaultCoat, null, PetAccessory.Pearls);
            Pets.Catalog.ValidateChoice(look);
            Ensure(!Pets.Catalog.Get(species).Accessories.Any(PetTrips.IsPresent), "adoption never offers a friend's present");
        }

        Ensure(PetTrips.Said("My paws are wet.", Species.Fish) != "My paws are wet." && PetTrips.Said("My paws are wet.", Species.Dog) == "My paws are wet.",
            "a fish has no paws to get wet");
        foreach (var stop in PetTrips.Stops)
        foreach (var line in stop.Hints.Concat(stop.Fun.Select(fun => fun.Note)))
            Ensure(PetTrips.Said(line, Species.Fish).IndexOf("paw", StringComparison.OrdinalIgnoreCase) < 0, "a fish says: " + line);
        var names = PetTrips.Stops.Select(stop => PetTrips.Name(stop.Present)).ToList();
        Ensure(names.Distinct().Count() == 9 && names.All(name => name.Length <= 11), "nine presents with names short enough for a tile: " + string.Join(", ", names));
        Ensure(PetTrips.Count(PetTrips.AllPlaces) == 9 && PetTrips.Bit(TripPlace.Cave) == 256 && PetTrips.Bit((TripPlace)12) == 0, "places as a mask");

        // What the dream home opens.
        Ensure(!PetTrips.IsOpen(0) && PetTrips.IsOpen(1), "trips come with the garden");
        Ensure(PetTrips.Has(TripSnack.LunchBox, 1) && PetTrips.Has(TripToy.Bucket, 1) && !PetTrips.Has(TripToy.Lantern, 1) &&
            PetTrips.Has(TripToy.Lantern, 2) && !PetTrips.Has(TripSnack.Picnic, 2) && PetTrips.Has(TripSnack.Picnic, 3),
            "the playroom brings the lantern, the kitchen the picnic");
    }

    private static IEnumerable<string> Words(TripStop stop) => stop.Hints
        .Concat(stop.Fun.SelectMany(fun => new[] { fun.Name, fun.Title, fun.Note }))
        .Concat(new[] { stop.Name, stop.ShortName, stop.Friend, stop.Clue, stop.FriendNote, stop.Hello, stop.PresentName, stop.LuckyTitle, stop.LuckyNote });

    private static void Times()
    {
        void Leaves(TripSnack snack, DateTimeOffset packed, DateTimeOffset leaves)
        {
            var trip = PetTrips.Times(snack, packed, Hour);
            Ensure(trip.Leaves == leaves && trip.Home == leaves.AddHours(PetTrips.Hours(snack)), $"{snack} packed at {packed:HH:mm} leaves {trip.Leaves}");
        }

        Leaves(TripSnack.Apple, Morning, Morning);
        Leaves(TripSnack.Apple, At(17, 0), At(17, 0));
        Leaves(TripSnack.Apple, At(17, 1), At(10, 0).AddDays(1));
        Leaves(TripSnack.Apple, At(6, 59), At(10, 0));
        Leaves(TripSnack.Apple, At(0, 0), At(10, 0));
        Leaves(TripSnack.LunchBox, At(15, 0), At(15, 0));
        Leaves(TripSnack.LunchBox, At(15, 1), At(10, 0).AddDays(1));
        Leaves(TripSnack.Picnic, At(11, 0), At(11, 0));
        Leaves(TripSnack.Picnic, At(11, 1), At(10, 0).AddDays(1));
        Leaves(TripSnack.Picnic, At(23, 59), At(10, 0).AddDays(1));
        for (var minute = 0; minute < 24 * 60; minute += 7)
        foreach (var snack in PetTrips.Snacks)
        {
            var packed = At(0, 0).AddMinutes(minute);
            var (leaves, home) = PetTrips.Times(snack, packed, Hour);
            Ensure(leaves >= packed && home.TimeOfDay <= PetTrips.HomeBy && leaves.TimeOfDay >= PetTrips.FirstLeave && home.Date == leaves.Date,
                "every trip is a day trip, home by seven");
        }

        var fast = PetTrips.Times(TripSnack.Picnic, At(23, 30), TimeSpan.FromSeconds(30));
        Ensure(fast.Leaves == At(23, 30) && fast.Home == At(23, 34), "a sped-up trip leaves at any time");
    }

    private static void Luck()
    {
        var lucky = 0;
        const int trips = 6000;
        for (var seed = 1; seed <= trips; seed++)
            if (PetTrips.IsLucky(Morning.UtcTicks + seed * TimeSpan.TicksPerMinute, 0))
                lucky++;
        Ensure(lucky > trips / 6 * 0.9 && lucky < trips / 6 * 1.1, "one trip in six is lucky: " + lucky);
        Ensure(Enumerable.Range(1, 200).All(seed => PetTrips.IsLucky(seed, PetTrips.LuckyWithin - 1)), "and the sixth always is");

        var stop = PetTrips.Stop(TripPlace.Seaside);
        var firsts = Enumerable.Range(1, 1000).Count(seed => PetTrips.FunFor(stop, null, TripBook.Empty, seed) == TripCard.First);
        Ensure(firsts > 420 && firsts < 580, "left to choose, a pet has no favourite: " + firsts);
        Ensure(PetTrips.FunFor(stop, TripCard.Second, TripBook.Empty, 1) == TripCard.Second, "it does what it was told");
        foreach (var snack in PetTrips.Snacks)
        {
            var place = PetTrips.Stop(snack, TripToy.Ball);
            var seen = new HashSet<PetGift>();
            for (var seed = 1; seed < 60; seed++)
            {
                var finds = PetTrips.Finds(place, seed);
                Ensure(finds.Count == (int)snack && finds.All(place.Finds.Contains), "one to three finds, from the place");
                Ensure(finds.SequenceEqual(PetTrips.Finds(place, seed)), "the same trip finds the same things");
                seen.UnionWith(finds);
            }

            Ensure(seen.Count == 2, "both of a place's finds turn up");
        }
    }

    private static void Records()
    {
        var at = Morning.UtcTicks;
        var trip = new TripRecord(2, TripSnack.LunchBox, TripToy.Bucket, PetGift.Feather, at, at, at + 4 * TimeSpan.TicksPerHour);
        Ensure(trip.Stop.Place == TripPlace.Seaside && !trip.Left && !trip.IsHome, "a packed bag");
        var left = trip.SetOff();
        Ensure(left.Left && left.Share(Morning.AddHours(1)) == 0.25 && left.Share(Morning.AddHours(-1)) == 0 && left.Share(Morning.AddDays(1)) == 1, "how far along");
        Ensure(!left.IsAsking(Morning.AddHours(2).AddTicks(-1)) && left.IsAsking(Morning.AddHours(2)) && left.IsAsking(Morning.AddHours(4).AddTicks(-1)) &&
            !left.IsAsking(Morning.AddHours(4)), "the question is open from halfway until it is home");
        Ensure(!trip.IsAsking(Morning.AddHours(3)) && !left.WithPicked(TripCard.First).IsAsking(Morning.AddHours(3)) && !left.CameHome().IsAsking(Morning.AddHours(3)),
            "and is asked once");
        var shifted = left.WithPicked(TripCard.Second).Shifted(-TimeSpan.TicksPerHour);
        Ensure(shifted.Home - shifted.Leaves == trip.Home - trip.Leaves && shifted.Left && shifted.Picked == TripCard.Second && shifted.Gift == PetGift.Feather,
            "a shifted trip is the same trip");
        var over = left.OverBy(Morning.AddHours(1).UtcTicks);
        Ensure(over.Home == Morning.AddHours(1).UtcTicks && over.Leaves == at && left.OverBy(Morning.AddDays(1).UtcTicks) == left, "a trip cut short");
        Throws<ArgumentException>(() => new TripRecord(2, TripSnack.Apple, TripToy.Ball, PetGift.None, at, at, at + 3 * TimeSpan.TicksPerHour), "an apple lasts two hours");
        Throws<ArgumentException>(() => new TripRecord(2, TripSnack.Apple, TripToy.Ball, PetGift.None, at, at + 2 * TimeSpan.TicksPerDay, at + 2 * TimeSpan.TicksPerDay + 1), "a trip leaves within a day");
        Throws<ArgumentException>(() => new TripRecord(2, TripSnack.Apple, TripToy.Ball, PetGift.None, at, at - 1, at + 1), "it is packed before it leaves");
        Throws<ArgumentException>(() => new TripRecord(2, (TripSnack)9, TripToy.Ball, PetGift.None, at, at, at + 1), "an unknown snack");
        Throws<ArgumentException>(() => trip.WithPicked(TripCard.Lucky), "luck can't be picked");
        Throws<InvalidOperationException>(() => TripBook.Empty.WithCurrent(left).Open("Mochi", PetStage.Young, Look(Species.Cat)), "a bag is opened at home");
    }

    // One pet's trips to one place, bag by bag.
    private static void Bags()
    {
        var book = TripBook.Empty;
        TripBag Go(PetGift gift, TripCard? pick = null, int slot = 2)
        {
            var at = Morning.AddDays(book.Trips).AddMinutes(book.Trips * 13).UtcTicks;
            var trip = new TripRecord(slot, TripSnack.LunchBox, TripToy.Bucket, gift, at, at, at + 4 * TimeSpan.TicksPerHour, pick).CameHome();
            var (bag, next) = book.WithCurrent(trip).Open("Mochi", PetStage.Young, Look(Species.Cat));
            Ensure(next.Current == null && next.Trips == book.Trips + 1, "an opened bag is done");
            book = next;
            return bag;
        }

        var first = Go(PetGift.Button, TripCard.First);
        Ensure(first.Fun == TripCard.First && first.IsNew && first.Stars == 10 && first.Finds.Count == 2 && first.Stamped && !first.PassportFull, "the first bag");
        Ensure(first.HeartsNow == 0 && first.CameBack == PetGift.Button && book.HeartsOf(TripPlace.Seaside) == 0, "a gift nobody wants comes home");
        var again = Go(PetGift.None, TripCard.First);
        Ensure(!again.IsNew && again.Stars == 15 && !again.Stamped && again.CameBack == PetGift.None, "a postcard you have pays a little more");
        Ensure(PetTrips.FunFor(PetTrips.Stop(TripPlace.Seaside), null, book, 5) == TripCard.Second, "unasked, a pet looks for what is missing");

        var met = Go(PetGift.Feather);
        Ensure(met.HeartsNow == 1 && met.CameBack == PetGift.None && book.HasCard(TripPlace.Seaside, TripCard.Friend) && !book.HasPresent(PetAccessory.Sunglasses), "a new friend");
        var present = Go(PetGift.Feather);
        Ensure(present.HeartsNow == 2 && book.HasPresent(PetAccessory.Sunglasses) && !book.HasCard(TripPlace.Seaside, TripCard.BestFriends), "a present");
        Ensure(book.Presents.SequenceEqual(new[] { PetAccessory.Sunglasses }), "one present so far");
        var best = Go(PetGift.Feather);
        Ensure(best.HeartsNow == 3 && book.HasCard(TripPlace.Seaside, TripCard.BestFriends), "best friends");
        var more = Go(PetGift.Feather);
        Ensure(more.HeartsNow == 0 && more.CameBack == PetGift.Feather && book.HeartsOf(TripPlace.Seaside) == 3, "best friends need no more gifts");
        Ensure(book.HasCard(TripPlace.Seaside, TripCard.Lucky) && book.CardsOf(TripPlace.Seaside) == 5 && book.Dry == 0, "six trips meet the lucky sight");
        Ensure(book.HasSeen(PetGift.Shell) || book.HasSeen(PetGift.TennisBall), "finds are remembered");
        Ensure(!Go(PetGift.None).Lucky && book.Dry == 0, "a place gives its lucky sight once, and stops counting");

        // Every place: the passport fills with the ninth stamp, once, and belongs to the pet.
        foreach (var stop in PetTrips.Stops)
        {
            if (stop.Place == TripPlace.Seaside)
                continue;
            var at = Morning.AddDays(40 + (int)stop.Place).UtcTicks;
            var trip = new TripRecord(2, stop.Snack, stop.Toy, PetGift.None, at, at, at + PetTrips.Hours(stop.Snack) * TimeSpan.TicksPerHour).CameHome();
            var (bag, next) = book.WithCurrent(trip).Open("Mochi", PetStage.Grown, Look(Species.Cat));
            book = next;
            Ensure(bag.Stamped && bag.PassportFull == (stop.Place == TripPlace.Cave) && bag.Stars == PetTrips.StarsFor(stop.Snack), "a stamp from " + stop.Name);
        }

        Ensure(book.HasGoldenBackpack(2) && !book.HasGoldenBackpack(3) && book.Places == PetTrips.AllPlaces, "the golden backpack");
        Ensure(book.Without(2).StampsOf(2) == 0 && book.Without(2).Postcards.Count == book.Postcards.Count, "a passport goes with its pet, the postcards stay");
        Ensure(TripBook.Empty.IsEmpty && !book.IsEmpty && !TripBook.Empty.WithSeen(PetGift.Shell).IsEmpty, "what is worth saving");
    }

    private static void Visits()
    {
        var none = TripBook.Empty;
        Ensure(Enumerable.Range(1, 200).All(day => PetTrips.VisitorOn(none, day) == null), "nobody visits before you are best friends");
        TripBook Friends(int count, int hearts) => TripBook.Restore(null, PetTrips.Stops.Take(count).Select(stop => (stop.Place, 3, hearts)), null, null, 0, 0, 0);
        Ensure(Enumerable.Range(1, 200).All(day => PetTrips.VisitorOn(Friends(9, 2), day) == null), "two hearts are not yet a visit");
        int Days(int count) => Enumerable.Range(1, 2000).Count(day => PetTrips.VisitorOn(Friends(count, 3), day) != null);
        Ensure(Days(1) > 900 && Days(1) < 1100, "one best friend comes every other day: " + Days(1));
        Ensure(Days(3) > 1300 && Days(3) < 1500 && Days(9) == 2000, "more friends, more visits");
        var who = Enumerable.Range(1, 400).Select(day => PetTrips.VisitorOn(Friends(9, 3), day)).ToList();
        Ensure(who.Distinct().Count() == 9, "each of them comes by");
        Ensure(Enumerable.Range(1, 60).All(day => PetTrips.Stop(TripPlace.Farm).Finds.Contains(PetTrips.GiftFrom(TripPlace.Farm, day))), "a friend brings something from home");
    }

    // Every kind of pet, in any state, at any time of day: an outing holds its needs, misses nothing, and leaves it glad.
    private static void Outings()
    {
        var random = new Random(20260302);
        var trips = 0;
        foreach (var species in Breeds.Keys)
        {
            var profile = PetCareProfile.For(species);
            var verbs = Pets.Catalog.Get(species).Verbs.Select(verb => verb.Verb).ToList();
            for (var life = 0; life < 24; life++)
            {
                var offset = TimeSpan.FromHours(random.Next(-11, 13));
                var at = new DateTimeOffset(2026, 3, 2, random.Next(0, 24), random.Next(0, 60), 0, offset);
                var state = Pets.Adopt("Mochi", Look(species), at);
                for (var step = 0; step < 24; step++)
                {
                    at += TimeSpan.FromMinutes(random.Next(5, step % 5 == 0 ? 1500 : 240));
                    state = Pets.Step(state, at).State;
                    for (var care = random.Next(0, 4); care > 0; care--)
                    {
                        var verb = verbs[random.Next(verbs.Count)];
                        if (Pets.CanUse(state, verb))
                            state = Pets.Care(state, verb).State;
                    }

                    var snack = PetTrips.Snacks[random.Next(3)];
                    var (leaves, home) = PetTrips.Times(snack, at, Hour);
                    var packed = Pets.Step(state, leaves).State;
                    if (random.Next(3) == 0 || PetTrips.ReadyToGo(packed) != TripWait.None)
                        continue;

                    trips++;
                    var back = Pets.Trip(packed, home);
                    Outing(profile, packed, back.State, leaves, home, species + " at " + leaves);
                    Ensure(Pets.Trip(back.State, home).State == back.State, "a trip is counted once");
                    state = back.State;
                    at = home;
                }
            }
        }

        Ensure(trips > 800 && dinners > 200, $"enough to tell: {trips} trips, {dinners} dinners after one");

        // The time zone moves while a pet is out: whatever the hour is now, it is home, in one piece.
        foreach (var species in Breeds.Keys)
        foreach (var shift in new[] { -11, -5, 5, 11 })
        {
            var state = Pets.Adopt("Mochi", Look(species), Morning.AddDays(-3));
            state = Pets.Step(state, Morning.ToOffset(TimeSpan.FromHours(shift))).State;
            var home = Morning.AddHours(8).ToOffset(TimeSpan.FromHours(shift));
            for (var leg = 0; leg < 4; leg++, home = home.AddHours(8))
            {
                var missed = Missed(state.Care);
                state = Pets.Trip(state, home).State;
                Ensure(state.TimeCheckpoint == home && Missed(state.Care) <= missed && state.Meter(PetMeter.Fullness) > 59.99, $"{species}, {shift} h, leg {leg}: home again in any zone, with nothing missed");
            }
        }
    }

    // Moments missed, as far back as the ledger remembers.
    private static int Missed(CareRecord care) => new[] { care.Meals, care.TogetherDays, care.Bedtimes }
        .Sum(ring => Enumerable.Range(0, ring.Count).Count(i => ring[i] == CareMark.Missed));

    private static int dinners;

    private static void Outing(PetCareProfile profile, PetState before, PetState after, DateTimeOffset leaves, DateTimeOffset home, string what)
    {
        double Need(PetState state, PetMeter meter) => state.Meter(meter);
        Ensure(after.TimeCheckpoint == home && after.Age == before.Age + (home - leaves), what + ": it is as old as it should be");
        Ensure(after.Care.Checkpoint == home && after.Care.LastReason == CareReason.TripHome || after.Care.Mood != before.Care.Mood, what + ": the ledger is home too");
        Ensure(Need(after, profile.FullnessMeter) >= Math.Min(60, Need(before, profile.FullnessMeter)) - 1e-9 && Need(after, profile.FullnessMeter) >= 60 - 1e-9,
            what + ": the snack keeps it fed: " + Need(after, profile.FullnessMeter));
        Ensure(Need(after, profile.FullnessMeter) <= Math.Max(60, Need(before, profile.FullnessMeter)) + 1e-9, what + ": but it is no feast");
        Ensure(Need(after, profile.ComfortMeter) >= 90, what + ": it comes home glad");
        Ensure(Need(after, profile.CleanlinessMeter) == Need(before, profile.CleanlinessMeter) && after.Health == before.Health, what + ": the rest waits");
        if (profile.RestMeter)
            Ensure(Need(after, profile.EnergyMeter) == Need(before, profile.EnergyMeter), what + ": it is not worn out");
        Ensure(after.Bond >= before.Bond && after.HighestBond >= before.HighestBond, what + ": an outing brings you closer");
        Ensure(after.Care.Condition == CareCondition.Well && (after.Care.Owed & CareTags.Meal) == 0, what + ": it is well and owed no meal");
        Ensure(after.Care.CareDay == before.Care.CareDay, what + ": a day trip stays in its day");

        foreach (var window in RoutineCalendar.Windows(after.Care.Routine, after.Care.Preset, after.Care.WakeTime))
        {
            var was = before.Care.StatusOf(window.Moment);
            var status = after.Care.StatusOf(window.Moment);
            Ensure(status == was || was == MomentStatus.Pending && (status == MomentStatus.OnTime || status == MomentStatus.Excused),
                $"{what}: {window.Moment} went from {was} to {status}");
            if (!window.Nap && (window.Core == CareTags.Play || window.Core == CareTags.Walk) && was == MomentStatus.Pending)
                Ensure(status == MomentStatus.OnTime || after.Care.DayExcused || after.Care.ExcusedUntil > leaves, what + ": the outing was its " + window.Core + ": " + status);
        }

        Ensure(after.Care.TogetherToday, what + ": and its time together");
        Ensure(PetSaveCodec.Encode(PetSaveCodec.Decode(PetSaveCodec.Encode(after), Pets.Catalog)) == PetSaveCodec.Encode(after), what + ": it saves");
        // Life goes on: the evening's meal is welcome (when it has not been eaten yet), and the next day comes as usual.
        var later = Pets.Step(after, home.AddMinutes(30)).State;
        if (later.Care.StatusOf(CareMoment.Evening) == MomentStatus.Pending && !Pets.IsFull(later))
        {
            var meal = Pets.Catalog.Get(before.Species).Verbs.First(verb => verb.Effects.Any(e => e.Meter == PetMeter.Fullness && e.Delta > 0) && Pets.CanUse(later, verb.Verb));
            Ensure(Pets.Care(later, meal.Verb).State.Meter(profile.FullnessMeter) > later.Meter(profile.FullnessMeter),
                $"{what}: dinner is welcome with {later.Meter(profile.FullnessMeter)} and {before.Care.LastReason}");
            dinners++;
        }
        Ensure(Pets.Step(after, home.AddDays(1)).State.TimeCheckpoint == home.AddDays(1), what + ": the next day comes");
    }

    // A home with its dream home built up to `built`, and one pet of each species given, from slot 2 on.
    private sealed class Home
    {
        public DateTimeOffset Now = Morning;
        public readonly MemoryHouseholdStore Store = new MemoryHouseholdStore();
        public readonly FakeEntitlements Rooms = new FakeEntitlements(ProductIds.HomeRooms2);
        public HouseholdSession Session;

        public Home(int built, params Species[] species)
        {
            Session = new HouseholdSession(Babies, Pets, Store, () => Now, Rooms);
            foreach (var one in species)
                Session.AdoptPet("Mochi" + (int)one, Look(one));
            Build(built);
        }

        public void Build(int built)
        {
            Store.ManifestPrimary = Store.ManifestPrimary.Replace("</household>", "<dreamhome built=\"" + built + "\" /></household>");
            Reopen();
        }

        // The app is closed and opened again.
        public void Reopen() => Session = new HouseholdSession(Babies, Pets, Store, () => Now, Rooms);

        public void Give(int slot, params PetGift[] gifts)
        {
            var shelf = string.Concat(gifts.Select((gift, i) => $"<gift slot=\"{slot}\" kind=\"{(int)gift}\" at=\"{Morning.UtcTicks + i}\" />"));
            Store.ManifestPrimary = Store.ManifestPrimary.Contains("<gifts>")
                ? Store.ManifestPrimary.Replace("</gifts>", shelf + "</gifts>")
                : Store.ManifestPrimary.Replace("</household>", "<gifts>" + shelf + "</gifts></household>");
            Reopen();
        }

        public PetState Pet(int slot = 2) => Session.Companions.Single(companion => companion.Slot == slot).PetState;
    }

    private static void Packing()
    {
        var closed = new Home(0, Species.Cat);
        Ensure(!closed.Session.TripsOpen && closed.Session.CanTravel(2) == TripWait.NotOpenYet, "no garden, no trips");
        Throws<InvalidOperationException>(() => closed.Session.PackTrip(2, TripSnack.Apple, TripToy.Ball), "and nothing to pack");

        var home = new Home(1, Species.Cat, Species.Dog);
        home.Give(3, PetGift.Stick, PetGift.Stick, PetGift.Sock);
        home.Give(2, PetGift.Sock);
        Ensure(home.Session.TripsOpen && home.Session.CanTravel(2) == TripWait.None && home.Session.Trip == null, "the garden opens the road");
        Ensure(home.Session.GiftsToPack.OrderBy(kind => (int)kind.Gift).SequenceEqual(new[] { (PetGift.Stick, 2), (PetGift.Sock, 2) }.OrderBy(kind => (int)kind.Item1)), "any gift of the home can go along");
        Throws<InvalidOperationException>(() => home.Session.PackTrip(2, TripSnack.Picnic, TripToy.Ball), "no kitchen, no picnic");
        Throws<InvalidOperationException>(() => home.Session.PackTrip(2, TripSnack.Apple, TripToy.Lantern), "no playroom, no lantern");
        Throws<InvalidOperationException>(() => home.Session.PackTrip(2, TripSnack.Apple, TripToy.Ball, PetGift.Shell), "you can't give what you don't have");
        Ensure(home.Session.Trip == null && home.Session.GiftsFrom(2).Count == 1, "a refused bag changes nothing");

        var trip = home.Session.PackTrip(2, TripSnack.Apple, TripToy.Ball, PetGift.Sock);
        Ensure(trip.Left && trip.Slot == 2 && trip.Home == Morning.AddHours(2).UtcTicks && trip.Stop.Place == TripPlace.Park, "off it goes, at once");
        Ensure(home.Session.GiftsFrom(2).Count == 0 && home.Session.GiftsFrom(3).Count == 3, "its own sock went in the bag");
        Ensure(home.Session.HasHadGift(PetGift.Sock) && !home.Session.HasHadGift(PetGift.Shell), "the album remembers it");
        Ensure(home.Session.IsOut(2) && !home.Session.IsOut(3) && home.Session.CanTravel(3) == TripWait.SomeoneIsOut && home.Session.CanTravel(2) == TripWait.SomeoneIsOut, "one at a time");
        Throws<InvalidOperationException>(() => home.Session.PackTrip(3, TripSnack.Apple, TripToy.Ball), "the dog waits its turn");
        Ensure(!home.Session.UnpackTrip(), "a bag on its way can't be unpacked");
    }

    // One trip from the bag to the postcard, with the app closed and opened at every turn.
    private static void ThereAndBack()
    {
        foreach (var species in Breeds.Keys)
        {
            var home = new Home(3, species, Species.Dog);
            var profile = PetCareProfile.For(species);
            home.Session.AdvanceAll();
            home.Session.PackTrip(2, TripSnack.LunchBox, TripToy.Bucket);
            var record = home.Store.SlotStore(2).Primary;
            home.Reopen();

            home.Now = Morning.AddHours(1);
            home.Session.AdvanceAll();
            Ensure(home.Session.IsOut(2) && home.Store.SlotStore(2).Primary == record, species + " is out: its record is left alone");
            Ensure(home.Pet(3).TimeCheckpoint == home.Now, "life at home goes on");
            Ensure(home.Session.PreviewPetState(2) == home.Pet(), "a pet that is out is shown as it left");
            Ensure(!home.Session.TryPetWant(2, out _) && home.Session.TodaysLifeEvent(2) == null && !home.Session.TrimCoat(2), "it asks nothing");
            var verb = PetWants.Favourites(species)[0];
            Throws<InvalidOperationException>(() => home.Session.ApplyPetCare(2, verb), "nobody can care for a pet that is out");
            Throws<InvalidOperationException>(() => home.Session.StartPetAway(2, TimeSpan.FromDays(2)), "nor send it on a holiday");
            Throws<InvalidOperationException>(() => home.Session.TakePetPhoto(2, PhotoMoment.Cuddle), "nor take its photo");
            Throws<InvalidOperationException>(() => home.Session.SetPetAppearance(2, Look(species)), "nor dress it");
            Throws<InvalidOperationException>(() => home.Session.SayGoodbye(2), "nor say goodbye");
            Ensure(home.Session.OpenBag() == null && !home.Session.AnswerTrip(TripCard.First), "nothing to open or answer yet");
            Ensure(home.Store.SlotStore(2).Primary == record, "and nothing was written");

            home.Now = Morning.AddHours(2.5);
            home.Reopen();
            Ensure(home.Session.Trip.IsAsking(home.Now), "halfway it asks");
            Ensure(!Try(() => home.Session.AnswerTrip(TripCard.Lucky)), "there is no third answer");
            Ensure(home.Session.AnswerTrip(TripCard.Second) && !home.Session.AnswerTrip(TripCard.First), "it is answered once");
            home.Reopen();
            Ensure(home.Session.Trip.Picked == TripCard.Second, "the answer is saved");

            home.Now = Morning.AddHours(4).AddTicks(-1);
            home.Session.SettleTrip();
            Ensure(home.Session.IsOut(2), "still on the way");
            home.Now = Morning.AddHours(5);
            home.Reopen();
            home.Session.AdvanceAll();
            Ensure(!home.Session.IsOut(2) && home.Session.Trip.IsHome, species + " is home");
            Ensure(home.Pet().TimeCheckpoint == home.Now && home.Pet().Meter(profile.ComfortMeter) > 85, "and life goes on for it too");
            Ensure(home.Session.CanTravel(3) == TripWait.SomeoneIsOut, "the bag is opened before the next is packed");
            home.Session.ApplyPetCare(2, verb);
            home.Reopen();
            Ensure(home.Session.Trip.IsHome, "a closed bag waits");

            var stars = home.Session.Progress.Stars;
            var bag = home.Session.OpenBag();
            Ensure(bag.Fun == TripCard.Second && bag.IsNew && bag.Finds.Count == 2 && bag.Stars == 10, "what is in it");
            Ensure(home.Session.Progress.Stars >= stars + 10 && home.Session.TakeProgressNews().StarsGained >= 10, "its stars are paid");
            Ensure(home.Session.GiftsFrom(2).SequenceEqual(bag.Finds), "its finds are on the shelf");
            Ensure(home.Session.Trip == null && home.Session.OpenBag() == null, "a bag is opened once");
            home.Reopen();
            Ensure(home.Session.Trips.HasCard(TripPlace.Seaside, TripCard.Second) && home.Session.Trips.StampsOf(2) == PetTrips.Bit(TripPlace.Seaside) &&
                home.Session.GiftsFrom(2).Count == 2 && home.Session.Trips.CardOf(TripPlace.Seaside, TripCard.Second).Look.Species == species, "and it is all saved");
            Ensure(home.Session.CanTravel(2) == TripWait.None, "ready for another");
        }

        // The outing is the day's time together, and can finish a full day of care.
        var day = new Home(1, Species.Cat);
        day.Session.ApplyPetCare(2, PetVerb.Feed);
        day.Now = Morning.AddHours(1);
        day.Session.ApplyPetCare(2, PetVerb.Feed);
        day.Session.ApplyPetCare(2, PetVerb.Nap);
        day.Session.PackTrip(2, TripSnack.Apple, TripToy.Ball);
        day.Now = Morning.AddHours(4);
        day.Session.SettleTrip();
        var homecoming = day.Session.TakeHomecoming();
        Ensure(homecoming.CompletedCareDay && homecoming.UnlockedBreeds.Contains(PetBreed.Tabby) && day.Session.ProgressFor(Species.Cat).FullCareDays == 1, "a trip can finish the care day");
        Ensure(!day.Session.TakeHomecoming().CompletedCareDay, "told once");
        Ensure(day.Session.OpenBag() != null, "and there is still a bag to open");
        day.Now = Morning.AddHours(5);
        Ensure(day.Session.PackTrip(2, TripSnack.LunchBox, TripToy.Ball).Left, "a second trip the same day");
    }

    private static void FriendsAndPresents()
    {
        var home = new Home(1, Species.Dog, Species.Cat);
        home.Give(2, PetGift.Feather, PetGift.Feather, PetGift.Feather, PetGift.Feather);
        var glasses = Look(Species.Dog).WithAccessory(PetAccessory.Sunglasses);
        Throws<InvalidOperationException>(() => home.Session.SetPetAppearance(2, glasses), "a present is worn once it is given");
        Throws<InvalidOperationException>(() => home.Session.AdoptPet("Pip", Look(Species.Cat).WithAccessory(PetAccessory.Pearls)), "and never at adoption");
        var hearts = new List<int>();
        for (var day = 0; day < 4; day++)
        {
            home.Now = Morning.AddDays(day);
            home.Session.AdvanceAll();
            home.Session.PackTrip(2, TripSnack.LunchBox, TripToy.Bucket, PetGift.Feather);
            home.Now = Morning.AddDays(day).AddHours(4);
            hearts.Add(home.Session.OpenBag().HeartsNow);
        }

        Ensure(hearts.SequenceEqual(new[] { 1, 2, 3, 0 }), "friendship grows gift by gift: " + string.Join(",", hearts));
        Ensure(home.Session.GiftsFrom(2).Contains(PetGift.Feather), "the fourth feather came home");
        home.Session.SetPetAppearance(2, glasses);
        home.Reopen();
        Ensure(home.Pet().Appearance.Accessory == PetAccessory.Sunglasses, "a present is worn and saved");
        home.Session.SetPetAppearance(3, Look(Species.Cat).WithAccessory(PetAccessory.Sunglasses));
        Throws<InvalidOperationException>(() => home.Session.SetPetAppearance(3, Look(Species.Cat).WithAccessory(PetAccessory.Medal)), "Sunny has given nothing yet");

        // Captain Finn drops by, on some days, in the daytime, once.
        var visits = 0;
        for (var day = 5; day < 45; day++)
        {
            home.Now = At(7, 30).AddDays(day);
            Ensure(home.Session.VisitingFriend == null, "nobody rings before eight");
            home.Now = At(16, 0).AddDays(day);
            if (home.Session.VisitingFriend == null)
                continue;
            visits++;
            Ensure(home.Session.VisitingFriend.Friend == "Captain Finn", "only a best friend visits");
            var before = home.Session.GiftsFrom(3).Count;
            var gift = home.Session.GreetFriend(3);
            Ensure(PetTrips.Stop(TripPlace.Seaside).Finds.Contains(gift) && home.Session.GiftsFrom(3).Count == before + 1, "with something from the sea");
            Ensure(home.Session.VisitingFriend == null && home.Session.GreetFriend(3) == PetGift.None, "once a day");
            home.Reopen();
            Ensure(home.Session.VisitingFriend == null, "also after a restart");
        }

        Ensure(visits > 10 && visits < 30, "about every other day: " + visits);
        Ensure(home.Session.GiftsFrom(3).Count <= PetWants.MaxGifts, "the shelf stays a shelf");

        // In a playtest with quick trips somebody comes every day, at any time, and still once.
        home.Session.TripHour = TimeSpan.FromSeconds(30);
        for (var day = 50; day < 56; day++)
        {
            home.Now = At(day % 24, 0).AddDays(day);
            Ensure(home.Session.VisitingFriend?.Friend == "Captain Finn", "a quick playtest has a visitor on day " + day);
            Ensure(home.Session.GreetFriend(2) != PetGift.None && home.Session.VisitingFriend == null, "who comes once a day");
        }
    }

    // Who stays home, and what becomes of a bag whose pet isn't well when its time comes.
    private static void StaysHome()
    {
        var tired = new Home(1, Species.Cat);
        while (tired.Pet().Meter(PetMeter.Energy) >= PetTrips.SleepyEnergy)
            tired.Session.ApplyPetCare(2, PetVerb.Wand);
        Ensure(tired.Session.CanTravel(2) == TripWait.Sleepy, "a very sleepy cat naps first");
        tired.Session.ApplyPetCare(2, PetVerb.Nap);
        Ensure(tired.Session.CanTravel(2) == TripWait.None, "and then goes");

        // Poorly: a cat left alone for days, back at the door in the morning with a packed bag.
        var poorly = new Home(1, Species.Cat);
        poorly.Give(2, PetGift.Stick);
        for (var hours = 6; hours < 24 * 12 && poorly.Pet().Care.Condition == CareCondition.Well; hours += 6)
        {
            poorly.Now = Morning.AddHours(hours);
            poorly.Session.AdvanceAll();
            if (hours % 24 == 0)
                poorly.Session.ApplyPetCare(2, PetVerb.Wand);
        }

        Ensure(poorly.Pet().Care.Condition != CareCondition.Well && poorly.Session.CanTravel(2) == TripWait.Poorly, "a poorly cat stays home");
        Throws<InvalidOperationException>(() => poorly.Session.PackTrip(2, TripSnack.Apple, TripToy.Ball), "and has nothing packed");

        // The same, falling poorly between the packing and the morning.
        var night = new Home(1, Species.Cat);
        night.Give(2, PetGift.Stick);
        night.Now = At(20, 0);
        Ensure(!night.Session.PackTrip(2, TripSnack.Apple, TripToy.Ball, PetGift.Stick).Left && night.Session.GiftsFrom(2).Count == 0, "packed for the morning");
        var sick = night.Pet().Care.ToBuilder();
        sick.Condition = CareCondition.UnderTheWeather;
        sick.ConditionCause = CareConditionCause.LowHealth;
        sick.ConditionSince = night.Pet().Care.Checkpoint;
        night.Store.SlotStore(2).Primary = PetSaveCodec.Encode(night.Pet().With(care: sick.Build()));
        night.Reopen();
        Ensure(night.Session.Trip != null, "the bag stands by the door");
        night.Now = At(12, 0).AddDays(1);
        night.Session.AdvanceAll();
        Ensure(night.Session.Trip == null && night.Session.GiftsFrom(2).SequenceEqual(new[] { PetGift.Stick }), "it stays home, and its gift is back");
        Ensure(night.Pet().TimeCheckpoint == night.Now, "and its day goes on");
    }

    private static void OverNight()
    {
        var home = new Home(1, Species.Dog);
        home.Give(2, PetGift.Leaf);
        home.Now = At(18, 0);
        home.Session.AdvanceAll();
        var trip = home.Session.PackTrip(2, TripSnack.LunchBox, TripToy.Ball, PetGift.Leaf);
        Ensure(!trip.Left && home.Session.TripClock(trip.Leaves) == At(10, 0).AddDays(1), "too late today: it leaves after breakfast");
        Ensure(!home.Session.IsOut(2) && home.Session.ApplyPetCare(2, PetVerb.Feed).Cue == PetCue.Content, "until then it is home");
        Ensure(home.Session.UnpackTrip() && home.Session.Trip == null && home.Session.GiftsFrom(2).Count == 1, "and the bag can be unpacked");
        home.Session.PackTrip(2, TripSnack.LunchBox, TripToy.Ball, PetGift.Leaf);
        home.Session.StartPetAway(2, TimeSpan.FromDays(1));
        Ensure(home.Session.Trip == null && home.Session.GiftsFrom(2).Count == 1, "a holiday calls it off");
        home.Session.EndPetAway(2);
        home.Session.PackTrip(2, TripSnack.LunchBox, TripToy.Ball, PetGift.Leaf);
        home.Now = At(7, 30).AddDays(1);
        home.Session.AdvanceAll();
        Ensure(home.Session.ApplyPetCare(2, PetVerb.Feed).Cue == PetCue.Content && home.Session.Trip != null, "breakfast before it goes");
        // Opened again long after: it left at ten, was home at two, and the evening went by as usual.
        home.Now = At(20, 0).AddDays(1);
        home.Reopen();
        home.Session.AdvanceAll();
        Ensure(home.Session.Trip.IsHome && home.Pet().TimeCheckpoint == home.Now, "a whole trip while nobody looked");
        Ensure(home.Pet().Care.StatusOf(CareMoment.Afternoon) == MomentStatus.OnTime, "its walk was on time");
        var bag = home.Session.OpenBag();
        Ensure(bag.Stop.Place == TripPlace.Farm && bag.CameBack == PetGift.Leaf, "nobody at the farm wants a leaf");
    }

    // Every write of a trip fails once; nothing is lost, nothing is counted twice, and trying again gets there.
    private static void FailedWrites()
    {
        var plain = new Home(1, Species.Cat);
        plain.Give(2, PetGift.Stick);
        Whole(plain, _ => { });

        for (var broken = 0; broken < 8; broken++)
        {
            var home = new Home(1, Species.Cat);
            home.Give(2, PetGift.Stick);
            var step = 0;
            Whole(home, attempt =>
            {
                if (step++ == broken / 2)
                {
                    var record = broken % 2 == 1;
                    var pet = home.Store.SlotStore(2).Primary;
                    var shelf = home.Session.GiftsFrom(2).Count;
                    var stars = home.Session.Progress.Stars;
                    var book = home.Session.Trips;
                    home.Store.FailManifestWrites = !record;
                    home.Store.SlotStore(2).FailWrites = record;
                    var failed = !Try(attempt);
                    home.Store.FailManifestWrites = false;
                    home.Store.SlotStore(2).FailWrites = false;
                    if (failed && !record)
                        Ensure(home.Session.Trips == book && home.Session.GiftsFrom(2).Count == shelf && home.Session.Progress.Stars == stars, "a step that wasn't saved didn't happen: " + broken);
                    if (failed && record)
                        Ensure(home.Store.SlotStore(2).Primary == pet, "a record that wasn't saved is as it was");
                }
            });

            Ensure(home.Session.Trips.Trips == 1 && home.Session.Trips.StampsOf(2) == plain.Session.Trips.StampsOf(2) &&
                home.Session.GiftsFrom(2).Count == plain.Session.GiftsFrom(2).Count, "one trip, whatever failed: " + broken);
            Ensure(home.Pet() .TimeCheckpoint == plain.Pet().TimeCheckpoint && home.Pet().Bond == plain.Pet().Bond && home.Pet().Meter(PetMeter.Fullness) == plain.Pet().Meter(PetMeter.Fullness),
                "and the same cat came home: " + broken);
            Ensure(home.Session.Progress.Stars == plain.Session.Progress.Stars, "with the same stars: " + broken);
        }

        // A way home that could not be saved has not finished the day of care either: it does so once, when it is saved.
        var day = new Home(1, Species.Cat);
        day.Session.ApplyPetCare(2, PetVerb.Feed);
        day.Now = Morning.AddHours(1);
        day.Session.ApplyPetCare(2, PetVerb.Feed);
        day.Session.ApplyPetCare(2, PetVerb.Nap);
        day.Session.PackTrip(2, TripSnack.Apple, TripToy.Ball);
        day.Now = Morning.AddHours(4);
        day.Store.FailManifestWrites = true;
        Ensure(!Try(day.Session.SettleTrip) && day.Session.ProgressFor(Species.Cat).FullCareDays == 0, "a day of care that wasn't saved isn't counted");
        day.Store.FailManifestWrites = false;
        day.Session.SettleTrip();
        Ensure(day.Session.TakeHomecoming().CompletedCareDay && day.Session.ProgressFor(Species.Cat).FullCareDays == 1, "and it counts once it is");
    }

    // Packs, settles, answers and opens, each step first tried in a broken world and then for real.
    private static void Whole(Home home, Action<Action> before)
    {
        void Step(Action action)
        {
            before(action);
            Try(action);
            home.Session.SettleTrip();
        }

        home.Session.AdvanceAll();
        Step(() =>
        {
            if (home.Session.Trip == null)
                home.Session.PackTrip(2, TripSnack.Apple, TripToy.Ball, PetGift.Stick);
        });
        home.Now = Morning.AddHours(1.5);
        Step(() => home.Session.AnswerTrip(TripCard.First));
        home.Now = Morning.AddHours(3);
        Step(() => home.Session.AdvanceAll());
        Step(() => home.Session.OpenBag());
        home.Session.AdvanceAll();
    }

    private static void MovingClocks()
    {
        var home = new Home(1, Species.Cat);
        home.Session.PackTrip(2, TripSnack.Apple, TripToy.Ball);
        home.Now = Morning.AddMinutes(-30);
        home.Session.AdvanceAll();
        var trip = home.Session.Trip;
        Ensure(home.Session.IsOut(2) && trip.Home == home.Now.AddHours(2).UtcTicks, "a clock turned back: two hours are still two hours");
        home.Now = home.Now.AddHours(2);
        home.Session.AdvanceAll();
        Ensure(home.Session.OpenBag() != null, "and then it is home");

        // The time zone moves, not the time: the pet is home when it should be.
        var east = new Home(3, Species.Rabbit);
        east.Session.PackTrip(2, TripSnack.Picnic, TripToy.Lantern);
        east.Now = Morning.AddHours(7.9).ToOffset(TimeSpan.FromHours(12));
        east.Session.AdvanceAll();
        Ensure(east.Session.IsOut(2), "nearly");
        east.Now = Morning.AddHours(8).ToOffset(TimeSpan.FromHours(12));
        east.Session.AdvanceAll();
        Ensure(east.Session.Trip.IsHome && east.Pet().TimeCheckpoint == east.Now, "home on time, on the other side of the world");
        Ensure(east.Session.OpenBag().Stop.Place == TripPlace.Cave, "from the crystal cave");
    }

    private static void GoodbyesAndRests()
    {
        var home = new Home(1, Species.Cat, Species.Dog, Species.Fish);
        home.Give(4, PetGift.Shell);
        home.Session.PackTrip(4, TripSnack.Apple, TripToy.Bucket, PetGift.Shell);
        home.Rooms.Revoke(ProductIds.HomeRooms2);
        Ensure(home.Session.IsResting(4), "a room less: the fish rests");
        var record = home.Store.SlotStore(4).Primary;
        home.Now = Morning.AddHours(3);
        home.Session.AdvanceAll();
        Ensure(home.Session.Trip.IsHome && home.Store.SlotStore(4).Primary == record, "its bag comes home without touching its record");
        Ensure(home.Session.OpenBag().HeartsNow == 1 && home.Session.CanTravel(2) == TripWait.None, "and does not keep the others in");
        Ensure(home.Session.CanTravel(4) == TripWait.Resting, "a resting pet goes nowhere");

        home.Now = At(18, 0);
        home.Session.AdvanceAll();
        home.Session.PackTrip(2, TripSnack.LunchBox, TripToy.Ball);
        home.Session.SwapResting(4, 2);
        Ensure(home.Session.Trip == null && home.Session.IsResting(2), "going to rest unpacks a bag");
        home.Now = At(9, 0).AddDays(1);
        home.Session.AdvanceAll();
        home.Session.PackTrip(3, TripSnack.Apple, TripToy.Ball);
        Throws<InvalidOperationException>(() => home.Session.SwapResting(2, 3), "a pet that is out can't go to rest");
        Throws<InvalidOperationException>(() => home.Session.SayGoodbye(3), "or be said goodbye to");
        home.Now = home.Now.AddHours(2);
        Throws<InvalidOperationException>(() => home.Session.SayGoodbye(3), "its bag comes first");
        home.Session.OpenBag();
        home.Session.SayGoodbye(3);
        Ensure(home.Session.Trips.StampsOf(3) == 0 && home.Session.Trips.HasCard(TripPlace.Park, TripCard.First) | home.Session.Trips.HasCard(TripPlace.Park, TripCard.Second),
            "its passport goes along, its postcard stays");
        home.Reopen();
        Ensure(home.Session.Trips.Stamps.Count == 1 && home.Session.Trips.CardOf(TripPlace.Park, home.Session.Trips.HasCard(TripPlace.Park, TripCard.First) ? TripCard.First : TripCard.Second).Name == "Mochi" + (int)Species.Dog,
            "with its name on it");
    }

    private static void Playtests()
    {
        var home = new Home(1, Species.Cat);
        home.Session.TripHour = TimeSpan.FromSeconds(30);
        home.Now = At(22, 0);
        home.Session.AdvanceAll();
        Ensure(home.Session.PackTrip(2, TripSnack.LunchBox, TripToy.Ball).Left, "a sped-up trip leaves at night too");
        home.Now = home.Now.AddMinutes(2);
        Ensure(home.Session.OpenBag() != null, "and is home in two minutes");

        // Next day, with the pet out, and with a bag packed for tomorrow.
        home.Session.TripHour = Hour;
        home.Now = At(9, 0).AddDays(1);
        home.Session.AdvanceAll();
        home.Session.PackTrip(2, TripSnack.LunchBox, TripToy.Ball);
        var age = home.Pet().Age;
        home.Now = home.Now.AddMinutes(5);
        home.Session.AdvancePetPreview(2, TimeSpan.FromDays(1));
        Ensure(home.Session.Trip.IsHome && home.Pet().Age >= age + TimeSpan.FromDays(1), "a day later it is home");
        Ensure(home.Session.OpenBag() != null, "with its bag");
        home.Now = At(18, 30).AddDays(1);
        home.Session.AdvanceAll();
        home.Session.ApplyPetCare(2, PetVerb.Nap);
        home.Session.PackTrip(2, TripSnack.LunchBox, TripToy.Bucket);
        home.Session.AdvancePetPreview(2, TimeSpan.FromDays(1));
        Ensure(home.Session.OpenBag()?.Stop.Place == TripPlace.Seaside, "tomorrow's trip is over too");

        // Quick trips need no rooms, and build none.
        var fresh = new Home(0, Species.Cat);
        fresh.Session.TripHour = TimeSpan.FromSeconds(30);
        Ensure(fresh.Session.TripsOpen && fresh.Session.PackTrip(2, TripSnack.Picnic, TripToy.Lantern).Stop.Place == TripPlace.Cave, "a quick playtest has everything to pack");
        fresh.Now = fresh.Now.AddMinutes(4);
        fresh.Session.TripHour = Hour;
        Ensure(fresh.Session.OpenBag() != null, "its bag opens on any link");
        Ensure(!fresh.Session.TripsOpen && fresh.Session.HomeBuilt == 0, "and the garden is still to be built");
    }

    private static void Saved()
    {
        const string empty = "<household version=\"1\" active=\"1\"><companions>" +
            "<companion slot=\"1\" adopted=\"639028224000000000\" /></companions><celebrations /><keepsakes /></household>";
        var manifest = HouseholdManifestCodec.Decode(empty);
        Ensure(manifest.Trips.IsEmpty && !manifest.TripReminder && !HouseholdManifestCodec.Encode(manifest).Contains("trips"), "nothing is saved before the first trip");

        var at = Morning.UtcTicks;
        var looks = Breeds.Keys.Select(Look).ToList();
        looks[0] = looks[0].WithAccessory(PetAccessory.Pearls);
        looks[1] = new PetAppearance(looks[1].Breed, looks[1].Coat, "coat.dog.spotted", PetAccessory.Bandana, Outfit.BerryKnit);
        var cards = PetTrips.Stops.SelectMany(stop => PetTrips.Cards.Select(card => new Postcard(stop.Place, card, at + (int)stop.Place * 10 + (int)card,
            "Mochi & <Co>", card == TripCard.Lucky ? PetStage.Grown : PetStage.Young, looks[((int)stop.Place + (int)card) % looks.Count]))).ToList();
        var trip = new TripRecord(2, TripSnack.Picnic, TripToy.Lantern, PetGift.Button, at, at + 5, at + 6 * TimeSpan.TicksPerHour, TripCard.Second, true);
        var book = TripBook.Restore(trip, PetTrips.Stops.Select(stop => (stop.Place, (int)stop.Place, (int)stop.Place % 4)), cards,
            new Dictionary<int, int> { [2] = 511, [3] = 5 }, 4, 739000, 2 | 1 << (int)PetGift.Shell);
        var saved = HouseholdManifestCodec.Encode(manifest.WithTrips(book).WithTripReminder(true));
        var back = HouseholdManifestCodec.Decode(saved);
        Ensure(HouseholdManifestCodec.Encode(back) == saved, "a book is saved and read back the same");
        Ensure(back.TripReminder && back.ReminderMoments.Count == 0 && back.WithTalkTyping(true).Trips == back.Trips, "so is the reminder");
        var read = back.Trips;
        Ensure(read.Postcards.Count == 45 && read.Dry == 4 && read.LastVisitDay == 739000 && read.StampsOf(3) == 5 && read.HasGoldenBackpack(2) && read.HasSeen(PetGift.Shell), "all of it");
        Ensure(read.Current.Picked == TripCard.Second && read.Current.Left && !read.Current.IsHome && read.Current.Gift == PetGift.Button && read.Current.Home == trip.Home, "and the trip under way");
        for (var i = 0; i < cards.Count; i++)
            Ensure(read.Postcards[i].Look.Equals(cards[i].Look) && read.Postcards[i].Name == cards[i].Name && read.Postcards[i].Stage == cards[i].Stage && read.Postcards[i].At == cards[i].At, "every postcard");

        // Whatever doesn't read is left out, and only that.
        TripBook Read(string from, string to)
        {
            Ensure(saved.Contains(from), "the save holds " + from);
            return HouseholdManifestCodec.Decode(saved.Replace(from, to)).Trips;
        }

        Ensure(Read("snack=\"3\"", "snack=\"8\"").Current == null && Read("snack=\"3\"", "snack=\"8\"").Postcards.Count == 45, "a trip a newer build packed");
        Ensure(Read("toy=\"3\"", "toy=\"x\"").Current == null && Read(" packed=\"" + at + "\"", "").Current == null, "a trip that doesn't read");
        Ensure(Read("picked=\"2\"", "picked=\"5\"").Current.Picked == null && Read("gift=\"" + (int)PetGift.Button + "\"", "gift=\"77\"").Current.Gift == PetGift.None, "an answer or a gift that doesn't");
        Ensure(Read("home=\"" + trip.Home + "\"", "home=\"" + (trip.Home + 100 * TimeSpan.TicksPerDay) + "\"").Current == null, "a trip of a hundred days");
        Ensure(Read("breed=\"" + (int)looks[0].Breed + "\"", "breed=\"99999\"").Postcards.Count == 36, "postcards of a breed nobody knows");
        Ensure(Read("accessory=\"" + (int)PetAccessory.Pearls + "\"", "accessory=\"77\"").Postcards.Count(card => card.Look.Accessory == PetAccessory.None) > 9, "an unknown thing to wear is taken off");
        Ensure(Read("special-coat=\"coat.dog.spotted\"", "special-coat=\"spots\"").Postcards.Count == 36, "a coat that isn't one");
        Ensure(Read("name=\"Mochi &amp; &lt;Co&gt;\"", "name=\" \"").Postcards.Count == 0 && Read("dry=\"4\"", "dry=\"400\"").Dry == 5, "numbers are kept in bounds");
        Ensure(Read("places=\"511\"", "places=\"-1\"").StampsOf(2) == 511 && Read("places=\"511\"", "places=\"512\"").StampsOf(2) == 0, "and so are stamps");
        Ensure(HouseholdManifestCodec.Decode(empty.Replace("</household>", "<trips /></household>")).Trips.IsEmpty, "an empty book");
        // An older build drops what it does not know and keeps the rest: the element is its own.
        Ensure(saved.IndexOf("<trips ", StringComparison.Ordinal) > saved.IndexOf("</celebrations>", StringComparison.Ordinal), "trips have an element of their own");
    }

    private static void Reminders()
    {
        var home = new Home(1, Species.Cat);
        home.Now = At(12, 0);
        home.Session.AdvanceAll();
        home.Session.PackTrip(2, TripSnack.LunchBox, TripToy.Ball);
        Ensure(home.Session.PlanReminders(home.Now).Count == 0, "off by default");
        home.Session.SetTripReminder(true);
        home.Reopen();
        var plan = home.Session.PlanReminders(home.Now);
        Ensure(plan.Count == 1 && plan[0].IsTrip && plan[0].At == At(16, 0) && plan[0].Text == home.Pet().Name + " is home with a full bag", "home at four");
        Ensure(ReminderPlanner.BannedWords.All(word => plan[0].Text.IndexOf(word, StringComparison.OrdinalIgnoreCase) < 0), "said gently");
        home.Session.SetReminderMoments(new[] { CareMoment.Afternoon, CareMoment.Evening });
        plan = home.Session.PlanReminders(home.Now);
        var today = plan.Where(reminder => reminder.At.Date == home.Now.Date).ToList();
        Ensure(today.Count == 2 && today[0].IsTrip && !today[1].IsTrip && today[1].Moment == CareMoment.Evening, "two a day at most, the trip first: the walk is done, dinner isn't");
        Ensure(plan.Where(reminder => reminder.At.Date > home.Now.Date).All(reminder => !reminder.IsTrip), "tomorrow is a day like any other");
        home.Now = At(16, 0);
        home.Session.AdvanceAll();
        Ensure(home.Session.PlanReminders(home.Now).All(reminder => !reminder.IsTrip), "home is home");
        home.Session.SetReminderMoments(Array.Empty<CareMoment>());
        home.Session.OpenBag();
        home.Now = At(20, 0);
        home.Session.PackTrip(2, TripSnack.Apple, TripToy.Ball);
        Ensure(home.Session.PlanReminders(home.Now).Single().At == At(12, 0).AddDays(1), "tomorrow's trip is planned tonight");
        home.Store.FailManifestWrites = true;
        Throws<IOException>(() => home.Session.SetTripReminder(false), "a switch that isn't saved");
        Ensure(home.Session.TripReminder, "stays where it was");

        // A bag packed for tomorrow: until it sets off the pet is called to its meals like any other.
        string Said(IEnumerable<Reminder> reminders) => string.Join("; ", reminders.Select(reminder => $"{reminder.At:dd HH:mm} {reminder.Text}"));
        foreach (var species in Breeds.Keys)
        {
            var waits = new Home(5, species);
            foreach (var hour in new[] { 5, 14 })
            {
                waits.Now = At(hour, 30);
                waits.Session.AdvanceAll();
                waits.Session.SetReminderMoments(new[] { CareMoment.Morning, CareMoment.Evening });
                var usual = waits.Session.PlanReminders(waits.Now);
                var packed = waits.Session.PackTrip(2, TripSnack.Picnic, TripToy.Ball);
                var leaves = waits.Session.TripClock(packed.Leaves);
                Ensure(!packed.Left && leaves == At(10, 0).AddDays(hour < 7 ? 0 : 1), "it leaves at ten");
                plan = waits.Session.PlanReminders(waits.Now);
                Ensure(usual.Any(reminder => reminder.At < leaves) || species == Species.Hamster && hour < 7,
                    "there is something to say before that, but a hamster sleeps in the morning");
                Ensure(Said(plan.Where(reminder => reminder.At < leaves)) == Said(usual.Where(reminder => reminder.At < leaves)),
                    $"{species}, packed at {hour}:30: {Said(plan)} instead of {Said(usual)}");
                Ensure(plan.All(reminder => reminder.At < leaves || reminder.At >= waits.Session.TripClock(packed.Home)), "nothing while it is out");
                waits.Session.UnpackTrip();
            }
        }

        // A hamster's dinner opens at five; it is out until seven.
        var late = new Home(3, Species.Hamster);
        late.Now = At(11, 0).AddDays(1);
        late.Session.AdvanceAll();
        late.Session.SetReminderMoments(new[] { CareMoment.Evening });
        Ensure(late.Session.PlanReminders(late.Now)[0].At == At(17, 30).AddDays(1), "dinner at half past five");
        late.Session.PackTrip(2, TripSnack.Picnic, TripToy.Ball);
        var dinner = late.Session.PlanReminders(late.Now)[0];
        Ensure(dinner.At == At(19, 0).AddDays(1) && dinner.Text == "Dinner time for " + late.Pet().Name, "or as soon as it is home");
        late.Session.Adopt("Mia");
        var shared = late.Session.PlanReminders(late.Now).Where(reminder => reminder.At.Date == late.Now.Date).ToList();
        Ensure(shared.Count == 1 && shared[0].Text == "Dinner time for Mia", "nobody is called to dinner while out");
        late.Session.SetTripReminder(true);
        shared = late.Session.PlanReminders(late.Now).Where(reminder => reminder.At.Date == late.Now.Date).ToList();
        Ensure(shared.Count == 2 && shared[0].Text == "Dinner time for Mia" && shared[1].IsTrip && shared[1].At == At(19, 0).AddDays(1), "one note for coming home");
        late.Session.SetReminderMoments(new[] { CareMoment.Afternoon, CareMoment.Evening });
        shared = late.Session.PlanReminders(late.Now).Where(reminder => reminder.At.Date == late.Now.Date).ToList();
        Ensure(shared.Count == 2 && shared[0].Moment == CareMoment.Afternoon && shared[1].IsTrip, "which is one of the day's two");
    }

    private static PetAppearance Look(Species species) => new PetAppearance(Breeds[species], Pets.Catalog.Get(Breeds[species]).DefaultCoat);

    private static DateTimeOffset At(int hour, int minute) => new DateTimeOffset(2026, 3, 2, hour, minute, 0, TimeSpan.Zero);

    private static bool Try(Action action)
    {
        try
        {
            action();
            return true;
        }
        catch (Exception error) when (error is IOException || error is ArgumentException)
        {
            return false;
        }
    }

    private static void Throws<TException>(Action attempt, string description) where TException : Exception
    {
        try
        {
            attempt();
        }
        catch (TException)
        {
            return;
        }

        throw new InvalidOperationException($"Trip check failed: {description}: expected {typeof(TException).Name}");
    }

    private static void Ensure(bool condition, string description)
    {
        if (!condition)
            throw new InvalidOperationException("Trip check failed: " + description);
    }
}
