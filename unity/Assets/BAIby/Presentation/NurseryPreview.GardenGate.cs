using System;
using System.Collections.Generic;
using System.Linq;
using BAIby.Application;
using BAIby.Simulation;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // The garden gate (docs/garden-gate.md). Home shows who waits there as shadows, a rare one in its tier's glow; a tap says
    // hello, and the shadow turns into a friend with a treat. The friends book holds every cat and dog that came by.
    // (Not to be confused with the grown-ups' gate, HouseholdView.Gate.)
    public sealed partial class NurseryPreview
    {
        // What a pet that nobody has met yet is tinted: its shape, and only a hint of its markings.
        private static readonly Color InShadow = new Color(0.15f, 0.12f, 0.24f);
        private MeetCard meetCard;
        private FriendsPage friendsPage;
        private float gateAt;
        private RectTransform shinyLayer;
        private readonly Image[] shinyStars = new Image[5];

        private bool MeetCardShown => meetCard != null && meetCard.Shown;

        private int WaitingAtGate => household?.Gate.Waiting.Count ?? 0;

        private void BuildFriends() =>
            friendsPage = new FriendsPage(this, new Page("Friends Panel", pageLayer, "Friends Feedback", FriendsPage.HeaderHeight), CloseFriends);

        private void BuildShiny()
        {
            // Behind everything else on the screen, in front of the room.
            shinyLayer = Box("Shiny", safeArea, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            shinyLayer.SetAsFirstSibling();
            for (var i = 0; i < shinyStars.Length; i++)
                shinyStars[i] = ArtAt("Shiny star " + i, shinyLayer, "Twinkle", new Vector2(0.5f, 0.5f), Vector2.zero, i % 2 == 0 ? 44 : 32);
            shinyLayer.gameObject.SetActive(false);
        }

        // Lets in whoever has come by now; true when somebody did.
        private bool LetVisitorsIn()
        {
            if (household == null)
                return false;
            try
            {
                if (!household.SettleGate())
                    return false;
            }
            catch (Exception error)
            {
                // They come again with the next look.
                Debug.LogException(error);
                return false;
            }

            UpdateHomeDot();
            UpdateMenuDots();
            return true;
        }

        // A word in a room when somebody comes; Home shows it by itself.
        private void TellVisitor()
        {
            if (!HeartsCardShown && !CrownMomentShown && !MeetCardShown && ReminderFits && reminderHintSince < 0 && RoomSlot() >= 0)
                ShowTopHint(WaitingAtGate == 1 ? "Somebody is at the gate!" : WaitingAtGate + " friends are at the gate!", "Gate", 8, ShowHome);
        }

        // Every frame.
        private void UpdateGardenGate()
        {
            if (household != null && Time.unscaledTime >= gateAt)
            {
                gateAt = Time.unscaledTime + 1;
                if (household.NextVisitorAt <= household.Now && LetVisitorsIn())
                    TellVisitor();
            }

            meetCard?.Tick(Time.unscaledTime, Time.unscaledDeltaTime);
            friendsPage?.Tick();
            TwinkleShiny(Time.unscaledTime);
        }

        // Little stars round a pet in its shiny coat.
        private void TwinkleShiny(float now)
        {
            var pet = default(Rect);
            var shown = view == HouseholdView.PetRoom && household?.Active?.PetState?.Appearance.Coat == PetCoat.Shiny &&
                petStage != null && petStage.TryGetScreenRect(out pet);
            if (shinyLayer.gameObject.activeSelf != shown)
                shinyLayer.gameObject.SetActive(shown);
            if (!shown)
                return;
            for (var i = 0; i < shinyStars.Length; i++)
            {
                // Each star comes, goes and comes back somewhere else.
                var beat = now * 0.55f + i * 0.37f;
                var turn = Mathf.Floor(beat);
                var along = Mathf.Repeat(Mathf.Sin((turn * 5 + i) * 12.9898f) * 43758.55f, 1);
                var up = Mathf.Repeat(Mathf.Sin((turn * 5 + i) * 78.233f) * 12543.17f, 1);
                shinyStars[i].rectTransform.anchoredPosition =
                    HintLocal(new Vector2(pet.xMin + pet.width * (0.05f + 0.9f * along), pet.yMin + pet.height * (0.25f + 0.75f * up)));
                shinyStars[i].rectTransform.localScale = Vector3.one * Mathf.Sin(Mathf.PI * (beat - turn));
            }
        }

        private void MeetVisitor(int index)
        {
            var waiting = household.Gate.Waiting;
            if (index < 0 || index >= waiting.Count)
                return;
            var best = household.Gate.FriendOf(waiting[index].Breed)?.Best.Total;
            GateMeeting met;
            try
            {
                met = household.MeetVisitor(index);
            }
            catch (Exception error)
            {
                CloseMeeting();
                ReportFailure(error, "That couldn't be saved. Please try again.");
                return;
            }

            meetCard ??= new MeetCard(safeArea);
            meetCard.Show(met, WishPicture(met.Visitor.Breed, met.Visitor.Coat), WhatItBrought(met, best));
            OfferAfterMeeting(met);
            UpdateHomeDot();
            UpdateMenuDots();
            if (view == HouseholdView.Home)
                home.Refresh(household);
        }

        // The lines under a new friend: a picture, words, and a word at the right.
        private List<(string Art, string Words, string Side)> WhatItBrought(GateMeeting met, int? best)
        {
            var (visitor, breed) = (met.Visitor, met.Visitor.Breed);
            var name = BreedName(breed);
            // The heading names it, so a long name isn't said again on every line.
            var isLong = name.Length > 13;
            var kind = isLong ? "" : name + " ";
            var lines = new List<(string, string, string)>
            {
                ("Present", $"Gifts {visitor.Gifts.Total}/{BirthGifts.Perfect}",
                    best.HasValue && visitor.Gifts.Total > best.Value ? "Your best yet!" : GiftsWord(visitor.Gifts)),
                ("Treat", $"+{met.Treats} {kind}{(met.Treats == 1 ? "treat" : "treats")}", household.Gate.TreatsOf(breed) + " now")
            };
            if (met.ShinyCoat)
                lines.Add(("Twinkle", isLong ? "A shiny coat for all its kind!" : $"A shiny coat for every {name}!", null));
            if (met.Unlocked)
                lines.Add(("House", $"{(isLong ? "It" : name)} can live with you now!", null));
            else if (met.Wish?.NewSkin is PetCoat coat)
                lines.Add(("Roller", $"The {CoatName(breed, coat)} coat is yours!", null));
            else if (met.Wish?.Sparkles > 0)
                lines.Add(("Wand", $"+{met.Wish.Sparkles} Paw sparkles", null));
            else if (met.Wish != null)
            {
                var definition = household.PetCatalog.Get(breed);
                var left = PetWish.CopiesToNextSkin(household.Wish, definition);
                var open = household.CoatsFor(breed).Count;
                if (left > 0 && open < definition.Coats.Count)
                    lines.Add(("Roller", $"{left} more for its {CoatName(breed, definition.Coats[open])} coat", null));
            }

            return lines;
        }

        // What to do next: bring home a new kind, give its treat to a pet of its breed, or say hello to the next one.
        private void OfferAfterMeeting(GateMeeting met)
        {
            var more = WaitingAtGate > 0;
            (string, Action) next = more ? ("Next visitor", (Action)(() => MeetVisitor(0))) : ("Done", CloseMeeting);
            var taker = TreatTaker(met.Visitor.Breed);
            if (met.Unlocked && household.CanAdoptPet)
                meetCard.Offer(("Bring it home", () => BringVisitorHome(met.Visitor)), next);
            else if (taker != null)
                meetCard.Offer(("Give to " + taker.Name, () => GiveAtGate(met, taker.Slot)), next);
            else
                meetCard.Offer(next, more ? ("Later", (Action)CloseMeeting) : (null, null));
        }

        // A pet of this breed at home that has treats enough for its next point: the strongest.
        private HouseholdCompanion TreatTaker(PetBreed breed) => household.Companions
            .Where(c => c.PetState?.Breed == breed && !household.IsResting(c.Slot) && !PetIsOut(c.Slot) && household.TreatOf(c.Slot).CanGive)
            .OrderByDescending(c => household.PawOf(c.Slot).Power).FirstOrDefault();

        private void GiveAtGate(GateMeeting met, int slot)
        {
            var (before, treat) = (household.PawOf(slot), household.TreatOf(slot));
            try
            {
                if (!household.GiveTreat(slot))
                    return;
            }
            catch (Exception error)
            {
                CloseMeeting();
                ReportFailure(error, "That couldn't be saved. Please try again.");
                return;
            }

            var after = household.PawOf(slot);
            var name = FindCompanion(slot).Name;
            Sfx("star");
            meetCard.Gave(PictureOf(CompanionPortrait(FindCompanion(slot))), after.Gifts.IsPerfect ? $"{name} is perfect!" : "Yum!",
                new List<(string, string, string)>
                {
                    ("Present", $"{treat.Raises} {after.Gifts.Of(treat.Raises)}/{BirthGifts.Best}", "+1"),
                    ("Paw", "Paw Power " + Number(after.Power), "+" + Number(after.Power - before.Power)),
                    ("Treat", BreedName(met.Visitor.Breed) + " treats", household.TreatOf(slot).Have + " left")
                }, after.Gifts.IsPerfect);
            OfferAfterMeeting(new GateMeeting(met.Visitor, false, met.Treats, false, false, null));
            PaintPawChip();
            if (view == HouseholdView.Home)
                home.Refresh(household);
        }

        private void CloseMeeting() => meetCard?.Hide();

        // To the name step, in the coat it came in when that one is open.
        private void BringVisitorHome(GateVisitor visitor)
        {
            CloseMeeting();
            if (!household.CanAdoptPet || !household.CanAdoptBreed(visitor.Breed))
                return;
            draftSpecies = PetIds.SpeciesOf(visitor.Breed);
            draftBreed = visitor.Breed;
            draftCoat = household.HomecomingCoats(visitor.Breed).Contains(visitor.Coat) ? visitor.Coat : household.PetCatalog.Get(visitor.Breed).DefaultCoat;
            draftWear = PetAccessory.None;
            draftAccent = Outfit.Sage;
            rescuedPersonality = null;
            rescuedPerfect = false;
            petAdoption.NameField.text = string.Empty;
            view = HouseholdView.PetAdoption;
            ShowPetAdoptionPage(2);
            petAdoption.Introduce($"Your {BreedName(visitor.Breed)} followed you home!");
        }

        private void ShowFriends()
        {
            view = HouseholdView.Friends;
            ApplyHouseholdView();
            friendsPage.Show();
        }

        private void CloseFriends() => ShowHome();

        // Home's card of the gate: the shadows that wait at it, when the next one comes, and the friends book.
        private sealed class GardenCard
        {
            public const float Height = 292;
            private const float Feet = 24, Tall = 140, Wide = 176;

            private sealed class Spot
            {
                public GameObject Root;
                public RectTransform Rect;
                public Image Glow;
                public Image Pet;
                public RectTransform Ask;
                public readonly RectTransform[] Stars = new RectTransform[3];
                public GateVisitor Visitor;
            }

            private readonly NurseryPreview game;
            private readonly RectTransform root;
            private readonly RectTransform sign;
            private readonly Text words;
            private readonly Text met;
            private readonly Spot[] spots = new Spot[GardenGate.Most];
            private float nextAt;

            public GardenCard(NurseryPreview game, RectTransform parent)
            {
                const float rim = 3 * PxUnits - 0.6f;
                this.game = game;
                root = Box("Garden gate", parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                var card = Card(root, Paper, Px(24), 5);
                var scene = Surface(Box("Garden gate Scene", card.transform, Vector2.zero, Vector2.one, new Vector2(rim, rim), new Vector2(-rim, -rim)),
                    Color.white);
                scene.sprite = Art("GardenGate");
                scene.enabled = scene.sprite != null;
                scene.gameObject.AddComponent<PictureShape>().Set(Px(24) - rim, new Vector2(0.5f, 0.5f));
                // The glows stay inside the picture.
                var glows = Box("Garden gate Glows", scene.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                glows.gameObject.AddComponent<RectMask2D>();

                for (var i = 0; i < spots.Length; i++)
                {
                    var index = i;
                    var spot = spots[i] = new Spot();
                    spot.Rect = Box("Visitor " + (i + 1), card.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, Vector2.zero);
                    spot.Root = spot.Rect.gameObject;
                    spot.Glow = ArtAt("Glow " + (i + 1), glows, "Glow", new Vector2(0.5f, 0), Vector2.zero, 290);
                    spot.Pet = Surface(Box("Shadow", spot.Rect, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, Vector2.zero), InShadow);
                    for (var s = 0; s < spot.Stars.Length; s++)
                        spot.Stars[s] = ArtAt("Twinkle " + s, spot.Rect, "Twinkle", new Vector2(0.5f, 0),
                            new Vector2(new[] { -66, 58, 12 }[s], new[] { 118, 92, 34 }[s]), new[] { 42, 50, 34 }[s]).rectTransform;
                    spot.Ask = Box("Who", spot.Rect, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-24, Tall - 16), new Vector2(24, Tall + 32));
                    var bubble = Surface(spot.Ask, Paper);
                    SoftShapes.Disc(bubble);
                    Edge(bubble, 2);
                    Label("Question", spot.Ask, "?", 32, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(0, 2), FontStyle.Bold);
                    var tap = Surface(Box("Say hello " + (i + 1), spot.Rect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero), Color.clear);
                    tap.raycastTarget = true;
                    var button = tap.gameObject.AddComponent<Button>();
                    button.targetGraphic = tap;
                    button.transition = Selectable.Transition.None;
                    button.onClick.AddListener(Clicked);
                    button.onClick.AddListener(() => game.MeetVisitor(index));
                }

                sign = Box("Garden gate Sign", card.transform, Vector2.up, Vector2.up, Vector2.zero, Vector2.zero);
                var paper = Surface(sign, Paper);
                SoftShapes.Pill(paper);
                Edge(paper, 2);
                words = Label("Garden gate Words", sign, "", 27, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                words.horizontalOverflow = HorizontalWrapMode.Overflow;

                var book = Chunk("Friends book", card.transform, game.ShowFriends, Butter);
                NurseryPreview.Place((RectTransform)book.transform, Vector2.one, new Vector2(-16, -12), new Vector2(172, 64));
                book.image.raycastPadding = new Vector4(-8, -10, -14, -14);
                ArtAt("Friends book Art", book.transform, "Album", new Vector2(0, 0.5f), new Vector2(40, 1), 48);
                met = Label("Friends book Count", book.transform, "", 30, Ink, TextAnchor.MiddleLeft, new Vector2(74, 0), Vector2.one, Vector2.zero,
                    FontStyle.Bold);
                met.horizontalOverflow = HorizontalWrapMode.Overflow;
                root.gameObject.SetActive(false);
            }

            public bool Show()
            {
                game.LetVisitorsIn();
                var household = game.household;
                root.gameObject.SetActive(household.GateOpen);
                nextAt = Time.unscaledTime + 1;
                if (!household.GateOpen)
                    return false;

                var waiting = household.Gate.Waiting;
                for (var i = 0; i < spots.Length; i++)
                {
                    var spot = spots[i];
                    spot.Root.SetActive(i < waiting.Count);
                    if (i >= waiting.Count)
                    {
                        spot.Visitor = null;
                        spot.Glow.enabled = false;
                        continue;
                    }

                    var x = (i - (waiting.Count - 1) / 2f) * (waiting.Count == 2 ? 240 : 206);
                    spot.Rect.offsetMin = new Vector2(x - Wide / 2, Feet);
                    spot.Rect.offsetMax = new Vector2(x + Wide / 2, Feet + Tall);
                    spot.Glow.rectTransform.anchoredPosition = new Vector2(x, Feet + Tall / 2);
                    // (drawn in Tick, one a frame; a room lets the pictures go)
                    if (spot.Visitor != waiting[i])
                        spot.Pet.sprite = null;
                    spot.Visitor = waiting[i];
                    if (spot.Pet.sprite == null)
                        spot.Pet.enabled = false;

                    var rare = PetWish.IsWish(waiting[i].Breed);
                    spot.Glow.enabled = rare || waiting[i].IsShiny;
                    spot.Glow.color = waiting[i].IsShiny ? Honey : rare ? TierColour(waiting[i].Tier) : Color.white;
                    foreach (var star in spot.Stars)
                        star.gameObject.SetActive(waiting[i].IsShiny);
                }

                var next = household.NextVisitorAt;
                words.text = next.HasValue ? "Next visitor in " + ActionClock.Countdown(next.Value - household.Now)
                    : waiting.Count > 0 ? "Say hello!" : "The garden gate";
                var width = TextWidth(words) + 48;
                NurseryPreview.Place(sign, Vector2.up, new Vector2(18, -16), new Vector2(width, 56));
                var book = GardenGate.Book(household.PetCatalog);
                met.text = book.Count(household.Gate.HasMet) + "/" + book.Count;
                return true;
            }

            public void Place(float top) => PlaceFromTop(root, 0, 1, top, top + Height);

            public void Tick()
            {
                if (!root.gameObject.activeInHierarchy)
                    return;
                var now = Time.unscaledTime;
                if (now >= nextAt)
                    Show();
                var drew = false;
                for (var i = 0; i < spots.Length; i++)
                {
                    var spot = spots[i];
                    if (spot.Visitor == null)
                        continue;
                    if (spot.Pet.sprite == null && !drew)
                    {
                        drew = true;
                        game.WishPicture(spot.Visitor.Breed, spot.Visitor.Coat).Stand(spot.Pet, Vector2.zero, Wide - 14, Tall);
                    }

                    var beat = now * 2.2f + i * 1.7f;
                    spot.Pet.rectTransform.localScale = new Vector3(1 - 0.012f * Mathf.Sin(beat), 1 + 0.02f * Mathf.Sin(beat), 1);
                    spot.Ask.anchoredPosition = new Vector2(spot.Ask.anchoredPosition.x, Tall + 8 + 5 * Mathf.Sin(beat * 1.4f));
                    if (spot.Glow.enabled)
                    {
                        spot.Glow.rectTransform.localScale = Vector3.one * (1 + 0.1f * Mathf.Sin(now * 3 + i));
                        spot.Glow.color = WithAlpha(spot.Glow.color, 0.8f + 0.2f * Mathf.Sin(now * 3 + i));
                    }

                    for (var s = 0; s < spot.Stars.Length; s++)
                        spot.Stars[s].localScale = Vector3.one * Mathf.Max(0, Mathf.Sin(now * 3.1f + s * 2.1f));
                }
            }
        }

        // Saying hello, over the whole screen: the shadow shakes, then it is somebody, with what it brought.
        private sealed class MeetCard
        {
            private const float MarkTop = 92;
            private const float PetTop = 166, PetHeight = 370;
            private const float LinesTop = PetTop + PetHeight + 34;
            private const float LineHeight = 86;
            private const int Most = 4;
            private const float ButtonHeight = 100;
            private const float ShakeTime = 1.15f;

            private readonly RectTransform root;
            private readonly Image sky;
            private readonly RectTransform rays;
            private readonly Image rayColour;
            private readonly Confetti confetti;
            private readonly RectTransform stack;
            private readonly Text title;
            private readonly TierMark mark;
            private readonly Image glow;
            private readonly Image pet;
            private readonly Image badge;
            private readonly Image[] stars = new Image[5];
            private readonly (RectTransform Root, Image Art, Text Words, Text Side)[] lines = new (RectTransform, Image, Text, Text)[Most];
            private readonly Button first;
            private readonly Button second;
            private Action onFirst, onSecond;
            private GateMeeting met;
            // A baby that was born here instead of a visitor: what it is called, and its breed.
            private (Newborn Baby, string Heading, string Kind) born;
            private int count;
            private float shownAt, outAt;
            private bool isOut;

            public bool Shown => root.gameObject.activeSelf;

            public MeetCard(RectTransform safeArea)
            {
                root = Box("Meeting", safeArea, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                sky = Surface(Box("Sky", root, Vector2.zero, Vector2.one, new Vector2(-800, -800), new Vector2(800, 800)), Sky);
                sky.raycastTarget = true;
                // A tap while it is still a shadow doesn't wait.
                var hurry = sky.gameObject.AddComponent<Button>();
                hurry.targetGraphic = sky;
                hurry.transition = Selectable.Transition.None;
                hurry.onClick.AddListener(() =>
                {
                    if (!isOut)
                        ComeOut();
                });
                rays = Box("Rays", root, new Vector2(0.5f, 0.66f), new Vector2(0.5f, 0.66f), new Vector2(-1500, -1500), new Vector2(1500, 1500));
                rayColour = Surface(rays, Color.white);
                rays.gameObject.AddComponent<SunRays>();
                confetti = new Confetti(root);

                stack = Box("Friend", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                title = Label("Title", stack, "", 62, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                FitText(title, 36, 62);
                PlaceFromTop(title.rectTransform, 0, 1, 0, 88);
                mark = new TierMark("Tier", stack, new Vector2(0.5f, 1), new Vector2(0, -MarkTop - 28), 56);
                // Behind the words, which it would wash out.
                glow = ArtAt("Glow", stack, "Glow", new Vector2(0.5f, 1), new Vector2(0, -PetTop - PetHeight / 2), 760);
                glow.transform.SetAsFirstSibling();
                pet = Surface(Box("Pet", stack, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, Vector2.zero), Color.white);
                badge = ArtAt("Badge", stack, "RibbonGold", new Vector2(0.5f, 1), new Vector2(170, -PetTop - PetHeight + 84), 190);
                for (var i = 0; i < stars.Length; i++)
                    stars[i] = ArtAt("Star " + i, stack, "Twinkle", new Vector2(0.5f, 1),
                        new Vector2(new[] { -218, 226, -150, 176, 12 }[i], -PetTop - new[] { 80, 130, 330, 300, 10 }[i]), new[] { 76, 92, 58, 66, 50 }[i]);
                for (var i = 0; i < Most; i++)
                {
                    var row = Box("Line " + i, stack, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                    var paper = Surface(row, Paper);
                    SoftShapes.Pill(paper);
                    Edge(paper);
                    var art = ArtAt("Art", row, "Star", new Vector2(0, 0.5f), new Vector2(48, 0), 54);
                    var words = Label("Words", row, "", 30, Ink, TextAnchor.MiddleLeft, new Vector2(88, 0), Vector2.one, Vector2.zero, FontStyle.Bold);
                    FitText(words, 20, 30);
                    var side = Label("Side", row, "", 28, Secondary, TextAnchor.MiddleRight, Vector2.zero, Vector2.one, new Vector2(-28, 0), FontStyle.Bold);
                    side.horizontalOverflow = HorizontalWrapMode.Overflow;
                    lines[i] = (row, art, words, side);
                }

                first = Wide("Meet first", () => onFirst?.Invoke(), Fern);
                second = Wide("Meet second", () => onSecond?.Invoke(), Paper);
                root.gameObject.SetActive(false);

                Button Wide(string name, Action tap, Color colour)
                {
                    var button = ActionButton(name, stack, 0, 1, 0, 0, tap, colour, Ink);
                    FitText(button.GetComponentInChildren<Text>(), 26, 40);
                    return button;
                }
            }

            public void Show(GateMeeting meeting, PetPicture picture, List<(string Art, string Words, string Side)> brought)
            {
                met = meeting;
                born = default;
                var special = met.Visitor.IsShiny || PetWish.IsWish(met.Visitor.Breed);
                InTheShadow(picture, met.Visitor.IsShiny, special, met.Visitor.IsShiny ? Honey : special ? TierColour(met.Visitor.Tier) : Color.white, brought);
            }

            // A kitten or puppy of the pets that live here (Families).
            public void Born(Newborn baby, PetPicture picture, string heading, string kind, List<(string Art, string Words, string Side)> brought)
            {
                met = null;
                born = (baby, heading, kind);
                InTheShadow(picture, baby.IsShiny, true, baby.IsShiny ? Honey : Blush, brought);
            }

            private void InTheShadow(PetPicture picture, bool shiny, bool special, Color light, List<(string Art, string Words, string Side)> brought)
            {
                isOut = false;
                shownAt = Time.unscaledTime;
                title.text = "Who's that?";
                mark.Hide();
                badge.enabled = false;
                confetti.Stop();
                picture.Stand(pet, new Vector2(0, -PetTop - PetHeight), 520, PetHeight);
                pet.color = InShadow;
                sky.color = Sky;
                rayColour.color = Hex(0xE8F6FF);
                glow.enabled = special;
                glow.color = light;
                foreach (var star in stars)
                    star.enabled = shiny;
                Fill(brought);
                root.SetAsLastSibling();
                root.gameObject.SetActive(true);
                Sfx("pop", 0.7f);
            }

            private void Fill(List<(string Art, string Words, string Side)> brought)
            {
                for (var i = 0; i < Most; i++)
                {
                    var (row, art, words, side) = lines[i];
                    row.gameObject.SetActive(isOut && i < brought.Count);
                    if (i >= brought.Count)
                        continue;
                    PlaceFromTop(row, 0.05f, 0.95f, LinesTop + i * LineHeight, LinesTop + (i + 1) * LineHeight - 14);
                    SetArt(art, brought[i].Art);
                    side.text = brought[i].Side ?? string.Empty;
                    words.text = brought[i].Words;
                    var right = string.IsNullOrEmpty(side.text) ? 24 : TextWidth(side) + 44;
                    words.rectTransform.offsetMax = new Vector2(-right, 0);
                    // A long breed's name stays on one line.
                    words.resizeTextMaxSize = Mathf.Clamp(Mathf.FloorToInt(29.4f * (StackWidth * 0.9f - 88 - right) / Mathf.Max(1, TextWidth(words))), 20, 30);
                }

                count = Mathf.Min(Most, brought.Count);
                var buttons = LinesTop + count * LineHeight + 24;
                PlaceFromTop((RectTransform)first.transform, 0.12f, 0.88f, buttons, buttons + ButtonHeight);
                PlaceFromTop((RectTransform)second.transform, 0.22f, 0.78f, buttons + ButtonHeight + 28, buttons + 2 * ButtonHeight + 14);
                var height = buttons + 2 * ButtonHeight + 14;
                stack.offsetMin = new Vector2(-StackWidth / 2, -height / 2);
                stack.offsetMax = new Vector2(StackWidth / 2, height / 2);
            }

            // Out of the shadow: its colours, its name and what it brought.
            private void ComeOut()
            {
                isOut = true;
                outAt = Time.unscaledTime;
                pet.color = Color.white;
                for (var i = 0; i < count; i++)
                    lines[i].Root.gameObject.SetActive(true);
                ShowButtons();
                if (born.Baby != null)
                {
                    title.text = born.Heading;
                    sky.color = born.Baby.IsShiny ? Butter : Peach;
                    rayColour.color = Color.Lerp(sky.color, Color.white, 0.55f);
                    mark.Show(WishTier.Rare, born.Baby.IsShiny ? "Shiny " + born.Kind : born.Kind, Honey, Ink);
                    Sfx("levelup", 0.9f);
                    confetti.Start();
                    return;
                }

                var visitor = met.Visitor;
                title.text = visitor.IsShiny ? $"Shiny {BreedName(visitor.Breed)}!" : BreedName(visitor.Breed) + "!";
                var wish = PetWish.IsWish(visitor.Breed);
                sky.color = visitor.IsShiny ? Butter : wish ? TierTint(visitor.Tier) : FernSoft;
                rayColour.color = Color.Lerp(sky.color, Color.white, 0.55f);
                if (wish)
                    mark.Show(visitor.Tier, met.IsNew ? "New friend! " + TierName(visitor.Tier) : TierName(visitor.Tier), TierColour(visitor.Tier), Ink);
                else if (met.IsNew || visitor.IsShiny)
                    mark.Show(WishTier.Rare, met.IsNew ? "New friend!" : "Very, very rare!", Honey, Ink);
                var big = visitor.IsShiny || visitor.Tier == WishTier.SuperPremium;
                Sfx(big ? "levelup" : wish || met.IsNew ? "present" : "chime", 0.9f);
                if (big || wish || met.IsNew)
                    confetti.Start();
            }

            // A pet at home had the treat: it is the one on the screen now.
            public void Gave(PetPicture picture, string heading, List<(string Art, string Words, string Side)> what, bool perfect)
            {
                picture.Stand(pet, new Vector2(0, -PetTop - PetHeight), 520, PetHeight);
                title.text = heading;
                mark.Hide();
                glow.enabled = false;
                foreach (var star in stars)
                    star.enabled = perfect;
                Fill(what);
                outAt = Time.unscaledTime;
                if (perfect)
                    confetti.Start();
            }

            // A title or a ribbon the home won, with the pet that helped most (none: only what it won, large).
            public void Celebrate(PetPicture picture, string heading, List<(string Art, string Words, string Side)> what, string won, Color colour)
            {
                met = null;
                born = default;
                isOut = true;
                outAt = shownAt = Time.unscaledTime;
                title.text = heading;
                mark.Hide();
                picture.Stand(pet, new Vector2(0, -PetTop - PetHeight), 520, PetHeight);
                pet.color = Color.white;
                SetArt(badge, won);
                NurseryPreview.Place(badge.rectTransform, new Vector2(0.5f, 1), Vector2.zero, Vector2.one * (picture.Sprite == null ? 340 : 190));
                badge.rectTransform.pivot = Vector2.one * 0.5f;
                badge.rectTransform.anchoredPosition = picture.Sprite == null ? new Vector2(0, -PetTop - PetHeight / 2)
                    // (a fish has its face at the right)
                    : new Vector2(picture.Head > 0.62f ? -170 : 170, -PetTop - PetHeight + 84);
                sky.color = colour;
                rayColour.color = Color.Lerp(colour, Color.white, 0.55f);
                glow.enabled = true;
                glow.color = Honey;
                foreach (var star in stars)
                    star.enabled = true;
                Fill(what);
                root.SetAsLastSibling();
                root.gameObject.SetActive(true);
                Sfx("levelup", 0.9f);
                confetti.Start();
            }

            public void Offer((string Words, Action Tap) one, (string Words, Action Tap) other)
            {
                (onFirst, onSecond) = (one.Tap, other.Tap);
                first.GetComponentInChildren<Text>().text = one.Words;
                second.GetComponentInChildren<Text>().text = other.Words ?? string.Empty;
                ShowButtons();
            }

            private void ShowButtons()
            {
                first.gameObject.SetActive(isOut);
                second.gameObject.SetActive(isOut && onSecond != null);
                if (isOut)
                    first.Select();
            }

            public void Hide()
            {
                confetti.Stop();
                root.gameObject.SetActive(false);
            }

            public void Tick(float now, float delta)
            {
                if (!Shown)
                    return;
                root.SetAsLastSibling();
                rays.localRotation = Quaternion.Euler(0, 0, now * 5 % 360);
                confetti.Tick(delta);
                stack.localScale = Vector3.one * Mathf.Min(1, root.rect.height <= 0 ? 1 : (root.rect.height - 40) / Mathf.Max(1, stack.rect.height));
                if (!isOut && now - shownAt >= ShakeTime)
                    ComeOut();

                var shape = pet.rectTransform;
                if (!isOut)
                {
                    // It shakes harder and harder.
                    var t = (now - shownAt) / ShakeTime;
                    shape.localRotation = Quaternion.Euler(0, 0, (2 + 7 * t) * Mathf.Sin(now * (18 + 16 * t)));
                    shape.localScale = Vector3.one * (0.86f + 0.1f * t);
                }
                else
                {
                    // A spring out of the shadow, then it breathes.
                    var t = Mathf.Clamp01((now - outAt) / 0.45f) - 1;
                    var size = 1 + 0.35f * (2.7f * t * t * t + 1.7f * t * t);
                    var breath = 0.012f * Mathf.Sin(now * 2.4f);
                    shape.localRotation = Quaternion.identity;
                    shape.localScale = new Vector3(size - breath, size + breath, 1);
                }

                if (badge.enabled)
                    badge.rectTransform.localRotation = Quaternion.Euler(0, 0, 6 * Mathf.Sin(now * 2.2f));
                if (glow.enabled)
                    glow.rectTransform.localScale = Vector3.one * (1 + 0.08f * Mathf.Sin(now * 3));
                for (var i = 0; i < stars.Length; i++)
                    stars[i].rectTransform.localScale = Vector3.one * Mathf.Max(0, Mathf.Sin(now * 2.7f + i * 1.9f));
            }
        }

        // The friends book: every cat and dog there is, in shadow until one has come by.
        private sealed class FriendsPage
        {
            private const float BarTop = PageHead.Bottom - 4;
            public const float HeaderHeight = BarTop + 60;
            private const int Columns = 4;
            private const float Between = 14;
            private const float CellHeight = 226;
            private const float SectionHeight = 70;

            private sealed class Cell
            {
                public PetBreed Breed;
                public Button Button;
                public Image Pet;
                public Text Name;
                public GameObject Shiny;
                public PriceTag Treats;
                public float Top;
            }

            private readonly NurseryPreview game;
            private readonly Page page;
            private readonly PageHead head;
            private readonly Image fill;
            private readonly Text count;
            private readonly List<Cell> cells = new List<Cell>();
            private readonly Dictionary<Species, Text> sections = new Dictionary<Species, Text>();

            public GameObject Root => page.Root;
            public Text Feedback => page.Feedback;

            public FriendsPage(NurseryPreview game, Page page, Action close)
            {
                this.game = game;
                this.page = page;
                page.SetHeader(HeaderHeight);
                page.SetFoot(48);
                head = new PageHead("Friends Heading", page.Header, "Close friends book", close, null);
                head.Title.text = "Friends book";
                var track = Box("Friends Bar", page.Header, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(track, 0, 1, BarTop + 6, BarTop + 34, 0, 118);
                fill = Bar("Fill", track, Honey);
                count = Label("Friends Count", page.Header, "", 32, Ink, TextAnchor.MiddleRight, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                PlaceFromTop(count.rectTransform, 0.6f, 1, BarTop - 2, BarTop + 42);
            }

            private void Build()
            {
                float top = 0;
                var column = 0;
                Species? last = null;
                const float width = (StackWidth - (Columns - 1) * Between) / Columns;
                foreach (var breed in GardenGate.Book(game.household.PetCatalog))
                {
                    var species = PetIds.SpeciesOf(breed);
                    if (species != last)
                    {
                        if (last.HasValue)
                            top += CellHeight + 24;
                        var section = Label(species + " Section", page.Content, "", 34, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one,
                            Vector2.zero, FontStyle.Bold);
                        PlaceFromTop(section.rectTransform, 0, 1, top, top + SectionHeight - 10);
                        sections[species] = section;
                        top += SectionHeight;
                        column = 0;
                        last = species;
                    }
                    else if (column == Columns)
                    {
                        column = 0;
                        top += CellHeight + 18;
                    }

                    var cell = new Cell { Breed = breed, Top = top };
                    cell.Button = ActionButton("Friend " + breed, page.Content, 0, 1, 0, 0, () => Tell(cell.Breed), Paper, Ink);
                    SoftShapes.Radius(cell.Button.image, Px(18));
                    PlaceFromTop((RectTransform)cell.Button.transform, 0, 0, top, top + CellHeight, column * (width + Between), -column * (width + Between) - width);
                    cell.Pet = Surface(Box("Picture", cell.Button.transform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, Vector2.zero), Color.white);
                    cell.Name = cell.Button.GetComponentInChildren<Text>();
                    FitText(cell.Name, 19, 24);
                    PlaceFromTop(cell.Name.rectTransform, 0, 1, CellHeight - 66, CellHeight - 6, 6, 6);
                    cell.Shiny = ArtAt("Shiny", cell.Button.transform, "Twinkle", Vector2.up, new Vector2(26, -26), 48).gameObject;
                    cell.Treats = new PriceTag("Treats", cell.Button.transform, Vector2.one, new Vector2(8, -14));
                    cells.Add(cell);
                    column++;
                }

                page.SetHeight(top + CellHeight);
            }

            public void Show()
            {
                if (cells.Count == 0)
                    Build();
                var gate = game.household.Gate;
                head.Show();
                Feedback.text = string.Empty;
                foreach (var cell in cells)
                {
                    var friend = gate.FriendOf(cell.Breed);
                    var tier = PetWish.TierOf(cell.Breed);
                    cell.Name.text = friend != null ? BreedName(cell.Breed) : "???";
                    cell.Button.image.color = friend == null ? tier.HasValue ? TierTint(tier.Value) : Mist
                        : friend.Best.IsPerfect ? Honey : tier.HasValue ? Color.Lerp(TierColour(tier.Value), Color.white, 0.25f) : Paper;
                    cell.Pet.color = friend != null ? Color.white : WithAlpha(InShadow, 0.82f);
                    cell.Pet.enabled = false;
                    cell.Pet.sprite = null;
                    cell.Shiny.SetActive(friend?.Shiny == true);
                    var treats = gate.TreatsOf(cell.Breed);
                    cell.Treats.Root.SetActive(treats > 0);
                    if (treats > 0)
                        cell.Treats.Show("Treat", treats.ToString(), Paper);
                }

                var met = cells.Count(cell => gate.HasMet(cell.Breed));
                SetBar(fill, met / (float)cells.Count);
                count.text = met + "/" + cells.Count;
                foreach (var pair in sections)
                {
                    var kind = cells.Where(cell => PetIds.SpeciesOf(cell.Breed) == pair.Key).ToList();
                    pair.Value.text = $"{(pair.Key == Species.Cat ? "Cats" : "Dogs")}  {kind.Count(cell => gate.HasMet(cell.Breed))}/{kind.Count}";
                }

                page.ScrollToTop();
                head.Close.Select();
            }

            private void Tell(PetBreed breed)
            {
                var friend = game.household.Gate.FriendOf(breed);
                if (friend == null)
                {
                    var tier = PetWish.TierOf(breed);
                    Feedback.text = tier.HasValue ? $"{TierName(tier.Value)}! It may come to the gate one day." : "It may come to the gate one day.";
                    return;
                }

                Feedback.text = $"{BreedName(breed)}: met {(friend.Met == 1 ? "once" : friend.Met + " times")}. Best gifts {friend.Best.Total}/{BirthGifts.Perfect}." +
                    (friend.Shiny ? " You met a shiny one!" : string.Empty);
            }

            // Draws the pictures one a frame, those on the screen first, so opening the book doesn't hold the game up.
            public void Tick()
            {
                if (!Root.activeInHierarchy)
                    return;
                page.Tick();
                var next = cells.Find(cell => cell.Pet.sprite == null && page.InView(cell.Top, CellHeight));
                if (next == null)
                    return;
                var coat = game.household.Gate.HasShiny(next.Breed) ? PetCoat.Shiny : (PetCoat?)null;
                game.WishPicture(next.Breed, coat).Stand(next.Pet, new Vector2(0, 68), 136, 128);
            }
        }
    }
}
