using System;
using BAIby.Simulation;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    public sealed partial class NurseryPreview
    {
        private StackBlocksPanel blocks;

        private void OpenBlocks()
        {
            if (!session.State.CanWalk)
                return;

            // An upset or sick walker turns the blocks down at once, before the child builds anything.
            if (CareConsequences.RefusesPlay(session.State.Care) || CareConsequences.FeelsTooPoorly(session.State.Care))
            {
                Care(CareAction.StackBlocks);
                return;
            }

            blocks.ResetTower();
            ShowPanel(NurseryPanel.Blocks);
        }

        private void CompleteBlocks()
        {
            if (activePanel == NurseryPanel.Blocks)
                Care(CareAction.StackBlocks);
        }

        private sealed class StackBlocksPanel
        {
            private static readonly string[] Sizes = { "Large", "Medium", "Small" };
            private static readonly float[] Widths = { 252, 178, 104 };
            private const float LayerHeight = 46;
            private static readonly Color[] BlockColors = { Azure, Honey, Berry };
            private const float Height = 494;

            private readonly RectTransform[] layers = new RectTransform[Sizes.Length];
            private readonly Button[] choices = new Button[Sizes.Length];
            private readonly Button finish;
            private int nextLayer;

            public GameObject Root { get; }
            public Text Feedback { get; }
            public Button FirstBlock => choices[0];

            public StackBlocksPanel(RectTransform content, Action close, Action complete)
            {
                Root = content.parent.gameObject;
                SheetTitle("Blocks Heading", content, "Stack blocks", "Cancel blocks", close);
                Feedback = SheetNote("Blocks Feedback", content, 76, 112);

                var mat = Box("Tower mat", content, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(mat, 0, 1, 122, 298);
                SoftShapes.Radius(Surface(mat, Mist), Px(20));
                var bottomAnchor = new Vector2(0.5f, 0);
                var platform = Surface(Box("Tower platform", mat, bottomAnchor, bottomAnchor,
                    new Vector2(-180, 14), new Vector2(180, 30)), Divider);
                SoftShapes.Pill(platform);
                Edge(platform, 2);
                for (var index = 0; index < Sizes.Length; index++)
                {
                    var block = index;
                    var width = Widths[block];
                    var bottom = 28 + block * (LayerHeight - 5);
                    layers[block] = Box($"{Sizes[block]} tower layer", mat, bottomAnchor, bottomAnchor,
                        new Vector2(-width / 2, bottom), new Vector2(width / 2, bottom + LayerHeight));
                    var layer = Surface(layers[block], BlockColors[block]);
                    SoftShapes.Radius(layer, 14);
                    Edge(layer);

                    choices[block] = ActionButton($"{Sizes[block]} block", content, 0, 1, 0, 0, () => PlaceBlock(block),
                        BlockColors[block], Ink);
                    PlaceFromTop((RectTransform)choices[block].transform, block / 3f, (block + 1) / 3f, 312, 396,
                        block == 0 ? 3 : 7, block == 2 ? 3 : 7);
                    choices[block].GetComponentInChildren<Text>().text = Sizes[block];
                }

                finish = ActionButton("Done", content, 0, 1, 0, 0, () =>
                {
                    if (nextLayer == Sizes.Length)
                        complete();
                }, Fern, Ink);
                PlaceFromTop((RectTransform)finish.transform, 0, 1, 410, 494, 3, 3);
                finish.name = "Finish blocks";
                SetSheetHeight(content, Height);
                ResetTower();
                Root.SetActive(false);
            }

            public void ResetTower()
            {
                nextLayer = 0;
                for (var index = 0; index < layers.Length; index++)
                {
                    layers[index].gameObject.SetActive(false);
                    choices[index].interactable = true;
                }

                finish.interactable = false;
                Feedback.text = "Start with the largest block.";
            }

            private void PlaceBlock(int index)
            {
                if (nextLayer == Sizes.Length)
                    return;
                if (index != nextLayer)
                {
                    Feedback.text = $"Try the {Sizes[nextLayer].ToLowerInvariant()} block next.";
                    return;
                }

                layers[index].gameObject.SetActive(true);
                choices[index].interactable = false;
                nextLayer++;
                finish.interactable = nextLayer == Sizes.Length;
                if (finish.interactable)
                {
                    Feedback.text = "Your tower is ready. Tap Done to finish.";
                    finish.Select();
                }
                else
                {
                    Feedback.text = $"Now add the {Sizes[nextLayer].ToLowerInvariant()} block.";
                    choices[nextLayer].Select();
                }
            }
        }
    }
}
