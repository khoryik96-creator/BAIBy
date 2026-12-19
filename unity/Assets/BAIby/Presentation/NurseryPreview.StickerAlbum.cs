using System;
using System.Collections.Generic;
using BAIby.Simulation;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // The collection album (docs/ui-and-progression-plan.md, long-term goals): the Journey's Album page. One sticker
    // for everything the household has found, met or earned: a total with its bar on top ("47 / 180 stickers"), then
    // nine pages as tiles in three rows, each with its icon, its count and a bar; a full page turns green.
    public sealed partial class NurseryPreview
    {
        private StickerAlbum album;

        private List<StickerAlbum.Page> AlbumPages()
        {
            var gifts = new HashSet<PetGift>();
            var met = new HashSet<PetBreed>();
            // Cat friends: each street cat (by its coat, which is who it is) and each neighbourhood cat said hello to.
            var streetCats = new HashSet<PetCoat>();
            foreach (var companion in household.Companions)
            {
                foreach (var gift in household.GiftsFrom(companion.Slot))
                    gifts.Add(gift);
                if (companion.IsPet && household.PreviewPetState(companion.Slot) is PetState pet)
                {
                    met.Add(pet.Breed);
                    if (pet.Breed == PetBreed.StreetCat)
                        streetCats.Add(pet.Appearance.Coat);
                }
            }

            foreach (var photo in household.Shelter.Wall)
            {
                met.Add(photo.Breed);
                if (photo.Breed == PetBreed.StreetCat)
                    streetCats.Add(photo.Coat);
            }
            var breeds = 0;
            foreach (Species species in Enum.GetValues(typeof(Species)))
                breeds += household.PetCatalog.BreedsOf(species).Count;
            var medals = 0;
            foreach (var kind in Journey.Kinds)
                medals += household.Journey.ClaimedOf(kind);
            var levels = 0;
            foreach (var item in Upgrades.All)
                levels += household.Upgrade(item);
            var lastTitle = Shelter.Titles[Shelter.Titles.Count - 1].Helped;
            return new List<StickerAlbum.Page>
            {
                new StickerAlbum.Page("Pets met", "Paw", Peach, met.Count, breeds),
                new StickerAlbum.Page("Medals", "Star", Butter, medals, Journey.Kinds.Count * Journey.Tiers),
                new StickerAlbum.Page("Home rooms", "Home", Leaf, household.HomeBuilt, DreamHome.Count),
                new StickerAlbum.Page("Rescued", "Heart", Blush, Math.Min(household.Shelter.Helped, lastTitle), lastTitle),
                new StickerAlbum.Page("Looks", "Style", Lilac, household.ShopOwned.Count, StarShop.Items.Count),
                new StickerAlbum.Page("Palettes", "Wand", Sky, household.Palettes.Count, Drops.PaletteCoats.Count),
                new StickerAlbum.Page("Pet gifts", "PresentEveryday", Mint, gifts.Count, Enum.GetValues(typeof(PetGift)).Length - 1),
                new StickerAlbum.Page("Upgrades", "Plus", Mist, levels, Upgrades.All.Count * Upgrades.MaxLevel),
                new StickerAlbum.Page("Cat friends", "Paw", FernSoft, streetCats.Count + NeighbourCats.Count(household.NeighboursMet),
                    StreetCats.Coats.Count + NeighbourCats.Names.Count),
            };
        }

        private sealed class StickerAlbum
        {
            private const float Top = 150;
            private const int Pages = 9;
            private const int Columns = 3;

            private readonly Text total;
            private readonly RectTransform totalFill;
            private readonly Image[] grounds = new Image[Pages];
            private readonly Image[] discs = new Image[Pages];
            private readonly Image[] icons = new Image[Pages];
            private readonly Text[] titles = new Text[Pages];
            private readonly Text[] counts = new Text[Pages];
            private readonly RectTransform[] fills = new RectTransform[Pages];

            public struct Page
            {
                public string Title;
                public string Icon;
                public Color Tint;
                public int Have;
                public int Total;

                public Page(string title, string icon, Color tint, int have, int total)
                {
                    Title = title;
                    Icon = icon;
                    Tint = tint;
                    Have = Math.Max(0, Math.Min(have, total));
                    Total = Math.Max(0, total);
                }
            }

            public StickerAlbum(RectTransform root)
            {
                var head = Box("Album total", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(head, 0, 1, Top, Top + 116, 3, 3);
                SoftShapes.Radius(Surface(head, Butter), Px(18));
                IconAt("Icon", head, "Star", ButterInk, new Vector2(0, 0.5f), new Vector2(52, 6), 56);
                total = Label("Total", head, "", 36, ButterInk, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                total.rectTransform.offsetMin = new Vector2(100, 34);
                total.rectTransform.offsetMax = new Vector2(-16, -10);
                FitText(total, 22, 36);
                var track = Box("Track", head, Vector2.zero, new Vector2(1, 0), new Vector2(100, 20), new Vector2(-22, 34));
                SoftShapes.Pill(Surface(track, new Color(1, 1, 1, 0.8f)));
                totalFill = Box("Fill", track, Vector2.zero, new Vector2(0, 1), Vector2.zero, Vector2.zero);
                SoftShapes.Pill(Surface(totalFill, EnergyRing));

                for (var i = 0; i < Pages; i++)
                {
                    var column = i % Columns;
                    var top = Top + 132 + i / Columns * 150;
                    var tile = Box("Album page " + i, root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                    PlaceFromTop(tile, column / (float)Columns, (column + 1) / (float)Columns, top, top + 138, column == 0 ? 3 : 5,
                        column == Columns - 1 ? 3 : 5);
                    grounds[i] = Surface(tile, Mist);
                    SoftShapes.Radius(grounds[i], Px(18));
                    var disc = Box("Disc", tile, new Vector2(0, 1), new Vector2(0, 1), new Vector2(16, -78), new Vector2(76, -18));
                    discs[i] = Surface(disc, Paper);
                    SoftShapes.Disc(discs[i]);
                    icons[i] = IconAt("Icon", disc, "Star", Ink, new Vector2(0.5f, 0.5f), Vector2.zero, 36);
                    titles[i] = Label("Title", tile, "", 22, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                    titles[i].rectTransform.anchorMin = new Vector2(0, 1);
                    titles[i].rectTransform.offsetMin = new Vector2(88, -78);
                    titles[i].rectTransform.offsetMax = new Vector2(-12, -18);
                    FitText(titles[i], 15, 22);
                    counts[i] = Label("Count", tile, "", 24, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                    counts[i].rectTransform.anchorMax = new Vector2(1, 0);
                    counts[i].rectTransform.offsetMin = new Vector2(18, 30);
                    counts[i].rectTransform.offsetMax = new Vector2(-12, 60);
                    var bar = Box("Track", tile, Vector2.zero, new Vector2(1, 0), new Vector2(18, 14), new Vector2(-18, 24));
                    SoftShapes.Pill(Surface(bar, new Color(1, 1, 1, 0.8f)));
                    fills[i] = Box("Fill", bar, Vector2.zero, new Vector2(0, 1), Vector2.zero, Vector2.zero);
                    SoftShapes.Pill(Surface(fills[i], Fern));
                }
            }

            public void Show(IReadOnlyList<Page> pages)
            {
                int have = 0, all = 0;
                for (var i = 0; i < Pages; i++)
                {
                    var shown = i < pages.Count;
                    grounds[i].gameObject.SetActive(shown);
                    if (!shown)
                        continue;
                    var page = pages[i];
                    have += page.Have;
                    all += page.Total;
                    var full = page.Total > 0 && page.Have >= page.Total;
                    grounds[i].color = full ? FernSoft : page.Tint;
                    icons[i].sprite = Icon(full ? "Check" : page.Icon);
                    icons[i].color = full ? Fern : Ink;
                    titles[i].text = page.Title;
                    counts[i].text = $"{page.Have} / {page.Total}";
                    var share = page.Total > 0 ? Mathf.Clamp01((float)page.Have / page.Total) : 0;
                    fills[i].anchorMax = new Vector2(share, 1);
                    fills[i].gameObject.SetActive(share > 0.02f);
                }

                total.text = $"{have} / {all} stickers";
                var part = all > 0 ? Mathf.Clamp01((float)have / all) : 0;
                totalFill.anchorMax = new Vector2(part, 1);
                totalFill.gameObject.SetActive(part > 0.01f);
            }
        }
    }
}
