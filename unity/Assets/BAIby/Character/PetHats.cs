using BAIby.Simulation.Pets;
using UnityEngine;

namespace BAIby.Character
{
    // The hats (docs/hats.md): each picture is drawn with the top of the head at the same place as the crown's, so one hat fits
    // every pet, in every pose and frame the crown has a place in.
    public static class PetHats
    {
        // How wide each is, as a share of the front drawing's width, and how far its middle is above the head's top, as a share
        // of its own size.
        private static readonly (string Art, float Width, float Above)[] All =
        {
            ("Crown", .25f, .28f),
            ("HatParty", .30f, .25f), ("HatTop", .30f, .24f), ("HatPropeller", .30f, .22f), ("HatStars", .37f, .24f),
            ("HatFlowers", .39f, .22f), ("HatStraw", .44f, .24f), ("HatSunflower", .20f, .14f), ("HatStrawberry", .30f, .22f),
            ("HatBeanie", .34f, .24f), ("HatSanta", .34f, .24f), ("HatAntlers", .40f, .24f), ("HatBeret", .33f, .22f),
            ("HatWizard", .38f, .24f), ("HatHalo", .31f, .34f), ("HatUnicorn", .29f, .24f), ("HatTiara", .30f, .24f),
        };

        // None is the crown a pet has earned.
        public static string ArtOf(PetHat hat) => All[(int)hat].Art;
        public static float WidthOf(PetHat hat) => All[(int)hat].Width;
        public static float RiseOf(PetHat hat) => All[(int)hat].Above;
        public static Sprite Picture(PetHat hat) => Resources.Load<Sprite>("BAIby/UI/Stickers/" + ArtOf(hat));
    }
}
