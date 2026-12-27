using System;
using System.Collections.Generic;
using System.Linq;
using BAIby.Simulation;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // The collection album (docs/ui-and-progression-plan.md, long-term goals): the Journey's Album tab. One sticker for
    // everything the household has found, met or earned, on nine pages; a tap on a page says how to fill it.
    public sealed partial class NurseryPreview
    {
        private StickerAlbum album;

        private List<StickerAlbum.Page> AlbumPages()
        {
            // (the ones given away on trips count too)
            var gifts = 0;
            foreach (PetGift gift in Enum.GetValues(typeof(PetGift)))
                if (gift != PetGift.None && household.HasHadGift(gift))
                    gifts++;
            var met = new HashSet<PetBreed>();
            // Cat friends: each street cat (by its coat, which is who it is) and each neighbourhood cat said hello to.
            var streetCats = new HashSet<PetCoat>();
            foreach (var companion in household.Companions)
            {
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
            met.UnionWith(household.Gate.Friends.Keys.Where(household.Gate.HasMet));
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
                new StickerAlbum.Page("Pets met", "Paw", met.Count, breeds, "Say hello at the garden gate, adopt or make a wish to meet more kinds of pets."),
                new StickerAlbum.Page("Medals", "Medal", medals, Journey.Kinds.Count * Journey.Tiers,
                    "Every badge has a bronze, a silver and a gold medal to claim."),
                new StickerAlbum.Page("Home rooms", "House", household.HomeBuilt, DreamHome.Count,
                    "Daily goals open the rooms of the dream home, one by one."),
                new StickerAlbum.Page("Rescued", "Heart", Math.Min(household.Shelter.Helped, lastTitle), lastTitle,
                    $"{Shelter.VisitsToHome} visits help a pet at Little Paws find a family."),
                new StickerAlbum.Page("Looks", "Onesie", household.ShopOwned.Count, StarShop.Items.Count,
                    "Colours and outfits from the Star shop, bought with stars."),
                new StickerAlbum.Page("Palettes", "Roller", household.Palettes.Count, Drops.PaletteCoats.Count,
                    "Now and then a present holds new coat colours for the pets."),
                new StickerAlbum.Page("Pet gifts", "Present", gifts, Enum.GetValues(typeof(PetGift)).Length - 1,
                    "Do what a pet wishes for, and it may bring you something."),
                new StickerAlbum.Page("Upgrades", "Hammer", levels, Upgrades.All.Count * Upgrades.MaxLevel,
                    $"Each upgrade has {Upgrades.MaxLevel} levels to build with stars."),
                new StickerAlbum.Page("Cat friends", "Cat", streetCats.Count + NeighbourCats.Count(household.NeighboursMet),
                    StreetCats.Coats.Count + NeighbourCats.Names.Count, "Say hello to the cats that stop by, and give a street cat a home."),
            };
        }

        // The album: how full it is, then its nine pages. A page still empty is a pale outline to fill, never a zero; a full one
        // turns green.
        private sealed class StickerAlbum
        {
            private const int Pages = 9;
            private const int Columns = 3;
            private const float TilesTop = 160;
            private const float TileHeight = 226;
            public const float Height = TilesTop + Pages / Columns * (TileHeight + 26);

            private readonly Text total;
            private readonly Image totalFill;
            private readonly Tile[] tiles = new Tile[Pages];

            public struct Page
            {
                public string Title;
                public string Art;
                public string How;
                public int Have;
                public int Total;

                public Page(string title, string art, int have, int total, string how)
                {
                    Title = title;
                    Art = art;
                    How = how;
                    Have = Math.Max(0, Math.Min(have, total));
                    Total = Math.Max(0, total);
                }
            }

            private sealed class Tile
            {
                public Button Button;
                public Image Empty;
                public Image Art;
                public Text Title;
                public Text Count;
                public Image Fill;
                public Image Tick;
                public string How;
            }

            public StickerAlbum(RectTransform root, Action<string> tell)
            {
                var head = Box("Album total", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(head, 0, 1, 8, 136);
                SoftShapes.Radius(Surface(head, Butter), Px(22));
                ArtAt("Album Art", head, "Album", new Vector2(0, 0.5f), new Vector2(72, 0), 98);
                total = Label("Total", head, "", 37, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                FitText(total, 26, 37);
                PlaceFromTop(total.rectTransform, 0, 1, 18, 70, 142, 24);
                var track = Box("Track", head, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(track, 0, 1, 78, 104, 140, 28);
                totalFill = Bar("Fill", track, Honey);

                for (var i = 0; i < Pages; i++)
                {
                    var column = i % Columns;
                    var top = TilesTop + i / Columns * (TileHeight + 26);
                    var tile = new Tile();
                    tiles[i] = tile;
                    tile.Button = ActionButton("Album page " + i, root, 0, 1, 0, 0, () => tell(tile.How), Paper, Ink);
                    SoftShapes.Radius(tile.Button.image, Px(20));
                    PlaceFromTop((RectTransform)tile.Button.transform, column / (float)Columns, (column + 1f) / Columns, top, top + TileHeight,
                        column == 0 ? 0 : 9, column == Columns - 1 ? 0 : 9);
                    var body = tile.Button.transform;
                    tile.Empty = Surface(Box("Empty", body, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero), Hex(0xC9AD8C));
                    SoftShapes.Dashed(tile.Empty, Px(20));
                    tile.Art = ArtAt("Art", body, "Star", new Vector2(0.5f, 1), new Vector2(0, -66), 100);
                    tile.Title = tile.Button.GetComponentInChildren<Text>();
                    FitText(tile.Title, 22, 29);
                    PlaceFromTop(tile.Title.rectTransform, 0, 1, 118, 156, 8, 8);
                    tile.Count = Label("Count", body, "", 26, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero);
                    PlaceFromTop(tile.Count.rectTransform, 0, 1, 152, 184, 8, 8);
                    var bar = Box("Track", body, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                    PlaceFromTop(bar, 0, 1, 188, 208, 26, 26);
                    tile.Fill = Bar("Fill", bar, Fern);
                    tile.Tick = ChosenMark("Full", body);
                }
            }

            public void Show(IReadOnlyList<Page> pages)
            {
                int have = 0, all = 0;
                for (var i = 0; i < Pages; i++)
                {
                    var shown = i < pages.Count;
                    var tile = tiles[i];
                    tile.Button.gameObject.SetActive(shown);
                    if (!shown)
                        continue;
                    var page = pages[i];
                    have += page.Have;
                    all += page.Total;
                    var full = page.Total > 0 && page.Have >= page.Total;
                    var empty = page.Have == 0;
                    tile.How = page.How;
                    // Clear, the ground hides its outline and its lip too; the dashes take their place.
                    tile.Button.image.color = empty ? WithAlpha(Paper, 0) : full ? FernSoft : Paper;
                    tile.Empty.enabled = empty;
                    SetArt(tile.Art, page.Art);
                    tile.Art.color = new Color(1, 1, 1, empty ? 0.42f : 1);
                    tile.Art.rectTransform.anchoredPosition = new Vector2(0, empty ? -86 : -66);
                    tile.Title.text = page.Title;
                    tile.Title.color = empty ? Secondary : Ink;
                    PlaceFromTop(tile.Title.rectTransform, 0, 1, empty ? 146 : 118, empty ? 184 : 156, 8, 8);
                    tile.Count.gameObject.SetActive(!empty);
                    tile.Count.text = $"{page.Have} of {page.Total}";
                    tile.Fill.transform.parent.gameObject.SetActive(!empty);
                    SetBar(tile.Fill, page.Total > 0 ? (float)page.Have / page.Total : 0);
                    tile.Tick.gameObject.SetActive(full);
                }

                total.text = have == 0 ? $"{all} stickers to find" : $"{have} of {all} stickers";
                SetBar(totalFill, all > 0 ? (float)have / all : 0);
            }
        }
    }
}
