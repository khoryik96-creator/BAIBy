using System;
using System.Collections.Generic;
using BAIby.Application;
using BAIby.Simulation;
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
        private Button present;
        private Image presentBox;
        private Image presentBadge;
        // The whole present (box and hello badge), faded together while it is over the pet.
        private CanvasGroup presentFade;
        // The present on the floor is today's hello gift (VisitGifts) rather than an everyday present.
        private bool presentIsHello;
        private float presentCheckIn;
        private int presentSlot = -1;
        // In a pet's room the present sits on the floor beside the pet (which trots over to it, as if it had just
        // brought it); this is that spot on screen, or null for its place at the side of the room (PresentAside).
        private Vector2? presentSpot;
        private bool presentWantsPet;
        private readonly List<Rect> presentProps = new List<Rect>(); // the machines' screen rects, kept off
        // "+5" and a star that spring up from an opened present and float away: the reward without a sentence.
        private readonly System.Collections.Generic.List<(RectTransform Rect, CanvasGroup Fade, float Born)> giftPops =
            new System.Collections.Generic.List<(RectTransform, CanvasGroup, float)>();

        // The companion whose room is on screen (-1 when no room is, when it is out, or while a friend of its is there).
        private int RoomSlot()
        {
            if (household == null)
                return -1;
            if (view == HouseholdView.PetRoom)
                return petPanel == PetPanel.Care && !PetIsOut(petSlot) && !visit.Here ? petSlot : -1;
            if (view == HouseholdView.Nursery && session?.State != null && activePanel == NurseryPanel.Care)
                return household.Active?.Slot ?? -1;
            return -1;
        }

        private void BuildPresent()
        {
            var rect = Box("Present", safeArea, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-Px(31), -Px(31)), new Vector2(Px(31), Px(31)));
            // The drawn present (PresentEveryday or PresentRare); the hello gift is the everyday box with a paw badge.
            presentBox = rect.gameObject.AddComponent<Image>();
            presentBox.sprite = Icon("PresentEveryday");
            presentBox.preserveAspect = true;
            presentBox.raycastTarget = true;
            presentFade = rect.gameObject.AddComponent<CanvasGroup>();
            present = rect.gameObject.AddComponent<Button>();
            present.targetGraphic = presentBox;
            present.transition = Selectable.Transition.None;
            present.onClick.AddListener(OpenPresent);
            var badge = Box("Paw badge", rect, new Vector2(1, 1), new Vector2(1, 1), new Vector2(-Px(20), -Px(16)), new Vector2(Px(4), Px(8)));
            presentBadge = Surface(badge, Azure);
            SoftShapes.Disc(presentBadge);
            Edge(presentBadge);
            var paw = Box("Paw", badge, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(-Px(8), -Px(8)), new Vector2(Px(8), Px(8)));
            var pawIcon = Surface(paw, Ink);
            pawIcon.sprite = Icon("Paw");
            pawIcon.preserveAspect = true;
            pawIcon.raycastTarget = false;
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
                presentSpot = null;
                present.gameObject.SetActive(false);
            }

            UpdateGiftPops();
            UpdateStampCard();

            if (presentCheckIn <= 0)
            {
                presentCheckIn = 5;
                var shown = false;
                var rare = false;
                var hello = false;
                if (slot >= 0)
                {
                    try
                    {
                        // The day's first visit finds a hello gift first; the everyday present waits its turn.
                        hello = household.VisitGiftReady;
                        household.NoteDropDay(slot);
                        shown = hello || household.DropReady(slot, out rare);
                    }
                    catch (Exception error)
                    {
                        Debug.LogWarning("The present couldn't be checked: " + error.Message);
                    }
                }

                if (shown && !present.gameObject.activeSelf)
                {
                    present.transform.SetAsLastSibling(); // above the room's own layers, so a tap reaches it
                    PlacePresent();
                }

                present.gameObject.SetActive(shown);
                presentIsHello = hello;
                presentBox.sprite = Icon(rare && !hello ? "PresentRare" : "PresentEveryday");
                presentBadge.gameObject.SetActive(hello);
            }

            if (present.gameObject.activeSelf)
            {
                // Found while the pet's drawing was still loading: it goes beside the pet once the pet is there.
                if (presentWantsPet && petStage != null && petStage.TryGetBodyScreenRect(out _))
                    PlacePresent();
                var t = Time.unscaledTime;
                var rect = (RectTransform)present.transform;
                var hop = new Vector2(0, Mathf.Abs(Mathf.Sin(t * 2.4f)) * Px(10));
                KeepPresentBesidePet();
                rect.anchoredPosition = HintLocal(presentSpot ?? PresentAside()) + hop;
                rect.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 1.7f) * 6);
            }
        }

        // Where a newly found present goes: in a pet's room, on the floor on the far side of the pet, and the pet trots
        // over to it; anywhere else (and for a fish, whose present floats outside its tank) at the side of the room.
        // The pet walks about, so the present slides aside whenever the pet would stand on it.
        private void KeepPresentBesidePet()
        {
            if (!presentSpot.HasValue || petStage == null || !petStage.TryGetBodyScreenRect(out var pet))
                return;
            petStage.PropScreenRects(presentProps);
            var spot = presentSpot.Value;
            // The room moves up and down with its sheet, and the present stays on its floor.
            spot.y = PresentFloor(pet);
            var clear = PresentClear(pet);
            var gap = spot.x - pet.center.x;
            if (Mathf.Abs(gap) < clear || OnProp(spot.x, spot.y))
            {
                // Aside to the nearer free side of the pet, or the other side when that one is off the floor or on a machine.
                // It only crosses to the far side when that side has room, so it never slides through the pet for nothing.
                // (a pixel past the distance it keeps, so it settles there rather than rounding back inside it)
                // With room on neither side it stays off the machines, and is see-through while the pet is over it.
                var side = gap >= 0 ? 1 : -1;
                var target = pet.center.x + side * (clear + 1);
                if (!PresentFits(target, spot.y, pet))
                {
                    var other = pet.center.x - side * (clear + 1);
                    target = PresentFits(other, spot.y, pet) ? other
                        : OnProp(spot.x, spot.y) ? SpotOffMachines(spot.y, side) ?? spot.x : spot.x;
                }

                spot.x = Mathf.MoveTowards(spot.x, target, ScreenPx(240) * Time.unscaledDeltaTime);
            }

            presentSpot = spot;

            // Whatever is left over (the pet passing right by, a big pet on a narrow screen): the box goes see-through
            // while it is over the pet, so it never hides the pet.
            var half = ScreenPx(30);
            var box = new Rect(spot.x - half, spot.y - half, half * 2, half * 2);
            var body = Rect.MinMaxRect(pet.xMin + pet.width * 0.15f, pet.yMin, pet.xMax - pet.width * 0.15f, pet.yMax - pet.height * 0.1f);
            presentFade.alpha = Mathf.MoveTowards(presentFade.alpha, box.Overlaps(body) ? 0.45f : 1f, Time.unscaledDeltaTime * 4f);
        }

        // How high on screen a present's middle is while it stands on the floor by the pet's feet.
        private float PresentFloor(Rect pet) => Mathf.Clamp((petStage.TryGetFloorScreenY(out var floor) ? floor : pet.yMin) + ScreenPx(33),
            Screen.height * 0.34f, Screen.height * 0.78f);

        // Where it goes with no pet to stand by: at the left of the room. By a baby it stands on the floor, a little nearer
        // than the baby's feet and above the sheet, or beside the sheet where a wide window shows the floor there; by a fish it
        // floats outside the tank.
        private Vector2 PresentAside()
        {
            var x = Screen.width * 0.13f;
            if (view == HouseholdView.PetRoom || !nursery.TryGetBabyScreenRect(out var baby))
                return new Vector2(x, Screen.height * 0.5f);
            var unit = safeArea.lossyScale.x * Px(1);
            var floor = baby.yMin + 26 * unit;
            return stageSide >= 64 * unit ? new Vector2(Mathf.Min(x, stageSide / 2), floor)
                : new Vector2(x, Mathf.Max(floor, stageBottom + 30 * unit));
        }

        // How far from the pet's middle (its body, TryGetBodyScreenRect) the present stands so it is beside the pet, not on it.
        private static float PresentClear(Rect pet) => pet.width * 0.42f + ScreenPx(37);

        // The present's box at x, y would sit on a machine standing in the room (feeder, ball launcher).
        private bool OnProp(float x, float y)
        {
            var half = ScreenPx(33);
            var box = new Rect(x - half, y - half, half * 2, half * 2);
            foreach (var prop in presentProps)
                if (box.Overlaps(prop))
                    return true;
            return false;
        }

        // The first spot along the floor on that side of the room (1 the right, -1 the left) that is clear of the machines.
        private float? SpotOffMachines(float y, int side)
        {
            foreach (var at in PresentSpots)
            {
                var x = Screen.width * (side > 0 ? at : 1 - at);
                if (!OnProp(x, y))
                    return x;
            }

            return null;
        }

        // On the floor, clear of the pet and of the machines.
        private bool PresentFits(float x, float y, Rect pet) =>
            x >= Screen.width * 0.1f && x <= Screen.width * 0.9f && Mathf.Abs(x - pet.center.x) >= PresentClear(pet) && !OnProp(x, y);

        private void PlacePresent()
        {
            presentSpot = null;
            presentFade.alpha = 1;
            var state = view == HouseholdView.PetRoom ? FindCompanion(petSlot)?.PetState : null;
            presentWantsPet = state != null && state.Species != Species.Fish;
            if (state != null && state.Species != Species.Fish && petStage != null && petStage.TryGetBodyScreenRect(out var pet))
            {
                var y = PresentFloor(pet);
                // On the far side of the pet, at the first spot along the floor that is clear of the pet and the machines.
                petStage.PropScreenRects(presentProps);
                var far = pet.center.x < Screen.width * 0.5f ? 1 : -1;
                var x = far > 0 ? Screen.width * 0.74f : Screen.width * 0.26f;
                var found = false;
                foreach (var side in new[] { far, -far })
                {
                    foreach (var at in PresentSpots)
                    {
                        var candidate = side > 0 ? Screen.width * at : Screen.width * (1 - at);
                        if (PresentFits(candidate, y, pet))
                        {
                            x = candidate;
                            found = true;
                            break;
                        }
                    }

                    if (found)
                        break;
                }

                // No spot clear of both: at least off the machines, near the pet (it goes see-through while over the pet).
                if (!found)
                    x = SpotOffMachines(y, far) ?? x;

                presentSpot = new Vector2(x, y);
                presentWantsPet = false;
                // It trots up and stops beside the box, not on it: just outside the distance the box keeps from the pet as
                // it will be when it gets there (walking, it shows its side, which is longer), so the box does not slide
                // away and lead it on a chase.
                var beside = x > pet.center.x ? -1 : 1;
                var keep = PresentClear(pet);
                if (petStage.TryGetSideBodyWidth(out var sideWidth))
                    keep = Mathf.Max(keep, PresentClear(new Rect(0, 0, sideWidth, pet.height)));
                petStage.WalkToward(new Vector2(x + beside * (keep + ScreenPx(8)), y));
            }
        }

        // Where along the floor a present may go on the pet's right, as fractions of the screen's width (mirrored for the
        // left), the usual spot first.
        private static readonly float[] PresentSpots = { 0.74f, 0.66f, 0.82f, 0.58f, 0.88f };

        private void ShowGiftPop(int stars)
        {
            var from = LocalOf((RectTransform)present.transform);
            // A pill with a big star and the amount, so it reads at a glance over any room.
            const float lead = 72;
            var rect = Box("Gift pop", safeArea, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var pill = Surface(rect, Paper);
            SoftShapes.Pill(pill);
            Edge(pill);
            ArtAt("Star", rect, "Star", new Vector2(0, 0.5f), new Vector2(41, 1), 50);
            var amount = Label("Amount", rect, "+" + stars, 46, Ink, TextAnchor.MiddleLeft, new Vector2(lead, 0), Vector2.one,
                Vector2.zero, FontStyle.Bold);
            amount.horizontalOverflow = HorizontalWrapMode.Overflow;
            rect.sizeDelta = new Vector2(lead + TextWidth(amount) + 26, 68);
            rect.anchoredPosition = from + new Vector2(0, 50);
            var fade = rect.gameObject.AddComponent<CanvasGroup>();
            fade.blocksRaycasts = false;
            fade.interactable = false;
            giftPops.Add((rect, fade, Time.unscaledTime));
        }

        private void UpdateGiftPops()
        {
            var now = Time.unscaledTime;
            for (var i = giftPops.Count - 1; i >= 0; i--)
            {
                var (rect, fade, born) = giftPops[i];
                var t = (now - born) / 1.6f;
                if (rect == null || t >= 1)
                {
                    if (rect != null)
                        Destroy(rect.gameObject);
                    giftPops.RemoveAt(i);
                    continue;
                }

                // Springs up with an overshoot, drifts upwards, and fades over the last third.
                var k = Mathf.Clamp01(t / 0.25f) - 1;
                rect.localScale = Vector3.one * Mathf.Max(0.01f, 1 + 2.7f * k * k * k + 1.7f * k * k);
                rect.anchoredPosition += new Vector2(0, 46 * Time.unscaledDeltaTime);
                fade.alpha = t < 0.66f ? 1 : 1 - (t - 0.66f) / 0.34f;

                rect.SetAsLastSibling();
            }
        }

        private void OpenPresent()
        {
            var slot = RoomSlot();
            if (slot < 0)
                return;
            if (presentIsHello)
            {
                OpenHelloGift();
                return;
            }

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

            if (found.Kind != DropKind.None)
            {
                Sfx("present");
                if (found.Stars > 0)
                    ShowGiftPop(found.Stars);
                // The pet is as pleased as you are: a happy hop and a heart.
                if (view == HouseholdView.PetRoom && petStage != null)
                {
                    petStage.Boop();
                    ShowEmote("Heart", null);
                }
            }

            present.gameObject.SetActive(false);
            presentSpot = null;
            presentCheckIn = 5;
            switch (found.Kind)
            {
                case DropKind.Stars:
                    FloatHearts(Math.Max(3, found.Stars), "Star");
                    break;
                case DropKind.RareStars:
                    FloatHearts(10, "Star");
                    ShowTopHint($"A golden present from {name}: a whole week of great care!", "Star", 4);
                    break;
                case DropKind.Palette:
                    FloatHearts(10, "Star");
                    ShowTopHint($"A golden present: the {Drops.PaletteName(found.Palette)} coat colours! Try them in Style.",
                        "Star", 6);
                    break;
                default:
                    return;
            }

            ShowProgressNews();
        }

        // --- Hello gifts (VisitGifts) ------------------------------------------------------------------------------

        private RectTransform stampCard;
        private CanvasGroup stampFade;
        private RectTransform stampNew;
        private float stampShown = -100;

        private void OpenHelloGift()
        {
            VisitGift gift;
            try
            {
                gift = household.OpenVisitGift();
            }
            catch (Exception error)
            {
                ReportFailure(error, "The gift couldn't be saved. Please try again.");
                return;
            }

            present.gameObject.SetActive(false);
            presentIsHello = false;
            presentSpot = null;
            presentCheckIn = 5;
            if (gift.Stars <= 0)
                return;
            Sfx("present");
            ShowGiftPop(gift.Stars);
            FloatHearts(gift.CardDone ? 10 : Math.Max(3, gift.Stars), "Star");
            if (view == HouseholdView.PetRoom && petStage != null)
            {
                petStage.Boop();
                ShowEmote("Heart", null);
            }
            else
                nursery?.Boop();

            ShowStampCard(gift.Stamp);
            ShowProgressNews();
        }

        // The paw-stamp card, without words: seven paws, the ones stamped in gold, the newest springing in, and a big
        // star in place of the seventh. It shows for a few seconds after a hello gift is opened.
        private void ShowStampCard(int stamp)
        {
            if (stampCard != null)
                Destroy(stampCard.gameObject);
            const float size = 50, gap = 9;
            var width = VisitGifts.CardSize * size + (VisitGifts.CardSize - 1) * gap + 34;
            stampCard = Box("Paw card", safeArea, new Vector2(0.5f, 0.72f), new Vector2(0.5f, 0.72f),
                new Vector2(-width / 2, -40), new Vector2(width / 2, 40));
            var pill = Surface(stampCard, Paper);
            SoftShapes.Pill(pill);
            Edge(pill);
            stampNew = null;
            for (var i = 1; i <= VisitGifts.CardSize; i++)
            {
                var x = -width / 2 + 17 + (i - 1) * (size + gap) + size / 2;
                var last = i == VisitGifts.CardSize;
                var stamped = i <= stamp;
                var spot = Box("Paw " + i, stampCard, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(x - size / 2, -size / 2), new Vector2(x + size / 2, size / 2));
                var disc = Surface(spot, stamped ? Honey : Cream);
                SoftShapes.Disc(disc);
                Edge(disc, 2);
                // Berry behind a yellow star, so the seventh stands out once it is stamped.
                if (last && stamped)
                    disc.color = Berry;
                ArtAt("Mark", spot, last ? "Star" : "Paw", new Vector2(0.5f, 0.5f), Vector2.zero, last ? 38 : 32).color =
                    new Color(1, 1, 1, stamped ? 1 : 0.35f);
                if (i == stamp)
                    stampNew = spot;
            }

            stampFade = stampCard.gameObject.AddComponent<CanvasGroup>();
            stampFade.blocksRaycasts = false;
            stampFade.interactable = false;
            stampShown = Time.unscaledTime;
        }

        private void UpdateStampCard()
        {
            if (stampCard == null)
                return;
            var t = Time.unscaledTime - stampShown;
            if (t > 3.6f || RoomSlot() < 0)
            {
                Destroy(stampCard.gameObject);
                stampCard = null;
                return;
            }

            stampCard.SetAsLastSibling();
            stampFade.alpha = Mathf.Clamp01(t / 0.2f) * (t < 3f ? 1 : 1 - (t - 3f) / 0.6f);
            if (stampNew != null)
            {
                // The new paw lands a moment after the card appears, with a bounce.
                var k = Mathf.Clamp01((t - 0.35f) / 0.3f);
                var bounce = k <= 0 ? 0 : 1 + Mathf.Sin(k * Mathf.PI) * 0.45f;
                stampNew.localScale = Vector3.one * Mathf.Max(0.01f, k <= 0 ? 0.01f : bounce);
            }
        }
    }
}
