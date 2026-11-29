using System;
using System.Collections.Generic;
using System.Globalization;
using BAIby.Application;
using BAIby.Simulation;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // The adoption story around a new pet:
    // - "Get the home ready" before it comes home: three things to set out (a bed, a bowl, a toy, in the species' own
    //   words); each tap ticks one off, and nothing can go wrong.
    // - The adoption certificate right after it arrives, and again on each yearly gotcha day.
    // - A first-week story: on each of its first seven days, the room opens with a short line about settling in,
    //   ending "Settled in!" on day 7. Shown once a day per pet while BAIby is open; nothing is saved.
    public sealed partial class NurseryPreview
    {
        private HomeReadyPanel homeReady;
        private CertificatePanel certificate;
        private readonly HashSet<string> storiesShown = new HashSet<string>();

        private void BuildStoryPanels()
        {
            homeReady = new HomeReadyPanel(Tray("Home Ready Panel", false, HomeReadyPanel.Height), HomeReadyBack, BringPetHome);
            certificate = new CertificatePanel(Tray("Certificate Panel", false, CertificatePanel.Height), CloseCertificate);
        }

        private void ShowHomeReady()
        {
            view = HouseholdView.HomeReady;
            ApplyHouseholdView();
            homeReady.Show(draftSpecies, petAdoption.NameField.text.Trim());
            homeReady.FocusFirst();
        }

        private void HomeReadyBack()
        {
            view = HouseholdView.PetAdoption;
            ShowPetAdoptionPage(2);
        }

        // Every item set out: the pet comes home, then its certificate.
        private void BringPetHome()
        {
            view = HouseholdView.PetAdoption;
            if (AdoptPetNow() is HouseholdCompanion companion)
                ShowCertificate(companion, true);
        }

        private void ShowCertificate(HouseholdCompanion companion, bool arrival)
        {
            var state = companion?.PetState;
            if (state == null)
                return;

            petSlot = companion.Slot;
            view = HouseholdView.Certificate;
            ApplyHouseholdView();
            var days = Math.Max(1, (int)Math.Floor((household.Now - companion.AdoptedAt).TotalDays) + 1);
            certificate.Show(state.Name, BreedName(state.Appearance.Breed), SpeciesName(state.Species), companion.AdoptedAt,
                days, household.Progress.Level, arrival);
            certificate.Close.Select();
        }

        private void CloseCertificate()
        {
            var companion = FindCompanion(petSlot);
            if (companion?.PetState != null)
                ShowPetRoom(companion, $"Welcome home, {companion.Name}! Have a look around your new room.");
            else
                ShowHome();
        }

        // The room's opening line on the first seven days (once a day per pet), or a gotcha day's certificate.
        private bool TryStory(HouseholdCompanion companion, out string line)
        {
            line = null;
            var state = companion?.PetState;
            if (state == null || household == null)
                return false;

            var now = household.Now;
            var adopted = companion.AdoptedAt;
            var key = adopted.UtcTicks + ":" + now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            if (!storiesShown.Add(key))
                return false;

            var day = (int)Math.Floor((now - adopted).TotalDays) + 1;
            if (day >= 2 && day <= 7)
            {
                line = FirstWeekLine(state.Name, state.Species, day);
                return true;
            }

            return false;
        }

        // A yearly gotcha day (not the arrival day itself): the certificate comes back with a celebration.
        private bool IsGotchaDay(HouseholdCompanion companion)
        {
            if (companion == null || household == null)
                return false;
            var now = household.Now;
            var adopted = companion.AdoptedAt.ToOffset(now.Offset);
            return now.Year > adopted.Year && now.Month == adopted.Month && now.Day == adopted.Day;
        }

        private static string FirstWeekLine(string name, Species species, int day)
        {
            var home = species == Species.Fish ? "tank" : species == Species.Rabbit ? "pen" : species == Species.Hamster ? "cage" : "home";
            switch (day)
            {
                case 2: return $"Day 2: {name} spent the first night exploring every corner of the new {home}, then curled up close by.";
                case 3: return $"Day 3: {name} is learning your voice and comes over a little faster each time.";
                case 4: return $"Day 4: {name} found a favourite spot in the {home} and naps there happily.";
                case 5: return $"Day 5: {name} played for the first time without looking around first. Trust is growing!";
                case 6: return $"Day 6: {name} greets you as soon as you arrive. This already feels like home.";
                default: return $"Day 7: Settled in! {name} has a home, a routine and you. Here's to many happy days.";
            }
        }

        private sealed class HomeReadyPanel
        {
            public const float Height = 470;

            private readonly Text heading;
            private readonly Text line;
            private readonly Button[] items = new Button[3];
            private readonly Text[] labels = new Text[3];
            private readonly bool[] done = new bool[3];
            private readonly Button bring;
            private readonly Text bringLabel;
            private string[] names = new string[3];
            private string pet;

            public GameObject Root { get; }

            public HomeReadyPanel(RectTransform content, Action back, Action bringHome)
            {
                Root = content.parent.gameObject;
                heading = Label("Home Ready Heading", content, "Get the home ready", 34, Ink, TextAnchor.MiddleLeft,
                    Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                FitText(heading, 24, 34);
                PlaceFromTop(heading.rectTransform, 0, 0.72f, 10, 66);
                var backButton = ActionButton("Home ready back", content, 0.73f, 1, 0, 0, back, Mist, Ink);
                backButton.GetComponentInChildren<Text>().text = "Back";
                PlaceFromTop((RectTransform)backButton.transform, 0.73f, 1, 12, 66, 3, 3);
                SoftShapes.Round(backButton.image, 1f);

                line = Label("Home Ready Line", content, "", 22, Ink, TextAnchor.UpperLeft, Vector2.zero, Vector2.one, Vector2.zero);
                FitText(line, 15, 22);
                PlaceFromTop(line.rectTransform, 0, 1, 72, 136);

                for (var i = 0; i < items.Length; i++)
                {
                    var index = i;
                    var top = 142 + i * 80;
                    var button = ActionButton("Home ready item " + i, content, 0, 1, 0, 0, () => Tick(index), Mist, Ink);
                    PlaceFromTop((RectTransform)button.transform, 0, 1, top, top + 72, 3, 3);
                    var label = button.GetComponentInChildren<Text>();
                    FitText(label, 15, 23);
                    SoftShapes.Radius(button.image, Px(18));
                    SoftShapes.Lift(button.gameObject);
                    items[i] = button;
                    labels[i] = label;
                }

                bring = ActionButton("Bring pet home", content, 0, 1, 0, 0, bringHome, Fern, Color.white);
                bringLabel = bring.GetComponentInChildren<Text>();
                FitText(bringLabel, 16, 24);
                PlaceFromTop((RectTransform)bring.transform, 0, 1, 386, 458, 3, 3);
                SoftShapes.Round(bring.image, 1f);
                SoftShapes.Lift(bring.gameObject);
                Root.SetActive(false);
            }

            public void Show(Species species, string name)
            {
                pet = name;
                names = species == Species.Fish ? new[] { "Fill the tank with fresh water", "Plant the water plants", "Sprinkle a few flakes" }
                    : species == Species.Rabbit ? new[] { "Set up the hutch", "Fill the hay rack", "Lay out the litter tray" }
                    : species == Species.Hamster ? new[] { "Fluff the bedding", "Fill the seed bowl", "Set up the wheel" }
                    : species == Species.Dog ? new[] { "Lay out a cosy bed", "Fill the water bowl", "Find a squeaky toy" }
                    : new[] { "Lay out a cosy bed", "Fill the food bowl", "Find a feather toy" };
                for (var i = 0; i < done.Length; i++)
                    done[i] = false;
                Refresh();
            }

            public void FocusFirst() => items[0].Select();

            private void Tick(int index)
            {
                done[index] = true;
                Refresh();
                if (Array.TrueForAll(done, d => d))
                    bring.Select();
            }

            private void Refresh()
            {
                var count = 0;
                for (var i = 0; i < items.Length; i++)
                {
                    if (done[i])
                        count++;
                    labels[i].text = (done[i] ? "Done · " : string.Empty) + names[i];
                    items[i].image.color = done[i] ? FernSoft : Mist;
                    labels[i].color = done[i] ? FernDeep : Ink;
                }

                var all = count == items.Length;
                line.text = all ? $"Everything is ready for {pet}!" : $"Before {pet} comes home, set out a few things. {count} of 3 ready.";
                bring.interactable = all;
                bringLabel.text = $"Bring {pet} home";
            }
        }

        private sealed class CertificatePanel
        {
            public const float Height = 470;

            private readonly Text title;
            private readonly Text body;

            public GameObject Root { get; }
            public Button Close { get; }

            public CertificatePanel(RectTransform content, Action close)
            {
                Root = content.parent.gameObject;
                var card = Box("Certificate Card", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(card, 0, 1, 8, 372, 3, 3);
                SoftShapes.Radius(Surface(card, Butter), Px(20));
                var edge = Box("Certificate Edge", card, Vector2.zero, Vector2.one, new Vector2(Px(6), Px(6)), new Vector2(-Px(6), -Px(6)));
                SoftShapes.Dashed(Surface(edge, ButterInk), Px(16));
                title = Label("Certificate Title", card, "", 34, ButterInk, TextAnchor.UpperCenter,
                    new Vector2(Px(16), 0), Vector2.one, new Vector2(-Px(16), -Px(16)), FontStyle.Bold);
                FitText(title, 22, 34);
                body = Label("Certificate Body", card, "", 23, Ink, TextAnchor.MiddleCenter,
                    new Vector2(Px(18), Px(12)), Vector2.one, new Vector2(-Px(18), -Px(52)));
                FitText(body, 15, 23);
                Close = ActionButton("Close certificate", content, 0, 1, 0, 0, close, Fern, Color.white);
                Close.GetComponentInChildren<Text>().text = "Done";
                PlaceFromTop((RectTransform)Close.transform, 0, 1, 384, 456, 3, 3);
                SoftShapes.Round(Close.image, 1f);
                Root.SetActive(false);
            }

            public void Show(string name, string breed, string species, DateTimeOffset adopted, int days, int level, bool arrival)
            {
                title.text = arrival ? "Adoption certificate" : $"Happy gotcha day, {name}!";
                var date = adopted.ToString("d MMMM yyyy", CultureInfo.InvariantCulture);
                body.text = $"This certifies that\n{name}\nthe {breed} {species.ToLowerInvariant()}\nis part of the family.\n\n" +
                    $"Gotcha day: {date}\n" + (arrival ? "Day 1 together" : $"{days} days together") + $" · Carer level {level}";
            }
        }
    }
}
