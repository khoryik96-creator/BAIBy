using System;
using System.Collections.Generic;
using System.Linq;

namespace BAIby.Simulation.Pets
{
    // What goes in a trip bag (docs/pet-trips.md). The snack decides how far: two, four or eight hours. Saved as numbers:
    // append only.
    public enum TripSnack { Apple = 1, LunchBox = 2, Picnic = 3 }

    // The toy decides the road: over the meadow, along the water, or into a story. Saved as numbers: append only.
    public enum TripToy { Ball = 1, Bucket = 2, Lantern = 3 }

    // Where a road and a distance lead. Saved as numbers: append only.
    public enum TripPlace { Park = 1, Farm = 2, Mountain = 3, Pond = 4, Seaside = 5, Island = 6, Wood = 7, Castle = 8, Cave = 9 }

    // A place's five postcards: its two things to do, its friend, that friend as a best friend, and a lucky one. Saved as
    // numbers: append only.
    public enum TripCard { First = 1, Second = 2, Friend = 3, BestFriends = 4, Lucky = 5 }

    // Why a pet can't set off now (None: it can).
    public enum TripWait { None, NotOpenYet, SomeoneIsOut, Poorly, Sleepy, Resting }

    // One thing to do at a place: what the halfway question offers, and the postcard it brings home.
    public sealed class TripFun
    {
        public TripFun(string name, string title, string note)
        {
            Name = name;
            Title = title;
            Note = note;
        }

        public string Name { get; }
        public string Title { get; }
        public string Note { get; }
    }

    // One of the nine places: how to get there, who lives there and what they love, what there is to do, and what comes home.
    public sealed class TripStop
    {
        internal TripStop(TripPlace place, TripToy toy, TripSnack snack, string name, string shortName)
        {
            Place = place;
            Toy = toy;
            Snack = snack;
            Name = name;
            ShortName = shortName;
        }

        public TripPlace Place { get; }
        public TripToy Toy { get; }
        public TripSnack Snack { get; }
        public string Name { get; }
        public string ShortName { get; }

        // The friend who lives there.
        public string Friend { get; internal set; }
        public PetBreed FriendBreed { get; internal set; }
        public PetCoat FriendCoat { get; internal set; }
        // The little gifts it loves, and its clue about them.
        public IReadOnlyList<PetGift> Loves { get; internal set; }
        public string Clue { get; internal set; }
        // Its line on the postcard of the two together.
        public string FriendNote { get; internal set; }
        // What it says at the door, once it comes to visit.
        public string Hello { get; internal set; }
        // What it gives a pet that comes back with a second gift: something to wear.
        public PetAccessory Present { get; internal set; }
        public string PresentName { get; internal set; }

        // The little things a pet finds there.
        public IReadOnlyList<PetGift> Finds { get; internal set; }
        // What the pet says on the way there, before the place is known.
        public IReadOnlyList<string> Hints { get; internal set; }
        public IReadOnlyList<TripFun> Fun { get; internal set; }
        public string LuckyTitle { get; internal set; }
        public string LuckyNote { get; internal set; }

        // A postcard's title and line. The friend's card names the friend.
        public string TitleOf(TripCard card)
        {
            switch (card)
            {
                case TripCard.First: return Fun[0].Title;
                case TripCard.Second: return Fun[1].Title;
                case TripCard.Friend: return Friend + " says hi";
                case TripCard.BestFriends: return "Best friends";
                default: return LuckyTitle;
            }
        }

        // What the pet wrote on it.
        public string NoteOf(TripCard card, Species species)
        {
            switch (card)
            {
                case TripCard.First: return PetTrips.Said(Fun[0].Note, species);
                case TripCard.Second: return PetTrips.Said(Fun[1].Note, species);
                case TripCard.Lucky: return LuckyNote;
                default: return FriendNote;
            }
        }
    }

    // Pet trips (docs/pet-trips.md): a pet goes out for a few hours of real time with a bag its player packs, and comes
    // home with a postcard, little finds and stars. Pure and deterministic from the trip's seed. A trip costs nothing, is
    // never hurried along, and takes nothing away: the pet is home by seven, its needs hold while it is out (PetCare.Trip),
    // and a bag nobody opens waits.
    public static class PetTrips
    {
        // When a trip may leave and must be home (local time). Packed too late for its snack, it leaves after breakfast.
        public static readonly TimeSpan FirstLeave = TimeSpan.FromHours(7);
        public static readonly TimeSpan HomeBy = TimeSpan.FromHours(19);
        public static readonly TimeSpan MorningLeave = TimeSpan.FromHours(10);

        // The daily goals that open more to pack are the dream home's own: trips and the first two snacks and toys with the
        // garden, the lantern with the playroom, the picnic with the kitchen.
        public const HomeArea OpensWith = HomeArea.Garden;

        public const int BestHearts = 3;
        public const int PresentHearts = 2;
        // A postcard the household already has pays a little more instead.
        public const int RepeatStars = 5;
        // The lucky postcard: one trip in six to a place still missing it, and never later than the sixth.
        public const int LuckyWithin = 6;
        // A pet this sleepy stays home for a nap first.
        public const double SleepyEnergy = 20;
        // Best friends drop by between these local hours, one a day at most.
        public const int VisitFrom = 8;
        public const int VisitUntil = 20;

        public static readonly IReadOnlyList<TripSnack> Snacks =
            Array.AsReadOnly(new[] { TripSnack.Apple, TripSnack.LunchBox, TripSnack.Picnic });
        public static readonly IReadOnlyList<TripToy> Toys =
            Array.AsReadOnly(new[] { TripToy.Ball, TripToy.Bucket, TripToy.Lantern });
        public static readonly IReadOnlyList<TripCard> Cards =
            Array.AsReadOnly(new[] { TripCard.First, TripCard.Second, TripCard.Friend, TripCard.BestFriends, TripCard.Lucky });

        // The nine places in map order: each road from near to far.
        public static readonly IReadOnlyList<TripStop> Stops = Array.AsReadOnly(new[]
        {
            new TripStop(TripPlace.Park, TripToy.Ball, TripSnack.Apple, "The park", "Park")
            {
                Friend = "Sunny", FriendBreed = PetBreed.Golden, FriendCoat = PetCoat.Golden,
                Loves = new[] { PetGift.Stick, PetGift.TennisBall }, Clue = "Throw me something!",
                FriendNote = "Sunny never gives it back.",
                Hello = "Is it playtime yet? It is now!",
                Present = PetAccessory.Medal, PresentName = "A winner’s medal",
                Finds = new[] { PetGift.CloverLeaf, PetGift.Dandelion },
                Hints = new[] { "I can see a kite!", "So much grass to roll in." },
                Fun = new[]
                {
                    new TripFun("Fetch", "Good catch!", "I caught it in the air."),
                    new TripFun("Butterflies", "Nearly!", "They fly faster than I run."),
                },
                LuckyTitle = "A rainbow", LuckyNote = "It ended right where I was.",
            },
            new TripStop(TripPlace.Farm, TripToy.Ball, TripSnack.LunchBox, "The farm", "Farm")
            {
                Friend = "Poppy", FriendBreed = PetBreed.HollandLop, FriendCoat = PetCoat.Fawn,
                Loves = new[] { PetGift.CloverLeaf, PetGift.Dandelion }, Clue = "I love a salad from the lawn.",
                FriendNote = "Poppy ate it in one bite.",
                Hello = "It smells like salad in here.",
                Present = PetAccessory.BellCollar, PresentName = "A little bell",
                Finds = new[] { PetGift.SunflowerSeed, PetGift.Daisy },
                Hints = new[] { "It smells like hay.", "Something goes cluck." },
                Fun = new[]
                {
                    new TripFun("Hay", "Top of the hay!", "I can see our house from here."),
                    new TripFun("Chicks", "Wait for me!", "I followed them. Then they followed me."),
                },
                LuckyTitle = "A new foal", LuckyNote = "It stood up all by itself. We cheered.",
            },
            new TripStop(TripPlace.Mountain, TripToy.Ball, TripSnack.Picnic, "Snowy mountain", "Mountain")
            {
                Friend = "Yuki", FriendBreed = PetBreed.Samoyed, FriendCoat = PetCoat.White,
                Loves = new[] { PetGift.Sock }, Clue = "One of my paws is cold.",
                FriendNote = "Yuki wears the sock on one paw.",
                Hello = "So warm! Where’s your snow?",
                Present = PetAccessory.Scarf, PresentName = "A warm scarf",
                Finds = new[] { PetGift.Pebble, PetGift.Acorn },
                Hints = new[] { "My nose is cold!", "Everything is white here." },
                Fun = new[]
                {
                    new TripFun("Sledge", "Wheee!", "Again! Again!"),
                    new TripFun("Snowman", "One more snowman", "So the first one has a friend."),
                },
                LuckyTitle = "Northern lights", LuckyNote = "The sky danced. So did I.",
            },
            new TripStop(TripPlace.Pond, TripToy.Bucket, TripSnack.Apple, "The duck pond", "Pond")
            {
                Friend = "Kiki", FriendBreed = PetBreed.Koi, FriendCoat = PetCoat.Red,
                Loves = new[] { PetGift.Shell, PetGift.Pebble }, Clue = "My pond floor needs something pretty.",
                FriendNote = "Kiki put it by the front door.",
                Hello = "I came by bowl. What a ride!",
                Present = PetAccessory.WaterLily, PresentName = "A water lily",
                Finds = new[] { PetGift.Feather, PetGift.Stick },
                Hints = new[] { "Something goes quack.", "My paws are wet." },
                Fun = new[]
                {
                    new TripFun("Ducks", "Follow the leader", "The ducks think I’m a duck."),
                    new TripFun("Lily pads", "My own boat", "It wobbles when I laugh."),
                },
                LuckyTitle = "A frog choir", LuckyNote = "I joined in. They let me.",
            },
            new TripStop(TripPlace.Seaside, TripToy.Bucket, TripSnack.LunchBox, "The seaside", "Seaside")
            {
                Friend = "Captain Finn", FriendBreed = PetBreed.MaineCoon, FriendCoat = PetCoat.Red,
                Loves = new[] { PetGift.Feather }, Clue = "My hat needs something that floats on the wind.",
                FriendNote = "The feather looks great on that hat.",
                Hello = "Permission to come aboard?",
                Present = PetAccessory.Sunglasses, PresentName = "Sunglasses",
                Finds = new[] { PetGift.Shell, PetGift.TennisBall },
                Hints = new[] { "I can smell salt!", "There’s sand in my paws." },
                Fun = new[]
                {
                    new TripFun("Dig", "The big dig", "I dug all the way to a castle!"),
                    new TripFun("Splash", "Splash!", "The sea tickles."),
                },
                LuckyTitle = "A whale", LuckyNote = "It waved at me. I waved back.",
            },
            new TripStop(TripPlace.Island, TripToy.Bucket, TripSnack.Picnic, "Palm island", "Island")
            {
                Friend = "Coco", FriendBreed = PetBreed.Pomeranian, FriendCoat = PetCoat.Orange,
                Loves = new[] { PetGift.Daisy, PetGift.Leaf }, Clue = "I’m making a garland.",
                FriendNote = "Coco put it right in the middle.",
                Hello = "I brought the sunshine with me!",
                Present = PetAccessory.Garland, PresentName = "A flower garland",
                Finds = new[] { PetGift.Ribbon, PetGift.Sock },
                Hints = new[] { "The boat is rocking.", "I can see two tall trees!" },
                Fun = new[]
                {
                    new TripFun("Hammock", "Do not disturb", "Best nap ever."),
                    new TripFun("Bowling", "Strike!", "Coconuts roll really well."),
                },
                LuckyTitle = "Baby turtles", LuckyNote = "I showed them where the sea is.",
            },
            new TripStop(TripPlace.Wood, TripToy.Lantern, TripSnack.Apple, "Whispering wood", "Wood")
            {
                Friend = "Hazel", FriendBreed = PetBreed.SyrianGolden, FriendCoat = PetCoat.Golden,
                Loves = new[] { PetGift.Acorn, PetGift.SunflowerSeed }, Clue = "Winter’s coming. Got a snack?",
                FriendNote = "Hazel always has room for one more.",
                Hello = "Just passing by. Is that a snack?",
                Present = PetAccessory.LeafBow, PresentName = "A leaf bow tie",
                Finds = new[] { PetGift.Leaf, PetGift.Stick },
                Hints = new[] { "It’s dark, but I have my lantern.", "A tree with a front door?" },
                Fun = new[]
                {
                    new TripFun("Paw prints", "Whose paws?", "I followed them. They were mine."),
                    new TripFun("Lantern", "The night light", "Nobody trips when I’m here."),
                },
                LuckyTitle = "Fireflies", LuckyNote = "They thought my lantern was a friend.",
            },
            new TripStop(TripPlace.Castle, TripToy.Lantern, TripSnack.LunchBox, "The old castle", "Castle")
            {
                Friend = "Lady Pearl", FriendBreed = PetBreed.Persian, FriendCoat = PetCoat.White,
                Loves = new[] { PetGift.Ribbon }, Clue = "How shall I tie my hair?",
                FriendNote = "Lady Pearl says the ribbon is just right.",
                Hello = "What a charming little castle.",
                Present = PetAccessory.Pearls, PresentName = "Pearls",
                Finds = new[] { PetGift.Button, PetGift.Sock },
                Hints = new[] { "I can see towers!", "Did that curtain just move?" },
                Fun = new[]
                {
                    new TripFun("Crown", "Your Majesty", "I said sit. Everybody sat."),
                    new TripFun("Ghost", "Boo!", "The ghost was more scared than me."),
                },
                LuckyTitle = "A tiny dragon", LuckyNote = "It sneezed and lit my lantern.",
            },
            new TripStop(TripPlace.Cave, TripToy.Lantern, TripSnack.Picnic, "Crystal cave", "Cave")
            {
                Friend = "Digby", FriendBreed = PetBreed.Dachshund, FriendCoat = PetCoat.Red,
                Loves = new[] { PetGift.Button }, Clue = "My coat won’t close.",
                FriendNote = "The button fits. Digby danced.",
                Hello = "I dug a tunnel. It came out here!",
                Present = PetAccessory.Crystal, PresentName = "A cave crystal",
                Finds = new[] { PetGift.Ribbon, PetGift.Pebble },
                Hints = new[] { "Everything sparkles.", "Somebody says hello back!" },
                Fun = new[]
                {
                    new TripFun("Echo", "Hello! Hello!", "Somebody in here copies me."),
                    new TripFun("Cart ride", "Hold on tight!", "I closed my eyes the whole way."),
                },
                LuckyTitle = "A sleeping star", LuckyNote = "I whispered good night.",
            },
        });

        public static readonly int CardCount = Stops.Count * Cards.Count;

        // Every place, as a passport or map mask.
        public static readonly int AllPlaces = (1 << Stops.Count) - 1;

        public static bool IsPlace(TripPlace place) => (int)place >= 1 && (int)place <= Stops.Count;

        public static TripStop Stop(TripPlace place) => IsPlace(place)
            ? Stops[(int)place - 1]
            : throw new ArgumentOutOfRangeException(nameof(place));

        // Where this snack and toy lead.
        public static TripStop Stop(TripSnack snack, TripToy toy)
        {
            foreach (var stop in Stops)
                if (stop.Snack == snack && stop.Toy == toy)
                    return stop;
            throw new ArgumentOutOfRangeException(nameof(snack));
        }

        public static int Bit(TripPlace place) => IsPlace(place) ? 1 << (int)place - 1 : 0;

        // How many places a mask holds.
        public static int Count(int mask)
        {
            var count = 0;
            for (var bits = mask & AllPlaces; bits != 0; bits &= bits - 1)
                count++;
            return count;
        }

        public static int Hours(TripSnack snack)
        {
            switch (snack)
            {
                case TripSnack.Apple: return 2;
                case TripSnack.LunchBox: return 4;
                case TripSnack.Picnic: return 8;
                default: throw new ArgumentOutOfRangeException(nameof(snack));
            }
        }

        public static int StarsFor(TripSnack snack) => snack == TripSnack.Apple ? 5 : snack == TripSnack.LunchBox ? 10 : 20;

        // Little finds in the bag: one, two or three.
        public static int FindsIn(TripSnack snack) => (int)snack;

        public static string Name(TripSnack snack) =>
            snack == TripSnack.Apple ? "Apple" : snack == TripSnack.LunchBox ? "Lunch box" : "Picnic";

        public static string Name(TripToy toy) => toy == TripToy.Ball ? "Ball" : toy == TripToy.Bucket ? "Bucket" : "Lantern";

        // A gift's short name, for a tile.
        public static string Name(PetGift gift)
        {
            switch (gift)
            {
                case PetGift.TennisBall: return "Tennis ball";
                case PetGift.SunflowerSeed: return "Seed";
                case PetGift.CloverLeaf: return "Clover";
                default: return gift.ToString();
            }
        }

        // A present's short name, for a tile.
        public static string Name(PetAccessory present)
        {
            switch (present)
            {
                case PetAccessory.BellCollar: return "Little bell";
                case PetAccessory.WaterLily: return "Water lily";
                case PetAccessory.LeafBow: return "Leaf bow";
                default: return present.ToString();
            }
        }

        public static bool IsOpen(int homeBuilt) => DreamHome.IsBuilt(homeBuilt, OpensWith);

        // The dream home area that brings a snack or a toy.
        public static HomeArea BroughtBy(TripSnack snack) => snack == TripSnack.Picnic ? HomeArea.Kitchen : OpensWith;
        public static HomeArea BroughtBy(TripToy toy) => toy == TripToy.Lantern ? HomeArea.Playroom : OpensWith;
        public static bool Has(TripSnack snack, int homeBuilt) => DreamHome.IsBuilt(homeBuilt, BroughtBy(snack));
        public static bool Has(TripToy toy, int homeBuilt) => DreamHome.IsBuilt(homeBuilt, BroughtBy(toy));

        // Whether a pet is well and awake enough to set off. A grumpy one may go: an outing cheers it up. A day-napper may
        // too: it finishes its nap in the backpack.
        public static TripWait ReadyToGo(PetState state)
        {
            if (state == null)
                throw new ArgumentNullException(nameof(state));
            if (state.Care != null && state.Care.Condition != CareCondition.Well)
                return TripWait.Poorly;
            var profile = PetCareProfile.For(state.Species);
            return profile != null && profile.RestMeter && state.Meter(profile.EnergyMeter) < SleepyEnergy
                ? TripWait.Sleepy : TripWait.None;
        }

        // When a trip packed at this local time leaves and is home again: at once if it would be home by seven, or else after
        // breakfast. `hour` is how long a trip's hour lasts: an hour, unless a playtest speeds trips up, and then they leave
        // at any time of day.
        public static (DateTimeOffset Leaves, DateTimeOffset Home) Times(TripSnack snack, DateTimeOffset local, TimeSpan hour)
        {
            if (hour <= TimeSpan.Zero)
                throw new ArgumentOutOfRangeException(nameof(hour));

            var length = TimeSpan.FromTicks(hour.Ticks * Hours(snack));
            var time = local.TimeOfDay;
            if (hour < TimeSpan.FromHours(1) || time >= FirstLeave && time + length <= HomeBy)
                return (local, local + length);

            var morning = new DateTimeOffset(local.Date.AddDays(time < FirstLeave ? 0 : 1) + MorningLeave, local.Offset);
            return (morning, morning + length);
        }

        // The little finds of a trip, each one of the place's two.
        public static IReadOnlyList<PetGift> Finds(TripStop stop, long seed)
        {
            var finds = new PetGift[FindsIn(stop.Snack)];
            for (var i = 0; i < finds.Length; i++)
                finds[i] = stop.Finds[(int)(Roll(seed, i, 1) * stop.Finds.Count) % stop.Finds.Count];
            return finds;
        }

        // What the pet does there: what the player picked, or, asked and not answered, something there is no postcard of yet.
        public static TripCard FunFor(TripStop stop, TripCard? picked, TripBook book, long seed)
        {
            if (picked == TripCard.First || picked == TripCard.Second)
                return picked.Value;
            var first = book.HasCard(stop.Place, TripCard.First);
            var second = book.HasCard(stop.Place, TripCard.Second);
            if (first != second)
                return first ? TripCard.Second : TripCard.First;
            return Roll(seed, 0, 2) < 0.5 ? TripCard.First : TripCard.Second;
        }

        // Whether a trip meets the place's lucky sight. `dry`: lucky trips in a row that brought none (TripBook.Dry).
        public static bool IsLucky(long seed, int dry) => dry + 1 >= LuckyWithin || Roll(seed, 0, 3) < 1.0 / LuckyWithin;

        // The best friend who drops by on this day (a day number), if anyone does: more friends, more visits, one a day at
        // most. `always`: somebody comes every day, for a playtest.
        public static TripPlace? VisitorOn(TripBook book, long day, bool always = false)
        {
            var best = new List<TripPlace>();
            foreach (var stop in Stops)
                if (book.HeartsOf(stop.Place) >= BestHearts)
                    best.Add(stop.Place);
            if (best.Count == 0 || !always && Roll(day, 0, 4) >= 0.4 + 0.1 * best.Count)
                return null;
            return best[(int)(Roll(day, 0, 5) * best.Count) % best.Count];
        }

        // What a visiting friend brings along.
        public static PetGift GiftFrom(TripPlace friend, long day)
        {
            var finds = Stop(friend).Finds;
            return finds[(int)(Roll(day, (int)friend, 6) * finds.Count) % finds.Count];
        }

        // A line as this pet would say it. A fish travels in a bowl: it has no paws to get wet.
        public static string Said(string line, Species species) =>
            species == Species.Fish && FishSays.TryGetValue(line, out var said) ? said : line;

        private static readonly Dictionary<string, string> FishSays = new Dictionary<string, string>
        {
            ["So much grass to roll in."] = "So much grass to look at.",
            ["They fly faster than I run."] = "They fly faster than I swim.",
            ["My nose is cold!"] = "My bowl is cold!",
            ["My paws are wet."] = "Real pond water! So fancy.",
            ["There’s sand in my paws."] = "There’s sand in my bowl.",
            ["I followed them. They were mine."] = "I followed them. They were not mine.",
        };

        // Things to wear that are friends' presents, never sold or offered at adoption.
        public static bool IsPresent(PetAccessory accessory) =>
            accessory >= PetAccessory.Medal && accessory <= PetAccessory.Crystal;

        // The place whose friend gives this present.
        public static TripStop StopOf(PetAccessory present)
        {
            foreach (var stop in Stops)
                if (stop.Present == present)
                    return stop;
            return null;
        }

        internal static double Roll(long seed, long n, int salt)
        {
            unchecked
            {
                var x = (ulong)seed * 0x9E3779B97F4A7C15UL ^ (ulong)n * 0xD6E8FEB86659FD93UL ^ (ulong)salt * 0xC2B2AE3D27D4EB4FUL;
                x ^= x >> 32;
                x *= 0xBF58476D1CE4E5B9UL;
                x ^= x >> 29;
                x *= 0x94D049BB133111EBUL;
                x ^= x >> 32;
                return (x >> 11) / 9007199254740992.0;
            }
        }
    }

    // One pet's trip, from the moment its bag is packed until its bag is opened. Times are UTC ticks on the household's clock.
    public sealed class TripRecord
    {
        public TripRecord(int slot, TripSnack snack, TripToy toy, PetGift gift, long packedAt, long leaves, long home,
            TripCard? picked = null, bool left = false, bool isHome = false)
        {
            if (!Enum.IsDefined(typeof(TripSnack), snack))
                throw new ArgumentOutOfRangeException(nameof(snack));
            if (!Enum.IsDefined(typeof(TripToy), toy))
                throw new ArgumentOutOfRangeException(nameof(toy));
            if (!Enum.IsDefined(typeof(PetGift), gift))
                throw new ArgumentOutOfRangeException(nameof(gift));
            if (packedAt <= 0 || leaves < packedAt || home <= leaves || home > DateTimeOffset.MaxValue.UtcTicks)
                throw new ArgumentOutOfRangeException(nameof(home), "A trip is packed, leaves and comes home in that order.");
            if (leaves - packedAt > TimeSpan.TicksPerDay || home - leaves > PetTrips.Hours(snack) * TimeSpan.TicksPerHour)
                throw new ArgumentOutOfRangeException(nameof(home), "A trip leaves within a day, and its snack lasts until it is home.");
            if (picked.HasValue && picked != TripCard.First && picked != TripCard.Second)
                throw new ArgumentOutOfRangeException(nameof(picked));

            Slot = slot;
            Snack = snack;
            Toy = toy;
            Gift = gift;
            PackedAt = packedAt;
            Leaves = leaves;
            Home = home;
            Picked = picked;
            Left = left || isHome;
            IsHome = isHome;
        }

        public int Slot { get; }
        public TripSnack Snack { get; }
        public TripToy Toy { get; }
        // The little gift for whoever lives there; None when the bag has none.
        public PetGift Gift { get; }
        public long PackedAt { get; }
        public long Leaves { get; }
        public long Home { get; }
        // The answer to the halfway question, once given.
        public TripCard? Picked { get; }
        // The pet has set off; and it has come home, its bag still packed. The household moves these on (HouseholdSession).
        public bool Left { get; }
        public bool IsHome { get; }

        public TripStop Stop => PetTrips.Stop(Snack, Toy);
        public long Seed => PackedAt;
        public long Halfway => Leaves + (Home - Leaves) / 2;

        // How far along the trip is, 0 to 1.
        public double Share(DateTimeOffset now) => IsHome ? 1
            : Math.Max(0, Math.Min(1, (now.UtcTicks - Leaves) / (double)(Home - Leaves)));

        // The pet has got there and is asking what to do; the question stays open until it is home.
        public bool IsAsking(DateTimeOffset now) => Left && !IsHome && !Picked.HasValue && now.UtcTicks >= Halfway && now.UtcTicks < Home;

        public TripRecord WithPicked(TripCard fun) => new TripRecord(Slot, Snack, Toy, Gift, PackedAt, Leaves, Home, fun, Left, IsHome);
        public TripRecord SetOff() => new TripRecord(Slot, Snack, Toy, Gift, PackedAt, Leaves, Home, Picked, true, IsHome);
        public TripRecord CameHome() => new TripRecord(Slot, Snack, Toy, Gift, PackedAt, Leaves, Home, Picked, true, true);

        // The same trip, over by this moment (a playtest's next day).
        public TripRecord OverBy(long at) => Home <= at ? this : new TripRecord(Slot, Snack, Toy, Gift, Math.Min(PackedAt, at - 2),
            Math.Min(Leaves, at - 1), at, Picked, Left, IsHome);

        // The same trip on a clock that was turned back: it still takes as long as it took.
        public TripRecord Shifted(long ticks) => new TripRecord(Slot, Snack, Toy, Gift, PackedAt + ticks, Leaves + ticks, Home + ticks, Picked, Left, IsHome);
    }

    // A postcard the household found: where, which of the five, when, and the pet on it as it was that day. It outlives the
    // pet, like a keepsake.
    public sealed class Postcard
    {
        public Postcard(TripPlace place, TripCard card, long at, string name, PetStage stage, PetAppearance look)
        {
            if (!PetTrips.IsPlace(place))
                throw new ArgumentOutOfRangeException(nameof(place));
            if (!Enum.IsDefined(typeof(TripCard), card))
                throw new ArgumentOutOfRangeException(nameof(card));
            if (at <= 0 || at > DateTimeOffset.MaxValue.UtcTicks)
                throw new ArgumentOutOfRangeException(nameof(at));
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("A postcard names its pet.", nameof(name));
            if (!Enum.IsDefined(typeof(PetStage), stage))
                throw new ArgumentOutOfRangeException(nameof(stage));

            Place = place;
            Card = card;
            At = at;
            Name = name;
            Stage = stage;
            Look = look ?? throw new ArgumentNullException(nameof(look));
        }

        public TripPlace Place { get; }
        public TripCard Card { get; }
        public long At { get; }
        public string Name { get; }
        public PetStage Stage { get; }
        public PetAppearance Look { get; }
        public TripStop Stop => PetTrips.Stop(Place);
    }

    // Everything the household's trips have brought so far: the postcards, how well it knows each friend, the places on the
    // map, and each pet's passport stamps. Immutable: every change returns a new book.
    public sealed class TripBook
    {
        public static readonly TripBook Empty = new TripBook();

        private readonly int[] hearts = new int[PetTrips.Stops.Count];
        private readonly int[] trips = new int[PetTrips.Stops.Count];
        private List<Postcard> cards = new List<Postcard>();
        private Dictionary<int, int> stamps = new Dictionary<int, int>();

        private TripBook()
        {
        }

        // The trip that is packed, out, or home with its bag still closed; null when there is none.
        public TripRecord Current { get; private set; }

        // Trips in a row that could have met a lucky sight and did not.
        public int Dry { get; private set; }

        // The last day (a day number) a best friend was greeted.
        public long LastVisitDay { get; private set; } = long.MinValue;

        // The little gifts the household has ever had, a bit each (PetGift): giving one away never empties its page in the
        // album.
        public int GiftsSeen { get; private set; }

        public IReadOnlyList<Postcard> Postcards => cards;
        public IReadOnlyDictionary<int, int> Stamps => stamps;

        // Bags opened so far.
        public int Trips
        {
            get
            {
                var total = 0;
                foreach (var count in trips)
                    total += count;
                return total;
            }
        }

        // The places visited, as a mask.
        public int Places
        {
            get
            {
                var mask = 0;
                foreach (var stop in PetTrips.Stops)
                    if (TripsTo(stop.Place) > 0)
                        mask |= PetTrips.Bit(stop.Place);
                return mask;
            }
        }

        public bool IsEmpty => Current == null && cards.Count == 0 && Trips == 0 && GiftsSeen == 0;

        public int TripsTo(TripPlace place) => trips[Index(place)];
        public bool Knows(TripPlace place) => TripsTo(place) > 0;
        public int HeartsOf(TripPlace place) => hearts[Index(place)];
        public int StampsOf(int slot) => stamps.TryGetValue(slot, out var mask) ? mask : 0;

        // A full page of stamps earns the golden backpack.
        public bool HasGoldenBackpack(int slot) => StampsOf(slot) == PetTrips.AllPlaces;

        public Postcard CardOf(TripPlace place, TripCard card)
        {
            foreach (var found in cards)
                if (found.Place == place && found.Card == card)
                    return found;
            return null;
        }

        public bool HasCard(TripPlace place, TripCard card) => CardOf(place, card) != null;

        public int CardsOf(TripPlace place)
        {
            var count = 0;
            foreach (var found in cards)
                if (found.Place == place)
                    count++;
            return count;
        }

        // A friend gives its present once, with the second gift it loves; every pet of the home may wear it.
        public bool HasPresent(PetAccessory present) =>
            PetTrips.StopOf(present) is TripStop stop && HeartsOf(stop.Place) >= PetTrips.PresentHearts;

        public IReadOnlyList<PetAccessory> Presents =>
            PetTrips.Stops.Select(stop => stop.Present).Where(HasPresent).ToList();

        public bool HasSeen(PetGift gift) => (GiftsSeen & 1 << (int)gift) != 0;

        public TripBook WithCurrent(TripRecord trip)
        {
            var copy = Copy();
            copy.Current = trip;
            return copy;
        }

        public TripBook WithVisit(long day)
        {
            var copy = Copy();
            copy.LastVisitDay = day;
            return copy;
        }

        public TripBook WithSeen(PetGift gift)
        {
            if (gift == PetGift.None || HasSeen(gift))
                return this;
            var copy = Copy();
            copy.GiftsSeen |= 1 << (int)gift;
            return copy;
        }

        // The slots with a passport or a trip.
        public IReadOnlyList<int> Travellers
        {
            get
            {
                var slots = stamps.Keys.ToList();
                if (Current != null && !slots.Contains(Current.Slot))
                    slots.Add(Current.Slot);
                return slots;
            }
        }

        // A companion has gone: its passport goes with it, and so does its trip. The postcards stay.
        public TripBook Without(int slot)
        {
            if (!stamps.ContainsKey(slot) && Current?.Slot != slot)
                return this;
            var copy = Copy();
            copy.stamps.Remove(slot);
            if (Current?.Slot == slot)
                copy.Current = null;
            return copy;
        }

        // A saved book, with whatever doesn't fit left out.
        public static TripBook Restore(TripRecord current, IEnumerable<(TripPlace Place, int Trips, int Hearts)> places,
            IEnumerable<Postcard> postcards, IEnumerable<KeyValuePair<int, int>> stamps, int dry, long lastVisitDay, int giftsSeen)
        {
            var book = new TripBook
            {
                Current = current,
                Dry = Math.Max(0, Math.Min(PetTrips.LuckyWithin - 1, dry)),
                LastVisitDay = lastVisitDay,
                GiftsSeen = Math.Max(0, giftsSeen) & ~1,
            };
            foreach (var place in places ?? Array.Empty<(TripPlace, int, int)>())
            {
                if (!PetTrips.IsPlace(place.Place))
                    continue;
                book.trips[Index(place.Place)] = Math.Max(0, place.Trips);
                book.hearts[Index(place.Place)] = Math.Max(0, Math.Min(PetTrips.BestHearts, place.Hearts));
            }

            foreach (var card in postcards ?? Array.Empty<Postcard>())
                if (card != null && !book.HasCard(card.Place, card.Card))
                    book.cards.Add(card);
            foreach (var pair in stamps ?? Array.Empty<KeyValuePair<int, int>>())
                if ((pair.Value & PetTrips.AllPlaces) != 0)
                    book.stamps[pair.Key] = pair.Value & PetTrips.AllPlaces;
            return book;
        }

        // Opens the bag of the trip that is home: what was in it, and the book after.
        public (TripBag Bag, TripBook Book) Open(string name, PetStage stage, PetAppearance look)
        {
            var trip = Current;
            if (trip == null || !trip.IsHome)
                throw new InvalidOperationException("There is no bag to open.");

            var stop = trip.Stop;
            var place = stop.Place;
            var at = trip.Home;
            var copy = Copy();
            copy.Current = null;
            copy.trips[Index(place)]++;

            var fun = PetTrips.FunFor(stop, trip.Picked, this, trip.Seed);
            var isNew = copy.Add(new Postcard(place, fun, at, name, stage, look));
            var stamped = (StampsOf(trip.Slot) & PetTrips.Bit(place)) == 0;
            copy.stamps[trip.Slot] = StampsOf(trip.Slot) | PetTrips.Bit(place);

            var lucky = false;
            if (!HasCard(place, TripCard.Lucky))
            {
                lucky = PetTrips.IsLucky(trip.Seed, Dry);
                copy.Dry = lucky ? 0 : Dry + 1;
                if (lucky)
                    copy.Add(new Postcard(place, TripCard.Lucky, at, name, stage, look));
            }

            // A gift the friend loves is theirs, until you are best friends. Any other comes home again.
            var given = trip.Gift != PetGift.None && stop.Loves.Contains(trip.Gift) && HeartsOf(place) < PetTrips.BestHearts;
            var known = HeartsOf(place) + (given ? 1 : 0);
            copy.hearts[Index(place)] = known;
            if (given && known == 1)
                copy.Add(new Postcard(place, TripCard.Friend, at, name, stage, look));
            if (given && known == PetTrips.BestHearts)
                copy.Add(new Postcard(place, TripCard.BestFriends, at, name, stage, look));

            var finds = PetTrips.Finds(stop, trip.Seed);
            foreach (var find in finds)
                copy.GiftsSeen |= 1 << (int)find;
            var bag = new TripBag(trip, fun, isNew, finds, PetTrips.StarsFor(trip.Snack) + (isNew ? 0 : PetTrips.RepeatStars),
                stamped, stamped && copy.HasGoldenBackpack(trip.Slot), lucky, given ? known : 0,
                trip.Gift != PetGift.None && !given ? trip.Gift : PetGift.None);
            return (bag, copy);
        }

        private bool Add(Postcard card)
        {
            if (HasCard(card.Place, card.Card))
                return false;
            cards.Add(card);
            return true;
        }

        private TripBook Copy()
        {
            var copy = new TripBook
            {
                Current = Current,
                Dry = Dry,
                LastVisitDay = LastVisitDay,
                GiftsSeen = GiftsSeen,
                cards = new List<Postcard>(cards),
                stamps = new Dictionary<int, int>(stamps),
            };
            hearts.CopyTo(copy.hearts, 0);
            trips.CopyTo(copy.trips, 0);
            return copy;
        }

        private static int Index(TripPlace place) => PetTrips.IsPlace(place)
            ? (int)place - 1
            : throw new ArgumentOutOfRangeException(nameof(place));
    }

    // What came home in a bag, in the order it is shown.
    public sealed class TripBag
    {
        internal TripBag(TripRecord trip, TripCard fun, bool isNew, IReadOnlyList<PetGift> finds, int stars, bool stamped,
            bool passportFull, bool lucky, int heartsNow, PetGift cameBack)
        {
            Trip = trip;
            Fun = fun;
            IsNew = isNew;
            Finds = finds;
            Stars = stars;
            Stamped = stamped;
            PassportFull = passportFull;
            Lucky = lucky;
            HeartsNow = heartsNow;
            CameBack = cameBack;
        }

        public TripRecord Trip { get; }
        public TripStop Stop => Trip.Stop;
        // The postcard, and whether it is a new one.
        public TripCard Fun { get; }
        public bool IsNew { get; }
        public IReadOnlyList<PetGift> Finds { get; }
        public int Stars { get; }
        // This pet's first stamp from the place, and the one that filled its passport.
        public bool Stamped { get; }
        public bool PassportFull { get; }
        public bool Lucky { get; }
        // How well the friend knows the pet now, when the packed gift was one it loves: 1 a new friend, 2 a present, 3 best
        // friends. 0 when nothing changed.
        public int HeartsNow { get; }
        // The packed gift, when nobody wanted it (None otherwise).
        public PetGift CameBack { get; }
    }
}
