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
        // True while the certificate is signed before the pet is adopted (the stage shows the draft look).
        private bool certificateDraft;

        private void BuildStoryPanels()
        {
            homeReady = new HomeReadyPanel(Tray("Home Ready Panel", false, HomeReadyPanel.Height), HomeReadyBack, BringPetHome);
            certificate = new CertificatePanel(Tray("Certificate Panel", false, CertificatePanel.Height), CloseCertificate, SignCertificate);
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

        // Every item set out: the adoption certificate to sign, with the official name, before the pet comes home.
        private void BringPetHome()
        {
            certificateDraft = true;
            view = HouseholdView.Certificate;
            ApplyHouseholdView();
            certificate.ShowSigning(petAdoption.NameField.text.Trim(), BreedName(draftBreed), SpeciesName(draftSpecies),
                household.Now, household.Progress.Level);
            certificate.FocusName();
        }

        // Signed: the pet is adopted with its official name, the signature is saved, and the stamp lands.
        private void SignCertificate()
        {
            var name = certificate.OfficialName;
            if (string.IsNullOrWhiteSpace(name) || !PetState.IsSavableName(name))
            {
                certificate.Hint("Give your pet an official name (letters, numbers and spaces).");
                return;
            }

            if (certificate.SignaturePoints < 4)
            {
                certificate.Hint("Sign on the line to make it official.");
                return;
            }

            var strokes = certificate.Signature;
            petAdoption.NameField.text = name;
            view = HouseholdView.PetAdoption;
            var count = household.Companions.Count;
            if (!(AdoptPetNow() is HouseholdCompanion companion))
            {
                // Nothing was adopted: stay on the certificate and say so there (the adoption panel is hidden).
                if (household.Companions.Count == count)
                {
                    view = HouseholdView.Certificate;
                    certificate.Hint("Your new pet couldn't be saved. Please try again.");
                }

                return;
            }
            try
            {
                household.SetSignature(companion.Slot, strokes);
            }
            catch (Exception error)
            {
                Debug.LogException(error);
            }

            ShowCertificate(companion, true);
            FloatHearts(6, "Star");
            roadAfterArrival = true;
        }

        private void ShowCertificate(HouseholdCompanion companion, bool arrival)
        {
            var state = companion?.PetState;
            if (state == null)
                return;

            petSlot = companion.Slot;
            certificateDraft = false;
            view = HouseholdView.Certificate;
            ApplyHouseholdView();
            var days = Math.Max(1, (int)Math.Floor((household.Now - companion.AdoptedAt).TotalDays) + 1);
            certificate.Show(state.Name, BreedName(state.Appearance.Breed), SpeciesName(state.Species), companion.AdoptedAt,
                days, household.Progress.Level, arrival, household.SignatureFor(companion.Slot));
            certificate.Close.Select();
        }

        private void CloseCertificate()
        {
            // Before signing, Back returns to getting the home ready; the draft pet is not adopted yet.
            if (certificateDraft)
            {
                ShowHomeReady();
                return;
            }

            var companion = FindCompanion(petSlot);
            if (companion?.PetState != null)
                ShowPetRoom(companion, $"Welcome home, {companion.Name}! Have a look around your new room.");
            else
                ShowHome();
            // Straight after the first adoption: the road ahead, once, so the long goals are clear from day one.
            if (roadAfterArrival && companion?.PetState != null && !RoadSeen)
                ShowRoad();
            roadAfterArrival = false;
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

        // Getting the home ready: three things to set out (a bed, a bowl, a toy, or what the species needs), the next one in
        // yellow, a tick on each one set out, and Bring home once all three are ready.
        private sealed class HomeReadyPanel
        {
            public const float Height = 424;
            private const float TilesTop = 128;
            private const float TileHeight = 178;

            private readonly Text line;
            private readonly Button[] items = new Button[3];
            private readonly Image[] ticks = new Image[3];
            private readonly bool[] done = new bool[3];
            private readonly Button bring;
            private readonly Text bringLabel;
            private (string Label, string Art)[] things = new (string, string)[3];
            private string pet;

            public GameObject Root { get; }

            public HomeReadyPanel(RectTransform content, Action back, Action bringHome)
            {
                Root = content.parent.gameObject;
                SheetTitle("Home Ready Heading", content, "Get the home ready", "Home ready back", back);
                line = SheetNote("Home Ready Line", content, 76, 114);
                for (var i = 0; i < items.Length; i++)
                {
                    var index = i;
                    items[i] = CareTile("Home ready item " + i, content, "", "PetBed", () => Tick(index));
                    PlaceFromTop((RectTransform)items[i].transform, i / 3f, (i + 1) / 3f, TilesTop, TilesTop + TileHeight,
                        i == 0 ? 3 : 8, i == 2 ? 3 : 8);
                    items[i].GetComponent<TileFace>().Fit(200, TileHeight);
                    ticks[i] = ChosenMark("Done", items[i].transform, 52);
                }

                bring = ActionButton("Bring pet home", content, 0, 1, 0, 0, bringHome, Fern, Ink);
                bringLabel = bring.GetComponentInChildren<Text>();
                FitText(bringLabel, 26, 36);
                PlaceFromTop((RectTransform)bring.transform, 0, 1, TilesTop + TileHeight + 24, Height, 3, 3);
                SetSheetHeight(content, Height);
                Root.SetActive(false);
            }

            public void Show(Species species, string name)
            {
                pet = name;
                things = species == Species.Fish ? new[] { ("Water", "Bucket"), ("Plants", "Sprout"), ("Flakes", "Flakes") }
                    : species == Species.Rabbit ? new[] { ("Hutch", "House"), ("Hay", "Hay"), ("Litter", "LitterTray") }
                    : species == Species.Hamster ? new[] { ("Bedding", "Bedding"), ("Seeds", "SeedBowl"), ("Wheel", "Wheel") }
                    : species == Species.Dog ? new[] { ("Bed", "PetBed"), ("Water", "WaterBowl"), ("Toy", "Ball") }
                    : new[] { ("Bed", "PetBed"), ("Food", "KibbleBowl"), ("Toy", "Wand") };
                for (var i = 0; i < done.Length; i++)
                {
                    done[i] = false;
                    items[i].GetComponent<TileFace>().Caption.text = things[i].Label;
                    SetArt(items[i].GetComponent<TileFace>().Art, things[i].Art);
                }

                Refresh();
            }

            public void FocusFirst() => items[0].Select();

            private void Tick(int index)
            {
                if (!done[index])
                {
                    done[index] = true;
                    Sfx("pop", 0.7f);
                }

                Refresh();
                if (Array.TrueForAll(done, d => d))
                    bring.Select();
            }

            private void Refresh()
            {
                var next = Array.IndexOf(done, false);
                for (var i = 0; i < items.Length; i++)
                {
                    ticks[i].gameObject.SetActive(done[i]);
                    items[i].GetComponent<TileFace>().SetAsked(i == next);
                }

                var left = Array.FindAll(done, d => !d).Length;
                line.text = left == 0 ? $"All ready for {pet}!" : $"Set out {left} {(left == 1 ? "thing" : "things")} for {pet}.";
                bring.interactable = left == 0;
                bringLabel.text = $"Bring {pet} home";
            }
        }

        private sealed class CertificatePanel
        {
            public const float Height = 760;

            private readonly Text title;
            private readonly Text body;
            private readonly Text nameLabel;
            private readonly InputField nameField;
            private readonly SignaturePad pad;
            private readonly Text padCaption;
            private readonly GameObject stamp;
            private readonly Button clear;
            private readonly Button sign;
            private readonly Text hint;

            public GameObject Root { get; }
            public Button Close { get; }
            public string OfficialName => nameField.text.Trim();
            public int SignaturePoints => pad.PointCount;
            public string Signature => pad.Encode();

            public CertificatePanel(RectTransform content, Action close, Action signIt)
            {
                Root = content.parent.gameObject;
                var card = Box("Certificate Card", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(card, 0, 1, 0, 632, 3, 3);
                var paper = Surface(card, Butter);
                SoftShapes.Radius(paper, Px(20));
                Edge(paper);
                var edge = Box("Certificate Edge", card, Vector2.zero, Vector2.one, new Vector2(Px(7), Px(7)), new Vector2(-Px(7), -Px(7)));
                SoftShapes.Dashed(Surface(edge, WithAlpha(ButterInk, 0.55f)), Px(15));
                title = Label("Certificate Title", card, "", 42, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero,
                    FontStyle.Bold);
                FitText(title, 28, 42);
                PlaceFromTop(title.rectTransform, 0, 1, 20, 80, 30, 30);
                body = Label("Certificate Body", card, "", 26, ButterInk, TextAnchor.UpperCenter, Vector2.zero, Vector2.one, Vector2.zero,
                    FontStyle.Bold);
                body.horizontalOverflow = HorizontalWrapMode.Wrap;
                FitText(body, 20, 26);
                body.supportRichText = true; // the official name stands out; names are letters, numbers and spaces only
                PlaceFromTop(body.rectTransform, 0, 1, 84, 240, 30, 30);

                // The official name, typed on the certificate itself.
                nameLabel = Label("Certificate Name Label", card, "Official name", 24, ButterInk, TextAnchor.MiddleLeft,
                    Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                PlaceFromTop(nameLabel.rectTransform, 0, 1, 232, 265, 34, 34);
                var field = Box("Certificate Name", card, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(field, 0, 1, 264, 345, 28, 28);
                nameField = field.gameObject.AddComponent<InputField>();
                nameField.targetGraphic = TextField(field);
                nameField.characterLimit = 28;
                nameField.lineType = InputField.LineType.SingleLine;
                nameField.textComponent = Label("Certificate Name Text", field, "", 32, Ink, TextAnchor.MiddleCenter,
                    new Vector2(16, 0), Vector2.one, new Vector2(-16, 0), FontStyle.Bold);

                // The signing area: big enough to sign comfortably with a finger (or the mouse).
                var padBox = Box("Certificate Signature", card, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(padBox, 0, 1, 356, 574, 28, 28);
                var padSurface = Surface(padBox, Color.white);
                padSurface.raycastTarget = true;
                SoftShapes.Radius(padSurface, Px(14));
                Edge(padSurface, 2);
                var line = Box("Certificate Signature Line", padBox, new Vector2(0.06f, 0.2f), new Vector2(0.94f, 0.2f),
                    new Vector2(0, -1.5f), new Vector2(0, 1.5f));
                Surface(line, Divider);
                pad = padBox.gameObject.AddComponent<SignaturePad>();
                padCaption = Label("Certificate Sign Here", card, "Sign here", 24, ButterInk, TextAnchor.MiddleLeft,
                    Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                PlaceFromTop(padCaption.rectTransform, 0, 1, 578, 610, 34, 34);

                // The stamp that lands once it is signed.
                var ring = Box("Certificate Stamp", card, new Vector2(0.78f, 0), new Vector2(0.78f, 0), new Vector2(-Px(58), 60),
                    new Vector2(Px(58), 60 + Px(40)));
                ring.localRotation = Quaternion.Euler(0, 0, 12);
                SoftShapes.Outline(Surface(ring, Berry), Px(16));
                Label("Certificate Stamp Label", ring, "OFFICIAL", 32, BlushInk, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one,
                    Vector2.zero, FontStyle.Bold);
                stamp = ring.gameObject;

                hint = SheetNote("Certificate Hint", content, 636, 670);

                clear = ActionButton("Clear signature", content, 0, 0.3f, 0, 0, () => pad.Clear(), Paper, Ink);
                clear.GetComponentInChildren<Text>().text = "Clear";
                PlaceFromTop((RectTransform)clear.transform, 0, 0.3f, 676, Height, 3, 8);
                sign = ActionButton("Sign certificate", content, 0.3f, 1, 0, 0, signIt, Fern, Ink);
                sign.GetComponentInChildren<Text>().text = "Sign & welcome home";
                PlaceFromTop((RectTransform)sign.transform, 0.3f, 1, 676, Height, 8, 3);
                Close = ActionButton("Close certificate", content, 0, 1, 0, 0, close, Fern, Ink);
                Close.GetComponentInChildren<Text>().text = "Done";
                PlaceFromTop((RectTransform)Close.transform, 0, 1, 676, Height, 3, 3);
                SetSheetHeight(content, Height);
                Root.SetActive(false);
            }

            // Before the pet comes home: type the official name and sign.
            public void ShowSigning(string name, string breed, string species, DateTimeOffset today, int level)
            {
                title.text = "Adoption certificate";
                body.text = $"This certifies that a {breed} {species.ToLowerInvariant()}\nis officially joining the family.\n" +
                    $"Gotcha day: {today.ToString("d MMMM yyyy", CultureInfo.InvariantCulture)}\nCarer level {level}";
                PlaceFromTop(body.rectTransform, 0, 1, 84, 236, 30, 30);
                nameField.text = name;
                nameField.interactable = true;
                nameLabel.gameObject.SetActive(true);
                nameField.gameObject.SetActive(true);
                pad.ReadOnly = false;
                pad.Clear();
                padCaption.text = "Sign here with your finger";
                stamp.SetActive(false);
                hint.text = string.Empty;
                clear.gameObject.SetActive(true);
                sign.gameObject.SetActive(true);
                Close.gameObject.SetActive(false);
            }

            public void FocusName() => nameField.Select();

            public void Hint(string text) => hint.text = text;

            // Signed (just now, or on a gotcha day): the name, the saved signature and the stamp.
            public void Show(string name, string breed, string species, DateTimeOffset adopted, int days, int level, bool arrival,
                string signature)
            {
                title.text = arrival ? "Adoption certificate" : $"Happy gotcha day, {name}!";
                var date = adopted.ToString("d MMMM yyyy", CultureInfo.InvariantCulture);
                body.text = $"This certifies that\n<size=44>{name}</size>\nthe {breed} {species.ToLowerInvariant()}\nis officially part of the family.\n" +
                    $"Gotcha day: {date}\n" + (arrival ? "Day 1 together" : $"{days} days together") + $" · Carer level {level}";
                PlaceFromTop(body.rectTransform, 0, 1, 84, 344, 30, 30);
                nameLabel.gameObject.SetActive(false);
                nameField.gameObject.SetActive(false);
                pad.ReadOnly = true;
                pad.Show(signature);
                padCaption.text = signature != null ? "Signed by the carer" : string.Empty;
                stamp.SetActive(true);
                hint.text = string.Empty;
                clear.gameObject.SetActive(false);
                sign.gameObject.SetActive(false);
                Close.gameObject.SetActive(true);
            }
        }
    }
}
