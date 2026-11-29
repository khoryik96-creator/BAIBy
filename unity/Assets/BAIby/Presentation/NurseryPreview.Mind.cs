using System;
using System.Linq;
using BAIby.Application;
using BAIby.Simulation;
using BAIby.Simulation.Pets;

namespace BAIby.Presentation
{
    // The companion mind's quieter signs (docs/companion-mind.md): moods that come from what happened, not only from the
    // bars (proud of a new skill, playful after getting what it wanted, delighted after bringing a gift), and dreams while
    // it naps, made from its real memories: the newest gift on its shelf, a recent photo or its latest milestone.
    public sealed partial class NurseryPreview
    {
        // An event mood for the care line, or empty (the bar moods in MoodWord come first).
        private string EventMood(HouseholdCompanion companion)
        {
            var state = companion?.PetState;
            if (state == null || household == null)
                return string.Empty;
            var now = household.PetNow(companion.Slot);
            var gift = household.LastGiftAt(companion.Slot);
            if (gift.HasValue && now - gift.Value < TimeSpan.FromHours(2))
                return " · Delighted";
            var journal = companion.PetSession?.Journal;
            var milestone = journal?.Entries.LastOrDefault(e => e.Kind == JournalKind.Milestone);
            if (milestone != null && now - milestone.At < TimeSpan.FromDays(1) && now >= milestone.At)
                return " · Proud";
            if (household.WantMetThisStretch(companion.Slot))
                return " · Playful";
            return string.Empty;
        }

        // While the pet naps: what it is dreaming of (null when it is awake or has nothing to dream of yet).
        // settling: it was just tucked in for a rest or a nap (a dog's short snooze counts too).
        private string DreamLine(HouseholdCompanion companion, bool settling = false)
        {
            var state = companion?.PetState;
            if (state == null || !(settling || PetSimulation.IsNapping(state) || household.IsResting(companion.Slot)))
                return null;
            var gifts = household.GiftsFrom(companion.Slot);
            var journal = companion.PetSession?.Journal;
            var photo = journal?.Entries.LastOrDefault(e => e.Kind == JournalKind.Photo &&
                (e.Moment == PhotoMoment.Playing || e.Moment == PhotoMoment.Cuddle || e.Moment == PhotoMoment.Story));
            var milestone = journal?.Entries.LastOrDefault(e => e.Kind == JournalKind.Milestone && e.Skill != MotorSkill.None &&
                e.Skill != MotorSkill.Sitting);
            var name = state.Name;
            var paws = state.Species == Species.Fish ? "fins flutter" : state.Species == Species.Dog ? "paws twitch" : "whiskers twitch";
            if (gifts.Count > 0 && photo != null)
                return $"Shh, {name} is dreaming of {PetWants.GiftName(gifts[gifts.Count - 1])} and {DreamOf(photo.Moment)}. Little {paws}.";
            if (gifts.Count > 0)
                return $"Shh, {name} is dreaming of {PetWants.GiftName(gifts[gifts.Count - 1])}. Little {paws}.";
            if (milestone != null)
                return $"Shh, {name} is dreaming of {SkillGerund(milestone.Skill)}. Little {paws}.";
            if (photo != null)
                return $"Shh, {name} is dreaming of {DreamOf(photo.Moment)}. Little {paws}.";
            return null;
        }

        private static string DreamOf(PhotoMoment moment)
        {
            switch (moment)
            {
                case PhotoMoment.Playing: return "your big game together";
                case PhotoMoment.Cuddle: return "a cosy cuddle with you";
                case PhotoMoment.Story: return "story time";
                default: return "you";
            }
        }
    }
}
