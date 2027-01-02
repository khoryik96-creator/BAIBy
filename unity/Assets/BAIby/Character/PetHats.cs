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
            ("HatParty", .37f, .25f), ("HatTop", .37f, .24f), ("HatPropeller", .37f, .22f), ("HatStars", .43f, .24f),
            ("HatFlowers", .43f, .22f), ("HatStraw", .48f, .24f), ("HatSunflower", .25f, .14f), ("HatStrawberry", .37f, .22f),
            ("HatBeanie", .42f, .24f), ("HatSanta", .42f, .24f), ("HatAntlers", .46f, .24f), ("HatBeret", .41f, .22f),
            ("HatWizard", .46f, .24f), ("HatHalo", .35f, .34f), ("HatUnicorn", .34f, .24f), ("HatTiara", .36f, .24f),
        };

        // None is the crown a pet has earned.
        public static string ArtOf(PetHat hat) => All[(int)hat].Art;
        public static float WidthOf(PetHat hat) => All[(int)hat].Width;
        public static float RiseOf(PetHat hat) => All[(int)hat].Above;
        public static Sprite Picture(PetHat hat) => Resources.Load<Sprite>("BAIby/UI/Stickers/" + ArtOf(hat));
    }
}
