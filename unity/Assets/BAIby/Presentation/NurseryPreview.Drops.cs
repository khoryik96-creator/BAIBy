using System;
using BAIby.Application;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // Presents (Drops): every two to four hours the little one leaves a present in its room, bobbing until it is tapped:
    // 1 to 5 stars. Seven days in a row with every bar at 75% or more can bring a rare golden present: 30 stars or, for a
    // pet, now and then a colour palette for its coat (Style). Shown in the nursery and in a pet's room.
    public sealed partial class NurseryPreview
    {
        private static readonly Color PresentBox = new Color(0.93f, 0.52f, 0.6f);
        private static readonly Color PresentRibbon = new Color(1f, 0.93f, 0.62f);
        private static readonly Color RareBox = new Color(0.96f, 0.76f, 0.26f);
        private Button present;
        private Image presentBox;
        private float presentCheckIn;
        private int presentSlot = -1;

        // The companion whose room is on screen (-1 when no room is).
        private int RoomSlot()
        {
            if (household == null)
                return -1;
            if (view == HouseholdView.PetRoom)
                return petPanel == PetPanel.Care ? petSlot : -1;
            if (view == HouseholdView.Nursery && session?.State != null && activePanel == NurseryPanel.Care)
                return household.Active?.Slot ?? -1;
            return -1;
        }

        private void BuildPresent()
        {
            var rect = Box("Present", safeArea, new Vector2(0.13f, 0.5f), new Vector2(0.13f, 0.5f),
                new Vector2(-Px(30), -Px(28)), new Vector2(Px(30), Px(28)));
            presentBox = Surface(rect, PresentBox);
            presentBox.raycastTarget = true; // Surface images ignore taps; the present must catch them
            SoftShapes.Radius(presentBox, Px(10));
            present = rect.gameObject.AddComponent<Button>();
            present.targetGraphic = presentBox;
            present.onClick.AddListener(OpenPresent);
            var across = Box("Ribbon across", rect, new Vector2(0, 0.42f), new Vector2(1, 0.58f), Vector2.zero, Vector2.zero);
            Surface(across, PresentRibbon).raycastTarget = false;
            var down = Box("Ribbon down", rect, new Vector2(0.42f, 0), new Vector2(0.58f, 1), Vector2.zero, Vector2.zero);
            Surface(down, PresentRibbon).raycastTarget = false;
            var bow = Box("Bow", rect, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-Px(14), -Px(4)), new Vector2(Px(14), Px(18)));
            var bowImage = Surface(bow, PresentRibbon);
            bowImage.sprite = Icon("Heart");
            bowImage.preserveAspect = true;
            bowImage.raycastTarget = false;
            present.gameObject.SetActive(false);
        }

        // Each frame: bob the present; every few seconds, note today's bars and check whether a present is waiting.
        private void UpdatePresent()
        {
            if (safeArea == null)
                return;
            if (present == null)
                BuildPresent();

            presentCheckIn -= Time.unscaledDeltaTime;
            var slot = RoomSlot();
            if (slot != presentSlot)
            {
                presentSlot = slot;
                presentCheckIn = 0;
            }

            if (presentCheckIn <= 0)
            {
                presentCheckIn = 5;
                var shown = false;
                var rare = false;
                if (slot >= 0)
                {
                    try
                    {
                        household.NoteDropDay(slot);
                        shown = household.DropReady(slot, out rare);
                    }
                    catch (Exception error)
                    {
                        Debug.LogWarning("The present couldn't be checked: " + error.Message);
                    }
                }

                if (shown && !present.gameObject.activeSelf)
                    present.transform.SetAsLastSibling(); // above the room's own layers, so a tap reaches it
                present.gameObject.SetActive(shown);
                presentBox.color = rare ? RareBox : PresentBox;
            }

            if (present.gameObject.activeSelf)
            {
                var t = Time.unscaledTime;
                var rect = (RectTransform)present.transform;
                rect.anchoredPosition = new Vector2(0, Mathf.Abs(Mathf.Sin(t * 2.4f)) * Px(10));
                rect.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 1.7f) * 6);
            }
        }

        private void OpenPresent()
        {
            var slot = RoomSlot();
            if (slot < 0)
                return;
            var name = FindCompanion(slot)?.Name ?? "Your little one";
            (DropKind Kind, int Stars, PetCoat Palette) found;
            try
            {
                found = household.CollectDrop(slot);
            }
            catch (Exception error)
            {
                ReportFailure(error, "The present couldn't be saved. Please try again.");
                return;
            }

            present.gameObject.SetActive(false);
            presentCheckIn = 5;
            if (found.Kind != DropKind.None)
                Sfx("present");
            switch (found.Kind)
            {
                case DropKind.Stars:
                    FloatHearts(Math.Max(3, found.Stars), "Star");
                    ShowTopHint($"{name} left you a present: {found.Stars} {(found.Stars == 1 ? "star" : "stars")}!", "Star", 4);
                    break;
                case DropKind.RareStars:
                    FloatHearts(10, "Star");
                    ShowTopHint($"A rare golden present from {name}: {found.Stars} stars! A whole week of great care.", "Star", 6);
                    break;
                case DropKind.Palette:
                    FloatHearts(10, "Star");
                    ShowTopHint($"A rare golden present from {name}: the {Drops.PaletteName(found.Palette)} colour palette! " +
                        "Try it on in Style.", "Star", 7);
                    break;
                default:
                    return;
            }

            ShowProgressNews();
        }
    }
}
