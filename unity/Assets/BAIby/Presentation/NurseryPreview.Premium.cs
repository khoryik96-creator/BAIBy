using System;
using BAIby.Application;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // The Premium shop, in Grown-ups behind the parental gate: every paid item in one place, starting with a helper for
    // each bar that runs down (hunger, play, clean, rest), then rooms, breeds and looks. Prices are the planned store
    // prices (docs/monetization.md); the store sets the real ones. A test build adds or removes an item for testing; a
    // store build will buy through the store, and nothing here appears in a care flow.
    public sealed partial class NurseryPreview
    {
        private sealed class PremiumItem
        {
            public string Id;
            public string Title;
            public string What;
            public string Price;
        }

        private static readonly PremiumItem[] PremiumItems =
        {
            new PremiumItem { Id = ProductIds.HelperFeeder, Title = "Auto-feeder", What = "Hunger bar", Price = "$2.99/mo" },
            new PremiumItem { Id = ProductIds.HelperPlay, Title = "Auto-play", What = "Happy bar", Price = "$2.99/mo" },
            new PremiumItem { Id = ProductIds.HelperTidy, Title = "Auto-groom & tidy", What = "Clean bar", Price = "$2.99/mo" },
            new PremiumItem { Id = ProductIds.HelperRest, Title = "Auto-rest", What = "Energy bar", Price = "$2.99/mo" },
            new PremiumItem { Id = ProductIds.HelperSet, Title = "Helper set", What = "Feeder, play and groom", Price = "$5.99/mo" },
            new PremiumItem { Id = ProductIds.HomeRooms2, Title = "More rooms", What = "+2 little ones", Price = "$2.99" },
            new PremiumItem { Id = PetIds.AllBreedsPackProductId, Title = "Every breed", What = "All premium breeds", Price = "$14.99" },
            new PremiumItem { Id = CosmeticCatalog.CozyKnits, Title = "Cozy knits", What = "4 outfits and a beanie", Price = "$1.99" },
            new PremiumItem { Id = CosmeticCatalog.GardenParty, Title = "Garden party", What = "4 outfits and a sun hat", Price = "$1.99" },
            new PremiumItem { Id = CosmeticCatalog.CloudNursery, Title = "Cloud nursery", What = "A sky-blue room", Price = "$1.99" },
            new PremiumItem { Id = CosmeticCatalog.Starlight, Title = "Starlight", What = "A twilight room", Price = "$1.99" },
            new PremiumItem { Id = CosmeticCatalog.Founder, Title = "Founder pack", What = "Outfit, room and badge", Price = "$4.99" },
        };

        private PremiumPanel premiumPanel;

        private void BuildPremiumPanel() =>
            premiumPanel = new PremiumPanel(Tray("Premium Panel", false, PremiumPanel.Height), ShowSettings, TapPremium);

        private void ShowPremium()
        {
            if (household == null)
                return;

            view = HouseholdView.Premium;
            ApplyHouseholdView();
            premiumPanel.Show(Owned, playtest != null);
            premiumPanel.Close.Select();
        }

        private void TapPremium(int index)
        {
            var item = PremiumItems[index];
            if (item.Id == ProductIds.HomeRooms2)
            {
                ShowMoreRooms();
                return;
            }

            if (playtest == null)
            {
                premiumPanel.Feedback.text = Owned.Owns(item.Id)
                    ? $"{item.Title} is yours."
                    : $"{item.Title} opens with the app store release. Nothing here is bought on the Web.";
                return;
            }

            var adding = !playtest.Owns(item.Id);
            try
            {
                playtest.Set(item.Id, adding);
            }
            catch (Exception error)
            {
                ReportFailure(error, "That couldn't be changed. Please try again.");
                return;
            }

            premiumPanel.Show(Owned, true);
            premiumPanel.Feedback.text = adding ? $"{item.Title} added for testing." : $"{item.Title} removed.";
        }

        private sealed class PremiumPanel
        {
            public const float Height = 640;

            private readonly Button[] buttons = new Button[PremiumItems.Length];
            private readonly Text[] labels = new Text[PremiumItems.Length];
            private readonly Text detail;

            public GameObject Root { get; }
            public Button Close { get; }
            public Text Feedback { get; }

            public PremiumPanel(RectTransform content, Action close, Action<int> tap)
            {
                Root = content.parent.gameObject;
                var heading = Label("Premium Heading", content, "Premium shop", 38, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one,
                    Vector2.zero, FontStyle.Bold);
                PlaceFromTop(heading.rectTransform, 0, 0.72f, 14, 76);
                Close = ActionButton("Close premium", content, 0.73f, 1, 0, 0, close, Mist, Ink);
                Close.GetComponentInChildren<Text>().text = "Done";
                PlaceFromTop((RectTransform)Close.transform, 0.73f, 1, 16, 76, 3, 3);
                SoftShapes.Round(Close.image, 1f);

                detail = Label("Premium Detail", content, "", 20, Secondary, TextAnchor.UpperLeft, Vector2.zero, Vector2.one, Vector2.zero);
                FitText(detail, 14, 20);
                PlaceFromTop(detail.rectTransform, 0, 1, 80, 126);

                for (var i = 0; i < PremiumItems.Length; i++)
                {
                    var index = i;
                    float left = i % 2 * 0.5f, right = left + 0.5f, top = 132 + i / 2 * 76;
                    var button = ActionButton("Premium " + PremiumItems[i].Id, content, left, right, 0, 0, () => tap(index), Butter, Ink);
                    PlaceFromTop((RectTransform)button.transform, left, right, top, top + 70, 3, 3);
                    var label = button.GetComponentInChildren<Text>();
                    FitText(label, 13, 20);
                    SoftShapes.Radius(button.image, Px(16));
                    SoftShapes.Lift(button.gameObject);
                    buttons[i] = button;
                    labels[i] = label;
                }

                Feedback = Label("Premium Feedback", content, "", 20, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero);
                FitText(Feedback, 14, 20);
                PlaceFromTop(Feedback.rectTransform, 0, 1, 590, 636);
                Root.SetActive(false);
            }

            public void Show(IEntitlements owned, bool testBuild)
            {
                Feedback.text = string.Empty;
                detail.text = "Helpers keep a bar from running out while you're busy; only you can help little ones grow. " +
                    (testBuild ? "Test build: tap to add or remove." : "Prices are set by the app store.");
                for (var i = 0; i < PremiumItems.Length; i++)
                {
                    var item = PremiumItems[i];
                    var has = owned.Owns(item.Id);
                    labels[i].text = $"{item.Title} · {item.What}\n" + (has ? "Owned" : item.Price);
                    buttons[i].image.color = has ? FernSoft : Butter;
                    labels[i].color = has ? FernDeep : Ink;
                }
            }
        }
    }
}
