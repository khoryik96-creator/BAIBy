using System;
using BAIby.Application;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    public sealed partial class NurseryPreview
    {
        private GatePanel gate;
        private Action afterGate;
        private readonly System.Random gateRandom = BAIby.Character.Dice.New();
        // One gate for the whole session, so each opening draws a number different from the last one shown.
        private ParentalGate parentalGate;

        // Where the question was asked: its cross goes back there.
        private Action gateBack;

        // Every purchase, restore and external link opens behind this gate, as Apple's Kids category asks.
        // Each opening draws a new number; cancelling goes back to where it was asked.
        private void RequestGate(Action passed)
        {
            if (household == null || passed == null)
                return;

            afterGate = passed;
            gateBack = BackHere();
            view = HouseholdView.Gate;
            ApplyHouseholdView();
            if (parentalGate == null)
                parentalGate = new ParentalGate(gateRandom.Next);
            else
                parentalGate.Next();
            gate.Open(parentalGate);
        }

        private void SubmitGate()
        {
            if (!gate.Check())
                return;

            var passed = afterGate;
            afterGate = gateBack = null;
            passed?.Invoke();
        }

        private void CancelGate()
        {
            var back = gateBack ?? ShowHome;
            afterGate = gateBack = null;
            back();
        }

        // Going back to a sheet over a pet's room: a little moment waits until the room is opened again.
        private bool momentsWait;

        // The way back to the page or room on screen now; a pet's Tricks sheet opens again over its room.
        private Action BackHere()
        {
            var here = view;
            var tricks = view == HouseholdView.PetRoom && petPanel == PetPanel.Tricks;
            return () =>
            {
                momentsWait = tricks;
                try
                {
                    ReturnTo(here);
                }
                finally
                {
                    momentsWait = false;
                }

                if (tricks && view == HouseholdView.PetRoom && petPanel == PetPanel.Care)
                    OpenTricks();
            };
        }

        private sealed class GatePanel
        {
            public const float Height = 412;

            private readonly Text prompt;
            private readonly InputField answer;
            private ParentalGate challenge;

            public GameObject Root { get; }
            public Text Feedback { get; }

            public GatePanel(RectTransform content, Action cancel, Action submit)
            {
                Root = content.parent.gameObject;
                SheetTitle("Gate Heading", content, "For grown-ups", "Gate cancel", cancel);
                SheetNote("Gate Instructions", content, 80, 116).text = "Type this number using digits.";
                prompt = Label("Gate Prompt", content, "", 40, FernDeep, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero,
                    FontStyle.Bold);
                FitText(prompt, 26, 40);
                PlaceFromTop(prompt.rectTransform, 0, 1, 120, 176, 4, 4);

                var field = Box("Gate Answer", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(field, 0, 1, 186, 266, 3, 3);
                answer = field.gameObject.AddComponent<InputField>();
                answer.targetGraphic = TextField(field);
                answer.characterLimit = 4;
                answer.contentType = InputField.ContentType.IntegerNumber;
                answer.lineType = InputField.LineType.SingleLine;
                answer.textComponent = Label("Gate Entered", field, "", 34, Ink, TextAnchor.MiddleLeft,
                    new Vector2(26, 0), Vector2.one, new Vector2(-26, 0), FontStyle.Bold);
                answer.placeholder = Label("Gate Placeholder", field, "Number", 34, Secondary,
                    TextAnchor.MiddleLeft, new Vector2(26, 0), Vector2.one, new Vector2(-26, 0));

                var proceed = ActionButton("Gate continue", content, 0, 1, 0, 0, submit, Fern, Ink);
                proceed.GetComponentInChildren<Text>().text = "Continue";
                PlaceFromTop((RectTransform)proceed.transform, 0, 1, 282, 366, 3, 3);
                Feedback = SheetNote("Gate Feedback", content, 378, Height);
                SetSheetHeight(content, Height);
                Root.SetActive(false);
            }

            public void Open(ParentalGate next)
            {
                challenge = next ?? throw new ArgumentNullException(nameof(next));
                prompt.text = challenge.Prompt;
                answer.text = string.Empty;
                Feedback.text = string.Empty;
                answer.Select();
            }

            // A wrong answer draws a different number and gives no hint about the old one.
            public bool Check()
            {
                if (challenge != null && challenge.Check(answer.text))
                    return true;

                challenge?.Next();
                prompt.text = challenge?.Prompt ?? string.Empty;
                answer.text = string.Empty;
                Feedback.text = "That isn't it. Here's a new number to try.";
                return false;
            }
        }
    }
}
