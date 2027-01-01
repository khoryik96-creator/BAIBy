using System;
using System.Collections.Generic;
using System.Linq;
using BAIby.Simulation;
using BAIby.Simulation.Pets;

namespace BAIby.Application
{
    public sealed class HouseholdEntry
    {
        public int Slot { get; }
        public DateTimeOffset AdoptedAt { get; }

        // Set while a goodbye is in progress: the keepsake is saved and the record is about to be
        // deleted. An interrupted goodbye finishes on the next launch.
        public bool Leaving { get; }

        // What the slot holds. The record itself is the source of truth; the manifest copy names an
        // unreadable slot's kind. Manifests written before pets have no kind: every entry is a baby.
        public CompanionKind Kind { get; }

        public HouseholdEntry(int slot, DateTimeOffset adoptedAt, bool leaving = false, CompanionKind kind = CompanionKind.Baby)
        {
            HouseholdRules.ValidateSlot(slot, nameof(slot));
            if (!Enum.IsDefined(typeof(CompanionKind), kind))
                throw new ArgumentOutOfRangeException(nameof(kind));
            if (slot == 1 && kind != CompanionKind.Baby)
                throw new ArgumentException("Slot 1 only ever holds a baby.", nameof(kind));

            Slot = slot;
            AdoptedAt = adoptedAt;
            Leaving = leaving;
            Kind = kind;
        }
    }

    // A milestone a companion reached while it was off screen. It is shown once, the next time
    // that companion's room opens.
    public sealed class PendingCelebration
    {
        public int Slot { get; }
        public CompanionMilestone Milestone { get; }

        public PendingCelebration(int slot, CompanionMilestone milestone)
        {
            HouseholdRules.ValidateSlot(slot, nameof(slot));
            if (!Enum.IsDefined(typeof(CompanionMilestone), milestone))
                throw new ArgumentOutOfRangeException(nameof(milestone));

            Slot = slot;
            Milestone = milestone;
        }
    }

    // What stays behind after "Say goodbye": the name, dates and look for a portrait card. A baby's
    // keepsake keeps its stage and look; a pet's keeps its species, stage and look.
    public sealed class Keepsake
    {
        public CompanionKind Kind { get; }
        public string Name { get; }
        public DateTimeOffset AdoptedAt { get; }
        public DateTimeOffset FarewellAt { get; }
        public TimeSpan Age { get; }
        // The baby's stage; Newborn for a pet.
        public BabyStage Stage { get; }
        // Null for a pet.
        public BabyAppearance Appearance { get; }
        // Null for a baby.
        public Species? Species => PetAppearance?.Species;
        public PetStage PetStage { get; }
        public PetAppearance PetAppearance { get; }

        public Keepsake(string name, DateTimeOffset adoptedAt, DateTimeOffset farewellAt, TimeSpan age,
            BabyStage stage, BabyAppearance appearance)
            : this(CompanionKind.Baby, name, adoptedAt, farewellAt, age)
        {
            if (!Enum.IsDefined(typeof(BabyStage), stage))
                throw new ArgumentOutOfRangeException(nameof(stage));

            Stage = stage;
            Appearance = appearance ?? throw new ArgumentNullException(nameof(appearance));
        }

        public Keepsake(string name, DateTimeOffset adoptedAt, DateTimeOffset farewellAt, TimeSpan age,
            PetStage stage, PetAppearance appearance)
            : this(CompanionKind.Pet, name, adoptedAt, farewellAt, age)
        {
            if (!Enum.IsDefined(typeof(PetStage), stage))
                throw new ArgumentOutOfRangeException(nameof(stage));

            PetStage = stage;
            PetAppearance = appearance ?? throw new ArgumentNullException(nameof(appearance));
        }

        private Keepsake(CompanionKind kind, string name, DateTimeOffset adoptedAt, DateTimeOffset farewellAt, TimeSpan age)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("A keepsake needs a name.", nameof(name));
            if (age < TimeSpan.Zero)
                throw new ArgumentOutOfRangeException(nameof(age));

            Kind = kind;
            Name = name;
            AdoptedAt = adoptedAt;
            FarewellAt = farewellAt;
            Age = age;
        }
    }

    // Household-wide pet progress for one species: the care days and the best Bond and growth any of
    // its pets has reached. It outlives the pets, so earned breeds stay unlocked after a goodbye.
    public sealed class SpeciesRecord
    {
        public Species Species { get; }
        public PetCareDays CareDays { get; }
        public double HighestBond { get; }
        public bool RaisedToGrown { get; }

        public SpeciesRecord(Species species, PetCareDays careDays, double highestBond, bool raisedToGrown)
        {
            if (!PetIds.IsDefined(species))
                throw new ArgumentOutOfRangeException(nameof(species));
            if (double.IsNaN(highestBond) || highestBond < 0 || highestBond > 100)
                throw new ArgumentOutOfRangeException(nameof(highestBond));

            Species = species;
            CareDays = careDays ?? throw new ArgumentNullException(nameof(careDays));
            HighestBond = highestBond;
            RaisedToGrown = raisedToGrown;
        }

        public static SpeciesRecord Empty(Species species) => new SpeciesRecord(species, PetCareDays.None, 0, false);

        public SpeciesGoalProgress Progress =>
            new SpeciesGoalProgress(CareDays.FullDays, HighestBond, RaisedToGrown, CareDays.BestRhythm);

        // Keeps the best of this record and what the pet's own record shows.
        public SpeciesRecord WithPet(PetState pet) =>
            pet == null || pet.Species != Species
                ? this
                : new SpeciesRecord(Species, CareDays, Math.Max(HighestBond, pet.HighestBond), RaisedToGrown || pet.IsGrown);

        public SpeciesRecord WithCareDays(PetCareDays careDays) =>
            new SpeciesRecord(Species, careDays, HighestBond, RaisedToGrown);
    }

    // The household index. Slots are the source of truth; the manifest adds order, the active
    // companion, pending celebrations and keepsakes, and can be rebuilt by probing the slots.
    public sealed class HouseholdManifest
    {
        public static readonly HouseholdManifest Empty =
            new HouseholdManifest(new HouseholdEntry[0], 0, new PendingCelebration[0], new Keepsake[0]);

        // Pet progress per species, at most one record each.
        public IReadOnlyList<SpeciesRecord> SpeciesRecords { get; private set; } = Array.Empty<SpeciesRecord>();

        // Helpers the household switched off (owned helpers are on otherwise), in HelperKind order.
        public IReadOnlyList<HelperKind> HelpersOff { get; private set; } = Array.Empty<HelperKind>();

        // The same manifest with the helpers switched off replaced.
        public HouseholdManifest WithHelpersOff(IEnumerable<HelperKind> off)
        {
            if (off == null)
                throw new ArgumentNullException(nameof(off));

            var kinds = new List<HelperKind>();
            foreach (var kind in off)
            {
                if (!Enum.IsDefined(typeof(HelperKind), kind))
                    throw new ArgumentOutOfRangeException(nameof(off));
                if (!kinds.Contains(kind))
                    kinds.Add(kind);
            }

            kinds.Sort();
            var copy = Copy();
            copy.HelpersOff = kinds.AsReadOnly();
            return copy;
        }

        // Whether a grown-up let children type in Talk time (off by default; Grown-ups, behind the parental gate).
        public bool TalkTyping { get; private set; }

        public HouseholdManifest WithTalkTyping(bool on)
        {
            var copy = Copy();
            copy.TalkTyping = on;
            return copy;
        }

        // The moments a grown-up picked for opt-in reminders (Grown-ups, behind the parental gate): none by default,
        // at most ReminderPlanner.MaxPerDay, in Grown-ups' order. Saved only while some are picked.
        public IReadOnlyList<CareMoment> ReminderMoments { get; private set; } = Array.Empty<CareMoment>();

        public HouseholdManifest WithReminderMoments(IEnumerable<CareMoment> moments)
        {
            var copy = Copy();
            copy.ReminderMoments = PickReminders(moments);
            return copy;
        }

        // The offered moments among those given, in Grown-ups' order, at most ReminderPlanner.MaxPerDay.
        public static IReadOnlyList<CareMoment> PickReminders(IEnumerable<CareMoment> moments)
        {
            if (moments == null)
                throw new ArgumentNullException(nameof(moments));
            var given = moments.ToList();
            var picked = new List<CareMoment>();
            foreach (var moment in ReminderPlanner.Choices)
                if (given.Contains(moment) && picked.Count < ReminderPlanner.MaxPerDay)
                    picked.Add(moment);
            return picked.AsReadOnly();
        }

        // Whether a grown-up asked for a note when a pet is home from a trip (off by default). Saved only while on.
        public bool TripReminder { get; private set; }

        public HouseholdManifest WithTripReminder(bool on)
        {
            var copy = Copy();
            copy.TripReminder = on;
            return copy;
        }

        // Whether a grown-up asked for a note when a kitten or a puppy is here (off by default). Saved only while on.
        public bool BabyReminder { get; private set; }

        public HouseholdManifest WithBabyReminder(bool on)
        {
            var copy = Copy();
            copy.BabyReminder = on;
            return copy;
        }

        // Pet trips (docs/pet-trips.md): the trip under way, and the postcards, friends, places and passports so far. Saved
        // once there is anything in it.
        public TripBook Trips { get; private set; } = TripBook.Empty;

        public HouseholdManifest WithTrips(TripBook trips)
        {
            var copy = Copy();
            copy.Trips = trips ?? throw new ArgumentNullException(nameof(trips));
            return copy;
        }

        // The carer's signature on each pet's adoption certificate, by slot: strokes of points on a 100 x 40 pad,
        // "x,y;x,y|x,y;..." (at most MaxSignature characters). Saved while any are signed.
        public const int MaxSignature = 2400;
        public IReadOnlyDictionary<int, string> Signatures { get; private set; } = new Dictionary<int, string>();

        public HouseholdManifest WithSignatures(IReadOnlyDictionary<int, string> signatures)
        {
            var copy = Copy();
            var kept = new Dictionary<int, string>();
            foreach (var pair in signatures ?? throw new ArgumentNullException(nameof(signatures)))
            {
                if (IsSignature(pair.Value))
                    kept[pair.Key] = pair.Value;
            }

            copy.Signatures = kept;
            return copy;
        }

        // Digits, commas, semicolons and bars only, within the length limit.
        public static bool IsSignature(string value)
        {
            if (string.IsNullOrEmpty(value) || value.Length > MaxSignature)
                return false;
            foreach (var c in value)
            {
                if (!(c >= '0' && c <= '9') && c != ',' && c != ';' && c != '|')
                    return false;
            }

            return true;
        }

        // Each pet's journey so far (PetJourney), by slot. Saved while any are kept.
        public IReadOnlyDictionary<int, PetJourneyRecord> PetJourneys { get; private set; } = new Dictionary<int, PetJourneyRecord>();

        public HouseholdManifest WithPetJourneys(IReadOnlyDictionary<int, PetJourneyRecord> journeys)
        {
            var copy = Copy();
            copy.PetJourneys = new Dictionary<int, PetJourneyRecord>(journeys ?? throw new ArgumentNullException(nameof(journeys)));
            return copy;
        }

        // Each dog's and cat's profile (PetProfile: sex, trait, stats, tricks), by slot. Saved once training first changes it;
        // until then a pet has the profile its adoption seed gives.
        public IReadOnlyDictionary<int, PetProfile> Profiles { get; private set; } = new Dictionary<int, PetProfile>();

        public HouseholdManifest WithProfiles(IReadOnlyDictionary<int, PetProfile> profiles)
        {
            var copy = Copy();
            copy.Profiles = new Dictionary<int, PetProfile>(profiles ?? throw new ArgumentNullException(nameof(profiles)));
            return copy;
        }

        // Hearts to spend, the pets' levels and the jar they fill (HeartRecord). Saved once a pet has begun to fill it.
        public HeartRecord Hearts { get; private set; } = HeartRecord.Empty;

        public HouseholdManifest WithHearts(HeartRecord hearts)
        {
            var copy = Copy();
            copy.Hearts = hearts ?? throw new ArgumentNullException(nameof(hearts));
            return copy;
        }

        // The nest, whose baby each pet is and which pets have a break (FamilyRecord). Saved once there was a nest.
        public FamilyRecord Families { get; private set; } = FamilyRecord.Empty;

        public HouseholdManifest WithFamilies(FamilyRecord families)
        {
            var copy = Copy();
            copy.Families = families ?? throw new ArgumentNullException(nameof(families));
            return copy;
        }

        // The pets' crowns and the coins they gave (CrownRecord). Saved once a pet lives here.
        public CrownRecord Crowns { get; private set; } = CrownRecord.Empty;

        public HouseholdManifest WithCrowns(CrownRecord crowns)
        {
            var copy = Copy();
            copy.Crowns = crowns ?? throw new ArgumentNullException(nameof(crowns));
            return copy;
        }

        // The royal pellets in the house (Pantry). Saved once there was a bag.
        public Pantry Pantry { get; private set; } = Pantry.Empty;

        public HouseholdManifest WithPantry(Pantry pantry)
        {
            var copy = Copy();
            copy.Pantry = pantry ?? throw new ArgumentNullException(nameof(pantry));
            return copy;
        }

        // Who came to the garden gate and the friends book (GateRecord); null until somebody has come.
        public GateRecord Gate { get; private set; }

        public HouseholdManifest WithGate(GateRecord gate)
        {
            var copy = Copy();
            copy.Gate = gate;
            return copy;
        }

        // The best Paw Power of every breed and the home's titles (FameRecord).
        public FameRecord Fame { get; private set; } = FameRecord.Empty;

        public HouseholdManifest WithFame(FameRecord fame)
        {
            var copy = Copy();
            copy.Fame = fame ?? throw new ArgumentNullException(nameof(fame));
            return copy;
        }

        // The week's pet in the Ribbon Show and the ribbons won (ShowRecord); null until the first show.
        public ShowRecord Show { get; private set; }

        public HouseholdManifest WithShow(ShowRecord show)
        {
            var copy = Copy();
            copy.Show = show;
            return copy;
        }

        // The path each grown-up chose at graduation (GrownUpChapter), by slot. Saved while any are kept.
        public IReadOnlyDictionary<int, LifePath> Paths { get; private set; } = new Dictionary<int, LifePath>();

        public HouseholdManifest WithPaths(IReadOnlyDictionary<int, LifePath> paths)
        {
            var copy = Copy();
            var kept = new Dictionary<int, LifePath>();
            foreach (var pair in paths ?? throw new ArgumentNullException(nameof(paths)))
            {
                if (pair.Value != LifePath.None && Enum.IsDefined(typeof(LifePath), pair.Value))
                    kept[pair.Key] = pair.Value;
            }

            copy.Paths = kept;
            return copy;
        }

        // Each teen's chapter so far (TeenChapter), by slot, and whether a parent allowed the optional first-crush
        // storyline (off unless switched on in Grown-ups). Saved while any are kept or the storyline is on.
        public IReadOnlyDictionary<int, TeenRecord> Teens { get; private set; } = new Dictionary<int, TeenRecord>();
        public bool TeenCrush { get; private set; }

        public HouseholdManifest WithTeens(IReadOnlyDictionary<int, TeenRecord> teens, bool crush)
        {
            var copy = Copy();
            copy.Teens = new Dictionary<int, TeenRecord>(teens ?? throw new ArgumentNullException(nameof(teens)));
            copy.TeenCrush = crush;
            return copy;
        }

        // Each school kid's chapter so far (SchoolChapter), by slot. Saved while any are kept.
        public IReadOnlyDictionary<int, SchoolRecord> SchoolKids { get; private set; } = new Dictionary<int, SchoolRecord>();

        public HouseholdManifest WithSchoolKids(IReadOnlyDictionary<int, SchoolRecord> schoolKids)
        {
            var copy = Copy();
            copy.SchoolKids = new Dictionary<int, SchoolRecord>(schoolKids ?? throw new ArgumentNullException(nameof(schoolKids)));
            return copy;
        }

        // Each little kid's chapter so far (KidChapter), by slot. Saved while any are kept.
        public IReadOnlyDictionary<int, KidRecord> Kids { get; private set; } = new Dictionary<int, KidRecord>();

        public HouseholdManifest WithKids(IReadOnlyDictionary<int, KidRecord> kids)
        {
            var copy = Copy();
            copy.Kids = new Dictionary<int, KidRecord>(kids ?? throw new ArgumentNullException(nameof(kids)));
            return copy;
        }

        // Each companion's friends (Friends), as slot and friend. Saved while any are kept.
        public IReadOnlyList<SlotFriend> Friends { get; private set; } = Array.Empty<SlotFriend>();

        public HouseholdManifest WithFriends(IEnumerable<SlotFriend> friends)
        {
            var copy = Copy();
            copy.Friends = (friends ?? throw new ArgumentNullException(nameof(friends))).ToList().AsReadOnly();
            return copy;
        }

        // Each toddler's chapter so far (ToddlerChapter), by slot. Saved while any are kept.
        public IReadOnlyDictionary<int, ToddlerRecord> Toddlers { get; private set; } = new Dictionary<int, ToddlerRecord>();

        public HouseholdManifest WithToddlers(IReadOnlyDictionary<int, ToddlerRecord> toddlers)
        {
            var copy = Copy();
            copy.Toddlers = new Dictionary<int, ToddlerRecord>(toddlers ?? throw new ArgumentNullException(nameof(toddlers)));
            return copy;
        }

        // Each companion's traits and last life event (LifeEvents), by slot. Saved while any are kept.
        public IReadOnlyDictionary<int, TraitRecord> Traits { get; private set; } = new Dictionary<int, TraitRecord>();

        public HouseholdManifest WithTraits(IReadOnlyDictionary<int, TraitRecord> traits)
        {
            var copy = Copy();
            copy.Traits = new Dictionary<int, TraitRecord>(traits ?? throw new ArgumentNullException(nameof(traits)));
            return copy;
        }

        // Each pet's personality (Rescue's Shy, Playful, Calm or Curious), by slot. Saved while any are kept; a pet
        // without one takes its breed's leaning.
        public IReadOnlyDictionary<int, Personality> Personalities { get; private set; } = new Dictionary<int, Personality>();

        public HouseholdManifest WithPersonalities(IReadOnlyDictionary<int, Personality> personalities)
        {
            var copy = Copy();
            var kept = new Dictionary<int, Personality>();
            foreach (var pair in personalities ?? throw new ArgumentNullException(nameof(personalities)))
            {
                if (Enum.IsDefined(typeof(Personality), pair.Value))
                    kept[pair.Key] = pair.Value;
            }

            copy.Personalities = kept;
            return copy;
        }

        // The household's journey (Journey): badge tallies and claims, and the days-in-a-row streak.
        public JourneyRecord Journey { get; private set; } = JourneyRecord.Empty;

        public HouseholdManifest WithJourney(JourneyRecord journey)
        {
            var copy = Copy();
            copy.Journey = journey ?? throw new ArgumentNullException(nameof(journey));
            return copy;
        }

        // The household's upgrades (Upgrades): levels and the one being built. Saved while there are any.
        public UpgradeRecord Upgrades { get; private set; } = UpgradeRecord.Empty;

        public HouseholdManifest WithUpgrades(UpgradeRecord upgrades)
        {
            var copy = Copy();
            copy.Upgrades = upgrades ?? throw new ArgumentNullException(nameof(upgrades));
            return copy;
        }

        // How many of the dream home's areas are built (DreamHome), in building order. Saved while any are.
        public int HomeBuilt { get; private set; }

        public HouseholdManifest WithHomeBuilt(int built)
        {
            var copy = Copy();
            copy.HomeBuilt = DreamHome.Clamp(built);
            return copy;
        }

        // The neighbourhood cats the household has said hello to (NeighbourCats), a bit each. Saved once it has met one.
        public int NeighboursMet { get; private set; }

        public HouseholdManifest WithNeighboursMet(int met)
        {
            var copy = Copy();
            copy.NeighboursMet = met & NeighbourCats.All;
            return copy;
        }

        // The household's Pet Wish (PetWish): its draw seed, pulls, guarantees, copies and sparkles. Saved once it starts.
        public WishRecord Wish { get; private set; }

        public HouseholdManifest WithWish(WishRecord wish)
        {
            var copy = Copy();
            copy.Wish = wish;
            return copy;
        }

        // The household's volunteering at Little Paws Rescue (Shelter). Saved once it starts.
        public ShelterRecord Shelter { get; private set; } = ShelterRecord.Empty;

        public HouseholdManifest WithShelter(ShelterRecord shelter)
        {
            var copy = Copy();
            copy.Shelter = shelter ?? throw new ArgumentNullException(nameof(shelter));
            return copy;
        }

        // The family photos kept in the Big House (FamilyAlbum). Saved once there is one.
        public FamilyAlbum FamilyAlbum { get; private set; } = FamilyAlbum.Empty;

        public HouseholdManifest WithFamilyAlbum(FamilyAlbum album)
        {
            var copy = Copy();
            copy.FamilyAlbum = album ?? throw new ArgumentNullException(nameof(album));
            return copy;
        }

        // How close the pets of the Big House are (Housemates). Saved once two have come closer.
        public Housemates Housemates { get; private set; } = Housemates.Empty;

        public HouseholdManifest WithHousemates(Housemates housemates)
        {
            var copy = Copy();
            copy.Housemates = housemates ?? throw new ArgumentNullException(nameof(housemates));
            return copy;
        }

        // Each companion's presents (Drops), by slot, and the palette coats the household has. Saved while there are any.
        public IReadOnlyDictionary<int, DropRecord> Drops { get; private set; } = new Dictionary<int, DropRecord>();
        public IReadOnlyList<PetCoat> Palettes { get; private set; } = Array.Empty<PetCoat>();

        public HouseholdManifest WithDrops(IReadOnlyDictionary<int, DropRecord> drops, IEnumerable<PetCoat> palettes)
        {
            var copy = Copy();
            copy.Drops = new Dictionary<int, DropRecord>(drops ?? throw new ArgumentNullException(nameof(drops)));
            copy.Palettes = (palettes ?? throw new ArgumentNullException(nameof(palettes)))
                .Where(BAIby.Simulation.Pets.Drops.IsPaletteCoat).Distinct().ToList().AsReadOnly();
            return copy;
        }

        // Gifts pets brought (PetWants), oldest first, at most PetWants.MaxGifts; and, by slot, the last stretch whose
        // want was met (so one want gives one gift). Saved while there are any.
        public IReadOnlyList<GiftRecord> Gifts { get; private set; } = Array.Empty<GiftRecord>();
        public IReadOnlyDictionary<int, long> WantsMet { get; private set; } = new Dictionary<int, long>();

        public HouseholdManifest WithGifts(IEnumerable<GiftRecord> gifts, IReadOnlyDictionary<int, long> wantsMet)
        {
            var copy = Copy();
            var kept = new List<GiftRecord>();
            foreach (var gift in gifts ?? throw new ArgumentNullException(nameof(gifts)))
            {
                if (gift.Gift != PetGift.None && Enum.IsDefined(typeof(PetGift), gift.Gift) && gift.At > 0)
                    kept.Add(gift);
            }

            if (kept.Count > PetWants.MaxGifts)
                kept.RemoveRange(0, kept.Count - PetWants.MaxGifts);
            copy.Gifts = kept.AsReadOnly();
            copy.WantsMet = new Dictionary<int, long>(wantsMet ?? throw new ArgumentNullException(nameof(wantsMet)));
            return copy;
        }

        // When each cat's or dog's coat was last trimmed (CoatCare), or a little one's hair last cut (HairCare), by slot,
        // in UTC ticks. Saved while any are kept; without one a pet counts from its adoption (a baby a little before).
        public IReadOnlyDictionary<int, long> Trims { get; private set; } = new Dictionary<int, long>();

        public HouseholdManifest WithTrims(IReadOnlyDictionary<int, long> trims)
        {
            var copy = Copy();
            var kept = new Dictionary<int, long>();
            foreach (var pair in trims ?? throw new ArgumentNullException(nameof(trims)))
            {
                if (pair.Value > 0 && pair.Value <= DateTimeOffset.MaxValue.UtcTicks)
                    kept[pair.Key] = pair.Value;
            }

            copy.Trims = kept;
            return copy;
        }

        // Star Shop items the household bought (StarShop IDs). Saved while any are owned.
        public IReadOnlyList<string> ShopOwned { get; private set; } = Array.Empty<string>();

        public HouseholdManifest WithShopOwned(IEnumerable<string> ids)
        {
            var copy = Copy();
            copy.ShopOwned = (ids ?? throw new ArgumentNullException(nameof(ids))).Distinct().ToList().AsReadOnly();
            return copy;
        }

        // Stars, today's goals and the carer level (ProgressRules). Saved once anything is earned.
        public CarerProgress Progress { get; private set; } = CarerProgress.Empty;

        public HouseholdManifest WithProgress(CarerProgress progress)
        {
            var copy = Copy();
            copy.Progress = progress ?? throw new ArgumentNullException(nameof(progress));
            return copy;
        }

        // The paw-stamp card of hello gifts (VisitGifts). Saved once a gift is opened.
        public VisitCard Visits { get; private set; } = VisitCard.Empty;

        public HouseholdManifest WithVisits(VisitCard visits)
        {
            var copy = Copy();
            copy.Visits = visits ?? throw new ArgumentNullException(nameof(visits));
            return copy;
        }

        // The room theme every pet room shows (Decor in a pet's room). Sage by default; a premium theme is a content ID
        // like the nursery's, shown only while its pack is owned (CosmeticCatalog).
        public NurseryTheme PetRoomTheme { get; private set; }

        public HouseholdManifest WithPetRoomTheme(NurseryTheme theme)
        {
            if (!Enum.IsDefined(typeof(NurseryTheme), theme))
                throw new ArgumentOutOfRangeException(nameof(theme));

            var copy = Copy();
            copy.PetRoomTheme = theme;
            return copy;
        }

        private HouseholdManifest Copy() =>
            new HouseholdManifest(Companions, ActiveSlot, Celebrations, Keepsakes, SpeciesRecords)
            {
                HelpersOff = HelpersOff,
                TalkTyping = TalkTyping,
                PetRoomTheme = PetRoomTheme,
                ReminderMoments = ReminderMoments,
                Progress = Progress,
                Visits = Visits,
                ShopOwned = ShopOwned,
                Signatures = Signatures,
                Trims = Trims,
                Gifts = Gifts,
                WantsMet = WantsMet,
                Drops = Drops,
                Palettes = Palettes,
                Upgrades = Upgrades,
                HomeBuilt = HomeBuilt,
                NeighboursMet = NeighboursMet,
                Wish = Wish,
                Shelter = Shelter,
                FamilyAlbum = FamilyAlbum,
                Housemates = Housemates,
                Journey = Journey,
                Personalities = Personalities,
                Traits = Traits,
                Toddlers = Toddlers,
                Friends = Friends,
                Kids = Kids,
                SchoolKids = SchoolKids,
                Teens = Teens,
                TeenCrush = TeenCrush,
                Paths = Paths,
                PetJourneys = PetJourneys,
                Profiles = Profiles,
                Hearts = Hearts,
                Crowns = Crowns,
                Pantry = Pantry,
                Families = Families,
                Gate = Gate,
                Fame = Fame,
                Show = Show,
                Trips = Trips,
                TripReminder = TripReminder,
                BabyReminder = BabyReminder,
            };

        // Pet data (a pet companion, a pet keepsake or species progress) needs a build that knows pets.
        public bool HasPetData
        {
            get
            {
                if (SpeciesRecords.Count > 0)
                    return true;
                foreach (var entry in Companions)
                {
                    if (entry.Kind != CompanionKind.Baby)
                        return true;
                }

                foreach (var keepsake in Keepsakes)
                {
                    if (keepsake.Kind != CompanionKind.Baby)
                        return true;
                }

                return false;
            }
        }

        public HouseholdManifest(IEnumerable<HouseholdEntry> companions, int activeSlot,
            IEnumerable<PendingCelebration> celebrations, IEnumerable<Keepsake> keepsakes, IEnumerable<SpeciesRecord> species)
            : this(companions, activeSlot, celebrations, keepsakes)
        {
            if (species == null)
                throw new ArgumentNullException(nameof(species));

            var records = new List<SpeciesRecord>();
            var seen = new HashSet<Species>();
            foreach (var record in species)
            {
                if (record == null)
                    throw new ArgumentException("A species record is missing.", nameof(species));
                if (!seen.Add(record.Species))
                    throw new ArgumentException($"{record.Species} is listed twice.", nameof(species));
                records.Add(record);
            }

            SpeciesRecords = records.AsReadOnly();
        }

        public IReadOnlyList<HouseholdEntry> Companions { get; }
        // 0 when no companion is active.
        public int ActiveSlot { get; }
        public IReadOnlyList<PendingCelebration> Celebrations { get; }
        public IReadOnlyList<Keepsake> Keepsakes { get; }

        public HouseholdManifest(IEnumerable<HouseholdEntry> companions, int activeSlot,
            IEnumerable<PendingCelebration> celebrations, IEnumerable<Keepsake> keepsakes)
        {
            if (companions == null)
                throw new ArgumentNullException(nameof(companions));
            if (celebrations == null)
                throw new ArgumentNullException(nameof(celebrations));
            if (keepsakes == null)
                throw new ArgumentNullException(nameof(keepsakes));

            var entries = new List<HouseholdEntry>();
            var slots = new HashSet<int>();
            foreach (var entry in companions)
            {
                if (entry == null)
                    throw new ArgumentException("A household entry is missing.", nameof(companions));
                if (!slots.Add(entry.Slot))
                    throw new ArgumentException($"Slot {entry.Slot} is listed twice.", nameof(companions));
                entries.Add(entry);
            }

            if (activeSlot != 0 && !slots.Contains(activeSlot))
                throw new ArgumentException("The active slot must be a listed companion.", nameof(activeSlot));

            var pending = new List<PendingCelebration>();
            foreach (var celebration in celebrations)
            {
                if (celebration == null)
                    throw new ArgumentException("A pending celebration is missing.", nameof(celebrations));
                if (!slots.Contains(celebration.Slot))
                    throw new ArgumentException("A celebration must belong to a listed companion.", nameof(celebrations));
                foreach (var existing in pending)
                {
                    if (existing.Slot == celebration.Slot && existing.Milestone == celebration.Milestone)
                        throw new ArgumentException("A celebration is listed twice.", nameof(celebrations));
                }
                pending.Add(celebration);
            }

            var kept = new List<Keepsake>();
            foreach (var keepsake in keepsakes)
                kept.Add(keepsake ?? throw new ArgumentException("A keepsake is missing.", nameof(keepsakes)));

            Companions = entries.AsReadOnly();
            ActiveSlot = activeSlot;
            Celebrations = pending.AsReadOnly();
            Keepsakes = kept.AsReadOnly();
        }
    }

    // A gift a pet brought: whose slot, what, and when (UTC ticks).
    public readonly struct GiftRecord
    {
        public GiftRecord(int slot, PetGift gift, long at)
        {
            Slot = slot;
            Gift = gift;
            At = at;
        }

        public int Slot { get; }
        public PetGift Gift { get; }
        public long At { get; }
    }

    // A friend of the companion in a slot (Friends).
    public readonly struct SlotFriend
    {
        public SlotFriend(int slot, FriendRecord friend)
        {
            Slot = slot;
            Friend = friend ?? throw new ArgumentNullException(nameof(friend));
        }

        public int Slot { get; }
        public FriendRecord Friend { get; }
    }
}
