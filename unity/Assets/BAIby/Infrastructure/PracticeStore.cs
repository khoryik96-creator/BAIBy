#if UNITY_WEBGL || UNITY_EDITOR || DEVELOPMENT_BUILD || BAIBY_PLAYTEST
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BAIby.Application;
using UnityEngine;

namespace BAIby.Infrastructure
{
    // A pretend app store for test builds, so the whole purchase can be played in a browser: "?store=pay" in the address
    // takes every payment, "cancel", "wait" (a grown-up approves it after ten seconds), "fail" and "offline" act out the
    // rest. No money is involved. What was "bought" is remembered on this device, as an account would. Release device
    // builds do not compile this class.
    public sealed class PracticeStore : MonoBehaviour, IStoreLink
    {
        private const string Flag = "store=";
        private static readonly string[] Modes = { "pay", "cancel", "wait", "fail", "offline" };

        private string mode;
        private string accountKey;
        private IStoreEvents listener;
        private IReadOnlyList<StoreItem> items;

        public string PlansAddress => "https://play.google.com/store/account/subscriptions";

        // The way of paying the address asks for, or null without one.
        public static string ModeIn(string url)
        {
            var query = string.IsNullOrEmpty(url) ? -1 : url.IndexOf('?');
            if (query < 0)
                return null;
            foreach (var parameter in url.Substring(query + 1).Split('#')[0].Split('&'))
                if (parameter.StartsWith(Flag, StringComparison.Ordinal) && Modes.Contains(parameter.Substring(Flag.Length)))
                    return parameter.Substring(Flag.Length);
            return null;
        }

        public static PracticeStore Create(GameObject owner, string mode, string saveKey)
        {
            var store = owner.AddComponent<PracticeStore>();
            store.mode = mode;
            store.accountKey = saveKey + ".practice-store";
            return store;
        }

        public void Open(IReadOnlyList<StoreItem> items, IStoreEvents listener)
        {
            this.listener = listener;
            this.items = items;
            StartCoroutine(After(1, () =>
            {
                if (mode == "offline")
                {
                    listener.OnPrices(null);
                    return;
                }

                // Another currency than the planned prices, so it shows at once which of them a screen uses.
                var prices = new Dictionary<string, StorePrice>();
                foreach (var item in items)
                {
                    var amount = decimal.Round(item.Cents * 0.045m, 1) - 0.05m;
                    prices[item.StoreId] = new StorePrice("RM " + amount.ToString("0.00", CultureInfo.InvariantCulture), amount);
                }

                listener.OnPrices(prices);
            }));
        }

        // As on a phone, paid bags that were never handed over come round first.
        public void Fetch() => StartCoroutine(After(0.5f, () =>
        {
            foreach (var bag in Open())
                listener.OnPaid(bag.Split('#')[0], bag);
            listener.OnPurchases(Account(), Array.Empty<string>());
        }));

        public void Restore() => Fetch();

        public void Buy(string storeId) => StartCoroutine(After(2, () =>
        {
            switch (mode)
            {
                case "cancel":
                    listener.OnRefused(storeId, StoreRefusal.Cancelled);
                    break;
                case "fail":
                    listener.OnRefused(storeId, StoreRefusal.Other);
                    break;
                case "wait":
                    listener.OnWaiting(storeId);
                    StartCoroutine(After(10, () => Pay(storeId)));
                    break;
                default:
                    Pay(storeId);
                    break;
            }
        }));

        public void Finish(string storeId, string payment) => Save("bags", Open().Where(bag => bag != payment));

        private void Pay(string storeId)
        {
            if (items.Any(item => item.StoreId == storeId && item.IsUsedUp))
            {
                var bag = storeId + "#" + Guid.NewGuid().ToString("N");
                Save("bags", Open().Append(bag));
                listener.OnPaid(storeId, bag);
                return;
            }

            Save(null, Account().Append(storeId).Distinct());
            listener.OnPaid(storeId, storeId);
        }

        private string[] Account() => Saved(null);

        // Bags that were paid for and not handed over yet.
        private string[] Open() => Saved("bags");

        private string[] Saved(string part) =>
            PlayerPrefs.GetString(KeyOf(part), string.Empty).Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);

        private void Save(string part, IEnumerable<string> entries)
        {
            PlayerPrefs.SetString(KeyOf(part), string.Join(",", entries));
            PlayerPrefs.Save();
        }

        private string KeyOf(string part) => part == null ? accountKey : accountKey + "." + part;

        private static IEnumerator After(float seconds, Action act)
        {
            yield return new WaitForSecondsRealtime(seconds);
            act();
        }
    }
}
#endif
