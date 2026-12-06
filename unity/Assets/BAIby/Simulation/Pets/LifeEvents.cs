using System;
using System.Collections.Generic;
using System.Linq;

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

    // What a moment means for friendships: a playdate brings a friend closer; a fall-out is made up after. Not saved.
    public enum SocialKind { None, Playdate, Fallout }

    public sealed class LifeEvent
    {
        public LifeEvent(string id, Species[] species, string text, params LifeChoice[] choices)
            : this(id, species, MotorSkill.None, text, choices)
        {
        }

        public LifeEvent(string id, Species[] species, MotorSkill needs, string text, params LifeChoice[] choices)
        {
            Id = id;
            Species = Array.AsReadOnly(species == null ? Array.Empty<Species>() : (Species[])species.Clone());
            Needs = needs;
            Text = text;
            Choices = Array.AsReadOnly(choices == null ? Array.Empty<LifeChoice>() : (LifeChoice[])choices.Clone());
        }

        // A baby's moment that needs a skill first (sitting up for the spoon, walking for a wobble); None for any age.
        public MotorSkill Needs { get; }

        public string Id { get; }
        // The species it can happen to (empty: every pet).
        public IReadOnlyList<Species> Species { get; }
        // The moment, with {0} for the name.
        public string Text { get; }
        public IReadOnlyList<LifeChoice> Choices { get; }

        public bool HappensTo(Species species) => Species.Count == 0 || Species.Contains(species);

        // A playdate or a fall-out with a friend ({1} in the text is the friend's name); None otherwise.
        public SocialKind Social { get; private set; }

        // The same moment as a playdate or fall-out: a new event, so a shared one is never changed.
        public LifeEvent With(SocialKind social)
        {
            var copy = (LifeEvent)MemberwiseClone();
            copy.Social = social;
            return copy;
        }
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
            new LifeEvent("pet.friendvisit", Furry, "{1} comes over to play with {0}!",
                new LifeChoice("A game of chase", Trait.Playful, "{0} and {1} chase round and round until they flop, happy."),
                new LifeChoice("Share the toys", Trait.Friendly, "{0} drops a favourite toy in front of {1}. Friends!"),
                new LifeChoice("A quiet sniff and a nap", Trait.Gentle, "{0} and {1} curl up side by side for a nap.")).With(SocialKind.Playdate),
            new LifeEvent("pet.fallout", Furry, "{0} and {1} both want the same toy. A grumble!",
                new LifeChoice("A toy each", Trait.Gentle, "A toy each! {0} and {1} play side by side, friends again."),
                new LifeChoice("Take turns", Trait.Friendly, "Your turn, my turn. {0} and {1} make up and play on."),
                new LifeChoice("A calm break, then try again", Trait.Brave, "After a calm break, {0} gives {1} a friendly sniff. Made up!")).With(SocialKind.Fallout),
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

        // A baby's little moments: the same choices and traits, in a baby's world.
        public static readonly IReadOnlyList<LifeEvent> BabyEvents = new[]
        {
            new LifeEvent("baby.spoon", Array.Empty<Species>(), MotorSkill.Sitting, "{0} drops the spoon on purpose, then giggles at you.",
                new LifeChoice("Pick it up and laugh along", Trait.Playful, "You both laugh. {0} drops it again, of course."),
                new LifeChoice("Show how to hold it", Trait.Curious, "{0} watches your hand and tries again, very seriously."),
                new LifeChoice("Say a gentle \"all done\"", Trait.Gentle, "{0} hands you the spoon. All done, and a cuddle.")),
            new LifeEvent("baby.dogbark", Array.Empty<Species>(), "A dog barks outside. {0}'s lip wobbles.",
                new LifeChoice("Cuddle and hum a song", Trait.Gentle, "Your humming wins. {0} snuggles in, calm again."),
                new LifeChoice("Look out of the window together", Trait.Brave, "{0} sees the fluffy dog and points. Not scary after all!"),
                new LifeChoice("Wave hello to the dog", Trait.Friendly, "{0} waves a tiny hand. The dog wags back!")),
            new LifeEvent("baby.visitor", Array.Empty<Species>(), MotorSkill.Sitting, "{1}, the neighbour's little one, comes over. {0} stares at them, wide-eyed.",
                new LifeChoice("Share the blocks", Trait.Friendly, "{0} hands {1} a block. Friends!"),
                new LifeChoice("Let them watch first", Trait.Gentle, "{0} watches from your lap, then reaches out a hand."),
                new LifeChoice("Play peekaboo with both", Trait.Playful, "{0} and {1} giggle at peekaboo. The best sound.")).With(SocialKind.Playdate),
            new LifeEvent("baby.book", Array.Empty<Species>(), MotorSkill.Sitting, "{0} brings you the same book for the fifth time today.",
                new LifeChoice("Read it again, with voices", Trait.Playful, "Silly voices! {0} laughs at the same page every time."),
                new LifeChoice("Try a new book", Trait.Curious, "A new book! {0} pats every picture."),
                new LifeChoice("Let them turn the pages", Trait.Brave, "{0} turns the pages all by themselves. So proud!")),
            new LifeEvent("baby.bubbles", Array.Empty<Species>(), "Bubbles everywhere at bath time! {0} reaches for one.",
                new LifeChoice("Pop them together", Trait.Playful, "Pop, pop, pop! {0} squeals with joy."),
                new LifeChoice("Blow one big bubble", Trait.Curious, "{0} stares at the giant wobbly bubble. Wow."),
                new LifeChoice("Let them splash", Trait.Brave, "SPLASH! {0} is soaked and delighted.")),
            new LifeEvent("baby.mirror", Array.Empty<Species>(), "{0} spots another baby in the mirror!",
                new LifeChoice("Say hello to the mirror baby", Trait.Friendly, "{0} waves at the mirror baby. It waves back!"),
                new LifeChoice("Make funny faces together", Trait.Playful, "{0} copies your funny face. Giggles!"),
                new LifeChoice("Point: that's you!", Trait.Curious, "{0} pats the mirror, then their own nose. Clever!")),
            new LifeEvent("toddler.playdate", Array.Empty<Species>(), MotorSkill.Walking, "{1} from the park comes over to play with {0}.",
                new LifeChoice("Build a tower together", Trait.Friendly, "{0} and {1} build a tower, then knock it down. Giggles!"),
                new LifeChoice("Take turns on the slide", Trait.Gentle, "{0} waits for their turn and cheers {1} on."),
                new LifeChoice("Have a dance party", Trait.Playful, "{0} and {1} dance until they flop on the rug.")).With(SocialKind.Playdate),
            new LifeEvent("baby.wobble", Array.Empty<Species>(), MotorSkill.Walking, "{0} wobbles and sits down with a bump. Big eyes.",
                new LifeChoice("Cuddle and kiss it better", Trait.Gentle, "A kiss, a cuddle, and {0} is smiling again."),
                new LifeChoice("Cheer: up you get!", Trait.Brave, "{0} pushes up again, all by themselves. Hooray!"),
                new LifeChoice("Laugh together: oops!", Trait.Playful, "\"Oops!\" you both say. {0} thinks it's hilarious.")),
            new LifeEvent("toddler.fallout", Array.Empty<Species>(), MotorSkill.Walking, "{1} took {0}'s favourite toy, and {0} is upset. A first falling-out.",
                new LifeChoice("Talk about feelings", Trait.Gentle, "{0} says \"I was sad.\" {1} says sorry, and they make up with a hug."),
                new LifeChoice("Take turns with a timer", Trait.Friendly, "Turns with a timer! {0} and {1} share, and it's fun again."),
                new LifeChoice("Help {0} ask for it back", Trait.Brave, "\"My turn now, please,\" says {0}. {1} hands it over, and they play together.")).With(SocialKind.Fallout),
        };

        // The little kid chapter's own moments (KidChapter): the first school day, then choosing a hobby.
        public static readonly LifeEvent School = new LifeEvent(KidChapter.SchoolMoment, Array.Empty<Species>(),
            "It's {0}'s first day of school! New shoes, a little backpack and a big, brave smile.",
            new LifeChoice("A big hug at the gate", Trait.Gentle, "One big hug, and {0} walks in holding the teacher's hand. You're so proud."),
            new LifeChoice("Wave and be brave", Trait.Brave, "{0} waves, takes a deep breath and marches in. So brave!"),
            new LifeChoice("Find a friend to walk in with", Trait.Friendly, "{0} spots a friendly face, and they walk in together, chatting."));

        public static readonly LifeEvent HobbyChoice = new LifeEvent(KidChapter.HobbyMoment, Array.Empty<Species>(),
            "{0} wants to try something new after school. What will it be?",
            new LifeChoice("Music lessons", Trait.Playful, "{0} bangs a happy rhythm on a little drum. Music it is!"),
            new LifeChoice("A drawing class", Trait.Curious, "{0} draws you, the house and a purple sun. Drawing it is!"),
            new LifeChoice("Swimming lessons", Trait.Brave, "{0} splashes in the pool with armbands on. Swimming it is!"));

        // The school kid chapter's own moments (SchoolChapter): learning to ride a bike, and the talent show.
        public static readonly LifeEvent Bike = new LifeEvent(SchoolChapter.BikeMoment, Array.Empty<Species>(),
            "Today {0} learns to ride a bike! Helmet on. Wobble, wobble...",
            new LifeChoice("Hold the seat and run alongside", Trait.Gentle, "You run alongside, then let go... {0} is riding! Wobbly, but riding!"),
            new LifeChoice("Cheer: you can do it!", Trait.Brave, "{0} falls once, gets back on, and pedals all the way to the end of the path!"),
            new LifeChoice("Make it a game: ride to the tree", Trait.Playful, "To the tree and back! {0} is laughing so much they forget to wobble."));

        public static readonly LifeEvent TalentShow = new LifeEvent(SchoolChapter.ShowMoment, Array.Empty<Species>(),
            "The school talent show is today. {0} peeks out from behind the curtain, a bit nervous.",
            new LifeChoice("Wave from the front row", Trait.Gentle, "{0} spots you, smiles, and does the best show ever."),
            new LifeChoice("Do it together with a friend", Trait.Friendly, "{0} and a friend go on stage together. The crowd loves it!"),
            new LifeChoice("Take a deep breath, go for it", Trait.Brave, "{0} takes a deep breath and steps out. Big applause!"));

        // The teen chapter's own moments (TeenChapter). The crush moment only appears when a parent has allowed it.
        public static readonly IReadOnlyList<LifeEvent> TeenMoments = new[]
        {
            new LifeEvent(TeenChapter.PassionMoment, Array.Empty<Species>(),
                "{0} has been trying lots of clubs this term. One of them has really clicked.",
                new LifeChoice("The sports team", Trait.Brave, "{0} makes the team! Early practices, muddy boots and big cheers."),
                new LifeChoice("The art club", Trait.Curious, "{0} spends every lunchtime painting. Their room is full of colour."),
                new LifeChoice("The drama club", Trait.Friendly, "{0} gets a part in the school play, and a whole new group of friends.")),
            new LifeEvent(TeenChapter.JobMoment, Array.Empty<Species>(),
                "{0} wants to earn some pocket money walking the neighbour's dog.",
                new LifeChoice("Help make a plan", Trait.Gentle, "A plan, a lead and a pocket full of treats. {0} is a natural."),
                new LifeChoice("Let them try on their own", Trait.Brave, "{0} handles it all and comes back proud, with their first wages."),
                new LifeChoice("Go along the first time", Trait.Friendly, "You walk together the first time. After that, {0} has it covered.")),
            new LifeEvent(TeenChapter.TalkMoment, Array.Empty<Species>(),
                "{0} wants to stay out later with friends than you'd like. Voices get a bit loud.",
                new LifeChoice("Listen first, then decide together", Trait.Gentle, "You listen first. {0} listens back. You find a time you both agree on."),
                new LifeChoice("Agree a fair time, and keep to it", Trait.Friendly, "A fair time, agreed. {0} texts when they're on the way home."),
                new LifeChoice("Stay firm, kindly, and explain why", Trait.Brave, "{0} sighs, then nods. \"Okay. I get it.\" A hug at the door.")),
            new LifeEvent(TeenChapter.DanceMoment, Array.Empty<Species>(),
                "It's the school dance! {0} is going with a group of friends.",
                new LifeChoice("Help pick an outfit", Trait.Playful, "{0} looks great and dances all night with their friends."),
                new LifeChoice("Remind them to just have fun", Trait.Gentle, "{0} has the best time, and tells you all about it at breakfast."),
                new LifeChoice("Practise saying hi to new people", Trait.Friendly, "{0} makes two new friends at the dance!")),
            new LifeEvent(TeenChapter.CrushMoment, Array.Empty<Species>(),
                "{0} keeps mentioning someone from art class, and goes a bit pink. The school dance is coming up.",
                new LifeChoice("Listen kindly, no teasing", Trait.Gentle, "{0} smiles shyly. It feels good to be listened to."),
                new LifeChoice("Say these feelings are normal", Trait.Brave, "{0} feels braver, says hi at the dance, and they share one dance. A sweet memory."),
                new LifeChoice("Suggest going with the whole group", Trait.Friendly, "{0} goes with friends, laughs all night, and feels happy just being friends.")),
        };

        // Moving on (GrownUpChapter): finishing school and choosing a path.
        public static readonly LifeEvent Graduation = new LifeEvent(GrownUpChapter.PathMoment, Array.Empty<Species>(),
            "{0} is 18 and finishing school! Caps in the air. What comes next?",
            new LifeChoice("Study at university", Trait.Curious, "{0} packs a big bag of books and a little bag of courage. University, here they come!"),
            new LifeChoice("Art or drama school", Trait.Playful, "{0} gets a place at art and drama school. The world is their stage!"),
            new LifeChoice("Learn a trade", Trait.Brave, "{0} starts an apprenticeship, learning with their hands. So proud!"));

        // The pet's journey (PetJourney): an adventure in each species' own way, then the pet show.
        public static readonly IReadOnlyList<LifeEvent> PetJourneyMoments = new[]
        {
            new LifeEvent(PetJourney.AdventureMoment(Pets.Species.Dog), new[] { Pets.Species.Dog }, "A day at the beach! {0} has never seen so much sand.",
                new LifeChoice("Chase the waves", Trait.Playful, "{0} chases every wave and comes back soggy and grinning."),
                new LifeChoice("Dig a giant hole", Trait.Curious, "{0} digs to the middle of the earth (nearly). Best day ever."),
                new LifeChoice("Paddle in, nice and slow", Trait.Brave, "One paw, two paws... {0} is swimming!")),
            new LifeEvent(PetJourney.AdventureMoment(Pets.Species.Cat), new[] { Pets.Species.Cat }, "The garden door is open. {0} goes on a great expedition.",
                new LifeChoice("Follow at a distance", Trait.Gentle, "{0} explores every flowerpot, then comes back to rub your legs."),
                new LifeChoice("Bring the feather wand", Trait.Playful, "{0} pounces through the tall grass like a tiny tiger."),
                new LifeChoice("Let them climb the tree", Trait.Brave, "{0} climbs the low branch and surveys the kingdom.")),
            new LifeEvent(PetJourney.AdventureMoment(Pets.Species.Rabbit), new[] { Pets.Species.Rabbit }, "A sunny afternoon in a safe meadow pen. {0}'s nose is twitching.",
                new LifeChoice("Scatter some clover", Trait.Curious, "{0} hops from clover to clover, nibbling every one."),
                new LifeChoice("Sit quietly nearby", Trait.Gentle, "{0} flops in the sun right beside you."),
                new LifeChoice("Set out a little tunnel", Trait.Playful, "{0} zooms through the tunnel and does the biggest binky!")),
            new LifeEvent(PetJourney.AdventureMoment(Pets.Species.Hamster), new[] { Pets.Species.Hamster }, "You build {0} a cardboard castle with tunnels and towers.",
                new LifeChoice("Hide seeds in the towers", Trait.Curious, "{0} finds every seed and stuffs their cheeks proudly."),
                new LifeChoice("Add a wobbly bridge", Trait.Brave, "{0} crosses the wobbly bridge like a hero."),
                new LifeChoice("Make a cosy bedroom", Trait.Gentle, "{0} moves in at once and naps in the castle.")),
            new LifeEvent(PetJourney.AdventureMoment(Pets.Species.Fish), new[] { Pets.Species.Fish }, "Tank makeover day! New stones, new plants, a little bridge for {0}.",
                new LifeChoice("Add a swim-through arch", Trait.Playful, "{0} swims through the arch again and again."),
                new LifeChoice("Plant a leafy corner", Trait.Gentle, "{0} rests in the new leaves, calm and happy."),
                new LifeChoice("Hide a treasure chest", Trait.Curious, "{0} inspects the treasure chest very seriously.")),
            new LifeEvent(PetJourney.ShowMoment, Array.Empty<Species>(), "It's the local pet show! {0} is all brushed and ready.",
                new LifeChoice("Show off a trick", Trait.Brave, "{0} does their best trick. A blue ribbon!"),
                new LifeChoice("Just have fun meeting everyone", Trait.Friendly, "{0} makes lots of friends and wins the Friendliest Pet ribbon!"),
                new LifeChoice("Stay calm and gentle", Trait.Gentle, "{0} is so calm the judges give them the Best Behaved ribbon!")),
        };

        // Today's event for a pet, or null: about two days in three, never the same as the last one.
        // fallouts: whether a friendship is close enough for a little fall-out (30 or more).
        public static LifeEvent For(Species species, long seed, long day, string lastId, bool fallouts = false) =>
            Pick(All, e => e.HappensTo(species) && (e.Social != SocialKind.Fallout || fallouts), seed, day, lastId);

        // Today's event for a baby, the same way, among the moments its skills allow (can: whether it has a skill).
        public static LifeEvent ForBaby(long seed, long day, string lastId, Func<MotorSkill, bool> can, bool fallouts = false) =>
            Pick(BabyEvents, e => (e.Needs == MotorSkill.None || (can != null && can(e.Needs))) &&
                (e.Social != SocialKind.Fallout || fallouts), seed, day, lastId);

        private static LifeEvent Pick(IReadOnlyList<LifeEvent> from, Func<LifeEvent, bool> fits, long seed, long day, string lastId)
        {
            if (Roll(seed, day, 1) >= 0.67)
                return null;
            var fitting = new List<LifeEvent>();
            foreach (var e in from)
            {
                if (fits(e) && e.Id != lastId)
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
            foreach (var e in BabyEvents)
            {
                if (e.Id == id)
                    return e;
            }
            if (id == School.Id)
                return School;
            if (id == HobbyChoice.Id)
                return HobbyChoice;
            if (id == Bike.Id)
                return Bike;
            foreach (var e in TeenMoments)
            {
                if (e.Id == id)
                    return e;
            }

            if (id == Graduation.Id)
                return Graduation;
            foreach (var e in PetJourneyMoments)
            {
                if (e.Id == id)
                    return e;
            }


            if (id == TalentShow.Id)
                return TalentShow;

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
