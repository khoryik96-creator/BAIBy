using System;
using System.Collections.Generic;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // Paw sparkles (docs/gacha.md, PetWish.Offer): what repeats bring once a pet has every coat, and the sure way to a pet. The
    // page behind the wish page's Paw sparkles row shows every Wish pet with its price, or the next coat of one the household
    // has; a tap picks one, the button at the foot buys it, and it comes out of a capsule like any other.
    public sealed partial class NurseryPreview
    {
        private WishSparkles wishSparkles;
        private PetBreed? sparklePick;

        private void BuildWishSparkles() =>
            wishSparkles = new WishSparkles(new Page("Sparkles Panel", pageLayer, "Sparkles Feedback", WishSparkles.HeaderHeight), WishBack,
                PickWithSparkles, SpendSparkles);

        // Whether the household has the sparkles for something now.
        private bool SparklesReach()
        {
            foreach (var definition in WishPool())
                if (household.SparkleOffer(definition.Breed) is (int price, _) && price <= household.Wish.Sparkles)
                    return true;
            return false;
        }

        private void ShowSparkles()
        {
            sparklePick = null;
            SetWishMode(WishMode.Sparkles);
            RefreshSparkles();
            wishSparkles.ScrollToTop();
        }

        private void RefreshSparkles() =>
            wishSparkles.Show(WishPool(), household.Wish.Sparkles, household.SparkleOffer, sparklePick, SparklesReach(), WishPicture);

        // A tap on a card: picks it, or lets it go.
        private void PickWithSparkles(PetBreed breed)
        {
            if (wishMode != WishMode.Sparkles)
                return;
            var nothing = household.SparkleOffer(breed) == null;
            sparklePick = nothing || sparklePick == breed ? (PetBreed?)null : breed;
            RefreshSparkles();
            wishSparkles.Feedback.text = nothing ? $"You have every coat of the {BreedName(breed)}." : string.Empty;
        }

        private void SpendSparkles()
        {
            if (wishMode != WishMode.Sparkles)
                return;
            if (!(sparklePick is PetBreed breed))
            {
                wishSparkles.Feedback.text = "Tap the pet or the coat you want.";
                return;
            }

            WishResult bought;
            try
            {
                bought = household.ExchangeSparkles(breed);
            }
            catch (Exception error)
            {
                ReportFailure(error, "That couldn't be saved. Your sparkles are still here.");
                return;
            }

            if (bought == null)
            {
                wishSparkles.Feedback.text = SparkleSource;
                return;
            }

            ShowReveal(new[] { bought }, false, true);
        }

        private static readonly string SparkleSource =
            $"Once a pet has every coat, each time you find it again brings {PetWish.SparklesPerSpare} Paw sparkles.";

        private sealed class WishSparkles
        {
            private const float LineTop = PageHead.Top + StarChip.Size + 6;
            public const float HeaderHeight = LineTop + 72 + 14;

            private readonly Page page;
            private readonly PageHead head;
            private readonly PriceTag balance;
            private readonly Text line;
            private readonly WishCards cards;
            private readonly WishFoot foot;
            private readonly Button get;
            private readonly Text getLabel;

            public GameObject Root => page.Root;
            public Text Feedback => page.Feedback;

            public WishSparkles(Page page, Action back, Action<PetBreed> pick, Action spend)
            {
                this.page = page;
                var header = page.Header;
                head = new PageHead("Sparkles Heading", header, "Sparkles back", back, null);
                head.Title.text = "Paw sparkles";
                balance = new PriceTag("Sparkles Balance", header, Vector2.one,
                    new Vector2(-StarChip.Size - 18, -PageHead.Top - StarChip.Size / 2));
                line = Label("Sparkles Line", header, "", 27, Secondary, TextAnchor.UpperLeft, Vector2.zero, Vector2.one, Vector2.zero);
                FitText(line, 22, 27);
                PlaceFromTop(line.rectTransform, 0, 1, LineTop, LineTop + 72);
                cards = new WishCards("Sparkle card", page.Content,
                    tier => $"Pet {PetWish.SparklesForPet(tier)}, coat {PetWish.SparklesForSkin(tier)}", pick, true);
                foot = new WishFoot("Sparkles Foot", page);
                get = ActionButton("Get with sparkles", foot.Root, 0, 1, 0, 0, spend, Honey, Ink);
                PlaceFromTop((RectTransform)get.transform, 0, 1, 28, 128);
                getLabel = get.GetComponentInChildren<Text>();
                FitText(getLabel, 25, 38);
            }

            public void ScrollToTop() => page.ScrollToTop();

            public void Tick()
            {
                page.Tick();
                foot.Tick();
            }

            // enough: whether the sparkles can bring something now.
            public void Show(IReadOnlyList<BreedDefinition> pool, int sparkles, Func<PetBreed, (int Price, PetCoat? Coat)?> offer, PetBreed? picked,
                bool enough, Func<PetBreed, PetCoat?, PetPicture> picture)
            {
                head.Show();
                balance.Show("Paw", Number(sparkles), enough ? Butter : Paper);
                line.text = enough ? "Choose any pet, or the next coat of one you have." : SparkleSource;
                page.SetHeight(cards.Show(pool, (card, tier) =>
                {
                    var chosen = picked == card.Breed;
                    if (offer(card.Breed) is (int price, var coat))
                    {
                        card.Show(picture(card.Breed, coat), coat.HasValue ? CoatName(card.Breed, coat.Value) + " coat" : BreedName(card.Breed),
                            chosen ? TierColour(tier) : Paper, chosen);
                        card.Price.Show("Paw", price.ToString(), price <= sparkles ? Fern : Cream, price > sparkles);
                    }
                    else
                    {
                        card.Show(picture(card.Breed, null), BreedName(card.Breed), Mist, false);
                        card.Price.Show(null, "Yours", Mist, true);
                    }
                }));

                var wanted = picked.HasValue ? offer(picked.Value) : null;
                var can = false;
                if (wanted is (int cost, var skin))
                {
                    can = cost <= sparkles;
                    getLabel.text = !can ? $"{Number(cost - sparkles)} more Paw sparkles to go"
                        : skin.HasValue ? $"Get the {CoatName(picked.Value, skin.Value)} coat for {cost}"
                        : $"Get the {BreedName(picked.Value)} for {cost}";
                }
                else
                    getLabel.text = "Choose a pet or a coat";

                getLabel.color = can ? Ink : Secondary;
                get.image.color = can ? Honey : Mist;
                Sticker(get.image, 3, can ? 5 : 0);
            }
        }
    }
}
