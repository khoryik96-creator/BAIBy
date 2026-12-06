using System;
using BAIby.Simulation;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // Hair grows (HairCare): the little one's hair is drawn short just after a haircut, then growing out, then long and a
    // little wild after about ten days, when a Haircut tile joins the care tiles. A haircut is a snip and a sparkle, no
    // words: the hair on screen is short again.
    public sealed partial class NurseryPreview
    {
        private Button haircutButton;

        private void BuildHaircutTile()
        {
            haircutButton = CareTile("Haircut", careActions, "Haircut", "Style", Butter, CutBabyHair);
            haircutButton.gameObject.SetActive(false);
            careTiles.Add(haircutButton);
            Tab(haircutButton, RoomTab.Care);
        }

        // Before the look is applied: how grown out the hair is, and whether the Haircut tile shows.
        private void PaintHair(BabyState state)
        {
            var slot = household?.Active?.Slot;
            var growth = state != null && slot.HasValue ? household.HairOf(slot.Value) : (HairGrowth?)null;
            nursery.SetHairGrowth(growth);
            if (haircutButton != null)
                haircutButton.gameObject.SetActive(growth == HairGrowth.ReadyForTrim);
        }

        private void CutBabyHair()
        {
            var slot = household?.Active?.Slot;
            if (!slot.HasValue || session?.State == null)
                return;
            bool cut;
            try
            {
                cut = household.CutHair(slot.Value);
            }
            catch (Exception error)
            {
                ReportFailure(error, "The haircut couldn't be saved. Please try again.");
                return;
            }

            if (!cut)
                return;
            Sfx("snip");
            nursery.Boop();
            FloatHearts(5, "Star");
            Paint(Reaction.None);
        }
    }
}
