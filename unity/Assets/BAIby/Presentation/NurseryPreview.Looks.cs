using System;
using System.Collections.Generic;
using BAIby.Application;
using BAIby.Character;
using BAIby.Simulation;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // Premium cosmetics (docs/monetization.md, M2b and the baby look packs): what is shown and the Grown-ups panel.
    // - Every look, room and pet's wear is drawn through CosmeticCatalog.Displayed: a saved premium ID whose pack is not
    //   owned (a refund) shows the free default, and the saved choice is kept, so owning the pack again restores it.
    // - Pickers (Style, Room, the cat's wear) mark locked items with a crown; tapping one previews it and
    //   says calmly that a grown-up can get it in Grown-ups. No picker or care flow links to a shop or names a price.
    // - Grown-ups → Looks & rooms (behind the parental gate) lists each pack and what is inside; test builds add or
    //   remove a pack as a playtest grant. There is no store in this build.
    public sealed partial class NurseryPreview
    {
        private LooksPanel looksPanel;

        // What the household owns; the free game when nothing is wired.
        private IEntitlements Owned => household?.Entitlements ?? entitlements ?? NoEntitlements.Instance;

        private BabyAppearance ShownLook(BabyAppearance look) => CosmeticCatalog.Displayed(look ?? BabyAppearance.Default, Owned);
        private PetAppearance ShownPet(PetAppearance look) => look == null ? null : CosmeticCatalog.Displayed(look, Owned);
        private NurseryTheme ShownTheme(NurseryTheme theme) => CosmeticCatalog.Displayed(theme, Owned);

        private bool OwnsFounderBadge => Owned.IsCosmeticUnlocked(CosmeticCatalog.FounderBadge);

        private static string OutfitName(Outfit outfit)
        {
            switch (outfit)
            {
                case Outfit.OatmealKnit: return "Oatmeal";
                case Outfit.BerryKnit: return "Berry";
                case Outfit.MossKnit: return "Moss";
                case Outfit.FogKnit: return "Fog";
                case Outfit.GardenMint: return "Garden mint";
                case Outfit.FernGold: return "Fern & gold";
                default: return outfit.ToString();
            }
        }

        private void ShowLooksPanel()
        {
            if (household == null)
                return;

            view = HouseholdView.Looks;
            ApplyHouseholdView();
            looksPanel.Show(Owned, playtest, storeFront.SellsProducts);
            looksPanel.Close.Select();
        }

        // Test builds only: one pack as a playtest grant, like the playtest rooms and helpers.
        private void ToggleTestPack(string productId)
        {
            if (playtest == null)
                return;

            var adding = !playtest.Owns(productId);
            try
            {
                playtest.Set(productId, adding);
            }
            catch (Exception error)
            {
                ReportFailure(error, "The playtest pack couldn't be changed. Please try again.");
                return;
            }

            var pack = CosmeticCatalog.PackForProduct(productId);
            looksPanel.Show(Owned, playtest, storeFront.SellsProducts);
            looksPanel.Feedback.text = adding
                ? $"{pack?.Title} added for testing. Find it under Style."
                : $"{pack?.Title} removed. Anything chosen from it stays saved and shows the free look until it's back.";
        }

        // Shows the companion's look and room again after a grant, refund or restore.
        private void RefreshCosmetics()
        {
            if (view == HouseholdView.Nursery && session?.State != null)
            {
                ApplyBabyAppearance(session.State.Appearance);
                ApplyNurseryTheme(session.State.NurseryTheme);
            }
            else if (view == HouseholdView.PetRoom)
            {
                ApplyPetRoomTheme();
                var pet = FindCompanion(petSlot)?.PetState;
                if (pet != null)
                {
                    petStage.Show(ShownPet(pet.Appearance), household.PetCatalog, pet.Stage, IsSleepy(pet) || IsPoorly(pet), FurOf(petSlot));
                    ShowClothes(pet);
                }
            }
        }

        // Grown-ups → Looks & rooms: the packs on two tabs (baby looks, then rooms and pet wear), what each holds, and
        // whether the household has it. Nothing here is a purchase: the store is not in this build.
        private sealed class LooksPanel
        {
            public const float Height = 768;
            private const float RowsTop = 250;
            private const float RowHeight = 152;
            private static readonly string[][] Tabs =
            {
                new[] { CosmeticCatalog.CozyKnits, CosmeticCatalog.GardenParty, CosmeticCatalog.Founder },
                new[] { CosmeticCatalog.CloudNursery, CosmeticCatalog.Starlight, CosmeticCatalog.CatBandanasBows },
            };

            private readonly Text detail;
            private readonly Segments tabs;
            private readonly PackRow[] rows = new PackRow[3];
            private int shown;
            private IEntitlements owned;
            private IPlaytestUnlocks playtest;

            public GameObject Root { get; }
            public Button Close { get; }
            public Text Feedback { get; }

            public LooksPanel(RectTransform content, Action close, Action<string> toggleTest)
            {
                Root = content.parent.gameObject;
                Close = SheetTitle("Looks Heading", content, "Looks & rooms", "Close looks", close).Close;
                var tabRow = Box("Looks Tabs", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(tabRow, 0, 1, 90, 164);
                tabs = new Segments(tabRow, new[] { ("Looks tab Baby looks", "Baby looks"), ("Looks tab Rooms & pet wear", "Rooms & pets") },
                    ShowTab, 27);
                detail = SheetNote("Looks Detail", content, 168, 240);
                for (var i = 0; i < rows.Length; i++)
                {
                    var top = RowsTop + i * RowHeight;
                    var slot = i;
                    rows[i] = new PackRow(content, i, top, top + RowHeight - 14, () => toggleTest(rows[slot].ProductId));
                }

                Feedback = SheetNote("Looks Feedback", content, RowsTop + 3 * RowHeight - 4, Height);
                SetSheetHeight(content, Height);
                Root.SetActive(false);
            }

            public void Show(IEntitlements owned, IPlaytestUnlocks playtest, bool isSold)
            {
                this.owned = owned;
                this.playtest = playtest;
                Feedback.text = string.Empty;
                detail.text = "They only change how things look, never care or growth. " +
                    (isSold ? "They're in the Shop." : playtest == null ? "They're coming to the app stores later." : "Adding one is free in this test build.");
                ShowTab(shown);
            }

            private void ShowTab(int index)
            {
                shown = index;
                tabs.Show(index);
                for (var i = 0; i < rows.Length; i++)
                    rows[i].Show(CosmeticCatalog.PackForProduct(Tabs[index][i]), owned, playtest);
                Feedback.text = string.Empty;
            }

            // One pack: its name, what is inside, and "Owned" or, in test builds, Add test pack / Remove.
            private sealed class PackRow
            {
                private readonly Image art;
                private readonly Image trim;
                private readonly Text title;
                private readonly Text contents;
                private readonly Button toggle;
                private readonly Text toggleLabel;
                private readonly GameObject ownedChip;

                public string ProductId { get; private set; }

                public PackRow(RectTransform content, int index, float top, float bottom, Action toggleTest)
                {
                    var row = Box("Looks Pack " + index, content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                    PlaceFromTop(row, 0, 1, top, bottom);
                    SoftShapes.Radius(Surface(row, Mist), Px(18));
                    art = ArtAt("Looks Pack Art " + index, row, "OnesieBody", new Vector2(0, 0.5f), new Vector2(60, 0), 88);
                    trim = ArtAt("Looks Pack Trim " + index, art.transform, "OnesieTrim", new Vector2(0.5f, 0.5f), Vector2.zero, 88);
                    title = Label("Looks Pack Title " + index, row, "", 31, Ink, TextAnchor.LowerLeft,
                        Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                    SetRole(title, TextRole.Heading);
                    FitText(title, 22, 31);
                    PlaceFromTop(title.rectTransform, 0, 0.77f, 4, 44, 118, 4);
                    contents = Label("Looks Pack Contents " + index, row, "", 23, Secondary, TextAnchor.UpperLeft,
                        Vector2.zero, Vector2.one, Vector2.zero);
                    contents.horizontalOverflow = HorizontalWrapMode.Wrap;
                    FitText(contents, 20, 24);
                    PlaceFromTop(contents.rectTransform, 0, 0.77f, 44, bottom - top, 118, 4);

                    toggle = ActionButton("Looks pack toggle " + index, row, 0.78f, 1, 0, 0, toggleTest, Fern, Ink);
                    toggleLabel = toggle.GetComponentInChildren<Text>();
                    FitText(toggleLabel, 20, 26);
                    PlaceFromTop((RectTransform)toggle.transform, 0.78f, 1, 29, bottom - top - 35, 0, 14);

                    var chip = Box("Looks Pack Owned " + index, row, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                    PlaceFromTop(chip, 0.78f, 1, 46, 92, 0, 14);
                    SoftShapes.Pill(Surface(chip, FernSoft));
                    Label("Looks Pack Owned Label " + index, chip, "Owned", 25, FernDeep, TextAnchor.MiddleCenter,
                        Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                    ownedChip = chip.gameObject;
                }

                public void Show(CosmeticPack pack, IEntitlements owned, IPlaytestUnlocks playtest)
                {
                    ProductId = pack?.ProductId;
                    title.text = pack?.Title ?? string.Empty;
                    contents.text = pack?.Contents ?? string.Empty;
                    ShowArt();
                    var has = pack != null && owned != null && owned.Owns(pack.ProductId);
                    toggle.gameObject.SetActive(playtest != null && pack != null);
                    ownedChip.SetActive(playtest == null && has);
                    if (playtest == null || pack == null)
                        return;
                    var test = playtest.Owns(pack.ProductId);
                    toggleLabel.text = test ? "Remove" : "Add";
                    toggle.image.color = test ? Paper : Fern;
                }

                private void ShowArt()
                {
                    var room = ProductId == CosmeticCatalog.CloudNursery ? ThemeCard(NurseryTheme.CloudNursery)
                        : ProductId == CosmeticCatalog.Starlight ? ThemeCard(NurseryTheme.Starlight) : null;
                    // A pack of outfits shows one of them, in its own colours.
                    var look = ProductId == CosmeticCatalog.CozyKnits ? Outfit.BerryKnit
                        : ProductId == CosmeticCatalog.GardenParty ? Outfit.Marigold : (Outfit?)null;
                    trim.gameObject.SetActive(look.HasValue);
                    art.color = look.HasValue ? ToColor(AppearancePalette.OutfitMain(look.Value, SageMain)) : Color.white;
                    if (look.HasValue)
                        trim.color = ToColor(AppearancePalette.OutfitAccent(look.Value, SageAccent));
                    if (room != null)
                        art.sprite = room;
                    else
                        SetArt(art, look.HasValue ? "OnesieBody" : ProductId == CosmeticCatalog.Founder ? "Crown" : "Cat");
                }
            }
        }
    }
}
