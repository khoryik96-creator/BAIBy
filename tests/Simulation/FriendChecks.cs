using System;
using System.Collections.Generic;
using System.Linq;
using BAIby.Application;
using BAIby.Simulation;
using BAIby.Simulation.Pets;

// Friends: playdates bring a friend closer, making up after a fall-out a little more; a week apart fades a friendship
// gently; fall-outs wait for a real friendship; 80 is best friends; names are fixed per companion; records round-trip.
static class FriendChecks
{
    public static void Run()
    {
        const long day = 2000;
        var (met, best) = Friends.Played(null, 0, day, false);
        Ensure(met.Level == Friends.Floor + Friends.PlaydateGain && !best, "a first playdate makes a new friend");
        Ensure(Friends.Closeness(met.Level) == "new friend", "named a new friend");
        var record = met;
        var becameBest = 0;
        for (var i = 1; i < 10; i++)
        {
            var played = Friends.Played(record, 0, day + i, false);
            if (played.BecameBest)
                becameBest++;
            record = played.Record;
        }

        Ensure(record.Level == Friends.MaxLevel && becameBest == 1, "playdates lead to best friends, celebrated once");
        var made = Friends.Played(record, 0, day + 10, true).Record;
        Ensure(made.MadeUp == 1, "making up is counted");

        Ensure(Friends.LevelOn(record, day + 9 + Friends.FadeAfterDays) == record.Level, "a week apart is fine");
        Ensure(Friends.LevelOn(record, day + 9 + Friends.FadeAfterDays + 5) == record.Level - 10, "then it fades gently");
        Ensure(Friends.LevelOn(record, day + 9 + 400) == Friends.Floor, "but never below a new friend");

        var none = new Dictionary<int, FriendRecord>();
        Ensure(!Friends.AnyFalloutReady(none, day), "no fall-outs without friends");
        Ensure(!Friends.AnyFalloutReady(new Dictionary<int, FriendRecord> { [0] = met }, day), "or with a new friend");
        Ensure(Friends.AnyFalloutReady(new Dictionary<int, FriendRecord> { [0] = record }, day + 9), "a real friendship can have one");
        Ensure(LifeEvents.For(Species.Dog, 5, day, null, false)?.Social != SocialKind.Fallout, "no fall-out moment unless allowed");
        var falls = 0;
        for (long d = day; d < day + 300; d++)
            if (LifeEvents.For(Species.Dog, 5, d, null, true)?.Social == SocialKind.Fallout)
                falls++;
        Ensure(falls > 0, "fall-outs happen once allowed");

        Ensure(Friends.NameOf(9, 0, null) == Friends.NameOf(9, 0, null) && Friends.NameOf(9, 0, null) != Friends.NameOf(9, 1, null),
            "a baby's two friends have fixed, different names");
        Ensure(Friends.NameOf(9, 0, Species.Dog).Contains(",") && Friends.ShortName(Friends.NameOf(9, 0, Species.Dog)).IndexOf(',') < 0,
            "a pet's friend is introduced, then named");
        foreach (var species in new Species?[] { null, Species.Dog, Species.Cat, Species.Rabbit, Species.Hamster, Species.Fish })
        {
            for (long seed = 0; seed < 60; seed++)
            {
                var a = Friends.ShortName(Friends.NameOf(seed, 0, species));
                var b = Friends.ShortName(Friends.NameOf(seed, 1, species));
                foreach (var own in new[] { a, b, a.ToLowerInvariant() + " " })
                {
                    var first = Friends.NameOf(seed, 0, species, own);
                    var second = Friends.NameOf(seed, 1, species, own);
                    Ensure(!string.Equals(Friends.ShortName(first), own.Trim(), StringComparison.OrdinalIgnoreCase) &&
                           !string.Equals(Friends.ShortName(second), own.Trim(), StringComparison.OrdinalIgnoreCase) &&
                           first != second,
                        $"no friend shares the companion's name ({species}, {own}): {first} / {second}");
                }

                // The first friend sharing the companion's name moves; the second keeps theirs (unless the two were
                // given one name to begin with, when the second had already moved).
                var raw = typeof(Friends).GetMethod("RawName", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
                if ((string)raw.Invoke(null, new object[] { seed, 0, species }) != (string)raw.Invoke(null, new object[] { seed, 1, species }))
                    Ensure(Friends.NameOf(seed, 1, species, a) == Friends.NameOf(seed, 1, species),
                        $"the other friend keeps their name ({species}, seed {seed}, {a})");
                Ensure(Friends.NameOf(seed, 0, species) != Friends.NameOf(seed, 1, species),
                    $"a companion's two friends have different names ({species}, seed {seed})");
                Ensure(Friends.NameOf(seed, 0, species, "Zzyzx") == Friends.NameOf(seed, 0, species) &&
                       Friends.NameOf(seed, 1, species, "Zzyzx") == Friends.NameOf(seed, 1, species),
                    "friends keep their names when nobody shares them");
            }
        }

        Ensure(Friends.FriendFor(none, day, false) == 0, "the first playdate is with the first friend");

        const string empty = "<household version=\"1\" active=\"1\"><companions>" +
            "<companion slot=\"1\" adopted=\"639028224000000000\" /></companions><celebrations /><keepsakes /></household>";
        var manifest = HouseholdManifestCodec.Decode(empty);
        Ensure(!HouseholdManifestCodec.Encode(manifest).Contains("friends"), "nothing is saved before the first friend");
        var back = HouseholdManifestCodec.Decode(HouseholdManifestCodec.Encode(manifest.WithFriends(new[] { new SlotFriend(1, made) }))).Friends;
        Ensure(back.Count == 1 && back[0].Slot == 1 && back[0].Friend.Level == made.Level && back[0].Friend.LastDay == made.LastDay &&
               back[0].Friend.MadeUp == 1, "a friend round-trips");
        Console.WriteLine("Friend checks passed.");
    }

    private static void Ensure(bool condition, string description)
    {
        if (!condition)
            throw new InvalidOperationException("Friend check failed: " + description);
    }
}
