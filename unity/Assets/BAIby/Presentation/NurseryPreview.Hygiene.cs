using System;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    public sealed partial class NurseryPreview
    {
        private HygienePanel hygiene;

        // Wash up: a diaper change or a bath.
        private sealed class HygienePanel
        {
            private const float Height = 418;

            public GameObject Root { get; }
            public Button ChangeDiaper { get; }
            public Text Feedback { get; }

            public HygienePanel(RectTransform content, Action close, Action changeDiaper, Action bath)
            {
                Root = content.parent.gameObject;
                SheetTitle("Hygiene Heading", content, "Wash up", "Close hygiene", close);
                ChangeDiaper = ChoiceRow(content, "Change diaper", "All clean again. Wipe it, or a quick change", "Diaper", 92, 118,
                    changeDiaper);
                ChoiceRow(content, "Bath time", "Cleanliness +45  ·  Comfort +30  ·  Uses 8 Energy", "Tub", 226, 118, bath);
                Feedback = SheetNote("Hygiene Feedback", content, 354, Height);
                SetSheetHeight(content, Height);
                Root.SetActive(false);
            }
        }
    }
}
