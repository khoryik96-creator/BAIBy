using System;
using System.Globalization;
using BAIby.Application;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // Paw Power (docs/paw-power.md): one number a pet. It stands on a chip under the house in the pet's room, and on the wall
    // beside the pet on Home; a tap on the chip opens its sheet, with what the pet was born with and the next level for
    // hearts. A dot on the chip says there are hearts enough for one.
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
            pawChip = Chunk("Paw Power", top, OpenPawPower, Paper);
            SoftShapes.Pill(pawChip.image);
            // (looks smaller than it takes taps)
            pawChip.image.raycastPadding += new Vector4(-6, -10, -10, -10);
            ArtAt("Paw Power Art", pawChip.transform, "Paw", new Vector2(0, 0.5f), new Vector2(36, 1), 42);
            pawChipLabel = Label("Paw Power Number", pawChip.transform, "", 36, Ink, TextAnchor.MiddleLeft, new Vector2(PawChipLead, 0),
                Vector2.one, Vector2.zero, FontStyle.Bold);
            pawChipLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            pawChipDot = Dot("Paw Power Dot", pawChip.transform);
            pawChip.gameObject.SetActive(false);
        }

        private const float PawChipLead = 64;

        private bool PawChipShown => pawChip != null && pawChip.gameObject.activeSelf;

        private float PawChipWidth => PawChipLead + TextWidth(pawChipLabel) + 24;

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
            pawPanel = new PawPanel(Tray("Paw Power Panel", false, PawPanel.Height), () => ShowPetPanel(pawBack), RaisePaw);

        private void OpenPawPower()
        {
            if (household?.PawOf(petSlot) == null)
                return;
            pawBack = petPanel == PetPanel.Moment && shownEvent != null ? PetPanel.Moment : PetPanel.Care;
            ShowPetPanel(PetPanel.Power);
            pawPanel.Close.Select();
        }

        // Before its sheet is shown: the pet's numbers, with the gifts counting up again.
        private void ShowPawPanel(PetState state) =>
            pawPanel.Show(state.Name, household.PawOf(petSlot), household.Hearts, PawAdvice(state));

        // What makes the number bigger, for when there are too few hearts.
        private string PawAdvice(PetState state)
        {
            var jar = household.HeartJar.InJar;
            return jar > 0 ? $"{Number(jar)} hearts wait in the jar on Home."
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
            pawPanel.Raise(card, household.Hearts, special ? $"Level {card.Level}! {state.Name} is so proud." : PawAdvice(state));
            Sfx(special ? "levelup" : "star", special ? 0.9f : 0.7f);
            FloatHearts(special ? 10 : 4);
            petStage.Boop();
            if (special)
                ThrowConfetti();
            PaintPawChip();
            LayoutTopStack();
        }

        private static string GiftsWord(BirthGifts gifts) =>
            gifts.IsPerfect ? "Perfect!" : gifts.Total >= 25 ? "Amazing!" : gifts.Total >= 19 ? "Wonderful" : gifts.Total >= 12 ? "Lovely" : "Sweet";

        private sealed class PawPanel
        {
            private const float NumberTop = 88;
            private const float GiftsTop = 226;
            private const float RowHeight = 50;
            private const float GiftsHeight = 72 + 3 * RowHeight + 14;
            private const float NoteTop = GiftsTop + GiftsHeight + 12;
            private const float ButtonTop = NoteTop + 48;
            public const float Height = ButtonTop + 98;
            // How long the number takes to climb, and the gifts to fill.
            private const float Climb = 0.5f, Fill = 1.1f;

            private readonly PriceTag purse;
            private readonly RectTransform numberRoot;
            private readonly Text number;
            private readonly Text level;
            private readonly Image levelFill;
            private readonly Text word;
            private readonly Text note;
            private readonly Button raise;
            private readonly Text raiseLabel;
            private readonly Text gain;
            private readonly PriceTag price;
            private readonly Image[][] pips = new Image[3][];
            private readonly Text[] values = new Text[3];
            private BirthGifts gifts;
            private int from, to;
            private float climbAt = -10, fillAt = -10;

            public GameObject Root { get; }
            public Button Close { get; }

            public PawPanel(RectTransform content, Action close, Action raise)
            {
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

                // What it was born with: ten little steps for each gift.
                var card = Box("Birth gifts", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(card, 0, 1, GiftsTop, GiftsTop + GiftsHeight);
                SoftShapes.Radius(Surface(card, Mist), Px(20));
                PlaceFromTop(Label("Birth gifts Title", card, "Born with", 32, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one,
                    Vector2.zero, FontStyle.Bold).rectTransform, 0, 0.5f, 12, 64, 26);
                word = Label("Birth gifts Word", card, "", 30, Ink, TextAnchor.MiddleRight, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                PlaceFromTop(word.rectTransform, 0.4f, 1, 12, 64, 0, 26);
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
                SetSheetHeight(content, Height + 8);
                Root.SetActive(false);
            }

            public void Show(string name, PawCard card, long hearts, string advice)
            {
                gifts = card.Gifts;
                from = to = card.Power;
                climbAt = -10;
                fillAt = Time.unscaledTime;
                word.text = GiftsWord(gifts) + "  " + gifts.Total + "/" + BirthGifts.Perfect;
                Paint(card, hearts, advice);
                Tick();
            }

            public void Raise(PawCard card, long hearts, string advice)
            {
                from = Shown();
                to = card.Power;
                climbAt = Time.unscaledTime;
                Paint(card, hearts, advice);
            }

            public void Say(string text) => note.text = text;

            private void Paint(PawCard card, long hearts, string advice)
            {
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
