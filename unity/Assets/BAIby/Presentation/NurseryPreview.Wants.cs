using System.Collections.Generic;
using BAIby.Application;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // Wants and gifts (docs/companion-mind.md): in most stretches of its waking day the pet wants one of its favourite
    // things. The care sheet says so, the tile glows, and the room nudges you once a stretch; doing it gets a special
    // reaction and sometimes a gift for its shelf (shown on Growth).
    public sealed partial class NurseryPreview
    {
        private static readonly Color WantGlow = new Color(1f, 0.82f, 0.86f);

        private string WantLine(int slot) =>
            household != null && household.TryPetWant(slot, out var verb) ? " · Wants " + WantWord(verb) : string.Empty;

        private void PaintPetWant(HouseholdCompanion companion)
        {
            var wanting = household.TryPetWant(companion.Slot, out var verb);
            for (var i = 0; i < petVerbButtons.Count; i++)
            {
                var wanted = wanting && petVerbButtons[i].name == "Pet care " + verb;
                petVerbButtons[i].image.color = wanted ? WantGlow : TileTints[i % TileTints.Length];
            }

            if (!wanting)
                return;
            var local = household.PetNow(companion.Slot).ToOffset(companion.PetState.Care.Offset);
            if (storiesShown.Add("want:" + companion.AdoptedAt.UtcTicks + ":" + PetWants.StretchOf(local)))
                ShowTopHint($"{companion.Name} would love {WantWord(verb)}!", "Heart", 5);
        }

        // After care: if it was what the pet wanted, a bigger reaction and maybe a gift. Returns the words to add.
        private string MeetWant(string name, PetVerb verb)
        {
            PetGift gift;
            try
            {
                if (!household.MeetPetWant(petSlot, verb, out gift))
                    return null;
            }
            catch (System.Exception error)
            {
                Debug.LogWarning("The met want couldn't be saved: " + error.Message);
                return null;
            }

            FloatHearts(8);
            return gift == PetGift.None
                ? $"That's just what {name} wanted!"
                : $"That's just what {name} wanted! {name} brought you a present: {PetWants.GiftName(gift)}. It's on the gift shelf.";
        }

        // The gift shelf line on Growth: the newest gifts first.
        private string GiftShelfLine(int slot, string name)
        {
            var gifts = household.GiftsFrom(slot);
            if (gifts.Count == 0)
                return $" Gift shelf: empty for now. Give {name} what they want and see what turns up!";
            var shown = new List<string>();
            for (var i = gifts.Count - 1; i >= 0 && shown.Count < 6; i--)
                shown.Add(PetWants.GiftName(gifts[i]));
            return $" Gift shelf ({gifts.Count}): " + string.Join(", ", shown) + (gifts.Count > shown.Count ? " and more." : ".");
        }

        private static string WantWord(PetVerb verb)
        {
            switch (verb)
            {
                case PetVerb.Wand: return "a game with the wand";
                case PetVerb.Pet: return "a cuddle";
                case PetVerb.Brush: return "a brush";
                case PetVerb.Walk: return "a walk";
                case PetVerb.Fetch: return "a game of fetch";
                case PetVerb.Wheel: return "wheel time";
                case PetVerb.GentleHold: return "a gentle hold";
                case PetVerb.FloorTime: return "floor time";
                case PetVerb.Groom: return "a groom";
                case PetVerb.Greens: return "some greens";
                case PetVerb.FollowFinger: return "your finger to follow";
                default: return "some time with you";
            }
        }
    }
}
