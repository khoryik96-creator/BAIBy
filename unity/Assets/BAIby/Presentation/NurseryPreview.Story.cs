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

        // Getting the home ready, picture first: three big round buttons (a bed, a bowl, a toy, or what the species needs),
        // a green glow on the next one, a tick on each one set out, and Bring home once all three are ready.
        private sealed class HomeReadyPanel
        {
            public const float Height = 470;

            private readonly Text heading;
            private readonly Text line;
            private readonly Button[] items = new Button[3];
            private readonly Image[] discs = new Image[3];
            private readonly Image[] marks = new Image[3];
            private readonly Text[] labels = new Text[3];
            private readonly GameObject[] ticks = new GameObject[3];
            private readonly bool[] done = new bool[3];
            private readonly Button bring;
            private readonly Text bringLabel;
            private (string Label, string Icon, Color Tint)[] things = new (string, string, Color)[3];
            private string pet;

            public GameObject Root { get; }

            public HomeReadyPanel(RectTransform content, Action back, Action bringHome)
            {
                Root = content.parent.gameObject;
                heading = Label("Home Ready Heading", content, "Get the home ready", 38, Ink, TextAnchor.MiddleLeft,
                    Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                FitText(heading, 26, 38);
                PlaceFromTop(heading.rectTransform, 0, 0.72f, 8, 66);
                var backButton = ActionButton("Home ready back", content, 0.73f, 1, 0, 0, back, Mist, Ink);
                backButton.GetComponentInChildren<Text>().text = "Back";
                PlaceFromTop((RectTransform)backButton.transform, 0.73f, 1, 12, 66, 3, 3);
                SoftShapes.Pill(backButton.image);

                line = Label("Home Ready Line", content, "", 26, Secondary, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one,
                    Vector2.zero, FontStyle.Bold);
                FitText(line, 18, 26);
                PlaceFromTop(line.rectTransform, 0, 1, 70, 116);

                for (var i = 0; i < items.Length; i++)
                {
                    var index = i;
                    var button = CareTile("Home ready item " + i, content, "", "Rest", Lilac, () => Tick(index));
                    items[i] = button;
                    var badge = button.transform.Find("Badge");
                    discs[i] = badge.GetComponent<Image>();
                    marks[i] = badge.Find("Icon").GetComponent<Image>();
                    labels[i] = button.GetComponentInChildren<Text>();
                    // A green tick on the corner once it is set out.
                    var tick = Box("Done", badge, Vector2.one, Vector2.one, new Vector2(-40, -40), new Vector2(4, 4));
                    SoftShapes.Disc(Surface(tick, Color.white));
                    SoftShapes.Disc(Surface(Box("Ground", tick, Vector2.zero, Vector2.one, new Vector2(4, 4), new Vector2(-4, -4)),
                        Hex(0x2EA56C)));
                    IconAt("Check", tick, "Check", Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, 24);
                    ticks[i] = tick.gameObject;
                }

                bring = ActionButton("Bring pet home", content, 0, 1, 0, 0, bringHome, Coral, Color.white);
                bringLabel = bring.GetComponentInChildren<Text>();
                SetRole(bringLabel, TextRole.Heading);
                FitText(bringLabel, 22, 34);
                PlaceFromTop((RectTransform)bring.transform, 0, 1, 362, 452, 3, 3);
                SoftShapes.Pill(bring.image);
                Chunky(bring.gameObject, Hex(0xC9463A), 9);
                bring.gameObject.AddComponent<PressBounce>();
                Root.SetActive(false);
            }

            public void Show(Species species, string name)
            {
                pet = name;
                things = species == Species.Fish
                    ? new[] { ("Water", "Bath", Sky), ("Plants", "Growth", Mint), ("Flakes", "Feed", Butter) }
                    : species == Species.Rabbit
                    ? new[] { ("Hutch", "Home", Peach), ("Hay", "Feed", Butter), ("Litter", "Wash", Sky) }
                    : species == Species.Hamster
                    ? new[] { ("Bedding", "Rest", Lilac), ("Seeds", "Bowl", Butter), ("Wheel", "Play", Sky) }
                    : species == Species.Dog
                    ? new[] { ("Bed", "Rest", Lilac), ("Water", "Bowl", Sky), ("Toy", "Plush", Peach) }
                    : new[] { ("Bed", "Rest", Lilac), ("Food", "Bowl", Butter), ("Toy", "Plush", Peach) };
                for (var i = 0; i < done.Length; i++)
                    done[i] = false;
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
                // Lay the three in a row once the sheet has its width.
                var row = new List<(Button, float)>();
                foreach (var item in items)
                    row.Add((item, 1f));
                PlaceTileRow(row, 0, row.Count, 0, 220, 16);
                foreach (var item in items)
                {
                    var rect = (RectTransform)item.transform;
                    rect.anchorMin = new Vector2(rect.anchorMin.x, 1);
                    rect.anchorMax = new Vector2(rect.anchorMax.x, 1);
                    rect.offsetMin = new Vector2(rect.offsetMin.x, -350);
                    rect.offsetMax = new Vector2(rect.offsetMax.x, -126);
                }

                var count = 0;
                var next = -1;
                for (var i = 0; i < items.Length; i++)
                {
                    if (done[i])
                        count++;
                    else if (next < 0)
                        next = i;
                    var (label, icon, tint) = things[i];
                    labels[i].text = label;
                    marks[i].sprite = Icon(icon);
                    marks[i].color = TileInk(tint);
                    discs[i].color = done[i] ? FernSoft : tint;
                    ticks[i].SetActive(done[i]);
                }

                for (var i = 0; i < items.Length; i++)
                    SetWantedRing(items[i], i == next);
                var all = count == items.Length;
                line.text = all ? $"All ready for {pet}!" : $"Set out {3 - count} {(3 - count == 1 ? "thing" : "things")} for {pet}";
                bring.interactable = all;
                bring.image.color = all ? Coral : WithAlpha(Coral, 0.45f);
                bringLabel.text = $"Bring {pet} home";
            }
        }

        private sealed class CertificatePanel
        {
            public const float Height = 720;

            private readonly Text title;
            private readonly Text body;
            private readonly Text nameLabel;
            private readonly InputField nameField;
            private readonly SignaturePad pad;
            private readonly Text padCaption;
            private readonly Text stamp;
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
                PlaceFromTop(card, 0, 1, 8, 626, 3, 3);
                SoftShapes.Radius(Surface(card, Butter), Px(20));
                var edge = Box("Certificate Edge", card, Vector2.zero, Vector2.one, new Vector2(Px(6), Px(6)), new Vector2(-Px(6), -Px(6)));
                SoftShapes.Dashed(Surface(edge, ButterInk), Px(16));
                title = Label("Certificate Title", card, "", 34, ButterInk, TextAnchor.UpperCenter,
                    new Vector2(Px(16), 0), Vector2.one, new Vector2(-Px(16), -Px(16)), FontStyle.Bold);
                FitText(title, 22, 34);
                body = Label("Certificate Body", card, "", 22, Ink, TextAnchor.UpperCenter, Vector2.zero, Vector2.one, Vector2.zero);
                FitText(body, 14, 22);
                body.supportRichText = true; // the official name stands out; names are letters, numbers and spaces only
                PlaceFromTop(body.rectTransform, 0, 1, 70, 226, 24, 24);

                // The official name, typed on the certificate itself.
                nameLabel = Label("Certificate Name Label", card, "Official name", 18, ButterInk, TextAnchor.MiddleLeft,
                    Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                PlaceFromTop(nameLabel.rectTransform, 0, 1, 228, 254, 28, 28);
                var field = Box("Certificate Name", card, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(field, 0, 1, 256, 314, 24, 24);
                nameField = field.gameObject.AddComponent<InputField>();
                nameField.targetGraphic = TextField(field);
                nameField.characterLimit = 28;
                nameField.lineType = InputField.LineType.SingleLine;
                nameField.textComponent = Label("Certificate Name Text", field, "", 28, Ink, TextAnchor.MiddleCenter,
                    new Vector2(16, 0), Vector2.one, new Vector2(-16, 0), FontStyle.Bold);

                // The signing area: big enough to sign comfortably with a finger (or the mouse).
                var padBox = Box("Certificate Signature", card, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(padBox, 0, 1, 324, 584, 20, 20);
                var padSurface = Surface(padBox, new Color(1, 1, 1, 0.55f));
                padSurface.raycastTarget = true;
                SoftShapes.Radius(padSurface, Px(12));
                var line = Box("Certificate Signature Line", padBox, new Vector2(0.06f, 0.16f), new Vector2(0.94f, 0.16f),
                    new Vector2(0, -1), new Vector2(0, 1));
                Surface(line, ButterInk);
                pad = padBox.gameObject.AddComponent<SignaturePad>();
                padCaption = Label("Certificate Sign Here", card, "Sign here", 17, ButterInk, TextAnchor.MiddleLeft,
                    Vector2.zero, Vector2.one, Vector2.zero);
                PlaceFromTop(padCaption.rectTransform, 0, 1, 588, 614, 30, 30);

                // The stamp that lands once it is signed.
                stamp = Label("Certificate Stamp", card, "OFFICIAL", 26, new Color(0.78f, 0.27f, 0.3f, 0.9f), TextAnchor.MiddleCenter,
                    new Vector2(0.62f, 0), new Vector2(0.62f, 0), Vector2.zero, FontStyle.Bold);
                var stampRect = stamp.rectTransform;
                stampRect.anchorMin = stampRect.anchorMax = new Vector2(0.76f, 0.12f);
                stampRect.sizeDelta = new Vector2(Px(110), Px(36));
                stampRect.localRotation = Quaternion.Euler(0, 0, 14);

                hint = Label("Certificate Hint", content, "", 19, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero);
                FitText(hint, 14, 19);
                PlaceFromTop(hint.rectTransform, 0, 1, 630, 654, 6, 6);

                clear = ActionButton("Clear signature", content, 0, 0.3f, 0, 0, () => pad.Clear(), Mist, Ink);
                clear.GetComponentInChildren<Text>().text = "Clear";
                PlaceFromTop((RectTransform)clear.transform, 0, 0.3f, 654, 716, 3, 3);
                SoftShapes.Round(clear.image, 1f);
                sign = ActionButton("Sign certificate", content, 0.3f, 1, 0, 0, signIt, Fern, Color.white);
                sign.GetComponentInChildren<Text>().text = "Sign & welcome home";
                FitText(sign.GetComponentInChildren<Text>(), 15, 22);
                PlaceFromTop((RectTransform)sign.transform, 0.3f, 1, 654, 716, 3, 3);
                SoftShapes.Round(sign.image, 1f);
                SoftShapes.Lift(sign.gameObject);
                Close = ActionButton("Close certificate", content, 0, 1, 0, 0, close, Fern, Color.white);
                Close.GetComponentInChildren<Text>().text = "Done";
                PlaceFromTop((RectTransform)Close.transform, 0, 1, 654, 716, 3, 3);
                SoftShapes.Round(Close.image, 1f);
                Root.SetActive(false);
            }

            // Before the pet comes home: type the official name and sign.
            public void ShowSigning(string name, string breed, string species, DateTimeOffset today, int level)
            {
                title.text = "Adoption certificate";
                body.text = $"This certifies that a {breed} {species.ToLowerInvariant()}\nis officially joining the family,\n" +
                    $"named below.\n\nGotcha day: {today.ToString("d MMMM yyyy", CultureInfo.InvariantCulture)}\nCarer level {level}";
                nameField.text = name;
                nameField.interactable = true;
                nameLabel.gameObject.SetActive(true);
                nameField.gameObject.SetActive(true);
                pad.ReadOnly = false;
                pad.Clear();
                padCaption.text = "Sign here with your finger";
                stamp.gameObject.SetActive(false);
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
                body.text = $"This certifies that\n<size=30><b>{name}</b></size>\nthe {breed} {species.ToLowerInvariant()}\nis officially part of the family.\n\n" +
                    $"Gotcha day: {date}\n" + (arrival ? "Day 1 together" : $"{days} days together") + $" · Carer level {level}";
                nameLabel.gameObject.SetActive(false);
                nameField.gameObject.SetActive(false);
                pad.ReadOnly = true;
                pad.Show(signature);
                padCaption.text = signature != null ? "Signed by the carer" : string.Empty;
                stamp.gameObject.SetActive(true);
                hint.text = string.Empty;
                clear.gameObject.SetActive(false);
                sign.gameObject.SetActive(false);
                Close.gameObject.SetActive(true);
            }
        }
    }
}
