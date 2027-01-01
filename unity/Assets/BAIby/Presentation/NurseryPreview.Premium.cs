using System;
using BAIby.Application;
using BAIby.Simulation;
using BAIby.Simulation.Pets;

namespace BAIby.Presentation
{
    // The grown-ups' shop behind the parental gate (docs/monetization.md): Helpers (the machines, monthly), Pets (premium
    // breeds by species, with each species' pack), Looks (outfit packs and pet wear), Rooms (room themes and more home
    // rooms) and Bundles. It opens from the Star shop's last row, from Settings and from Tricks. A card opens its item's
    // sheet. On phones the app store takes the payment (StoreDesk) and every price is the store's own; a build without a
    // store sells nothing, and a test build adds or removes the item for free. Nothing here appears in a care flow.
    public sealed partial class NurseryPreview
    {
        private PremiumPanel premiumPanel;
        private OfferSheet offerSheet;
        // Where closing the shop goes: the page or room that led here, or Settings when null.
        private Action premiumBack;
        // The product on the store's payment sheet.
        private string payingFor;

        // Where an item's button stands: no store in this build, a test build that gives it for free, the store's price ready,
        // still being asked for or not to be had, the payment sheet open, or a grown-up's approval on its way.
        private enum Till { None, Test, Ready, Asking, Closed, Paying, Waiting }

        private void BuildPremiumPanel() =>
            premiumPanel = new PremiumPanel(new Page("Premium Panel", pageLayer, "Premium Feedback", PremiumPanel.HeaderHeight), ClosePremium,
                ShowOffer, RestorePremium, ShopPortrait, PriceWords, OfferTag, PriceNote);

        private Till TillFor(PremiumOffer offer)
        {
            if (!storeFront.SellsProducts)
                return playtest != null ? Till.Test : Till.None;
            if (payingFor == offer.ProductId)
                return Till.Paying;
            if (storeFront.IsWaiting(offer.ProductId))
                return Till.Waiting;
            return storeFront.PriceOf(offer.ProductId) != null ? Till.Ready : storeFront.IsConnecting ? Till.Asking : Till.Closed;
        }

        // The store's own price ("RM 9.90"), or null while it isn't known; the planned one in a build without a store.
        private string PriceWords(PremiumOffer offer)
        {
            var price = storeFront.SellsProducts ? storeFront.PriceOf(offer.ProductId)?.Text : offer.Price;
            return price != null && offer.Billing == ShopBilling.Monthly ? price + " a month" : price;
        }

        private string OfferTag(PremiumOffer offer) =>
            offer.IsUsedUp && household.RoyalBowls > 0 ? household.RoyalBowls + " left" :
            storeFront.SellsProducts ? PremiumCatalog.SavingTag(offer, household.PetCatalog, storeFront.PriceOf) : offer.Tag;

        // Under the shelves: whose prices these are.
        private string PriceNote() =>
            !storeFront.SellsProducts ? "Prices in US dollars. The app store shows yours."
            : premiumPanel.HasPrices ? "Prices from your app store."
            : storeFront.IsConnecting ? "Asking the app store for prices…" : "The app store isn't answering. Is there a connection?";

        private void BuildOfferSheet() => offerSheet = new OfferSheet(Tray("Offer Panel", false, 700), CloseOffer, TapPremium, ShopPortrait);

        private void ShowPremium() => ShowPremiumFrom(null);

        // From the Star shop and from Tricks: the grown-up's number first; closing the shop goes back there.
        private void OpenShop()
        {
            var back = BackHere();
            RequestGate(() => ShowPremiumFrom(back));
        }

        // The Tricks sheet's Showtime button: the shop opens on the species' pets, where its Showtime pack is.
        private void OpenShopAt(Species species)
        {
            premiumPanel.Aim(ShopShelf.Pets, species);
            OpenShop();
        }

        private void ClosePremium()
        {
            var back = premiumBack;
            premiumBack = null;
            if (back != null)
            {
                back();
                return;
            }

            // Settings is a sheet over Home.
            ShowHome();
            ShowSettings();
        }

        private void ShowPremiumFrom(Action back)
        {
            if (household == null)
                return;

            premiumBack = back;
            view = HouseholdView.Premium;
            ApplyHouseholdView();
            // Prices a launch without a connection missed, and anything approved or stopped since.
            storeFront.Refresh();
            premiumPanel.Show(Owned, household.PetCatalog);
            premiumPanel.Close.Select();
        }

#if UNITY_WEBGL || UNITY_EDITOR || DEVELOPMENT_BUILD
        private static bool previewShopDone;
#endif

        // Web and development builds only: "?shop=1" in the address opens the shop once, the first time Home shows, so
        // automated screenshots can reach it without the gate's random number. Store builds never read the address.
        private void OpenPreviewShop()
        {
#if UNITY_WEBGL || UNITY_EDITOR || DEVELOPMENT_BUILD
            if (previewShopDone || household == null || household.Companions.Count == 0)
                return;
            previewShopDone = true;
            var url = UnityEngine.Application.absoluteURL ?? string.Empty;
            if (url.Contains("?shop=1") || url.Contains("&shop=1"))
                ShowPremium();
#endif
        }

        private void ShowOffer(PremiumOffer offer)
        {
            if (offer == null || household == null)
                return;
            view = HouseholdView.Offer;
            ApplyHouseholdView();
            DrawOffer(offer);
            offerSheet.Close.Select();
        }

        private void DrawOffer(PremiumOffer offer) =>
            offerSheet.Show(offer, Owned, household.PetCatalog, playtest, TillFor(offer), PriceWords(offer), OfferTag(offer),
                storeFront.PlansAddress != null, household.RoyalBowls);

        // Prices came, or a purchase began or stopped waiting.
        private void OnStoreChanged()
        {
            if (household == null || (view != HouseholdView.Premium && view != HouseholdView.Offer))
                return;
            premiumPanel.Refresh(Owned);
            if (view == HouseholdView.Offer)
                DrawOffer(offerSheet.Offer);
        }

        private void CloseOffer()
        {
            view = HouseholdView.Premium;
            ApplyHouseholdView();
            premiumPanel.Refresh(Owned);
        }

        // The item sheet's button.
        private void TapPremium(PremiumOffer offer)
        {
            if (offer == null || household == null)
                return;
            var catalog = household.PetCatalog;
            var ownership = PremiumCatalog.Ownership(Owned, offer, catalog);
            if (storeFront.SellsProducts)
            {
                TapStore(offer, ownership);
                return;
            }

            if (playtest == null)
            {
                offerSheet.Feedback.text = ownership != ShopOwnership.NotOwned
                    ? $"{offer.Title} is already yours."
                    : "Checkout opens when BAIby is in the app stores. Nothing is charged here.";
                return;
            }

            // A bag can't be taken back: each tap brings another.
            if (offer.IsUsedUp)
            {
                var came = household.ReceiveBag(offer.ProductId, "test " + Guid.NewGuid());
                premiumPanel.Refresh(Owned);
                DrawOffer(offer);
                offerSheet.Feedback.text = came ? $"{Pantry.BowlsPerBag} bowls added for testing. No money involved." : "That couldn't be saved. Please try again.";
                return;
            }

            // A test build: add or remove a test grant for free. Something held by a bundle is changed through the bundle,
            // and something really owned stays.
            if (ownership == ShopOwnership.Included)
            {
                offerSheet.Feedback.text = $"Already in your {HeldBy(Owned, offer, catalog)}.";
                return;
            }

            if (ownership == ShopOwnership.Owned && !playtest.Owns(offer.ProductId))
            {
                offerSheet.Feedback.text = $"{offer.Title} is already yours.";
                return;
            }

            var adding = !playtest.Owns(offer.ProductId);
            try
            {
                playtest.Set(offer.ProductId, adding);
            }
            catch (Exception error)
            {
                ReportFailure(error, "That couldn't be changed. Please try again.");
                return;
            }

            premiumPanel.Refresh(Owned);
            DrawOffer(offer);
            offerSheet.Feedback.text = adding ? $"{offer.Title} added for testing. No money involved."
                : (offer.ProductId == ProductIds.HomeRooms2 || offer.ProductId == ProductIds.BigHouse) && household.HasResting
                    ? $"{offer.Title} removed. Little ones beyond the free rooms are resting."
                    : $"{offer.Title} removed.";
        }

        // The button where a store takes the payment: buy, ask the store again, or open its page for a running plan.
        private void TapStore(PremiumOffer offer, ShopOwnership ownership)
        {
            if (ownership != ShopOwnership.NotOwned)
            {
                if (ownership == ShopOwnership.Owned && offer.Billing == ShopBilling.Monthly && storeFront.PlansAddress != null)
                    UnityEngine.Application.OpenURL(storeFront.PlansAddress);
                return;
            }

            switch (TillFor(offer))
            {
                case Till.Closed:
                    storeFront.Refresh();
                    DrawOffer(offer);
                    return;
                case Till.Ready:
                    break;
                default:
                    return;
            }

            payingFor = offer.ProductId;
            DrawOffer(offer);
            storeFront.Buy(offer.ProductId, outcome => Bought(offer, outcome));
        }

        private void Bought(PremiumOffer offer, PurchaseOutcome outcome)
        {
            payingFor = null;
            var words = outcome == PurchaseOutcome.Bought
                    ? offer.IsUsedUp ? $"{Pantry.BowlsPerBag} royal bowls are yours. Thank you!" : offer.Billing == ShopBilling.Monthly ? $"{offer.Title} is on. Thank you!" : $"{offer.Title} is yours. Thank you!"
                : outcome == PurchaseOutcome.Waiting ? "It arrives by itself once a grown-up approves it."
                : outcome == PurchaseOutcome.Cancelled ? "Nothing was bought."
                : outcome == PurchaseOutcome.Unavailable ? "The app store couldn't be reached. Nothing was bought."
                : outcome == PurchaseOutcome.Busy ? "Another purchase is still open."
                : outcome == PurchaseOutcome.Late ? "It's paid for and comes the next time BAIby opens."
                : "The payment didn't go through. You can try again.";
            if (household == null)
                return;
            premiumPanel.Refresh(Owned);
            if (view == HouseholdView.Offer && offerSheet.Offer == offer)
            {
                DrawOffer(offer);
                offerSheet.Feedback.text = words;
            }
            else if (view == HouseholdView.Premium || view == HouseholdView.Offer)
            {
                premiumPanel.Feedback.text = words;
            }
        }

        // What already holds an item, after "your": "Helper set", "Big House".
        private static string HeldBy(IEntitlements owned, PremiumOffer offer, PetCatalog catalog)
        {
            var title = PremiumCatalog.IncludedIn(owned, offer, catalog)?.Title ?? "earlier purchase";
            return title.StartsWith("The ", StringComparison.Ordinal) ? title.Substring(4) : title;
        }

        private void RestorePremium()
        {
            premiumPanel.Feedback.text = "Checking…";
            try
            {
                storeFront.RestorePurchases(outcome =>
                {
                    premiumPanel.Feedback.text = outcome == RestoreOutcome.Restored ? "Your purchases are restored."
                        : outcome == RestoreOutcome.Unavailable ? "The store couldn't be reached. Nothing you own has changed."
                        : "Your purchases are up to date.";
                    premiumPanel.Refresh(Owned);
                });
            }
            catch (Exception error)
            {
                ReportFailure(error, "The store couldn't be reached. Nothing you own has changed.");
            }
        }

        // A breed's portrait for a card: its first coat, awake and young, with optional wear.
        private PetPicture ShopPortrait(PetBreed breed, PetAccessory accessory, Outfit accent)
        {
            var catalog = household?.PetCatalog;
            if (catalog == null || petStage == null || !catalog.TryGet(breed, out var definition))
                return default;
            return PictureOf(petStage.PortraitFor(new PetAppearance(breed, definition.DefaultCoat, null, accessory, accent), catalog,
                PetStage.Young));
        }
    }
}
