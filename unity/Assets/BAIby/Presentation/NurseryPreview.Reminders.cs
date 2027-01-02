using System;
using System.Collections.Generic;
using BAIby.Application;
using BAIby.Simulation;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // Opt-in reminders (docs/care-and-growth.md, Notifications), in Grown-ups behind the parental gate. Off by default;
    // a grown-up picks at most two moments, and each is one gentle note a day for the whole household, 30 minutes after
    // its window opens and only if it is not done yet (ReminderPlanner). While BAIby is open the note shows as a small
    // hint at the top, in a room or on a page; on Android it is also a phone notification (NurseryPreview.Notifications).
    // It never mentions consequences.
    public sealed partial class NurseryPreview
    {
        private RemindersPanel remindersPanel;
        private (Image Pill, Text Label, Image Mark) reminderHint;
        private readonly HashSet<long> remindersShown = new HashSet<long>();
        private float reminderHintSince = -1;
        private float reminderHintFor = 50;
        private float reminderHintWidth;
        // Where the hint was said, and whether it is a reminder, which goes along to other places.
        private HouseholdView hintPlace;
        private bool hintIsReminder;
        // The hint tells how the trip stands: it goes along like a reminder, but not to where that can be seen.
        private bool hintIsTrip;
        // What a tap on the hint does besides taking it away.
        private Action hintTap;

        private void ShowRemindersPanel()
        {
            if (household == null)
                return;

            view = HouseholdView.Reminders;
            ApplyHouseholdView();
            remindersPanel.Show(household);
            remindersPanel.Close.Select();
        }

        private void ToggleReminder(CareMoment moment)
        {
            if (household == null)
                return;

            var picked = new List<CareMoment>(household.ReminderMoments);
            var on = !picked.Contains(moment);
            if (on && picked.Count >= ReminderPlanner.MaxPerDay)
            {
                remindersPanel.Show(household);
                remindersPanel.Feedback.text = "Two reminders a day at most. Turn one off first.";
                return;
            }

            if (on)
                picked.Add(moment);
            else
                picked.Remove(moment);
            try
            {
                household.SetReminderMoments(picked);
            }
            catch (Exception error)
            {
                ReportFailure(error, "That setting couldn't be saved. Please try again.");
                return;
            }

            remindersPanel.Show(household);
            remindersPanel.Feedback.text = on
                ? $"A gentle {RemindersPanel.Title(moment).ToLowerInvariant()} reminder is on."
                : $"The {RemindersPanel.Title(moment).ToLowerInvariant()} reminder is off.";
            if (on)
                AskForReminderPermission();
            else
                ScheduleReminderNotifications();
        }

        // A note when a pet is home from its trip: a switch of its own beside the four moments.
        private void ToggleTripReminder()
        {
            if (household == null)
                return;
            var on = !household.TripReminder;
            try
            {
                household.SetTripReminder(on);
            }
            catch (Exception error)
            {
                ReportFailure(error, "That setting couldn't be saved. Please try again.");
                return;
            }

            remindersPanel.Show(household);
            remindersPanel.Feedback.text = on ? "A note will say when a pet is home again." : "The note for trips is off.";
            if (on)
                AskForReminderPermission();
            else
                ScheduleReminderNotifications();
        }

        // A note when a kitten or a puppy is here (docs/families.md): a switch of its own too.
        private void ToggleBabyReminder()
        {
            if (household == null)
                return;
            var on = !household.BabyReminder;
            try
            {
                household.SetBabyReminder(on);
            }
            catch (Exception error)
            {
                ReportFailure(error, "That setting couldn't be saved. Please try again.");
                return;
            }

            remindersPanel.Show(household);
            remindersPanel.Feedback.text = on ? "A note will say when a kitten or puppy is here." : "The note for a kitten or puppy is off.";
            if (on)
                AskForReminderPermission();
            else
                ScheduleReminderNotifications();
        }

        // On each refresh: a picked moment whose reminder time has come (in the last 30 minutes) and is still not done
        // shows once as a hint; the hint goes when tapped, or about a minute later.
        private void UpdateReminderHint()
        {
            ExpireTopHint();
            if (household == null || household.ReminderMoments.Count == 0 || !ReminderFits)
                return;

            IReadOnlyList<Reminder> due;
            var now = DateTimeOffset.Now;
            try
            {
                now = household.Now;
                due = household.PlanReminders(now - ReminderPlanner.AfterOpen);
            }
            catch (Exception)
            {
                return;
            }

            foreach (var reminder in due)
            {
                if (reminder.At > now)
                    break;
                // (while the game is open a pet's homecoming is told as it happens: TellTripNews)
                if (reminder.IsTrip)
                    continue;
                if (!remindersShown.Add(reminder.At.UtcTicks * 8 + (int)reminder.Moment))
                    continue;
                ShowTopHint(reminder.Text, "Clock", 50);
                hintIsReminder = true;
                break;
            }
        }

        private static bool IsRoom(HouseholdView view) => view == HouseholdView.Nursery || view == HouseholdView.PetRoom;

        // Rooms and pages have a place for a reminder, also over a sheet (none reaches that high). It never breaks into
        // welcoming someone (a visiting friend too), a wish, what a pet brings home from its trip or a goodbye: one that is due
        // then comes after it.
        private bool ReminderFits => IsRoom(view) && !visit.Root.activeSelf || view == HouseholdView.BigHouse && !AtHousePhoto && !PickingFriends ||
            IsSheet(view) && view != HouseholdView.Goodbye ||
            IsPage(view) && (view != HouseholdView.Wish || wishMode == WishMode.Home) && (view != HouseholdView.Trip || TripTakesHints);

        // Where the player is, for a hint: the rooms are one place, a page another, and a sheet is where it lies over.
        private HouseholdView HintPlace => IsSheet(view) ? pageBehind : IsRoom(view) ? HouseholdView.Nursery : view;

        // What care earned stays in the rooms, and any other word on the page it was said on.
        private bool HintStays => hintIsReminder ? ReminderFits && !(hintIsTrip && TripIsSeen) : hintPlace == HintPlace;

        // A small pill at the top of the screen (a reminder, or what care just earned) with its picture; it goes when tapped
        // or a minute later.
        private void ShowTopHint(string text, string art, float seconds = 4, Action tap = null)
        {
            reminderHintFor = seconds;
            hintTap = tap;
            hintPlace = HintPlace;
            hintIsReminder = hintIsTrip = false;
            if (reminderHint.Pill == null)
            {
                reminderHint = Pill("Reminder Hint", safeArea, "", Paper, Ink, Color.white, "Star");
                Place(reminderHint.Mark.rectTransform, new Vector2(0, 0.5f), new Vector2(18, 1), new Vector2(46, 46));
                reminderHint.Label.rectTransform.offsetMin = new Vector2(TopHintLead, 0);
                FitText(reminderHint.Label, 19, 24);
                var rect = (RectTransform)reminderHint.Pill.transform;
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1);
                rect.pivot = new Vector2(0.5f, 1);
                var button = rect.gameObject.AddComponent<Button>();
                button.targetGraphic = reminderHint.Pill;
                reminderHint.Pill.raycastTarget = true;
                button.onClick.AddListener(TapTopHint);
                SoftShapes.Lift(rect.gameObject);
            }

            var root = (RectTransform)reminderHint.Pill.transform;
            reminderHint.Label.text = text;
            SetArt(reminderHint.Mark, art);
            reminderHintWidth = PillWidth(reminderHint.Label, TopHintLead) + 6;
            PlaceTopHint();
            root.SetAsLastSibling();
            root.gameObject.SetActive(true);
            reminderHintSince = Time.unscaledTime;
        }

        private const float TopHintLead = 74;

        // A line too long for the screen takes a second one.
        private bool TopHintWraps => reminderHintWidth > safeArea.rect.width - Px(32);
        private float TopHintHeight => Px(TopHintWraps ? 60 : 44);

        // Every frame while it shows: right after launch the canvas does not know its own size yet.
        private void PlaceTopHint()
        {
            var root = (RectTransform)reminderHint.Pill.transform;
            root.sizeDelta = new Vector2(Mathf.Min(reminderHintWidth, safeArea.rect.width - Px(32)), TopHintHeight);
            reminderHint.Label.horizontalOverflow = TopHintWraps ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
            root.anchoredPosition = new Vector2(0, -TopHintTop());
        }

        // How far down the top toast sits: clear of a room's header or of a page's title row and tabs, else near the top.
        private float TopHintTop()
        {
            if (header.activeInHierarchy)
            {
                var top = HeaderTop + ((RectTransform)header.transform).rect.height + 20;
                // The present's clock hangs under the stars, in the condition chip's row when there is one.
                var chip = CrownChipShown || conditionChip != null && conditionChip.gameObject.activeSelf;
                return PresentTimerRoom > 0 && !chip ? top + ChipHeight + 20 : top;
            }

            switch (HintPlace)
            {
                case HouseholdView.Home: return HomePanel.HeadBottom;
                case HouseholdView.Badges: return JourneyPanel.HeaderHeight;
                case HouseholdView.Premium: return PremiumPanel.HeaderHeight;
                case HouseholdView.Friends: return FriendsPage.HeaderHeight;
                case HouseholdView.Fame:
                case HouseholdView.Show:
                case HouseholdView.Family: return PageHead.Bottom;
                case HouseholdView.Shop:
                case HouseholdView.BigHouse:
                case HouseholdView.Wish: return PageHead.Bottom;
                case HouseholdView.Trip: return TripHintTop;
                default: return Px(10);
            }
        }

        // A care toast goes after a few seconds; a reminder stays about a minute (checked every frame).
        private void ExpireTopHint()
        {
            if (reminderHint.Pill == null || reminderHintSince < 0)
                return;
            if (Time.unscaledTime - reminderHintSince > reminderHintFor)
                HideReminderHint();
            else
                PlaceTopHint();
        }

        private void TapTopHint()
        {
            var tap = hintTap;
            HideReminderHint();
            tap?.Invoke();
        }

        private void HideReminderHint()
        {
            if (reminderHint.Pill != null)
                reminderHint.Pill.gameObject.SetActive(false);
            reminderHintSince = -1;
        }

        private sealed class RemindersPanel
        {
            public const float Height = RowsTop + 6 * ListRow.Step + 60;
            private const float RowsTop = 244;

            private readonly ListRow[] rows;
            private readonly ListRow trip;
            private readonly ListRow baby;

            public GameObject Root { get; }
            public Button Close { get; }
            public Text Feedback { get; }

            public RemindersPanel(RectTransform content, Action close, Action<CareMoment> toggle, Action toggleTrip, Action toggleBaby)
            {
                Root = content.parent.gameObject;
                Close = SheetTitle("Reminders Heading", content, "Reminders", "Close reminders", close).Close;
                var detail = SheetNote("Reminders Detail", content, 92, 234);
                detail.alignment = TextAnchor.UpperLeft;
                detail.text = "Pick up to two. Each is one gentle note, 30 minutes after it starts, and only if it isn't done yet. " +
                    "Never at night, during naps, in Away mode or after two days away. On the web it shows while BAIby is open.";
                rows = new ListRow[ReminderPlanner.Choices.Count];
                for (var i = 0; i < rows.Length; i++)
                {
                    var moment = ReminderPlanner.Choices[i];
                    rows[i] = new ListRow("Reminder " + moment, content, Picture(moment), Title(moment), string.Empty, () => toggle(moment),
                        RowEnd.Switch);
                    rows[i].Place(RowsTop + i * ListRow.Step);
                }

                trip = new ListRow("Reminder Trip", content, "Trips/Backpack", "Home from a trip", string.Empty, toggleTrip, RowEnd.Switch);
                trip.Place(RowsTop + rows.Length * ListRow.Step);
                baby = new ListRow("Reminder Baby", content, "NestFull", "A new kitten or puppy", string.Empty, toggleBaby, RowEnd.Switch);
                baby.Place(RowsTop + (rows.Length + 1) * ListRow.Step);

                Feedback = SheetNote("Reminders Feedback", content, Height - 60, Height);
                SetSheetHeight(content, Height);
                Root.SetActive(false);
            }

            private static string Picture(CareMoment moment)
            {
                switch (moment)
                {
                    case CareMoment.Morning: return "Sunrise";
                    case CareMoment.Afternoon: return "Ball";
                    case CareMoment.Evening: return "Porridge";
                    default: return "Moon";
                }
            }

            public static string Title(CareMoment moment)
            {
                switch (moment)
                {
                    case CareMoment.Morning: return "Breakfast";
                    case CareMoment.Afternoon: return "After school";
                    case CareMoment.Evening: return "Dinner";
                    default: return "Bedtime";
                }
            }

            public void Show(HouseholdSession household)
            {
                Feedback.text = string.Empty;
                for (var i = 0; i < rows.Length; i++)
                    rows[i].SetSwitch(Contains(household.ReminderMoments, ReminderPlanner.Choices[i]));
                trip.SetSwitch(household.TripReminder);
                baby.SetSwitch(household.BabyReminder);
            }

            private static bool Contains(IReadOnlyList<CareMoment> list, CareMoment moment)
            {
                foreach (var item in list)
                    if (item == moment)
                        return true;
                return false;
            }
        }
    }
}
