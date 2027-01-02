using System;
using BAIby.Application;
using BAIby.Infrastructure;
using BAIby.Presentation;
using BAIby.Simulation;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BAIby.Bootstrap
{
    public static class NurseryStartup
    {
        // The game is about pets for now: nobody adopts a baby. Set it to false to open them again (the Play Mode tests do).
        public static bool BabiesLocked = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Open()
        {
            if (SceneManager.GetActiveScene().path == "Assets/Scenes/Nursery.unity")
                StartPreview(PlayerPrefsBabySaveStore.DefaultKey);
        }

        public static NurseryPreview StartPreview(string saveKey) => StartPreview(saveKey, null);

        // `now` replaces the device clock (Play Mode tests); null reads the local clock.
        public static NurseryPreview StartPreview(string saveKey, Func<DateTimeOffset> now)
        {
            var view = new GameObject("Nursery Preview").AddComponent<NurseryPreview>();
            try
            {
                var simulation = new BabySimulation(TimeSpan.FromDays(3), BabySimulation.DefaultMaxNeedDecay,
                    TimeSpan.FromDays(7), TimeSpan.FromDays(14));
                // The clock carries the local offset (from the browser on the Web build) and follows zone
                // changes while the app stays alive. Every household key derives from saveKey; slot 1 is
                // saveKey itself, so an existing single-baby save opens as the first companion uncopied.
                var clock = now ?? new LocalClock().Now;
                // The cached entitlement is trusted at launch, offline; a phone's store then confirms it in its own
                // time. Playtest grants count only in builds that compile the playtest toggle; a release build ignores
                // any it finds.
                var honorPlaytestGrants = false;
#if UNITY_WEBGL || UNITY_EDITOR || DEVELOPMENT_BUILD || BAIBY_PLAYTEST
                honorPlaytestGrants = true;
#endif
                var entitlements = new CachedEntitlements(new PlayerPrefsEntitlementCache(saveKey), clock,
                    honorPlaytestGrants);
                IPlaytestUnlocks playtest = null;
#if UNITY_WEBGL || UNITY_EDITOR || DEVELOPMENT_BUILD || BAIBY_PLAYTEST
                var unlocks = new TestEntitlements(entitlements, saveKey);
                unlocks.ApplyUrlFlags(UnityEngine.Application.absoluteURL);
                playtest = unlocks;
#endif
                // Pets share the household, its slots and its rooms; premium breeds read the same entitlements.
                var pets = new PetSimulation();
#if UNITY_WEBGL || UNITY_EDITOR || DEVELOPMENT_BUILD || BAIBY_PLAYTEST
                // Developer mode (the Grown-ups switch or ?dev=1) grants every product before the household
                // reads capacity, so rooms and breeds open from the first frame. Granting again on each launch
                // also covers products added since it was turned on.
                if (unlocks.DeveloperMode || DeveloperUnlocks.RequestedBy(UnityEngine.Application.absoluteURL))
                    unlocks.SetDeveloperMode(true, DeveloperUnlocks.Products(pets.Catalog));
#endif
                var household = new HouseholdSession(simulation, pets, new PlayerPrefsHouseholdStore(saveKey),
                    clock, entitlements);
                household.BabiesLocked = BabiesLocked;
                household.UnlockEarnedBreeds = playtest != null && playtest.DeveloperMode;
                var till = OpenStore(view.gameObject, saveKey, entitlements, pets.Catalog, household);
                view.Open(household, entitlements, till, playtest);
                till?.Refresh();
            }
            catch (Exception error)
            {
                view.ReportStartupFailure(error);
            }

            return view;
        }

        // The app store on a release phone build, a practice one when a test build's address asks for it (?store=pay), or null:
        // nothing is sold, and the shop says so. Test APKs keep the free test unlocks instead of a store.
        private static StoreDesk OpenStore(GameObject owner, string saveKey, CachedEntitlements entitlements, PetCatalog catalog,
            HouseholdSession household)
        {
            IStoreLink link = null;
#if UNITY_WEBGL || UNITY_EDITOR || DEVELOPMENT_BUILD || BAIBY_PLAYTEST
            var practice = PracticeStore.ModeIn(UnityEngine.Application.absoluteURL);
            if (practice != null)
                link = PracticeStore.Create(owner, practice, saveKey);
#elif UNITY_ANDROID || UNITY_IOS
            link = Store.UnityStoreLink.ForThisPhone();
#endif
            return link == null ? null : new StoreDesk(link, entitlements, StoreIds.Items(catalog), household.ReceiveBag);
        }
    }
}
