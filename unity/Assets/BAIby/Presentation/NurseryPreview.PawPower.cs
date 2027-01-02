using System;
using System.Globalization;
using BAIby.Application;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // Paw Power (docs/paw-power.md): one number a pet. It stands on a chip under the house in the pet's room, and on the wall
    // beside the pet on Home; a tap on the chip opens its sheet, with the pet's gifts and the next level for
    // hearts; treats from the garden gate make its gifts grow. A dot on the chip says there are hearts enough for a level.
    public sealed partial class NurseryPreview
    {
        private const float PawChipHeight = 62;
        private Button pawChip;
        private Text pawChipLabel;
        private Image pawChipDot;
        private PawPanel pawPanel;
        // Where its sheet goes back to: a little moment still waiting for its answer when the hearts came first.
        private PetPanel pawBack;

        private static string Number(long value) => value.ToString("N0", CultureInfo.InvariantCulture);

        private void BuildPawPower(RectTransform top)
        {
            // On the right end of the pet's name plate, which is its ground.
            var ground = Surface(Box("Paw Power", top, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero), Color.clear);
            ground.raycastTarget = true;
            ground.gameObject.AddComponent<PressBounce>();
            pawChip = ground.gameObject.AddComponent<Button>();
            pawChip.targetGraphic = ground;
            pawChip.transition = Selectable.Transition.None;
            pawChip.onClick.AddListener(Clicked);
            pawChip.onClick.AddListener(OpenPawPower);
            ArtAt("Paw Power Art", pawChip.transform, "Paw", new Vector2(0, 0.5f), new Vector2(30, 1), 46);
            pawChipLabel = Label("Paw Power Number", pawChip.transform, "", 36, Ink, TextAnchor.MiddleLeft, new Vector2(PawChipLead, 0),
                Vector2.one, Vector2.zero, FontStyle.Bold);
            pawChipLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            pawChipDot = Dot("Paw Power Dot", pawChip.transform);
            pawChip.gameObject.SetActive(false);
        }

        private const float PawChipLead = 60;

        private bool PawChipShown => pawChip != null && pawChip.gameObject.activeSelf;

        private float PawChipWidth => PawChipLead + TextWidth(pawChipLabel) + 26;

        private void PaintPawChip()
        {
            if (pawChip == null)
                return;
            var card = view == HouseholdView.PetRoom ? household?.PawOf(petSlot) : null;
            pawChip.gameObject.SetActive(card != null && homeChip.gameObject.activeSelf);
            if (card == null)
                return;
            pawChipLabel.text = Number(card.Power);
            pawChipDot.gameObject.SetActive(!card.IsTop && household.Hearts >= card.Cost && !household.IsResting(petSlot));
        }

        private void BuildPawPanel() =>
            pawPanel = new PawPanel(Tray("Paw Power Panel", false, PawPanel.Height), () => ShowPetPanel(pawBack), RaisePaw, GiveTreatHere, OpenCrown);

        private void OpenPawPower()
        {
            if (household?.PawOf(petSlot) == null)
                return;
            pawBack = petPanel == PetPanel.Moment && shownEvent != null ? PetPanel.Moment : PetPanel.Care;
            ShowPetPanel(PetPanel.Power);
            pawPanel.Close.Select();
        }

        // Before its sheet is shown: the pet's numbers, with the gifts counting up again.
        private void ShowPawPanel(PetState state)
        {
            pawPanel.Show(BreedName(state.Breed), household.ParentsOf(petSlot), household.PawOf(petSlot), household.TreatOf(petSlot), household.Hearts, PawAdvice(state));
            pawPanel.ShowCrown(household.CrownOf(petSlot));
        }

        // What makes the number bigger, for when there are too few hearts.
        private string PawAdvice(PetState state)
        {
            var jar = household.HeartJar.InJar;
            return jar > 0 ? $"{Number(jar)} {(jar == 1 ? "heart waits" : "hearts wait")} in the jar on Home."
                : PetProfile.HasTricks(state.Species) ? "Pets earn hearts by the hour. Tricks help too!"
                : "Pets earn hearts by the hour, happy ones more.";
        }

        private void RaisePaw()
        {
            var state = FindCompanion(petSlot)?.PetState;
            var before = household?.PawOf(petSlot);
            if (state == null || before == null)
                return;
            bool raised;
            try
            {
                raised = household.RaisePaw(petSlot);
            }
            catch (Exception)
            {
                pawPanel.Say("That couldn't be saved. Please try again.");
                return;
            }

            if (!raised)
            {
                pawPanel.Say(before.IsTop ? $"{state.Name} is at the top level!" : PawAdvice(state));
                return;
            }

            var card = household.PawOf(petSlot);
            var special = card.Level % 10 == 0;
            pawPanel.Raise(card, household.TreatOf(petSlot), household.Hearts, special ? $"Level {card.Level}! {state.Name} is so proud." : PawAdvice(state));
            Sfx(special ? "levelup" : "star", special ? 0.9f : 0.7f);
            FloatHearts(special ? 10 : 4);
            petStage.Boop();
            if (special)
                ThrowConfetti();
            PaintPawChip();
            LayoutTopStack();
            TellFame();
        }

        // A treat of its breed: one more point of its smallest gift.
        private void GiveTreatHere()
        {
            var state = FindCompanion(petSlot)?.PetState;
            var treat = household?.TreatOf(petSlot);
            if (state == null || treat == null)
                return;
            bool given;
            try
            {
                given = household.GiveTreat(petSlot);
            }
            catch (Exception)
            {
                pawPanel.Say("That couldn't be saved. Please try again.");
                return;
            }

            if (!given)
            {
                pawPanel.Say(PetIds.SpeciesOf(state.Breed) == Species.Cat || PetIds.SpeciesOf(state.Breed) == Species.Dog
                    ? "Friends at the garden gate bring treats." : "The Ribbon Show and Home Fame bring treats.");
                return;
            }

            var card = household.PawOf(petSlot);
            pawPanel.Raise(card, household.TreatOf(petSlot), household.Hearts, card.Gifts.IsPerfect ? $"{state.Name} is perfect!" : $"Yum! {treat.Raises} went up.");
            Sfx(card.Gifts.IsPerfect ? "levelup" : "star", 0.9f);
            FloatHearts(card.Gifts.IsPerfect ? 10 : 5);
            petStage.Boop();
            if (card.Gifts.IsPerfect)
                ThrowConfetti();
            PaintPawChip();
            LayoutTopStack();
            TellFame();
        }

        private static string GiftsWord(BirthGifts gifts) =>
            gifts.IsPerfect ? "Perfect!" : gifts.Total >= 25 ? "Amazing!" : gifts.Total >= 19 ? "Wonderful" : gifts.Total >= 12 ? "Lovely" : "Sweet";

        private sealed class PawPanel
        {
            private const float NumberTop = 88;
            private const float ButtonTop = 228;
            private const float NoteTop = ButtonTop + 92 + 14;
            private const float LinesTop = NoteTop + 50, LineStep = 90, LineHeight = 76;
            private const float RowHeight = 50;
            private const float TreatsTop = 68 + 3 * RowHeight + 8;
            private const float GiftsHeight = TreatsTop + 84;
            private const float GiftsTop = LinesTop + LineStep - 4;
            public const float Height = LinesTop + 2 * LineStep;
            // How long the number takes to climb, and the gifts to fill.
            private const float Climb = 0.5f, Fill = 1.1f;

            private readonly PriceTag purse;
            private readonly RectTransform numberRoot;
            private readonly Text number;
            private readonly Text level;
            private readonly Image levelFill;
            private readonly Text heading;
            private readonly Text word;
            private readonly Text note;
            private readonly Button raise;
            private readonly Text raiseLabel;
            private readonly Text gain;
            private readonly PriceTag price;
            private readonly Text treats;
            private readonly Button treat;
            private readonly Text treatLabel;
            private readonly PriceTag treatCost;
            private readonly Text giftWords;
            private readonly Transform giftArrow;
            private readonly GameObject giftCard;
            private readonly RectTransform content, crownWay;
            private bool giftsOpen;
            private readonly Text crownWords;
            private readonly Image crownArt;
            private string breed;
            private readonly Image[][] pips = new Image[3][];
            private readonly Text[] values = new Text[3];
            private BirthGifts gifts;
            private int from, to;
            private float climbAt = -10, fillAt = -10;

            public GameObject Root { get; }
            public Button Close { get; }

            public PawPanel(RectTransform content, Action close, Action raise, Action give, Action crown)
            {
                this.content = content;
                Root = content.parent.gameObject;
                Close = SheetTitle("Paw Power Heading", content, "Paw Power", "Close Paw Power", close).Close;
                purse = new PriceTag("Paw Power Hearts", content, Vector2.one, new Vector2(-CloseSize - 24, -40));

                numberRoot = Box("Paw Power Big", content, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, Vector2.zero);
                Place(numberRoot, Vector2.up, new Vector2(0, -NumberTop), new Vector2(400, 124));
                numberRoot.pivot = new Vector2(0.25f, 0.5f);
                numberRoot.anchoredPosition = new Vector2(100, -NumberTop - 62);
                ArtAt("Paw Power Paw", numberRoot, "Paw", new Vector2(0, 0.5f), new Vector2(56, 0), 108);
                number = Label("Paw Power Value", numberRoot, "", 104, Ink, TextAnchor.MiddleLeft, new Vector2(126, 0), Vector2.one,
                    Vector2.zero, FontStyle.Bold);
                number.horizontalOverflow = HorizontalWrapMode.Overflow;

                level = Label("Paw Power Level", content, "", 34, Ink, TextAnchor.MiddleRight, Vector2.zero, Vector2.one, Vector2.zero,
                    FontStyle.Bold);
                PlaceFromTop(level.rectTransform, 0.62f, 1, NumberTop + 18, NumberTop + 64);
                var track = Box("Paw Power Levels", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(track, 0.66f, 1, NumberTop + 72, NumberTop + 98);
                levelFill = Bar("Fill", track, Fern);

                // Its gifts, ten little steps for each, and the treats that make them grow: behind a line of their own.
                var fold = Line("Gifts way", content, "Present", LinesTop, OpenGifts, out giftWords, out giftArrow);
                fold.name = "Gifts way";
                var card = Box("Birth gifts", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                giftCard = card.gameObject;
                PlaceFromTop(card, 0, 1, GiftsTop, GiftsTop + GiftsHeight);
                SoftShapes.Radius(Surface(card, Mist), Px(20));
                heading = Label("Birth gifts Title", card, "", 32, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                FitText(heading, 21, 32);
                PlaceFromTop(heading.rectTransform, 0, 0.58f, 12, 64, 26);
                word = Label("Birth gifts Word", card, "", 30, Ink, TextAnchor.MiddleRight, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                PlaceFromTop(word.rectTransform, 0.58f, 1, 12, 64, 0, 26);
                FitText(word, 21, 30);
                for (var s = 0; s < 3; s++)
                {
                    var top = 68 + s * RowHeight;
                    var row = Box("Gift " + (PetStat)s, card, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                    PlaceFromTop(row, 0, 1, top, top + RowHeight, 26, 26);
                    Label("Name", row, ((PetStat)s).ToString(), 28, Secondary, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero,
                        FontStyle.Bold);
                    values[s] = Label("Value", row, "", 32, Ink, TextAnchor.MiddleRight, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                    pips[s] = new Image[BirthGifts.Best];
                    for (var i = 0; i < BirthGifts.Best; i++)
                    {
                        const float lead = 134, end = 58, gap = 6;
                        const float width = (644 - 52 - lead - end - 9 * gap) / 10;
                        var x = lead + i * (width + gap);
                        var pip = Surface(Box("Step " + (i + 1), row, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(x, -13),
                            new Vector2(x + width, 13)), Color.white);
                        SoftShapes.Radius(pip, 9);
                        Edge(pip, 1.5f);
                        pips[s][i] = pip;
                    }
                }

                ArtAt("Treats Art", card, "Treat", Vector2.up, new Vector2(52, -TreatsTop - 34), 52);
                treats = Label("Treats", card, "", 28, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                FitText(treats, 21, 28);
                PlaceFromTop(treats.rectTransform, 0, 1, TreatsTop, TreatsTop + 68, 90, 304);
                treat = ActionButton("Give a treat", card, 0, 1, 0, 0, give, Honey, Ink);
                PlaceFromTop((RectTransform)treat.transform, 1, 1, TreatsTop, TreatsTop + 68, -290, 16);
                treat.image.raycastPadding = new Vector4(-8, -10, -8, -6);
                treatLabel = treat.GetComponentInChildren<Text>();
                treatLabel.alignment = TextAnchor.MiddleLeft;
                treatLabel.rectTransform.offsetMin = new Vector2(20, 0);
                treatLabel.rectTransform.offsetMax = new Vector2(-104, 0);
                treatCost = new PriceTag("Treat Price", treat.transform, new Vector2(1, 0.5f), new Vector2(-10, 0));

                note = Label("Paw Power Note", content, "", 27, Secondary, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero,
                    FontStyle.Bold);
                FitText(note, 20, 27);
                PlaceFromTop(note.rectTransform, 0, 1, NoteTop, NoteTop + 42);
                this.raise = ActionButton("Level up", content, 0, 1, 0, 0, raise, Fern, Ink);
                PlaceFromTop((RectTransform)this.raise.transform, 0, 1, ButtonTop, ButtonTop + 92, 3, 3);
                raiseLabel = this.raise.GetComponentInChildren<Text>();
                raiseLabel.alignment = TextAnchor.MiddleLeft;
                raiseLabel.rectTransform.offsetMin = new Vector2(30, 0);
                FitText(raiseLabel, 26, 38);
                gain = Label("Level up Gain", this.raise.transform, "", 30, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero,
                    FontStyle.Bold);
                gain.horizontalOverflow = HorizontalWrapMode.Overflow;
                price = new PriceTag("Level up Price", this.raise.transform, new Vector2(1, 0.5f), new Vector2(-22, 0));
                // The other long way to go: its crown.
                crownWay = (RectTransform)Line("Crown way", content, "Crown", LinesTop + LineStep, crown, out crownWords, out _).transform;
                crownArt = crownWay.Find("Crown way Art").GetComponent<Image>();
                Lay();
                Root.SetActive(false);
            }

            // A quiet line that leads on: a picture, a few words and an arrow.
            private static Button Line(string objectName, RectTransform content, string art, float top, Action tap, out Text words, out Transform arrow)
            {
                var line = ActionButton(objectName, content, 0, 1, 0, 0, tap, Cream, Ink);
                Edge(line.image, 2);
                PlaceFromTop((RectTransform)line.transform, 0, 1, top, top + LineHeight, 3, 3);
                ArtAt(objectName + " Art", line.transform, art, new Vector2(0, 0.5f), new Vector2(50, 1), 52);
                words = line.GetComponentInChildren<Text>();
                words.alignment = TextAnchor.MiddleLeft;
                words.rectTransform.offsetMin = new Vector2(92, 0);
                words.rectTransform.offsetMax = new Vector2(-64, 0);
                FitText(words, 22, 29);
                arrow = IconAt(objectName + " Arrow", line.transform, "Back", Secondary, new Vector2(1, 0.5f), new Vector2(-34, 0), 30).transform;
                arrow.localRotation = Quaternion.Euler(0, 0, 180);
                return line;
            }

            private void OpenGifts()
            {
                giftsOpen = !giftsOpen;
                fillAt = Time.unscaledTime;
                Lay();
            }

            // The gifts unfold between their line and the crown's.
            private void Lay()
            {
                giftCard.SetActive(giftsOpen);
                giftArrow.localRotation = Quaternion.Euler(0, 0, giftsOpen ? -90 : 180);
                var top = giftsOpen ? GiftsTop + GiftsHeight + 14 : LinesTop + LineStep;
                PlaceFromTop(crownWay, 0, 1, top, top + LineHeight, 3, 3);
                SetSheetHeight(content, top + LineHeight + 12);
            }

            public void ShowCrown(CrownCard card)
            {
                crownArt.color = new Color(1, 1, 1, card.HasCrown ? 1 : 0.5f);
                var left = card.Crown.DaysLeft(PetFood.Everyday);
                crownWords.text = card.HasCrown ? card.Waiting > 0 ? $"{card.Waiting} crown {(card.Waiting == 1 ? "coin waits" : "coins wait")}!" : "Crowned!"
                    : left == 1 ? "Crown in 1 fed day" : $"Crown in {left} fed days";
            }

            // The parents of one that was born here; null for one that was adopted.
            public void Show(string breed, Parents parents, PawCard card, TreatCard next, long hearts, string advice)
            {
                heading.text = parents == null ? "Bigger gifts, more power" : $"From {Brief(parents.Mother)} and {Brief(parents.Father)}";
                this.breed = breed;
                giftsOpen = false;
                Lay();
                from = to = card.Power;
                climbAt = -10;
                fillAt = Time.unscaledTime;
                Paint(card, next, hearts, advice);
                Tick();
            }

            public void Raise(PawCard card, TreatCard next, long hearts, string advice)
            {
                from = Shown();
                to = card.Power;
                climbAt = Time.unscaledTime;
                Paint(card, next, hearts, advice);
            }

            public void Say(string text) => note.text = text;

            private void Paint(PawCard card, TreatCard next, long hearts, string advice)
            {
                gifts = card.Gifts;
                word.text = GiftsWord(gifts);
                giftWords.text = $"Gifts {gifts.Total}/{BirthGifts.Perfect}";
                treats.text = $"{next.Have} {breed} {(next.Have == 1 ? "treat" : "treats")}";
                treat.gameObject.SetActive(next.Cost > 0);
                if (next.Cost > 0)
                {
                    treat.image.color = next.CanGive ? Honey : Paper;
                    Sticker(treat.image, 3, next.CanGive ? 4 : 0);
                    treatLabel.text = "+1 " + next.Raises;
                    treatLabel.color = next.CanGive ? Ink : Secondary;
                    treatCost.Show("Treat", next.Cost.ToString(CultureInfo.InvariantCulture), next.CanGive ? Paper : Cream, !next.CanGive);
                }

                var enough = !card.IsTop && hearts >= card.Cost;
                purse.Show("Heart", Number(hearts), Blush);
                level.text = card.IsTop ? "Top level!" : "Level " + card.Level;
                SetBar(levelFill, card.Level / (float)PawPower.MaxLevel);
                note.text = advice;
                raise.gameObject.SetActive(!card.IsTop);
                if (card.IsTop)
                    return;
                raise.image.color = enough ? Fern : Mist;
                Sticker(raise.image, 3, enough ? 4 : 0);
                raiseLabel.text = "Level up";
                gain.text = "+" + Number(card.Next - card.Power);
                var lead = 30 + TextWidth(raiseLabel) + 22;
                gain.rectTransform.offsetMin = new Vector2(lead, 0);
                price.Show("Heart", Number(card.Cost), enough ? Paper : Cream, !enough);
            }

            private int Shown()
            {
                var t = Mathf.Clamp01((Time.unscaledTime - climbAt) / Climb);
                return Mathf.RoundToInt(Mathf.Lerp(from, to, 1 - (1 - t) * (1 - t)));
            }

            public void Tick()
            {
                if (!Root.activeInHierarchy && fillAt < Time.unscaledTime)
                    return;
                number.text = Number(Shown());
                var t = (Time.unscaledTime - climbAt) / Climb;
                numberRoot.localScale = Vector3.one * (t < 1 ? 1 + 0.14f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t)) : 1);

                // The gifts fill one after the other.
                var filled = Mathf.Clamp01((Time.unscaledTime - fillAt) / Fill) * 3;
                for (var s = 0; s < 3; s++)
                {
                    var gift = gifts.Of((PetStat)s);
                    var steps = Mathf.RoundToInt(gift * Mathf.Clamp01(filled - s));
                    var full = gift == BirthGifts.Best;
                    for (var i = 0; i < pips[s].Length; i++)
                        pips[s][i].color = i < steps ? full ? Honey : Azure : Color.white;
                    values[s].text = filled > s ? steps.ToString(CultureInfo.InvariantCulture) : string.Empty;
                }

                word.enabled = filled >= 3;
            }
        }
    }
}
