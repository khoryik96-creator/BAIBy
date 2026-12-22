using System;
using BAIby.Simulation;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    public sealed partial class NurseryPreview
    {
        private FeedingPanel feeding;
        private Button feedButton;

        private static string FoodName(Food food)
        {
            switch (food)
            {
                case Food.Banana: return "Mashed banana";
                case Food.Oats: return "Soft oats";
                default: return "Milk";
            }
        }

        // Three foods to pick from: the food's own picture, its name and what it gives, or when it becomes available.
        private sealed class FeedingPanel
        {
            private const float Height = 420;

            public GameObject Root { get; }
            public Button Milk => milk.Button;
            public Text Feedback { get; }

            private readonly FoodCard milk;
            private readonly FoodCard banana;
            private readonly FoodCard oats;

            public FeedingPanel(RectTransform content, Action close, Action<Food> eat)
            {
                Root = content.parent.gameObject;
                SheetTitle("Feeding Heading", content, "Feeding", "Close feeding", close);
                milk = new FoodCard(Food.Milk, "+25 full\n+5 energy", "Milk", content, 0, eat);
                banana = new FoodCard(Food.Banana, "+20 full\n+8 comfort", "Banana", content, 1, eat);
                oats = new FoodCard(Food.Oats, "+34 full\nextra filling", "Oats", content, 2, eat);
                Feedback = SheetNote("Feeding Feedback", content, 352, Height);
                SetSheetHeight(content, Height);
                Root.SetActive(false);
            }

            public void UpdateDetails(BabyState state, string feedback)
            {
                milk.UpdateAvailability(state);
                banana.UpdateAvailability(state);
                oats.UpdateAvailability(state);
                Feedback.text = feedback;
            }

            private sealed class FoodCard
            {
                public Button Button { get; }

                private readonly Food food;
                private readonly string effects;
                private readonly Text details;
                private readonly Image picture;

                public FoodCard(Food food, string effects, string art, RectTransform content, int column, Action<Food> eat)
                {
                    this.food = food;
                    this.effects = effects;
                    Button = ActionButton(FoodName(food), content, 0, 1, 0, 0, () => eat(food), Paper, Ink);
                    PlaceFromTop((RectTransform)Button.transform, column / 3f, (column + 1) / 3f, 92, 336,
                        column == 0 ? 3 : 8, column == 2 ? 3 : 8);
                    SoftShapes.Radius(Button.image, Px(20));
                    picture = Surface(Box(FoodName(food) + " Picture", Button.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1),
                        new Vector2(-56, -122), new Vector2(56, -10)), Color.white);
                    picture.sprite = Resources.Load<Sprite>("BAIby/Baby/" + art);
                    picture.preserveAspect = true;
                    picture.enabled = picture.sprite != null;
                    var title = Button.GetComponentInChildren<Text>();
                    title.rectTransform.anchorMin = new Vector2(0, 1);
                    title.rectTransform.offsetMin = new Vector2(8, -162);
                    title.rectTransform.offsetMax = new Vector2(-8, -122);
                    FitText(title, 22, 31);
                    details = Label(FoodName(food) + " Availability", Button.transform, effects, 25, Secondary, TextAnchor.UpperCenter,
                        new Vector2(6, 8), Vector2.one, new Vector2(-6, -164));
                    FitText(details, 20, 25);
                }

                public void UpdateAvailability(BabyState state)
                {
                    var available = BabySimulation.CanFeed(state, food);
                    Button.interactable = available;
                    picture.color = new Color(1, 1, 1, available ? 1 : 0.5f);
                    details.text = available ? effects : "From crawler stage";
                }
            }
        }
    }
}
