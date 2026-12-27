using System;
using System.Collections;
using BAIby.Simulation;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using Unity.Notifications.Android;
#endif

namespace BAIby.Presentation
{
    // Phone reminders on Android (docs/care-and-growth.md, Notifications). The household's picked moments are planned by
    // ReminderPlanner (at most two a day, 48 hours ahead, nothing in quiet hours, Away mode or naps) and handed to the
    // phone as local notifications: no push token, no server, nothing leaves the device. The plan is redone whenever a
    // grown-up changes the reminders and whenever BAIby goes to the background, so moments already done today are
    // dropped and a player who stops opening the app hears nothing after two days. Elsewhere this does nothing and the
    // in-game hint (NurseryPreview.Reminders) is the only reminder.
    public sealed partial class NurseryPreview
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        private const string ReminderChannel = "baiby.routine";
        private bool reminderChannelReady;
#endif

        // Replaces every scheduled reminder with the current plan.
        private void ScheduleReminderNotifications()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                EnsureReminderChannel();
                AndroidNotificationCenter.CancelAllScheduledNotifications();
                if (household == null || household.ReminderMoments.Count == 0 && !household.TripReminder && !household.BabyReminder)
                    return;

                // The plan runs on the household clock (which a playtest can move); the phone needs real time.
                var now = household.Now;
                var real = DateTime.Now;
                foreach (var reminder in household.PlanReminders(now))
                {
                    var fire = real + (reminder.At - now);
                    if (fire <= real.AddMinutes(1))
                        continue;

                    AndroidNotificationCenter.SendNotification(new AndroidNotification
                    {
                        Title = "BAIby",
                        Text = reminder.Text,
                        FireTime = fire,
                        ShouldAutoCancel = true
                    }, ReminderChannel);
                }
            }
            catch (Exception error)
            {
                Debug.LogWarning($"BAIby reminders couldn't be scheduled: {error.Message}");
            }
#endif
        }

        // Back in BAIby: reminders already in the notification shade have done their job.
        private void ClearShownReminderNotifications()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                AndroidNotificationCenter.CancelAllDisplayedNotifications();
            }
            catch (Exception)
            {
                // Nothing to clear.
            }
#endif
        }

        // A grown-up just turned a reminder on: Android 13 and later ask once for permission to post notifications. If the
        // answer is no, Grown-ups says so; the reminder still shows as a hint while BAIby is open.
        private void AskForReminderPermission()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            StartCoroutine(AskForReminderPermissionRoutine());
#else
            ScheduleReminderNotifications();
#endif
        }

        private IEnumerator AskForReminderPermissionRoutine()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            EnsureReminderChannel();
            PermissionRequest request = null;
            try
            {
                request = new PermissionRequest();
            }
            catch (Exception error)
            {
                Debug.LogWarning($"BAIby couldn't ask for notifications: {error.Message}");
            }

            while (request != null && request.Status == PermissionStatus.RequestPending)
                yield return null;

            if (request != null && request.Status != PermissionStatus.Allowed && remindersPanel != null)
                remindersPanel.Feedback.text = "Phone notifications are off for BAIby. The reminder still shows while BAIby is open.";
#endif
            ScheduleReminderNotifications();
            yield break;
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private void EnsureReminderChannel()
        {
            if (reminderChannelReady)
                return;

            AndroidNotificationCenter.RegisterNotificationChannel(new AndroidNotificationChannel
            {
                Id = ReminderChannel,
                Name = "Routine reminders",
                Description = "Gentle care reminders a grown-up chose in BAIby (at most two a day).",
                Importance = Importance.Default
            });
            reminderChannelReady = true;
        }
#endif

        private void OnApplicationQuit() => ScheduleReminderNotifications();
    }
}
