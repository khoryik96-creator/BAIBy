using System;
using BAIby.Application;
using BAIby.Simulation;
using BAIby.Simulation.Pets;

namespace BAIby.Presentation
{
    // The grown-ups' shop behind the parental gate (docs/monetization.md): Helpers (the machines, monthly), Pets (premium
    // breeds by species, with each species' pack), Looks (outfit packs and pet wear), Rooms (room themes and more home
    // rooms) and Bundles. It opens from the Star shop's last row, from Settings and from Tricks. A card opens its item's
    // sheet. There is no payment yet: a store build says checkout opens with the app store release, and a test build adds or
    // removes the item for free. Nothing here appears in a care flow.
    public sealed partial class NurseryPreview
    {
        private PremiumPanel premiumPanel;
        private OfferSheet offerSheet;
        // Where closing the shop goes: the page or room that led here, or Settings when null.
        private Action premiumBack;

        private void BuildPremiumPanel() =>
            premiumPanel = new PremiumPanel(new Page("Premium Panel", pageLayer, "Premium Feedback", PremiumPanel.HeaderHeight), ClosePremium,
                ShowOffer, RestorePremium, ShopPortrait);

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
            offerSheet.Show(offer, Owned, household.PetCatalog, playtest);
            offerSheet.Close.Select();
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
            if (playtest == null)
            {
                offerSheet.Feedback.text = ownership != ShopOwnership.NotOwned
                    ? $"{offer.Title} is already yours."
                    : "Checkout opens when BAIby is in the app stores. Nothing is charged here.";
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
            offerSheet.Show(offer, Owned, catalog, playtest);
            offerSheet.Feedback.text = adding ? $"{offer.Title} added for testing. No money involved."
                : (offer.ProductId == ProductIds.HomeRooms2 || offer.ProductId == ProductIds.BigHouse) && household.HasResting
                    ? $"{offer.Title} removed. Little ones beyond the free rooms are resting."
                    : $"{offer.Title} removed.";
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
