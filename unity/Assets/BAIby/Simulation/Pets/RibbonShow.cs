using System;
using System.Collections.Generic;
using System.Linq;

namespace BAIby.Simulation.Pets
{
    // What the judges look for in a week. Saved nowhere: the week tells it.
    public enum ShowTheme { Cats = 0, Dogs = 1, SmallPets = 2, DressedUp = 3, Smarts = 4, Energy = 5, Charm = 6, Fluffy = 7, Golden = 8, Tricks = 9 }

    // Everybody who takes part gets one: the first three their own, the others a green one. Append only.
    public enum ShowRibbon { Gold = 0, Silver = 1, Bronze = 2, Green = 3 }

    // A pet as the judges see it.
    public sealed class ShowPet
    {
        public ShowPet(int slot, string name, PetAppearance look, int power, BirthGifts gifts, int smarts, int energy, int charm, int tricks)
        {
            Slot = slot;
            Name = name;
            Look = look ?? throw new ArgumentNullException(nameof(look));
            Power = power;
            Tricks = tricks;
            // As Paw Power counts them: a gift is worth about six points of training.
            int Side(int gift, int points) => 40 * gift + 7 * points;
            var sides = new[] { Side(gifts.Smarts, smarts), Side(gifts.Energy, energy), Side(gifts.Charm, charm) };
            var most = sides.Max();
            BestAt = new[] { PetStat.Smarts, PetStat.Energy, PetStat.Charm }.Where(stat => sides[(int)stat] == most).ToArray();
        }

        public int Slot { get; }
        public string Name { get; }
        public PetAppearance Look { get; }
        public int Power { get; }
        public int Tricks { get; }
        // Its strongest side, or more than one when they are equal.
        public IReadOnlyList<PetStat> BestAt { get; }
    }

    // One of the others in the show, played by the game.
    public sealed class ShowRival
    {
        public ShowRival(string name, PetBreed breed, PetCoat coat, PetAccessory wears, IReadOnlyList<int> points)
        {
            Name = name;
            Breed = breed;
            Coat = coat;
            Wears = wears;
            Points = points;
        }

        public string Name { get; }
        public PetBreed Breed { get; }
        public PetCoat Coat { get; }
        public PetAccessory Wears { get; }
        // What each day of the week brings; 0 on a day off.
        public IReadOnlyList<int> Points { get; }
    }

    // A line of the score board.
    public sealed class ShowPlace
    {
        public ShowPlace(int place, int points, ShowRival rival)
        {
            Place = place;
            Points = points;
            Rival = rival;
        }

        // From 1.
        public int Place { get; }
        public int Points { get; }
        // Null for the household's own pet.
        public ShowRival Rival { get; }
        public bool IsOurs => Rival == null;
    }

    // What a week's show gave.
    public sealed class ShowPrize
    {
        public ShowPrize(ShowEntry entry, int place, ShowRibbon ribbon, long hearts, int treats)
        {
            Entry = entry;
            Place = place;
            Ribbon = ribbon;
            Hearts = hearts;
            Treats = treats;
        }

        public ShowEntry Entry { get; }
        public int Place { get; }
        public ShowRibbon Ribbon { get; }
        public long Hearts { get; }
        // For its breed.
        public int Treats { get; }
    }

    // The Ribbon Show (docs/ribbon-show.md): every week, from Monday to Sunday, one pet of the home against five that the game
    // plays. It performs once a day, and its points add up. Each week has a theme, and a pet that fits it scores half as much
    // again, so the strongest isn't always the one to send. The others are about as strong as the home's best pet when it
    // enters, and their points count from that day, so any home can win and any day is a good one to begin. After Sunday
    // everybody gets a ribbon and the points turn into hearts. A day missed only means fewer points.
    //
    // (Not the pet show of a pet's life story, PetJourney, which each pet has once.)
    public static class RibbonShow
    {
        public const int Days = 7;
        public const int Rivals = 5;
        // The most a performance can be marked: three goes, two marks for a perfect one and one for a good one.
        public const int Goes = 3;
        public const int MostMarks = 2 * Goes;
        public const double Fitting = 1.5;
        public const int TricksWanted = 3;

        // How strong each rival is beside the home's strongest pet, give or take a tenth from week to week. They stay away on two
        // days of a full week.
        private static readonly double[] Strengths = { 1.5, 1.2, 1.0, 0.8, 0.6 };
        // The share of its points a pet takes home in hearts, and its breed's treats, for the 1st, 2nd and 3rd place and the rest.
        private static readonly double[] HeartShare = { 1, 0.7, 0.5, 0.35 };
        private static readonly int[] TreatPrize = { 5, 3, 2, 1 };

        private static readonly ShowTheme[] Order =
        {
            ShowTheme.Cats, ShowTheme.DressedUp, ShowTheme.Smarts, ShowTheme.Dogs, ShowTheme.Fluffy,
            ShowTheme.Tricks, ShowTheme.SmallPets, ShowTheme.Charm, ShowTheme.Golden, ShowTheme.Energy,
        };

        private static readonly HashSet<PetBreed> FluffyBreeds = new HashSet<PetBreed>
        {
            PetBreed.Persian, PetBreed.NorwegianForestCat, PetBreed.Ragdoll, PetBreed.MaineCoon,
            PetBreed.Golden, PetBreed.Samoyed, PetBreed.Pomeranian, PetBreed.Husky, PetBreed.Poodle, PetBreed.ShihTzu, PetBreed.Pekingese, PetBreed.BorderCollie,
            PetBreed.Lionhead, PetBreed.Angora, PetBreed.TeddyBear,
        };

        // The week a day number (PetCareDays.DayNumber) falls in, and which day of it: 0 is Monday.
        public static (int Week, int Day) WeekOf(int dayNumber)
        {
            // Day 1 was a Monday.
            var days = Math.Max(0, dayNumber - 1);
            return (days / Days, days % Days);
        }

        // The same for every home.
        public static ShowTheme ThemeOf(int week) => Order[(week % Order.Length + Order.Length) % Order.Length];

        public static bool Fits(ShowTheme theme, ShowPet pet)
        {
            var species = PetIds.SpeciesOf(pet.Look.Breed);
            switch (theme)
            {
                case ShowTheme.Cats: return species == Species.Cat;
                case ShowTheme.Dogs: return species == Species.Dog;
                case ShowTheme.SmallPets: return species != Species.Cat && species != Species.Dog;
                case ShowTheme.DressedUp: return pet.Look.Accessory != PetAccessory.None;
                case ShowTheme.Smarts: return pet.BestAt.Contains(PetStat.Smarts);
                case ShowTheme.Energy: return pet.BestAt.Contains(PetStat.Energy);
                case ShowTheme.Charm: return pet.BestAt.Contains(PetStat.Charm);
                case ShowTheme.Fluffy: return FluffyBreeds.Contains(pet.Look.Breed);
                case ShowTheme.Golden: return pet.Look.Coat == PetCoat.Shiny || pet.Look.Coat == PetCoat.Golden;
                default: return pet.Tricks >= TricksWanted;
            }
        }

        // What a performance scores: between 70% and 130% of the pet's Paw Power, and half as much again when it fits.
        public static int PointsFor(int power, bool fits, int marks) =>
            Math.Max(1, (int)Math.Round(power * (fits ? Fitting : 1) * (0.7 + 0.1 * Math.Max(0, Math.Min(MostMarks, marks))), MidpointRounding.AwayFromZero));

        // The five others in an entry's week. The entry and the household's seed always give the same ones.
        public static IReadOnlyList<ShowRival> RivalsOf(ulong seed, ShowEntry entry, PetCatalog catalog)
        {
            ulong Roll(int rival, int salt) => Mix(seed, entry.Week, rival * 32 + salt);

            var pool = Pool(ThemeOf(entry.Week), catalog);
            var taken = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { entry.Name ?? string.Empty };
            var seen = new HashSet<PetBreed>();
            var rivals = new List<ShowRival>();
            for (var i = 0; i < Rivals; i++)
            {
                // Each of another breed, as long as there are.
                var at = (int)(Roll(i, 0) % (ulong)pool.Count);
                for (var step = 0; step < pool.Count && seen.Contains(pool[at]); step++)
                    at = (at + 1) % pool.Count;
                var breed = pool[at];
                seen.Add(breed);

                var names = Rescue.NamesFor(PetIds.SpeciesOf(breed));
                var pick = (int)(Roll(i, 1) % (ulong)names.Length);
                for (var step = 0; step < names.Length && taken.Contains(names[pick]); step++)
                    pick = (pick + 1) % names.Length;
                taken.Add(names[pick]);

                var (coat, wears) = Look(ThemeOf(entry.Week), catalog.Get(breed), Roll(i, 2));
                rivals.Add(new ShowRival(names[pick], breed, coat, wears, Scores(i, entry, salt => Roll(i, salt))));
            }

            return rivals;
        }

        // A rival's week: none before the entry, everybody on its first day, then a day off now and then.
        private static int[] Scores(int rival, ShowEntry entry, Func<int, ulong> roll)
        {
            var points = new int[Days];
            var left = Days - 1 - entry.From;
            // Two days off in a full week, fewer in what is left of one.
            var off = new HashSet<int>();
            for (var i = 0; i < left / 3; i++)
            {
                var day = (int)(roll(4 + i) % (ulong)left);
                while (!off.Add(day))
                    day = (day + 1) % left;
            }

            var strength = entry.Strength * Strengths[rival] * (0.9 + 0.2 * (roll(3) % 1001) / 1000);
            for (var day = entry.From; day < Days; day++)
            {
                if (day > entry.From && off.Contains(day - entry.From - 1))
                    continue;
                var form = 0.85 + 0.3 * (roll(10 + day) % 1001) / 1000;
                points[day] = Math.Max(1, (int)Math.Round(strength * form));
            }

            return points;
        }

        private static (PetCoat, PetAccessory) Look(ShowTheme theme, BreedDefinition breed, ulong roll)
        {
            var coats = breed.Coats;
            var coat = theme != ShowTheme.Golden ? coats[(int)(roll % (ulong)coats.Count)]
                : coats.Contains(PetCoat.Golden) ? PetCoat.Golden : PetCoat.Shiny;
            var wears = theme == ShowTheme.DressedUp ? new[] { PetAccessory.Bow, PetAccessory.Bandana, PetAccessory.Collar }[(int)(roll / 64 % 3)] : PetAccessory.None;
            return (coat, wears);
        }

        // The breeds that would fit the theme; any that can be drawn for one that isn't about breeds.
        private static List<PetBreed> Pool(ShowTheme theme, PetCatalog catalog) => catalog.AllBreeds.Where(breed =>
        {
            if (!breed.AvailableNow)
                return false;
            var furry = breed.Species == Species.Cat || breed.Species == Species.Dog;
            switch (theme)
            {
                case ShowTheme.Cats: return breed.Species == Species.Cat;
                case ShowTheme.Dogs: return breed.Species == Species.Dog;
                case ShowTheme.SmallPets: return !furry;
                case ShowTheme.Fluffy: return FluffyBreeds.Contains(breed.Breed);
                // (a street cat keeps its own coat)
                case ShowTheme.Golden: return furry && breed.Breed != PetBreed.StreetCat;
                case ShowTheme.DressedUp: return furry;
                case ShowTheme.Tricks: return furry;
                default: return true;
            }
        }).Select(breed => breed.Breed).ToList();

        // The score board after a day of the entry's week, the first place first. An equal score is the household's.
        public static IReadOnlyList<ShowPlace> Board(ulong seed, ShowEntry entry, PetCatalog catalog, int day)
        {
            int By(IReadOnlyList<int> points) => points.Take(Math.Max(0, day) + 1).Sum();
            var lines = RivalsOf(seed, entry, catalog).Select(rival => (Points: By(rival.Points), Rival: rival)).ToList();
            lines.Insert(0, (By(entry.Points), null));
            return lines.OrderByDescending(line => line.Points).Select((line, i) => new ShowPlace(i + 1, line.Points, line.Rival)).ToList();
        }

        public static ShowRibbon RibbonFor(int place) => place <= 1 ? ShowRibbon.Gold : place == 2 ? ShowRibbon.Silver : place == 3 ? ShowRibbon.Bronze : ShowRibbon.Green;

        // What the show gives for a place, as it stands.
        public static ShowPrize PrizeFor(ShowEntry entry, int place)
        {
            var ribbon = RibbonFor(place);
            return new ShowPrize(entry, place, ribbon, (long)Math.Round(entry.Total * HeartShare[(int)ribbon]), TreatPrize[(int)ribbon]);
        }

        private static ulong Mix(ulong seed, long week, int salt)
        {
            unchecked
            {
                // splitmix64, as the gate's visitors are drawn
                var z = seed + (ulong)(week * 256 + salt + 1) * 0x9E3779B97F4A7C15UL;
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                z ^= z >> 31;
                return z >> 1;
            }
        }
    }

    // The pet the household sent to a week's show, and what it scored each day. It keeps its name and looks for the ribbon, in
    // case it has moved out by then. Immutable.
    public sealed class ShowEntry
    {
        public ShowEntry(int week, int from, int strength, int slot, string name, PetBreed breed, PetCoat coat, IReadOnlyList<int> points)
        {
            Week = Math.Max(0, week);
            From = Math.Max(0, Math.Min(RibbonShow.Days - 1, from));
            Strength = Math.Max(1, Math.Min(PawPower.MaxPower, strength));
            Slot = slot;
            Name = name ?? string.Empty;
            Breed = breed;
            Coat = coat;
            var all = new int[RibbonShow.Days];
            for (var i = 0; i < all.Length && points != null && i < points.Count; i++)
                all[i] = Math.Max(0, Math.Min(2 * PawPower.MaxPower, points[i]));
            Points = all;
        }

        public int Week { get; }
        // The day of the week it entered; 0 is Monday.
        public int From { get; }
        // The home's strongest Paw Power that day, which the rivals go by.
        public int Strength { get; }
        public int Slot { get; }
        public string Name { get; }
        public PetBreed Breed { get; }
        public PetCoat Coat { get; }
        // By day; 0 for one without a performance.
        public IReadOnlyList<int> Points { get; }
        public int Total => Points.Sum();
        public bool HasPerformed(int day) => day >= 0 && day < Points.Count && Points[day] > 0;
    }

    // The household's Ribbon Show: its seed, this week's entry (or one whose ribbon still waits) and the ribbons won. Immutable.
    public sealed class ShowRecord
    {
        public const int Kinds = 4;

        public ShowRecord(ulong seed, ShowEntry entry, IReadOnlyList<int> ribbons, int skipped)
        {
            Seed = seed;
            Entry = entry;
            var all = new int[Kinds];
            for (var i = 0; i < Kinds && ribbons != null && i < ribbons.Count; i++)
                all[i] = Math.Max(0, ribbons[i]);
            Ribbons = all;
            Skipped = Math.Max(0, skipped);
        }

        public static ShowRecord Start(ulong seed) => new ShowRecord(seed, null, null, 0);

        public ulong Seed { get; }
        public ShowEntry Entry { get; }
        // How many of each, by ShowRibbon.
        public IReadOnlyList<int> Ribbons { get; }
        // Days a playtest skipped, which this show is ahead of the calendar.
        public int Skipped { get; }
        // Nothing to save: no pet was ever sent.
        public bool IsEmpty => Entry == null && Ribbons.All(count => count == 0);

        public ShowRecord Later(int days) => new ShowRecord(Seed, Entry, Ribbons, Skipped + Math.Max(0, days));

        public ShowRecord WithoutEntry() => new ShowRecord(Seed, null, Ribbons, Skipped);

        // A performance, which is also the entry on the first day. Null when another pet is in this week's show, this one has
        // performed today, or a ribbon still waits.
        public ShowRecord Perform(int week, int day, ShowPet pet, int strongest, int points)
        {
            if (Entry != null && (Entry.Week != week || Entry.Slot != pet.Slot || Entry.HasPerformed(day)) || day < 0 || day >= RibbonShow.Days)
                return null;
            var scores = Entry?.Points.ToArray() ?? new int[RibbonShow.Days];
            scores[day] = Math.Max(1, points);
            var entry = new ShowEntry(week, Entry?.From ?? day, Entry?.Strength ?? strongest, pet.Slot, pet.Name, pet.Look.Breed, pet.Look.Coat, scores);
            return new ShowRecord(Seed, entry, Ribbons, Skipped);
        }

        // The ribbon of a show that is over.
        public (ShowRecord Record, ShowPrize Prize) TakeRibbon(PetCatalog catalog)
        {
            var place = RibbonShow.Board(Seed, Entry, catalog, RibbonShow.Days - 1).First(line => line.IsOurs).Place;
            var prize = RibbonShow.PrizeFor(Entry, place);
            var ribbons = Ribbons.ToArray();
            ribbons[(int)prize.Ribbon]++;
            return (new ShowRecord(Seed, null, ribbons, Skipped), prize);
        }
    }
}
