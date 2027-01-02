using System;
using BAIby.Application;
using BAIby.Simulation;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // What else there is at home, as round pictures at the side of Home (docs/interface-style.md): the heart jar, the garden gate,
    // the Ribbon Show and the family page. Only while something waits there it is yellow, with a word about it, and a tap goes
    // straight to that.
    public sealed partial class NurseryPreview
    {
        private sealed class HomeCorners
        {
            private const float Size = 92, Step = Size + 22;

            private sealed class Corner
            {
                public Button Button;
                public Image Ground;
                public Image Art;
                public Text Word;
                public GameObject Pin;
                public bool Calls;
            }

            private readonly NurseryPreview game;
            private readonly RectTransform root;
            private readonly Corner[] corners;
            private readonly Corner jar, gate, show, babies;
            private float nextAt;

            public HomeCorners(NurseryPreview game, RectTransform parent)
            {
                this.game = game;
                root = Box("Home corners", parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                jar = Make("Hearts", "HeartJar", OpenJar);
                gate = Make("Gate", "Gate", OpenGate);
                show = Make("Show", "RibbonGold", game.ShowRibbonShow);
                babies = Make("Family", "Nest", OpenFamily);
                corners = new[] { jar, gate, show, babies };
            }

            private Corner Make(string name, string art, Action tap)
            {
                var button = ActionButton("Corner " + name, root, 0, 1, 0, 0, tap, Paper, Ink);
                SoftShapes.Disc(button.image);
                button.gameObject.AddComponent<PressBounce>();
                button.GetComponentInChildren<Text>().enabled = false;
                var pin = Box("Pin", button.transform, Vector2.one, Vector2.one, Vector2.zero, Vector2.zero);
                var ground = Surface(pin, Berry);
                SoftShapes.Pill(ground);
                Edge(ground, 2);
                var word = Label("Word", pin, "", 23, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                word.horizontalOverflow = HorizontalWrapMode.Overflow;
                var corner = new Corner { Button = button, Ground = button.image, Word = word, Pin = pin.gameObject, Art = ArtAt("Art", button.transform, art, new Vector2(0.5f, 0.5f), new Vector2(0, 1), 66) };
                pin.SetAsLastSibling();
                return corner;
            }

            // False while there is nothing but babies at home.
            public bool Show()
            {
                nextAt = Time.unscaledTime + 1;
                game.LetVisitorsIn();
                var home = game.household;

                var hearts = home.HeartJar;
                Tell(jar, home.HeartsFullAt.HasValue, "HeartJar", "Full", hearts.IsFull);

                var waiting = game.WaitingAtGate;
                Tell(gate, home.GateOpen, "Gate", waiting.ToString(), waiting > 0);

                var (ribbon, word, calls) = game.ShowNews();
                Tell(show, home.ShowOpen, ribbon, word, calls);

                var coins = home.CrownCoinsWaiting;
                // (a baby that is here has a card of its own over the family)
                var nest = home.BabyIsHere ? null : home.Nest;
                var crowned = false;
                foreach (var companion in home.Companions)
                    crowned |= home.HasCrown(companion.Slot);
                Tell(babies, home.Nest != null || crowned || home.CrownCoins > 0, coins > 0 ? "CrownCoin" : nest != null ? NestArt(nest.Baby.Breed) : "CrownCoin",
                    "+" + coins, coins > 0);

                // One under the other, those there are.
                var at = 0;
                foreach (var corner in corners)
                    if (corner.Button.gameObject.activeSelf)
                        PlaceFromTop((RectTransform)corner.Button.transform, 1, 1, at * Step, at++ * Step + Size, -Size, 0);
                root.gameObject.SetActive(at > 0);
                return at > 0;
            }

            private static void Tell(Corner corner, bool open, string art, string word, bool calls)
            {
                corner.Button.gameObject.SetActive(open);
                corner.Calls = open && calls;
                SetArt(corner.Art, art);
                corner.Ground.color = calls ? Honey : Paper;
                corner.Pin.SetActive(calls);
                corner.Word.text = word;
                var wide = Mathf.Max(38, TextWidth(corner.Word) + 20);
                var pin = (RectTransform)corner.Pin.transform;
                pin.offsetMin = new Vector2(10 - wide, -26);
                pin.offsetMax = new Vector2(10, 12);
            }

            public void Place(float top) => PlaceFromTop(root, 0, 1, top, top + corners.Length * Step);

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
