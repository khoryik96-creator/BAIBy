using System;
using System.Collections.Generic;
using System.Linq;
using BAIby.Application;
using BAIby.Simulation;
using BAIby.Simulation.Pets;

// Friendships in the Big House (Housemates): how two pets come closer, how long it takes, and that it is kept.
static class HousemateChecks
{
    private static readonly DateTimeOffset Morning = new DateTimeOffset(2026, 6, 10, 9, 0, 0, TimeSpan.Zero);
    private static readonly PetSimulation Pets = new PetSimulation();
    private static readonly int[] Six = { 2, 3, 4, 5, 6, 7 };

    public static void Run()
    {
        Hearts();
        OncePerDay();
        WhoComesCloser();
        Pace();
        ItIsKept();
        NobodyIsMixedUp();
        AnotherBuild();
        BestFriendsPhotos();
        TeamNames();
        Console.WriteLine("Housemate checks passed.");
    }

    private static void Hearts()
    {
        var mates = Housemates.Empty;
        Ensure(mates.IsEmpty && mates.HeartsOf(2, 3) == 0 && mates.Closeness(2, 3) == 0, "strangers to begin with");
        var news = new List<int>();
        for (var day = 1; !mates.AreBest(2, 3); day++)
        {
            var before = mates.PointsOf(2, 3);
            var (next, step) = mates.Playdate(3, 2, day);
            Ensure(next.PointsOf(2, 3) == next.PointsOf(3, 2) && next.PointsOf(2, 3) == Math.Min(before + Housemates.PlaydateGain, 21), "either way round");
            Ensure(step.From == mates.Closeness(2, 3) && step.To == next.Closeness(2, 3) && step.Hearts == next.HeartsOf(2, 3) && step.To > step.From &&
                   step.To <= Housemates.MostHearts, "it tells how close they were and are");
            if (step.NewHeart)
                news.Add(step.Hearts);
            Ensure(step.BecameBest == next.AreBest(2, 3), "and the moment they become best friends");
            mates = next;
        }

        Ensure(news.SequenceEqual(new[] { 1, 2, 3 }), "one heart after the other");
        var (more, again) = mates.Playdate(2, 3, 900);
        Ensure(!again.NewHeart && !again.BecameBest && more.PointsOf(2, 3) == mates.PointsOf(2, 3) && more.Closeness(2, 3) == 3, "best friends only once");
        Throws<ArgumentException>(() => mates.Playdate(2, 2, 901), "nobody plays with itself");
    }

    private static void OncePerDay()
    {
        var (mates, _) = Housemates.Empty.Playdate(2, 3, 10);
        Ensure(mates.HasPlayed(2, 10) && mates.HasPlayed(3, 10) && !mates.HasPlayed(4, 10) && !mates.HasPlayed(2, 11), "a pet has one playdate a day");
        Ensure(mates.PlaydatesLeft(Six, 10) == 2 && mates.PlaydatesLeft(Six, 11) == 3 && mates.PlaydatesLeft(new[] { 2, 4 }, 10) == 0, "and so many are left");
        Throws<InvalidOperationException>(() => mates.Playdate(2, 4, 10), "no second one");
        mates = mates.Playdate(4, 5, 10).Next;
        Ensure(mates.HasPlayed(2, 10) && mates.PlaydatesLeft(Six, 10) == 1, "two others can");

        foreach (HouseBond bond in Enum.GetValues(typeof(HouseBond)))
        {
            var (next, step) = mates.Share(bond, Six, 10);
            Ensure(step != null && next.HasPlayed(5, 10) && next.PointsOf(step.First, step.Second) == mates.PointsOf(step.First, step.Second) + 1,
                bond + " brings two closer");
            Ensure(next.Share(bond, Six, 10).Step == null, "but only the first of a day");
            Ensure(next.Share(bond, Six, 11).Step != null, "and the next day again");
            mates = next;
        }

        Ensure(mates.Share(HouseBond.Nap, new[] { 4 }, 12).Step == null && mates.Share(HouseBond.Nap, new int[0], 12).Next == mates, "it takes two");
        Ensure(mates.Share(HouseBond.Nap, Six, 12).Step != null, "and a dinner alone is not the first of the day");
    }

    private static void WhoComesCloser()
    {
        var mates = Housemates.Empty.Playdate(4, 6, 1).Next;
        for (var day = 2; day < 30; day++)
            foreach (var bond in new[] { HouseBond.Dinner, HouseBond.Nap })
            {
                var step = mates.Share(bond, Six, day).Step;
                Ensure(step.First == 4 && step.Second == 6, "at dinner and in bed the closest two");
                Ensure(mates.Share(bond, new[] { 2, 3, 4 }, day).Step != null, "or others when one of them is not there");
            }

        // Any two may meet over a game.
        var met = new HashSet<(int, int)>();
        for (var day = 1; day <= 200; day++)
        {
            var step = mates.Share(HouseBond.Play, Six, day).Step;
            met.Add((step.First, step.Second));
        }

        Ensure(met.Count == 15, "in time a game brings every two together");

        var best = new Housemates(new[] { (4, 6, 21), (2, 3, 5) }, 0, null, null);
        for (var day = 1; day < 100; day++)
            foreach (HouseBond bond in Enum.GetValues(typeof(HouseBond)))
            {
                var step = best.Share(bond, Six, day).Step;
                Ensure(step.First != 4 || step.Second != 6, "best friends make way for the others");
            }

        var all = new Housemates(Six.SelectMany(a => Six.Where(b => b > a).Select(b => (a, b, 21))), 0, null, null);
        Ensure(all.Share(HouseBond.Dinner, Six, 5).Step == null, "and once all are best friends nobody comes closer");
    }

    // How long it takes someone who comes by every day: something new on most days, for a month.
    private static void Pace()
    {
        Housemates Day(Housemates mates, int day, IReadOnlyList<int> pets, Func<Housemates, IEnumerable<(int, int)>> playdates, List<(int Day, FriendStep Step)> steps)
        {
            foreach (HouseBond bond in Enum.GetValues(typeof(HouseBond)))
            {
                var (next, step) = mates.Share(bond, pets, day);
                mates = next;
                if (step != null)
                    steps.Add((day, step));
            }

            foreach (var (first, second) in playdates(mates).ToList())
            {
                var (next, step) = mates.Playdate(first, second, day);
                mates = next;
                steps.Add((day, step));
            }

            return mates;
        }

        // Two pets.
        var two = new List<(int Day, FriendStep Step)>();
        var pair = Housemates.Empty;
        for (var day = 1; day <= 10; day++)
            pair = Day(pair, day, new[] { 2, 3 }, _ => new[] { (2, 3) }, two);
        Ensure(two.First(one => one.Step.Hearts == 1).Day == 1 && two.First(one => one.Step.Hearts == 2).Day == 2 && two.First(one => one.Step.BecameBest).Day == 5,
            "the first heart on the first day, best friends on the fifth");

        // Six pets, and a player who picks the closest that are not best friends yet.
        var six = new List<(int Day, FriendStep Step)>();
        var home = Housemates.Empty;
        for (var day = 1; day <= 60; day++)
            home = Day(home, day, Six, Closest, six);
        var best = six.Where(one => one.Step.BecameBest).Select(one => one.Day).ToList();
        Console.WriteLine($"  best friends among six on days {string.Join(", ", best)}; {six.Count(one => one.Step.NewHeart)} hearts");
        Ensure(best.Count == 15 && best[0] <= 6 && best[^1] is >= 21 and <= 45, "fifteen friendships last about a month");
        Ensure(best.Zip(best.Skip(1), (a, b) => b - a).Max() <= 9, "with never long to wait for the next");

        IEnumerable<(int, int)> Closest(Housemates mates)
        {
            var free = Six.ToList();
            foreach (var one in Six.SelectMany(a => Six.Where(b => b > a).Select(b => (a, b))).Where(one => !mates.AreBest(one.a, one.b))
                         .OrderByDescending(one => mates.PointsOf(one.a, one.b)).ToList())
                if (free.Contains(one.a) && free.Contains(one.b))
                {
                    free.Remove(one.a);
                    free.Remove(one.b);
                    yield return one;
                }
        }
    }

    private static PetAppearance Look(Species species)
    {
        var breed = Pets.Catalog.BreedsOf(species).First(one => one.Unlock == BreedUnlock.Free && one.AvailableNow);
        return new PetAppearance(breed.Breed, breed.DefaultCoat, null, PetAccessory.None, Outfit.Sage);
    }

    private sealed class Home
    {
        public DateTimeOffset Now = Morning;
        public readonly MemoryHouseholdStore Store = new MemoryHouseholdStore();
        public readonly FakeEntitlements Owned = new FakeEntitlements(ProductIds.BigHouse);
        public readonly HouseholdSession Session;

        public Home(params Species[] species)
        {
            Session = Reopen();
            foreach (var one in species)
                Session.AdoptPet("Pet" + Session.Companions.Count, Look(one));
        }

        public HouseholdSession Reopen() => new HouseholdSession(new BabySimulation(TimeSpan.FromDays(3), TimeSpan.FromHours(4),
            TimeSpan.FromDays(7), TimeSpan.FromDays(12)), Pets, Store, () => Now, Owned);
    }

    private static void ItIsKept()
    {
        var home = new Home(Species.Cat, Species.Dog, Species.Rabbit, Species.Fish);
        Ensure(home.Session.PlaydatesLeft == 1 && !home.Store.ManifestPrimary.Contains("housemates"), "nothing is saved before the first");
        var (stars, cat) = (home.Session.Progress.LifetimeStars, home.Store.SlotStore(2).Writes);
        var step = home.Session.Playdate(2, 4);
        Ensure(step.First == 2 && step.Second == 4 && step.Hearts == 0 && home.Session.Housemates.PointsOf(4, 2) == 2, "a cat and a rabbit play");
        Ensure(home.Session.Progress.LifetimeStars == stars && home.Store.SlotStore(2).Writes == cat, "it is no care and brings no stars");
        Ensure(!home.Session.CanPlaydate(2) && home.Session.CanPlaydate(3) && home.Session.PlaydatesLeft == 0, "once a day");
        var dinner = home.Session.ShareInHouse(HouseTime.Dinner, new[] { 2, 3, 4 });
        Ensure(dinner.Hearts == 1 && dinner.NewHeart, "with a dinner that is a heart");
        Ensure(home.Session.ShareInHouse(HouseTime.Dinner, new[] { 2, 3, 4 }) == null, "one dinner a day");

        var back = home.Reopen();
        Ensure(back.Housemates.HeartsOf(2, 4) == 1 && !back.CanPlaydate(4) && back.ShareInHouse(HouseTime.Dinner, new[] { 2, 3, 4 }) == null &&
               back.ShareInHouse(HouseTime.Nap, new[] { 2, 3, 4 }) != null, "all of it is there after a restart");
        home.Now = Morning.AddDays(1);
        Ensure(home.Session.CanPlaydate(2) && home.Session.PlaydatesLeft == 1, "and tomorrow they play again");

        Throws<InvalidOperationException>(() => home.Session.Playdate(2, 5), "a fish stays in its tank");
        Throws<InvalidOperationException>(() => home.Session.Playdate(2, 8), "nobody lives there");

        // A full disk.
        var saved = home.Store.ManifestPrimary;
        home.Store.FailManifestWrites = true;
        Throws<Exception>(() => home.Session.Playdate(2, 3), "it says when it can't be saved");
        Throws<Exception>(() => home.Session.ShareInHouse(HouseTime.Play, new[] { 2, 3 }), "a game too");
        home.Store.FailManifestWrites = false;
        Ensure(home.Session.CanPlaydate(2) && home.Session.Housemates.PointsOf(2, 3) == 0 && home.Store.ManifestPrimary == saved, "and then they have not played");
        Ensure(home.Session.Playdate(2, 3) != null, "so they can");

        // For a playtest there is no waiting.
        home.Session.QuickFriends = true;
        for (var i = 0; !home.Session.Housemates.AreBest(2, 3); i++)
            Ensure(home.Session.PlaydatesLeft == 1 && home.Session.Playdate(2, 3) != null && i < 12, "a playtest does not wait for tomorrow");
    }

    private static void NobodyIsMixedUp()
    {
        var home = new Home(Species.Cat, Species.Dog, Species.Rabbit);
        home.Session.Playdate(2, 3);
        home.Session.ShareInHouse(HouseTime.Dinner, new[] { 3, 4 });
        Ensure(home.Session.Housemates.Pairs.Count() == 2, "two pairs");
        home.Session.SayGoodbye(2);
        Ensure(home.Reopen().Housemates.Pairs.Single() is (3, 4, 1), "one that moves out takes its friendships along");
        home.Session.AdoptPet("New", Look(Species.Hamster));
        Ensure(home.Session.HousePets.Any(pet => pet.Slot == 2) && home.Session.Housemates.PointsOf(2, 3) == 0 && home.Session.CanPlaydate(2) &&
               !home.Session.CanPlaydate(3), "the next one in its place is a stranger, and has not played");

        // Away or without the house, friends stay friends.
        home.Owned.Revoke(ProductIds.BigHouse);
        Ensure(home.Reopen().Housemates.PointsOf(3, 4) == 1, "a refund takes no friendship");
    }

    private static void AnotherBuild()
    {
        var home = new Home(Species.Cat, Species.Dog, Species.Rabbit);
        home.Session.Playdate(2, 3);
        home.Session.ShareInHouse(HouseTime.Play, new[] { 3, 4 });
        var text = home.Store.ManifestPrimary;
        Housemates With(string old, string changed)
        {
            Ensure(text.Contains(old), "the save holds " + old);
            return HouseholdManifestCodec.Decode(text.Replace(old, changed)).Housemates;
        }

        Ensure(With("shared=\"2\"", "shared=\"2 77\"").Shared.SequenceEqual(new[] { HouseBond.Play }), "an unknown thing to share is left out");
        Ensure(With("a=\"2\" b=\"3\" points=\"2\"", "a=\"2\" b=\"3\" points=\"many\"").Pairs.Single() is (3, 4, 1), "a pair that does not read begins anew");
        Ensure(With("a=\"2\" b=\"3\" points=\"2\"", "a=\"2\" b=\"2\" points=\"2\"").Pairs.Single() is (3, 4, 1), "nobody is its own friend");
        Ensure(With("points=\"2\"", "points=\"5000\"").PointsOf(2, 3) == 21, "nor closer than best friends");
        Ensure(With("played=\"2 3\"", "").Played.Count == 0, "without the list nobody has played");
    }

    private static void BestFriendsPhotos()
    {
        var home = new Home(Species.Cat, Species.Dog);
        FamilyPhoto Of(bool best) => new FamilyPhoto(home.Now.UtcTicks, home.Session.HousePets.Select(pet => new PhotoPet(pet.Name,
            pet.PetState.Appearance, pet.PetState.Stage, PhotoFace.Smile)), best);
        Throws<ArgumentException>(() => new FamilyPhoto(1, Of(false).Pets.Take(1), true), "best friends are two");
        var stars = home.Session.Progress.LifetimeStars;
        home.Session.KeepFamilyPhoto(Of(true));
        Ensure(home.Session.Progress.LifetimeStars == stars, "a photo that came by itself brings no stars");
        for (var i = 1; i <= FamilyAlbum.CountedPerDay; i++)
        {
            home.Now = Morning.AddMinutes(i);
            stars = home.Session.Progress.LifetimeStars;
            home.Session.KeepFamilyPhoto(Of(false));
            Ensure(home.Session.Progress.LifetimeStars > stars, "and leaves the day's three to the player");
        }

        Ensure(home.Reopen().FamilyAlbum.Photos.Count(photo => photo.BestFriends) == 1, "it is known after a restart");
        for (var i = 1; i <= FamilyAlbum.Size + 3; i++)
        {
            home.Now = Morning.AddHours(i);
            home.Session.KeepFamilyPhoto(Of(false));
        }

        var album = home.Reopen().FamilyAlbum.Photos;
        Ensure(album.Count == FamilyAlbum.Size && album[^1].BestFriends && album[0].At == home.Now.UtcTicks, "it outlasts the others, in its place");
        for (var i = 1; i <= FamilyAlbum.Size; i++)
        {
            home.Now = Morning.AddDays(i);
            home.Session.KeepFamilyPhoto(Of(true));
        }

        Ensure(home.Session.FamilyAlbum.Photos.Count == FamilyAlbum.Size && home.Session.FamilyAlbum.Photos[^1].At > Morning.UtcTicks, "until there are too many of its kind");
        home.Now = home.Now.AddMinutes(1);
        home.Session.KeepFamilyPhoto(Of(false));
        Ensure(home.Session.FamilyAlbum.Photos.Count == FamilyAlbum.Size && home.Session.FamilyAlbum.Photos[0].At == home.Now.UtcTicks, "a new photo always has a place");
    }

    private static void TeamNames()
    {
        var species = Enum.GetValues(typeof(Species)).Cast<Species>().Where(BigHouse.Welcomes).ToList();
        var names = new HashSet<string>();
        foreach (var one in species)
            foreach (var other in species)
            {
                var (first, second) = (Pets.Catalog.BreedsOf(one).First().Breed, Pets.Catalog.BreedsOf(other).Last().Breed);
                var name = Housemates.TeamName(first, one, second, other);
                Ensure(name == Housemates.TeamName(second, other, first, one), "either way round");
                Ensure(name != "The dream team", $"{one} and {other} have a name of their own");
                names.Add(name);
            }

        Ensure(names.Count == 10, "ten in all");
        Ensure(Housemates.TeamName(PetBreed.Corgi, Species.Dog, PetBreed.Corgi, Species.Dog) == "Two of a kind", "and two of one breed");
    }

    private static void Ensure(bool condition, string description)
    {
        if (!condition)
            throw new InvalidOperationException("Housemates: " + description);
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

        throw new InvalidOperationException("Housemates: expected " + typeof(TException).Name + ": " + description);
    }
}
