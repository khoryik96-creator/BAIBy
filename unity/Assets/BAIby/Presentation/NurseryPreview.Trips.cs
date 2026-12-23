using System;
using System.Collections.Generic;
using System.Globalization;
using BAIby.Application;
using BAIby.Character;
using BAIby.Simulation;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // Pet trips on screen (docs/pet-trips.md): one full-screen view with a page for every step. Pack the bag, see the pet on its
    // way, answer its question halfway, open what it brings home, and look back at the places, postcards and passports. The
    // household keeps the trip; the screens ask it once a second how far it is.
    public sealed partial class NurseryPreview
    {
        private enum TripScreen { Pack, Way, Ask }

        // Where a trip stands, for what changes on screen when it moves on.
        private enum TripStep { None, Packed, Out, Asking, Homeward, Home }

        private TripScreen tripScreen;
        // The room or page to go back to from the trips.
        private HouseholdView tripReturn = HouseholdView.Home;
        private TripPack tripPack;
        private TripWay tripWay;
        private TripAsk tripAsk;
        private TripPictures tripPictures;

        // What is in the bag that is being packed.
        private int packSlot = -1;
        private TripSnack? packSnack;
        private TripToy? packToy;
        private PetGift packGift;

        // The step the screens show, of the trip packed at this moment.
        private (TripStep Step, long Trip) tripShown;
        private float tripCheckIn;
        private bool tripUnsaved;

        private void BuildTrips()
        {
            tripPack = new TripPack(this, new Page("Trip Pack", pageLayer, "Pack Feedback", TripPack.HeaderHeight));
            tripWay = new TripWay(this, pageLayer);
            tripAsk = new TripAsk(this, pageLayer);
        }

        // Paints the pets on their way, the places and the postcards; needs a household for its pets.
        private TripPictures TripArtist => tripPictures ??= new TripPictures(this, petStage, household.PetCatalog);

        // The trip, when its pet can be shown.
        private TripRecord ShownTrip => household?.Trip is TripRecord trip && FindCompanion(trip.Slot)?.PetState != null ? trip : null;

        // Whether this pet is out, so that nothing can be done with it.
        private bool PetIsOut(int slot) => household != null && household.IsOut(slot);

        // Who is on a trip, as its screens show them.
        private readonly struct Traveller
        {
            public Traveller(string name, Species species, PetPicture picture, TripPictures.Walker walker) =>
                (Name, Species, Picture, Walker) = (name, species, picture, walker);

            public string Name { get; }
            public Species Species { get; }
            public PetPicture Picture { get; }
            public TripPictures.Walker Walker { get; }
        }

        private Traveller WhoGoes(TripRecord trip)
        {
            var state = FindCompanion(trip.Slot).PetState;
            return new Traveller(state.Name, state.Species, PictureOf(PetPortrait(state)), TripArtist.Walking(ShownPet(state.Appearance), state.Stage));
        }

        // A place's friend, whether the household has met it or not.
        private PetPicture FriendPicture(TripStop stop) => PictureOf(petStage.PortraitFor(
            new PetAppearance(stop.FriendBreed, stop.FriendCoat, null, PetAccessory.None, Outfit.Sage), household.PetCatalog, PetStage.Grown));

        private void SetTripScreen(TripScreen screen)
        {
            if (view != HouseholdView.Trip)
                tripReturn = WayBack();
            view = HouseholdView.Trip;
            tripScreen = screen;
            tripPack.Feedback.text = string.Empty;
            ApplyHouseholdView();
        }

        private void ApplyTrips()
        {
            tripPack.Root.SetActive(view == HouseholdView.Trip && tripScreen == TripScreen.Pack);
            tripWay.Root.SetActive(view == HouseholdView.Trip && tripScreen == TripScreen.Way);
            tripAsk.Root.SetActive(view == HouseholdView.Trip && tripScreen == TripScreen.Ask);
        }

        // Where a trip is now: a bag to pack, the pet on its way, its question, or its room with the bag to open.
        private void OpenTrip()
        {
            FollowTrip();
            var trip = ShownTrip;
            if (trip == null)
                ShowTripPack(null, null);
            else if (trip.IsHome)
                OpenCompanion(trip.Slot);
            else if (trip.IsAsking(household.Now))
                ShowTripAsk();
            else
                ShowTripWay(false);
        }

        // Back to where the trips were opened from.
        private void LeaveTrips()
        {
            var back = tripReturn;
            tripReturn = HouseholdView.Home;
            ReturnTo(back);
        }

        private void ShowTripAlbum(int tab)
        {
        }

        // The phone's Back key.
        private void TripBack() => LeaveTrips();

        private Text TripFeedback()
        {
            switch (tripScreen)
            {
                case TripScreen.Pack: return tripPack.Feedback;
                case TripScreen.Way: return tripWay.Feedback;
                default: return tripAsk.Feedback;
            }
        }

        // Nothing else is said while a pet waits for an answer.
        private bool TripTakesHints => tripScreen != TripScreen.Ask;

        private float TripHintTop => tripScreen == TripScreen.Pack ? TripPack.HeaderHeight : HeaderTop + HeaderRow + 20;

        // Once a minute, for a page that was left open.
        private void RefreshTrips()
        {
            if (tripScreen == TripScreen.Pack)
                tripPack.Show();
        }

        // Packing ---------------------------------------------------------------------------------------------------------------

        // The bag, empty or with what leads to a place already in it. It is for the pet whose room is open, if that one can go.
        private void ShowTripPack(TripSnack? snack, TripToy? toy)
        {
            var pets = PetsAtHome();
            if (pets.Count == 0)
                return;
            var room = household.Active?.PetState != null ? household.Active.Slot : petSlot;
            packSlot = pets[0].Slot;
            foreach (var pet in pets)
                if (household.CanTravel(pet.Slot) == TripWait.None)
                {
                    packSlot = pet.Slot;
                    break;
                }

            foreach (var pet in pets)
                if (pet.Slot == room && household.CanTravel(room) == TripWait.None)
                    packSlot = room;
            packSnack = snack.HasValue && PetTrips.Has(snack.Value, household.HomeBuilt) ? snack : null;
            packToy = toy.HasValue && PetTrips.Has(toy.Value, household.HomeBuilt) ? toy : null;
            packGift = PetGift.None;
            SetTripScreen(TripScreen.Pack);
            tripPack.ScrollToTop();
            tripPack.Show();
            tripPack.First.Select();
        }

        // The pets that could be asked along: at home and awake enough to have a room.
        private List<HouseholdCompanion> PetsAtHome()
        {
            var pets = new List<HouseholdCompanion>();
            foreach (var companion in household.Companions)
                if (companion.PetState != null && !household.IsResting(companion.Slot) && !household.IsOut(companion.Slot))
                    pets.Add(companion);
            return pets;
        }

        private void PickTraveller(int slot)
        {
            var pet = FindCompanion(slot);
            if (pet?.PetState == null || slot == packSlot)
                return;
            var wait = household.CanTravel(slot);
            if (wait != TripWait.None)
            {
                tripPack.Feedback.text = wait == TripWait.Poorly ? $"{pet.Name} is poorly. Get well first, then off you go."
                    : $"{pet.Name} is too sleepy for a trip. After a nap, maybe!";
                return;
            }

            packSlot = slot;
            tripPack.Show();
        }

        // A second tap takes a thing out of the bag again.
        private void PickSnack(TripSnack snack)
        {
            if (!PetTrips.Has(snack, household.HomeBuilt))
            {
                tripPack.Feedback.text = ComesWith(PetTrips.Name(snack), PetTrips.BroughtBy(snack));
                return;
            }

            packSnack = packSnack == snack ? null : snack;
            tripPack.Show();
        }

        private void PickToy(TripToy toy)
        {
            if (!PetTrips.Has(toy, household.HomeBuilt))
            {
                tripPack.Feedback.text = ComesWith(PetTrips.Name(toy), PetTrips.BroughtBy(toy));
                return;
            }

            packToy = packToy == toy ? null : toy;
            tripPack.Show();
        }

        private void PickGift(PetGift gift)
        {
            packGift = packGift == gift ? PetGift.None : gift;
            tripPack.Show();
        }

        private string ComesWith(string thing, HomeArea area)
        {
            var goals = DreamHome.GoalsFor(area) - household.GoalsMet;
            return $"The {thing.ToLowerInvariant()} comes with the {DreamHome.Name(area).ToLowerInvariant()}. " +
                (goals > 1 ? $"{goals} more goals to go!" : goals == 1 ? "One more goal to go!" : "Build it on the Journey!");
        }

        // What the bag's button says, and whether the pet can go.
        private (string Text, bool Ready) PackButton()
        {
            var name = FindCompanion(packSlot)?.Name;
            var wait = household.CanTravel(packSlot);
            if (wait == TripWait.Poorly)
                return ($"{name} has to get well first", false);
            if (wait != TripWait.None)
                return ($"{name} needs a nap first", false);
            if (!packSnack.HasValue && !packToy.HasValue)
                return ("Pack a snack and a toy", false);
            if (!packSnack.HasValue)
                return ("Pack a snack", false);
            if (!packToy.HasValue)
                return ("Pack a toy", false);
            var leaves = household.TripTimes(packSnack.Value).Leaves;
            var now = household.Now;
            return leaves <= now ? ("Off you go!", true) : (leaves.Date > now.Date ? "Pack for tomorrow" : "Pack for " + ClockTime(leaves), true);
        }

        private string PackTimes(TripSnack snack)
        {
            var (leaves, home) = household.TripTimes(snack);
            var now = household.Now;
            return leaves <= now ? "Home at " + ClockTime(home) : (leaves.Date > now.Date ? "Tomorrow at " : "Today at ") + ClockTime(leaves);
        }

        private void SendOff()
        {
            if (!PackButton().Ready)
                return;
            try
            {
                household.PackTrip(packSlot, packSnack.Value, packToy.Value, packGift);
            }
            catch (Exception error)
            {
                ReportFailure(error, "The bag couldn't be packed. Please try again.");
                return;
            }

            packGift = PetGift.None;
            tripShown = TripNow();
            Sfx("chime", 0.8f);
            ShowTripWay(true);
        }

        // A bag packed for the morning, unpacked again: its gift is back on the shelf.
        private void UnpackTheBag()
        {
            var trip = household.Trip;
            try
            {
                if (!household.UnpackTrip())
                {
                    FollowTrip();
                    return;
                }
            }
            catch (Exception error)
            {
                ReportFailure(error, "The bag couldn't be unpacked. Please try again.");
                return;
            }

            tripShown = TripNow();
            ShowTripPack(trip.Snack, trip.Toy);
            packSlot = trip.Slot;
            packGift = trip.Gift;
            tripPack.Show();
        }

        // On the way ------------------------------------------------------------------------------------------------------------

        private void ShowTripWay(bool runIn)
        {
            if (ShownTrip == null)
                return;
            SetTripScreen(TripScreen.Way);
            tripWay.Show(WhoGoes(ShownTrip), runIn);
            tripWay.Home.Select();
        }

        private void ShowTripAsk()
        {
            if (ShownTrip == null)
                return;
            SetTripScreen(TripScreen.Ask);
            tripAsk.Show(WhoGoes(ShownTrip));
            tripAsk.First.Select();
        }

        private void AnswerTrip(TripCard fun)
        {
            try
            {
                household.AnswerTrip(fun);
            }
            catch (Exception error)
            {
                ReportFailure(error, "The answer couldn't be saved. Please try again.");
                return;
            }

            Sfx("chime", 0.8f);
            tripShown = TripNow();
            if (household.Trip != null && !household.Trip.IsHome)
                ShowTripWay(false);
            else
                OpenTrip();
        }

        // Every frame.
        private void UpdateTrips()
        {
            var delta = Time.unscaledDeltaTime;
            tripPack.Tick(delta);
            tripWay.Tick(delta);
            tripAsk.Tick(delta);
            tripCheckIn -= delta;
            if (tripCheckIn > 0 || household == null)
                return;
            tripCheckIn = 1;
            LetPicturesGo();
            FollowTrip();
            if (view != HouseholdView.Trip || ShownTrip == null)
                return;
            if (tripScreen == TripScreen.Way)
                tripWay.Refresh(WhoGoes(ShownTrip));
            else if (tripScreen == TripScreen.Ask)
                tripAsk.Refresh(WhoGoes(ShownTrip));
        }

        private (TripStep Step, long Trip) TripNow()
        {
            var trip = ShownTrip;
            if (trip == null)
                return (TripStep.None, 0);
            var now = household.Now;
            return (trip.IsHome ? TripStep.Home : !trip.Left ? TripStep.Packed : trip.IsAsking(now) ? TripStep.Asking
                : trip.Share(now) > 0.5 ? TripStep.Homeward : TripStep.Out, trip.PackedAt);
        }

        // Moves the trip on to now, and the screens with it.
        private void FollowTrip()
        {
            try
            {
                household.SettleTrip();
                tripUnsaved = false;
            }
            catch (Exception error)
            {
                // It is tried again in a second; said once.
                if (!tripUnsaved)
                    ReportFailure(error, "The trip couldn't be saved. Please try again.");
                tripUnsaved = true;
            }

            var before = tripShown;
            tripShown = TripNow();
            if (before == tripShown)
                return;
            if (view == HouseholdView.Trip && (tripScreen == TripScreen.Way || tripScreen == TripScreen.Ask))
                FollowOnScreen();
        }

        // The trip has moved on under a screen that shows it.
        private void FollowOnScreen()
        {
            switch (tripShown.Step)
            {
                case TripStep.None:
                    LeaveTrips();
                    break;
                case TripStep.Home:
                    OpenCompanion(household.Trip.Slot);
                    break;
                case TripStep.Asking when tripScreen != TripScreen.Ask:
                    Sfx("chime", 0.8f);
                    ShowTripAsk();
                    break;
            }
        }

        // Words ------------------------------------------------------------------------------------------------------------------

        private static string ClockTime(DateTimeOffset at) => at.ToString("HH:mm", CultureInfo.InvariantCulture);

        // "14:30", or "tomorrow at 14:30".
        private string TripTime(long ticks)
        {
            var at = household.TripClock(ticks);
            return (at.Date > household.Now.Date ? "tomorrow at " : "at ") + ClockTime(at);
        }

        private string TripLine(TripRecord trip) =>
            trip.Left ? "On a trip · home " + TripTime(trip.Home) : "Sets off " + TripTime(trip.Leaves);

        // "1 h 25 m", as if every hour took an hour.
        private string TimeLeft(TripRecord trip)
        {
            var minutes = (trip.Home - household.Now.UtcTicks) / (double)household.TripHour.Ticks * 60;
            // Coarse until the last ten minutes: nobody has to watch it.
            var left = Math.Max(1, (int)Math.Ceiling(minutes));
            if (left > 10)
                left = (left + 4) / 5 * 5;
            var (hours, rest) = (left / 60, left % 60);
            return hours == 0 ? rest + " m" : rest == 0 ? hours + " h" : $"{hours} h {rest} m";
        }

        // What the pet says on its way.
        private string TripSays(TripRecord trip, Species species)
        {
            if (!trip.Left)
                return "My bag is packed. Is it time yet?";
            var stop = trip.Stop;
            var share = trip.Share(household.Now);
            var says = share < 0.16 ? $"Bye! See you {TripTime(trip.Home)}!"
                : share < 0.33 ? stop.Hints[0]
                : share <= 0.5 ? stop.Hints[1]
                : share < 0.75 && trip.Picked.HasValue ? stop.NoteOf(trip.Picked.Value, species)
                : "Nearly home. Guess what I found!";
            return PetTrips.Said(says, species);
        }

        private static string TripWaitWord(TripWait wait) =>
            wait == TripWait.Poorly ? "Not feeling well" : wait == TripWait.Sleepy ? "Fast asleep" : string.Empty;

        // Pictures ---------------------------------------------------------------------------------------------------------------

        private static string SnackArt(TripSnack snack) => "Trips/" + snack;
        private static string ToyArt(TripToy toy) => toy == TripToy.Ball ? "Ball" : "Trips/" + toy;
        private static string GiftArt(PetGift gift) => "Trips/" + gift;

        // A picture for each of the two things to do at a place.
        private static string FunArt(TripPlace place, int index)
        {
            switch (place)
            {
                case TripPlace.Park: return index == 0 ? "Trips/TennisBall" : "Trips/Butterfly";
                case TripPlace.Farm: return index == 0 ? "Trips/HayBale" : "Trips/Chick";
                case TripPlace.Mountain: return index == 0 ? "Trips/Sledge" : "Trips/Snowman";
                case TripPlace.Pond: return index == 0 ? "Trips/Duck" : "Trips/Lily";
                case TripPlace.Seaside: return index == 0 ? "Trips/Spade" : "Trips/Wave";
                case TripPlace.Island: return index == 0 ? "Trips/Hammock" : "Trips/Coconut";
                case TripPlace.Wood: return index == 0 ? "Trips/Tracks" : "Trips/Lantern";
                case TripPlace.Castle: return index == 0 ? "Crown" : "Trips/Ghost";
                default: return index == 0 ? "Trips/Echo" : "Trips/MineCart";
            }
        }
    }
}
