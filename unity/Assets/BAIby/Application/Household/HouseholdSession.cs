using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.ExceptionServices;
using BAIby.Simulation;
using BAIby.Simulation.Pets;

namespace BAIby.Application
{
    public sealed class HouseholdCompanion
    {
        public int Slot { get; }
        public DateTimeOffset AdoptedAt { get; }
        public CompanionKind Kind { get; }

        // A baby's session; null for a pet, or when the slot's save couldn't be opened. An unreadable slot
        // still counts toward capacity and its bytes are kept, so it is never reused.
        public BabySession Session { get; }
        // A pet's session; null for a baby, or when the slot's save couldn't be opened.
        public PetSession PetSession { get; }
        public bool IsReadable => Session != null || PetSession != null;
        public bool IsPet => Kind == CompanionKind.Pet;
        // The baby's state; null for a pet.
        public BabyState State => Session?.State;
        // The pet's state; null for a baby.
        public PetState PetState => PetSession?.State;
        public string Name => Session?.State?.Name ?? PetSession?.State?.Name;

        // Whether Health or a shown need is below the household threshold, as committed.
        public bool NeedsAttention =>
            State != null ? HouseholdRules.NeedsAttention(State) : PetState != null && HouseholdRules.NeedsAttention(PetState);

        internal HouseholdCompanion(int slot, DateTimeOffset adoptedAt, BabySession session)
            : this(slot, adoptedAt, CompanionKind.Baby, session, null)
        {
        }

        internal HouseholdCompanion(int slot, DateTimeOffset adoptedAt, CompanionKind kind, BabySession session, PetSession petSession)
        {
            Slot = slot;
            AdoptedAt = adoptedAt;
            Kind = kind;
            Session = session;
            PetSession = petSession;
        }
    }

    // What a pet care action did: the cue to show, whether the pet grew up on the way, whether it
    // finished the species' care day, and any earned breeds that unlocked.
    public readonly struct PetCareOutcome
    {
        public PetCareOutcome(PetCue cue, bool becameGrown, bool completedCareDay, IReadOnlyList<PetBreed> unlockedBreeds)
        {
            Cue = cue;
            BecameGrown = becameGrown;
            CompletedCareDay = completedCareDay;
            breeds = unlockedBreeds;
        }

        private readonly IReadOnlyList<PetBreed> breeds;

        public PetCue Cue { get; }
        public bool BecameGrown { get; }
        public bool CompletedCareDay { get; }
        // Never null, even for a default outcome.
        public IReadOnlyList<PetBreed> UnlockedBreeds => breeds ?? Array.Empty<PetBreed>();
    }

    // The single writer of household slots and the manifest. It caches one BabySession or PetSession per
    // companion. Slot 1 is the original single-baby key and only ever holds a baby, so a build from before
    // the household never reads a pet; pets take slots 2 and up.
    // Every awake companion advances on launch, resume and the session tick, never on a switch, so need
    // decay does not depend on which companion is on screen.
    //
    // Companions beyond Capacity, in Home order, are resting: after a refund, say. A resting companion is
    // read-only. It does not advance, so it does not decay, and its record is never written; its journal
    // can still be read. The player chooses who stays awake by swapping places in Home order, which the
    // manifest already saves. When capacity returns, the next advance gives each woken companion one normal
    // capped advance: needs decay for at most the cap, while age counts the whole rest, as after any absence,
    // so milestones reached meanwhile are celebrated on waking. Resting is computed at runtime and never
    // saved into records.
    public sealed partial class HouseholdSession
    {
        private readonly BabySimulation simulation;
        private readonly PetSimulation pets;
        private readonly IHouseholdStore store;
        private readonly Func<DateTimeOffset> now;
        private readonly IEntitlements entitlements;
        private readonly List<HouseholdCompanion> companions = new List<HouseholdCompanion>();
        private readonly List<PendingCelebration> celebrations = new List<PendingCelebration>();
        private readonly List<Keepsake> keepsakes = new List<Keepsake>();
        private readonly Dictionary<Species, SpeciesRecord> speciesRecords = new Dictionary<Species, SpeciesRecord>();
        // Slots with any stored bytes, readable or not. These are never offered for adoption.
        private readonly HashSet<int> occupied = new HashSet<int>();
        // Slots whose goodbye has started but whose final manifest is not yet written.
        private readonly HashSet<int> leaving = new HashSet<int>();
        // Helpers the household switched off; owned helpers are on otherwise.
        private readonly List<HelperKind> helpersOff = new List<HelperKind>();
        private bool talkTyping;
        private readonly List<CareMoment> reminderMoments = new List<CareMoment>();
        private CarerProgress progress = CarerProgress.Empty;
        private VisitCard visits = VisitCard.Empty;
        private readonly List<string> shopOwned = new List<string>();
        private readonly Dictionary<int, string> signatures = new Dictionary<int, string>();
        private readonly Dictionary<int, long> trims = new Dictionary<int, long>();
        private readonly List<GiftRecord> gifts = new List<GiftRecord>();
        private readonly Dictionary<int, DropRecord> drops = new Dictionary<int, DropRecord>();
        private readonly List<PetCoat> palettes = new List<PetCoat>();
        private UpgradeRecord upgrades = UpgradeRecord.Empty;
        private int homeBuilt;
        private int neighboursMet;
        private ShelterRecord shelter = ShelterRecord.Empty;
        private FamilyAlbum familyAlbum = FamilyAlbum.Empty;
        private Housemates housemates = Housemates.Empty;
        private WishRecord wish;
        private JourneyRecord journey = JourneyRecord.Empty;
        private readonly Dictionary<int, Personality> personalities = new Dictionary<int, Personality>();
        private readonly Dictionary<int, TraitRecord> traits = new Dictionary<int, TraitRecord>();
        private readonly Dictionary<int, ToddlerRecord> toddlers = new Dictionary<int, ToddlerRecord>();
        private readonly Dictionary<int, KidRecord> kids = new Dictionary<int, KidRecord>();
        private readonly Dictionary<int, SchoolRecord> schoolKids = new Dictionary<int, SchoolRecord>();
        private readonly Dictionary<int, TeenRecord> teens = new Dictionary<int, TeenRecord>();
        private bool teenCrush;
        private readonly Dictionary<int, LifePath> paths = new Dictionary<int, LifePath>();
        private readonly Dictionary<int, PetJourneyRecord> petJourneys = new Dictionary<int, PetJourneyRecord>();
        private readonly Dictionary<int, PetProfile> profiles = new Dictionary<int, PetProfile>();
        private readonly Dictionary<int, Dictionary<int, FriendRecord>> friends = new Dictionary<int, Dictionary<int, FriendRecord>>();
        private readonly Dictionary<int, long> wantsMet = new Dictionary<int, long>();
        private ProgressNews pendingNews;
        private NurseryTheme petRoomTheme;
        private int activeSlot;
        private string storedManifest;
        private string lastValidManifest;
        // A manifest written by a newer build is kept byte for byte, like a newer slot record: this
        // build never writes the manifest, so a return to the newer build finds its home intact.
        private bool manifestFromNewerBuild;

        public HouseholdSession(BabySimulation simulation, IHouseholdStore store, Func<DateTimeOffset> now)
            : this(simulation, store, now, null)
        {
        }

        // entitlements decides capacity. Null means the free game.
        public HouseholdSession(BabySimulation simulation, IHouseholdStore store, Func<DateTimeOffset> now,
            IEntitlements entitlements)
            : this(simulation, new PetSimulation(), store, now, entitlements)
        {
        }

        // entitlements decides capacity and which premium breeds are owned. Null means the free game.
        public HouseholdSession(BabySimulation simulation, PetSimulation pets, IHouseholdStore store, Func<DateTimeOffset> now,
            IEntitlements entitlements)
        {
            this.simulation = simulation ?? throw new ArgumentNullException(nameof(simulation));
            this.pets = pets ?? throw new ArgumentNullException(nameof(pets));
            this.store = store ?? throw new ArgumentNullException(nameof(store));
            this.now = now ?? throw new ArgumentNullException(nameof(now));
            this.entitlements = entitlements ?? NoEntitlements.Instance;

            var sessions = ProbeSlots();
            var manifest = ReadManifest(out var trusted);
            if (manifest == null)
                Rebuild(sessions);
            else
                Reconcile(manifest, trusted, sessions);

            // A first launch with nothing saved writes nothing until the first adoption.
            if (storedManifest != null || companions.Count > 0 || keepsakes.Count > 0)
            {
                try
                {
                    WriteManifest();
                }
                catch (Exception)
                {
                    // Slots are the source of truth and the manifest is rebuildable, so a failed index
                    // write never keeps a readable companion from opening. storedManifest is unchanged,
                    // so the next write retries.
                }
            }
        }

        public int Capacity => HouseholdRules.CapacityFor(entitlements, companions.Count);

        // The helpers that may act now: owned (helper.set or the helper's own product) and switched on. Household-wide,
        // for every companion with a care record (babies and cats). Computed at runtime and never saved in a record.
        public HelperSettings Helpers => HelperOwnership.Settings(entitlements, helpersOff);

        public bool OwnsHelper(HelperKind kind) => HelperOwnership.Owns(entitlements, kind);

        public bool OwnsAnyHelper => HelperOwnership.OwnsAny(entitlements);

        // Whether the household switched an owned helper on (the default once owned).
        public bool IsHelperSwitchedOn(HelperKind kind) => !helpersOff.Contains(kind);

        // Switches a helper on or off for the whole household (Grown-ups, behind the parental gate). Saved in the
        // manifest only while some helper is off.
        public void SetHelperOn(HelperKind kind, bool on)
        {
            if (!Enum.IsDefined(typeof(HelperKind), kind))
                throw new ArgumentOutOfRangeException(nameof(kind));
            if (on != helpersOff.Contains(kind))
                return;

            if (on)
                helpersOff.Remove(kind);
            else
                helpersOff.Add(kind);
            try
            {
                WriteManifest();
            }
            catch
            {
                if (on)
                    helpersOff.Add(kind);
                else
                    helpersOff.Remove(kind);
                throw;
            }
        }

        // Whether children may type in Talk time (Grown-ups, behind the parental gate). Off by default; saved in the
        // manifest only while on. The typed words themselves are never saved anywhere.
        public bool TalkTyping => talkTyping;

        // The moments picked for opt-in reminders (none by default; Grown-ups, behind the parental gate).
        public IReadOnlyList<CareMoment> ReminderMoments => reminderMoments.AsReadOnly();

        // The household's clock (injected for tests and the playtest's time travel).
        public DateTimeOffset Now => now();

        // Stars, today's goals and the carer level (ProgressRules), as of today.
        public CarerProgress Progress => ProgressRules.On(progress, PetCareDays.DayNumber(now()));

        // The carer's signature on a pet's adoption certificate (null when unsigned).
        public string SignatureFor(int slot) => signatures.TryGetValue(slot, out var value) ? value : null;

        public void SetSignature(int slot, string strokes)
        {
            if (!HouseholdManifest.IsSignature(strokes))
                throw new ArgumentException("A signature is strokes of points.", nameof(strokes));
            var before = SignatureFor(slot);
            signatures[slot] = strokes;
            try
            {
                WriteManifest();
            }
            catch
            {
                if (before == null)
                    signatures.Remove(slot);
                else
                    signatures[slot] = before;
                throw;
            }
        }

        // A companion's own time: the household's clock, or adoption plus its age when a playtest's Next day moved it on.
        public DateTimeOffset PetNow(int slot)
        {
            var companion = Find(slot);
            var real = now();
            var age = companion?.PetState?.Age ?? companion?.State?.Age;
            if (companion == null || !age.HasValue || companion.AdoptedAt > DateTimeOffset.MaxValue - age.Value)
                return real;
            // In the household's local offset, so day numbers are local dates (a saved adoption time reads back in UTC).
            var aged = (companion.AdoptedAt + age.Value).ToOffset(real.Offset);
            return aged > real ? aged : real;
        }

        // The pet's journey (PetJourney): its record, and celebrating what is newly done (an adventure, the show, a best
        // friend, the golden years). Each pays stars once.
        public PetJourneyRecord JourneyOf(int slot) => petJourneys.TryGetValue(slot, out var record) ? record : PetJourneyRecord.Empty;

        public IReadOnlyList<PetJourneyGoal> NotePetJourney(int slot)
        {
            var state = Find(slot)?.PetState;
            if (state == null || !state.IsGrown)
                return Array.Empty<PetJourneyGoal>();
            var day = PetCareDays.DayNumber(PetNow(slot));
            var best = FriendsOf(slot).Values.Any(f => Friends.LevelOn(f, day) >= Friends.BestFrom);
            var record = JourneyOf(slot);
            var (goals, next) = PetJourney.Celebrate(record, best, PetJourney.IsSenior(state));
            if (goals.Count == 0)
                return goals;
            var had = petJourneys.TryGetValue(slot, out var before);
            var progressBefore = progress;
            var newsBefore = pendingNews;
            petJourneys[slot] = next;
            var (gained, news) = ProgressRules.Award(progress, PetCareDays.DayNumber(now()), goals.Count * ToddlerChapter.GoalStars);
            var levelBefore = pendingNews?.LevelBefore ?? progress.Level;
            pendingNews = new ProgressNews(news.StarsGained + (pendingNews?.StarsGained ?? 0),
                pendingNews?.GoalsCompleted ?? Array.Empty<GoalKind>(), pendingNews?.AllGoalsDone ?? false, levelBefore, gained.Level);
            progress = gained;
            try
            {
                WriteManifest();
            }
            catch
            {
                if (had)
                    petJourneys[slot] = before;
                else
                    petJourneys.Remove(slot);
                progress = progressBefore;
                pendingNews = newsBefore;
                throw;
            }

            return goals;
        }

        // A dog's or cat's profile (PetProfile): the saved one, or the one its adoption gave it. Null for a baby, another
        // species or an empty slot.
        public PetProfile ProfileOf(int slot)
        {
            var companion = Find(slot);
            var state = companion?.PetState;
            if (state == null || !PetProfile.HasTricks(state.Species))
                return null;
            return profiles.TryGetValue(slot, out var saved) ? saved : PetProfile.Born(PetProfile.SeedFor(companion.AdoptedAt, slot));
        }

        // The pet's training day (its clock, so a preview's next day is a new day for training too).
        public long TrainingDay(int slot) => PetCareDays.DayNumber(PetNow(slot));

        // A Showtime trick needs its species' pack (an entitlement, never saved in a record); everyday tricks are free. A
        // refund stops the pet doing them, and the practice it had stays for if the pack comes back.
        public bool OwnsTrick(PetTrick trick)
        {
            var info = PetProfile.Find(trick);
            return info != null && (!info.Premium || entitlements.Owns(info.ProductId));
        }

        public bool OwnsShowtime(Species species)
        {
            var product = PetProfile.ShowtimeProduct(species);
            return product != null && entitlements.Owns(product);
        }

        // The tricks the slot's pet knows and may do: learned, and owned.
        public IReadOnlyList<PetTrick> KnownTricks(int slot)
        {
            var state = Find(slot)?.PetState;
            var profile = ProfileOf(slot);
            var known = new List<PetTrick>();
            if (state == null || profile == null)
                return known;
            foreach (var trick in profile.Known(state.Species))
                if (OwnsTrick(trick))
                    known.Add(trick);
            return known;
        }

        // A training session: good tries on one trick. Saves the profile; a trick newly learned pays TrickStars.
        // Null when there is no profile, no session left today, the trick is another species', or it is a Showtime trick
        // the household does not own.
        public const int TrickStars = 10;

        public TrainingResult Train(int slot, PetTrick trick, int good)
        {
            var profile = ProfileOf(slot);
            var state = Find(slot)?.PetState;
            if (profile == null || state == null || !OwnsTrick(trick) || IsAway(slot))
                return null;
            var result = profile.Train(state.Species, trick, good, TrainingDay(slot));
            if (result == null)
                return null;
            var had = profiles.TryGetValue(slot, out var before);
            var progressBefore = progress;
            var newsBefore = pendingNews;
            profiles[slot] = result.Profile;
            if (result.Learned)
            {
                var (gained, news) = ProgressRules.Award(progress, PetCareDays.DayNumber(now()), TrickStars);
                var levelBefore = pendingNews?.LevelBefore ?? progress.Level;
                pendingNews = new ProgressNews(news.StarsGained + (pendingNews?.StarsGained ?? 0),
                    pendingNews?.GoalsCompleted ?? Array.Empty<GoalKind>(), pendingNews?.AllGoalsDone ?? false, levelBefore,
                    gained.Level);
                progress = gained;
            }

            try
            {
                WriteManifest();
            }
            catch
            {
                if (had)
                    profiles[slot] = before;
                else
                    profiles.Remove(slot);
                progress = progressBefore;
                pendingNews = newsBefore;
                throw;
            }

            return result;
        }

        // The teen chapter (TeenChapter): whether the slot's child is a teen, its chapter, celebrating what its moments
        // completed, and the parent's choice about the optional first-crush storyline (off by default).
        public bool IsTeen(int slot) => TeenChapter.IsTeen(Find(slot)?.State);

        public TeenRecord TeenOf(int slot) => teens.TryGetValue(slot, out var record) ? record : TeenRecord.Empty;

        // The path chosen at graduation (None before it); a child with one is a Grown up.
        public LifePath PathOf(int slot) => paths.TryGetValue(slot, out var path) ? path : LifePath.None;

        public bool TeenCrush => teenCrush;

        public void SetTeenCrush(bool on)
        {
            if (on == teenCrush)
                return;
            teenCrush = on;
            try
            {
                WriteManifest();
            }
            catch
            {
                teenCrush = !on;
                throw;
            }
        }

        public IReadOnlyList<TeenGoal> NoteTeen(int slot)
        {
            if (!IsTeen(slot) || !teens.TryGetValue(slot, out var record))
                return Array.Empty<TeenGoal>();
            var (goals, next) = TeenChapter.Celebrate(record);
            if (goals.Count == 0)
                return goals;
            var progressBefore = progress;
            var newsBefore = pendingNews;
            teens[slot] = next;
            var (gained, news) = ProgressRules.Award(progress, PetCareDays.DayNumber(now()), goals.Count * ToddlerChapter.GoalStars);
            var levelBefore = pendingNews?.LevelBefore ?? progress.Level;
            pendingNews = new ProgressNews(news.StarsGained + (pendingNews?.StarsGained ?? 0),
                pendingNews?.GoalsCompleted ?? Array.Empty<GoalKind>(), pendingNews?.AllGoalsDone ?? false, levelBefore, gained.Level);
            progress = gained;
            try
            {
                WriteManifest();
            }
            catch
            {
                teens[slot] = record;
                progress = progressBefore;
                pendingNews = newsBefore;
                throw;
            }

            return goals;
        }

        // The school kid chapter (SchoolChapter): whether the slot's child is a school kid, its chapter, and noting
        // homework (story time) and making up after a fall-out. Newly completed goals pay stars and come back.
        public bool IsSchoolKid(int slot) => SchoolChapter.IsSchoolKid(Find(slot)?.State);

        public SchoolRecord SchoolOf(int slot) => schoolKids.TryGetValue(slot, out var record) ? record : SchoolRecord.Empty;

        public IReadOnlyList<SchoolGoal> NoteSchool(int slot, bool homework = false)
        {
            if (!IsSchoolKid(slot))
                return Array.Empty<SchoolGoal>();
            var record = SchoolOf(slot);
            if (homework)
                record = SchoolChapter.AfterHomework(record);
            if (!record.MadeUp && FriendsOf(slot).Values.Any(f => f.MadeUp > 0))
                record = record.With(madeUp: true);
            var (goals, next) = SchoolChapter.Celebrate(record);
            var had = schoolKids.TryGetValue(slot, out var before);
            if ((had && ReferenceEquals(before, next)) || (!had && ReferenceEquals(next, SchoolRecord.Empty)))
                return goals;
            var progressBefore = progress;
            var newsBefore = pendingNews;
            schoolKids[slot] = next;
            if (goals.Count > 0)
            {
                var (gained, news) = ProgressRules.Award(progress, PetCareDays.DayNumber(now()), goals.Count * ToddlerChapter.GoalStars);
                var levelBefore = pendingNews?.LevelBefore ?? progress.Level;
                pendingNews = new ProgressNews(news.StarsGained + (pendingNews?.StarsGained ?? 0),
                    pendingNews?.GoalsCompleted ?? Array.Empty<GoalKind>(), pendingNews?.AllGoalsDone ?? false, levelBefore, gained.Level);
                progress = gained;
            }

            try
            {
                WriteManifest();
            }
            catch
            {
                if (had)
                    schoolKids[slot] = before;
                else
                    schoolKids.Remove(slot);
                progress = progressBefore;
                pendingNews = newsBefore;
                throw;
            }

            return goals;
        }

        // The little kid chapter (KidChapter): whether the slot's child is a little kid, its chapter, and noting playtime
        // (hobby practice) and best friends. Newly completed goals pay their stars and come back to celebrate.
        public bool IsLittleKid(int slot) => KidChapter.IsLittleKid(Find(slot)?.State);

        public KidRecord KidOf(int slot) => kids.TryGetValue(slot, out var record) ? record : KidRecord.Empty;

        public IReadOnlyList<KidGoal> NoteKid(int slot, bool played = false)
        {
            if (!IsLittleKid(slot))
                return Array.Empty<KidGoal>();
            var record = KidOf(slot);
            if (played)
                record = KidChapter.AfterPlay(record);
            var day = PetCareDays.DayNumber(PetNow(slot));
            if (!record.BestFriend && FriendsOf(slot).Values.Any(f => Friends.LevelOn(f, day) >= Friends.BestFrom))
                record = record.With(bestFriend: true);
            var (goals, next) = KidChapter.Celebrate(record);
            var had = kids.TryGetValue(slot, out var before);
            if (had && ReferenceEquals(before, next))
                return goals;
            if (!had && next.Practice == 0 && !next.SchoolDay && next.Hobby == Hobby.None && !next.BestFriend && goals.Count == 0)
                return goals;
            var progressBefore = progress;
            var newsBefore = pendingNews;
            kids[slot] = next;
            if (goals.Count > 0)
            {
                var (gained, news) = ProgressRules.Award(progress, PetCareDays.DayNumber(now()), goals.Count * ToddlerChapter.GoalStars);
                var levelBefore = pendingNews?.LevelBefore ?? progress.Level;
                pendingNews = new ProgressNews(news.StarsGained + (pendingNews?.StarsGained ?? 0),
                    pendingNews?.GoalsCompleted ?? Array.Empty<GoalKind>(), pendingNews?.AllGoalsDone ?? false, levelBefore, gained.Level);
                progress = gained;
            }

            try
            {
                WriteManifest();
            }
            catch
            {
                if (had)
                    kids[slot] = before;
                else
                    kids.Remove(slot);
                progress = progressBefore;
                pendingNews = newsBefore;
                throw;
            }

            return goals;
        }

        // The toddler chapter (ToddlerChapter): whether the slot's baby is a toddler, its chapter so far, and noting
        // what happened. Newly completed goals pay their stars (outside the daily cap) and come back to celebrate.
        public bool IsToddler(int slot) => ToddlerChapter.IsToddler(Find(slot)?.State);

        public ToddlerRecord ToddlerOf(int slot) => toddlers.TryGetValue(slot, out var record) ? record : ToddlerRecord.Empty;

        public IReadOnlyList<ToddlerGoal> NoteToddler(int slot, CareAction? action = null, Food food = Food.Milk, bool friend = false)
        {
            if (!IsToddler(slot))
                return Array.Empty<ToddlerGoal>();
            var record = ToddlerOf(slot);
            if (action.HasValue)
                record = ToddlerChapter.AfterCare(record, action.Value, food);
            if (friend)
                record = ToddlerChapter.WithFriend(record);
            var (goals, next) = ToddlerChapter.Celebrate(record);
            var had = toddlers.TryGetValue(slot, out var before);
            if (had && before.Foods.Count == next.Foods.Count && before.Potty == next.Potty && before.Friend == next.Friend &&
                before.Celebrated.Count == next.Celebrated.Count)
                return goals;
            var progressBefore = progress;
            var newsBefore = pendingNews;
            toddlers[slot] = next;
            if (goals.Count > 0)
            {
                var (gained, news) = ProgressRules.Award(progress, PetCareDays.DayNumber(now()), goals.Count * ToddlerChapter.GoalStars);
                var levelBefore = pendingNews?.LevelBefore ?? progress.Level;
                pendingNews = new ProgressNews(news.StarsGained + (pendingNews?.StarsGained ?? 0),
                    pendingNews?.GoalsCompleted ?? Array.Empty<GoalKind>(), pendingNews?.AllGoalsDone ?? false, levelBefore, gained.Level);
                progress = gained;
            }

            try
            {
                WriteManifest();
            }
            catch
            {
                if (had)
                    toddlers[slot] = before;
                else
                    toddlers.Remove(slot);
                progress = progressBefore;
                pendingNews = newsBefore;
                throw;
            }

            return goals;
        }

        // Life events (LifeEvents): a companion's traits, and today's event while it is still unanswered.
        public TraitRecord TraitsOf(int slot) => traits.TryGetValue(slot, out var record) ? record : TraitRecord.Empty;

        public LifeEvent TodaysLifeEvent(int slot)
        {
            var companion = Find(slot);
            if (companion == null || (companion.PetState == null && companion.State == null) || IsResting(slot) || IsAway(slot))
                return null;
            var day = PetCareDays.DayNumber(PetNow(slot));
            var record = TraitsOf(slot);
            if (record.LastDay == day || day - PetCareDays.DayNumber(companion.AdoptedAt.ToOffset(now().Offset)) < 1)
                return null; // one a day, and none on the day it arrives
            // A little kid's chapter moments come first: the first school day, then choosing a hobby.
            if (companion.State != null && KidChapter.IsLittleKid(companion.State))
            {
                var kid = KidOf(slot);
                if (!kid.SchoolDay)
                    return LifeEvents.School;
                if (kid.Hobby == Hobby.None)
                    return LifeEvents.HobbyChoice;
                if (SchoolChapter.IsSchoolKid(companion.State))
                {
                    var due = SchoolChapter.DueMoment(SchoolOf(slot));
                    if (due != null)
                        return LifeEvents.Find(due);
                    if (TeenChapter.IsTeen(companion.State))
                    {
                        var teenDue = TeenChapter.DueMoment(TeenOf(slot), teenCrush);
                        if (teenDue != null)
                            return LifeEvents.Find(teenDue);
                        if (PathOf(slot) == LifePath.None && GrownUpChapter.Ready(companion.State, TeenOf(slot)))
                            return LifeEvents.Graduation;
                    }
                }
            }

            // A grown pet's journey moments come first: an adventure, then the pet show.
            if (companion.PetState != null)
            {
                var journeyDue = PetJourney.DueMoment(companion.PetState, JourneyOf(slot));
                if (journeyDue != null && LifeEvents.Find(journeyDue) is LifeEvent journeyMoment)
                    return journeyMoment;
            }

            var fallouts = Friends.AnyFalloutReady(FriendsOf(slot), day);
            return companion.PetState != null
                ? LifeEvents.For(companion.PetState.Species, companion.AdoptedAt.UtcTicks, day, record.LastId, fallouts)
                : LifeEvents.ForBaby(companion.AdoptedAt.UtcTicks, day, record.LastId, skill =>
                    skill == MotorSkill.Sitting ? companion.State.CanSitAndReach
                    : skill == MotorSkill.Crawling ? companion.State.CanCrawl
                    : skill == MotorSkill.Walking && companion.State.CanWalk, fallouts);
        }

        // Answers today's event with a choice: the trait grows (saved) and the outcome line comes back.
        public string AnswerLifeEvent(int slot, string id, int choice)
        {
            var happening = TodaysLifeEvent(slot);
            if (happening == null || happening.Id != id || choice < 0 || choice >= happening.Choices.Count)
                return null;
            var picked = happening.Choices[choice];
            var day = PetCareDays.DayNumber(PetNow(slot));
            var hadKid = kids.TryGetValue(slot, out var kidBefore);
            var hadSchool = schoolKids.TryGetValue(slot, out var schoolBefore);
            var hadTeen = teens.TryGetValue(slot, out var teenBefore);
            var hadPath = paths.TryGetValue(slot, out var pathBefore);
            var hadJourney = petJourneys.TryGetValue(slot, out var journeyBefore);
            var journeyAfter = PetJourney.Answered(JourneyOf(slot), id);
            if (!ReferenceEquals(journeyAfter, JourneyOf(slot)))
                petJourneys[slot] = journeyAfter;
            var graduated = id == GrownUpChapter.PathMoment && GrownUpChapter.PathFor(choice) != LifePath.None;
            if (graduated)
                paths[slot] = GrownUpChapter.PathFor(choice);
            var teenAfter = TeenChapter.Answered(TeenOf(slot), id, choice);
            if (!ReferenceEquals(teenAfter, TeenOf(slot)))
                teens[slot] = teenAfter;
            if (id == SchoolChapter.BikeMoment)
                schoolKids[slot] = SchoolOf(slot).With(bike: true);
            else if (id == SchoolChapter.ShowMoment)
                schoolKids[slot] = SchoolOf(slot).With(talentShow: true);
            if (id == KidChapter.SchoolMoment)
                kids[slot] = KidOf(slot).With(schoolDay: true);
            else if (id == KidChapter.HobbyMoment)
                kids[slot] = KidOf(slot).With(hobby: KidChapter.HobbyFor(choice));
            var had = traits.TryGetValue(slot, out var before);
            traits[slot] = TraitsOf(slot).Answer(day, id, picked.Trait);
            // A playdate brings the friend closer; a fall-out made up a little more.
            var friendIndex = FriendIndexFor(slot, happening);
            var friendsBefore = new Dictionary<int, FriendRecord>(FriendsOf(slot));
            var becameBest = false;
            if (friendIndex >= 0)
            {
                friendsBefore.TryGetValue(friendIndex, out var friend);
                var played = Friends.Played(friend, friendIndex, day, happening.Social == SocialKind.Fallout);
                var updated = new Dictionary<int, FriendRecord>(friendsBefore) { [friendIndex] = played.Record };
                friends[slot] = updated;
                becameBest = played.BecameBest;
            }

            var progressBefore = progress;
            var newsBefore = pendingNews;
            var bonus = (becameBest ? ToddlerChapter.GoalStars : 0) + (graduated ? GrownUpChapter.GraduationStars : 0);
            if (bonus > 0)
            {
                var (gained, news) = ProgressRules.Award(progress, PetCareDays.DayNumber(now()), bonus);
                var levelBefore = pendingNews?.LevelBefore ?? progress.Level;
                pendingNews = new ProgressNews(news.StarsGained + (pendingNews?.StarsGained ?? 0),
                    pendingNews?.GoalsCompleted ?? Array.Empty<GoalKind>(), pendingNews?.AllGoalsDone ?? false, levelBefore, gained.Level);
                progress = gained;
            }

            try
            {
                WriteManifest();
            }
            catch
            {
                if (had)
                    traits[slot] = before;
                else
                    traits.Remove(slot);
                friends[slot] = friendsBefore;
                if (hadKid)
                    kids[slot] = kidBefore;
                else
                    kids.Remove(slot);
                if (hadSchool)
                    schoolKids[slot] = schoolBefore;
                else
                    schoolKids.Remove(slot);
                if (hadTeen)
                    teens[slot] = teenBefore;
                else
                    teens.Remove(slot);
                if (hadPath)
                    paths[slot] = pathBefore;
                else
                    paths.Remove(slot);
                if (hadJourney)
                    petJourneys[slot] = journeyBefore;
                else
                    petJourneys.Remove(slot);
                progress = progressBefore;
                pendingNews = newsBefore;
                throw;
            }

            var name = Find(slot).Name;
            var pal = friendIndex >= 0 ? Friends.ShortName(FriendName(slot, friendIndex)) : string.Empty;
            var line = string.Format(System.Globalization.CultureInfo.InvariantCulture, picked.Outcome, name, pal);
            return becameBest ? line + $" {name} and {pal} are best friends now!" : line;
        }

        // Friends (Friends): a companion's friends so far, today's friend for a social moment, and names.
        public IReadOnlyDictionary<int, FriendRecord> FriendsOf(int slot) =>
            friends.TryGetValue(slot, out var mine) ? mine : new Dictionary<int, FriendRecord>();

        public string FriendName(int slot, int index)
        {
            var companion = Find(slot);
            if (companion == null)
                return string.Empty;
            return Friends.NameOf(companion.AdoptedAt.UtcTicks, index, companion.PetState?.Species, companion.Name);
        }

        // The friend a social moment is with (-1 for an ordinary moment).
        public int FriendIndexFor(int slot, LifeEvent happening)
        {
            if (happening == null || happening.Social == SocialKind.None)
                return -1;
            return Friends.FriendFor(FriendsOf(slot), PetCareDays.DayNumber(PetNow(slot)), happening.Social == SocialKind.Fallout);
        }

        // The friend's name as the moment's text uses it ("Biscuit, the beagle next door," mid-sentence).
        public string FriendInText(int slot, LifeEvent happening)
        {
            var index = FriendIndexFor(slot, happening);
            if (index < 0)
                return string.Empty;
            var name = FriendName(slot, index);
            return name.IndexOf(',') > 0 ? name + "," : name;
        }

        // A pet's personality: the one met at the rescue, or its breed's leaning (null for a baby).
        public Personality? PersonalityOf(int slot)
        {
            if (personalities.TryGetValue(slot, out var kept))
                return kept;
            var companion = Find(slot);
            var breed = companion?.PetState?.Appearance.Breed;
            if (breed == null || !PetCatalog.TryGet(breed.Value, out var definition))
                return null;
            return Rescue.PersonalityOf(definition, companion.AdoptedAt.UtcTicks);
        }

        public void SetPersonality(int slot, Personality personality)
        {
            if (!Enum.IsDefined(typeof(Personality), personality))
                throw new ArgumentOutOfRangeException(nameof(personality));
            var had = personalities.TryGetValue(slot, out var before);
            personalities[slot] = personality;
            try
            {
                WriteManifest();
            }
            catch
            {
                if (had)
                    personalities[slot] = before;
                else
                    personalities.Remove(slot);
                throw;
            }
        }

        // Presents (Drops): palette coats the household has, whether a companion's present is on the floor, and
        // whether it is the rare one.
        public IReadOnlyList<PetCoat> Palettes => palettes.AsReadOnly();

        private DropRecord DropsFor(HouseholdCompanion companion) =>
            drops.TryGetValue(companion.Slot, out var record) ? record : DropRecord.Start(companion.AdoptedAt);

        public bool DropReady(int slot, out bool rare)
        {
            rare = false;
            var companion = Find(slot);
            if (companion == null || (companion.PetState == null && companion.State == null))
                return false;
            var record = DropsFor(companion);
            rare = record.RareWaiting;
            return Drops.DropReady(record, companion.AdoptedAt.UtcTicks, PetNow(slot), PresentSooner);
        }

        // When a companion's next everyday present comes, on its own clock (PetNow), for the room's countdown.
        public DateTimeOffset? NextDropAt(int slot)
        {
            var companion = Find(slot);
            if (companion == null || (companion.PetState == null && companion.State == null))
                return null;
            return Drops.NextDropAt(DropsFor(companion), companion.AdoptedAt.UtcTicks, PresentSooner);
        }

        // Notes today for the seven-day run when every bar is at 75% or more (saved only when it changes the run).
        public void NoteDropDay(int slot)
        {
            var companion = Find(slot);
            IEnumerable<double> bars = companion?.PetState != null
                ? companion.PetState.Meters.Values
                : companion?.State != null
                    ? new[] { companion.State.Satiety, companion.State.Comfort, companion.State.Energy, companion.State.Cleanliness, companion.State.Health }
                    : null;
            if (bars == null)
                return;
            var record = DropsFor(companion);
            var next = Drops.NoteDay(record, companion.AdoptedAt.UtcTicks, PetCareDays.DayNumber(PetNow(slot)), Drops.AllHigh(bars));
            if (ReferenceEquals(next, record))
                return;
            var had = drops.TryGetValue(slot, out var before);
            drops[slot] = next;
            try
            {
                WriteManifest();
            }
            catch
            {
                if (had)
                    drops[slot] = before;
                else
                    drops.Remove(slot);
                throw;
            }
        }

        // Stars from play (an Arcade round, a full heart of taps): ProgressRules.Play pays them in full up to the day's
        // play allowance, then slowly. Returns the stars paid.
        public int PlayStars(int earned, bool arcadeRound = false)
        {
            var journeyBefore = journey;
            if (arcadeRound)
                journey = Simulation.Journey.Tally(journey, BadgeKind.Arcade);
            if (earned <= 0)
                return 0;
            var progressBefore = progress;
            var newsBefore = pendingNews;
            var (next, news) = ProgressRules.Play(progress, PetCareDays.DayNumber(now()), earned, PlayCap);
            var levelBefore = pendingNews?.LevelBefore ?? progress.Level;
            pendingNews = new ProgressNews(news.StarsGained + (pendingNews?.StarsGained ?? 0),
                pendingNews?.GoalsCompleted ?? Array.Empty<GoalKind>(), pendingNews?.AllGoalsDone ?? false, levelBefore, next.Level);
            progress = next;
            try
            {
                WriteManifest();
            }
            catch
            {
                progress = progressBefore;
                pendingNews = newsBefore;
                journey = journeyBefore;
                throw;
            }

            return news.StarsGained;
        }

        // The household's journey: badges, claims and the streak.
        public JourneyRecord Journey => journey;

        // True once after day 7 of a streak paid its bonus, for the screen to celebrate.
        public bool StreakBonusWaiting { get; private set; }

        public bool TakeStreakBonus()
        {
            var waiting = StreakBonusWaiting;
            StreakBonusWaiting = false;
            return waiting;
        }

        // Claims a badge's next tier: its stars go to the carer (outside the daily caps). Returns the stars paid.
        public int ClaimBadge(BadgeKind kind)
        {
            var (claimed, stars) = Simulation.Journey.Claim(journey, kind);
            if (stars <= 0)
                return 0;
            var journeyBefore = journey;
            var progressBefore = progress;
            var newsBefore = pendingNews;
            journey = claimed;
            var (next, news) = ProgressRules.Award(progress, PetCareDays.DayNumber(now()), stars);
            var levelBefore = pendingNews?.LevelBefore ?? progress.Level;
            pendingNews = new ProgressNews(news.StarsGained + (pendingNews?.StarsGained ?? 0),
                pendingNews?.GoalsCompleted ?? Array.Empty<GoalKind>(), pendingNews?.AllGoalsDone ?? false, levelBefore, next.Level);
            progress = next;
            try
            {
                WriteManifest();
            }
            catch
            {
                journey = journeyBefore;
                progress = progressBefore;
                pendingNews = newsBefore;
                throw;
            }

            return stars;
        }

        // Play stars still paid in full today.
        public int PlayLeft => ProgressRules.PlayLeft(progress, PetCareDays.DayNumber(now()), PlayCap);

        private int PlayCap => Simulation.Upgrades.PlayCap(Upgrade(UpgradeItem.StarJar));
        private TimeSpan PresentSooner => Simulation.Upgrades.PresentSooner(Upgrade(UpgradeItem.PresentBasket));

        // The household's upgrades, with a finished build counted (Upgrades.Settle; saved on the next write).
        public UpgradeRecord Upgrades => Simulation.Upgrades.Settle(upgrades, now());

        public int Upgrade(UpgradeItem item) => Upgrades.LevelOf(item);

        // The neighbourhood cats the household has said hello to (NeighbourCats), a bit each.
        public int NeighboursMet => neighboursMet;

        // Says hello to a neighbourhood cat; true the first time (then it is saved), false for one met before or unknown.
        public bool MeetNeighbour(string name)
        {
            var index = NeighbourCats.IndexOf(name);
            if (index < 0 || (neighboursMet & (1 << index)) != 0)
                return false;
            var before = neighboursMet;
            neighboursMet |= 1 << index;
            try
            {
                WriteManifest();
            }
            catch
            {
                neighboursMet = before;
                throw;
            }

            return true;
        }

        // The dream home: areas built, the daily goals met over the household's life, and the area waiting to be built.
        public int HomeBuilt => homeBuilt;
        public long GoalsMet => journey.CountOf(BadgeKind.Goals);
        public HomeArea? HomeBuildable => DreamHome.Buildable(homeBuilt, GoalsMet);

        // Builds the dream home's next area when the goals have opened it (free); null when there is nothing to build.
        public HomeArea? BuildHomeArea()
        {
            var (built, area) = DreamHome.Build(homeBuilt, GoalsMet);
            if (!area.HasValue)
                return null;
            var before = homeBuilt;
            homeBuilt = built;
            try
            {
                WriteManifest();
            }
            catch
            {
                homeBuilt = before;
                throw;
            }

            return area;
        }

        // Pet Wish (PetWish, docs/gacha.md): the household's record. Until its welcome or first pull is saved it is a fresh
        // one with a new seed; from then on the saved seed and pull count decide every draw.
        public WishRecord Wish => wish ?? (wish = WishRecord.Start(NewWishSeed()));

        private ulong NewWishSeed() => unchecked((ulong)now().UtcTicks * 0x9E3779B97F4A7C15UL ^ (ulong)Guid.NewGuid().GetHashCode());

        // The welcome draw: one pet from a shortlist of 1 Super premium, 1 Exotic and 3 Rare (PetWish.ShortlistProblem
        // says why one can't be used). The result is saved before it is returned, so closing the app can't redraw it.
        public PetBreed WishWelcome(IReadOnlyList<PetBreed> shortlist)
        {
            var (next, breed) = PetWish.Welcome(Wish, pets.Catalog, shortlist);
            CommitWish(next, progress);
            return breed;
        }

        // Pulls once or ten times with stars (50 a pull, 450 for ten). Saved before the results are returned.
        public WishPull PullWithStars(bool ten)
        {
            if (!Wish.WelcomeDone)
                return new WishPull(WishPullStatus.NoWelcome, Array.Empty<WishResult>());
            var cost = ten ? PetWish.StarsPerTenPulls : PetWish.StarsPerPull;
            var current = ProgressRules.On(progress, PetCareDays.DayNumber(now()));
            if (current.Stars < cost)
                return new WishPull(WishPullStatus.NotEnoughStars, Array.Empty<WishResult>());
            var paid = new CarerProgress(current.Stars - cost, current.LifetimeStars, current.Day, current.CareStarsToday,
                current.Goals, current.BonusTaken, current.PlayStarsToday);
            IReadOnlyList<WishResult> results;
            WishRecord next;
            if (ten)
            {
                (next, results) = PetWish.PullTen(Wish, pets.Catalog);
            }
            else
            {
                var (one, result) = PetWish.Pull(Wish, pets.Catalog);
                next = one;
                results = new[] { result };
            }

            CommitWish(next, paid);
            return new WishPull(WishPullStatus.Done, results);
        }

        // Free wishes waiting today, and one pull with one of them (saved before it is returned).
        public int FreeWishes => PetWish.FreeWishes(Wish, PetCareDays.DayNumber(now()));

        public WishPull PullFree()
        {
            if (!Wish.WelcomeDone)
                return new WishPull(WishPullStatus.NoWelcome, Array.Empty<WishResult>());
            var pulled = PetWish.PullFree(Wish, pets.Catalog, PetCareDays.DayNumber(now()));
            if (pulled == null)
                return new WishPull(WishPullStatus.NoFreeWish, Array.Empty<WishResult>());
            CommitWish(pulled.Value.Record, progress);
            return new WishPull(WishPullStatus.Done, new[] { pulled.Value.Result });
        }

        // What Paw sparkles can bring of a Wish breed and for how many: the pet, or the next coat of one the household has.
        // Null with nothing left to bring, as for a breed unlocked the old way, which has every coat.
        public (int Price, PetCoat? Coat)? SparkleOffer(PetBreed breed) =>
            pets.Catalog.TryGet(breed, out var definition) && IsWishOnly(breed) ? PetWish.Offer(Wish, definition) : null;

        // Spends Paw sparkles on what SparkleOffer says. Null when it can't (too few sparkles, or nothing to bring).
        public WishResult ExchangeSparkles(PetBreed breed)
        {
            if (SparkleOffer(breed) == null)
                return null;
            var exchanged = PetWish.Exchange(Wish, pets.Catalog, breed);
            if (exchanged == null)
                return null;
            CommitWish(exchanged.Value.Record, progress);
            return exchanged.Value.Result;
        }

        // The coats the household can dress a pet of this breed in: a Wish breed's unlocked skins, or every coat of others.
        public IReadOnlyList<PetCoat> CoatsFor(PetBreed breed)
        {
            if (!pets.Catalog.TryGet(breed, out var definition))
                return Array.Empty<PetCoat>();
            return IsWishOnly(breed) ? PetWish.Skins(Wish, definition) : definition.Coats;
        }

        // The coats a new pet of a breed can come home in: those, and the shiny one once a shiny one of its breed was met.
        public IReadOnlyList<PetCoat> HomecomingCoats(PetBreed breed)
        {
            var coats = CoatsFor(breed);
            return coats.Count > 0 && Gate.HasShiny(breed) ? coats.Append(PetCoat.Shiny).ToList() : coats;
        }

        // The coats a pet can change into (Decor in its room): the ones the household has for its breed, then the palettes
        // it won. A street cat's coat is who it is, and a coat the household couldn't give back stays on.
        public IReadOnlyList<PetCoat> CoatChoices(int slot)
        {
            var look = AwakePet(slot).PetState.Appearance;
            var coats = CoatsFor(look.Breed).Concat(palettes).ToList();
            return look.Breed != PetBreed.StreetCat && coats.Contains(look.Coat) ? coats : new List<PetCoat> { look.Coat };
        }

        // Whether a pet may have glitter around it: a shiny one of its breed was met.
        public bool CanShine(int slot)
        {
            var breed = AwakePet(slot).PetState.Breed;
            return breed != PetBreed.StreetCat && Gate.HasShiny(breed);
        }

        // A Wish breed the household didn't unlock the old way (progress or a purchase). Such a pet comes home in its
        // unlocked coats and wears nothing; a breed unlocked the old way keeps every choice it had (docs/gacha.md).
        public bool IsWishOnly(PetBreed breed) =>
            PetWish.IsWish(breed) &&
            !PetUnlocks.IsUnlocked(pets.Catalog, breed, UnlockProgress(PetIds.SpeciesOf(breed)), OwnedProducts());

        private void CommitWish(WishRecord next, CarerProgress paid)
        {
            var wishBefore = wish;
            var progressBefore = progress;
            wish = next;
            progress = paid;
            try
            {
                WriteManifest();
            }
            catch
            {
                wish = wishBefore;
                progress = progressBefore;
                throw;
            }
        }

        // Volunteering at Little Paws Rescue (Shelter): the record, and whether today's visit is still to come.
        public ShelterRecord Shelter => shelter;
        public bool CanVisitShelter => Simulation.Pets.Shelter.CanVisit(shelter, PetCareDays.DayNumber(now()));

        // The names the household's pets go by. A street cat renamed at adoption is still that cat: its own name is one too.
        public IReadOnlyCollection<string> NamesAtHome()
        {
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var companion in Companions)
            {
                names.Add(companion.Name ?? string.Empty);
                var look = companion.PetState?.Appearance;
                if (look != null && look.Breed == PetBreed.StreetCat && StreetCats.Name(look.Coat) is string own)
                    names.Add(own);
            }

            return names;
        }

        // The pet staying at the rescue now, or null with none of its species on offer. Once visited it is the same one until it
        // finds a family, whatever breeds open or names are given meanwhile; before that, one of the breeds the household can
        // adopt today.
        public RescueCandidate ShelterGuest()
        {
            if (shelter.Guest != null && pets.Catalog.TryGet(shelter.Guest.Breed, out _))
                return shelter.Guest;
            var helped = shelter.Helped;
            var species = Simulation.Pets.Shelter.GuestSpecies(helped);
            var adoptable = pets.Catalog.BreedsOf(species).Where(breed => CanAdoptBreed(breed.Breed)).ToList();
            // A visit adopts nothing, so with no breed of this species open yet any breed on offer can stay at the rescue
            // (otherwise the rescue would stay empty for good).
            if (adoptable.Count == 0)
                adoptable = pets.Catalog.BreedsOf(species).Where(breed => breed.AvailableNow).ToList();

            // Never a name one of the household's own companions has.
            var taken = NamesAtHome();
            var seed = Simulation.Pets.Shelter.GuestSeed(helped);
            for (var extra = 0; extra < 8; extra++)
                foreach (var guest in Rescue.CandidatesFor(species, adoptable, seed + extra * 104729L))
                    if (!taken.Contains(guest.Name, StringComparer.OrdinalIgnoreCase))
                        return guest;
            return Rescue.CandidatesFor(species, adoptable, seed).FirstOrDefault();
        }

        // A finished visit with the pet staying at the rescue. On its third visit it finds a family; a title reached
        // then is celebrated at once with its stars (shown as progress news).
        public (VisitResult Result, string Title, int Stars) VisitShelter(RescueCandidate guest)
        {
            var (visited, result) = Simulation.Pets.Shelter.Visit(shelter, PetCareDays.DayNumber(now()), guest);
            if (result == VisitResult.AlreadyToday)
                return (result, null, 0);
            var (celebrated, stars, title) = Simulation.Pets.Shelter.Celebrate(visited);
            var shelterBefore = shelter;
            var progressBefore = progress;
            var newsBefore = pendingNews;
            shelter = celebrated;
            if (stars > 0)
            {
                var (next, news) = ProgressRules.Award(progress, PetCareDays.DayNumber(now()), stars);
                var levelBefore = pendingNews?.LevelBefore ?? progress.Level;
                pendingNews = new ProgressNews(news.StarsGained + (pendingNews?.StarsGained ?? 0),
                    pendingNews?.GoalsCompleted ?? Array.Empty<GoalKind>(), pendingNews?.AllGoalsDone ?? false, levelBefore, next.Level);
                progress = next;
            }

            try
            {
                WriteManifest();
            }
            catch
            {
                shelter = shelterBefore;
                progress = progressBefore;
                pendingNews = newsBefore;
                throw;
            }

            return (result, title, stars);
        }

        // Buys an upgrade's next level with stars: ready at once, or building with a countdown (levels 3 to 5).
        public UpgradeResult BuyUpgrade(UpgradeItem item)
        {
            var current = ProgressRules.On(progress, PetCareDays.DayNumber(now()));
            var (record, paid, result) = Simulation.Upgrades.Buy(upgrades, current, item, now());
            if (result != UpgradeResult.Done && result != UpgradeResult.Building)
                return result;
            var upgradesBefore = upgrades;
            var progressBefore = progress;
            var journeyBefore = journey;
            upgrades = record;
            progress = paid;
            journey = Simulation.Journey.Tally(journey, BadgeKind.Upgrades);
            try
            {
                WriteManifest();
            }
            catch
            {
                upgrades = upgradesBefore;
                progress = progressBefore;
                journey = journeyBefore;
                throw;
            }

            return result;
        }

        // Hello gifts (VisitGifts): the household's paw-stamp card, and whether today's gift is still waiting. The local
        // calendar day decides, as it does for the daily goals.
        public VisitCard Visits => visits;

        public bool VisitGiftReady => companions.Count > 0 && VisitGifts.Ready(visits, PetCareDays.DayNumber(now()));

        // Opens today's hello gift: a paw on the card and its stars (outside the daily cap). Nothing when it was opened.
        public VisitGift OpenVisitGift()
        {
            if (!VisitGiftReady)
                return new VisitGift(0, visits.Stamps, false);
            var day = PetCareDays.DayNumber(now());
            var (card, gift) = VisitGifts.Open(visits, day);
            var visitsBefore = visits;
            var progressBefore = progress;
            var newsBefore = pendingNews;
            visits = card;
            var (next, news) = ProgressRules.Award(progress, day, gift.Stars);
            var levelBefore = pendingNews?.LevelBefore ?? progress.Level;
            pendingNews = new ProgressNews(news.StarsGained + (pendingNews?.StarsGained ?? 0),
                pendingNews?.GoalsCompleted ?? Array.Empty<GoalKind>(), pendingNews?.AllGoalsDone ?? false, levelBefore, next.Level);
            progress = next;
            try
            {
                WriteManifest();
            }
            catch
            {
                visits = visitsBefore;
                progress = progressBefore;
                pendingNews = newsBefore;
                throw;
            }

            return gift;
        }

        // Picks up the companion's present: stars go to the carer (outside the daily cap), a palette to the household.
        public (DropKind Kind, int Stars, PetCoat Palette) CollectDrop(int slot)
        {
            var companion = Find(slot);
            if (companion == null || (companion.PetState == null && companion.State == null))
                return (DropKind.None, 0, default);
            var record = DropsFor(companion);
            var found = Drops.Collect(record, companion.AdoptedAt.UtcTicks, PetNow(slot), companion.PetState != null, palettes, PresentSooner);
            var extra = found.Kind == DropKind.Stars ? Simulation.Upgrades.PresentExtraStars(Upgrade(UpgradeItem.PresentBasket)) : 0;
            if (extra > 0)
                found = (found.Kind, found.Stars + extra, found.Palette, found.Record);
            if (found.Kind == DropKind.None)
                return (DropKind.None, 0, default);
            var had = drops.TryGetValue(slot, out var before);
            var progressBefore = progress;
            var newsBefore = pendingNews;
            var journeyBefore = journey;
            journey = Simulation.Journey.Tally(journey, BadgeKind.Presents);
            drops[slot] = found.Record;
            if (found.Kind == DropKind.Palette)
                palettes.Add(found.Palette);
            if (found.Stars > 0)
            {
                var (next, news) = ProgressRules.Award(progress, PetCareDays.DayNumber(now()), found.Stars);
                var levelBefore = pendingNews?.LevelBefore ?? progress.Level;
                pendingNews = new ProgressNews(news.StarsGained + (pendingNews?.StarsGained ?? 0),
                    pendingNews?.GoalsCompleted ?? Array.Empty<GoalKind>(), pendingNews?.AllGoalsDone ?? false, levelBefore, next.Level);
                progress = next;
            }

            try
            {
                WriteManifest();
            }
            catch
            {
                if (had)
                    drops[slot] = before;
                else
                    drops.Remove(slot);
                if (found.Kind == DropKind.Palette)
                    palettes.Remove(found.Palette);
                journey = journeyBefore;
                progress = progressBefore;
                pendingNews = newsBefore;
                throw;
            }

            return (found.Kind, found.Stars, found.Palette);
        }

        // What a pet wants right now (PetWants), unless that want was already met. Its own local time decides.
        public bool TryPetWant(int slot, out PetVerb verb)
        {
            verb = PetVerb.Feed;
            var companion = Find(slot);
            var state = companion?.PetState;
            if (state?.Care == null || IsResting(slot) || IsAway(slot))
                return false;
            var local = PetNow(slot).ToOffset(state.Care.Offset);
            if (!PetWants.TryWant(state.Species, companion.AdoptedAt.UtcTicks, local, out verb, PersonalityOf(slot)))
                return false;
            return !(wantsMet.TryGetValue(slot, out var met) && met == PetWants.StretchOf(local));
        }

        // The care just given met the pet's want: it is noticed once, and may bring a gift for the shelf (saved).
        public bool MeetPetWant(int slot, PetVerb verb, out PetGift gift)
        {
            gift = PetGift.None;
            if (!TryPetWant(slot, out var wanted) || wanted != verb)
                return false;
            var companion = Find(slot);
            var state = companion.PetState;
            var at = PetNow(slot);
            var stretch = PetWants.StretchOf(at.ToOffset(state.Care.Offset));
            var hadMet = wantsMet.TryGetValue(slot, out var before);
            wantsMet[slot] = stretch;
            var brought = PetWants.GiftFor(state.Species, companion.AdoptedAt.UtcTicks, stretch);
            try
            {
                SaveTrips(() =>
                {
                    if (brought != PetGift.None)
                        AddGift(slot, brought, at.UtcTicks);
                });
            }
            catch
            {
                if (hadMet)
                    wantsMet[slot] = before;
                else
                    wantsMet.Remove(slot);
                throw;
            }

            gift = brought;
            return true;
        }

        // A pet's gift shelf, oldest first.
        public IReadOnlyList<PetGift> GiftsFrom(int slot) => gifts.Where(g => g.Slot == slot).Select(g => g.Gift).ToList();

        // When the pet last brought a gift (null before the first), and whether its current stretch's want was met.
        public DateTimeOffset? LastGiftAt(int slot)
        {
            var last = gifts.LastOrDefault(g => g.Slot == slot);
            return last.Gift == PetGift.None ? (DateTimeOffset?)null : new DateTimeOffset(last.At, TimeSpan.Zero);
        }

        public bool WantMetThisStretch(int slot)
        {
            var state = Find(slot)?.PetState;
            if (state?.Care == null || !wantsMet.TryGetValue(slot, out var met))
                return false;
            return met == PetWants.StretchOf(PetNow(slot).ToOffset(state.Care.Offset));
        }

        // When a pet's coat was last trimmed (CoatCare): saved after the first trim, otherwise its adoption.
        public DateTimeOffset TrimmedAt(int slot)
        {
            if (trims.TryGetValue(slot, out var ticks))
                return new DateTimeOffset(ticks, TimeSpan.Zero);
            var companion = Find(slot);
            return companion != null ? companion.AdoptedAt : now();
        }

        // A trim: the coat is neat again from now. Returns false when there is nothing to trim yet.
        public bool TrimCoat(int slot)
        {
            var companion = Find(slot);
            var breed = companion?.PetState?.Appearance.Breed;
            if (breed == null || IsAway(slot) || !CoatCare.CanTrim(breed.Value, TrimmedAt(slot), PetNow(slot)))
                return false;
            var had = trims.TryGetValue(slot, out var before);
            trims[slot] = PetNow(slot).UtcTicks;
            try
            {
                WriteManifest();
            }
            catch
            {
                if (had)
                    trims[slot] = before;
                else
                    trims.Remove(slot);
                throw;
            }

            return true;
        }

        // A little one's hair (HairCare): when it was last cut, from the same record as a pet's trims (one per slot).
        public DateTimeOffset HairCutAt(int slot)
        {
            if (trims.TryGetValue(slot, out var ticks))
                return new DateTimeOffset(ticks, TimeSpan.Zero);
            var companion = Find(slot);
            return HairCare.FirstCut(companion != null ? companion.AdoptedAt : now());
        }

        public HairGrowth HairOf(int slot) => HairCare.StateOf(HairCutAt(slot), PetNow(slot));

        // A haircut: short and neat again from now. Returns false for a pet, or when the hair is not ready for one.
        public bool CutHair(int slot)
        {
            var companion = Find(slot);
            if (companion?.State == null || !HairCare.CanCut(HairCutAt(slot), PetNow(slot)))
                return false;
            var had = trims.TryGetValue(slot, out var before);
            trims[slot] = PetNow(slot).UtcTicks;
            try
            {
                WriteManifest();
            }
            catch
            {
                if (had)
                    trims[slot] = before;
                else
                    trims.Remove(slot);
                throw;
            }

            return true;
        }

        // The Star Shop: what the household bought, and buying with stars (saved with the manifest).
        public IReadOnlyList<string> ShopOwned => shopOwned.AsReadOnly();

        public bool OwnsShopItem(string id) => shopOwned.Contains(id);

        public ShopResult BuyFromShop(string id)
        {
            var (next, result) = StarShop.Buy(Progress, shopOwned, id);
            if (result != ShopResult.Bought)
                return result;
            var before = progress;
            progress = next;
            shopOwned.Add(id);
            try
            {
                WriteManifest();
            }
            catch
            {
                progress = before;
                shopOwned.Remove(id);
                throw;
            }

            return result;
        }

        // What progression brought since the screen last asked (stars, goals, a new level), once.
        public ProgressNews TakeProgressNews()
        {
            var news = pendingNews ?? ProgressNews.None;
            pendingNews = null;
            return news;
        }

        // A baby's care counts for progression from its tags and the routine's reason for it (call after the care).
        public void NoteBabyCare(CareAction action, int milestones)
        {
            var state = Active?.State;
            if (state?.Care == null)
                return;
            var tags = BabySimulation.BabyCareProfile.TagsFor(BabySimulation.CareVerbFor(action));
            NoteProgress(ProgressRules.DeedsFor(tags, state.Care.LastReason), milestones, true);
        }

        // A perfect care mini-game (call before the care it belongs to, so the screen shows one total).
        public void NotePerfect() => NoteProgress(new[] { Deed.Perfect }, 0, false);

        // Little Paws Rescue: a perfect first meeting pays a milestone's bonus.
        public void NoteRescueMeet(bool perfect)
        {
            if (perfect)
                NoteProgress(Array.Empty<Deed>(), 1, true);
        }

        public void NoteBabyPhoto(int milestones) => NoteProgress(new[] { Deed.Photo }, milestones, true);

        // Progress is saved with the manifest; a failed write keeps it for the next one rather than failing the care.
        private void NoteProgress(IReadOnlyList<Deed> deeds, int milestones, bool write)
        {
            var day = PetCareDays.DayNumber(now());
            var (next, news) = ProgressRules.Record(progress, day, deeds);
            var stars = news.StarsGained;
            var completed = new List<GoalKind>(news.GoalsCompleted);
            // The journey: meals, perfect games and goals count toward badges, and any care keeps the streak going
            // (day 7 of a run pays its bonus here, outside the care cap).
            journey = Simulation.Journey.Tally(journey, BadgeKind.Meals, deeds.Count(deed => deed == Deed.Meal));
            journey = Simulation.Journey.Tally(journey, BadgeKind.Perfect, deeds.Count(deed => deed == Deed.Perfect));
            journey = Simulation.Journey.Tally(journey, BadgeKind.Goals, news.GoalsCompleted.Count);
            if (deeds.Any(deed => deed != Deed.Perfect))
            {
                var (ran, bonus) = Simulation.Journey.NoteDay(journey, day);
                journey = ran;
                if (bonus > 0)
                {
                    var award = ProgressRules.Award(next, day, bonus);
                    next = award.Progress;
                    stars += award.News.StarsGained;
                    StreakBonusWaiting = true;
                }
            }
            for (var i = 0; i < milestones; i++)
            {
                var milestone = ProgressRules.Milestone(next, day);
                next = milestone.Progress;
                stars += milestone.News.StarsGained;
            }

            var levelBefore = pendingNews?.LevelBefore ?? progress.Level;
            if (pendingNews != null)
            {
                stars += pendingNews.StarsGained;
                completed.InsertRange(0, pendingNews.GoalsCompleted);
            }
            pendingNews = new ProgressNews(stars, completed, news.AllGoalsDone || (pendingNews?.AllGoalsDone ?? false),
                levelBefore, next.Level);
            progress = next;
            if (!write)
                return;
            try
            {
                WriteManifest();
            }
            catch (Exception)
            {
                // Kept in memory; the next manifest write saves it.
            }
        }

        public void SetReminderMoments(IEnumerable<CareMoment> moments)
        {
            var picked = HouseholdManifest.PickReminders(moments);
            var before = new List<CareMoment>(reminderMoments);
            reminderMoments.Clear();
            reminderMoments.AddRange(picked);
            try
            {
                WriteManifest();
            }
            catch
            {
                reminderMoments.Clear();
                reminderMoments.AddRange(before);
                throw;
            }
        }

        // The reminders the household's picked moments ask for from now: every readable, awake companion with a care
        // record (resting ones are paused), planned 48 hours ahead (ReminderPlanner). From the moment a pet sets off on a trip
        // it is planned for as it will be when it is home, and its coming home is a reminder of its own when a grown-up asked
        // for one. So is a baby's coming, until it is welcome.
        public IReadOnlyList<Reminder> PlanReminders(DateTimeOffset now)
        {
            if (reminderMoments.Count == 0 && !tripReminder && !babyReminder)
                return Array.Empty<Reminder>();
            var trip = trips.Current;
            var home = HomeAgain();
            var list = new List<ReminderCompanion>();
            foreach (var companion in companions)
            {
                var care = companion.IsPet ? companion.PetState?.Care : companion.State?.Care;
                if (!companion.IsReadable || IsResting(companion.Slot) || care == null || string.IsNullOrWhiteSpace(companion.Name))
                    continue;
                var travels = home?.Care != null && companion.Slot == trip.Slot;
                if (!travels || !trip.Left)
                    list.Add(new ReminderCompanion(companion.Name, care, travels ? TripClock(trip.Leaves) : (DateTimeOffset?)null));
                if (travels)
                    list.Add(new ReminderCompanion(companion.Name, home.Care, TripClock(trip.Leaves), TripClock(trip.Home)));
            }
            return ReminderPlanner.Plan(now, list, reminderMoments,
                tripReminder && home != null ? Reminder.HomeAgain(TripClock(trip.Home), home.Name) : null,
                babyReminder ? BabyNote() : null);
        }

        public void SetTalkTyping(bool on)
        {
            if (on == talkTyping)
                return;

            talkTyping = on;
            try
            {
                WriteManifest();
            }
            catch
            {
                talkTyping = !on;
                throw;
            }
        }

        // Premium cosmetics (CosmeticCatalog): whether a look pack, room theme or pet wear item is unlocked. Computed from
        // entitlements at runtime; a record only ever holds the content ID.
        public bool IsCosmeticUnlocked(string contentId) => CosmeticCatalog.IsCosmeticUnlocked(entitlements, contentId);

        public IEntitlements Entitlements => entitlements;

        // The theme the pet rooms show, as saved (Sage by default). Draw CosmeticCatalog.Displayed(PetRoomTheme, ...).
        public NurseryTheme PetRoomTheme => petRoomTheme;

        // Decor in a pet's room: one theme for every pet room, saved in the manifest only while it is not Sage. A locked
        // premium theme can't be chosen; one saved before a refund stays saved and shows Sage until owned again.
        public void SetPetRoomTheme(NurseryTheme theme)
        {
            if (!Enum.IsDefined(typeof(NurseryTheme), theme))
                throw new ArgumentOutOfRangeException(nameof(theme));
            if (theme == petRoomTheme)
                return;
            if (!CosmeticCatalog.IsUnlocked(entitlements, theme))
                throw new InvalidOperationException("This room theme is part of a pack the household doesn't own.");

            var previous = petRoomTheme;
            petRoomTheme = theme;
            try
            {
                WriteManifest();
            }
            catch
            {
                petRoomTheme = previous;
                throw;
            }
        }

        // What a companion's helpers did since the last call (the return summary); empty for a slot without a session.
        public IReadOnlyList<HelperEvent> TakeHelperEvents(int slot)
        {
            var companion = Find(slot);
            if (companion?.Session != null)
                return companion.Session.TakeHelperEvents();
            if (companion?.PetSession != null)
                return companion.PetSession.TakeHelperEvents();
            return Array.Empty<HelperEvent>();
        }

        // Fills a cat's auto-feeder: free, not care. A species without helpers is left alone.
        public PetCareOutcome StockPetFeeder(int slot) =>
            PetAction(slot, session => (PetCue.Content, session.StockFeeder()));
        public IReadOnlyList<HouseholdCompanion> Companions => companions.AsReadOnly();
        public IReadOnlyList<Keepsake> Keepsakes => keepsakes.AsReadOnly();

        // The companion whose room opens. A resting companion is never active: the saved active slot is
        // kept, and the first awake companion stands in until it wakes.
        public HouseholdCompanion Active
        {
            get
            {
                var saved = Find(activeSlot);
                return saved != null && saved.IsReadable && !IsResting(saved.Slot) ? saved : Find(FirstReadableSlot());
            }
        }

        public bool HasResting => companions.Count > Capacity;

        // True for a companion beyond capacity in Home order.
        public bool IsResting(int slot)
        {
            var index = companions.FindIndex(companion => companion.Slot == slot);
            return index >= 0 && index >= Capacity;
        }

        // The resting companion that takes the next free room: the first one beyond capacity in Home order.
        // A goodbye to an awake companion wakes it. Null when nobody rests.
        public HouseholdCompanion NextToWake
        {
            get
            {
                var capacity = Capacity;
                return companions.Count > capacity ? companions[capacity] : null;
            }
        }

        // A nest holds a room for its baby. While babies are locked the baby's own place is no room either: a home of seven pets is
        // as full as it gets.
        public bool IsFull => companions.Count + (Nest != null ? 1 : 0) >= Capacity || BabiesLocked && SlotFor(FirstPetSlot) == 0;
        // No new babies for now: the game is about pets. A baby that already lives here stays and is cared for as before.
        public bool BabiesLocked { get; set; }
        // Whether babies have a place on screen at all.
        public bool HasBabyThings => !BabiesLocked || companions.Exists(c => c.PetState == null && c.State != null);
        // A baby can take any free slot, slot 1 first.
        public bool CanAdopt => !BabiesLocked && !IsFull && SlotFor(1) != 0;
        // A pet never takes slot 1.
        public bool CanAdoptPet => !IsFull && SlotFor(FirstPetSlot) != 0;
        public PetCatalog PetCatalog => pets.Catalog;
        // A goodbye needs its keepsake written, which a manifest from a newer build does not allow.
        public bool CanSayGoodbye => !manifestFromNewerBuild;

        public HouseholdCompanion Adopt(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Enter a name for the baby.", nameof(name));
            if (BabiesLocked)
                throw new InvalidOperationException("Babies are locked for now.");
            if (IsFull)
                throw new InvalidOperationException("The household is full.");

            var slot = SlotFor(1);
            if (slot == 0)
                throw new InvalidOperationException("No free household slot is available.");

            // The record is written first. If the manifest write is interrupted, the next launch finds
            // the record by probing and lists it again.
            var session = Wired(new BabySession(simulation, store.Slot(slot), now));
            session.Adopt(name);
            return Welcome(new HouseholdCompanion(slot, session.State.TimeCheckpoint, session));
        }

        // Adopts a pet with a name and look. The breed must be adoptable now: a free starter, an earned
        // breed whose goal the household has met, or a premium breed it owns, with its art shipped.
        public HouseholdCompanion AdoptPet(string name, PetAppearance appearance)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Enter a name for the pet.", nameof(name));
            if (appearance == null)
                throw new ArgumentNullException(nameof(appearance));
            if (!CanAdoptBreed(appearance.Breed))
                throw new InvalidOperationException($"The {appearance.Breed} breed is not unlocked yet.");
            pets.Catalog.ValidateChoice(appearance);
            if (appearance.IsShiny && !Gate.HasShiny(appearance.Breed))
                throw new InvalidOperationException("The household hasn't met a shiny one of this breed.");
            appearance = appearance.Settled(pets.Catalog);
            if (!CosmeticCatalog.CanWear(null, appearance, entitlements))
                throw new InvalidOperationException("This accessory is part of a pack the household doesn't own.");
            if (PetTrips.IsPresent(appearance.Accessory) && !trips.HasPresent(appearance.Accessory))
                throw new InvalidOperationException("This is a present from a friend the household hasn't met yet.");
            if (IsFull)
                throw new InvalidOperationException("The household is full.");

            var slot = SlotFor(FirstPetSlot);
            if (slot == 0)
                throw new InvalidOperationException("No free household slot is available for a pet.");

            var session = Wired(new PetSession(pets, store.Slot(slot), now));
            session.Adopt(name, appearance);
            // The best of its breed that came to the gate is the one that moves in, unless this one was born better.
            var best = Gate.FriendOf(appearance.Breed)?.Best;
            var born = BirthGifts.Born(PetProfile.SeedFor(session.State.TimeCheckpoint, slot));
            return Welcome(new HouseholdCompanion(slot, session.State.TimeCheckpoint, CompanionKind.Pet, null, session),
                best.HasValue && best.Value.Total > born.Total ? best : null);
        }

        // Household-wide progress toward a species' earned breeds: the saved record plus what every
        // current pet of the species shows.
        public SpeciesGoalProgress ProgressFor(Species species) => RecordFor(species).Progress;

        // Developer mode (Web, Editor and Development builds only): earned breeds count as earned. It is never
        // saved, so the household's real progress is untouched; premium breeds still come from entitlements,
        // which developer mode grants separately.
        public bool UnlockEarnedBreeds { get; set; }

        // Owned or earned, whether or not the art has shipped.
        public bool IsBreedUnlocked(PetBreed breed) =>
            PetUnlocks.IsUnlocked(pets.Catalog, breed, UnlockProgress(PetIds.SpeciesOf(breed)), OwnedProducts()) ||
            PetWish.IsWish(breed) && Wish.Owns(breed) || MetAtGate(breed);

        // Unlocked and its art is available now.
        public bool CanAdoptBreed(PetBreed breed) =>
            PetIds.IsDefined(breed) && pets.Catalog.TryGet(breed, out _) &&
            (PetUnlocks.CanAdopt(pets.Catalog, breed, UnlockProgress(PetIds.SpeciesOf(breed)), OwnedProducts()) ||
                PetWish.IsWish(breed) && Wish.Owns(breed) || MetAtGate(breed) && pets.Catalog.Get(breed).AvailableNow);

        // Every goal met while developer mode unlocks earned breeds; otherwise the household's real progress.
        private SpeciesGoalProgress UnlockProgress(Species species) =>
            UnlockEarnedBreeds ? EveryGoalMet : ProgressFor(species);

        private static readonly SpeciesGoalProgress EveryGoalMet = new SpeciesGoalProgress(int.MaxValue, 100, true, int.MaxValue);

        // Cares for a pet: time and care commit in one record write. Care that counts toward the species'
        // care day is saved in the manifest, and earned breeds unlocked by it are returned once.
        public PetCareOutcome ApplyPetCare(int slot, PetVerb verb) => ApplyPetCare(slot, verb, PetFood.Everyday);

        private PetCareOutcome ApplyPetCare(int slot, PetVerb verb, PetFood food)
        {
            var companion = AwakePet(slot);
            var species = companion.PetState.Species;
            var before = RecordFor(species);
            var care = companion.PetSession.ApplyCare(verb, food);
            var kind = PetCareDays.KindOf(pets.Catalog.Get(species), verb);
            // A care the pet refused (too poorly, or swatting the toy away when grumpy) counts for nothing.
            if (Refused(care.Cue))
                kind = PetCareKind.None;
            var rule = PetCareDays.RuleFor(species);
            var day = before.CareDays.Record(kind, PetCareDays.DayNumber(now()), rule.Meals, rule.Bedtime);
            var completed = day.Completed;
            AddPetCelebrations(slot, companion.PetSession.Reached, care.BecameGrown);
            if (!Refused(care.Cue))
                NoteProgress(ProgressRules.DeedsFor(PetCareProfile.For(species).TagsFor(verb), companion.PetState.Care?.LastReason ?? CareReason.None),
                    companion.PetSession.Reached.Count, false);
            if (kind == PetCareKind.Meal)
                NoteMeal(slot, WasTooFull(companion.PetState, verb) ? PetFood.Everyday : food);
            SaveProgress(species, before.WithCareDays(day.Days));
            return new PetCareOutcome(care.Cue, care.BecameGrown, completed, NewlyUnlocked(species, before));
        }

        // The free vet's visit for a pet under the weather or sick.
        public PetCareOutcome VisitPetVet(int slot) => PetAction(slot, session => session.VisitVet());

        // A medicine dose with a meal while the pet is recovering.
        public PetCareOutcome GivePetMedicine(int slot) => PetAction(slot, session => session.GiveMedicine());

        // A journal photo of the pet; Cue is Content when it was taken and Bored once today's three are taken.
        public PetCareOutcome TakePetPhoto(int slot, PhotoMoment moment)
        {
            var outcome = PetAction(slot, session =>
            {
                var photo = session.TakePhoto(moment);
                return (photo.Taken ? PetCue.Content : PetCue.Bored, photo.BecameGrown);
            });
            if (outcome.Cue == PetCue.Content)
                NoteProgress(new[] { Deed.Photo }, 0, true);
            return outcome;
        }

        // Away mode for a pet: up to 14 days, free. Any care brings the pet back to normal. A trip packed for tomorrow is
        // called off: nobody would be there to see it leave.
        public PetCareOutcome StartPetAway(int slot, TimeSpan duration)
        {
            var companion = AwakePet(slot);
            if (trips.Current?.Slot == companion.Slot)
                UnpackTrip();
            return PetAction(slot, session => (PetCue.Content, session.StartAway(duration)));
        }

        public PetCareOutcome EndPetAway(int slot) => PetAction(slot, session => (PetCue.Content, session.EndAway()));

        // The pet's care style (Gentle or Standard). It writes the pet's record only.
        public void SetPetCareStyle(int slot, CareStyle style) => AwakePet(slot).PetSession.SetCareStyle(style);

        // A new accessory, colour or coat for a pet (Decor in its room). A locked premium item can't be chosen; one saved
        // before a refund may stay while another part changes, and shows the free default until owned again. A new coat is
        // one of the pet's CoatChoices.
        public void SetPetAppearance(int slot, PetAppearance appearance)
        {
            if (appearance == null)
                throw new ArgumentNullException(nameof(appearance));

            var companion = AwakePet(slot);
            var current = companion.PetState.Appearance;
            if (appearance.Breed != current.Breed || appearance.WithShiny(false).SpecialCoatId != current.WithShiny(false).SpecialCoatId)
                throw new ArgumentException("A pet keeps its breed and its special coat.", nameof(appearance));
            if (appearance.IsShiny && !current.IsShiny && !CanShine(slot))
                throw new InvalidOperationException("The household hasn't met a shiny one of this breed.");
            pets.Catalog.ValidateChoice(appearance);
            if (appearance.Coat != current.Coat && !CoatChoices(slot).Contains(appearance.Coat))
                throw new InvalidOperationException("The household doesn't have this coat yet.");
            if (appearance.AccessoryAccent != current.AccessoryAccent && StarShop.ForPetColour(appearance.AccessoryAccent) is ShopItem colour &&
                !shopOwned.Contains(colour.Id))
                throw new InvalidOperationException("This colour is bought in the Star Shop.");
            if (!CosmeticCatalog.CanWear(current, appearance, entitlements))
                throw new InvalidOperationException("This accessory is part of a pack the household doesn't own.");
            if (PetTrips.IsPresent(appearance.Accessory) && appearance.Accessory != current.Accessory && !trips.HasPresent(appearance.Accessory))
                throw new InvalidOperationException("This is a present from a friend the household hasn't met yet.");
            companion.PetSession.SetAppearance(appearance);
        }

        // Playtest shortcut, like the nursery's Preview next day. A trip is over by then.
        public PetCareOutcome AdvancePetPreview(int slot, TimeSpan elapsed)
        {
            if (trips.Current?.Slot == slot)
                trips = trips.WithCurrent(trips.Current.OverBy(now().UtcTicks));
            var companion = AwakePet(slot);
            var species = companion.PetState.Species;
            var before = RecordFor(species);
            var grown = companion.PetSession.AdvancePreview(elapsed);
            hearts = hearts.Add(HeartsPerHour(), elapsed.TotalHours, now().UtcTicks);
            SkipCrownDays(slot, (int)Math.Round(elapsed.TotalDays));
            families = families.Earlier(elapsed);
            gate = Gate.Earlier(elapsed.TotalHours, GateSince());
            show = Show.Later((int)Math.Round(elapsed.TotalDays));
            AddPetCelebrations(slot, companion.PetSession.Reached, grown);
            SaveProgress(species, before);
            return new PetCareOutcome(PetCue.Content, grown, false, NewlyUnlocked(species, before));
        }

        // A pet action that is not a care verb: it advances the pet first, keeps what it reached as celebrations, and
        // saves the species' progress (Bond and growth), like care.
        private PetCareOutcome PetAction(int slot, Func<PetSession, (PetCue Cue, bool BecameGrown)> act)
        {
            var companion = AwakePet(slot);
            var species = companion.PetState.Species;
            var before = RecordFor(species);
            var result = act(companion.PetSession);
            AddPetCelebrations(slot, companion.PetSession.Reached, result.BecameGrown);
            SaveProgress(species, before);
            return new PetCareOutcome(result.Cue, result.BecameGrown, false, NewlyUnlocked(species, before));
        }

        private static bool Refused(PetCue cue) =>
            cue == PetCue.TooPoorly || cue == PetCue.PushesToyAway || cue == PetCue.MedicineNotNow || cue == PetCue.Napping;

        // Milestones reached and growing up, in order, as pending celebrations the pet's room plays once.
        private bool AddPetCelebrations(int slot, IReadOnlyList<MotorSkill> reached, bool grown)
        {
            var added = false;
            foreach (var skill in reached)
            {
                switch (skill)
                {
                    case MotorSkill.Pounce: added |= AddCelebration(slot, CompanionMilestone.Pounce); break;
                    case MotorSkill.Climb: added |= AddCelebration(slot, CompanionMilestone.Climb); break;
                    case MotorSkill.HighJump: added |= AddCelebration(slot, CompanionMilestone.HighJump); break;
                    case MotorSkill.Wheel: added |= AddCelebration(slot, CompanionMilestone.Wheel); break;
                    case MotorSkill.Tunnel: added |= AddCelebration(slot, CompanionMilestone.Tunnel); break;
                    case MotorSkill.HandTame: added |= AddCelebration(slot, CompanionMilestone.HandTame); break;
                    case MotorSkill.Fetch: added |= AddCelebration(slot, CompanionMilestone.Fetch); break;
                    case MotorSkill.LeashWalk: added |= AddCelebration(slot, CompanionMilestone.LeashWalk); break;
                    case MotorSkill.Agility: added |= AddCelebration(slot, CompanionMilestone.Agility); break;
                    case MotorSkill.DartsToGlass: added |= AddCelebration(slot, CompanionMilestone.DartsToGlass); break;
                    case MotorSkill.FollowsFinger: added |= AddCelebration(slot, CompanionMilestone.FollowsFinger); break;
                    case MotorSkill.HoopSwim: added |= AddCelebration(slot, CompanionMilestone.HoopSwim); break;
                    case MotorSkill.FirstBinky: added |= AddCelebration(slot, CompanionMilestone.FirstBinky); break;
                    case MotorSkill.HopCircuit: added |= AddCelebration(slot, CompanionMilestone.HopCircuit); break;
                    case MotorSkill.FlopOfTrust: added |= AddCelebration(slot, CompanionMilestone.FlopOfTrust); break;
                }
            }

            if (grown)
                added |= AddCelebration(slot, CompanionMilestone.Grown);
            return added;
        }

        // The pet's state advanced to now without any write, for Home's minute tick. A pet that is out is shown as it was
        // when it left.
        public PetState PreviewPetState(int slot)
        {
            var state = Find(slot)?.PetState;
            if (state == null || IsResting(slot) || IsAway(slot))
                return state;

            return pets.Step(state, now(), Helpers).State;
        }

        private HouseholdCompanion Welcome(HouseholdCompanion companion, BirthGifts? gifts = null, Action settle = null)
        {
            // A slot freed by a goodbye (in this session or before a relaunch) may still hold the last companion's
            // records in memory; a newcomer starts with none of them.
            ForgetSlot(companion.Slot);
            SettleHearts();
            if (companion.PetState != null)
                crowns = crowns.With(companion.Slot, PetCrown.New);
            pantry = pantry.Without(companion.Slot);
            if (gifts.HasValue)
                hearts = hearts.WithGifts(companion.Slot, gifts.Value);
            settle?.Invoke();
            companions.Add(companion);
            occupied.Add(companion.Slot);
            activeSlot = companion.Slot;
            WriteManifest();
            return companion;
        }

        // Drops every per-slot record (the companion that held the slot has gone).
        private void ForgetSlot(int slot)
        {
            signatures.Remove(slot);
            trims.Remove(slot);
            drops.Remove(slot);
            personalities.Remove(slot);
            traits.Remove(slot);
            toddlers.Remove(slot);
            kids.Remove(slot);
            schoolKids.Remove(slot);
            teens.Remove(slot);
            paths.Remove(slot);
            petJourneys.Remove(slot);
            profiles.Remove(slot);
            hearts = hearts.Without(slot);
            crowns = crowns.Without(slot, now().UtcTicks);
            families = families.Without(slot);
            LeaveShow(slot);
            friends.Remove(slot);
            wantsMet.Remove(slot);
            gifts.RemoveAll(gift => gift.Slot == slot);
            trips = trips.Without(slot);
            housemates = housemates.Without(slot);
        }

        // A pet that is home and awake. Its trip is moved on to now first, so care after a trip never reaches the pet before
        // the trip has been counted.
        private HouseholdCompanion AwakePet(int slot)
        {
            var companion = Find(slot) ?? throw new ArgumentException($"Slot {slot} has no companion.", nameof(slot));
            if (companion.PetSession?.State == null)
                throw new InvalidOperationException("This companion is not a pet that can be cared for.");
            if (IsResting(slot))
                throw new InvalidOperationException("This companion is resting.");
            SettleHearts();
            if (trips.Current?.Slot == slot)
                SettleTrip();
            if (IsAway(slot))
                throw new InvalidOperationException("This pet is out on a trip.");
            return companion;
        }

        // Saves the species' progress and any new celebration. The pet's record is already saved, so a failed
        // manifest write keeps both in memory for the next write, which is retried with the next change. An
        // unchanged manifest is not rewritten.
        private void SaveProgress(Species species, SpeciesRecord updated)
        {
            speciesRecords[species] = updated;
            WriteManifest();
        }

        private IReadOnlyList<PetBreed> NewlyUnlocked(Species species, SpeciesRecord before)
        {
            var after = RecordFor(species).Progress;
            var unlocked = new List<PetBreed>();
            foreach (var breed in pets.Catalog.BreedsOf(species))
            {
                if (breed.Unlock == BreedUnlock.Earned && breed.Goal.HasValue &&
                    !PetUnlocks.IsGoalMet(breed.Goal.Value, before.Progress) && PetUnlocks.IsGoalMet(breed.Goal.Value, after))
                    unlocked.Add(breed.Breed);
            }

            return unlocked.AsReadOnly();
        }

        // The stored record merged with every readable pet of the species.
        private SpeciesRecord RecordFor(Species species)
        {
            var record = speciesRecords.TryGetValue(species, out var stored) ? stored : SpeciesRecord.Empty(species);
            foreach (var companion in companions)
                record = record.WithPet(companion.PetState);
            return record;
        }

        private ICollection<string> OwnedProducts()
        {
            var owned = entitlements.Owned;
            return owned == null ? (ICollection<string>)Array.Empty<string>() : owned.ToList();
        }

        // Makes another companion active. It does not advance time.
        public void Switch(int slot)
        {
            var companion = Find(slot) ?? throw new ArgumentException($"Slot {slot} has no companion.", nameof(slot));
            if (!companion.IsReadable)
                throw new InvalidOperationException("This save couldn't be opened.");
            if (IsResting(slot))
                throw new InvalidOperationException("This companion is resting.");
            if (activeSlot == slot)
                return;

            var previous = activeSlot;
            activeSlot = slot;
            try
            {
                WriteManifest();
            }
            catch
            {
                activeSlot = previous;
                throw;
            }
        }

        // The companion's state advanced to now without any write, for Home's minute tick. A resting
        // companion is shown as it was when it began to rest.
        public BabyState PreviewState(int slot)
        {
            var state = Find(slot)?.State;
            if (state == null || IsResting(slot))
                return state;

            return simulation.Advance(state, now(), Helpers).State;
        }

        // Keeps wakeSlot in a room and lets restSlot rest instead, by swapping their places in Home order.
        // The companion that goes to rest first advances to now, so its awake time counts; the woken one gets
        // one normal capped advance. The swap is saved in the manifest; neither record stores the lock.
        public void SwapResting(int wakeSlot, int restSlot)
        {
            var waking = Find(wakeSlot) ?? throw new ArgumentException($"Slot {wakeSlot} has no companion.", nameof(wakeSlot));
            var resting = Find(restSlot) ?? throw new ArgumentException($"Slot {restSlot} has no companion.", nameof(restSlot));
            if (!IsResting(wakeSlot))
                throw new InvalidOperationException("Only a resting companion can be woken.");
            if (IsResting(restSlot))
                throw new InvalidOperationException("That companion is already resting.");
            if (!waking.IsReadable)
                throw new InvalidOperationException("This save couldn't be opened.");
            if (manifestFromNewerBuild)
                throw new InvalidOperationException("This home was saved by a newer version of BAIby. Update the game to choose who rests.");
            StayingIn(restSlot);

            // Commit the awake time first, and the hearts earned in it. If this write fails nothing has moved.
            SettleHearts();
            if (resting.IsReadable)
                Refresh(resting);

            var wakeIndex = companions.IndexOf(waking);
            var restIndex = companions.IndexOf(resting);
            var previousActive = activeSlot;
            companions[wakeIndex] = resting;
            companions[restIndex] = waking;
            if (activeSlot == restSlot)
                activeSlot = wakeSlot;
            try
            {
                WriteManifest();
            }
            catch
            {
                companions[wakeIndex] = waking;
                companions[restIndex] = resting;
                activeSlot = previousActive;
                throw;
            }

            // The woken companion's one capped advance. If it fails it is retried with the next advance.
            if (Refresh(waking))
                WriteManifest();
        }

        public bool HasCelebrations(int slot) => celebrations.Exists(celebration => celebration.Slot == slot);

        // Returns the milestones reached while this companion was off screen, once.
        public IReadOnlyList<CompanionMilestone> TakeCelebrations(int slot)
        {
            var taken = new List<CompanionMilestone>();
            foreach (var celebration in celebrations)
            {
                if (celebration.Slot == slot)
                    taken.Add(celebration.Milestone);
            }

            if (taken.Count == 0)
                return taken.AsReadOnly();

            var previous = new List<PendingCelebration>(celebrations);
            celebrations.RemoveAll(celebration => celebration.Slot == slot);
            try
            {
                WriteManifest();
            }
            catch
            {
                celebrations.Clear();
                celebrations.AddRange(previous);
                throw;
            }

            return taken.AsReadOnly();
        }

        // Frees the slot and keeps a keepsake. The keepsake is written with the companion marked as
        // leaving, then the record is deleted, then the manifest is written without the companion.
        // A launch after an interruption finishes the goodbye with exactly one keepsake.
        public void SayGoodbye(int slot)
        {
            var companion = Find(slot);
            if (companion == null && leaving.Contains(slot))
            {
                // The record is already gone and only the final manifest write failed: retry it.
                WriteManifest();
                return;
            }

            if (companion == null)
                throw new ArgumentException($"Slot {slot} has no companion.", nameof(slot));
            if (!companion.IsReadable)
                throw new InvalidOperationException("A save that couldn't be opened is kept, not removed.");
            if (IsResting(slot) && !leaving.Contains(slot))
                throw new InvalidOperationException("A resting companion is kept as it is. Wake them to say goodbye.");
            if (manifestFromNewerBuild)
                throw new InvalidOperationException("This home was saved by a newer version of BAIby. Update the game to say goodbye.");

            if (!leaving.Contains(slot))
            {
                StayingIn(slot);
                SettleHearts();
                var keepsake = KeepsakeOf(companion);
                // A pet's Bond and growth stay with its species, so earned breeds outlive the goodbye.
                var pet = companion.PetState;
                SpeciesRecord stored = null;
                var hadRecord = pet != null && speciesRecords.TryGetValue(pet.Species, out stored);
                if (pet != null)
                    speciesRecords[pet.Species] = RecordFor(pet.Species);
                keepsakes.Add(keepsake);
                leaving.Add(slot);
                try
                {
                    WriteManifest();
                }
                catch
                {
                    keepsakes.Remove(keepsake);
                    leaving.Remove(slot);
                    if (hadRecord)
                        speciesRecords[pet.Species] = stored;
                    else if (pet != null)
                        speciesRecords.Remove(pet.Species);
                    throw;
                }
            }

            store.DeleteSlot(slot);
            companions.Remove(companion);
            occupied.Remove(slot);
            celebrations.RemoveAll(celebration => celebration.Slot == slot);
            ForgetSlot(slot);
            if (activeSlot == slot)
                activeSlot = FirstReadableSlot();

            // Until this write succeeds the stored manifest still marks the slot as leaving, so the slot
            // is not offered for adoption in this session. A successful write releases it.
            WriteManifest();
        }

        // Advances every readable companion to now. Milestones of companions that are not on screen
        // are kept as pending celebrations; the active companion's unlocks are returned when it is shown.
        // Resting companions are skipped: they neither decay nor write. A companion that has just woken gets
        // its one normal capped advance here.
        public (bool UnlockedSitting, bool UnlockedCrawling, bool UnlockedWalking) AdvanceAll(bool activeOnScreen = true)
        {
            var shown = (false, false, false);
            var added = false;
            Exception failure = null;
            var shownSlot = Active?.Slot ?? 0;
            var earned = hearts.Hours;
            SettleHearts();
            // The jar is written with the pets' needs: filled again after a relaunch, from needs that have dropped since, it
            // would hold less.
            var filled = hearts.Hours > earned;
            try
            {
                SettleTrip();
            }
            catch (Exception error)
            {
                failure = error;
            }

            foreach (var companion in companions)
            {
                if (!companion.IsReadable || IsResting(companion.Slot) || IsAway(companion.Slot))
                    continue;

                try
                {
                    if (companion.PetSession != null)
                    {
                        // A pet's growth always waits as a celebration; its room plays it.
                        added |= Refresh(companion);
                        continue;
                    }

                    var unlocked = companion.Session.Refresh();
                    if (activeOnScreen && companion.Slot == shownSlot)
                        shown = unlocked;
                    else
                        added |= AddCelebrations(companion.Slot, unlocked) | AddFirstWords(companion);
                }
                catch (Exception error)
                {
                    // Keep advancing the others; the first failure is reported after the manifest write.
                    if (failure == null)
                        failure = error;
                }
            }

            // A failed advance returns nothing to the caller, so the on-screen companion's unlocks wait as
            // a pending celebration instead. Its record already holds the milestone, which is never
            // reported again.
            if (failure != null && activeOnScreen && shownSlot != 0)
                added |= AddCelebrations(shownSlot, shown);

            if (added || filled)
            {
                try
                {
                    WriteManifest();
                }
                catch (Exception error)
                {
                    // The celebrations stay in memory and are written with the next manifest.
                    if (failure == null)
                    {
                        failure = error;
                        if (activeOnScreen && shownSlot != 0)
                            AddCelebrations(shownSlot, shown);
                    }
                }
            }

            if (failure != null)
                ExceptionDispatchInfo.Capture(failure).Throw();

            return shown;
        }

        // Advances one companion to now and keeps what it reached as pending celebrations.
        private bool Refresh(HouseholdCompanion companion)
        {
            if (companion.PetSession != null)
            {
                var grown = companion.PetSession.Refresh();
                return AddPetCelebrations(companion.Slot, companion.PetSession.Reached, grown) | NoteFeeder(companion);
            }

            return companion.Session != null &&
                (AddCelebrations(companion.Slot, companion.Session.Refresh()) | AddFirstWords(companion));
        }

        // First words reached while a baby was off screen wait as a celebration.
        private bool AddFirstWords(HouseholdCompanion companion) =>
            companion.Session != null && companion.Session.TakeFirstWords() &&
            AddCelebration(companion.Slot, CompanionMilestone.FirstWords);

        private Keepsake KeepsakeOf(HouseholdCompanion companion)
        {
            var pet = companion.PetState;
            if (pet != null)
                return new Keepsake(pet.Name, companion.AdoptedAt, now(), pet.Age, pet.Stage, pet.Appearance);

            var state = companion.State;
            return new Keepsake(state.Name, companion.AdoptedAt, now(), state.Age, HouseholdRules.StageOf(state), state.Appearance);
        }

        private bool AddCelebrations(int slot, (bool Sitting, bool Crawling, bool Walking) unlocked)
        {
            var added = false;
            if (unlocked.Sitting)
                added |= AddCelebration(slot, CompanionMilestone.Sitting);
            if (unlocked.Crawling)
                added |= AddCelebration(slot, CompanionMilestone.Crawling);
            if (unlocked.Walking)
                added |= AddCelebration(slot, CompanionMilestone.Walking);
            return added;
        }

        private bool AddCelebration(int slot, CompanionMilestone milestone)
        {
            if (celebrations.Exists(celebration => celebration.Slot == slot && celebration.Milestone == milestone))
                return false;

            celebrations.Add(new PendingCelebration(slot, milestone));
            return true;
        }

        private Dictionary<int, HouseholdCompanion> ProbeSlots()
        {
            // PlayerPrefs cannot list keys, so every physical slot is probed. Each record says what it
            // holds by its root element, so a slot opens as a baby or a pet whatever the manifest says.
            var probed = new Dictionary<int, HouseholdCompanion>();
            for (var slot = 1; slot <= HouseholdRules.PhysicalSlots; slot++)
            {
                var saves = store.Slot(slot);
                var primary = saves.Read();
                var backup = saves.ReadBackup();
                if (primary == null && backup == null)
                    continue;

                occupied.Add(slot);
                var kind = KindOf(primary) ?? KindOf(backup);
                try
                {
                    probed.Add(slot, kind == CompanionKind.Pet
                        ? new HouseholdCompanion(slot, default, CompanionKind.Pet, null, Wired(new PetSession(pets, saves, now)))
                        : new HouseholdCompanion(slot, default, CompanionKind.Baby, Wired(new BabySession(simulation, saves, now)),
                            null));
                }
                catch (InvalidDataException)
                {
                    // Unreadable: kept as an occupied slot without a session.
                    probed.Add(slot, Unreadable(slot, kind));
                }
                catch (NotSupportedException)
                {
                    // Written by a newer build: kept as an occupied slot without a session.
                    probed.Add(slot, Unreadable(slot, kind));
                }
            }

            return probed;
        }

        // Every session reads the household's helpers at each advance.
        private BabySession Wired(BabySession session)
        {
            session.Helpers = () => Helpers;
            session.TalkTyping = () => talkTyping;
            session.CarerLevel = () => Progress.Level;
            session.ShopOwns = outfit => StarShop.ForOutfit(outfit) is ShopItem item && shopOwned.Contains(item.Id);
            return session;
        }

        private PetSession Wired(PetSession session)
        {
            session.Helpers = () => Helpers;
            return session;
        }

        private static HouseholdCompanion Unreadable(int slot, CompanionKind? kind) =>
            new HouseholdCompanion(slot, default, kind ?? CompanionKind.Baby, null, null);

        // A record's kind from its root element: <pet ...> or <baby ...>. Null when the payload is missing
        // or too damaged to tell.
        private static CompanionKind? KindOf(string payload)
        {
            if (payload == null)
                return null;

            var text = payload.TrimStart();
            if (text.StartsWith("<pet", StringComparison.Ordinal))
                return CompanionKind.Pet;
            if (text.StartsWith("<baby", StringComparison.Ordinal))
                return CompanionKind.Baby;
            return null;
        }

        private HouseholdManifest ReadManifest(out bool trusted)
        {
            trusted = false;
            storedManifest = store.ReadManifest();
            var backup = store.ReadManifestBackup();
            var manifest = TryDecode(storedManifest, out var primaryNewer);
            var fallback = TryDecode(backup, out var backupNewer);
            // Writing would replace the newer primary, and the write after that its backup.
            manifestFromNewerBuild = primaryNewer || backupNewer;
            if (manifest != null)
            {
                trusted = true;
                lastValidManifest = storedManifest;
                return manifest;
            }

            if (fallback != null)
                lastValidManifest = backup;
            return fallback;
        }

        private static HouseholdManifest TryDecode(string payload, out bool newer)
        {
            newer = false;
            if (payload == null)
                return null;

            try
            {
                return HouseholdManifestCodec.Decode(payload);
            }
            catch (InvalidDataException)
            {
                return null;
            }
            catch (NotSupportedException)
            {
                newer = true;
                return null;
            }
        }

        private void Rebuild(Dictionary<int, HouseholdCompanion> sessions)
        {
            for (var slot = 1; slot <= HouseholdRules.PhysicalSlots; slot++)
            {
                if (occupied.Contains(slot))
                    AddProbed(slot, sessions, null, null);
            }

            activeSlot = FirstReadableSlot();
        }

        private void Reconcile(HouseholdManifest manifest, bool trusted, Dictionary<int, HouseholdCompanion> sessions)
        {
            foreach (var entry in manifest.Companions)
            {
                if (entry.Leaving && trusted)
                {
                    // Finish an interrupted goodbye. Its keepsake was written before the record was touched.
                    // A goodbye is only finished from the primary manifest: a stale backup could name a
                    // slot that has since been reused.
                    if (occupied.Remove(entry.Slot))
                    {
                        store.DeleteSlot(entry.Slot);
                        sessions.Remove(entry.Slot);
                    }

                    // Until a manifest without it is written, the slot is not offered for adoption.
                    leaving.Add(entry.Slot);
                    continue;
                }

                // A listed slot without a record has nothing left to show.
                if (occupied.Contains(entry.Slot))
                    AddProbed(entry.Slot, sessions, entry.AdoptedAt, entry.Kind);
            }

            // Records the manifest does not list, for example after an interrupted adoption.
            for (var slot = 1; slot <= HouseholdRules.PhysicalSlots; slot++)
            {
                if (occupied.Contains(slot) && Find(slot) == null)
                    AddProbed(slot, sessions, null, null);
            }

            foreach (var celebration in manifest.Celebrations)
            {
                var companion = Find(celebration.Slot);
                if (companion != null && companion.IsReadable)
                    celebrations.Add(celebration);
            }

            keepsakes.AddRange(manifest.Keepsakes);
            helpersOff.AddRange(manifest.HelpersOff);
            talkTyping = manifest.TalkTyping;
            petRoomTheme = manifest.PetRoomTheme;
            reminderMoments.Clear();
            reminderMoments.AddRange(manifest.ReminderMoments);
            progress = manifest.Progress;
            visits = manifest.Visits;
            shopOwned.Clear();
            shopOwned.AddRange(manifest.ShopOwned);
            signatures.Clear();
            foreach (var pair in manifest.Signatures)
                signatures[pair.Key] = pair.Value;
            trims.Clear();
            foreach (var pair in manifest.Trims)
                trims[pair.Key] = pair.Value;
            gifts.Clear();
            gifts.AddRange(manifest.Gifts);
            drops.Clear();
            foreach (var pair in manifest.Drops)
                drops[pair.Key] = pair.Value;
            personalities.Clear();
            foreach (var pair in manifest.Personalities)
                personalities[pair.Key] = pair.Value;
            traits.Clear();
            foreach (var pair in manifest.Traits)
                traits[pair.Key] = pair.Value;
            toddlers.Clear();
            foreach (var pair in manifest.Toddlers)
                toddlers[pair.Key] = pair.Value;
            kids.Clear();
            foreach (var pair in manifest.Kids)
                kids[pair.Key] = pair.Value;
            schoolKids.Clear();
            foreach (var pair in manifest.SchoolKids)
                schoolKids[pair.Key] = pair.Value;
            teens.Clear();
            foreach (var pair in manifest.Teens)
                teens[pair.Key] = pair.Value;
            teenCrush = manifest.TeenCrush;
            paths.Clear();
            foreach (var pair in manifest.Paths)
                paths[pair.Key] = pair.Value;
            petJourneys.Clear();
            foreach (var pair in manifest.PetJourneys)
                petJourneys[pair.Key] = pair.Value;
            profiles.Clear();
            foreach (var pair in manifest.Profiles)
                profiles[pair.Key] = pair.Value;
            hearts = manifest.Hearts;
            crowns = manifest.Crowns;
            pantry = manifest.Pantry;
            families = manifest.Families;
            gate = manifest.Gate;
            fame = manifest.Fame;
            show = manifest.Show;
            friends.Clear();
            foreach (var record in manifest.Friends)
            {
                if (!friends.TryGetValue(record.Slot, out var mine))
                    friends[record.Slot] = mine = new Dictionary<int, FriendRecord>();
                mine[record.Friend.Index] = record.Friend;
            }
            palettes.Clear();
            palettes.AddRange(manifest.Palettes);
            upgrades = manifest.Upgrades;
            homeBuilt = manifest.HomeBuilt;
            neighboursMet = manifest.NeighboursMet;
            shelter = manifest.Shelter;
            familyAlbum = manifest.FamilyAlbum;
            housemates = manifest.Housemates;
            wish = manifest.Wish;
            journey = manifest.Journey;
            trips = manifest.Trips;
            tripReminder = manifest.TripReminder;
            babyReminder = manifest.BabyReminder;
            wantsMet.Clear();
            foreach (var pair in manifest.WantsMet)
                wantsMet[pair.Key] = pair.Value;
            foreach (var record in manifest.SpeciesRecords)
                speciesRecords[record.Species] = record;
            // A finished goodbye takes the pet's records along, as SayGoodbye does.
            foreach (var slot in leaving)
                ForgetSlot(slot);
            CreditCrowns();
            var active = Find(manifest.ActiveSlot);
            activeSlot = active != null && active.IsReadable ? active.Slot : FirstReadableSlot();
        }

        // knownKind is the manifest's word for the slot. It only names an unreadable slot's kind: a
        // readable record's own root element wins.
        private void AddProbed(int slot, Dictionary<int, HouseholdCompanion> sessions, DateTimeOffset? adoptedAt,
            CompanionKind? knownKind)
        {
            sessions.TryGetValue(slot, out var probed);
            var kind = probed != null && probed.IsReadable ? probed.Kind : knownKind ?? probed?.Kind ?? CompanionKind.Baby;
            companions.Add(new HouseholdCompanion(slot, adoptedAt ?? EstimateAdoption(probed), kind,
                probed?.Session, probed?.PetSession));
        }

        // Records do not store the adoption date, so a rebuilt entry estimates it from age.
        private DateTimeOffset EstimateAdoption(HouseholdCompanion probed)
        {
            DateTimeOffset checkpoint;
            TimeSpan age;
            if (probed?.State != null)
            {
                checkpoint = probed.State.TimeCheckpoint;
                age = probed.State.Age;
            }
            else if (probed?.PetState != null)
            {
                checkpoint = probed.PetState.TimeCheckpoint;
                age = probed.PetState.Age;
            }
            else
            {
                return now();
            }

            var ticks = checkpoint.UtcDateTime.Ticks;
            return new DateTimeOffset(ticks > age.Ticks ? ticks - age.Ticks : ticks, TimeSpan.Zero);
        }

        // Pets start at slot 2: slot 1 is the original baby key that older builds read.
        private const int FirstPetSlot = 2;

        // A free slot for an adoption: with a baby on its way (Nest), one that leaves a slot for it.
        private int SlotFor(int firstSlot)
        {
            var slot = FindFreeSlot(firstSlot);
            return slot < FirstPetSlot || Nest == null || FindFreeSlot(slot + 1) != 0 ? slot : 0;
        }

        private int FindFreeSlot(int firstSlot)
        {
            for (var slot = firstSlot; slot <= HouseholdRules.PhysicalSlots; slot++)
            {
                if (occupied.Contains(slot) || leaving.Contains(slot))
                    continue;

                // Never overwrite bytes that appeared after the launch probe.
                var saves = store.Slot(slot);
                if (saves.Read() != null || saves.ReadBackup() != null)
                {
                    occupied.Add(slot);
                    continue;
                }

                return slot;
            }

            return 0;
        }

        // The first companion that can open, skipping resting ones.
        private int FirstReadableSlot()
        {
            var capacity = Capacity;
            for (var i = 0; i < companions.Count && i < capacity; i++)
            {
                if (companions[i].IsReadable)
                    return companions[i].Slot;
            }

            return 0;
        }

        // Species with a stored record or a readable pet, in ID order so the manifest encodes stably.
        private IEnumerable<Species> SpeciesWithProgress()
        {
            var species = new SortedSet<Species>(speciesRecords.Keys);
            foreach (var companion in companions)
            {
                if (companion.PetState != null)
                    species.Add(companion.PetState.Species);
            }

            return species;
        }

        private HouseholdCompanion Find(int slot)
        {
            foreach (var companion in companions)
            {
                if (companion.Slot == slot)
                    return companion;
            }

            return null;
        }

        private void WriteManifest()
        {
            if (manifestFromNewerBuild)
                return;

            var entries = new List<HouseholdEntry>();
            foreach (var companion in companions)
                entries.Add(new HouseholdEntry(companion.Slot, companion.AdoptedAt, leaving.Contains(companion.Slot),
                    companion.Slot == 1 ? CompanionKind.Baby : companion.Kind));

            // Each species keeps the best Bond and growth its pets have shown, so a goodbye never loses them.
            var records = new List<SpeciesRecord>();
            foreach (var species in SpeciesWithProgress())
                records.Add(RecordFor(species));

            var manifest = new HouseholdManifest(entries, activeSlot, celebrations, keepsakes, records);
            if (helpersOff.Count > 0)
                manifest = manifest.WithHelpersOff(helpersOff);
            if (talkTyping)
                manifest = manifest.WithTalkTyping(true);
            if (reminderMoments.Count > 0)
                manifest = manifest.WithReminderMoments(reminderMoments);
            if (progress.LifetimeStars > 0)
                manifest = manifest.WithProgress(progress);
            if (!visits.IsEmpty)
                manifest = manifest.WithVisits(visits);
            if (shopOwned.Count > 0)
                manifest = manifest.WithShopOwned(shopOwned);
            // Only the signatures of companions still in the household.
            var kept = new Dictionary<int, string>();
            foreach (var pair in signatures)
            {
                if (companions.Exists(c => c.Slot == pair.Key))
                    kept[pair.Key] = pair.Value;
            }

            if (kept.Count > 0)
                manifest = manifest.WithSignatures(kept);
            var keptTrims = new Dictionary<int, long>();
            foreach (var pair in trims)
            {
                if (companions.Exists(c => c.Slot == pair.Key))
                    keptTrims[pair.Key] = pair.Value;
            }

            if (keptTrims.Count > 0)
                manifest = manifest.WithTrims(keptTrims);
            gifts.RemoveAll(g => !companions.Exists(c => c.Slot == g.Slot));
            var keptGifts = gifts;
            var keptMet = new Dictionary<int, long>();
            foreach (var pair in wantsMet)
            {
                if (companions.Exists(c => c.Slot == pair.Key))
                    keptMet[pair.Key] = pair.Value;
            }

            if (keptGifts.Count > 0 || keptMet.Count > 0)
                manifest = manifest.WithGifts(keptGifts, keptMet);
            var keptDrops = new Dictionary<int, DropRecord>();
            foreach (var pair in drops)
            {
                if (companions.Exists(c => c.Slot == pair.Key))
                    keptDrops[pair.Key] = pair.Value;
            }

            if (keptDrops.Count > 0 || palettes.Count > 0)
                manifest = manifest.WithDrops(keptDrops, palettes);
            if (!upgrades.IsEmpty)
                manifest = manifest.WithUpgrades(upgrades);
            if (homeBuilt > 0)
                manifest = manifest.WithHomeBuilt(homeBuilt);
            if (neighboursMet > 0)
                manifest = manifest.WithNeighboursMet(neighboursMet);
            if (!shelter.IsEmpty)
                manifest = manifest.WithShelter(shelter);
            if (!familyAlbum.IsEmpty)
                manifest = manifest.WithFamilyAlbum(familyAlbum);
            var livesHere = housemates;
            foreach (var (first, second, _) in housemates.Pairs)
                foreach (var slot in new[] { first, second })
                    if (!companions.Exists(c => c.Slot == slot))
                        livesHere = livesHere.Without(slot);
            if (!livesHere.IsEmpty)
                manifest = manifest.WithHousemates(livesHere);
            if (wish != null && !wish.IsEmpty)
                manifest = manifest.WithWish(wish);
            if (!journey.IsEmpty)
                manifest = manifest.WithJourney(journey);
            var keptMinds = new Dictionary<int, Personality>();
            foreach (var pair in personalities)
            {
                if (companions.Exists(c => c.Slot == pair.Key))
                    keptMinds[pair.Key] = pair.Value;
            }

            if (keptMinds.Count > 0)
                manifest = manifest.WithPersonalities(keptMinds);
            var keptTraits = new Dictionary<int, TraitRecord>();
            foreach (var pair in traits)
            {
                if (companions.Exists(c => c.Slot == pair.Key))
                    keptTraits[pair.Key] = pair.Value;
            }

            if (keptTraits.Count > 0)
                manifest = manifest.WithTraits(keptTraits);
            var keptToddlers = new Dictionary<int, ToddlerRecord>();
            foreach (var pair in toddlers)
            {
                if (companions.Exists(c => c.Slot == pair.Key))
                    keptToddlers[pair.Key] = pair.Value;
            }

            if (keptToddlers.Count > 0)
                manifest = manifest.WithToddlers(keptToddlers);
            var keptKids = new Dictionary<int, KidRecord>();
            foreach (var pair in kids)
            {
                if (companions.Exists(c => c.Slot == pair.Key))
                    keptKids[pair.Key] = pair.Value;
            }

            if (keptKids.Count > 0)
                manifest = manifest.WithKids(keptKids);
            var keptSchool = new Dictionary<int, SchoolRecord>();
            foreach (var pair in schoolKids)
            {
                if (companions.Exists(c => c.Slot == pair.Key))
                    keptSchool[pair.Key] = pair.Value;
            }

            if (keptSchool.Count > 0)
                manifest = manifest.WithSchoolKids(keptSchool);
            var keptTeens = new Dictionary<int, TeenRecord>();
            foreach (var pair in teens)
            {
                if (companions.Exists(c => c.Slot == pair.Key))
                    keptTeens[pair.Key] = pair.Value;
            }

            if (keptTeens.Count > 0 || teenCrush)
                manifest = manifest.WithTeens(keptTeens, teenCrush);
            var keptPaths = new Dictionary<int, LifePath>();
            foreach (var pair in paths)
            {
                if (companions.Exists(c => c.Slot == pair.Key))
                    keptPaths[pair.Key] = pair.Value;
            }

            if (keptPaths.Count > 0)
                manifest = manifest.WithPaths(keptPaths);
            var keptJourneys = new Dictionary<int, PetJourneyRecord>();
            foreach (var pair in petJourneys)
            {
                if (companions.Exists(c => c.Slot == pair.Key))
                    keptJourneys[pair.Key] = pair.Value;
            }

            if (keptJourneys.Count > 0)
                manifest = manifest.WithPetJourneys(keptJourneys);
            var keptProfiles = new Dictionary<int, PetProfile>();
            foreach (var pair in profiles)
            {
                if (companions.Exists(c => c.Slot == pair.Key))
                    keptProfiles[pair.Key] = pair.Value;
            }

            if (keptProfiles.Count > 0)
                manifest = manifest.WithProfiles(keptProfiles);
            foreach (var slot in hearts.Levels.Keys.Union(hearts.Jar.Keys).Union(hearts.Gifts.Keys).ToList())
            {
                if (!companions.Exists(c => c.Slot == slot))
                    hearts = hearts.Without(slot);
            }

            if (!hearts.IsEmpty)
                manifest = manifest.WithHearts(hearts);
            foreach (var slot in crowns.Pets.Keys.ToList())
            {
                if (!companions.Exists(c => c.Slot == slot))
                    crowns = crowns.Without(slot, now().UtcTicks);
            }

            foreach (var slot in pantry.Foods.Keys.ToList())
            {
                if (!companions.Exists(c => c.Slot == slot))
                    pantry = pantry.Without(slot);
            }

            if (!pantry.IsEmpty)
                manifest = manifest.WithPantry(pantry);
            if (!crowns.IsEmpty)
                manifest = manifest.WithCrowns(crowns);
            foreach (var slot in families.Children.Keys.Union(families.Breaks.Keys).ToList())
            {
                if (!companions.Exists(c => c.Slot == slot))
                    families = families.Without(slot);
            }

            if (!families.IsEmpty)
                manifest = manifest.WithFamilies(families);
            if (gate != null && (gate.Count > 0 || gate.Friends.Count > 0))
                manifest = manifest.WithGate(gate);
            // Every pet's best so far is kept before anything can take the pet away.
            fame = Fame;
            if (!fame.IsEmpty)
                manifest = manifest.WithFame(fame);
            if (show != null && !show.IsEmpty)
                manifest = manifest.WithShow(show);
            var keptFriends = new List<SlotFriend>();
            foreach (var pair in friends)
            {
                if (!companions.Exists(c => c.Slot == pair.Key))
                    continue;
                foreach (var friend in pair.Value.Values)
                    keptFriends.Add(new SlotFriend(pair.Key, friend));
            }

            if (keptFriends.Count > 0)
                manifest = manifest.WithFriends(keptFriends);
            if (petRoomTheme != NurseryTheme.Sage)
                manifest = manifest.WithPetRoomTheme(petRoomTheme);
            foreach (var slot in trips.Travellers)
            {
                if (!companions.Exists(c => c.Slot == slot))
                    trips = trips.Without(slot);
            }

            if (!trips.IsEmpty)
                manifest = manifest.WithTrips(trips);
            if (tripReminder)
                manifest = manifest.WithTripReminder(true);
            if (babyReminder)
                manifest = manifest.WithBabyReminder(true);
            var payload = HouseholdManifestCodec.Encode(manifest);
            if (payload != storedManifest)
            {
                store.WriteManifest(payload, lastValidManifest);
                storedManifest = payload;
                lastValidManifest = payload;
            }

            // The stored manifest no longer names finished goodbyes, so their slots are free again.
            leaving.RemoveWhere(slot => Find(slot) == null);
        }
    }
}
