using System;
using System.Collections.Generic;
using System.Linq;
using BAIby.Simulation;
using BAIby.Simulation.Pets;

namespace BAIby.Application
{
    // Why a pet can't go on stage now (None: it can). Tomorrow: it has performed today. Taken: another pet is in this week's show.
    public enum ShowWait { None, Closed, Ribbon, Taken, Tomorrow, Resting, Out, Poorly }

    // What a performance brought.
    public sealed class ShowTurn
    {
        public ShowTurn(int points, bool fits, int? placeBefore, int place)
        {
            Points = points;
            Fits = fits;
            PlaceBefore = placeBefore;
            Place = place;
        }

        public int Points { get; }
        // It is what this week's judges look for.
        public bool Fits { get; }
        // Null for the first one, which entered it.
        public int? PlaceBefore { get; }
        public int Place { get; }
    }

    // The Ribbon Show (docs/ribbon-show.md), the household's side.
    public sealed partial class HouseholdSession
    {
        private ShowRecord show;
        private (PetState Saved, long Minute, bool Ill) illness;

        // Until a pet has performed it is a fresh one with a new seed.
        public ShowRecord Show => show ?? (show = ShowRecord.Start(NewWishSeed()));

        // It opens with the home's first title. A ribbon that waits can be taken whoever lives here.
        public bool ShowOpen => Fame.Titles > 0 && GateHosts().Count > 0 || ShowIsOver;

        // This week and the day of it. A clock set back doesn't bring an entry's days back.
        public (int Week, int Day) ShowToday
        {
            get
            {
                var today = RibbonShow.WeekOf(PetCareDays.DayNumber(now()) + Show.Skipped);
                var entry = Show.Entry;
                return entry != null && (today.Week < entry.Week || today.Week == entry.Week && today.Day < entry.From) ? (entry.Week, entry.From) : today;
            }
        }

        public ShowTheme ShowTheme => RibbonShow.ThemeOf(ShowToday.Week);

        // The entry's week is over, and its ribbon waits.
        public bool ShowIsOver => Show.Entry != null && Show.Entry.Week < ShowToday.Week;

        // This week's entry; null while no pet is in the show.
        public ShowEntry ShowEntry => ShowIsOver ? null : Show.Entry;

        // When this week's show ends: midnight after Sunday.
        public DateTimeOffset ShowEndsAt
        {
            get
            {
                var today = now();
                return new DateTimeOffset(today.Date, today.Offset).AddDays(RibbonShow.Days - ShowToday.Day);
            }
        }

        // The score board as it stands, or the last one of a show that is over. Null while no pet is in it.
        public IReadOnlyList<ShowPlace> ShowBoard =>
            Show.Entry == null ? null : RibbonShow.Board(Show.Seed, Show.Entry, pets.Catalog, ShowIsOver ? RibbonShow.Days - 1 : ShowToday.Day);

        // The pets that could be sent, the best for this week first.
        public IReadOnlyList<(ShowPet Pet, bool Fits)> ShowPets => GateHosts().Select(c => ShowPetOf(c.Slot))
            .Select(pet => (Pet: pet, Fits: RibbonShow.Fits(ShowTheme, pet))).OrderByDescending(one => RibbonShow.PointsFor(one.Pet.Power, one.Fits, 0)).ToList();

        // A pet as the judges see it; null for a baby or an empty slot.
        public ShowPet ShowPetOf(int slot)
        {
            var state = Find(slot)?.PetState;
            if (state == null)
                return null;
            var profile = ProfileOf(slot);
            int Points(PetStat stat) => profile?.Points(stat) ?? 0;
            return new ShowPet(slot, state.Name, state.Appearance, PawOf(slot).Power, GiftsOf(slot), Points(PetStat.Smarts), Points(PetStat.Energy),
                Points(PetStat.Charm), KnownTricks(slot).Count);
        }

        public ShowWait CanPerform(int slot)
        {
            var state = Find(slot)?.PetState;
            if (state == null || !ShowOpen)
                return ShowWait.Closed;
            if (ShowIsOver)
                return ShowWait.Ribbon;
            var entry = Show.Entry;
            if (entry != null && entry.Slot != slot)
                return ShowWait.Taken;
            if (entry != null && entry.HasPerformed(ShowToday.Day))
                return ShowWait.Tomorrow;
            if (IsResting(slot))
                return ShowWait.Resting;
            if (IsAway(slot))
                return ShowWait.Out;
            return IsIllNow(slot, state) ? ShowWait.Poorly : ShowWait.None;
        }

        // Home only looks ahead at its pets, so a saved state may be older than an illness. Asked every frame, and looked at
        // once a minute.
        private bool IsIllNow(int slot, PetState saved)
        {
            var minute = now().UtcTicks / TimeSpan.TicksPerMinute;
            if (!ReferenceEquals(illness.Saved, saved) || illness.Minute != minute)
                illness = (saved, minute, PreviewPetState(slot).Care?.Condition == CareCondition.Sick);
            return illness.Ill;
        }

        // The show has something for the player now: a ribbon, or a stage for the pet that is in it.
        public bool ShowCalls => ShowIsOver || ShowEntry != null && CanPerform(ShowEntry.Slot) == ShowWait.None;

        // A performance and its marks (0 to RibbonShow.MostMarks); the first enters the pet for the week. Saved before it is
        // returned. Null when the pet can't.
        public ShowTurn Perform(int slot, int marks)
        {
            if (CanPerform(slot) != ShowWait.None)
                return null;
            var pet = ShowPetOf(slot);
            var fits = RibbonShow.Fits(ShowTheme, pet);
            var points = RibbonShow.PointsFor(pet.Power, fits, marks);
            var (week, day) = ShowToday;
            var next = Show.Perform(week, day, pet, GateHosts().Max(c => PawOf(c.Slot).Power), points);
            if (next == null)
                return null;
            int Place() => ShowBoard.First(line => line.IsOurs).Place;
            var placeBefore = Show.Entry == null ? (int?)null : Place();
            var before = Show;
            show = next;
            WriteOr(() => show = before);
            return new ShowTurn(points, fits, placeBefore, Place());
        }

        // The ribbon of last week's show, with hearts for its points and treats for the pet's breed. Null when none waits.
        public ShowPrize TakeRibbon()
        {
            if (!ShowIsOver)
                return null;
            var before = (show, hearts, gate);
            ShowPrize prize;
            (show, prize) = Show.TakeRibbon(pets.Catalog);
            Pay(prize.Hearts, prize.Entry.Breed, prize.Treats);
            WriteOr(() => (show, hearts, gate) = before);
            return prize;
        }

        // A pet that moves out leaves this week's show, so another can enter; a ribbon it has won stays the household's.
        private void LeaveShow(int slot)
        {
            if (show?.Entry?.Slot == slot && !ShowIsOver)
                show = show.WithoutEntry();
        }
    }
}
