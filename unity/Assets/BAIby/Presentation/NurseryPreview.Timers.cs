using System;
using System.Collections.Generic;
using BAIby.Simulation;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // Visible timers (docs/ui-and-progression-plan.md, slice 2; ActionClock). Every limit shows when it comes round:
    // a small badge on the Feed tile ("2h 10m", "Now", "Late") and the Photo tile ("2 left", or the time to midnight),
    // a present with the time to the next one under the stars, and a note when today's care stars are full.
    // Nothing here blocks anything: feeding early still works, it just isn't a meal on time.
    public sealed partial class NurseryPreview
    {
        private readonly Dictionary<Button, (Image Pill, Text Label)> tileBadges = new Dictionary<Button, (Image, Text)>();
        private readonly List<Button> petMealTiles = new List<Button>();
        private float timersIn;
        private (Image Pill, Text Label) presentTimer;
        private long starsFullNotedDay = long.MinValue;

        // Each frame, once a second: the badges and the present chip of the room on screen.
        private void UpdateTimers()
        {
            timersIn -= Time.unscaledDeltaTime;
            if (timersIn > 0 || household == null)
                return;
            timersIn = 1;
            DateTimeOffset now;
            try
            {
                now = household.Now;
            }
            catch (Exception)
            {
                return;
            }

            if (view == HouseholdView.Nursery && session?.State != null)
            {
                var state = session.State;
                Badge(feedButton, state.Care != null ? ActionClock.Meal(BabySimulation.Routine(state), now) : ActionStatus.Free, now);
                Badge(photoButton, ActionClock.Photos(session.PhotosLeft, now, ActionClock.NextAgeDay(state.TimeCheckpoint, state.Age, now)), now);
            }
            else if (view == HouseholdView.PetRoom)
            {
                var pet = FindCompanion(petSlot)?.PetSession;
                var meal = pet?.Routine != null ? ActionClock.Meal(pet.Routine, now) : ActionStatus.Free;
                foreach (var tile in petMealTiles)
                    Badge(tile, meal, now);
                if (petPhotoButton != null && pet != null)
                    Badge(petPhotoButton, ActionClock.Photos(pet.PhotosLeft, now,
                        pet.State != null ? ActionClock.NextAgeDay(pet.State.TimeCheckpoint, pet.State.Age, now) : (DateTimeOffset?)null), now);
                var (chip, ground) = TripChip();
                Badge(petTripButton, chip, ground);
                Badge(petPresentsButton, presentWaits ? "New!" : null, Berry);
            }
            else if (view == HouseholdView.BigHouse)
                ShowFriendsBadge();

            UpdatePresentTimer(now);
        }

        // A pill on the tile's top edge, coloured by how the action stands; none when there is nothing to say, or when the
        // tile already asks for attention.
        private void Badge(Button tile, ActionStatus status, DateTimeOffset now) =>
            Badge(tile, status.Badge(now), status.Gate == ActionGate.Due ? Fern : status.Gate == ActionGate.Late ? Berry
                : status.Gate == ActionGate.DoneToday ? Mist : Paper);

        private void Badge(Button tile, string text, Color ground)
        {
            if (tile == null)
                return;
            if (!tileBadges.TryGetValue(tile, out var badge))
            {
                if (string.IsNullOrEmpty(text))
                    return;
                var rect = Box("Timer Badge", tile.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, Vector2.zero);
                rect.pivot = new Vector2(0.5f, 0.5f);
                var pill = Surface(rect, Paper);
                SoftShapes.Pill(pill);
                Edge(pill);
                var label = Label("Timer Label", rect, "", 24, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one,
                    Vector2.zero, FontStyle.Bold);
                badge = (pill, label);
                tileBadges[tile] = badge;
            }

            var shown = !string.IsNullOrEmpty(text) && !tile.GetComponent<TileFace>().Low;
            badge.Pill.gameObject.SetActive(shown);
            if (!shown)
                return;
            badge.Label.text = text;
            badge.Pill.color = ground;
            var rectTransform = (RectTransform)badge.Pill.transform;
            rectTransform.sizeDelta = new Vector2(Mathf.Max(TextWidth(badge.Label) + 26, 48), 40);
            rectTransform.anchoredPosition = new Vector2(0, 2);
        }

        // What the present's clock takes of the row it shares with the condition chip, with the gap beside it.
        private float PresentTimerRoom => presentTimer.Pill != null && presentTimer.Pill.gameObject.activeSelf
            ? presentTimer.Pill.rectTransform.sizeDelta.x + HeaderGap : 0;

        // The next present while it is on its way: its picture and "1h 15m", under the stars.
        private void UpdatePresentTimer(DateTimeOffset now)
        {
            var before = PresentTimerRoom;
            var slot = RoomSlot();
            var show = false;
            if (slot >= 0 && present != null && !present.gameObject.activeSelf)
            {
                DateTimeOffset? next = null;
                try
                {
                    next = household.NextDropAt(slot);
                }
                catch (Exception)
                {
                    // No present clock for this companion: no chip.
                }

                // The present's clock is the companion's own (it follows a playtest's Next day), like DropReady.
                if (next.HasValue)
                {
                    var own = household.PetNow(slot);
                    var status = ActionClock.Present(false, next.Value, own);
                    if (status.Gate == ActionGate.Waiting)
                    {
                        EnsurePresentTimer();
                        presentTimer.Label.text = status.Badge(own);
                        presentTimer.Pill.rectTransform.sizeDelta = new Vector2(PillWidth(presentTimer.Label, 58), ChipHeight);
                        show = true;
                    }
                }
            }

            if (presentTimer.Pill != null)
                presentTimer.Pill.gameObject.SetActive(show);
            if (!Mathf.Approximately(before, PresentTimerRoom))
                LayoutTopStack();
        }

        private void EnsurePresentTimer()
        {
            if (presentTimer.Pill != null)
                return;
            var rect = Box("Present Timer", header.transform, Vector2.one, Vector2.one, Vector2.zero, Vector2.zero);
            rect.pivot = Vector2.one;
            rect.anchoredPosition = new Vector2(0, -HeaderRow - 20);
            var pill = Surface(rect, Paper);
            SoftShapes.Pill(pill);
            Edge(pill);
            ArtAt("Present Timer Icon", rect, "Present", new Vector2(0, 0.5f), new Vector2(32, 2), 44);
            var label = Label("Present Timer Label", rect, "", 25, Ink, TextAnchor.MiddleLeft, new Vector2(60, 0), Vector2.one,
                Vector2.zero, FontStyle.Bold);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            presentTimer = (pill, label);
        }

        // After care that earned nothing because today's care stars are full: say so once a day, and when they return.
        private void NoteCareStarsFull()
        {
            if (household == null)
                return;
            var progress = household.Progress;
            var now = household.Now;
            var status = ActionClock.CareStars(progress.CareStarsToday, ProgressRules.DailyCareCap, now);
            if (status.Gate != ActionGate.DoneToday || progress.Day == starsFullNotedDay)
                return;
            starsFullNotedDay = progress.Day;
            ShowTopHint($"Today's care stars are full! More in {status.Badge(now)}. Goals and presents still pay.", "Star", 6);
        }
    }
}
