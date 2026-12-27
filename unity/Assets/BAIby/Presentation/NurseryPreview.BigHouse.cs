using System;
using System.Collections.Generic;
using BAIby.Application;
using BAIby.Simulation;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // The Big House (Application/Household/BigHouse): up to six of the family's pets together in one wide room. A swipe looks
    // along it, a tap on a pet goes to its own room, and one tap calls everyone: to dinner, to play, to bed or before the
    // camera (NurseryPreview.HousePhotos). The room, the pets and what they do there are HouseStage; this is how it is opened,
    // what each call does for the pets' care, and the words for it. Only a household that owns it ever sees it or its card on Home.
    public sealed partial class NurseryPreview
    {
        private HouseStage house;
        private RectTransform houseDock;
        private RectTransform houseTiles;
        private readonly Dictionary<HouseTime, Button> houseButtons = new Dictionary<HouseTime, Button>();
        private Button houseAdopt;
        private Text houseEmpty;
        private float houseDockTop = 280;
        private Vector2 houseArea;
        // What there is to tell after a call, one line after the other.
        private readonly Queue<(string Text, string Art, float Seconds)> houseNews = new Queue<(string, string, float)>();
        private float houseNewsAt = -1;
        private bool houseProgressWaits;
        // How many seconds it waits for someone who went to look elsewhere; after that it is news no more.
        private const float HouseNewsKeeps = 300;

        // The dock's upper edge in canvas units: the room's floor ends there.
        private float HouseDockTop => houseDockTop;

        private void BuildBigHouse()
        {
            house = new HouseStage(this, safeArea.parent) { Over = HouseTimeOver };
            var tray = Tray("Big House Dock", false, 206);
            houseDock = (RectTransform)tray.parent;
            houseTiles = Box("Big House Calls", tray, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            houseButtons[HouseTime.Dinner] = CareTile("Dinner for all", houseTiles, "Dinner", "Bell", () => CallHouse(HouseTime.Dinner));
            houseButtons[HouseTime.Play] = CareTile("Play for all", houseTiles, "Play", "Ball", () => CallHouse(HouseTime.Play));
            houseButtons[HouseTime.Nap] = CareTile("Nap time for all", houseTiles, "Nap", "Moon", () => CallHouse(HouseTime.Nap));
            houseFriendsTile = CareTile("Friends playdate", houseTiles, "Friends", "Heart", OpenHouseFriends);
            housePhotoTile = CareTile("Photo of everyone", houseTiles, "Photo", "Camera", TakeHousePhoto);

            houseEmpty = Label("Big House Empty", tray, "Lots of room, and nobody here yet!", 30, Ink, TextAnchor.UpperCenter, Vector2.zero,
                Vector2.one, Vector2.zero, FontStyle.Bold);
            FitText(houseEmpty, 24, 30);
            houseAdopt = ActionButton("Adopt for the Big House", tray, 0, 1, 0, 96, StartPetAdoption, Fern, Ink);
            houseAdopt.GetComponentInChildren<Text>().text = "Adopt a pet";
            houseDock.gameObject.SetActive(false);
            BuildHouseFriends();
            BuildHousePhotos();
        }

        private void ShowBigHouse()
        {
            if (household == null || !household.HasBigHouse)
            {
                ShowHome();
                return;
            }

            var failure = CommitHomeTime();
            view = HouseholdView.BigHouse;
            ResetRoomTab();
            // (what a call brought is told only once, so it waits through a look at a sheet or a room)
            if (Time.unscaledTime - houseNewsAt > HouseNewsKeeps)
                houseNews.Clear();
            ApplyHouseholdView();
            RefreshBigHouse();
            homeChip.Select();
            if (failure != null)
                ReportFailure(failure, "Your progress couldn't be saved. Please try again.");
        }

        // Called with every change of view: the room is there while it is on screen or under a sheet, and in memory only then.
        private void ApplyBigHouse()
        {
            var shown = PageShown(HouseholdView.BigHouse);
            if (view != HouseholdView.BigHouse)
            {
                CloseHouseFriends();
                LeaveHousePhoto();
            }

            houseDock.gameObject.SetActive(view == HouseholdView.BigHouse && !PickingFriends);
            if (!shown)
            {
                house.Close();
                return;
            }

            if (housePhotos.Shown)
                header.SetActive(false);
            LayoutHouseDock();
            house.Open();
            if (view != HouseholdView.BigHouse)
                return;
            homeChip.gameObject.SetActive(true);
            starPill.gameObject.SetActive(true);
            UpdateStarPill();
            UpdateHomeDot();
            TellHouse();
        }

        // Who is here and how they are: on opening, after a call, and on the minute tick.
        private void RefreshBigHouse()
        {
            if (house == null || !house.Shown)
                return;
            var pets = household.HousePets;
            if (house.Holds(pets))
                house.Refresh(pets);
            else
                house.Settle(pets);
            foreach (var pair in houseButtons)
                pair.Value.GetComponent<TileFace>().SetLow(false);
            housePhotoTile.GetComponent<TileFace>().SetLow(false);
            houseFriendsTile.GetComponent<TileFace>().SetLow(false);
            LayoutHouseDock();
            ShowHousePrint();
            ShowFriendsBadge();
            if (PickingFriends)
                if (pets.Count < 2)
                    CloseHouseFriends();
                else
                    friendSheet.Show();
            if (view == HouseholdView.BigHouse)
                UpdateHomeDot();
            TellHouse();
        }

        private void LayoutHouseDock()
        {
            houseArea = safeArea.rect.size;
            var metrics = Metrics();
            var empty = household == null || household.HousePets.Count == 0;
            houseDock.offsetMax = new Vector2(houseDock.offsetMax.x, metrics.Tile + SheetChrome);
            houseTiles.gameObject.SetActive(!empty);
            houseEmpty.gameObject.SetActive(empty);
            houseEmpty.text = HousePetOut() == null ? "Lots of room, and nobody here yet!" : "Nobody is home just now";
            houseAdopt.gameObject.SetActive(empty && household != null && household.CanAdoptPet);
            if (!empty)
            {
                var tiles = new List<(Button, float)>();
                foreach (var time in new[] { HouseTime.Dinner, HouseTime.Play, HouseTime.Nap })
                    tiles.Add((houseButtons[time], 1));
                tiles.Add((houseFriendsTile, 1));
                tiles.Add((housePhotoTile, 1));
                PlaceTileRow(tiles, 0, tiles.Count, 0, metrics.Tile, metrics.Gap);
            }

            // (the safe area may start above the screen's edge)
            houseDockTop = metrics.Tile + SheetChrome - 24 + safeArea.anchorMin.y * ((RectTransform)safeArea.parent).rect.height;
        }

        // The pet of the house that is on a trip, if one is.
        private HouseholdCompanion HousePetOut()
        {
            if (household != null)
                foreach (var companion in household.Companions)
                    if (companion.PetState != null && BigHouse.Welcomes(companion.PetState.Species) && PetIsOut(companion.Slot))
                        return companion;
            return null;
        }

        private void UpdateBigHouse()
        {
            if (house == null || !house.Shown)
                return;
            if (safeArea.rect.size != houseArea)
                LayoutHouseDock();
            house.Tick(Time.unscaledDeltaTime);
            UpdateHousePhotos();
            TellFriendNews();
            TellHouseNews();
        }

        // The plate says how everyone is, and a tile someone is asking for turns yellow.
        private void TellHouse()
        {
            if (view != HouseholdView.BigHouse)
                return;
            title.text = "The Big House";
            var pets = household.HousePets;
            var asking = new Dictionary<HouseTime, List<string>>();
            foreach (var companion in pets)
                if (HouseAsks(companion.PetState) is HouseTime wanted)
                {
                    if (!asking.TryGetValue(wanted, out var names))
                        asking[wanted] = names = new List<string>();
                    names.Add(companion.Name);
                }

            age.text = pets.Count == 0 ? HousePetOut() is HouseholdCompanion away ? away.Name + " is out exploring" : "Room for six pets"
                : house.Posing ? "Say cheese!"
                : house.OnPlaydate ? "Playdate!"
                : house.Now == HouseTime.Dinner ? "Dinner time"
                : house.Now == HouseTime.Play ? "Catch the ball!"
                : house.Now == HouseTime.Nap ? house.AllAsleep ? "Shh, all asleep" : "Off to bed"
                : asking.TryGetValue(HouseTime.Dinner, out var hungry) ? Who(hungry, pets.Count, "hungry")
                : asking.TryGetValue(HouseTime.Nap, out var sleepy) ? Who(sleepy, pets.Count, "sleepy")
                : pets.Count == 1 ? $"{pets[0].Name} is home" : $"{pets.Count} friends at home";
            foreach (var pair in houseButtons)
            {
                var face = pair.Value.GetComponent<TileFace>();
                face.SetAsked(!house.Posing && (house.Now == null ? asking.ContainsKey(pair.Key) : house.Now == pair.Key));
            }

            housePhotoTile.GetComponent<TileFace>().SetAsked(house.Posing);
            houseFriendsTile.GetComponent<TileFace>().SetAsked(house.OnPlaydate);

            LayoutTopStack();

            static string Who(IReadOnlyList<string> names, int all, string how) =>
                names.Count == all && all > 1 ? $"Everyone is {how}"
                : names.Count == 1 ? $"{names[0]} is {how}"
                : names.Count == 2 ? $"{names[0]} and {names[1]} are {how}" : $"{names.Count} friends are {how}";
        }

        // What a call would do for a pet now, or null while it is content (or needs its own room: a vet, a brush).
        private static HouseTime? HouseAsks(PetState state)
        {
            var word = PetMoodWord(state, out var needsCare);
            if (!needsCare)
                return null;
            switch (word)
            {
                case "Hungry": return HouseTime.Dinner;
                case "Walk time":
                case "Playtime": return HouseTime.Play;
                case "Sleepy": return HouseTime.Nap;
                default: return null;
            }
        }

        // The sticker on a pet's little cloud, or null while it wants nothing.
        private static string HouseWant(PetState state)
        {
            var word = PetMoodWord(state, out var needsCare);
            if (!needsCare)
                return null;
            switch (word)
            {
                case "Hungry": return state.Species == Species.Rabbit ? "Hay" : state.Species == Species.Hamster ? "SeedBowl" : "KibbleBowl";
                case "Walk time":
                case "Playtime": return "Ball";
                case "Sleepy": return "Moon";
                case "Bedding time": return "Bedding";
                case "Tidy time": return "LitterTray";
                case "Brush time": return "Brush";
                case "Poorly":
                case "Unwell":
                case "On the mend": return "Thermometer";
                default: return "Heart";
            }
        }

        // One tap for everyone. The care is given at once, by each pet's own rules, so nothing is lost by leaving early; what is
        // on screen then plays out. A tap on what is already on ends a nap, and leaves a dinner or a game to finish.
        private void CallHouse(HouseTime time)
        {
            if (house.Now == time)
            {
                if (time == HouseTime.Nap)
                {
                    house.Rest();
                    RefreshBigHouse();
                }

                return;
            }

            var pets = household.HousePets;
            if (pets.Count == 0)
                return;
            if (!house.Holds(pets))
                house.Settle(pets);
            var answers = new Dictionary<int, HouseAnswer>();
            var full = new List<string>();
            var not = new List<string>();
            var joined = new List<Species>();
            Exception failure = null;
            foreach (var companion in pets)
            {
                try
                {
                    var outcome = household.CareInHouse(companion.Slot, time);
                    answers[companion.Slot] = outcome.Answer;
                    if (outcome.Answer == HouseAnswer.NoNeed)
                        full.Add(companion.Name);
                    else if (outcome.Answer == HouseAnswer.Refused)
                        not.Add(companion.Name);
                    else
                        joined.Add(companion.PetState.Species);
                    // What an earlier call still has to tell stays before it: each is said only once.
                    if (outcome.CompletedCareDay)
                        houseNews.Enqueue(($"That’s a full day of care for {companion.Name}!", "Star", 4));
                    if (!household.UnlockEarnedBreeds)
                        foreach (var breed in outcome.UnlockedBreeds)
                            houseNews.Enqueue(($"New breed to adopt: {BreedName(breed)}!", "Paw", 5));
                    MeetHouseWant(companion, outcome.Given);
                }
                catch (Exception error)
                {
                    failure = error;
                    answers[companion.Slot] = HouseAnswer.Refused;
                }
            }

            var here = new List<int>();
            foreach (var companion in pets)
                if (answers[companion.Slot] != HouseAnswer.Refused)
                    here.Add(companion.Slot);
            house.Call(time, answers, ShareInHouse(time, here));
            house.Refresh(household.HousePets);
            Sfx(time == HouseTime.Play ? "giggle" : "chime", time == HouseTime.Nap ? 0.5f : 0.9f);
            if (joined.Count > 0 && time != HouseTime.Nap)
                PetVoice(joined[UnityEngine.Random.Range(0, joined.Count)]);
            TellHouse();
            // The others had their care all the same, so its news follows what went wrong too.
            houseProgressWaits = true;
            if (failure != null)
            {
                ReportFailure(failure, "This care couldn't be saved. Please try again.");
                houseNewsAt = Time.unscaledTime + 6.2f;
                return;
            }

            ShowTopHint(HouseWords(time, pets.Count, joined.Count, full, not),
                time == HouseTime.Dinner ? "Bell" : time == HouseTime.Play ? "Ball" : "Moon", 4);
            houseNewsAt = Time.unscaledTime + 4.2f;
        }

        // A wish of its own that this was: the pet brings its present here too.
        private void MeetHouseWant(HouseholdCompanion companion, IReadOnlyList<PetVerb> given)
        {
            foreach (var verb in given)
            {
                try
                {
                    if (household.MeetPetWant(companion.Slot, verb, out var gift) && gift != PetGift.None)
                        houseNews.Enqueue(($"{companion.Name} brought you a present: {PetWants.GiftName(gift)}!", "Present", 5));
                }
                catch (Exception error)
                {
                    Debug.LogWarning("The met want couldn't be saved: " + error.Message);
                }
            }
        }

        private static string HouseWords(HouseTime time, int all, int joined, IReadOnlyList<string> full, IReadOnlyList<string> not)
        {
            switch (time)
            {
                case HouseTime.Dinner:
                    if (joined == 0 && full.Count > 0 && not.Count == 0)
                        return full.Count == 1 ? $"{full[0]} is still full." : "Everyone is still full, and came to say hello!";
                    if (not.Count > 0)
                        return $"Dinner time! {Names(not)} would rather not.";
                    return full.Count > 0 ? $"Dinner time! {Names(full)} {(full.Count == 1 ? "is" : "are")} still full."
                        : all == 1 ? "Dinner time!" : "Dinner time! Everyone tucks in.";
                case HouseTime.Play:
                    return not.Count == all ? "Nobody feels like playing now." : not.Count > 0 ? $"Catch! {Names(not)} would rather rest."
                        : all == 1 ? "Catch!" : "Catch! Everyone plays.";
                default:
                    return all == 1 ? "Sweet dreams!" : "Sweet dreams, everyone.";
            }

            static string Names(IReadOnlyList<string> names) =>
                names.Count == 1 ? names[0] : names.Count == 2 ? names[0] + " and " + names[1] : names.Count + " friends";
        }

        // The day's news after a call: what each care completed, then the stars it brought.
        private void TellHouseNews()
        {
            if (houseNewsAt < 0 || Time.unscaledTime < houseNewsAt || view != HouseholdView.BigHouse || AtHousePhoto)
                return;
            if (houseNews.Count > 0)
            {
                var (text, art, seconds) = houseNews.Dequeue();
                ShowTopHint(text, art, seconds);
                houseNewsAt = Time.unscaledTime + seconds + 0.2f;
                return;
            }

            houseNewsAt = -1;
            if (houseProgressWaits)
            {
                ShowProgressNews();
                LayoutTopStack();
            }

            houseProgressWaits = false;
        }

        private void HouseTimeOver() => RefreshBigHouse();

        // Home's card for it: the room, who is in it, and the way in.
        private Button HouseCard(RectTransform parent, float top)
        {
            const float rim = 3 * PxUnits - 0.6f;
            var root = Box("Home Big House", parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            PlaceFromTop(root, 0, 1, top, top + HouseCardHeight);
            var card = Card(root, Paper, Px(24), 5);
            card.name = "Open the Big House";
            card.raycastTarget = true;
            card.gameObject.AddComponent<PressBounce>();
            var button = card.gameObject.AddComponent<Button>();
            button.targetGraphic = card;
            button.colors = Pressable();
            button.onClick.AddListener(Clicked);
            button.onClick.AddListener(ShowBigHouse);

            var picture = Surface(Box("Big House View", card.transform, Vector2.zero, Vector2.one, new Vector2(rim, rim), new Vector2(-rim, -rim)),
                Color.white);
            picture.sprite = PackedArt("House/Card");
            picture.enabled = picture.sprite != null;
            picture.gameObject.AddComponent<PictureShape>().Set(Px(24) - rim, new Vector2(0.5f, 0.5f));

            var plate = Surface(Box("Big House Plate", card.transform, Vector2.zero, Vector2.right, new Vector2(18, 20), new Vector2(-18, 110)), Paper);
            SoftShapes.Radius(plate, Px(16));
            Edge(plate, 2.5f);
            var pets = household.HousePets;
            const float face = 62;
            const float step = 46;
            var faces = pets.Count == 0 ? 0 : (pets.Count - 1) * step + face;
            var name = Label("Big House Name", plate.transform, "The Big House", 36, Ink, TextAnchor.MiddleLeft, new Vector2(26, 0), Vector2.one,
                new Vector2(-faces - 30, 0), FontStyle.Bold);
            FitText(name, 24, 36);
            name.horizontalOverflow = HorizontalWrapMode.Wrap;
            for (var i = 0; i < pets.Count; i++)
                new FaceDisc("Big House Face " + (i + 1), plate.transform, new Vector2(1, 0.5f),
                        new Vector2(-18 - face / 2 - (pets.Count - 1 - i) * step, 0), face, Butter)
                    .ShowPet(PictureOf(CompanionPortrait(pets[i])));
            return button;
        }

        private const float HouseCardHeight = 292;
    }
}
