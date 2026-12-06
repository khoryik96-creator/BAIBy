using System;
using System.Collections.Generic;
using System.Linq;
using BAIby.Application;
using BAIby.Simulation;

// Progression (docs/care-and-growth.md, Progression): stars from care under a daily cap, three daily goals with
// bonuses, milestone bonuses, carer levels at 25 * n * (n - 1) lifetime stars, and a new day's fresh goals.
static class ProgressChecks
{
    private const long Day = 20_000;

    public static void Run()
    {
        Levels();
        Deeds();
        Goals();
        StarsAndCap();
        GoalBonuses();
        NewDay();
        Saved();
        LevelLooks();
        Shop();
        Play();
        Console.WriteLine("Progress checks passed.");
    }

    private static void Levels()
    {
        Ensure(ProgressRules.LevelFor(0) == 1 && ProgressRules.LevelFor(49) == 1, "a new carer is level 1");
        Ensure(ProgressRules.LevelFor(50) == 2 && ProgressRules.LevelFor(150) == 3 && ProgressRules.LevelFor(2250) == 10,
            "levels need 25 * n * (n - 1) lifetime stars");
        Ensure(ProgressRules.LevelFor(long.MaxValue) == ProgressRules.MaxLevel, "levels stop at the cap");
    }

    private static void Deeds()
    {
        Ensure(ProgressRules.DeedsFor(CareTags.Meal, CareReason.MealOnTime).SequenceEqual(new[] { Deed.Meal, Deed.OnTime }),
            "an on-time meal is a meal and on time");
        Ensure(ProgressRules.DeedsFor(CareTags.Meal, CareReason.MealLate).SequenceEqual(new[] { Deed.Meal }), "a late meal is a meal");
        Ensure(ProgressRules.DeedsFor(CareTags.Together | CareTags.Play, CareReason.PlayOnTime).SequenceEqual(new[] { Deed.Play, Deed.OnTime }),
            "wand play on time is play");
        Ensure(ProgressRules.DeedsFor(CareTags.Together | CareTags.Comfort, CareReason.TogetherCounted).SequenceEqual(new[] { Deed.Together }),
            "a cuddle is together time");
        Ensure(ProgressRules.DeedsFor(CareTags.Walk | CareTags.Together, CareReason.WalkOnTime).SequenceEqual(new[] { Deed.Play, Deed.OnTime }),
            "a walk on time is play and on time");
        Ensure(ProgressRules.DeedsFor(CareTags.None, CareReason.NoRoutineTag).Count == 0, "untagged care earns nothing");
        Ensure(ProgressRules.StarsFor(Deed.Perfect) == ProgressRules.PerfectBonus, "a perfect mini-game pays a little extra");
    }

    private static void Goals()
    {
        var seen = new HashSet<string>();
        for (long day = Day; day < Day + 60; day++)
        {
            var goals = ProgressRules.GoalsFor(day);
            Ensure(goals.Count == 3 && goals.Select(g => g.Kind).Distinct().Count() == 3, "three different goals a day");
            Ensure(ProgressRules.GoalsFor(day).Select(g => g.Kind).SequenceEqual(goals.Select(g => g.Kind)), "the day picks them");
            seen.Add(string.Join(",", goals.Select(g => g.Kind)));
        }
        Ensure(seen.Count >= 8, "the goals vary from day to day (" + seen.Count + " sets in 60 days)");
    }

    private static void StarsAndCap()
    {
        var progress = ProgressRules.On(CarerProgress.Empty, Day);
        var (after, news) = ProgressRules.Record(progress, Day, new[] { Deed.Meal, Deed.OnTime });
        Ensure(news.StarsGained >= 5 && after.Stars == news.StarsGained && after.LifetimeStars == after.Stars,
            "an on-time meal earns 2 + 3 stars (and any goal it completes)");
        for (var i = 0; i < 200; i++)
            (after, _) = ProgressRules.Record(after, Day, new[] { Deed.Together });
        Ensure(after.CareStarsToday == ProgressRules.DailyCareCap, "care stars stop at the daily cap");
        var capped = after.Stars;
        (after, news) = ProgressRules.Record(after, Day, new[] { Deed.Together });
        Ensure(after.Stars == capped && news.StarsGained == 0, "past the cap, care earns nothing more today");
        (after, news) = ProgressRules.Milestone(after, Day);
        Ensure(news.StarsGained == ProgressRules.MilestoneBonus, "a milestone pays outside the cap");
    }

    private static void GoalBonuses()
    {
        var progress = ProgressRules.On(CarerProgress.Empty, Day);
        var deeds = new List<Deed>();
        foreach (var goal in progress.Goals)
            for (var i = 0; i < goal.Target; i++)
                deeds.Add(For(goal.Kind));
        ProgressNews news = ProgressNews.None;
        var completed = new List<GoalKind>();
        var allDone = false;
        foreach (var deed in deeds)
        {
            (progress, news) = ProgressRules.Record(progress, Day, new[] { deed });
            completed.AddRange(news.GoalsCompleted);
            allDone |= news.AllGoalsDone;
        }
        Ensure(progress.Goals.All(g => g.Done) && completed.Count == 3, "each goal completes once");
        Ensure(allDone && progress.BonusTaken, "all three pay the day's bonus once");
        var stars = progress.Stars;
        (progress, news) = ProgressRules.Record(progress, Day, new[] { For(progress.Goals[0].Kind) });
        Ensure(!news.AllGoalsDone && news.GoalsCompleted.Count == 0, "no second bonus");
        Ensure(ProgressRules.LevelFor(stars) >= 2, "a full first day reaches level 2 (" + stars + " stars)");
    }

    private static void NewDay()
    {
        var (progress, _) = ProgressRules.Record(ProgressRules.On(CarerProgress.Empty, Day), Day, new[] { Deed.Photo, Deed.Meal });
        var tomorrow = ProgressRules.On(progress, Day + 1);
        Ensure(tomorrow.Stars == progress.Stars && tomorrow.CareStarsToday == 0 && !tomorrow.BonusTaken,
            "a new day keeps the stars, resets the cap and the bonus");
        Ensure(tomorrow.Goals.All(g => g.Count == 0), "a new day brings fresh goals");
        Ensure(ProgressRules.On(tomorrow, Day + 1) == tomorrow, "the same day is unchanged");
        Ensure(ProgressRules.On(tomorrow, Day) == tomorrow, "setting the clock back a day keeps today's record (no second allowance)");
        var (back, _) = ProgressRules.Record(tomorrow, Day, new[] { Deed.Meal });
        Ensure(back.Day == tomorrow.Day && back.CareStarsToday == tomorrow.CareStarsToday + ProgressRules.StarsFor(Deed.Meal),
            "care on an earlier day counts against today's allowance");
    }

    private static void Saved()
    {
        const string empty = "<household version=\"1\" active=\"1\"><companions>" +
            "<companion slot=\"1\" adopted=\"639028224000000000\" /></companions><celebrations /><keepsakes /></household>";
        var manifest = HouseholdManifestCodec.Decode(empty);
        Ensure(manifest.Progress.LifetimeStars == 0 && !HouseholdManifestCodec.Encode(manifest).Contains("progress"),
            "nothing is saved before the first star");
        var (progress, _) = ProgressRules.Record(ProgressRules.On(CarerProgress.Empty, Day), Day, new[] { Deed.Meal, Deed.OnTime, Deed.Photo });
        var payload = HouseholdManifestCodec.Encode(manifest.WithProgress(progress));
        var back = HouseholdManifestCodec.Decode(payload).Progress;
        Ensure(back.Stars == progress.Stars && back.LifetimeStars == progress.LifetimeStars && back.Day == progress.Day &&
               back.CareStarsToday == progress.CareStarsToday && back.BonusTaken == progress.BonusTaken &&
               back.Goals.Select(g => (g.Kind, g.Target, g.Count)).SequenceEqual(progress.Goals.Select(g => (g.Kind, g.Target, g.Count))),
            "stars and goals round-trip: " + payload);
        var unknown = System.Text.RegularExpressions.Regex.Replace(payload, "goals=\"[^\"]*\"", "goals=\"99:1:0 0:2:1\"");
        Ensure(HouseholdManifestCodec.Decode(unknown).Progress.Goals.Count == 1, "a goal a newer build added is dropped");
    }

    // Play pays in full up to the day's allowance, then one star in every four (at least one a round); a new day
    // starts the allowance again; care's cap and goals are untouched; it round-trips.
    private static void Play()
    {
        var start = ProgressRules.On(CarerProgress.Empty, Day);
        var (round, news) = ProgressRules.Play(start, Day, 20);
        Ensure(news.StarsGained == 20 && round.Stars == 20 && round.PlayStarsToday == 20, "a round pays in full");
        Ensure(round.CareStarsToday == 0 && round.Goals.SequenceEqual(start.Goals), "play leaves care's cap and the goals alone");
        Ensure(ProgressRules.PlayLeft(round, Day) == ProgressRules.DailyPlayCap - 20, "the allowance left");
        var p = round;
        for (var i = 0; i < 6; i++)
            p = ProgressRules.Play(p, Day, 20).Progress;
        Ensure(p.PlayStarsToday == 140 && p.Stars == 140, "seven rounds of 20 still pay in full");
        var (edge, edgeNews) = ProgressRules.Play(p, Day, 30);
        Ensure(edgeNews.StarsGained == 10 + 5 && edge.PlayStarsToday == ProgressRules.DailyPlayCap,
            "the round over the line pays the rest in full and a quarter of the excess");
        Ensure(ProgressRules.Play(edge, Day, 20).News.StarsGained == 5, "after the allowance, one star in four");
        Ensure(ProgressRules.Play(edge, Day, 2).News.StarsGained == 1, "a small round still pays a star");
        Ensure(ProgressRules.Play(edge, Day, 0).News.StarsGained == 0, "nothing earned, nothing paid");
        Ensure(ProgressRules.PlayLeft(edge, Day + 1) == ProgressRules.DailyPlayCap, "a new day starts the allowance again");
        const string empty = "<household version=\"1\" active=\"1\"><companions>" +
            "<companion slot=\"1\" adopted=\"639028224000000000\" /></companions><celebrations /><keepsakes /></household>";
        var manifest = HouseholdManifestCodec.Decode(empty);
        var payload = HouseholdManifestCodec.Encode(manifest.WithProgress(round));
        Ensure(payload.Contains("play=\"20\"") && HouseholdManifestCodec.Decode(payload).Progress.PlayStarsToday == 20, "play stars round-trip");
        var older = HouseholdManifestCodec.Encode(manifest.WithProgress(ProgressRules.Record(start, Day, new[] { Deed.Meal }).Progress));
        Ensure(!older.Contains("play=") && HouseholdManifestCodec.Decode(older).Progress.PlayStarsToday == 0, "no play, no attribute");
        Ensure(HouseholdManifestCodec.Decode(payload.Replace("play=\"20\"", "play=\"x\"")).Progress.PlayStarsToday == 0,
            "a bad value reads as none");
    }

    // The carer level earns four outfits; they are earned, never sold, and one already worn stays wearable.
    private static void LevelLooks()
    {
        var plain = BabyAppearance.Default;
        Ensure(!EarnedLooks.CanWear(plain, plain.WithOutfit(Outfit.Peach), 0, 2), "Peach waits for level 3");
        Ensure(EarnedLooks.CanWear(plain, plain.WithOutfit(Outfit.Peach), 0, 3), "level 3 earns Peach");
        Ensure(!EarnedLooks.CanWear(plain, plain.WithOutfit(Outfit.Sunny), 99, 9) &&
               EarnedLooks.CanWear(plain, plain.WithOutfit(Outfit.Sunny), 0, 10), "Sunny waits for level 10, whatever the rhythm");
        var worn = plain.WithOutfit(Outfit.Plum);
        Ensure(EarnedLooks.CanWear(worn, worn.WithHeadwear(Headwear.Bow), 0, 1), "a level look already worn stays wearable");
        Ensure(new[] { Outfit.Peach, Outfit.Seafoam, Outfit.Plum, Outfit.Sunny }.Select(EarnedLooks.LevelFor).SequenceEqual(new[] { 3, 5, 7, 10 }),
            "levels 3, 5, 7 and 10");
    }

    // The Star Shop: stars buy free-game looks once the level opens them; the level never drops; a shop outfit needs
    // buying (or is already worn); purchases are saved with the household.
    private static void Shop()
    {
        var owned = new List<string>();
        var poor = new CarerProgress(10, 10, Day, 0, Array.Empty<DailyGoal>(), false);
        Ensure(StarShop.Buy(poor, owned, "shop.wear-color.peach").Result == ShopResult.NeedsStars, "not enough stars yet");
        var rich = new CarerProgress(500, 1000, Day, 0, Array.Empty<DailyGoal>(), false);
        Ensure(StarShop.Buy(rich, owned, "shop.outfit.denim").Result == ShopResult.Bought, "level 6 with 500 stars buys Denim");
        var low = new CarerProgress(500, 60, Day, 0, Array.Empty<DailyGoal>(), false);
        Ensure(StarShop.Buy(low, owned, "shop.outfit.denim").Result == ShopResult.NeedsLevel, "Denim waits for level 6");
        var (after, result) = StarShop.Buy(rich, owned, "shop.outfit.cocoa");
        Ensure(result == ShopResult.Bought && after.Stars == 440 && after.LifetimeStars == 1000 && after.Level == rich.Level,
            "buying spends stars, never the level");
        owned.Add("shop.outfit.cocoa");
        Ensure(StarShop.Buy(after, owned, "shop.outfit.cocoa").Result == ShopResult.AlreadyOwned, "bought once");
        Ensure(StarShop.Buy(rich, owned, "shop.nothing").Result == ShopResult.Unknown, "unknown items are refused");
        Ensure(StarShop.Items.Select(i => i.Id).Distinct().Count() == StarShop.Items.Count, "item IDs are unique");

        var plain = BabyAppearance.Default;
        Ensure(!EarnedLooks.CanWear(plain, plain.WithOutfit(Outfit.Cocoa), 0, 10, _ => false), "a shop outfit needs buying");
        Ensure(EarnedLooks.CanWear(plain, plain.WithOutfit(Outfit.Cocoa), 0, 10, o => o == Outfit.Cocoa), "bought, it can be worn");

        const string empty = "<household version=\"1\" active=\"1\"><companions>" +
            "<companion slot=\"1\" adopted=\"639028224000000000\" /></companions><celebrations /><keepsakes /></household>";
        var manifest = HouseholdManifestCodec.Decode(empty).WithShopOwned(owned);
        var back = HouseholdManifestCodec.Decode(HouseholdManifestCodec.Encode(manifest));
        Ensure(back.ShopOwned.SequenceEqual(owned), "purchases round-trip");
        Ensure(!HouseholdManifestCodec.Encode(HouseholdManifestCodec.Decode(empty)).Contains("<shop"), "nothing saved before a purchase");
    }

    private static Deed For(GoalKind kind)
    {
        switch (kind)
        {
            case GoalKind.OnTime: return Deed.OnTime;
            case GoalKind.Meals: return Deed.Meal;
            case GoalKind.Play: return Deed.Play;
            case GoalKind.Together: return Deed.Together;
            case GoalKind.Tidy: return Deed.Tidy;
            case GoalKind.Bedtime: return Deed.Bedtime;
            default: return Deed.Photo;
        }
    }

    private static void Ensure(bool condition, string description)
    {
        if (!condition)
            throw new InvalidOperationException("Progress check failed: " + description);
    }
}
