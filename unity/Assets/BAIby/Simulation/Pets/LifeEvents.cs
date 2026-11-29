using System;
using System.Collections.Generic;

namespace BAIby.Simulation.Pets
{
    // Who a little one is becoming, grown by the choices you make in its life events. Saved as numbers: append only.
    public enum Trait { Brave = 0, Gentle = 1, Friendly = 2, Curious = 3, Playful = 4 }

    public sealed class LifeChoice
    {
        public LifeChoice(string label, Trait trait, string outcome)
        {
            Label = label;
            Trait = trait;
            Outcome = outcome;
        }

        public string Label { get; }
        public Trait Trait { get; }
        // What happens, with {0} for the name.
        public string Outcome { get; }
    }

    public sealed class LifeEvent
    {
        public LifeEvent(string id, Species[] species, string text, params LifeChoice[] choices)
        {
            Id = id;
            Species = species;
            Text = text;
            Choices = choices;
        }

        public string Id { get; }
        // The species it can happen to (empty: every pet).
        public Species[] Species { get; }
        // The moment, with {0} for the name.
        public string Text { get; }
        public IReadOnlyList<LifeChoice> Choices { get; }

        public bool HappensTo(Species species) => Species.Length == 0 || Array.IndexOf(Species, species) >= 0;
    }

    // Life events (docs/life-journey.md, step 2): small, everyday moments with two or three choices, about once a day.
    // There is no wrong answer: each choice grows a trait, and the traits (shown on Growth) say who the little one is
    // becoming. Kind to every age: worries are handled with comfort, conflict is talked through, nobody gets hurt.
    public static class LifeEvents
    {
        public const int MaxPoints = 99;

        private static readonly Species[] Walkers = { Pets.Species.Dog };
        private static readonly Species[] Cats = { Pets.Species.Cat };
        private static readonly Species[] Furry = { Pets.Species.Cat, Pets.Species.Dog, Pets.Species.Rabbit, Pets.Species.Hamster };
        private static readonly Species[] Fish = { Pets.Species.Fish };

        public static readonly IReadOnlyList<LifeEvent> All = new[]
        {
            new LifeEvent("pet.thunder", Furry, "A rumble of thunder! {0} dives under the sofa, eyes wide.",
                new LifeChoice("Sit close and talk softly", Trait.Gentle, "You sit close and talk softly. {0} creeps out and leans on you."),
                new LifeChoice("Play a game to distract", Trait.Playful, "A quick game, and {0} forgets all about the thunder."),
                new LifeChoice("Show the window: just rain", Trait.Brave, "You look at the rain together. {0} decides it's only noise.")),
            new LifeEvent("dog.bigdog", Walkers, "On the walk, a big dog barks at {0} from behind a gate.",
                new LifeChoice("Comfort and walk on", Trait.Gentle, "A pat and a kind word, and {0} trots on happily."),
                new LifeChoice("Stand calmly together", Trait.Brave, "You stand calmly. {0} watches, then gives a brave little wag."),
                new LifeChoice("Say hello at a distance", Trait.Friendly, "{0} and the big dog sniff politely through the gate. It was just saying hi!")),
            new LifeEvent("dog.puddle", Walkers, "A giant puddle on the path. {0} looks at it, then at you.",
                new LifeChoice("Splash in it!", Trait.Playful, "SPLASH! {0} is soaked and very, very happy."),
                new LifeChoice("Walk round it", Trait.Gentle, "Round the edge you go. {0} stays dry and proud."),
                new LifeChoice("Let them sniff it first", Trait.Curious, "{0} investigates the puddle very seriously. A worm!")),
            new LifeEvent("cat.box", Cats, "A delivery box arrived. {0} is staring at it.",
                new LifeChoice("Leave the box out", Trait.Curious, "{0} explores every corner and declares it a castle."),
                new LifeChoice("Hide a toy inside", Trait.Playful, "Pounce! {0} finds the toy and plays for ages."),
                new LifeChoice("Put a blanket in it", Trait.Gentle, "{0} curls up in the cosy box for a nap.")),
            new LifeEvent("pet.visitor", Furry, "A friend comes to visit. {0} peeks out from behind your legs.",
                new LifeChoice("Let them come and sniff", Trait.Friendly, "{0} sniffs the visitor's hand, then asks for a stroke!"),
                new LifeChoice("Give them a quiet spot", Trait.Gentle, "{0} watches from a cosy spot and settles."),
                new LifeChoice("Hand your friend a treat for them", Trait.Brave, "A treat from a new hand! {0} is brave and gets a reward.")),
            new LifeEvent("pet.newtoy", Array.Empty<Species>(), "There's a brand new toy in the room. {0} hasn't noticed it yet.",
                new LifeChoice("Show it to them", Trait.Playful, "You wiggle the new toy and {0} goes wild for it."),
                new LifeChoice("Let them find it", Trait.Curious, "{0} finds it on their own, sniffs it and claims it."),
                new LifeChoice("Share it with a friend", Trait.Friendly, "{0} drops the toy at your feet: a game for two!")),
            new LifeEvent("pet.vacuum", Furry, "The vacuum cleaner roars into life. {0} is not sure about this.",
                new LifeChoice("Switch it off and cuddle", Trait.Gentle, "Quiet again. {0} snuggles in, safe."),
                new LifeChoice("Let them watch from afar", Trait.Brave, "{0} watches the noisy machine and stays put. So brave!"),
                new LifeChoice("Give a treat when it's off", Trait.Curious, "{0} sniffs the sleeping vacuum. Not so scary now.")),
            new LifeEvent("rabbit.tunnel", new[] { Pets.Species.Rabbit }, "You set up a cardboard tunnel. {0} sits at the entrance.",
                new LifeChoice("Roll a treat through", Trait.Curious, "{0} follows the treat right through the tunnel!"),
                new LifeChoice("Wait patiently", Trait.Gentle, "In their own time, {0} hops through and binkies out the far end."),
                new LifeChoice("Make it a race", Trait.Playful, "Zoom! {0} races through again and again.")),
            new LifeEvent("hamster.maze", new[] { Pets.Species.Hamster }, "You build a little maze from toilet rolls. {0} is twitching their whiskers.",
                new LifeChoice("Hide a seed at the end", Trait.Curious, "{0} works out the maze and finds the seed!"),
                new LifeChoice("Make it short and easy", Trait.Gentle, "{0} potters through and stuffs their cheeks happily."),
                new LifeChoice("Add a ramp", Trait.Brave, "Up the ramp and over! {0} is a little climber.")),
            new LifeEvent("fish.newplant", Fish, "A new plant goes into the tank. {0} swims a careful circle round it.",
                new LifeChoice("Let them explore", Trait.Curious, "{0} weaves in and out of the leaves. A new favourite spot!"),
                new LifeChoice("Put it in a quiet corner", Trait.Gentle, "{0} rests in the plant's shade, calm and happy."),
                new LifeChoice("Make a little swim-through", Trait.Playful, "{0} zips through the leaves again and again.")),
        };

        // Today's event for a pet, or null: about two days in three, never the same as the last one.
        public static LifeEvent For(Species species, long seed, long day, string lastId)
        {
            if (Roll(seed, day, 1) >= 0.67)
                return null;
            var fitting = new List<LifeEvent>();
            foreach (var e in All)
            {
                if (e.HappensTo(species) && e.Id != lastId)
                    fitting.Add(e);
            }

            return fitting.Count == 0 ? null : fitting[(int)(Roll(seed, day, 2) * fitting.Count) % fitting.Count];
        }

        public static LifeEvent Find(string id)
        {
            foreach (var e in All)
            {
                if (e.Id == id)
                    return e;
            }

            return null;
        }

        // The traits that stand out (the highest, ties in enum order), at most two, none before the first choice.
        public static IReadOnlyList<Trait> Leading(IReadOnlyDictionary<Trait, int> points)
        {
            var list = new List<Trait>();
            if (points == null)
                return list;
            foreach (Trait trait in Enum.GetValues(typeof(Trait)))
            {
                if (points.TryGetValue(trait, out var n) && n > 0)
                    list.Add(trait);
            }

            list.Sort((a, b) => points[b] != points[a] ? points[b].CompareTo(points[a]) : a.CompareTo(b));
            if (list.Count > 2)
                list.RemoveRange(2, list.Count - 2);
            return list;
        }

        private static double Roll(long seed, long day, int salt)
        {
            unchecked
            {
                var x = (ulong)seed * 0x9E3779B97F4A7C15UL ^ (ulong)day * 0xD1B54A32D192ED03UL ^ (ulong)salt * 0x8CB92BA72F3D8DD7UL;
                x ^= x >> 29;
                x *= 0xBF58476D1CE4E5B9UL;
                x ^= x >> 32;
                return (x % 10000) / 10000.0;
            }
        }
    }
}

namespace BAIby.Simulation.Pets
{
    // A companion's traits so far and its last life event (the day it was answered, and which).
    public sealed class TraitRecord
    {
        public TraitRecord(long lastDay, string lastId, IReadOnlyDictionary<Trait, int> points)
        {
            LastDay = lastDay;
            LastId = lastId ?? string.Empty;
            var kept = new Dictionary<Trait, int>();
            if (points != null)
            {
                foreach (var pair in points)
                {
                    if (Enum.IsDefined(typeof(Trait), pair.Key) && pair.Value > 0)
                        kept[pair.Key] = Math.Min(pair.Value, LifeEvents.MaxPoints);
                }
            }

            Points = kept;
        }

        public long LastDay { get; }
        public string LastId { get; }
        public IReadOnlyDictionary<Trait, int> Points { get; }

        public static readonly TraitRecord Empty = new TraitRecord(long.MinValue, string.Empty, null);

        public TraitRecord Answer(long day, string id, Trait trait)
        {
            var points = new Dictionary<Trait, int>();
            foreach (var pair in Points)
                points[pair.Key] = pair.Value;
            points[trait] = (points.TryGetValue(trait, out var n) ? n : 0) + 1;
            return new TraitRecord(day, id, points);
        }
    }
}
