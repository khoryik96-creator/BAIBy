using System;
using BAIby.Application;
using BAIby.Simulation;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // What else there is at home, in one row under the family (docs/interface-style.md, Home): the Big House, the heart jar,
    // the garden gate, the Ribbon Show and the family page. Each is a picture and its name, with no box round it. Only while something
    // waits there it lies on yellow, with a dot and a word about it, and a tap goes straight to that.
    public sealed partial class NurseryPreview
    {
        private sealed class HomeCorners
        {
            public const float Height = 172;
            private const float Between = 12;

            private sealed class Corner
            {
                public Button Button;
                public Image Ground;
                public Image Art;
                public Text Name;
                public Text Word;
                public GameObject Dot;
                public bool Calls;
            }

            private readonly NurseryPreview game;
            private readonly RectTransform root;
            private readonly Corner[] corners;
            private readonly Corner house, jar, gate, show, babies;
            private float nextAt;

            public HomeCorners(NurseryPreview game, RectTransform parent)
            {
                this.game = game;
                root = Box("Home corners", parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                house = Make("House", "House", game.ShowBigHouse);
                jar = Make("Hearts", "HeartJar", OpenJar);
                gate = Make("Gate", "Gate", OpenGate);
                show = Make("Show", "RibbonGold", game.ShowRibbonShow);
                babies = Make("Family", "Nest", OpenFamily);
                corners = new[] { house, jar, gate, show, babies };
            }

            private Corner Make(string name, string art, Action tap)
            {
                var button = ActionButton("Corner " + name, root, 0, 1, 0, 0, tap, Color.clear, Ink);
                button.gameObject.AddComponent<PressBounce>();
                var ground = Surface(Box("Ground", button.transform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-54, -112), new Vector2(54, -4)), Honey);
                SoftShapes.Disc(ground);
                Edge(ground);
                ground.transform.SetAsFirstSibling();
                var title = button.GetComponentInChildren<Text>();
                title.text = name;
                FitText(title, 21, 29);
                PlaceFromTop(title.rectTransform, 0, 1, 114, 152, 2, 2);
                var word = Label("Word", button.transform, "", 29, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                FitText(word, 21, 29);
                PlaceFromTop(word.rectTransform, 0, 1, 114, 152, 2, 2);
                return new Corner
                {
                    Button = button, Ground = ground, Name = title, Word = word, Art = ArtAt("Art", button.transform, art, new Vector2(0.5f, 1), new Vector2(0, -58), 84),
                    Dot = Dot("Dot", ground.transform).gameObject
                };
            }

            // False while there is nothing but babies at home.
            public bool Show()
            {
                nextAt = Time.unscaledTime + 1;
                game.LetVisitorsIn();
                var home = game.household;
                var now = home.Now;

                Tell(house, home.HasBigHouse, "House", home.HasBigHouse && home.HousePets.Count > 0 ? home.HousePets.Count + " in" : "Empty", false);

                var hearts = home.HeartJar;
                Tell(jar, home.HeartsFullAt.HasValue, "HeartJar", hearts.IsFull ? "Full!" : Number(hearts.InJar), hearts.IsFull);

                var waiting = game.WaitingAtGate;
                var next = home.NextVisitorAt;
                Tell(gate, home.GateOpen, "Gate", waiting > 0 ? waiting + " here" : next.HasValue ? ActionClock.Countdown(next.Value - now) : "Friends", waiting > 0);

                var (ribbon, word, calls) = game.ShowNews();
                Tell(show, home.ShowOpen, ribbon, word, calls);

                var coins = home.CrownCoinsWaiting;
                // (a baby that is here has a card of its own over the family)
                var nest = home.BabyIsHere ? null : home.Nest;
                var crowned = false;
                foreach (var companion in home.Companions)
                    crowned |= home.HasCrown(companion.Slot);
                Tell(babies, home.Nest != null || crowned || home.CrownCoins > 0, coins > 0 ? "CrownCoin" : nest != null ? NestArt(nest.Baby.Breed) : "CrownCoin",
                    coins > 0 ? "+" + coins : nest == null ? Number(home.CrownCoins) : ActionClock.Countdown(home.BabyComesAt.Value - now), coins > 0);

                // Those there are share the row.
                var shown = Array.FindAll(corners, corner => corner.Button.gameObject.activeSelf);
                root.gameObject.SetActive(shown.Length > 0);
                var width = (StackWidth - (shown.Length - 1) * Between) / Mathf.Max(1, shown.Length);
                for (var i = 0; i < shown.Length; i++)
                    PlaceFromTop((RectTransform)shown[i].Button.transform, 0, 0, 0, Height, i * (width + Between), -i * (width + Between) - width);
                return shown.Length > 0;
            }

            private static void Tell(Corner corner, bool open, string art, string word, bool calls)
            {
                corner.Button.gameObject.SetActive(open);
                corner.Calls = open && calls;
                SetArt(corner.Art, art);
                corner.Word.text = word;
                corner.Word.gameObject.SetActive(calls);
                corner.Name.enabled = !calls;
                corner.Ground.color = WithAlpha(Honey, calls ? 1 : 0);
                corner.Dot.SetActive(calls);
            }

            public void Place(float top) => PlaceFromTop(root, 0, 1, top, top + Height);

            public void Tick(float now)
            {
                if (!root.gameObject.activeInHierarchy)
                    return;
                if (now >= nextAt)
                    Show();
                // What waits wiggles now and then.
                var beat = now % 2.8f;
                foreach (var corner in corners)
                    corner.Art.rectTransform.localRotation = Quaternion.Euler(0, 0, corner.Calls && beat < 0.6f ? 8 * Mathf.Sin(beat / 0.6f * Mathf.PI * 4) : 0);
            }

            private void OpenJar()
            {
                var home = game.household;
                if (home.HeartJar.InJar > 0)
                    game.ShowHearts(false);
                else if (home.HeartsFullAt is DateTimeOffset full)
                    game.ShowTopHint("The jar is full in " + ActionClock.Countdown(full - home.Now) + ".", "HeartJar", 4);
            }

            private void OpenGate()
            {
                if (game.WaitingAtGate > 0)
                    game.MeetVisitor(0);
                else
                    game.ShowFriends();
            }

            private void OpenFamily()
            {
                if (game.household.CrownCoinsWaiting > 0)
                    game.CollectCoins();
                else
                    game.ShowFamily();
            }
        }
    }
}
