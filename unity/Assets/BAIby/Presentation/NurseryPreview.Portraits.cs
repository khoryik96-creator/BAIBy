using System.Collections.Generic;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // The art handoff's breed designs (Resources/BAIby/PetPortraits, one awake portrait per premium breed in the coat it
    // was drawn in, the breed's default coat). Until each breed has its four drawn poses (docs/pet-art-spec.md), the
    // design shows where a single portrait is enough: Home's companion cards and the breed picker's preview. A pet in
    // another coat, and every pet in its room, keep the composed art.
    public sealed partial class NurseryPreview
    {
        private readonly Dictionary<PetBreed, Sprite> designPortraits = new Dictionary<PetBreed, Sprite>();
        private Image breedDesign;

        private Sprite DesignPortrait(PetBreed breed, PetCoat coat)
        {
            if (household == null || !household.PetCatalog.TryGet(breed, out var definition) || definition.DefaultCoat != coat)
                return null;
            if (!designPortraits.TryGetValue(breed, out var sprite))
            {
                sprite = Resources.Load<Sprite>("BAIby/PetPortraits/" + breed);
                designPortraits[breed] = sprite;
            }

            return sprite;
        }

        // On the breed page, a breed with a design shows it in the room in place of the composed preview.
        private void ShowBreedDesign(Sprite design)
        {
            if (breedDesign == null)
            {
                var rect = Box("Breed Design", safeArea, new Vector2(0.5f, 0.31f), new Vector2(0.5f, 0.31f), Vector2.zero, Vector2.zero);
                rect.pivot = new Vector2(0.5f, 0);
                rect.sizeDelta = new Vector2(330, 330);
                breedDesign = Surface(rect, Color.white);
                breedDesign.preserveAspect = true;
                breedDesign.raycastTarget = false;
                rect.SetAsFirstSibling();
            }

            breedDesign.sprite = design;
            breedDesign.gameObject.SetActive(design != null);
            petStage.SetShown(design == null);
        }

        private void HideBreedDesign()
        {
            if (breedDesign != null && breedDesign.gameObject.activeSelf)
                breedDesign.gameObject.SetActive(false);
        }
    }
}
