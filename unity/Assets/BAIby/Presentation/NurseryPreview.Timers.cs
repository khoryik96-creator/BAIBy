using System;
using System.Collections.Generic;
using BAIby.Simulation;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // Visible timers (docs/ui-and-progression-plan.md, slice 2; ActionClock). Every limit shows when it comes round:
    // a small badge on the Feed tile ("2h 10m", "Now", "Late") and the Photo tile ("2 left", or the time to midnight),
    // a "Present in 1h 15m" chip where the next present will appear, and a note when today's care stars are full.
    // Nothing here blocks anything: feeding early still works, it just isn't a meal on time.
    public sealed partial class NurseryPreview
    {
        private readonly Dictionary<Button, (Image Pill, Text Label)> tileBadges = new Dictionary<Button, (Image, Text)>();
        private readonly List<Button> petMealTiles = new List<Button>();
        private float timersIn;
        private (Image Pill, Text Label, Image Mark) presentTimer;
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
            }

            UpdatePresentTimer(now);
        }

        // A pill in the tile's top right corner, coloured by how the action stands; none when there is nothing to say.
        private void Badge(Button tile, ActionStatus status, DateTimeOffset now)
        {
            if (tile == null)
                return;
            var text = status.Badge(now);
            if (!tileBadges.TryGetValue(tile, out var badge))
            {
                if (string.IsNullOrEmpty(text))
                    return;
                // On the tile's top edge, centred, so it never covers the tile's icon.
                var rect = Box("Timer Badge", tile.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, Vector2.zero);
                rect.pivot = new Vector2(0.5f, 0.5f);
                var pill = Surface(rect, Paper);
                SoftShapes.Pill(pill);
                var label = Label("Timer Label", rect, "", 19, Secondary, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one,
                    Vector2.zero, FontStyle.Bold);
                badge = (pill, label);
                tileBadges[tile] = badge;
            }

            badge.Pill.gameObject.SetActive(!string.IsNullOrEmpty(text));
            if (string.IsNullOrEmpty(text))
                return;
            badge.Label.text = text;
            switch (status.Gate)
            {
                case ActionGate.Due:
                    badge.Pill.color = Fern;
                    badge.Label.color = Color.white;
                    break;
                case ActionGate.Late:
                    badge.Pill.color = BlushInk;
                    badge.Label.color = Color.white;
                    break;
                case ActionGate.DoneToday:
                    badge.Pill.color = Mist;
                    badge.Label.color = Muted;
                    break;
                default:
                    badge.Pill.color = new Color(1, 1, 1, 0.92f);
                    badge.Label.color = Secondary;
                    break;
            }

            var rectTransform = (RectTransform)badge.Pill.transform;
            rectTransform.sizeDelta = new Vector2(Mathf.Max(TextWidth(badge.Label) + 22, 40), 32);
            rectTransform.anchoredPosition = new Vector2(0, 2);
            SoftShapes.Lift(badge.Pill.gameObject);
        }

        // Where the next present will appear, while it is on its way: "Present in 1h 15m".
        private void UpdatePresentTimer(DateTimeOffset now)
        {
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
                        presentTimer.Label.text = "Present in " + status.Badge(own);
                        var rect = (RectTransform)presentTimer.Pill.transform;
                        rect.sizeDelta = new Vector2(PillWidth(presentTimer.Label, Px(10) + 30) + Px(10), 46);
                        show = true;
                    }
                }
            }

            if (presentTimer.Pill != null)
                presentTimer.Pill.gameObject.SetActive(show);
        }

        private void EnsurePresentTimer()
        {
            if (presentTimer.Pill != null)
                return;
            presentTimer = Pill("Present Timer", safeArea, "", new Color(1, 1, 1, 0.88f), Secondary, PresentTint, "Star");
            var rect = (RectTransform)presentTimer.Pill.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.04f, 0.5f);
            rect.pivot = new Vector2(0, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            presentTimer.Label.fontSize = 20;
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
