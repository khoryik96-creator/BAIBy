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
    // hint at the top; on Android it is also a phone notification (NurseryPreview.Notifications). It never mentions
    // consequences.
    public sealed partial class NurseryPreview
    {
        private RemindersPanel remindersPanel;
        private (Image Pill, Text Label, Image Mark) reminderHint;
        private readonly HashSet<long> remindersShown = new HashSet<long>();
        private float reminderHintSince = -1;
        private float reminderHintFor = 50;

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

        // On each refresh: a picked moment whose reminder time has come (in the last 30 minutes) and is still not done
        // shows once as a hint; the hint goes at the next refresh or when tapped.
        private void UpdateReminderHint()
        {
            ExpireTopHint();
            if (household == null || household.ReminderMoments.Count == 0)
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
                if (!remindersShown.Add(reminder.At.UtcTicks * 8 + (int)reminder.Moment))
                    continue;
                ShowTopHint(reminder.Text, "Routine", 50);
                break;
            }
        }

        // A small pill at the top of the screen (a reminder, or what care just earned); it goes when tapped or a minute
        // later.
        private void ShowTopHint(string text, string icon, float seconds = 4)
        {
            reminderHintFor = seconds;
            if (reminderHint.Pill == null)
            {
                reminderHint = Pill("Reminder Hint", safeArea, "", Paper, Ink, Fern, "Routine");
                var rect = (RectTransform)reminderHint.Pill.transform;
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1);
                rect.pivot = new Vector2(0.5f, 1);
                var button = rect.gameObject.AddComponent<Button>();
                button.targetGraphic = reminderHint.Pill;
                reminderHint.Pill.raycastTarget = true;
                button.onClick.AddListener(HideReminderHint);
                SoftShapes.Lift(rect.gameObject);
            }

            var root = (RectTransform)reminderHint.Pill.transform;
            reminderHint.Label.text = text;
            reminderHint.Mark.sprite = Icon(icon);
            reminderHint.Mark.enabled = reminderHint.Mark.sprite != null;
            var width = Mathf.Min(PillWidth(reminderHint.Label, Px(10) + 36) + Px(12), ((RectTransform)safeArea).rect.width - Px(32));
            root.sizeDelta = new Vector2(width, Px(44));
            root.anchoredPosition = new Vector2(0, -TopHintTop());
            root.SetAsLastSibling();
            root.gameObject.SetActive(true);
            reminderHintSince = Time.unscaledTime;
        }

        // How far down the top toast sits: below the room's header and need meters when they show (on the same white,
        // a toast over the header ran into the name), else near the top.
        private float TopHintTop()
        {
            var area = (RectTransform)safeArea;
            var top = Px(10);
            var corners = new Vector3[4];
            foreach (var card in new[] { headerCard, needsCard })
            {
                if (card == null || !card.gameObject.activeInHierarchy)
                    continue;
                card.GetWorldCorners(corners);
                var bottom = area.InverseTransformPoint(corners[0]).y;
                top = Mathf.Max(top, area.rect.yMax - bottom + Px(8));
            }

            return top;
        }

        // A care toast goes after a few seconds; a reminder stays about a minute (checked every frame).
        private void ExpireTopHint()
        {
            if (reminderHint.Pill != null && reminderHintSince >= 0 && Time.unscaledTime - reminderHintSince > reminderHintFor)
                HideReminderHint();
        }

        private void HideReminderHint()
        {
            if (reminderHint.Pill != null)
                reminderHint.Pill.gameObject.SetActive(false);
            reminderHintSince = -1;
        }

        private sealed class RemindersPanel
        {
            public const float Height = 520;

            private readonly Text detail;
            private readonly Button[] toggles;
            private readonly Text[] labels;

            public GameObject Root { get; }
            public Button Close { get; }
            public Text Feedback { get; }

            public RemindersPanel(RectTransform content, Action close, Action<CareMoment> toggle)
            {
                Root = content.parent.gameObject;
                var heading = Label("Reminders Heading", content, "Reminders", 38, Ink, TextAnchor.MiddleLeft,
                    Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                PlaceFromTop(heading.rectTransform, 0, 0.72f, 14, 76);
                Close = ActionButton("Close reminders", content, 0.73f, 1, 0, 0, close, Mist, Ink);
                Close.GetComponentInChildren<Text>().text = "Done";
                PlaceFromTop((RectTransform)Close.transform, 0.73f, 1, 16, 76, 3, 3);
                SoftShapes.Round(Close.image, 1f);

                detail = Label("Reminders Detail", content, "", 23, Ink, TextAnchor.UpperLeft, Vector2.zero, Vector2.one,
                    Vector2.zero);
                detail.resizeTextForBestFit = true;
                detail.resizeTextMinSize = 15;
                detail.resizeTextMaxSize = 22;
                PlaceFromTop(detail.rectTransform, 0, 1, 88, 236);

                var choices = ReminderPlanner.Choices;
                toggles = new Button[choices.Count];
                labels = new Text[choices.Count];
                for (var i = 0; i < choices.Count; i++)
                {
                    var moment = choices[i];
                    float left = i % 2 * 0.5f, right = left + 0.5f, top = 246 + i / 2 * 88;
                    var button = ActionButton("Reminder " + moment, content, left, right, 0, 0, () => toggle(moment), Mist, Ink);
                    PlaceFromTop((RectTransform)button.transform, left, right, top, top + 80, 3, 3);
                    var label = button.GetComponentInChildren<Text>();
                    label.resizeTextForBestFit = true;
                    label.resizeTextMinSize = 15;
                    label.resizeTextMaxSize = 23;
                    SoftShapes.Round(button.image, 1f);
                    SoftShapes.Lift(button.gameObject);
                    toggles[i] = button;
                    labels[i] = label;
                }

                Feedback = Label("Reminders Feedback", content, "", 21, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one,
                    Vector2.zero);
                Feedback.resizeTextForBestFit = true;
                Feedback.resizeTextMinSize = 15;
                Feedback.resizeTextMaxSize = 21;
                PlaceFromTop(Feedback.rectTransform, 0, 1, 430, 506);
                Root.SetActive(false);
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
                var picked = household.ReminderMoments;
                detail.text = "Off until you pick. Choose up to two moments: each is one gentle note for the whole " +
                    "household, 30 minutes after it starts, only if it isn't done yet. Nothing at night, during naps " +
                    "or in Away mode, and nothing after two days away from BAIby. On the Web, the note shows while " +
                    "BAIby is open.";
                for (var i = 0; i < toggles.Length; i++)
                {
                    var moment = ReminderPlanner.Choices[i];
                    var on = Contains(picked, moment);
                    toggles[i].image.color = on ? FernSoft : Mist;
                    labels[i].color = on ? FernDeep : Ink;
                    labels[i].text = Title(moment) + (on ? " · On" : " · Off");
                }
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
