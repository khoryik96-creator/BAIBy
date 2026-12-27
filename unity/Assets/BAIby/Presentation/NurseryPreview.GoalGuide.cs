using System;
using BAIby.Application;
using BAIby.Simulation;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // Direction from day one (docs/ui-and-progression-plan.md, long-term goals). The dream home's road, shown once after
    // the first adoption and again from the Journey: its rooms along a winding road, the next one glowing. In a room, the
    // chip beside the sheet's title counts today's goals; once they have opened a room of the dream home, a tap builds it.
    // Building opens a celebration that always points at the next one.
    public sealed partial class NurseryPreview
    {
        private const string RoadSeenKey = "BAIby.RoadSeen";

        private Button goalsChip;
        private Text goalsLabel;
        private Image goalsArt;
        private float goalsShownAt = -1;
        private GoalRoad road;
        private UnlockCard unlockCard;
        private bool roadAfterArrival;

        // The goal count and areas built, as the guide shows them. A Web preview can show more goals with ?goals=N
        // (display only; nothing is saved).
        private long GuideGoals => Math.Max(household?.GoalsMet ?? 0, PreviewGoals);
        private int GuideBuilt => Math.Max(household?.HomeBuilt ?? 0, PreviewHome);

        private static long? previewGoals;

        private static long PreviewGoals
        {
            get
            {
                if (previewGoals.HasValue)
                    return previewGoals.Value;
                previewGoals = 0;
#if UNITY_WEBGL || UNITY_EDITOR || DEVELOPMENT_BUILD
                var url = UnityEngine.Application.absoluteURL ?? string.Empty;
                var at = url.IndexOf("goals=", StringComparison.Ordinal);
                if (at > 0 && (url[at - 1] == '?' || url[at - 1] == '&'))
                {
                    var end = at + 6;
                    while (end < url.Length && char.IsDigit(url[end]) && end < at + 8)
                        end++;
                    if (long.TryParse(url.Substring(at + 6, end - at - 6), out var shown))
                        previewGoals = Math.Max(0, shown);
                }
#endif
                return previewGoals.Value;
            }
        }

        // The area the guide points at (the one to build, else the first not yet open), the goals met, the goals it
        // needs, and how full its ring is. Null once every area is built.
        private static (HomeArea Area, long Goals, long Need, float Share, bool Ready)? GoalTarget(int built, long goals)
        {
            var ready = DreamHome.Buildable(built, goals);
            var area = ready ?? DreamHome.Next(goals);
            if (!area.HasValue)
                return null;
            var need = DreamHome.GoalsFor(area.Value);
            var from = (int)area.Value > 0 ? DreamHome.GoalsFor(DreamHome.Areas[(int)area.Value - 1]) : 0;
            var share = ready.HasValue ? 1f : Mathf.Clamp01((float)(goals - from) / Math.Max(1, need - from));
            return (area.Value, ready.HasValue ? need : goals, need, share, ready.HasValue);
        }

        // Each area's picture: the prop it brings to the pets' rooms.
        private static Sprite AreaArt(HomeArea area)
        {
            switch (area)
            {
                case HomeArea.Garden: return OfferArt.Load("Plant");
                case HomeArea.Playroom: return OfferArt.Load("ToyChest");
                case HomeArea.Kitchen: return OfferArt.Load("TreatJar");
                case HomeArea.Bedroom: return OfferArt.Load("Lamp");
                case HomeArea.Pool: return OfferArt.Load("Pool");
                default: return OfferArt.Load("CatTree");
            }
        }

        private static bool RoadSeen
        {
            get => PlayerPrefs.GetInt(RoadSeenKey, 0) == 1;
            set
            {
                PlayerPrefs.SetInt(RoadSeenKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        // Today's goals beside the sheet's title ("2 of 3 goals"), or the area they have opened, ready to build.
        private void ShowGoalsChip()
        {
            if (goalsChip == null || !goalsChip.gameObject.activeSelf || household == null)
                return;
            goalsShownAt = Time.unscaledTime;
            var target = GoalTarget(GuideBuilt, GuideGoals);
            var ready = target.HasValue && target.Value.Ready;
            var goals = household.Progress.Goals;
            var done = 0;
            foreach (var goal in goals)
            {
                if (goal.Done)
                    done++;
            }

            goalsArt.sprite = ready ? AreaArt(target.Value.Area) : Art("Present");
            goalsChip.image.color = ready ? Honey : Butter;
            var words = ready ? "Build it!" : done == goals.Count ? "Goals done!" : $"{done} of {goals.Count} goals";
            if (goalsLabel.text == words)
                return;
            goalsLabel.text = words;
            LayoutCareSheet();
            LayoutPetSheet();
        }

        private void TapGoalsChip()
        {
            var target = GoalTarget(GuideBuilt, GuideGoals);
            if (target.HasValue && target.Value.Ready)
                BuildFromGuide(target.Value.Area);
            else
                ShowGoalsFromRoom();
        }

        // Builds the area the goals have opened, then celebrates it. A preview's display-only goals celebrate without saving.
        private void BuildFromGuide(HomeArea area)
        {
            HomeArea? built;
            try
            {
                built = household.BuildHomeArea();
            }
            catch (Exception error)
            {
                ReportFailure(error, "That room couldn't be saved. Please try again.");
                return;
            }

            if (built.HasValue)
            {
                FloatHearts(8, "House");
                Sfx("levelup", 0.8f);
                UpdateStarPill();
                RefreshHomeProps();
                // The road may be open over the Journey's House tab.
                ShowDreamHome();
                ShowUnlock(built.Value);
            }
            else if (PreviewGoals > 0)
            {
                ShowUnlock(area);
            }
        }

        private void ShowRoad()
        {
            if (household == null || safeArea == null)
                return;
            if (road == null)
                road = new GoalRoad(safeArea, CloseRoad, TapRoadArea, GoalsFromRoad);
            var aim = GoalTarget(GuideBuilt, GuideGoals);
            var walker = household.Active;
            road.Show(GuideBuilt, aim, walker?.State != null ? BabyPortrait(walker.State) : null,
                walker?.PetState != null ? PictureOf(PetPortrait(walker.PetState)) : default);
            if (aim.HasValue)
                TellRoad(aim.Value.Area);
            else
                road.Tell("Your dream home is done!", string.Empty, 1, "Every room is built. Well done!");
            RoadSeen = true;
        }

        // The road's sheet: a room, how many of its goals are met and how to get there.
        private void TellRoad(HomeArea area)
        {
            var built = GuideBuilt;
            var goals = GuideGoals;
            var aim = GoalTarget(built, goals);
            var next = aim.HasValue && aim.Value.Area == area;
            var done = DreamHome.IsBuilt(built, area);
            var need = DreamHome.GoalsFor(area);
            var name = DreamHome.Name(area);
            road.Tell(next && !aim.Value.Ready ? "Next: " + name : name,
                done ? "Built" : next && aim.Value.Ready ? "Ready to build" : $"{Math.Min(goals, need)} of {need} goals",
                done ? 1 : next ? aim.Value.Share : Mathf.Clamp01(goals / (float)Math.Max(1, need)), AreaTip(area, built, goals));
        }

        // A tap on a stop of the road: builds the one that is ready, otherwise says what it brings and how to get there.
        private void TapRoadArea(HomeArea area)
        {
            var built = GuideBuilt;
            var goals = GuideGoals;
            var aim = GoalTarget(built, goals);
            if (aim.HasValue && aim.Value.Area == area && aim.Value.Ready)
            {
                CloseRoad();
                BuildFromGuide(area);
                return;
            }

            TellRoad(area);
        }

        private void GoalsFromRoad()
        {
            CloseRoad();
            ShowGoals();
        }

        // How to move forward toward an area, in one or two short sentences.
        private string AreaTip(HomeArea area, int built, long goals)
        {
            var name = DreamHome.Name(area);
            var trips = TripGift(area);
            var gift = DreamHome.Gift(area).ToLowerInvariant() + (trips == null ? string.Empty : " and " + trips.Value.Thing);
            if (DreamHome.IsBuilt(built, area))
                return $"{name} is built! {DreamHome.Gift(area)} now sits in your pets' rooms.";
            var aim = GoalTarget(built, goals);
            if (aim.HasValue && aim.Value.Area == area)
            {
                if (aim.Value.Ready)
                    return trips == null ? $"Tap it to build {gift} for your pets." : $"Tap it to build it. It brings {gift}.";
                var left = Math.Max(1, aim.Value.Need - goals);
                var next = NextGoalHint();
                var more = $"{left} more {(left == 1 ? "goal opens" : "goals open")} the {name}" +
                    (trips == null ? "." : $" and {trips.Value.Trips}.");
                return next == null
                    ? $"{more} Today's goals are done. More tomorrow!"
                    : $"{more} Next goal: {next}.";
            }

            var index = (int)area;
            var before = index > 0 ? $", after the {DreamHome.Name(DreamHome.Areas[index - 1])}" : string.Empty;
            return $"{name} opens at {DreamHome.GoalsFor(area)} goals{before}. It brings {gift}.";
        }

        // Today's first goal still to do, as a short line ("Play 2 times"), or null once all are done.
        private string NextGoalHint()
        {
            var progress = household?.Progress;
            if (progress == null)
                return null;
            foreach (var goal in progress.Goals)
                if (!goal.Done)
                    return GoalText(goal.Kind, Math.Max(1, goal.Target - goal.Count)).ToLowerInvariant();
            return null;
        }

        private void CloseRoad() => road?.Hide();

        // A room built: what it brings, and how far the next one is.
        private void ShowUnlock(HomeArea area)
        {
            if (safeArea == null)
                return;
            if (unlockCard == null)
                unlockCard = new UnlockCard(safeArea, SeeUnlock);
            var goals = GuideGoals;
            var built = Math.Max(GuideBuilt, (int)area + 1);
            unlockCard.Show(area, GoalTarget(built, goals), PetWithRoom() != null);
        }

        // See it: a pet's room, where the new thing stands now. With no pet up to show it to, the card just goes.
        private void SeeUnlock()
        {
            unlockCard.Hide();
            var pet = PetWithRoom();
            if (pet != null && !(view == HouseholdView.PetRoom && petSlot == pet.Slot))
                OpenCompanion(pet.Slot);
        }

        // The pet whose room shows the dream home's things: the active one, else the first that is up. Nothing stands in a
        // fish's tank.
        private HouseholdCompanion PetWithRoom()
        {
            HouseholdCompanion found = null;
            foreach (var companion in household.Companions)
            {
                if (companion.PetState == null || companion.PetState.Species == Species.Fish || household.IsResting(companion.Slot) ||
                    PetIsOut(companion.Slot))
                    continue;
                if (companion == household.Active)
                    return companion;
                found ??= companion;
            }

            return found;
        }

        // Back closes the road or the celebration before anything else.
        private bool CloseGoalOverlays()
        {
            if (CrownMomentShown)
            {
                CloseCrownMoment();
                return true;
            }

            if (HeartsCardShown)
            {
                heartsCard.Hide();
                return true;
            }

            if (MeetCardShown)
            {
                CloseMeeting();
                return true;
            }

            if (unlockCard != null && unlockCard.Shown)
            {
                unlockCard.Hide();
                return true;
            }

            if (road != null && road.Shown)
            {
                CloseRoad();
                return true;
            }

            return false;
        }

        // Every frame: today's goals beside the title (once a second), and the overlays' motion.
        private void UpdateGoalGuide()
        {
            if (Time.unscaledTime - goalsShownAt >= 1)
                ShowGoalsChip();
            road?.Tick(Time.unscaledTime);
            unlockCard?.Tick(Time.unscaledTime, Time.unscaledDeltaTime);
            UpdatePawPower();
            UpdateGardenGate();
            UpdateFameAndShow();
            UpdateFamilies();
        }
    }
}
