using System;

namespace BAIby.Simulation
{
    // The household's paw-stamp card: the first visit of each local day finds a hello gift, and opening it stamps a paw.
    // Immutable; VisitGifts makes every change.
    public sealed class VisitCard
    {
        public VisitCard(long lastDay, int stamps, int cards)
        {
            LastDay = lastDay;
            Stamps = Math.Max(0, Math.Min(stamps, VisitGifts.CardSize - 1));
            Cards = Math.Max(0, cards);
        }

        // The day number of the last gift opened (long.MinValue before the first).
        public long LastDay { get; }
        // Paws on the card now: 0 to 6 (the seventh completes it and starts a fresh card).
        public int Stamps { get; }
        // Cards completed so far.
        public int Cards { get; }

        public bool IsEmpty => LastDay == long.MinValue && Stamps == 0 && Cards == 0;

        public static readonly VisitCard Empty = new VisitCard(long.MinValue, 0, 0);
    }

    // What opening a hello gift brought.
    public readonly struct VisitGift
    {
        public VisitGift(int stars, int stamp, bool cardDone)
        {
            Stars = stars;
            Stamp = stamp;
            CardDone = cardDone;
        }

        public int Stars { get; }
        // The paw just stamped: 1 to 7.
        public int Stamp { get; }
        public bool CardDone { get; }
    }

    // Hello gifts (docs/care-and-growth.md, Return loops): every day you visit, one gift waits, whatever the time. Each
    // stamps a paw: 4, 5, 6, 7, 8 and 9 stars for the first six, and the seventh paw a big 25. A day away loses nothing;
    // the card simply waits for the next visit, so there is no streak to keep and no reason to worry about a missed day.
    public static class VisitGifts
    {
        public const int CardSize = 7;
        public const int BigGift = 25;

        public static int StarsFor(int stamp) => stamp >= CardSize ? BigGift : 3 + Math.Max(1, stamp);

        public static bool Ready(VisitCard card, long day) => card == null || day > card.LastDay;

        // Opens today's gift; nothing (stars 0) when it was already opened today.
        public static (VisitCard Card, VisitGift Gift) Open(VisitCard card, long day)
        {
            card = card ?? VisitCard.Empty;
            if (!Ready(card, day))
                return (card, new VisitGift(0, card.Stamps, false));
            var stamp = card.Stamps + 1;
            var done = stamp >= CardSize;
            var next = new VisitCard(day, done ? 0 : stamp, card.Cards + (done ? 1 : 0));
            return (next, new VisitGift(StarsFor(stamp), stamp, done));
        }
    }
}
