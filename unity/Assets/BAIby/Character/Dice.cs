using System;

namespace BAIby.Character
{
    // A fresh source of chance for things that should differ from one play to the next (a cat's mood, which visitor
    // comes, idle fidgets). `new System.Random()` seeds itself from a millisecond counter, and in a browser build that
    // counter starts at the page load, so every player who taps at the same moment after opening the game would roll
    // the same. This mixes in the wall clock and a GUID, like the Pet Wish seed, plus a count so two made together differ.
    public static class Dice
    {
        private static int made;

        public static System.Random New() =>
            new System.Random(unchecked((int)DateTime.UtcNow.Ticks ^ Guid.NewGuid().GetHashCode() ^ ++made * 486187739));
    }
}
