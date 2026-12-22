using System;
using BAIby.Simulation;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    public sealed partial class NurseryPreview
    {
        private Button newSoundNotice;
        private NewSoundPanel newSound;

        // A chip in the care sheet's heading, in place of today's goals, while a new sound waits.
        private Button BuildNewSoundNotice(RectTransform heading)
        {
            var notice = HeadingChip("A new sound", heading, OpenNewSound, Honey, "Bell", out var title);
            title.text = "A new sound";
            notice.gameObject.SetActive(false);
            return notice;
        }

        private void OpenNewSound()
        {
            if (!session.State.HasPendingNewSound)
                return;

            newSound.ResetScene();
            ShowPanel(NurseryPanel.NewSound);
            nursery.PlayNewSoundCue();
        }

        private void UpdateNewSoundNotice(bool pending)
        {
            newSoundNotice.gameObject.SetActive(pending);
        }

        // The new-sound moment keeps its title inside its own sheet.
        private sealed class NewSoundPanel
        {
            private const string Description = "A soft sound comes from the window. Your baby turns toward it and looks back at you.";
            private const float Height = 464;

            public GameObject Root { get; }
            public Button Comfort { get; }
            public Text Scene { get; }

            public NewSoundPanel(RectTransform content, Action defer, Action<CareAction> choose)
            {
                Root = content.parent.gameObject;
                SheetTitle("New Sound Heading", content, "A new sound", "Later", defer);
                ArtAt("New Sound Art", content, "Bell", new Vector2(0, 1), new Vector2(56, -148), 104);
                Scene = Label("New Sound Scene", content, Description, 27, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one,
                    Vector2.zero);
                FitText(Scene, 20, 27);
                PlaceFromTop(Scene.rectTransform, 0, 1, 88, 206, 126, 0);
                Comfort = ChoiceRow(content, "Comfort them", "Comfort +16  ·  Bond +2", "Teddy", 218, 112,
                    () => choose(CareAction.ComfortNewSound));
                ChoiceRow(content, "Explore together", "Bond +5  ·  Energy -6", "Bell", 344, 112,
                    () => choose(CareAction.ExploreNewSound));
                SetSheetHeight(content, Height);
                Root.SetActive(false);
            }

            public void ResetScene()
            {
                Scene.text = Description;
            }
        }
    }
}
