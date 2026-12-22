using System;
using BAIby.Application;
using BAIby.Character;
using BAIby.Simulation;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    public sealed partial class NurseryPreview
    {
        // Approximate colors of the original artwork, shown for the identity options (Warm, Chestnut, Sage)
        // whose recolor target is the measured reference itself.
        private static readonly AppearanceColor WarmSkin = new AppearanceColor(231, 160, 107);
        private static readonly AppearanceColor ChestnutHair = new AppearanceColor(128, 80, 57);
        private static readonly AppearanceColor SageMain = new AppearanceColor(246, 222, 198);
        private static readonly AppearanceColor SageAccent = new AppearanceColor(174, 168, 120);

        private Button styleButton;
        private StylePanel style;

        private void ChooseAppearance(Func<BabyAppearance, BabyAppearance> change)
        {
            var saved = session.State.Appearance;
            var next = change(saved);
            if (!session.CanWear(next, DeveloperModeOn))
            {
                // Earned looks wait for their care rhythm or carer level; they are never sold.
                var item = StarShop.ForOutfit(next.Outfit);
                if (item != null && next.Outfit != saved.Outfit && !(household?.OwnsShopItem(item.Id) ?? false))
                {
                    style.Feedback.text = $"The {item.Name} is in the Star Shop for {item.Price} stars (Home → your level → Star Shop).";
                    return;
                }

                var level = EarnedLooks.LevelFor(next.Outfit);
                if (level > (household?.Progress.Level ?? 1))
                {
                    style.Feedback.text = $"Earned at carer level {level}. Every bit of care brings you closer!";
                    return;
                }

                var days = Math.Max(EarnedLooks.RhythmFor(next.Headwear), EarnedLooks.RhythmFor(next.Outfit));
                style.Feedback.text = $"Earned with a {days}-day care rhythm. Keep caring each day!";
                return;
            }

            if (!CosmeticCatalog.CanWear(saved, next, Owned))
            {
                // A special look is previewed on the baby and not saved; the saved look comes back when Style closes.
                // Only the part just tapped is previewed over what is shown now.
                var shown = ShownLook(saved);
                var preview = change(shown);
                nursery.SetAppearance(preview, true);
                style.UpdateSelection(saved);
                style.Feedback.text = CosmeticCatalog.LockedLine(CosmeticCatalog.LockedPack(preview, Owned));
                return;
            }

            try
            {
                session.SetAppearance(next, DeveloperModeOn, Owned);
            }
            catch (Exception error)
            {
                ReportFailure(error, "The new look couldn't be saved. Please try again.");
                return;
            }

            // A choice made in the panel retries a look whose art failed before.
            ApplyBabyAppearance(session.State.Appearance, true);
        }

        private void ApplyBabyAppearance(BabyAppearance appearance, bool retryFailed = false)
        {
            // A saved special look whose pack isn't owned (a refund) shows the free default; the choice is kept.
            bool shown = nursery.SetAppearance(ShownLook(appearance), retryFailed);
            style.SetEarned(session?.Bonding?.LongestRhythm ?? 0, household?.Progress.Level ?? 1, DeveloperModeOn,
                id => household != null && household.OwnsShopItem(id));
            style.SetSpecial(Owned);
            style.UpdateSelection(appearance);
            if (!shown)
                style.Feedback.text = "This look couldn't be shown right now.";
        }

        private static Color ToColor(AppearanceColor color) =>
            new Color((float)(color.R / 255.0), (float)(color.G / 255.0), (float)(color.B / 255.0), 1f);


        // The Style sheet: a tab for each part of the look, the name of what is on, and the choices as things to press:
        // colours as colours, cuts and hats as pictures of themselves. The chosen one is yellow with a tick. Looks a care
        // rhythm, a carer level or stars unlock carry a small tag that says so, and special looks from a pack a crown.
        private sealed class StylePanel
        {
            // The sheet is no taller than the care sheet, so the baby stays clear above it.
            private const float Height = 478;
            private const float GridTop = 216;
            private const float GridBottom = 434;

            private readonly StyleCategory[] categories;
            private readonly Segments tabs;
            private readonly Text wearing;
            private BabyAppearance current = BabyAppearance.Default;
            private int shown;

            public GameObject Root { get; }
            public Text Feedback { get; }

            public StylePanel(RectTransform content, Action close, Action<Func<BabyAppearance, BabyAppearance>> choose)
            {
                Root = content.parent.gameObject;
                SheetTitle("Style Heading", content, "Baby style", "Close style", close);
                var names = new[] { "Skin", "Hair", "Cut", "Outfit", "More", "Hat" };
                var tabRow = Box("Style Tabs", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(tabRow, 0, 1, 90, 160);
                tabs = new Segments(tabRow, Array.ConvertAll(names, name => ("Style tab " + name, name)), ShowCategory, 26);
                wearing = Label("Style Wearing", content, "", 30, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero,
                    FontStyle.Bold);
                PlaceFromTop(wearing.rectTransform, 0, 1, 164, 208, 4, 4);
                var grid = Box("Style Swatches", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(grid, 0, 1, GridTop, GridBottom);
                categories = new[]
                {
                    Category("Skin", 3, grid, choose, new[]
                    {
                        Skin(SkinTone.Fair), Skin(SkinTone.Light), Skin(SkinTone.Warm),
                        Skin(SkinTone.Tan), Skin(SkinTone.Brown), Skin(SkinTone.Deep)
                    }),
                    Category("Hair", 3, grid, choose, new[]
                    {
                        Hair(HairColor.Platinum), Hair(HairColor.Honey), Hair(HairColor.Auburn),
                        Hair(HairColor.Chestnut), Hair(HairColor.Espresso), Hair(HairColor.Black)
                    }),
                    Category("Cut", 4, grid, choose, new[]
                    {
                        Cut(HairStyle.Curls), Cut(HairStyle.Coils), Cut(HairStyle.Smooth), Cut(HairStyle.Tuft)
                    }),
                    Category("Outfit", 6, grid, choose, new[]
                    {
                        Wear(Outfit.Sage), Wear(Outfit.Oat), Wear(Outfit.Sky), Wear(Outfit.Blush),
                        Wear(Outfit.Butter), Wear(Outfit.Lilac), Wear(Outfit.Terracotta), Wear(Outfit.Midnight),
                        Wear(Outfit.Peach), Wear(Outfit.Seafoam), Wear(Outfit.Plum), Wear(Outfit.Sunny)
                    }),
                    // The look packs' outfits: Cozy knits, Garden party, then the Founder pack's Fern & gold.
                    Category("More", 6, grid, choose, new[]
                    {
                        Wear(Outfit.OatmealKnit), Wear(Outfit.BerryKnit), Wear(Outfit.MossKnit), Wear(Outfit.FogKnit),
                        Wear(Outfit.FernGold), Wear(Outfit.Rosebud), Wear(Outfit.Marigold), Wear(Outfit.GardenMint),
                        Wear(Outfit.Bluebell), Wear(Outfit.Cocoa), Wear(Outfit.Cherry), Wear(Outfit.Denim)
                    }),
                    Category("Hat", 4, grid, choose, new[]
                    {
                        Hat(Headwear.None, "None"), Hat(Headwear.Bow, "Bow"), Hat(Headwear.BearBeanie, "Bear beanie"),
                        Hat(Headwear.BucketHat, "Bucket hat"), Hat(Headwear.DaisyClip, "Daisy clip"),
                        Hat(Headwear.PomBeanie, "Pom-pom beanie"), Hat(Headwear.SunHat, "Sun hat")
                    })
                };

                Feedback = SheetNote("Style Feedback", content, GridBottom + 4, Height);
                SetSheetHeight(content, Height);
                ShowCategory(0);
                Root.SetActive(false);
            }

            public void Open(BabyAppearance appearance)
            {
                UpdateSelection(appearance);
                categories[shown].SelectedButton(current).Select();
            }

            public void UpdateSelection(BabyAppearance appearance)
            {
                current = appearance ?? BabyAppearance.Default;
                foreach (var category in categories)
                    category.UpdateSelection(current);
                wearing.text = Wearing();
                Feedback.text = string.Empty;
            }

            // Which earned looks are earned: by the longest care rhythm, or all of them in developer mode.
            public void SetEarned(int longestRhythm, int level, bool unlockAll, Func<string, bool> owns)
            {
                foreach (var category in categories)
                    category.SetEarned(longestRhythm, level, unlockAll, owns);
            }

            // Which special looks the household owns: a locked one carries a crown.
            public void SetSpecial(IEntitlements owned)
            {
                foreach (var category in categories)
                    category.SetSpecial(owned);
            }

            private void ShowCategory(int index)
            {
                shown = index;
                tabs.Show(index);
                for (var i = 0; i < categories.Length; i++)
                    categories[i].SetShown(i == index);
                wearing.text = Wearing();
            }

            // The name of what is on. Outfits take two tabs: on the one where nothing is yellow, the words say what the baby wears.
            private string Wearing()
            {
                var title = categories[shown].SelectedTitle(current);
                return title.Length > 0 ? title : "Wearing " + OutfitName(current.Outfit);
            }

            private static StyleCategory Category(string title, int columns, RectTransform grid,
                Action<Func<BabyAppearance, BabyAppearance>> choose, SwatchSpec[] specs)
            {
                var group = Box(title + " Choices", grid, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                var rows = (specs.Length + columns - 1) / columns;
                var swatches = new StyleSwatch[specs.Length];
                for (var i = 0; i < specs.Length; i++)
                {
                    var row = i / columns;
                    var inRow = Math.Min(columns, specs.Length - row * columns);
                    var column = i % columns + (columns - inRow) / 2f;
                    var anchorMin = new Vector2(column / columns, 1 - (row + 1f) / rows);
                    var anchorMax = new Vector2((column + 1) / columns, 1 - row / (float)rows);
                    swatches[i] = new StyleSwatch(title, specs[i], group, anchorMin, anchorMax, choose);
                }

                return new StyleCategory(group.gameObject, swatches);
            }

            private static SwatchSpec Skin(SkinTone tone) =>
                new SwatchSpec(tone.ToString(), ToColor(AppearancePalette.Skin(tone, WarmSkin)), null,
                    look => look.WithSkinTone(tone));

            private static SwatchSpec Hair(HairColor color) =>
                new SwatchSpec(color.ToString(), ToColor(AppearancePalette.Hair(color, ChestnutHair)), null,
                    look => look.WithHairColor(color));

            private static SwatchSpec Cut(HairStyle cut) =>
                new SwatchSpec(cut.ToString(), null, null, look => look.WithHairStyle(cut))
                {
                    Picture = AppearanceLayout.HairPath(cut, HairGrowth.GrowingOut, "Crawler")
                };

            private static SwatchSpec Wear(Outfit outfit) =>
                new SwatchSpec(OutfitName(outfit), ToColor(AppearancePalette.OutfitMain(outfit, SageMain)),
                    ToColor(AppearancePalette.OutfitAccent(outfit, SageAccent)), look => look.WithOutfit(outfit),
                    EarnedLooks.RhythmFor(outfit), CosmeticCatalog.PackFor(CosmeticCatalog.OutfitId(outfit)) != null
                        ? CosmeticCatalog.OutfitId(outfit) : null, EarnedLooks.LevelFor(outfit)) { Shop = StarShop.ForOutfit(outfit) };

            private static SwatchSpec Hat(Headwear headwear, string title) =>
                new SwatchSpec(title, null, null, look => look.WithHeadwear(headwear), EarnedLooks.RhythmFor(headwear),
                    CosmeticCatalog.PackFor(CosmeticCatalog.HeadwearId(headwear)) != null ? CosmeticCatalog.HeadwearId(headwear) : null)
                {
                    Picture = AppearanceLayout.HeadwearPath(headwear, "Crawler")
                };
        }

        private sealed class SwatchSpec
        {
            public SwatchSpec(string title, Color? chip, Color? trim, Func<BabyAppearance, BabyAppearance> change,
                int earnedAt = 0, string specialId = null, int levelAt = 0)
            {
                SpecialId = specialId;
                Title = title;
                Chip = chip;
                Trim = trim;
                Change = change;
                EarnedAt = earnedAt;
                LevelAt = levelAt;
            }

            // The care rhythm (days) that earns this look; 0 for a look that is always there.
            public int EarnedAt { get; }

            // The carer level that earns this look; 0 for a look no level gates.
            public int LevelAt { get; }

            // The art that shows this look on its own (a cut, a hat), under Baby/Appearance; null for a colour or for none.
            public string Picture { get; set; }

            // The Star Shop item that sells this look, if any.
            public ShopItem Shop { get; set; }
            // The content ID of a look-pack item (CosmeticCatalog); null for a free or earned look.
            public string SpecialId { get; }

            public string Title { get; }
            public Color? Chip { get; }
            public Color? Trim { get; }
            public Func<BabyAppearance, BabyAppearance> Change { get; }
        }

        private sealed class StyleCategory
        {
            private readonly GameObject group;
            private readonly StyleSwatch[] swatches;

            public StyleCategory(GameObject group, StyleSwatch[] swatches)
            {
                this.group = group;
                this.swatches = swatches;
            }

            public void SetShown(bool isShown) => group.SetActive(isShown);

            // The name of what is on now.
            public string SelectedTitle(BabyAppearance appearance)
            {
                foreach (var swatch in swatches)
                {
                    if (swatch.Matches(appearance))
                        return swatch.Title;
                }

                return string.Empty;
            }

            public void UpdateSelection(BabyAppearance appearance)
            {
                foreach (var swatch in swatches)
                    swatch.UpdateSelection(appearance);
            }

            public void SetEarned(int longestRhythm, int level, bool unlockAll, Func<string, bool> owns)
            {
                foreach (var swatch in swatches)
                    swatch.SetEarned(longestRhythm, level, unlockAll, owns);
            }

            public void SetSpecial(IEntitlements owned)
            {
                foreach (var swatch in swatches)
                    swatch.SetSpecial(owned);
            }

            public Button SelectedButton(BabyAppearance appearance)
            {
                foreach (var swatch in swatches)
                {
                    if (swatch.Matches(appearance))
                        return swatch.Button;
                }

                return swatches[0].Button;
            }
        }

        // One choice: a colour with its name beside it (or on its own, when there are many), or a picture of a cut or a hat.
        private sealed class StyleSwatch
        {
            private readonly Func<BabyAppearance, BabyAppearance> change;
            private readonly Image chosen;
            private readonly int earnedAt;
            private readonly int levelAt;
            private readonly ShopItem shopItem;
            private readonly string specialId;
            private readonly (Image Ground, Text Label, Image Star) tag;
            private readonly GameObject special;

            public Button Button { get; }
            public string Title { get; }

            public StyleSwatch(string category, SwatchSpec spec, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
                Action<Func<BabyAppearance, BabyAppearance>> choose)
            {
                change = spec.Change;
                Title = spec.Title;
                Button = ActionButton(spec.Title, parent, 0, 1, 0, 0, () => choose(spec.Change), Paper, Ink);
                Button.name = category + " " + spec.Title;
                var rect = (RectTransform)Button.transform;
                rect.anchorMin = anchorMin;
                rect.anchorMax = anchorMax;
                rect.offsetMin = new Vector2(anchorMin.x <= 0 ? 3 : 6, 8);
                rect.offsetMax = new Vector2(anchorMax.x >= 1 ? -3 : -6, -6);
                SoftShapes.Radius(Button.image, Px(17));

                var label = Button.GetComponentInChildren<Text>();
                var named = anchorMax.x - anchorMin.x > 0.3f;
                if (spec.Chip is Color color)
                {
                    var size = named ? 66f : 64f;
                    var chip = Surface(Box(Button.name + " Color", Button.transform, new Vector2(named ? 0 : 0.5f, 0.5f),
                        new Vector2(named ? 0 : 0.5f, 0.5f), new Vector2((named ? 48 : 0) - size / 2, -size / 2),
                        new Vector2((named ? 48 : 0) + size / 2, size / 2)), color);
                    SoftShapes.Disc(chip);
                    if (spec.Trim is Color trim)
                        SoftShapes.Trim(Surface(Box(Button.name + " Accent", chip.transform, Vector2.zero, Vector2.one, Vector2.zero,
                            Vector2.zero), trim));
                    Edge(chip);
                    label.alignment = TextAnchor.MiddleLeft;
                    label.rectTransform.offsetMin = new Vector2(88, 0);
                    label.rectTransform.offsetMax = new Vector2(-8, 0);
                    FitText(label, 20, 27);
                }
                else
                {
                    var picture = Surface(Box(Button.name + " Picture", Button.transform, Vector2.zero, Vector2.one, new Vector2(12, 10),
                        new Vector2(-12, -10)), Color.white);
                    picture.sprite = spec.Picture == null ? null : PackedArt("Baby/Appearance/" + spec.Picture);
                    picture.preserveAspect = true;
                    picture.enabled = picture.sprite != null;
                    named = picture.sprite == null;
                }

                label.enabled = named;
                chosen = ChosenMark(Button.name + " Selection", Button.transform);
                earnedAt = spec.EarnedAt;
                levelAt = spec.LevelAt;
                shopItem = spec.Shop;
                specialId = spec.SpecialId;
                if (specialId != null)
                    special = CrownMark(Button.name + " Badge", Button.transform, Button.name + " Badge Label");
                else if (earnedAt > 0 || levelAt > 0 || shopItem != null)
                    tag = Tag(Button.name + " Badge", Button.transform, Button.name + " Badge Label");
            }

            // What it takes to have this look, while it is locked: stars, a carer level or a care rhythm.
            public void SetEarned(int longestRhythm, int level, bool unlockAll, Func<string, bool> owns)
            {
                if (shopItem != null)
                    ShowTag(tag, unlockAll || owns(shopItem.Id) ? null : shopItem.Price.ToString(), Butter, true);
                else if (levelAt > 0)
                    ShowTag(tag, unlockAll || level >= levelAt ? null : $"Level {levelAt}", Mist);
                else if (earnedAt > 0)
                    ShowTag(tag, unlockAll || longestRhythm >= earnedAt ? null : $"{earnedAt} days", Mist);
            }

            // A look-pack item carries a crown while its pack is not owned.
            public void SetSpecial(IEntitlements owned)
            {
                if (specialId != null)
                    special.SetActive(!owned.IsCosmeticUnlocked(specialId));
            }

            public bool Matches(BabyAppearance appearance) => change(appearance).Equals(appearance);

            public void UpdateSelection(BabyAppearance appearance)
            {
                var isSelected = Matches(appearance);
                chosen.gameObject.SetActive(isSelected);
                Button.image.color = isSelected ? Honey : Paper;
            }
        }
    }
}
