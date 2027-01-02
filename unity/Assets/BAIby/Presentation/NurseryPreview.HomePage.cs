using System;
using System.Collections.Generic;
using BAIby.Application;
using BAIby.Simulation;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // Home (docs/interface-style.md): one of the family at a time, large and alive in its room. A swipe or a face below brings the
    // next one, a tap on it or its name goes in. First in the row of faces is the house: the big room with everyone in it. What
    // else there is at home stands at the side as round pictures, and turns yellow when it calls.
    public sealed partial class NurseryPreview
    {
        // Who is on Home; 0 until somebody was.
        private int homeSlot;

        // Those who can stand on Home: everyone awake, a pet on a trip too (its room is empty meanwhile).
        private List<HouseholdCompanion> HomeFamily()
        {
            var family = new List<HouseholdCompanion>();
            foreach (var companion in household.Companions)
                if (companion.IsReadable && !household.IsResting(companion.Slot))
                    family.Add(companion);
            return family;
        }

        private HouseholdCompanion HomeCompanion
        {
            get
            {
                if (household == null)
                    return null;
                var one = FindCompanion(homeSlot);
                return one != null && one.IsReadable && !household.IsResting(one.Slot) ? one : null;
            }
        }

        // Brings one of the family to Home. A baby is at home in its nursery, so that opens instead.
        private void BringHome(int slot)
        {
            var companion = FindCompanion(slot);
            if (companion == null || slot == homeSlot)
                return;
            if (companion.PetState == null)
            {
                OpenCompanion(slot);
                return;
            }

            homeSlot = slot;
            petStage.ResetState();
            petStage.ToMiddle();
            ApplyHouseholdView();
            petStage.PlayArrival();
            home.Show(household, PlaytestOn, DeveloperModeOn, false);
        }

        private void HomeStep(int step)
        {
            var family = HomeFamily();
            if (family.Count < 2)
                return;
            var at = family.FindIndex(one => one.Slot == homeSlot);
            BringHome(family[(at + step + family.Count) % family.Count].Slot);
        }

        // The pet on Home as it is now: asleep, poorly, happy, in its hat or crown.
        private void StageHomePet(HouseholdCompanion companion)
        {
            var state = household.PreviewPetState(companion.Slot) ?? companion.PetState;
            petStage.Show(ShownPet(state.Appearance), household.PetCatalog, state.Stage, IsSleepy(state) || IsPoorly(state), FurOf(companion.Slot));
            petStage.SetCrown(WearsCrown(companion.Slot));
            petStage.SetKnownTricks(household.KnownTricks(companion.Slot));
            petStage.SetMess(state.Species == Species.Rabbit ? ScatteredHay(state) : Cloudiness(state));
            petStage.SetTrust((int)state.BondTier);
            petStage.SetMood(PetMoodOf(state));
            petStage.SetCondition(state.Care?.Condition ?? CareCondition.Well, false);
            petStage.SetGrumpy(false);
            petStage.SetDrowsy(state.HasMeter(PetMeter.Energy) && state.Meter(PetMeter.Energy) < DrowsyEnergy);
            // (a sheet over its own room leaves the room as it is)
            if (PageShown(HouseholdView.Nursery))
                return;
            petStage.SetHelpers(false, false, false, false, 0, 0);
            petStage.SetHomeProps(0);
        }

        // The Big House with everyone in it; for a home without it the way there is behind the grown-up's number.
        private void OpenBigRoom()
        {
            if (household.HasBigHouse)
            {
                ShowBigHouse();
                return;
            }

            RequestGate(() =>
            {
                premiumPanel.Aim(ShopShelf.Rooms, null);
                ShowPremiumFrom(ShowHome);
            });
        }

        // A tap, or a swipe to either side, anywhere on the room.
        private sealed class SwipePad : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
        {
            public Action Tapped;
            public Action<int> Swiped;
            private Vector2 from;

            public void OnPointerDown(PointerEventData touch) => from = touch.position;

            public void OnPointerUp(PointerEventData touch)
            {
                var moved = touch.position - from;
                if (Mathf.Abs(moved.x) > ScreenPx(44) && Mathf.Abs(moved.x) > Mathf.Abs(moved.y))
                    Swiped(moved.x < 0 ? 1 : -1);
                else if (moved.magnitude < ScreenPx(14))
                    Tapped();
            }
        }

        private sealed class HomePanel
        {
            private const float TopPad = PageHead.Top;
            private const float ChipSize = StarChip.Size;
            // Under the row of chips at the top.
            public const float HeadBottom = TopPad + ChipSize + 14;
            private const float Edge = (720 - StackWidth) / 2;
            // From the bottom of the screen: the faces over the menu, and the name over them. The pet stands on top of that.
            private const float FaceSize = 96, FaceStep = 108;
            // The house stays where it is; the faces beside it slide.
            private const float Lead = FaceSize + Edge + 4;
            private const float FacesBottom = MenuBottom + MenuHeight + 24;
            private const float NameBottom = FacesBottom + FaceSize + 26, NameHeight = 78;
            private const float FloorBottom = NameBottom + NameHeight + 14;

            private readonly NurseryPreview game;
            private readonly Page page;
            private readonly RectTransform screen;
            private readonly RectTransform room;
            private readonly Button visit;
            private readonly Image mood;
            private readonly Text name, word;
            private readonly GameObject[] arrows = new GameObject[2];
            private readonly StarChip stars;
            private readonly Button fame;
            private readonly Text fameNumber;
            private readonly GameObject founder;
            private readonly NestCard nest;
            private readonly HomeTrip trip;
            private readonly HomeCorners corners;
            private readonly RectTransform row;
            private readonly Strip faces;
            private readonly Face house, adopt, full;
            private readonly List<Face> family = new List<Face>();

            public GameObject Root => page.Root;
            public Text Feedback => page.Feedback;
            // The part of the screen the pet has to itself: its floor is the lower edge.
            public RectTransform Room => room;

            // A round picture in the row: a pet's face, the house, or a place for one more.
            private sealed class Face
            {
                public int Slot;
                public Button Button;
                public FaceDisc Disc;
                public GameObject Ring;
                public GameObject Dot;
                public GameObject Badge;
                public Image BadgeArt;
                public GameObject Resting;
            }

            public HomePanel(NurseryPreview game, Page page)
            {
                this.game = game;
                this.page = page;
                page.OverRoom();
                screen = (RectTransform)page.Root.transform;

                room = Box("Home room", screen, Vector2.zero, Vector2.one, new Vector2(-400, FloorBottom), new Vector2(400, -HeadBottom));
                Surface(room, Color.clear).raycastTarget = true;
                var pad = room.gameObject.AddComponent<SwipePad>();
                pad.Tapped = Visit;
                pad.Swiped = game.HomeStep;

                for (var i = 0; i < 2; i++)
                {
                    var step = i == 0 ? -1 : 1;
                    var arrow = IconButton(i == 0 ? "Home previous" : "Home next", screen, "Back", () => game.HomeStep(step), Paper);
                    var rect = (RectTransform)arrow.transform;
                    rect.anchorMin = rect.anchorMax = new Vector2(i, 0);
                    rect.pivot = new Vector2(0.5f, 0.5f);
                    rect.sizeDelta = new Vector2(74, 74);
                    rect.anchoredPosition = new Vector2(i == 0 ? Edge + 20 : -Edge - 20, FloorBottom + 250);
                    if (i == 1)
                        arrow.transform.Find(arrow.name + " Icon").localRotation = Quaternion.Euler(0, 0, 180);
                    arrows[i] = arrow.gameObject;
                }

                // Household settings sit behind the parental gate; they hold Restore purchases.
                var head = Box("Home head", screen, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-StackWidth / 2, -HeadBottom), new Vector2(StackWidth / 2, 0));
                var grownUps = IconButton("Household settings", head, "Lock", () => game.RequestGate(game.ShowSettings), Paper);
                Place((RectTransform)grownUps.transform, Vector2.one, new Vector2(0, -TopPad), new Vector2(ChipSize, ChipSize));
                stars = new StarChip("Home progress", head, game.ShowGoals);
                fame = ActionButton("Home Fame", head, 0, 0, 0, 0, game.ShowFame, Paper, Ink);
                ArtAt("Home Fame Art", fame.transform, "Fame", new Vector2(0, 0.5f), new Vector2(44, 1), 56);
                fameNumber = fame.GetComponentInChildren<Text>();
                fameNumber.alignment = TextAnchor.MiddleLeft;
                fameNumber.horizontalOverflow = HorizontalWrapMode.Overflow;
                fameNumber.resizeTextForBestFit = false;
                fameNumber.fontSize = 36;
                fameNumber.rectTransform.offsetMin = new Vector2(80, 0);
                // The Founder pack's badge, for grown-ups who support the game.
                founder = ArtAt("Home founder badge", fame.transform, "Medal", new Vector2(1, 0), new Vector2(-4, 6), 50).gameObject;

                var under = Box("Home cards", screen, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-StackWidth / 2, -1200), new Vector2(StackWidth / 2, 0));
                nest = new NestCard(game, under);
                trip = new HomeTrip(game, under);
                corners = new HomeCorners(game, under);

                visit = ActionButton("Home visit", screen, 0.5f, 0.5f, 0, 0, Visit, Paper, Ink);
                SoftShapes.Pill(visit.image);
                mood = Surface(Box("Home mood dot", visit.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(26, -12), new Vector2(50, 12)), Fern);
                SoftShapes.Disc(mood);
                NurseryPreview.Edge(mood, 2);
                name = visit.GetComponentInChildren<Text>();
                name.alignment = TextAnchor.MiddleLeft;
                name.horizontalOverflow = HorizontalWrapMode.Overflow;
                name.resizeTextForBestFit = false;
                word = Label("Home mood", visit.transform, "", 28, Secondary, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                word.horizontalOverflow = HorizontalWrapMode.Overflow;
                IconAt("Home visit Arrow", visit.transform, "Back", Secondary, new Vector2(1, 0.5f), new Vector2(-36, 0), 28).transform.localRotation =
                    Quaternion.Euler(0, 0, 180);

                row = Box("Home faces", screen, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-StackWidth / 2, FacesBottom), new Vector2(StackWidth / 2, FacesBottom + FaceSize));
                faces = new Strip("Home family", Box("Home kin", row, Vector2.zero, Vector2.one, new Vector2(Lead, 0), Vector2.zero), 0, FaceSize, Edge, 720 - Lead);
                house = NewFace("Corner House", game.OpenBigRoom);
                house.Button.transform.SetParent(row, false);
                PlaceFromTop((RectTransform)house.Button.transform, 0, 0, 0, FaceSize, 0, -FaceSize);
                ArtAt("House Art", house.Disc.Ground.transform, "House", new Vector2(0.5f, 0.5f), new Vector2(0, 2), 74);
                adopt = NewFace("+ Adopt", game.StartAdoption);
                IconAt("Adopt Icon", adopt.Disc.Ground.transform, "Plus", Ink, new Vector2(0.5f, 0.5f), Vector2.zero, 44);
                // Every room taken: the way to more rooms, behind the gate.
                full = NewFace("More rooms", () => game.RequestGate(game.ShowMoreRooms));
                IconAt("More Icon", full.Disc.Ground.transform, "Plus", Secondary, new Vector2(0.5f, 0.5f), Vector2.zero, 44);
                Box("Home full", full.Button.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                Badge(full, "Lock");
            }

            private Face NewFace(string objectName, Action tap)
            {
                var button = ActionButton(objectName, faces.Cards, 0, 0, 0, 0, tap, Color.clear, Ink);
                button.GetComponentInChildren<Text>().enabled = false;
                button.gameObject.AddComponent<PressBounce>();
                var ring = Surface(Box(objectName + " Selection", button.transform, Vector2.zero, Vector2.one, new Vector2(-7, -7), new Vector2(7, 7)), Honey);
                SoftShapes.Disc(ring);
                NurseryPreview.Edge(ring, 2.5f);
                var face = new Face { Button = button, Ring = ring.gameObject };
                face.Disc = new FaceDisc(objectName + " Portrait", button.transform, new Vector2(0.5f, 0.5f), Vector2.zero, FaceSize, Paper);
                face.Dot = Surface(Box(objectName + " Calls", button.transform, Vector2.one, Vector2.one, new Vector2(-26, -26), new Vector2(4, 4)), Berry).gameObject;
                SoftShapes.Disc(face.Dot.GetComponent<Image>());
                NurseryPreview.Edge(face.Dot.transform, 2);
                var badge = Surface(Box(objectName + " Badge", button.transform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-38, -8), new Vector2(8, 38)), Paper);
                SoftShapes.Disc(badge);
                NurseryPreview.Edge(badge, 2);
                face.Badge = badge.gameObject;
                face.BadgeArt = ArtAt(objectName + " Badge Art", badge.transform, "Moon", new Vector2(0.5f, 0.5f), Vector2.zero, 34);
                face.Ring.SetActive(false);
                face.Dot.SetActive(false);
                face.Badge.SetActive(false);
                return face;
            }

            private static void Badge(Face face, string art)
            {
                face.Badge.SetActive(art != null);
                if (art != null)
                    SetArt(face.BadgeArt, art);
            }

            private void Visit()
            {
                if (game.HomeCompanion is HouseholdCompanion one)
                    game.OpenCompanion(one.Slot);
            }

            // Lays the page out for the household and returns what has the focus.
            public Button Show(HouseholdSession household, bool playtestOn, bool developerMode, bool fromTop = true)
            {
                Feedback.text = string.Empty;
                foreach (var face in family)
                {
                    face.Button.gameObject.SetActive(false);
                    face.Button.transform.SetParent(null, false);
                    UnityEngine.Object.Destroy(face.Button.gameObject);
                }

                family.Clear();
                var at = 0;
                void Put(Face face)
                {
                    face.Button.gameObject.SetActive(true);
                    PlaceFromTop((RectTransform)face.Button.transform, 0, 0, 0, FaceSize, at * FaceStep, -at * FaceStep - FaceSize);
                    at++;
                }

                // The big room comes first once there are pets to be in it.
                var housed = household.Companions.Count > 0;
                house.Button.gameObject.SetActive(housed);
                Badge(house, household.HasBigHouse ? null : "Lock");

                var chosen = 0;
                foreach (var companion in household.Companions)
                {
                    if (companion.Slot == game.homeSlot)
                        chosen = at;
                    var face = FaceOf(household, companion);
                    family.Add(face);
                    Put(face);
                }

                adopt.Button.gameObject.SetActive(false);
                full.Button.gameObject.SetActive(false);
                if (household.CanAdopt || household.CanAdoptPet)
                    Put(adopt);
                else if (household.IsFull && household.Capacity < HouseholdRules.PhysicalSlots)
                    Put(full);
                var wide = at * FaceStep - (FaceStep - FaceSize);
                faces.SetWidth(wide, fromTop);
                // Few faces stand in the middle, together with the house.
                var spare = StackWidth - Lead - wide;
                var aside = housed ? Mathf.Max(0, spare / 2) : (StackWidth - wide) / 2 - Lead;
                row.offsetMin = new Vector2(-StackWidth / 2 + aside, FacesBottom);
                row.offsetMax = new Vector2(StackWidth / 2 + aside, FacesBottom + FaceSize);
                if (spare < 0)
                    faces.Reveal(chosen * FaceStep, FaceSize);

                Refresh(household);
                return visit.gameObject.activeInHierarchy ? visit : adopt.Button;
            }

            private Face FaceOf(HouseholdSession household, HouseholdCompanion companion)
            {
                var slot = companion.Slot;
                var title = "Home card " + companion.Name;
                if (!companion.IsReadable)
                {
                    var closed = NewFace("Home card slot " + slot, () => Feedback.text = "Couldn't open this save. It's kept safe and still uses a room.");
                    Badge(closed, "Lock");
                    return closed;
                }

                if (household.IsResting(slot))
                {
                    // Safe and unchanged while every room is taken; a tap asks who should rest instead.
                    var resting = NewFace("Wake " + companion.Name, () => game.AskWake(slot));
                    Box(title + " Resting", resting.Button.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                    Paint(resting, companion);
                    resting.Disc.Fade(0.5f);
                    Badge(resting, "Moon");
                    return resting;
                }

                var face = NewFace(title, () =>
                {
                    if (slot == game.homeSlot)
                        Visit();
                    else
                        game.BringHome(slot);
                });
                face.Slot = slot;
                Paint(face, companion);
                return face;
            }

            private void Paint(Face face, HouseholdCompanion companion)
            {
                if (companion.PetState != null)
                    face.Disc.ShowPet(game.PictureOf(game.CompanionPortrait(companion)));
                else
                    face.Disc.ShowBaby(game.CompanionPortrait(companion));
                face.Disc.Ground.color = companion.PetState != null ? Sky : Peach;
            }

            // Brings everything up to date in place on the minute tick, so focus and a press in progress survive it. The states are
            // previews; nothing is written.
            public void Refresh(HouseholdSession household)
            {
                var width = stars.Show(household.Progress.Stars, ChipSize + 14, TopPad);
                game.UpdateMenuDots();
                var title = household.Fame;
                fame.gameObject.SetActive(title.Total > 0 || household.Keepsakes.Count > 0);
                fameNumber.text = Number(title.Total);
                fame.image.color = title.CanOpen ? Honey : Paper;
                founder.SetActive(household.IsCosmeticUnlocked(CosmeticCatalog.FounderBadge));
                Place((RectTransform)fame.transform, Vector2.up, new Vector2(0, -TopPad), new Vector2(Mathf.Min(80 + TextWidth(fameNumber) + 30, StackWidth - width - ChipSize - 40), ChipSize));

                var one = game.HomeCompanion;
                foreach (var face in family)
                {
                    if (face.Slot == 0)
                        continue;
                    var selected = face.Slot == one?.Slot;
                    face.Ring.SetActive(selected);
                    // Out, or back with a bag to open.
                    var gone = game.OnTrip(face.Slot);
                    Badge(face, gone ? "Suitcase" : null);
                    Describe(household, face.Slot, out var needs);
                    face.Dot.SetActive(gone ? game.TripCalls : needs && !selected);
                }

                // Under the chips: a baby that waits to be met, and then what stands at the side.
                var y = HeadBottom + 8;
                if (nest.Show())
                {
                    nest.Place(y);
                    y += NestCard.Height + 24;
                }

                corners.Show();
                corners.Place(y);

                // A pet on a trip: its room is empty, and its road lies where it would be.
                var away = one != null && household.IsOut(one.Slot) && trip.Show();
                if (away)
                    trip.Place(Mathf.Max(y, screen.rect.height - FloorBottom - HomeTrip.Height - 40));
                else
                    trip.Hide();

                var several = !away && game.HomeFamily().Count > 1;
                foreach (var arrow in arrows)
                    arrow.SetActive(several);
                visit.gameObject.SetActive(one != null);
                if (one == null)
                    return;
                name.text = one.Name;
                var feels = Describe(household, one.Slot, out var wants);
                var bag = game.BagWaits(one.Slot);
                word.text = away ? "On a trip" : bag ? "Open the bag!" : feels;
                mood.color = bag || wants && !away ? Berry : Fern;
                const float lead = 64, gap = 14, end = 62;
                name.fontSize = 40;
                var words = TextWidth(word);
                var most = StackWidth - 60 - lead - gap - end - words;
                var called = TextWidth(name);
                if (called > most)
                {
                    name.fontSize = Mathf.Max(24, Mathf.FloorToInt(40 * most / called));
                    called = TextWidth(name);
                }

                var wide = lead + called + gap + words + end;
                var tag = (RectTransform)visit.transform;
                tag.anchorMin = tag.anchorMax = new Vector2(0.5f, 0);
                tag.offsetMin = new Vector2(-wide / 2, NameBottom);
                tag.offsetMax = new Vector2(wide / 2, NameBottom + NameHeight);
                name.rectTransform.offsetMin = new Vector2(lead, 0);
                word.rectTransform.offsetMin = new Vector2(lead + called + gap, 0);
                if (one.PetState != null && game.PageShown(HouseholdView.Home))
                    game.StageHomePet(one);
            }

            private static string Describe(HouseholdSession household, int slot, out bool needsCare)
            {
                needsCare = false;
                if (household.PreviewState(slot) is BabyState baby)
                    return MoodWord(baby, out needsCare);
                return household.PreviewPetState(slot) is PetState pet ? PetMoodWord(pet, out needsCare) : string.Empty;
            }

            public void Tick()
            {
                page.Tick();
                if (!Root.activeInHierarchy)
                    return;
                // A baby that comes while Home is open: its card takes its place under the chips.
                if (game.view == HouseholdView.Home && nest.Shown != game.BabyCalls)
                    Refresh(game.household);
                nest.Tick(Time.unscaledTime);
                corners.Tick(Time.unscaledTime);
                trip.Tick(Time.unscaledDeltaTime);
            }

            // A pet has set off, is back or has a question: who is at home changes.
            public void FollowTrip(HouseholdSession household)
            {
                game.ApplyHouseholdView();
                Show(household, game.PlaytestOn, game.DeveloperModeOn, false);
            }
        }
    }
}
