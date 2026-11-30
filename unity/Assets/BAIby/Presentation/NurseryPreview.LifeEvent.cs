using System;
using System.Collections.Generic;
using BAIby.Application;
using BAIby.Simulation;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // Life events (docs/life-journey.md): about once a day, opening the pet's room shows a little moment with two or
    // three choices. No choice is wrong; each grows a trait, and Growth says who the pet is becoming.
    public sealed partial class NurseryPreview
    {
        private LifeEventPanel lifeEvent;
        private LifeEvent shownEvent;
        private int eventSlot = -1;

        private void BuildLifeEventPanel() =>
            lifeEvent = new LifeEventPanel(Tray("Life Event Panel", false, LifeEventPanel.Height), ChooseLifeEvent, LaterLifeEvent);

        private void ApplyLifeEvent() =>
            lifeEvent?.Root.SetActive(shownEvent != null &&
                ((view == HouseholdView.PetRoom && petPanel == PetPanel.Moment) ||
                 (view == HouseholdView.Nursery && activePanel == NurseryPanel.Moment)));

        private void LaterLifeEvent()
        {
            shownEvent = null;
            if (view == HouseholdView.Nursery)
                ShowPanel(NurseryPanel.Care);
            else
                ShowPetPanel(PetPanel.Care);
        }

        // Opens today's moment, once per visit day, when nothing else needs saying first (a pet's room or the nursery).
        private bool TryOpenLifeEvent(HouseholdCompanion companion)
        {
            if (lifeEvent == null || companion == null)
                return false;
            if (companion.PetState != null ? !companion.PetSession.HasCare : companion.State == null)
                return false;
            var happening = household.TodaysLifeEvent(companion.Slot);
            if (happening == null ||
                !storiesShown.Add("moment:" + companion.AdoptedAt.UtcTicks + ":" + household.PetNow(companion.Slot).ToString("yyyy-MM-dd")))
                return false;
            shownEvent = happening;
            eventSlot = companion.Slot;
            var friendIndex = household.FriendIndexFor(companion.Slot, happening);
            Sfx("chime", 0.6f);
            lifeEvent.Show(happening, companion.Name, household.FriendInText(companion.Slot, happening),
                friendIndex < 0 ? string.Empty : Friends.ShortName(household.FriendName(companion.Slot, friendIndex)));
            if (companion.PetState != null)
                ShowPetPanel(PetPanel.Moment);
            else
                ShowPanel(NurseryPanel.Moment);
            return true;
        }

        private void ChooseLifeEvent(int choice)
        {
            var companion = FindCompanion(eventSlot);
            if (companion == null || shownEvent == null)
                return;
            string outcome;
            try
            {
                outcome = household.AnswerLifeEvent(eventSlot, shownEvent.Id, choice);
            }
            catch (Exception error)
            {
                ReportFailure(error, "That couldn't be saved. Please try again.");
                return;
            }

            var trait = shownEvent.Choices[choice].Trait;
            var answeredSocial = shownEvent.Social;
            var answeredId = shownEvent.Id;
            shownEvent = null;
            FloatHearts(5);
            var line = outcome == null ? null : outcome + $" {companion.Name} is growing up {TraitWord(trait)}.";
            if (companion.PetState == null)
            {
                ShowPanel(NurseryPanel.Care);
                Paint(Reaction.None); // Growth picks up the new trait
                // A playdate is a toddler's first friend.
                var chapter = (answeredSocial == SocialKind.Playdate ? NoteToddler(friend: true) : null) ?? NoteTeen() ?? NoteKid() ?? NoteSchool();
                if (line != null)
                    status.text = chapter != null ? line + " " + chapter : line;
                if (answeredId == GrownUpChapter.PathMoment)
                {
                    status.text = GraduationLine(companion.Name, household.PathOf(eventSlot));
                    FloatHearts(12, "Star");
                    ShowProgressNews();
                }

                return;
            }

            petPanel = PetPanel.Care;
            var journey = NotePetJourney(companion);
            PaintPetRoom(journey != null && line != null ? line + " " + journey : line ?? journey);
        }

        // "Friends: Biscuit (good friend), Pepper (new friend)." for Growth (empty before the first playdate).
        private string FriendsLine(int slot)
        {
            var mine = household.FriendsOf(slot);
            if (mine.Count == 0)
                return string.Empty;
            var day = PetCareDays.DayNumber(household.PetNow(slot));
            var parts = new List<string>();
            for (var i = 0; i < Friends.PerCompanion; i++)
            {
                if (mine.TryGetValue(i, out var friend))
                    parts.Add($"{Friends.ShortName(household.FriendName(slot, i))} ({Friends.Closeness(Friends.LevelOn(friend, day))})");
            }

            return "Friends: " + string.Join(", ", parts) + ". ";
        }

        // "Brave and gentle so far." for Growth (empty before the first choice).
        private string TraitLine(int slot)
        {
            var leading = LifeEvents.Leading(household.TraitsOf(slot).Points);
            if (leading.Count == 0)
                return string.Empty;
            var words = new List<string>();
            foreach (var trait in leading)
                words.Add(TraitWord(trait));
            var line = string.Join(" and ", words) + " so far.";
            return char.ToUpperInvariant(line[0]) + line.Substring(1) + " ";
        }

        private static string TraitWord(Trait trait)
        {
            switch (trait)
            {
                case Trait.Brave: return "brave";
                case Trait.Gentle: return "gentle";
                case Trait.Friendly: return "friendly";
                case Trait.Curious: return "curious";
                case Trait.Playful: return "playful";
                default: return "kind";
            }
        }

        private sealed class LifeEventPanel
        {
            public const float Height = 400;
            private readonly Text text;
            private readonly Button[] choices = new Button[3];
            private readonly Text[] labels = new Text[3];

            public GameObject Root { get; }

            public LifeEventPanel(RectTransform content, Action<int> choose, Action later)
            {
                Root = content.parent.gameObject;
                var heading = SheetHeading("Moment Heading", content, "A little moment", Height);
                PlaceFromTop(heading.rectTransform, 0, 0.72f, 12, 70);
                var close = SheetClose("Moment later", "Later", content, Height, later);
                PlaceFromTop((RectTransform)close.transform, 0.74f, 1, 12, 70, 3, 3);
                text = Label("Moment Text", content, "", 24, Ink, TextAnchor.UpperLeft, Vector2.zero, Vector2.one, Vector2.zero);
                FitText(text, 17, 24);
                PlaceFromTop(text.rectTransform, 0, 1, 80, 150);
                for (var i = 0; i < choices.Length; i++)
                {
                    var index = i;
                    choices[i] = ActionButton("Moment choice " + (i + 1), content, 0, 1, 0, 0, () => choose(index),
                        i == 0 ? Peach : i == 1 ? Mint : Sky, Ink);
                    labels[i] = choices[i].GetComponentInChildren<Text>();
                    FitText(labels[i], 16, 23);
                    var top = 160 + i * 74;
                    PlaceFromTop((RectTransform)choices[i].transform, 0, 1, top, top + 66);
                }

                Root.SetActive(false);
            }

            // friend: the friend's name in the moment's text; pal: just the name, for the choices.
            public void Show(LifeEvent happening, string name, string friend, string pal)
            {
                var culture = System.Globalization.CultureInfo.InvariantCulture;
                text.text = string.Format(culture, happening.Text, name, friend);
                for (var i = 0; i < choices.Length; i++)
                {
                    var shown = i < happening.Choices.Count;
                    choices[i].gameObject.SetActive(shown);
                    if (shown)
                        labels[i].text = string.Format(culture, happening.Choices[i].Label, name, pal);
                }
            }
        }
    }
}
