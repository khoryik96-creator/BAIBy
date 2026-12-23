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
        private enum TripScreen { Pack, Way, Ask, Prize, Place, Album }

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
            prizeScreen = new PrizeScreen(this, pageLayer);
            tripAlbum = new TripAlbum(this, new Page("Trip Album", pageLayer, "Trips Feedback", TripAlbum.HeaderHeight));
            placePage = new PlacePage(this, new Page("Trip Place Page", pageLayer, "Place Feedback"));
            cardView = new CardView(this, pageLayer);
            homeBag = new HomeBag(this);
            BuildTripRoom();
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

        // A place's friend, whether the household has met it or not. `large`: to stand as big as a pet in its room.
        private PetPicture FriendPicture(TripStop stop, bool large = false) => PictureOf(petStage.PortraitFor(
            new PetAppearance(stop.FriendBreed, stop.FriendCoat, null, PetAccessory.None, Outfit.Sage), household.PetCatalog, PetStage.Grown,
            large: large));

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
            prizeScreen.Root.SetActive(view == HouseholdView.Trip && tripScreen == TripScreen.Prize);
            var looking = view == HouseholdView.Trip && (tripScreen == TripScreen.Album || tripScreen == TripScreen.Place);
            tripAlbum.Root.SetActive(looking && tripScreen == TripScreen.Album && cardShown == null);
            placePage.Root.SetActive(looking && tripScreen == TripScreen.Place && cardShown == null);
            cardView.Root.SetActive(looking && cardShown != null);
        }

        // Where a trip is now: a bag to pack, the pet on its way, its question, or its room with the bag to open.
        private void OpenTrip()
        {
            FollowTrip();
            var trip = ShownTrip;
            if (trip == null && !household.TripsOpen)
                ShowTopHint(ComesWith("backpack", HomeArea.Garden), "Trips/Backpack", 6);
            else if (trip == null)
                ShowTripPack(null, null);
            else if (trip.IsHome)
                OpenHomeBag();
            else if (trip.IsAsking(household.Now))
                ShowTripAsk();
            else
                ShowTripWay(false);
        }

        // The bag that is home, in its pet's room. A pet that rests has no room to open: its bag is opened at once.
        private void OpenHomeBag()
        {
            var slot = household.Trip.Slot;
            if (household.IsResting(slot))
                OpenTheBag();
            else if (view == HouseholdView.PetRoom && petSlot == slot)
                ShowHomeBag();
            else
                OpenCompanion(slot);
        }

        // Back to where the trips were opened from.
        private void LeaveTrips()
        {
            var back = tripReturn;
            tripReturn = HouseholdView.Home;
            ReturnTo(back);
        }

        // The phone's Back key.
        private void TripBack()
        {
            switch (tripScreen)
            {
                case TripScreen.Prize:
                    NextPrize();
                    break;
                case TripScreen.Album when cardShown != null:
                case TripScreen.Place when cardShown != null:
                    CloseCard();
                    break;
                case TripScreen.Album:
                    CloseTripAlbum();
                    break;
                case TripScreen.Place:
                    ShowTripAlbum(albumTab);
                    break;
                default:
                    LeaveTrips();
                    break;
            }
        }

        private Text TripFeedback()
        {
            switch (tripScreen)
            {
                case TripScreen.Pack: return tripPack.Feedback;
                case TripScreen.Way: return tripWay.Feedback;
                case TripScreen.Prize: return prizeScreen.Feedback;
                case TripScreen.Album: return tripAlbum.Feedback;
                case TripScreen.Place: return placePage.Feedback;
                default: return tripAsk.Feedback;
            }
        }

        // Nothing else is said while a pet waits for an answer, or while its bag is being emptied.
        private bool TripTakesHints => tripScreen != TripScreen.Ask && tripScreen != TripScreen.Prize;

        private float TripHintTop => tripScreen == TripScreen.Pack ? TripPack.HeaderHeight
            : tripScreen == TripScreen.Album ? TripAlbum.HeaderHeight : HeaderTop + HeaderRow + 20;

        // Once a minute, for a page that was left open.
        private void RefreshTrips()
        {
            if (tripScreen == TripScreen.Pack)
                tripPack.Show();
            else if (tripScreen == TripScreen.Place)
                placePage.ShowFoot();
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
            NoteTrip();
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

            NoteTrip();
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
            NoteTrip();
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
            prizeScreen.Tick(delta);
            tripAlbum.Tick();
            placePage.Tick();
            cardView.Tick();
            homeBag.Tick(Time.unscaledTime);
            emptyBed.Tick();
            visit.Tick(Time.unscaledTime);
            if (!homeBag.Root.activeInHierarchy && !visit.Here)
                petStage.StandLeftOf(null);
            tripCheckIn -= delta;
            if (tripCheckIn > 0 || household == null)
                return;
            tripCheckIn = 1;
            LetPicturesGo();
            FollowTrip();
            TellOfTrip();
            TellTripNews();
            LetFriendIn();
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
            if (before != tripShown)
                TripMoved(before.Step);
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
                    OpenHomeBag();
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
