using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Linq;
using BAIby.Simulation;
using BAIby.Simulation.Pets;

namespace BAIby.Application
{
    internal static class HouseholdManifestCodec
    {
        // v2 adds pets: a kind on pet entries and keepsakes, and <pets> progress. A household with no pet
        // data is still written as v1, byte for byte as before, so an older build keeps managing it. Once
        // pet data exists the manifest is v2, which an older build keeps untouched instead of rewriting it
        // without the pet keepsakes and progress it cannot read.
        // A cat's milestones (pounce, climb, high jump: care slice 7) waiting as celebrations sit in their own
        // <pet-celebrations> element, which a v2 build that cannot read them ignores (and drops: only the pending
        // announcement is lost, and the journal keeps the milestone).
        // Helpers the household switched off sit in a <helpers off="0 2"> element, written only when one is off, so a
        // household that never touches the setting keeps its manifest byte for byte; a build without helpers ignores it.
        // Talk time's typing, when a grown-up turned it on, is a <talk typing="true"/> element in the same way (absent
        // means off, the default). The pet rooms' theme, when it is not Sage, is a <rooms pet-theme="2"/> element. First words waiting as a celebration sit in their own <talk-celebrations> element,
        // which a build without Talk time ignores (and drops: only the announcement is lost, the journal keeps them). A
        // hamster's milestones (wheel, tunnel, hand-tame: P2) wait in their own <hamster-celebrations> element the same
        // way, so a build from before the hamster ignores them, and a dog's (fetch, leash walk, agility: P3) in their own
        // <dog-celebrations> element, a fish's (darts to the glass, follows a finger, hoop swim: P4) in their own
        // <fish-celebrations> element, and a rabbit's (first binky, hop circuit, flop of trust: P5) in their own
        // <rabbit-celebrations> element.
        private const int Version = 2;
        private const int VersionBeforePets = 1;

        public static string Encode(HouseholdManifest manifest)
        {
            if (manifest == null)
                throw new ArgumentNullException(nameof(manifest));

            var companions = new XElement("companions");
            foreach (var entry in manifest.Companions)
            {
                var element = new XElement("companion",
                    new XAttribute("slot", entry.Slot),
                    new XAttribute("adopted", entry.AdoptedAt.UtcDateTime.Ticks));
                if (entry.Kind != CompanionKind.Baby)
                    element.Add(new XAttribute("kind", (int)entry.Kind));
                if (entry.Leaving)
                    element.Add(new XAttribute("leaving", true));
                companions.Add(element);
            }

            var celebrations = new XElement("celebrations");
            var petCelebrations = new XElement("pet-celebrations");
            var talkCelebrations = new XElement("talk-celebrations");
            var hamsterCelebrations = new XElement("hamster-celebrations");
            var dogCelebrations = new XElement("dog-celebrations");
            var fishCelebrations = new XElement("fish-celebrations");
            var rabbitCelebrations = new XElement("rabbit-celebrations");
            foreach (var celebration in manifest.Celebrations)
                (celebration.Milestone == CompanionMilestone.FirstWords ? talkCelebrations
                    : IsHamsterMilestone(celebration.Milestone) ? hamsterCelebrations
                    : IsDogMilestone(celebration.Milestone) ? dogCelebrations
                    : IsFishMilestone(celebration.Milestone) ? fishCelebrations
                    : IsRabbitMilestone(celebration.Milestone) ? rabbitCelebrations
                    : celebration.Milestone >= CompanionMilestone.Pounce ? petCelebrations : celebrations).Add(new XElement("celebration",
                    new XAttribute("slot", celebration.Slot),
                    new XAttribute("milestone", (int)celebration.Milestone)));

            var keepsakes = new XElement("keepsakes");
            foreach (var keepsake in manifest.Keepsakes)
                keepsakes.Add(keepsake.Kind == CompanionKind.Pet ? EncodePetKeepsake(keepsake) : EncodeBabyKeepsake(keepsake));

            var hasPets = manifest.HasPetData;
            var root = new XElement("household",
                new XAttribute("version", hasPets ? Version : VersionBeforePets),
                new XAttribute("active", manifest.ActiveSlot),
                companions, celebrations, keepsakes);
            if (hasPets)
            {
                var pets = new XElement("pets");
                foreach (var record in manifest.SpeciesRecords)
                    pets.Add(EncodeSpecies(record));
                root.Add(pets);
            }

            if (petCelebrations.HasElements)
                root.Add(petCelebrations);
            if (hamsterCelebrations.HasElements)
                root.Add(hamsterCelebrations);
            if (dogCelebrations.HasElements)
                root.Add(dogCelebrations);
            if (fishCelebrations.HasElements)
                root.Add(fishCelebrations);
            if (rabbitCelebrations.HasElements)
                root.Add(rabbitCelebrations);
            if (talkCelebrations.HasElements)
                root.Add(talkCelebrations);

            if (manifest.HelpersOff.Count > 0)
            {
                var off = new List<string>();
                foreach (var kind in manifest.HelpersOff)
                    off.Add(((int)kind).ToString(System.Globalization.CultureInfo.InvariantCulture));
                root.Add(new XElement("helpers", new XAttribute("off", string.Join(" ", off))));
            }

            if (manifest.TalkTyping)
                root.Add(new XElement("talk", new XAttribute("typing", true)));

            if (manifest.PetRoomTheme != NurseryTheme.Sage)
                root.Add(new XElement("rooms", new XAttribute("pet-theme", (int)manifest.PetRoomTheme)));

            var progress = manifest.Progress;
            if (progress.LifetimeStars > 0)
            {
                var inv = System.Globalization.CultureInfo.InvariantCulture;
                var goals = new List<string>();
                foreach (var goal in progress.Goals)
                    goals.Add(((int)goal.Kind).ToString(inv) + ":" + goal.Target.ToString(inv) + ":" + goal.Count.ToString(inv));
                root.Add(new XElement("progress",
                    new XAttribute("stars", progress.Stars),
                    new XAttribute("lifetime", progress.LifetimeStars),
                    new XAttribute("day", progress.Day),
                    new XAttribute("today", progress.CareStarsToday),
                    new XAttribute("bonus", progress.BonusTaken),
                    new XAttribute("goals", string.Join(" ", goals)),
                    progress.PlayStarsToday > 0 ? new XAttribute("play", progress.PlayStarsToday) : null));
            }

            if (manifest.Signatures.Count > 0)
            {
                var signed = new XElement("signatures");
                foreach (var pair in manifest.Signatures)
                    signed.Add(new XElement("signature", new XAttribute("slot", pair.Key), new XAttribute("strokes", pair.Value)));
                root.Add(signed);
            }

            if (manifest.PetJourneys.Count > 0)
            {
                var journeys = new XElement("petjourneys");
                foreach (var pair in manifest.PetJourneys)
                    journeys.Add(new XElement("petjourney", new XAttribute("slot", pair.Key), new XAttribute("adventure", pair.Value.Adventure),
                        new XAttribute("show", pair.Value.Show),
                        new XAttribute("done", string.Join(" ", pair.Value.Celebrated.Select(g => (int)g)))));
                root.Add(journeys);
            }

            if (manifest.Profiles.Count > 0)
            {
                var profiles = new XElement("profiles");
                foreach (var pair in manifest.Profiles)
                {
                    var p = pair.Value;
                    profiles.Add(new XElement("profile", new XAttribute("slot", pair.Key), new XAttribute("sex", (int)p.Sex),
                        new XAttribute("trait", (int)p.Trait), new XAttribute("smarts", p.Points(PetStat.Smarts)),
                        new XAttribute("energy", p.Points(PetStat.Energy)), new XAttribute("charm", p.Points(PetStat.Charm)),
                        new XAttribute("day", p.TrainedDay), new XAttribute("sessions", p.SessionsThatDay),
                        new XAttribute("practice", string.Join(" ", p.Practice.Select(t => (int)t.Key + ":" + t.Value)))));
                }

                root.Add(profiles);
            }

            if (!manifest.Hearts.IsEmpty)
            {
                var hearts = manifest.Hearts;
                var element = new XElement("hearts", new XAttribute("have", hearts.Hearts));
                if (hearts.FilledTo.HasValue)
                    element.Add(new XAttribute("filled", hearts.FilledTo.Value));
                element.Add(new XAttribute("hours", hearts.Hours.ToString("0.####", CultureInfo.InvariantCulture)));
                foreach (var slot in hearts.Levels.Keys.Union(hearts.Jar.Keys).Union(hearts.Gifts.Keys).OrderBy(slot => slot))
                    element.Add(new XElement("pet", new XAttribute("slot", slot), new XAttribute("level", hearts.LevelOf(slot)),
                        new XAttribute("jar", (hearts.Jar.TryGetValue(slot, out var its) ? its : 0).ToString("0.##", CultureInfo.InvariantCulture)),
                        hearts.Gifts.TryGetValue(slot, out var grown) ? new XAttribute("gifts", GiftsText(grown)) : null));
                root.Add(element);
            }

            if (!manifest.Pantry.IsEmpty)
                root.Add(new XElement("pantry", new XAttribute("royal", manifest.Pantry.Royal),
                    manifest.Pantry.Special > 0 ? new XAttribute("special", manifest.Pantry.Special) : null,
                    new XAttribute("bags", string.Join(" ", manifest.Pantry.Receipts)),
                    manifest.Pantry.Foods.OrderBy(pair => pair.Key).Select(pair => new XElement("pet", new XAttribute("slot", pair.Key),
                        new XAttribute("food", (int)pair.Value)))));

            if (!manifest.Crowns.IsEmpty)
                root.Add(new XElement("crowns", new XAttribute("coins", manifest.Crowns.Coins),
                    manifest.Crowns.Pets.OrderBy(pair => pair.Key).Select(pair => new XElement("pet", new XAttribute("slot", pair.Key),
                        new XAttribute("points", pair.Value.Points),
                        pair.Value.Day > 0 ? new XAttribute("day", pair.Value.Day) : null,
                        pair.Value.Day > 0 ? new XAttribute("worth", pair.Value.DayPoints) : null,
                        pair.Value.CoinsFrom.HasValue ? new XAttribute("crowned", pair.Value.CoinsFrom.Value) : null,
                        pair.Value.Seen ? new XAttribute("seen", 1) : null))));

            if (!manifest.Families.IsEmpty)
            {
                var families = manifest.Families;
                var nest = families.Nest;
                root.Add(new XElement("families", new XAttribute("born", families.Born),
                    nest == null ? null : new XElement("nest", new XAttribute("ready", nest.ReadyAt), new XAttribute("breed", (int)nest.Baby.Breed),
                        new XAttribute("coat", (int)nest.Baby.Coat), new XAttribute("sex", (int)nest.Baby.Sex), new XAttribute("trait", (int)nest.Baby.Trait),
                        new XAttribute("gifts", GiftsText(nest.Baby.Gifts)), ParentsOf(nest.Parents)),
                    families.Children.OrderBy(pair => pair.Key).Select(pair => new XElement("child", new XAttribute("slot", pair.Key), ParentsOf(pair.Value))),
                    families.Breaks.OrderBy(pair => pair.Key).Select(pair => new XElement("break", new XAttribute("slot", pair.Key),
                        new XAttribute("until", pair.Value)))));
            }

            if (manifest.Gate != null)
            {
                // A shiny visitor is one in the shiny coat; a friend's treats are the ones still to give.
                var gate = manifest.Gate;
                root.Add(new XElement("gate", new XAttribute("seed", gate.Seed), new XAttribute("count", gate.Count),
                    new XAttribute("sinceshiny", gate.SinceShiny), gate.LastAt.HasValue ? new XAttribute("last", gate.LastAt.Value) : null,
                    gate.Waiting.Select(visitor => new XElement("visitor", new XAttribute("breed", (int)visitor.Breed),
                        new XAttribute("coat", (int)visitor.Coat), new XAttribute("gifts", GiftsText(visitor.Gifts)))),
                    gate.Friends.Select(pair => new XElement("friend", new XAttribute("breed", (int)pair.Key), new XAttribute("met", pair.Value.Met),
                        new XAttribute("best", GiftsText(pair.Value.Best)), new XAttribute("shiny", pair.Value.Shiny ? 1 : 0),
                        new XAttribute("treats", pair.Value.Treats)))));
            }

            if (!manifest.Fame.IsEmpty)
                root.Add(new XElement("fame", new XAttribute("titles", manifest.Fame.Titles),
                    manifest.Fame.Best.Select(pair => new XElement("best", new XAttribute("breed", (int)pair.Key), new XAttribute("power", pair.Value)))));

            if (manifest.Show != null)
            {
                var show = manifest.Show;
                var entry = show.Entry;
                root.Add(new XElement("show", new XAttribute("seed", show.Seed), new XAttribute("ribbons", string.Join(" ", show.Ribbons)),
                    show.Skipped > 0 ? new XAttribute("skipped", show.Skipped) : null,
                    entry == null ? null : new XElement("entry", new XAttribute("week", entry.Week), new XAttribute("from", entry.From),
                        new XAttribute("strength", entry.Strength), new XAttribute("slot", entry.Slot), new XAttribute("name", entry.Name),
                        new XAttribute("breed", (int)entry.Breed), new XAttribute("coat", (int)entry.Coat), new XAttribute("points", string.Join(" ", entry.Points)))));
            }

            if (manifest.Paths.Count > 0)
            {
                var paths = new XElement("paths");
                foreach (var pair in manifest.Paths)
                    paths.Add(new XElement("path", new XAttribute("slot", pair.Key), new XAttribute("kind", (int)pair.Value)));
                root.Add(paths);
            }

            if (manifest.Teens.Count > 0 || manifest.TeenCrush)
            {
                var teens = new XElement("teens", new XAttribute("crush", manifest.TeenCrush));
                foreach (var pair in manifest.Teens)
                    teens.Add(new XElement("teen", new XAttribute("slot", pair.Key), new XAttribute("passion", (int)pair.Value.Passion),
                        new XAttribute("job", pair.Value.Job), new XAttribute("talked", pair.Value.Talked),
                        new XAttribute("dance", pair.Value.Dance),
                        new XAttribute("done", string.Join(" ", pair.Value.Celebrated.Select(g => (int)g)))));
                root.Add(teens);
            }

            if (manifest.SchoolKids.Count > 0)
            {
                var school = new XElement("schoolkids");
                foreach (var pair in manifest.SchoolKids)
                    school.Add(new XElement("schoolkid", new XAttribute("slot", pair.Key), new XAttribute("homework", pair.Value.Homework),
                        new XAttribute("bike", pair.Value.Bike), new XAttribute("show", pair.Value.TalentShow),
                        new XAttribute("madeup", pair.Value.MadeUp),
                        new XAttribute("done", string.Join(" ", pair.Value.Celebrated.Select(g => (int)g)))));
                root.Add(school);
            }

            if (manifest.Kids.Count > 0)
            {
                var kids = new XElement("kids");
                foreach (var pair in manifest.Kids)
                    kids.Add(new XElement("kid", new XAttribute("slot", pair.Key), new XAttribute("school", pair.Value.SchoolDay),
                        new XAttribute("hobby", (int)pair.Value.Hobby), new XAttribute("practice", pair.Value.Practice),
                        new XAttribute("best", pair.Value.BestFriend),
                        new XAttribute("done", string.Join(" ", pair.Value.Celebrated.Select(g => (int)g)))));
                root.Add(kids);
            }

            if (manifest.Friends.Count > 0)
            {
                var friends = new XElement("friends");
                foreach (var pair in manifest.Friends)
                    friends.Add(new XElement("friend", new XAttribute("slot", pair.Slot), new XAttribute("index", pair.Friend.Index),
                        new XAttribute("level", pair.Friend.Level), new XAttribute("day", pair.Friend.LastDay),
                        new XAttribute("made", pair.Friend.MadeUp)));
                root.Add(friends);
            }

            if (manifest.Toddlers.Count > 0)
            {
                var toddlers = new XElement("toddlers");
                foreach (var pair in manifest.Toddlers)
                    toddlers.Add(new XElement("toddler", new XAttribute("slot", pair.Key),
                        new XAttribute("foods", string.Join(" ", pair.Value.Foods.Select(f => (int)f))),
                        new XAttribute("potty", pair.Value.Potty), new XAttribute("friend", pair.Value.Friend),
                        new XAttribute("done", string.Join(" ", pair.Value.Celebrated.Select(g => (int)g)))));
                root.Add(toddlers);
            }

            if (manifest.Traits.Count > 0)
            {
                var traits = new XElement("traits");
                foreach (var pair in manifest.Traits)
                    traits.Add(new XElement("trait", new XAttribute("slot", pair.Key), new XAttribute("day", pair.Value.LastDay),
                        new XAttribute("last", pair.Value.LastId),
                        new XAttribute("points", string.Join(" ", pair.Value.Points.Select(p => (int)p.Key + ":" + p.Value)))));
                root.Add(traits);
            }

            if (manifest.Personalities.Count > 0)
            {
                var minds = new XElement("personalities");
                foreach (var pair in manifest.Personalities)
                    minds.Add(new XElement("personality", new XAttribute("slot", pair.Key), new XAttribute("kind", (int)pair.Value)));
                root.Add(minds);
            }

            if (!manifest.Journey.IsEmpty)
            {
                var journey = manifest.Journey;
                root.Add(new XElement("journey", new XAttribute("counts", string.Join(" ", journey.Counts)),
                    new XAttribute("claimed", string.Join(" ", journey.Claimed)), new XAttribute("day", journey.LastDay),
                    new XAttribute("streak", journey.Streak), new XAttribute("best", journey.Best)));
            }

            if (!manifest.Visits.IsEmpty)
                root.Add(new XElement("visits", new XAttribute("day", manifest.Visits.LastDay),
                    new XAttribute("stamps", manifest.Visits.Stamps), new XAttribute("cards", manifest.Visits.Cards)));

            if (!manifest.Upgrades.IsEmpty)
            {
                var upgrades = manifest.Upgrades;
                root.Add(new XElement("upgrades", new XAttribute("levels", string.Join(" ", upgrades.Levels)),
                    upgrades.Building.HasValue ? new XAttribute("build", (int)upgrades.Building.Value) : null,
                    upgrades.Building.HasValue ? new XAttribute("ready", upgrades.ReadyTicks) : null));
            }

            if (manifest.HomeBuilt > 0)
                root.Add(new XElement("dreamhome", new XAttribute("built", manifest.HomeBuilt)));
            if (manifest.NeighboursMet > 0)
                root.Add(new XElement("neighbours", new XAttribute("met", manifest.NeighboursMet)));

            if (manifest.Wish != null && !manifest.Wish.IsEmpty)
            {
                var wish = manifest.Wish;
                root.Add(new XElement("wish", new XAttribute("seed", wish.Seed), new XAttribute("pulls", wish.Pulls),
                    new XAttribute("super", wish.SinceSuper), new XAttribute("exotic", wish.SinceExotic),
                    new XAttribute("sparkles", wish.Sparkles), new XAttribute("welcome", wish.WelcomeDone ? 1 : 0),
                    new XAttribute("list", string.Join(" ", wish.WishList.Select(b => (int)b))),
                    new XAttribute("freeday", wish.FreeDay), new XAttribute("freebank", wish.FreeBank),
                    wish.Copies.Select(pair => new XElement("pet", new XAttribute("breed", (int)pair.Key), new XAttribute("copies", pair.Value)))));
            }

            if (!manifest.Shelter.IsEmpty)
            {
                var shelter = manifest.Shelter;
                root.Add(new XElement("shelter", new XAttribute("helped", shelter.Helped), new XAttribute("visits", shelter.Visits),
                    new XAttribute("day", shelter.LastDay), new XAttribute("titles", shelter.Titles),
                    shelter.Guest == null ? null : new XElement("guest", new XAttribute("breed", (int)shelter.Guest.Breed),
                        new XAttribute("coat", (int)shelter.Guest.Coat), new XAttribute("name", shelter.Guest.Name),
                        new XAttribute("personality", (int)shelter.Guest.Personality), new XAttribute("story", shelter.Guest.Story)),
                    shelter.Wall.Select(photo => new XElement("photo", new XAttribute("breed", (int)photo.Breed),
                        new XAttribute("coat", (int)photo.Coat), new XAttribute("name", photo.Name)))));
            }

            if (manifest.Drops.Count > 0 || manifest.Palettes.Count > 0)
            {
                var drops = new XElement("drops", new XAttribute("palettes", string.Join(" ", manifest.Palettes.Select(c => (int)c))));
                foreach (var pair in manifest.Drops)
                    drops.Add(new XElement("drop", new XAttribute("slot", pair.Key), new XAttribute("last", pair.Value.LastDropTicks),
                        new XAttribute("count", pair.Value.Count), new XAttribute("streak", pair.Value.Streak),
                        new XAttribute("good", pair.Value.LastGoodDay), new XAttribute("rare", pair.Value.RareWaiting)));
                root.Add(drops);
            }

            if (manifest.Gifts.Count > 0 || manifest.WantsMet.Count > 0)
            {
                var gifts = new XElement("gifts");
                foreach (var pair in manifest.WantsMet)
                    gifts.Add(new XElement("met", new XAttribute("slot", pair.Key), new XAttribute("stretch", pair.Value)));
                foreach (var gift in manifest.Gifts)
                    gifts.Add(new XElement("gift", new XAttribute("slot", gift.Slot), new XAttribute("kind", (int)gift.Gift),
                        new XAttribute("at", gift.At)));
                root.Add(gifts);
            }

            if (manifest.Trims.Count > 0)
            {
                var trims = new XElement("trims");
                foreach (var pair in manifest.Trims)
                    trims.Add(new XElement("trim", new XAttribute("slot", pair.Key), new XAttribute("at", pair.Value)));
                root.Add(trims);
            }

            if (manifest.ShopOwned.Count > 0)
                root.Add(new XElement("shop", new XAttribute("owned", string.Join(" ", manifest.ShopOwned))));

            if (manifest.ReminderMoments.Count > 0 || manifest.TripReminder || manifest.BabyReminder)
            {
                var at = new List<string>();
                foreach (var moment in manifest.ReminderMoments)
                    at.Add(((int)moment).ToString(System.Globalization.CultureInfo.InvariantCulture));
                var reminders = new XElement("reminders", new XAttribute("at", string.Join(" ", at)));
                if (manifest.TripReminder)
                    reminders.Add(new XAttribute("trips", true));
                if (manifest.BabyReminder)
                    reminders.Add(new XAttribute("babies", true));
                root.Add(reminders);
            }

            if (!manifest.Trips.IsEmpty)
                root.Add(EncodeTrips(manifest.Trips));
            if (!manifest.FamilyAlbum.IsEmpty)
                root.Add(EncodeAlbum(manifest.FamilyAlbum));
            if (!manifest.Housemates.IsEmpty)
                root.Add(EncodeHousemates(manifest.Housemates));

            return root.ToString(SaveOptions.DisableFormatting);
        }

        // Stars and the carer level are kept; a goal this build cannot read is dropped (today's goals then refresh
        // tomorrow as usual).
        // An optional whole-number attribute: missing, or a value that does not read as an int, is null (the record using it
        // is then dropped or defaulted, never the whole manifest).
        private static int? OptionalInt(XElement element, string name)
        {
            var text = (string)element.Attribute(name);
            return text != null && int.TryParse(text, System.Globalization.NumberStyles.Integer,
                System.Globalization.CultureInfo.InvariantCulture, out var value) ? value : (int?)null;
        }

        // A number with a fraction; 0 and false when it does not read.
        private static bool Fraction(XElement element, string name, out double value) =>
            double.TryParse((string)element.Attribute(name), NumberStyles.Float, CultureInfo.InvariantCulture, out value);

        private static long? OptionalLong(XElement element, string name) =>
            long.TryParse((string)element.Attribute(name), System.Globalization.NumberStyles.Integer,
                System.Globalization.CultureInfo.InvariantCulture, out var value) ? value : (long?)null;

        // "7 0 10": Smarts, Energy and Charm.
        private static string GiftsText(BirthGifts gifts) => string.Join(" ", gifts.Smarts, gifts.Energy, gifts.Charm);

        private static BirthGifts? GiftsFrom(XElement element, string name)
        {
            var parts = ((string)element.Attribute(name) ?? string.Empty).Split(' ');
            return parts.Length == 3 && int.TryParse(parts[0], out var smarts) && int.TryParse(parts[1], out var energy) &&
                int.TryParse(parts[2], out var charm) ? new BirthGifts(smarts, energy, charm) : (BirthGifts?)null;
        }

        // Whole numbers in a row; one that does not read is 0.
        private static IReadOnlyList<int> NumbersFrom(XElement element, string name) =>
            ((string)element.Attribute(name) ?? string.Empty).Split(' ').Select(part => int.TryParse(part, out var number) ? number : 0).ToList();

        // Whose baby: their names, and the kin's numbers.
        private static object[] ParentsOf(Parents parents) => new object[]
        {
            new XAttribute("mother", parents.Mother), new XAttribute("father", parents.Father), new XAttribute("kin", string.Join(" ", parents.Kin))
        };

        private static Parents ParentsFrom(XElement element) => new Parents((string)element.Attribute("mother"), (string)element.Attribute("father"),
            ((string)element.Attribute("kin") ?? string.Empty).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(text => long.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var id) ? id : 0).Where(id => id > 0).ToList());

        private static PetBreed? BreedFrom(XElement element) =>
            OptionalInt(element, "breed") is int breed && Enum.IsDefined(typeof(PetBreed), breed) ? (PetBreed)breed : (PetBreed?)null;

        private static CarerProgress DecodeProgress(XElement element)
        {
            var goals = new List<DailyGoal>();
            foreach (var part in ((string)Attribute(element, "goals")).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var bits = part.Split(':');
                if (bits.Length == 3 && int.TryParse(bits[0], out var kind) && Enum.IsDefined(typeof(GoalKind), kind) &&
                    int.TryParse(bits[1], out var target) && target > 0 && int.TryParse(bits[2], out var count))
                    goals.Add(new DailyGoal((GoalKind)kind, target, count));
            }

            var stars = (int)Attribute(element, "stars");
            var lifetime = (long)Attribute(element, "lifetime");
            var today = (int)Attribute(element, "today");
            if (stars < 0 || lifetime < 0 || today < 0)
                throw new InvalidDataException("The household's stars can't be negative.");
            // Play stars (optional, newer saves): a missing or bad value is simply none played today.
            var play = int.TryParse((string)element.Attribute("play"), out var played) && played > 0 ? played : 0;
            return new CarerProgress(stars, lifetime, (long)Attribute(element, "day"), today, goals, (bool)Attribute(element, "bonus"), play);
        }

        public static HouseholdManifest Decode(string payload)
        {
            try
            {
                var root = XElement.Parse(payload);
                if (root.Name != "household" || root.Attribute("version") == null)
                    throw new InvalidDataException("The household manifest header is invalid.");

                var version = (int)root.Attribute("version");
                if (version < 1 || version > Version)
                    throw new NotSupportedException($"Household manifest version {version} is unsupported.");

                var companions = new List<HouseholdEntry>();
                foreach (var element in Field(root, "companions").Elements("companion"))
                {
                    var leaving = element.Attribute("leaving");
                    companions.Add(new HouseholdEntry((int)Attribute(element, "slot"),
                        Instant(Attribute(element, "adopted")), leaving != null && (bool)leaving, Kind(element)));
                }

                var celebrations = new List<PendingCelebration>();
                var petCelebrations = root.Element("pet-celebrations")?.Elements("celebration") ?? new XElement[0];
                // A kitten's milestones always come before it grows up, so they are read first, and so are a hamster's.
                foreach (var element in petCelebrations)
                    celebrations.Add(new PendingCelebration((int)Attribute(element, "slot"), Milestone(element)));
                foreach (var element in root.Element("hamster-celebrations")?.Elements("celebration") ?? new XElement[0])
                {
                    var milestone = (CompanionMilestone)(int)Attribute(element, "milestone");
                    if (!IsHamsterMilestone(milestone))
                        throw new InvalidDataException("Only a hamster's milestones wait in hamster-celebrations.");
                    celebrations.Add(new PendingCelebration((int)Attribute(element, "slot"), milestone));
                }
                foreach (var element in root.Element("dog-celebrations")?.Elements("celebration") ?? new XElement[0])
                {
                    var milestone = (CompanionMilestone)(int)Attribute(element, "milestone");
                    if (!IsDogMilestone(milestone))
                        throw new InvalidDataException("Only a dog's milestones wait in dog-celebrations.");
                    celebrations.Add(new PendingCelebration((int)Attribute(element, "slot"), milestone));
                }
                foreach (var element in root.Element("fish-celebrations")?.Elements("celebration") ?? new XElement[0])
                {
                    var milestone = (CompanionMilestone)(int)Attribute(element, "milestone");
                    if (!IsFishMilestone(milestone))
                        throw new InvalidDataException("Only a fish's milestones wait in fish-celebrations.");
                    celebrations.Add(new PendingCelebration((int)Attribute(element, "slot"), milestone));
                }
                foreach (var element in root.Element("rabbit-celebrations")?.Elements("celebration") ?? new XElement[0])
                {
                    var milestone = (CompanionMilestone)(int)Attribute(element, "milestone");
                    if (!IsRabbitMilestone(milestone))
                        throw new InvalidDataException("Only a rabbit's milestones wait in rabbit-celebrations.");
                    celebrations.Add(new PendingCelebration((int)Attribute(element, "slot"), milestone));
                }
                foreach (var element in Field(root, "celebrations").Elements("celebration"))
                    celebrations.Add(new PendingCelebration((int)Attribute(element, "slot"), Milestone(element)));
                foreach (var element in root.Element("talk-celebrations")?.Elements("celebration") ?? new XElement[0])
                {
                    var milestone = (CompanionMilestone)(int)Attribute(element, "milestone");
                    if (milestone != CompanionMilestone.FirstWords)
                        throw new InvalidDataException("Only First words wait in talk-celebrations.");
                    celebrations.Add(new PendingCelebration((int)Attribute(element, "slot"), milestone));
                }

                var keepsakes = new List<Keepsake>();
                foreach (var element in Field(root, "keepsakes").Elements("keepsake"))
                    keepsakes.Add(Kind(element) == CompanionKind.Pet ? DecodePetKeepsake(element) : DecodeBabyKeepsake(element));

                var species = new List<SpeciesRecord>();
                var pets = root.Element("pets");
                if (pets != null)
                {
                    foreach (var element in pets.Elements("species"))
                        species.Add(DecodeSpecies(element));
                }

                var manifest = new HouseholdManifest(companions, (int)Attribute(root, "active"), celebrations, keepsakes, species);
                var talk = root.Element("talk");
                if (talk != null && (bool)Attribute(talk, "typing"))
                    manifest = manifest.WithTalkTyping(true);
                var progress = root.Element("progress");
                if (progress != null)
                    manifest = manifest.WithProgress(DecodeProgress(progress));
                var signed = root.Element("signatures");
                if (signed != null)
                {
                    // A signature that does not read is dropped; the certificate then shows no signature.
                    var signatures = new Dictionary<int, string>();
                    foreach (var element in signed.Elements("signature"))
                    {
                        var slot = OptionalInt(element, "slot");
                        var strokes = (string)element.Attribute("strokes");
                        if (slot.HasValue && HouseholdManifest.IsSignature(strokes))
                            signatures[slot.Value] = strokes;
                    }

                    manifest = manifest.WithSignatures(signatures);
                }
                var journeysElement = root.Element("petjourneys");
                if (journeysElement != null)
                {
                    // A record that does not read starts again; goals a newer build added are dropped.
                    var journeys = new Dictionary<int, PetJourneyRecord>();
                    foreach (var element in journeysElement.Elements("petjourney"))
                    {
                        var slot = OptionalInt(element, "slot");
                        bool adventure, show;
                        if (!slot.HasValue || !bool.TryParse((string)element.Attribute("adventure"), out adventure) ||
                            !bool.TryParse((string)element.Attribute("show"), out show))
                            continue;
                        var done = Numbers((string)element.Attribute("done")).Where(n => Enum.IsDefined(typeof(PetJourneyGoal), n))
                            .Select(n => (PetJourneyGoal)n);
                        journeys[slot.Value] = new PetJourneyRecord(adventure, show, done);
                    }

                    manifest = manifest.WithPetJourneys(journeys);
                }

                var profilesElement = root.Element("profiles");
                if (profilesElement != null)
                {
                    // A profile that does not read is dropped: the pet goes back to the one it was born with.
                    var profiles = new Dictionary<int, PetProfile>();
                    foreach (var element in profilesElement.Elements("profile"))
                    {
                        var slot = OptionalInt(element, "slot");
                        var sex = OptionalInt(element, "sex");
                        var trait = OptionalInt(element, "trait");
                        var smarts = OptionalInt(element, "smarts");
                        var energy = OptionalInt(element, "energy");
                        var charm = OptionalInt(element, "charm");
                        var sessions = OptionalInt(element, "sessions");
                        if (!slot.HasValue || !sex.HasValue || !Enum.IsDefined(typeof(PetSex), sex.Value) || !trait.HasValue ||
                            !Enum.IsDefined(typeof(Trait), trait.Value) || !smarts.HasValue || !energy.HasValue || !charm.HasValue ||
                            !long.TryParse((string)element.Attribute("day"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var day))
                            continue;
                        var practice = new Dictionary<PetTrick, int>();
                        foreach (var part in ((string)element.Attribute("practice") ?? string.Empty).Split(' '))
                        {
                            var bits = part.Split(':');
                            if (bits.Length == 2 && int.TryParse(bits[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var id) &&
                                int.TryParse(bits[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var steps) &&
                                Enum.IsDefined(typeof(PetTrick), id))
                                practice[(PetTrick)id] = steps;
                        }

                        profiles[slot.Value] = new PetProfile((PetSex)sex.Value, (Trait)trait.Value, smarts.Value, energy.Value,
                            charm.Value, practice, day, sessions ?? 0);
                    }

                    manifest = manifest.WithProfiles(profiles);
                }

                var heartsElement = root.Element("hearts");
                if (heartsElement != null)
                {
                    // Each part that does not read starts again, and leaves the others as they were.
                    var levels = new Dictionary<int, int>();
                    var jar = new Dictionary<int, double>();
                    var grown = new Dictionary<int, BirthGifts>();
                    foreach (var element in heartsElement.Elements("pet"))
                    {
                        var slot = OptionalInt(element, "slot");
                        if (!slot.HasValue)
                            continue;
                        levels[slot.Value] = OptionalInt(element, "level") ?? 1;
                        if (Fraction(element, "jar", out var its))
                            jar[slot.Value] = its;
                        if (GiftsFrom(element, "gifts") is BirthGifts gifts)
                            grown[slot.Value] = gifts;
                    }

                    Fraction(heartsElement, "hours", out var hours);
                    manifest = manifest.WithHearts(new HeartRecord(OptionalLong(heartsElement, "have") ?? HeartRecord.Welcome,
                        OptionalLong(heartsElement, "filled"), hours, levels, jar, grown));
                }

                var pantryElement = root.Element("pantry");
                if (pantryElement != null)
                {
                    var foods = new Dictionary<int, PetFood>();
                    foreach (var element in pantryElement.Elements("pet"))
                    {
                        if (OptionalInt(element, "slot") is int slot && OptionalInt(element, "food") is int food)
                            foods[slot] = (PetFood)food;
                    }

                    manifest = manifest.WithPantry(new Pantry(OptionalInt(pantryElement, "special") ?? 0, OptionalInt(pantryElement, "royal") ?? 0,
                        ((string)pantryElement.Attribute("bags") ?? string.Empty).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries), foods));
                }

                // A pet without an entry starts from the days it has been cared for (HouseholdSession.Crowns).
                var crownsElement = root.Element("crowns");
                if (crownsElement != null)
                {
                    var crowned = new Dictionary<int, PetCrown>();
                    foreach (var element in crownsElement.Elements("pet"))
                    {
                        if (OptionalInt(element, "slot") is int slot && OptionalInt(element, "points") is int points)
                            crowned[slot] = new PetCrown(points, OptionalInt(element, "day") ?? 0, OptionalInt(element, "worth") ?? 0,
                                OptionalLong(element, "crowned"), OptionalInt(element, "seen") == 1);
                    }

                    manifest = manifest.WithCrowns(new CrownRecord(OptionalInt(crownsElement, "coins") ?? 0, crowned));
                }

                // The families: a baby of a breed or coat this build doesn't know can't come, so its nest is dropped.
                var familiesElement = root.Element("families");
                if (familiesElement != null)
                {
                    Nest nest = null;
                    if (familiesElement.Element("nest") is XElement its && OptionalLong(its, "ready") is long ready && BreedFrom(its) is PetBreed breed &&
                        OptionalInt(its, "coat") is int coat && Enum.IsDefined(typeof(PetCoat), coat) && OptionalInt(its, "sex") is int sex &&
                        Enum.IsDefined(typeof(PetSex), sex) && OptionalInt(its, "trait") is int trait && Enum.IsDefined(typeof(Trait), trait))
                        nest = new Nest(new Newborn(breed, (PetCoat)coat, (PetSex)sex, (Trait)trait, GiftsFrom(its, "gifts") ?? default), ParentsFrom(its), ready);
                    var children = new Dictionary<int, Parents>();
                    foreach (var element in familiesElement.Elements("child"))
                    {
                        if (OptionalInt(element, "slot") is int slot)
                            children[slot] = ParentsFrom(element);
                    }

                    var breaks = new Dictionary<int, long>();
                    foreach (var element in familiesElement.Elements("break"))
                    {
                        if (OptionalInt(element, "slot") is int slot && OptionalLong(element, "until") is long until)
                            breaks[slot] = until;
                    }

                    manifest = manifest.WithFamilies(new FamilyRecord(OptionalInt(familiesElement, "born") ?? 0, nest, children, breaks));
                }

                // The gate: a visitor or friend of a breed this build doesn't know is dropped, and one without a seed is a new gate.
                var gateElement = root.Element("gate");
                if (gateElement != null && ulong.TryParse((string)gateElement.Attribute("seed"), NumberStyles.None, CultureInfo.InvariantCulture,
                        out var gateSeed))
                {
                    var waiting = new List<GateVisitor>();
                    foreach (var element in gateElement.Elements("visitor"))
                    {
                        if (BreedFrom(element) is PetBreed breed && OptionalInt(element, "coat") is int coat && Enum.IsDefined(typeof(PetCoat), coat))
                            waiting.Add(new GateVisitor(breed, (PetCoat)coat, GiftsFrom(element, "gifts") ?? default));
                    }

                    var friends = new Dictionary<PetBreed, GateFriend>();
                    foreach (var element in gateElement.Elements("friend"))
                    {
                        if (BreedFrom(element) is PetBreed breed)
                            friends[breed] = new GateFriend(OptionalInt(element, "met") ?? 1, GiftsFrom(element, "best") ?? default,
                                OptionalInt(element, "shiny") == 1, OptionalInt(element, "treats") ?? 0);
                    }

                    manifest = manifest.WithGate(new GateRecord(gateSeed, OptionalLong(gateElement, "count") ?? 0,
                        OptionalInt(gateElement, "sinceshiny") ?? 0, OptionalLong(gateElement, "last"), waiting, friends));
                }

                // The fame: a breed this build doesn't know is dropped; the pets at home count again anyway.
                var fameElement = root.Element("fame");
                if (fameElement != null)
                {
                    var best = new Dictionary<PetBreed, int>();
                    foreach (var element in fameElement.Elements("best"))
                    {
                        if (BreedFrom(element) is PetBreed breed)
                            best[breed] = OptionalInt(element, "power") ?? 0;
                    }

                    manifest = manifest.WithFame(new FameRecord(best, OptionalInt(fameElement, "titles") ?? 0));
                }

                // The show: an entry that does not read is dropped, the ribbons stay; without a seed it is a new one.
                var showElement = root.Element("show");
                if (showElement != null && ulong.TryParse((string)showElement.Attribute("seed"), NumberStyles.None, CultureInfo.InvariantCulture,
                        out var showSeed))
                {
                    ShowEntry entry = null;
                    if (showElement.Element("entry") is XElement its && OptionalInt(its, "week") is int week && OptionalInt(its, "slot") is int slot &&
                        BreedFrom(its) is PetBreed breed && NumbersFrom(its, "points") is IReadOnlyList<int> points && points.Any(count => count > 0))
                    {
                        var coat = OptionalInt(its, "coat") ?? -1;
                        entry = new ShowEntry(week, OptionalInt(its, "from") ?? 0, OptionalInt(its, "strength") ?? 0, slot, (string)its.Attribute("name"), breed,
                            Enum.IsDefined(typeof(PetCoat), coat) ? (PetCoat)coat : PetCatalog.Default.Get(breed).DefaultCoat, points);
                    }

                    manifest = manifest.WithShow(new ShowRecord(showSeed, entry, NumbersFrom(showElement, "ribbons"), OptionalInt(showElement, "skipped") ?? 0));
                }

                var pathsElement = root.Element("paths");
                if (pathsElement != null)
                {
                    // A path that does not read (or one a newer build added) is dropped; the graduation comes again.
                    var paths = new Dictionary<int, LifePath>();
                    foreach (var element in pathsElement.Elements("path"))
                    {
                        var slot = OptionalInt(element, "slot");
                        var kind = OptionalInt(element, "kind");
                        if (slot.HasValue && kind.HasValue && Enum.IsDefined(typeof(LifePath), kind.Value))
                            paths[slot.Value] = (LifePath)kind.Value;
                    }

                    manifest = manifest.WithPaths(paths);
                }

                var teensElement = root.Element("teens");
                if (teensElement != null)
                {
                    // A record that does not read starts again; the crush storyline stays off unless it reads as on.
                    var teens = new Dictionary<int, TeenRecord>();
                    foreach (var element in teensElement.Elements("teen"))
                    {
                        var slot = OptionalInt(element, "slot");
                        var passion = OptionalInt(element, "passion");
                        bool job, talked, dance;
                        if (!slot.HasValue || !passion.HasValue || !bool.TryParse((string)element.Attribute("job"), out job) ||
                            !bool.TryParse((string)element.Attribute("talked"), out talked) ||
                            !bool.TryParse((string)element.Attribute("dance"), out dance))
                            continue;
                        var done = Numbers((string)element.Attribute("done")).Where(n => Enum.IsDefined(typeof(TeenGoal), n)).Select(n => (TeenGoal)n);
                        teens[slot.Value] = new TeenRecord(Enum.IsDefined(typeof(Passion), passion.Value) ? (Passion)passion.Value : Passion.None,
                            job, talked, dance, done);
                    }

                    bool crush;
                    manifest = manifest.WithTeens(teens, bool.TryParse((string)teensElement.Attribute("crush"), out crush) && crush);
                }

                var schoolElement = root.Element("schoolkids");
                if (schoolElement != null)
                {
                    // A record that does not read starts again; goals a newer build added are dropped.
                    var school = new Dictionary<int, SchoolRecord>();
                    foreach (var element in schoolElement.Elements("schoolkid"))
                    {
                        var slot = OptionalInt(element, "slot");
                        var homework = OptionalInt(element, "homework");
                        bool bike, show, madeUp;
                        if (!slot.HasValue || !homework.HasValue || !bool.TryParse((string)element.Attribute("bike"), out bike) ||
                            !bool.TryParse((string)element.Attribute("show"), out show) ||
                            !bool.TryParse((string)element.Attribute("madeup"), out madeUp))
                            continue;
                        var done = Numbers((string)element.Attribute("done")).Where(n => Enum.IsDefined(typeof(SchoolGoal), n)).Select(n => (SchoolGoal)n);
                        school[slot.Value] = new SchoolRecord(homework.Value, bike, show, madeUp, done);
                    }

                    manifest = manifest.WithSchoolKids(school);
                }

                var kidsElement = root.Element("kids");
                if (kidsElement != null)
                {
                    // A record that does not read starts again; goals a newer build added are dropped.
                    var kids = new Dictionary<int, KidRecord>();
                    foreach (var element in kidsElement.Elements("kid"))
                    {
                        var slot = OptionalInt(element, "slot");
                        var hobby = OptionalInt(element, "hobby");
                        var practice = OptionalInt(element, "practice");
                        bool school, best;
                        if (!slot.HasValue || !hobby.HasValue || !practice.HasValue ||
                            !bool.TryParse((string)element.Attribute("school"), out school) ||
                            !bool.TryParse((string)element.Attribute("best"), out best))
                            continue;
                        var done = Numbers((string)element.Attribute("done")).Where(n => Enum.IsDefined(typeof(KidGoal), n)).Select(n => (KidGoal)n);
                        kids[slot.Value] = new KidRecord(school, Enum.IsDefined(typeof(Hobby), hobby.Value) ? (Hobby)hobby.Value : Hobby.None,
                            practice.Value, best, done);
                    }

                    manifest = manifest.WithKids(kids);
                }

                var friendsElement = root.Element("friends");
                if (friendsElement != null)
                {
                    // A friend that does not read is dropped (they meet again at the next playdate).
                    var friends = new List<SlotFriend>();
                    foreach (var element in friendsElement.Elements("friend"))
                    {
                        var slot = OptionalInt(element, "slot");
                        var index = OptionalInt(element, "index");
                        var level = OptionalInt(element, "level");
                        var made = OptionalInt(element, "made");
                        long day;
                        if (slot.HasValue && index.HasValue && index.Value >= 0 && index.Value < BAIby.Simulation.Pets.Friends.PerCompanion &&
                            level.HasValue && made.HasValue &&
                            long.TryParse((string)element.Attribute("day"), System.Globalization.NumberStyles.Integer,
                                System.Globalization.CultureInfo.InvariantCulture, out day))
                            friends.Add(new SlotFriend(slot.Value, new FriendRecord(index.Value, level.Value, day, made.Value)));
                    }

                    manifest = manifest.WithFriends(friends);
                }

                var toddlersElement = root.Element("toddlers");
                if (toddlersElement != null)
                {
                    // A record that does not read starts again; foods and goals a newer build added are dropped.
                    var toddlers = new Dictionary<int, ToddlerRecord>();
                    foreach (var element in toddlersElement.Elements("toddler"))
                    {
                        var slot = OptionalInt(element, "slot");
                        int potty;
                        bool friend;
                        if (!slot.HasValue || !int.TryParse((string)element.Attribute("potty"), System.Globalization.NumberStyles.None,
                                System.Globalization.CultureInfo.InvariantCulture, out potty) ||
                            !bool.TryParse((string)element.Attribute("friend"), out friend))
                            continue;
                        var foods = Numbers((string)element.Attribute("foods")).Where(n => Enum.IsDefined(typeof(Food), n)).Select(n => (Food)n);
                        var done = Numbers((string)element.Attribute("done")).Where(n => Enum.IsDefined(typeof(ToddlerGoal), n)).Select(n => (ToddlerGoal)n);
                        toddlers[slot.Value] = new ToddlerRecord(foods, potty, friend, done);
                    }

                    manifest = manifest.WithToddlers(toddlers);
                }

                var traitsElement = root.Element("traits");
                if (traitsElement != null)
                {
                    // A record that does not read starts again; a trait a newer build added is dropped.
                    var traits = new Dictionary<int, TraitRecord>();
                    foreach (var element in traitsElement.Elements("trait"))
                    {
                        var slot = OptionalInt(element, "slot");
                        long day;
                        if (!slot.HasValue || !long.TryParse((string)element.Attribute("day"), System.Globalization.NumberStyles.Integer,
                                System.Globalization.CultureInfo.InvariantCulture, out day))
                            continue;
                        var points = new Dictionary<Trait, int>();
                        foreach (var token in ((string)element.Attribute("points") ?? string.Empty).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
                        {
                            var parts = token.Split(':');
                            if (parts.Length == 2 && int.TryParse(parts[0], System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var kind) &&
                                int.TryParse(parts[1], System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var n) &&
                                Enum.IsDefined(typeof(Trait), kind))
                                points[(Trait)kind] = n;
                        }

                        traits[slot.Value] = new TraitRecord(day, (string)element.Attribute("last"), points);
                    }

                    manifest = manifest.WithTraits(traits);
                }

                var minds = root.Element("personalities");
                if (minds != null)
                {
                    // A personality that does not read (or one a newer build added) falls back to the breed's leaning.
                    var personalities = new Dictionary<int, Personality>();
                    foreach (var element in minds.Elements("personality"))
                    {
                        var slot = OptionalInt(element, "slot");
                        var kind = OptionalInt(element, "kind");
                        if (slot.HasValue && kind.HasValue && Enum.IsDefined(typeof(Personality), kind.Value))
                            personalities[slot.Value] = (Personality)kind.Value;
                    }

                    manifest = manifest.WithPersonalities(personalities);
                }

                var dropped = root.Element("drops");
                if (dropped != null)
                {
                    // A drop that does not read starts again; a palette a newer build added is dropped.
                    var drops = new Dictionary<int, DropRecord>();
                    foreach (var element in dropped.Elements("drop"))
                    {
                        var slot = OptionalInt(element, "slot");
                        long last, good;
                        int count, streak;
                        bool rare;
                        var n = System.Globalization.NumberStyles.Integer;
                        var c = System.Globalization.CultureInfo.InvariantCulture;
                        if (slot.HasValue && long.TryParse((string)element.Attribute("last"), n, c, out last) && last > 0 &&
                            int.TryParse((string)element.Attribute("count"), n, c, out count) &&
                            int.TryParse((string)element.Attribute("streak"), n, c, out streak) &&
                            long.TryParse((string)element.Attribute("good"), n, c, out good) &&
                            bool.TryParse((string)element.Attribute("rare"), out rare))
                            drops[slot.Value] = new DropRecord(last, count, streak, good, rare);
                    }

                    var palettes = new List<PetCoat>();
                    foreach (var token in ((string)dropped.Attribute("palettes") ?? string.Empty).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        if (int.TryParse(token, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var id) &&
                            Enum.IsDefined(typeof(PetCoat), id) && BAIby.Simulation.Pets.Drops.IsPaletteCoat((PetCoat)id))
                            palettes.Add((PetCoat)id);
                    }

                    manifest = manifest.WithDrops(drops, palettes);
                }

                // The journey: numbers that do not read count as none; badges a newer build added are ignored.
                var travelled = root.Element("journey");
                if (travelled != null)
                {
                    var inv = System.Globalization.CultureInfo.InvariantCulture;
                    long[] Longs(string name) => ((string)travelled.Attribute(name) ?? string.Empty)
                        .Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)
                        .Select(t => long.TryParse(t, System.Globalization.NumberStyles.None, inv, out var v) ? v : 0).ToArray();
                    var counts = Longs("counts");
                    var claimed = Longs("claimed").Select(v => (int)Math.Min(v, int.MaxValue)).ToArray();
                    long.TryParse((string)travelled.Attribute("day"), System.Globalization.NumberStyles.Integer, inv, out var lastDay);
                    int.TryParse((string)travelled.Attribute("streak"), System.Globalization.NumberStyles.None, inv, out var streak);
                    int.TryParse((string)travelled.Attribute("best"), System.Globalization.NumberStyles.None, inv, out var best);
                    manifest = manifest.WithJourney(new JourneyRecord(counts, claimed,
                        travelled.Attribute("day") != null && lastDay != 0 ? lastDay : long.MinValue, streak, best));
                }

                // The hello-gift card: numbers that do not read count as a fresh card.
                var visited = root.Element("visits");
                if (visited != null)
                {
                    var inv = System.Globalization.CultureInfo.InvariantCulture;
                    var dayRead = long.TryParse((string)visited.Attribute("day"), System.Globalization.NumberStyles.Integer, inv, out var visitDay);
                    int.TryParse((string)visited.Attribute("stamps"), System.Globalization.NumberStyles.None, inv, out var stamps);
                    int.TryParse((string)visited.Attribute("cards"), System.Globalization.NumberStyles.None, inv, out var cards);
                    manifest = manifest.WithVisits(new VisitCard(dayRead ? visitDay : long.MinValue, stamps, cards));
                }

                // Upgrades: levels this build does not know are ignored; a build that does not read is dropped.
                var upgraded = root.Element("upgrades");
                if (upgraded != null)
                {
                    var levels = new List<int>();
                    foreach (var token in ((string)upgraded.Attribute("levels") ?? string.Empty).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
                        levels.Add(int.TryParse(token, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var level) ? level : 0);
                    UpgradeItem? building = null;
                    long ready = 0;
                    if (int.TryParse((string)upgraded.Attribute("build"), out var item) && Enum.IsDefined(typeof(UpgradeItem), item) &&
                        long.TryParse((string)upgraded.Attribute("ready"), out ready) && ready > 0)
                        building = (UpgradeItem)item;
                    manifest = manifest.WithUpgrades(new UpgradeRecord(levels, building, ready));
                }

                // The dream home: a count that does not read is none; areas a newer build added are kept to these.
                if (int.TryParse((string)root.Element("dreamhome")?.Attribute("built"), System.Globalization.NumberStyles.None,
                        System.Globalization.CultureInfo.InvariantCulture, out var homeBuilt))
                    manifest = manifest.WithHomeBuilt(homeBuilt);
                // The neighbourhood cats met: a mask that does not read is none; cats a newer build added are dropped.
                if (int.TryParse((string)root.Element("neighbours")?.Attribute("met"), System.Globalization.NumberStyles.None,
                        System.Globalization.CultureInfo.InvariantCulture, out var neighboursMet))
                    manifest = manifest.WithNeighboursMet(neighboursMet);

                // Pet Wish: a record without a seed that reads is not used (a fresh one starts); numbers that do not read count as
                // none, and breeds this build does not know, or that are not Wish breeds, are dropped.
                var wished = root.Element("wish");
                if (wished != null && ulong.TryParse((string)wished.Attribute("seed"), System.Globalization.NumberStyles.None,
                        System.Globalization.CultureInfo.InvariantCulture, out var wishSeed))
                {
                    int WishNumber(string name) => int.TryParse((string)wished.Attribute(name), System.Globalization.NumberStyles.None,
                        System.Globalization.CultureInfo.InvariantCulture, out var value) ? value : 0;
                    var pulls = long.TryParse((string)wished.Attribute("pulls"), System.Globalization.NumberStyles.None,
                        System.Globalization.CultureInfo.InvariantCulture, out var pulled) ? pulled : 0;
                    var copies = new Dictionary<PetBreed, int>();
                    foreach (var pet in wished.Elements("pet"))
                    {
                        if (int.TryParse((string)pet.Attribute("breed"), out var breed) && Enum.IsDefined(typeof(PetBreed), breed) &&
                            int.TryParse((string)pet.Attribute("copies"), System.Globalization.NumberStyles.None,
                                System.Globalization.CultureInfo.InvariantCulture, out var count))
                            copies[(PetBreed)breed] = count;
                    }

                    var list = new List<PetBreed>();
                    foreach (var part in ((string)wished.Attribute("list") ?? string.Empty).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        if (int.TryParse(part, out var breed) && Enum.IsDefined(typeof(PetBreed), breed))
                            list.Add((PetBreed)breed);
                    }

                    manifest = manifest.WithWish(WishRecord.Restore(wishSeed, pulls, WishNumber("super"), WishNumber("exotic"), copies,
                        WishNumber("sparkles"), list, WishNumber("welcome") == 1,
                        long.TryParse((string)wished.Attribute("freeday"), System.Globalization.NumberStyles.None,
                            System.Globalization.CultureInfo.InvariantCulture, out var freeDay) ? freeDay : 0,
                        WishNumber("freebank")));
                }

                // Volunteering: numbers that do not read count as none; a photo or a guest of a breed this build does not know is dropped.
                var sheltered = root.Element("shelter");
                if (sheltered != null)
                {
                    int Number(string name) => int.TryParse((string)sheltered.Attribute(name), System.Globalization.NumberStyles.None,
                        System.Globalization.CultureInfo.InvariantCulture, out var value) ? value : 0;
                    var photos = new List<ShelterPhoto>();
                    foreach (var photo in sheltered.Elements("photo"))
                    {
                        if (int.TryParse((string)photo.Attribute("breed"), out var breed) && Enum.IsDefined(typeof(PetBreed), breed) &&
                            int.TryParse((string)photo.Attribute("coat"), out var coat) && Enum.IsDefined(typeof(PetCoat), coat))
                            photos.Add(new ShelterPhoto((PetBreed)breed, (PetCoat)coat, (string)photo.Attribute("name")));
                    }

                    var day = long.TryParse((string)sheltered.Attribute("day"), System.Globalization.NumberStyles.AllowLeadingSign,
                        System.Globalization.CultureInfo.InvariantCulture, out var visitDay) ? visitDay : long.MinValue;
                    RescueCandidate staying = null;
                    var guest = sheltered.Element("guest");
                    if (guest != null && int.TryParse((string)guest.Attribute("breed"), out var guestBreed) && Enum.IsDefined(typeof(PetBreed), guestBreed) &&
                        int.TryParse((string)guest.Attribute("coat"), out var guestCoat) && Enum.IsDefined(typeof(PetCoat), guestCoat) &&
                        int.TryParse((string)guest.Attribute("personality"), out var guestNature) && Enum.IsDefined(typeof(Personality), guestNature) &&
                        !string.IsNullOrWhiteSpace((string)guest.Attribute("name")))
                        staying = new RescueCandidate((PetBreed)guestBreed, (PetCoat)guestCoat, (string)guest.Attribute("name"),
                            (Personality)guestNature, (string)guest.Attribute("story") ?? string.Empty);
                    manifest = manifest.WithShelter(new ShelterRecord(Number("helped"), Number("visits"), day, photos, Number("titles"), staying));
                }

                var given = root.Element("gifts");
                if (given != null)
                {
                    // A gift or met want that does not read (or a gift a newer build added) is dropped.
                    var met = new Dictionary<int, long>();
                    foreach (var element in given.Elements("met"))
                    {
                        var slot = OptionalInt(element, "slot");
                        long stretch;
                        if (slot.HasValue && long.TryParse((string)element.Attribute("stretch"), System.Globalization.NumberStyles.None,
                                System.Globalization.CultureInfo.InvariantCulture, out stretch))
                            met[slot.Value] = stretch;
                    }

                    var gifts = new List<GiftRecord>();
                    foreach (var element in given.Elements("gift"))
                    {
                        var slot = OptionalInt(element, "slot");
                        var kind = OptionalInt(element, "kind");
                        long at;
                        if (slot.HasValue && kind.HasValue && Enum.IsDefined(typeof(PetGift), kind.Value) &&
                            long.TryParse((string)element.Attribute("at"), System.Globalization.NumberStyles.None,
                                System.Globalization.CultureInfo.InvariantCulture, out at))
                            gifts.Add(new GiftRecord(slot.Value, (PetGift)kind.Value, at));
                    }

                    manifest = manifest.WithGifts(gifts, met);
                }

                var trimmed = root.Element("trims");
                if (trimmed != null)
                {
                    // A trim that does not read is dropped; that coat then counts from adoption.
                    var trims = new Dictionary<int, long>();
                    foreach (var element in trimmed.Elements("trim"))
                    {
                        var slot = OptionalInt(element, "slot");
                        long at;
                        if (slot.HasValue && long.TryParse((string)element.Attribute("at"), System.Globalization.NumberStyles.None,
                                System.Globalization.CultureInfo.InvariantCulture, out at))
                            trims[slot.Value] = at;
                    }

                    manifest = manifest.WithTrims(trims);
                }
                var shop = root.Element("shop");
                if (shop != null)
                {
                    // An item a newer build added is kept, so the purchase survives this build rewriting the manifest.
                    manifest = manifest.WithShopOwned(((string)Attribute(shop, "owned"))
                        .Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries));
                }
                var reminders = root.Element("reminders");
                if (reminders != null)
                {
                    // A moment this build cannot offer is dropped, so the reminders simply stay quieter.
                    var moments = new List<CareMoment>();
                    foreach (var part in ((string)Attribute(reminders, "at")).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        if (int.TryParse(part, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture,
                            out var value) && Enum.IsDefined(typeof(CareMoment), value))
                            moments.Add((CareMoment)value);
                    }
                    manifest = manifest.WithReminderMoments(moments);
                    if (bool.TryParse((string)reminders.Attribute("trips"), out var trips) && trips)
                        manifest = manifest.WithTripReminder(true);
                    if (bool.TryParse((string)reminders.Attribute("babies"), out var babies) && babies)
                        manifest = manifest.WithBabyReminder(true);
                }
                var travels = root.Element("trips");
                if (travels != null)
                    manifest = manifest.WithTrips(DecodeTrips(travels));
                var pictures = root.Element("family-photos");
                if (pictures != null)
                    manifest = manifest.WithFamilyAlbum(DecodeAlbum(pictures));
                var housemates = root.Element("housemates");
                if (housemates != null)
                    manifest = manifest.WithHousemates(DecodeHousemates(housemates));
                var rooms = root.Element("rooms");
                if (rooms != null)
                {
                    // A theme a newer build added shows Sage here, and is kept only until this build rewrites the manifest.
                    var theme = (NurseryTheme)(int)Attribute(rooms, "pet-theme");
                    manifest = manifest.WithPetRoomTheme(Enum.IsDefined(typeof(NurseryTheme), theme) ? theme : NurseryTheme.Sage);
                }
                var helpers = root.Element("helpers");
                if (helpers == null)
                    return manifest;

                var off = new List<HelperKind>();
                foreach (var part in ((string)Attribute(helpers, "off")).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    // A helper a newer build added, or a value that does not read, is left out here; this build cannot switch it.
                    if (int.TryParse(part, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var id) &&
                        Enum.IsDefined(typeof(HelperKind), id))
                        off.Add((HelperKind)id);
                }

                return manifest.WithHelpersOff(off);
            }
            // Undefined IDs, duplicate slots and out-of-range values throw ArgumentException subclasses.
            catch (Exception exception) when (exception is XmlException || exception is FormatException ||
                exception is ArgumentException || exception is OverflowException)
            {
                throw new InvalidDataException("The household manifest contains invalid data.", exception);
            }
        }

        private static XElement EncodeBabyKeepsake(Keepsake keepsake) =>
            new XElement("keepsake",
                new XAttribute("name", keepsake.Name),
                new XAttribute("adopted", keepsake.AdoptedAt.UtcDateTime.Ticks),
                new XAttribute("farewell", keepsake.FarewellAt.UtcDateTime.Ticks),
                new XAttribute("age", keepsake.Age.Ticks),
                new XAttribute("stage", (int)keepsake.Stage),
                new XAttribute("skin", (int)keepsake.Appearance.SkinTone),
                new XAttribute("hair-color", (int)keepsake.Appearance.HairColor),
                new XAttribute("hair-style", (int)keepsake.Appearance.HairStyle),
                new XAttribute("outfit", (int)keepsake.Appearance.Outfit),
                new XAttribute("headwear", (int)keepsake.Appearance.Headwear));

        // Pet trips: the trip under way, the places visited and how well their friends know the home, the postcards (each
        // with the pet on it as it was that day) and the pets' passports.
        private static XElement EncodeTrips(TripBook book)
        {
            var element = new XElement("trips", new XAttribute("dry", book.Dry), new XAttribute("gifts", book.GiftsSeen));
            if (book.LastVisitDay > 0)
                element.Add(new XAttribute("visit", book.LastVisitDay));
            var trip = book.Current;
            if (trip != null)
                element.Add(new XElement("out", new XAttribute("slot", trip.Slot), new XAttribute("snack", (int)trip.Snack),
                    new XAttribute("toy", (int)trip.Toy), new XAttribute("gift", (int)trip.Gift),
                    new XAttribute("packed", trip.PackedAt), new XAttribute("leaves", trip.Leaves), new XAttribute("home", trip.Home),
                    new XAttribute("picked", (int)(trip.Picked ?? 0)), new XAttribute("left", trip.Left), new XAttribute("back", trip.IsHome)));
            foreach (var stop in PetTrips.Stops)
            {
                if (book.Knows(stop.Place))
                    element.Add(new XElement("place", new XAttribute("id", (int)stop.Place),
                        new XAttribute("visits", book.TripsTo(stop.Place)), new XAttribute("hearts", book.HeartsOf(stop.Place))));
            }

            foreach (var card in book.Postcards)
            {
                element.Add(new XElement("card", new XAttribute("place", (int)card.Place), new XAttribute("kind", (int)card.Card),
                    new XAttribute("at", card.At), new XAttribute("name", card.Name), new XAttribute("stage", (int)card.Stage),
                    LookOf(card.Look)));
            }

            foreach (var pair in book.Stamps)
                element.Add(new XElement("stamps", new XAttribute("slot", pair.Key), new XAttribute("places", pair.Value)));
            return element;
        }

        // How a pet looked when a picture of it was kept: a postcard, a family photo.
        private static IEnumerable<XAttribute> LookOf(PetAppearance look)
        {
            yield return new XAttribute("breed", (int)look.Breed);
            yield return new XAttribute("coat", (int)look.Coat);
            yield return new XAttribute("accessory", (int)look.Accessory);
            yield return new XAttribute("accent", (int)look.AccessoryAccent);
            if (look.SpecialCoatId != null)
                yield return new XAttribute("special-coat", look.SpecialCoatId);
        }

        // Throws an ArgumentException for a breed or a coat this build does not know; an unknown thing to wear is taken off.
        private static PetAppearance LookIn(XElement element)
        {
            if (!(OptionalInt(element, "breed") is int breed) || !(OptionalInt(element, "coat") is int coat))
                throw new ArgumentException("A look needs a breed and a coat.", nameof(element));
            var worn = (PetAccessory)(OptionalInt(element, "accessory") ?? 0);
            var accent = (Outfit)(OptionalInt(element, "accent") ?? 0);
            return new PetAppearance((PetBreed)breed, (PetCoat)coat, (string)element.Attribute("special-coat"),
                Enum.IsDefined(typeof(PetAccessory), worn) ? worn : PetAccessory.None,
                Enum.IsDefined(typeof(Outfit), accent) ? accent : Outfit.Sage);
        }

        private static XElement EncodeAlbum(FamilyAlbum album) => new XElement("family-photos",
            album.Photos.Select(photo => new XElement("photo", new XAttribute("at", photo.At),
                photo.BestFriends ? new XAttribute("friends", 1) : null,
                photo.Pets.Select(pet => new XElement("pet", new XAttribute("name", pet.Name), new XAttribute("stage", (int)pet.Stage),
                    new XAttribute("face", (int)pet.Face), LookOf(pet.Look))))));

        // A photo with a pet on it that this build cannot show is left out: without that pet it would not be the photo it was.
        // A face it does not know becomes a smile.
        private static FamilyAlbum DecodeAlbum(XElement element)
        {
            var photos = new List<FamilyPhoto>();
            foreach (var photo in element.Elements("photo"))
            {
                try
                {
                    photos.Add(new FamilyPhoto(OptionalLong(photo, "at") ?? 0, photo.Elements("pet").Select(pet =>
                    {
                        var face = (PhotoFace)(OptionalInt(pet, "face") ?? 0);
                        return new PhotoPet((string)pet.Attribute("name"), LookIn(pet), (PetStage)(OptionalInt(pet, "stage") ?? -1),
                            Enum.IsDefined(typeof(PhotoFace), face) ? face : PhotoFace.Smile);
                    }), OptionalInt(photo, "friends") == 1));
                }
                catch (ArgumentException)
                {
                    // Not one this build can show.
                }
            }

            return new FamilyAlbum(photos);
        }

        private static XElement EncodeHousemates(Housemates mates) => new XElement("housemates", new XAttribute("day", mates.Day),
            new XAttribute("shared", string.Join(" ", mates.Shared.Select(bond => (int)bond).OrderBy(id => id))),
            new XAttribute("played", string.Join(" ", mates.Played.OrderBy(slot => slot))),
            mates.Pairs.Select(pair => new XElement("pair", new XAttribute("a", pair.First), new XAttribute("b", pair.Second),
                new XAttribute("points", pair.Points))));

        // A pair that does not read begins anew; a thing to share that a newer build added is left out.
        private static Housemates DecodeHousemates(XElement element)
        {
            var pairs = new List<(int, int, int)>();
            foreach (var pair in element.Elements("pair"))
                if (OptionalInt(pair, "a") is int first && OptionalInt(pair, "b") is int second && OptionalInt(pair, "points") is int points)
                    pairs.Add((first, second, points));
            return new Housemates(pairs, OptionalLong(element, "day") ?? 0,
                Numbers("shared").Where(id => Enum.IsDefined(typeof(HouseBond), id)).Select(id => (HouseBond)id), Numbers("played"));

            IEnumerable<int> Numbers(string name)
            {
                foreach (var part in ((string)element.Attribute(name) ?? string.Empty).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
                    if (int.TryParse(part, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var id))
                        yield return id;
            }
        }

        // Whatever does not read is left out, never the whole home: a trip is then not under way, a postcard can be found
        // again. A postcard of a breed or a coat this build does not know is dropped; an unknown thing to wear is taken off.
        private static TripBook DecodeTrips(XElement element)
        {
            TripRecord current = null;
            var away = element.Element("out");
            if (away != null && OptionalInt(away, "slot") is int traveller && OptionalInt(away, "snack") is int snack &&
                OptionalInt(away, "toy") is int toy && OptionalLong(away, "packed") is long packed &&
                OptionalLong(away, "leaves") is long leaves && OptionalLong(away, "home") is long home)
            {
                var gift = (PetGift)(OptionalInt(away, "gift") ?? 0);
                var picked = (TripCard)(OptionalInt(away, "picked") ?? 0);
                try
                {
                    current = new TripRecord(traveller, (TripSnack)snack, (TripToy)toy,
                        Enum.IsDefined(typeof(PetGift), gift) ? gift : PetGift.None, packed, leaves, home,
                        picked == TripCard.First || picked == TripCard.Second ? picked : (TripCard?)null,
                        IsTrue(away, "left"), IsTrue(away, "back"));
                }
                catch (ArgumentException)
                {
                    // Not a trip this build can follow: its pet is simply home.
                }
            }

            var places = new List<(TripPlace, int, int)>();
            foreach (var place in element.Elements("place"))
            {
                if (OptionalInt(place, "id") is int id)
                    places.Add(((TripPlace)id, OptionalInt(place, "visits") ?? 0, OptionalInt(place, "hearts") ?? 0));
            }

            var cards = new List<Postcard>();
            foreach (var card in element.Elements("card"))
            {
                if (OptionalInt(card, "place") is int place && OptionalInt(card, "kind") is int kind &&
                    OptionalLong(card, "at") is long at && OptionalInt(card, "stage") is int stage)
                {
                    try
                    {
                        cards.Add(new Postcard((TripPlace)place, (TripCard)kind, at, (string)card.Attribute("name"), (PetStage)stage,
                            LookIn(card)));
                    }
                    catch (ArgumentException)
                    {
                        // A postcard this build cannot show.
                    }
                }
            }

            var stamps = new Dictionary<int, int>();
            foreach (var passport in element.Elements("stamps"))
            {
                if (OptionalInt(passport, "slot") is int slot)
                    stamps[slot] = OptionalInt(passport, "places") ?? 0;
            }

            return TripBook.Restore(current, places, cards, stamps, OptionalInt(element, "dry") ?? 0,
                OptionalLong(element, "visit") ?? 0, OptionalInt(element, "gifts") ?? 0);
        }

        private static bool IsTrue(XElement element, string name) =>
            bool.TryParse((string)element.Attribute(name), out var value) && value;

        private static XElement EncodePetKeepsake(Keepsake keepsake)
        {
            var look = keepsake.PetAppearance;
            var element = new XElement("keepsake",
                new XAttribute("kind", (int)CompanionKind.Pet),
                new XAttribute("name", keepsake.Name),
                new XAttribute("adopted", keepsake.AdoptedAt.UtcDateTime.Ticks),
                new XAttribute("farewell", keepsake.FarewellAt.UtcDateTime.Ticks),
                new XAttribute("age", keepsake.Age.Ticks),
                new XAttribute("stage", (int)keepsake.PetStage),
                new XAttribute("species", (int)look.Species),
                new XAttribute("breed", (int)look.Breed),
                new XAttribute("coat", (int)look.Coat),
                new XAttribute("accessory", (int)look.Accessory),
                new XAttribute("accent", (int)look.AccessoryAccent));
            if (look.SpecialCoatId != null)
                element.Add(new XAttribute("special-coat", look.SpecialCoatId));
            return element;
        }

        private static Keepsake DecodeBabyKeepsake(XElement element) =>
            new Keepsake((string)Attribute(element, "name"),
                Instant(Attribute(element, "adopted")),
                Instant(Attribute(element, "farewell")),
                TimeSpan.FromTicks((long)Attribute(element, "age")),
                (BabyStage)(int)Attribute(element, "stage"),
                new BabyAppearance(
                    (SkinTone)(int)Attribute(element, "skin"),
                    (HairColor)(int)Attribute(element, "hair-color"),
                    (HairStyle)(int)Attribute(element, "hair-style"),
                    (Outfit)(int)Attribute(element, "outfit"),
                    (Headwear)(int)Attribute(element, "headwear")));

        // The species is saved beside the breed so a mismatch is caught; a breed whose ID is unknown to
        // this build fails the manifest, which then falls back to its backup.
        private static Keepsake DecodePetKeepsake(XElement element)
        {
            var species = (Species)(int)Attribute(element, "species");
            var breed = (PetBreed)(int)Attribute(element, "breed");
            if (!PetIds.IsDefined(species) || !PetIds.IsDefined(breed) || PetIds.SpeciesOf(breed) != species)
                throw new InvalidDataException("A pet keepsake names an undefined or mismatched breed.");

            return new Keepsake((string)Attribute(element, "name"),
                Instant(Attribute(element, "adopted")),
                Instant(Attribute(element, "farewell")),
                TimeSpan.FromTicks((long)Attribute(element, "age")),
                (PetStage)(int)Attribute(element, "stage"),
                new PetAppearance(breed,
                    (PetCoat)(int)Attribute(element, "coat"),
                    (string)element.Attribute("special-coat"),
                    (PetAccessory)(int)Attribute(element, "accessory"),
                    (Outfit)(int)Attribute(element, "accent")));
        }

        private static XElement EncodeSpecies(SpeciesRecord record)
        {
            var days = record.CareDays;
            return new XElement("species",
                new XAttribute("id", (int)record.Species),
                new XAttribute("bond", record.HighestBond),
                new XAttribute("grown", record.RaisedToGrown),
                new XAttribute("day", days.Day),
                new XAttribute("meals", days.Meals),
                new XAttribute("together", days.Together),
                new XAttribute("bedtime", days.Bedtime),
                new XAttribute("rhythm", days.Rhythm),
                new XAttribute("best-rhythm", days.BestRhythm),
                new XAttribute("last-full-day", days.LastFullDay),
                new XAttribute("full-days", days.FullDays));
        }

        private static SpeciesRecord DecodeSpecies(XElement element) =>
            new SpeciesRecord((Species)(int)Attribute(element, "id"),
                new PetCareDays(
                    (int)Attribute(element, "day"),
                    (int)Attribute(element, "meals"),
                    (bool)Attribute(element, "together"),
                    (bool)Attribute(element, "bedtime"),
                    (int)Attribute(element, "rhythm"),
                    (int)Attribute(element, "best-rhythm"),
                    (int)Attribute(element, "last-full-day"),
                    (int)Attribute(element, "full-days")),
                (double)Attribute(element, "bond"),
                (bool)Attribute(element, "grown"));

        // No kind attribute means a baby: every manifest written before pets.
        private static CompanionKind Kind(XElement element)
        {
            var kind = element.Attribute("kind");
            if (kind == null)
                return CompanionKind.Baby;

            var value = (CompanionKind)(int)kind;
            if (!Enum.IsDefined(typeof(CompanionKind), value))
                throw new InvalidDataException($"The household manifest names undefined companion kind {(int)value}.");
            return value;
        }

        private static DateTimeOffset Instant(XAttribute ticks) => new DateTimeOffset((long)ticks, TimeSpan.Zero);

        private static bool IsDogMilestone(CompanionMilestone milestone) =>
            milestone == CompanionMilestone.Fetch || milestone == CompanionMilestone.LeashWalk ||
            milestone == CompanionMilestone.Agility;

        private static bool IsFishMilestone(CompanionMilestone milestone) =>
            milestone == CompanionMilestone.DartsToGlass || milestone == CompanionMilestone.FollowsFinger ||
            milestone == CompanionMilestone.HoopSwim;

        private static bool IsRabbitMilestone(CompanionMilestone milestone) =>
            milestone == CompanionMilestone.FirstBinky || milestone == CompanionMilestone.HopCircuit ||
            milestone == CompanionMilestone.FlopOfTrust;

        private static bool IsHamsterMilestone(CompanionMilestone milestone) =>
            milestone == CompanionMilestone.Wheel || milestone == CompanionMilestone.Tunnel ||
            milestone == CompanionMilestone.HandTame;

        // A milestone of <celebrations> or <pet-celebrations>; First words wait only in <talk-celebrations>, and a
        // hamster's milestones only in <hamster-celebrations>.
        private static CompanionMilestone Milestone(XElement element)
        {
            var milestone = (CompanionMilestone)(int)Attribute(element, "milestone");
            if (milestone == CompanionMilestone.FirstWords || IsHamsterMilestone(milestone) || IsDogMilestone(milestone) ||
                IsFishMilestone(milestone) || IsRabbitMilestone(milestone))
                throw new InvalidDataException("First words wait in talk-celebrations.");
            return milestone;
        }

        private static XAttribute Attribute(XElement element, string name) =>
            element.Attribute(name) ?? throw new InvalidDataException($"The household manifest is missing {element.Name} {name}.");

        private static XElement Field(XElement root, string name) =>
            root.Element(name) ?? throw new InvalidDataException($"The household manifest is missing {name}.");

        private static IEnumerable<int> Numbers(string list)
        {
            foreach (var token in (list ?? string.Empty).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (int.TryParse(token, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var n))
                    yield return n;
            }
        }
    }
}
