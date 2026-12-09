using System;
using System.Collections.Generic;
using BAIby.Simulation;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // Direction from day one (docs/ui-and-progression-plan.md, long-term goals). The dream home's road, shown once after
    // the first adoption and again from the next-up ring: every area as a picture on a winding path, the next one glowing.
    // The ring in the room shows the area being worked toward and fills as daily goals are met; once full, a tap builds it.
    // Building opens a celebration that always points at the next stop. Pictures and numbers, hardly any words.
    public sealed partial class NurseryPreview
    {
        private const string RoadSeenKey = "BAIby.RoadSeen";
        private static readonly Color GoalGreen = Hex(0x5BD69B);
        private static readonly Color GoalGreenDeep = Hex(0x2EA56C);
        private static readonly Color GoalTrack = Hex(0xE7E1F2);
        private static readonly Color LockedGround = Hex(0xF1EEF6);
        private static readonly Color CoralEdge = Hex(0xC9463A);
        private static readonly Color LockedArt = new Color(0.62f, 0.6f, 0.68f, 0.6f);

        private NextUpRing nextUp;
        private GoalRoad road;
        private UnlockCard unlockCard;
        private bool roadAfterArrival;

        // The goal count and areas built, as the guide shows them. A Web preview can show more goals with ?goals=N
        // (display only; nothing is saved).
        private long GuideGoals => Math.Max(household?.GoalsMet ?? 0, PreviewGoals);
        private int GuideBuilt => Math.Max(household?.HomeBuilt ?? 0, PreviewHome);

        private static long? previewGoals;

        private static long PreviewGoals
        {
            get
            {
                if (previewGoals.HasValue)
                    return previewGoals.Value;
                previewGoals = 0;
#if UNITY_WEBGL || UNITY_EDITOR || DEVELOPMENT_BUILD
                var url = UnityEngine.Application.absoluteURL ?? string.Empty;
                var at = url.IndexOf("goals=", StringComparison.Ordinal);
                if (at > 0 && (url[at - 1] == '?' || url[at - 1] == '&'))
                {
                    var end = at + 6;
                    while (end < url.Length && char.IsDigit(url[end]) && end < at + 8)
                        end++;
                    if (long.TryParse(url.Substring(at + 6, end - at - 6), out var shown))
                        previewGoals = Math.Max(0, shown);
                }
#endif
                return previewGoals.Value;
            }
        }

        // The area the guide points at (the one to build, else the first not yet open), the goals met, the goals it
        // needs, and how full its ring is. Null once every area is built.
        private static (HomeArea Area, long Goals, long Need, float Share, bool Ready)? GoalTarget(int built, long goals)
        {
            var ready = DreamHome.Buildable(built, goals);
            var area = ready ?? DreamHome.Next(goals);
            if (!area.HasValue)
                return null;
            var need = DreamHome.GoalsFor(area.Value);
            var from = (int)area.Value > 0 ? DreamHome.GoalsFor(DreamHome.Areas[(int)area.Value - 1]) : 0;
            var share = ready.HasValue ? 1f : Mathf.Clamp01((float)(goals - from) / Math.Max(1, need - from));
            return (area.Value, ready.HasValue ? need : goals, need, share, ready.HasValue);
        }

        // Each area's picture: the prop it brings to the pets' rooms.
        private static Sprite AreaArt(HomeArea area)
        {
            switch (area)
            {
                case HomeArea.Garden: return OfferArt.Load("Plant");
                case HomeArea.Playroom: return OfferArt.Load("ToyChest");
                case HomeArea.Kitchen: return OfferArt.Load("TreatJar");
                case HomeArea.Bedroom: return OfferArt.Load("Lamp");
                case HomeArea.Pool: return OfferArt.Load("Pool");
                default: return OfferArt.Load("CatTree");
            }
        }

        private static bool RoadSeen
        {
            get => PlayerPrefs.GetInt(RoadSeenKey, 0) == 1;
            set
            {
                PlayerPrefs.SetInt(RoadSeenKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        // The ring, under the room's top bar: shown in a pet's room or the nursery while an area is left to build.
        private void UpdateNextUp()
        {
            if (household == null || header == null)
                return;
            if (nextUp == null)
                nextUp = new NextUpRing(header.transform, TapNextUp);
            var target = GoalTarget(GuideBuilt, GuideGoals);
            var shown = target.HasValue && starPill != null && starPill.gameObject.activeSelf &&
                (view == HouseholdView.PetRoom || view == HouseholdView.Nursery);
            nextUp.Root.gameObject.SetActive(shown);
            if (shown)
                nextUp.Show(target.Value.Area, target.Value.Goals, target.Value.Need, target.Value.Share, target.Value.Ready);
        }

        private void TapNextUp()
        {
            var target = GoalTarget(GuideBuilt, GuideGoals);
            if (target == null || !target.Value.Ready)
            {
                ShowRoad();
                return;
            }

            BuildFromGuide(target.Value.Area);
        }

        // Builds the area the goals have opened, then celebrates it. A preview's display-only goals celebrate without saving.
        private void BuildFromGuide(HomeArea area)
        {
            HomeArea? built;
            try
            {
                built = household.BuildHomeArea();
            }
            catch (Exception error)
            {
                ReportFailure(error, "That room couldn't be saved. Please try again.");
                return;
            }

            if (built.HasValue)
            {
                FloatHearts(8, "Home");
                Sfx("levelup", 0.8f);
                UpdateStarPill();
                RefreshHomeProps();
                ShowUnlock(built.Value);
            }
            else if (PreviewGoals > 0)
            {
                ShowUnlock(area);
            }
        }

        private void ShowRoad()
        {
            if (household == null || safeArea == null)
                return;
            if (road == null)
                road = new GoalRoad(safeArea, CloseRoad, OpenJourneyFromRoad, TapRoadArea, GoalsFromRoad);
            var pet = FindCompanion(petSlot)?.PetState;
            var built = GuideBuilt;
            var goals = GuideGoals;
            var aim = GoalTarget(built, goals);
            road.Show(built, goals, view == HouseholdView.PetRoom ? PetPortrait(pet) : null,
                aim.HasValue ? AreaTip(aim.Value.Area, built, goals) : "Your dream home is all built! Well done.");
            RoadSeen = true;
        }

        // A tap on a stop of the road: builds the one that is ready, otherwise says what it brings and how to get there.
        private void TapRoadArea(HomeArea area)
        {
            var built = GuideBuilt;
            var goals = GuideGoals;
            var aim = GoalTarget(built, goals);
            if (aim.HasValue && aim.Value.Area == area && aim.Value.Ready)
            {
                CloseRoad();
                BuildFromGuide(area);
                return;
            }

            road?.SetTip(AreaTip(area, built, goals));
        }

        private void GoalsFromRoad()
        {
            CloseRoad();
            ShowGoals();
        }

        // How to move forward toward an area, in one or two short sentences.
        private string AreaTip(HomeArea area, int built, long goals)
        {
            var name = DreamHome.Name(area);
            var gift = DreamHome.Gift(area).ToLowerInvariant();
            if (DreamHome.IsBuilt(built, area))
                return $"{name} is built! {DreamHome.Gift(area)} now sits in your pets' rooms.";
            var aim = GoalTarget(built, goals);
            if (aim.HasValue && aim.Value.Area == area)
            {
                if (aim.Value.Ready)
                    return $"{name} is ready! Tap it to build {gift} for your pets.";
                var left = Math.Max(1, aim.Value.Need - goals);
                var next = NextGoalHint();
                var more = $"{name}: {left} more {(left == 1 ? "goal" : "goals")} to build {gift}.";
                return next == null
                    ? $"{more} Today's goals are all done. New ones come tomorrow!"
                    : $"{more} Finish today's goals in your pets' rooms. Next up: {next}.";
            }

            var index = (int)area;
            var before = index > 0 ? $", after the {DreamHome.Name(DreamHome.Areas[index - 1])}" : string.Empty;
            return $"{name} opens at {DreamHome.GoalsFor(area)} goals{before}. It brings {gift}.";
        }

        // Today's first goal still to do, as a short line ("Play 2 times"), or null once all are done.
        private string NextGoalHint()
        {
            var progress = household?.Progress;
            if (progress == null)
                return null;
            foreach (var goal in progress.Goals)
                if (!goal.Done)
                    return GoalText(goal.Kind, Math.Max(1, goal.Target - goal.Count)).ToLowerInvariant();
            return null;
        }

        private void CloseRoad() => road?.Hide();

        private void OpenJourneyFromRoad(int page)
        {
            CloseRoad();
            ShowJourney(page);
        }

        // An area built: confetti, its picture and gift, and the next stop with how far it is.
        private void ShowUnlock(HomeArea area)
        {
            if (safeArea == null)
                return;
            if (unlockCard == null)
                unlockCard = new UnlockCard(safeArea, CloseUnlock);
            var goals = GuideGoals;
            var built = Math.Max(GuideBuilt, (int)area + 1);
            unlockCard.Show(area, GoalTarget(built, goals));
        }

        // See it: back to the room, where the new prop now stands.
        private void CloseUnlock()
        {
            unlockCard?.Hide();
            if (view == HouseholdView.Badges)
                CloseJourney();
        }

        // Back closes the road or the celebration before anything else.
        private bool CloseGoalOverlays()
        {
            if (unlockCard != null && unlockCard.Shown)
            {
                CloseUnlock();
                return true;
            }

            if (road != null && road.Shown)
            {
                CloseRoad();
                return true;
            }

            return false;
        }

        // Every frame: the ring's place under the top stack and its pulse when full, and the overlays' motion.
        private void UpdateGoalGuide()
        {
            UpdateNextUp();
            if (nextUp != null && nextUp.Root.gameObject.activeSelf)
            {
                var below = routineStrip != null && routineStrip.Root.activeSelf ? StripGap + StripHeight : 0;
                nextUp.Root.anchoredPosition = new Vector2(-2, -below - 20);
                nextUp.Tick(Time.unscaledTime);
            }

            road?.Tick(Time.unscaledTime);
            unlockCard?.Tick(Time.unscaledTime, Time.unscaledDeltaTime);
        }

        // A white pill with a green tick and a count, like "3/9".
        private static Text GoalTag(RectTransform root, out Image ground, out Image tick)
        {
            ground = Surface(root, Color.white);
            SoftShapes.Pill(ground);
            Chunky(root.gameObject, WithAlpha(ShadowInk, 0.12f), 5);
            var dot = Box("Tick", root, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(8, -15), new Vector2(38, 15));
            tick = Surface(dot, GoalGreen);
            SoftShapes.Disc(tick);
            IconAt("Check", dot, "Check", Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, 20);
            var count = Label("Count", root, "", 26, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero,
                FontStyle.Bold);
            SetRole(count, TextRole.Heading);
            count.rectTransform.offsetMin = new Vector2(40, 0);
            count.rectTransform.offsetMax = new Vector2(-10, 0);
            return count;
        }

        // A small round badge on a picture's corner: a lock (still to open) or a tick (built).
        private static (GameObject Lock, GameObject Done) CornerBadges(RectTransform parent, float size)
        {
            GameObject Badge(string name, Color color, string icon)
            {
                var rim = Box(name, parent, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-size * 0.9f, -size * 0.1f),
                    new Vector2(size * 0.1f, size * 0.9f));
                SoftShapes.Disc(Surface(rim, Color.white));
                var inner = Box("Ground", rim, Vector2.zero, Vector2.one, new Vector2(4, 4), new Vector2(-4, -4));
                SoftShapes.Disc(Surface(inner, color));
                IconAt("Icon", rim, icon, Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, size * 0.5f);
                return rim.gameObject;
            }

            return (Badge("Lock", Ink, "Lock"), Badge("Done", GoalGreenDeep, "Check"));
        }

        // The ring: the next area's picture in a green ring that fills with goals, a house badge, and its count below.
        private sealed class NextUpRing
        {
            private const float Size = 124;
            private readonly Image fill;
            private readonly Image art;
            private readonly Image tagGround;
            private readonly Text tag;
            private bool ready;

            public RectTransform Root { get; }

            public NextUpRing(Transform header, Action tap)
            {
                Root = Box("Next Up", header, new Vector2(1, 0), new Vector2(1, 0), Vector2.zero, Vector2.zero);
                Root.pivot = new Vector2(1, 1);
                Root.sizeDelta = new Vector2(Size + 16, Size + 52);
                var ring = Box("Ring", Root, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-Size / 2, -Size),
                    new Vector2(Size / 2, 0));
                var ground = Surface(ring, Color.white);
                SoftShapes.Disc(ground);
                ground.raycastTarget = true;
                Chunky(ring.gameObject, WithAlpha(ShadowInk, 0.16f), 6);
                var track = Surface(Box("Track", ring, Vector2.zero, Vector2.one, new Vector2(5, 5), new Vector2(-5, -5)), GoalTrack);
                SoftShapes.Ring(track, false);
                fill = Surface(Box("Fill", ring, Vector2.zero, Vector2.one, new Vector2(5, 5), new Vector2(-5, -5)), GoalGreen);
                SoftShapes.Ring(fill, true);
                SoftShapes.Disc(Surface(Box("Inner", ring, Vector2.zero, Vector2.one, new Vector2(24, 24), new Vector2(-24, -24)), Mint));
                art = Surface(Box("Art", ring, Vector2.zero, Vector2.one, new Vector2(30, 30), new Vector2(-30, -30)), Color.white);
                art.preserveAspect = true;

                var house = Box("House", ring, Vector2.one, Vector2.one, new Vector2(-34, -34), new Vector2(6, 6));
                SoftShapes.Disc(Surface(house, Color.white));
                SoftShapes.Disc(Surface(Box("Ground", house, Vector2.zero, Vector2.one, new Vector2(4, 4), new Vector2(-4, -4)),
                    GoalGreenDeep));
                IconAt("Icon", house, "Home", Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, 20);

                var pill = Box("Count", Root, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-58, 4), new Vector2(58, 44));
                tag = GoalTag(pill, out tagGround, out _);

                var button = Root.gameObject.AddComponent<Button>();
                button.targetGraphic = ground;
                button.colors = Pressable();
                button.onClick.AddListener(Clicked);
                button.onClick.AddListener(() => tap());
                Root.gameObject.AddComponent<PressBounce>();
            }

            public void Show(HomeArea area, long goals, long need, float share, bool isReady)
            {
                ready = isReady;
                art.sprite = AreaArt(area);
                art.enabled = art.sprite != null;
                fill.fillAmount = share;
                fill.enabled = share > 0.01f;
                tag.text = $"{goals}/{need}";
                tagGround.color = isReady ? Coral : Color.white;
                tag.color = isReady ? Color.white : Ink;
            }

            // A full ring breathes, asking to be tapped.
            public void Tick(float now)
            {
                var ring = Root.GetChild(0);
                ring.localScale = Vector3.one * (ready ? 1 + 0.07f * Mathf.Abs(Mathf.Sin(now * 3.2f)) : 1);
            }
        }

        // The road: a sky over soft hills, the rule in one strip, the six areas zigzagging up from the pet, the other
        // journeys as chips, and Let's go.
        private sealed class GoalRoad
        {
            private const float PathTop = 252;
            private const float PathBottom = 412;
            private const float Node = 124;
            private const int DotsPerLeg = 4;

            private readonly RectTransform root;
            private readonly RectTransform path;
            private readonly RectTransform[] nodes = new RectTransform[DreamHome.Count];
            private readonly Image[] grounds = new Image[DreamHome.Count];
            private readonly Image[] arts = new Image[DreamHome.Count];
            private readonly GameObject[] locks = new GameObject[DreamHome.Count];
            private readonly GameObject[] dones = new GameObject[DreamHome.Count];
            private readonly RectTransform[] tags = new RectTransform[DreamHome.Count];
            private readonly Text[] counts = new Text[DreamHome.Count];
            private readonly Image[] tagGrounds = new Image[DreamHome.Count];
            private readonly RectTransform start;
            private readonly Image avatar;
            private readonly Image avatarPaw;
            private readonly RectTransform halo;
            private readonly RectTransform arrow;
            private readonly List<RectTransform> legs = new List<RectTransform>();
            private readonly List<RectTransform> dots = new List<RectTransform>();
            private float laidOut = -1;
            private readonly Text tip;
            private int target = -1;

            public bool Shown => root.gameObject.activeSelf;

            public GoalRoad(RectTransform safeArea, Action close, Action<int> openJourney, Action<HomeArea> tapArea, Action goals)
            {
                root = Box("Dream Home Road", safeArea, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                Surface(root, Hex(0xD3ECFB)).raycastTarget = true;
                Ellipse("Cloud", new Vector2(0.18f, 0.8f), new Vector2(300, 110), new Color(1, 1, 1, 0.5f));
                Ellipse("Cloud", new Vector2(0.86f, 0.66f), new Vector2(260, 96), new Color(1, 1, 1, 0.5f));
                Ellipse("Hill", new Vector2(0.15f, 0.42f), new Vector2(1200, 560), Hex(0xE4F5E8));
                Ellipse("Hill", new Vector2(0.95f, 0.3f), new Vector2(1100, 560), Hex(0xD9F1DF));
                Ellipse("Meadow", new Vector2(0.5f, 0.02f), new Vector2(1700, 700), Hex(0xFFF4DB));

                // Header: the big goal, as a picture and two words, and a close button.
                var badge = Box("Home Badge", root, new Vector2(0, 1), new Vector2(0, 1), new Vector2(30, -122), new Vector2(122, -30));
                SoftShapes.Disc(Surface(badge, GoalGreenDeep));
                Chunky(badge.gameObject, Hex(0x1F7A4E), 7);
                IconAt("Icon", badge, "Home", Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, 52);
                var title = Label("Title", root, "Dream home", 48, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero,
                    FontStyle.Bold);
                FitText(title, 32, 48);
                title.rectTransform.anchorMin = new Vector2(0, 1);
                title.rectTransform.offsetMin = new Vector2(140, -122);
                title.rectTransform.offsetMax = new Vector2(-130, -30);
                var shut = IconButton("Close road", root, "Close", close, Color.white);
                var shutRect = (RectTransform)shut.transform;
                shutRect.anchorMin = shutRect.anchorMax = Vector2.one;
                shutRect.offsetMin = new Vector2(-118, -122);
                shutRect.offsetMax = new Vector2(-30, -34);

                // The rule: every day, three ticks, then up the path.
                var rule = Box("Rule", root, new Vector2(0, 1), Vector2.one, new Vector2(30, -232), new Vector2(-30, -146));
                SoftShapes.Pill(Surface(rule, new Color(1, 1, 1, 0.8f)));
                var row = rule.gameObject.AddComponent<HorizontalLayoutGroup>();
                row.childAlignment = TextAnchor.MiddleCenter;
                row.spacing = 12;
                row.childControlWidth = true;
                row.childControlHeight = true;
                row.childForceExpandWidth = false;
                row.childForceExpandHeight = false;
                RuleText(rule, "Every day");
                for (var i = 0; i < 3; i++)
                {
                    var tick = Box("Tick", rule, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
                    SoftShapes.Disc(Surface(tick, i == 0 ? GoalGreen : Hex(0xD9D3E6)));
                    IconAt("Check", tick, "Check", Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, 24);
                    Sized(tick, 38);
                }

                var go = Box("Then", rule, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
                var arrowIcon = IconAt("Arrow", go, "Back", Ink, new Vector2(0.5f, 0.5f), Vector2.zero, 30);
                arrowIcon.rectTransform.localRotation = Quaternion.Euler(0, 0, 180);
                Sized(go, 34);
                RuleText(rule, "walk the path");
                // The rule opens today's goals: the ticks it shows.
                var ruleGround = rule.GetComponent<Image>();
                ruleGround.raycastTarget = true;
                var ruleButton = rule.gameObject.AddComponent<Button>();
                ruleButton.targetGraphic = ruleGround;
                ruleButton.colors = Pressable();
                ruleButton.onClick.AddListener(() => goals());

                path = Box("Path", root, Vector2.zero, Vector2.one, new Vector2(0, PathBottom), new Vector2(0, -PathTop));
                for (var i = 0; i < DreamHome.Count; i++)
                {
                    legs.Add(Leg());
                    for (var d = 0; d < DotsPerLeg; d++)
                    {
                        var dot = Box("Dot", path, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-5, -5), new Vector2(5, 5));
                        SoftShapes.Disc(Surface(dot, Hex(0xF2C98B)));
                        dots.Add(dot);
                    }
                }

                halo = Box("Next Glow", path, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                SoftShapes.Disc(Surface(halo, WithAlpha(GoalGreen, 0.4f)));
                for (var i = 0; i < DreamHome.Count; i++)
                {
                    var area = DreamHome.Areas[i];
                    nodes[i] = Box(DreamHome.Name(area), path, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                    grounds[i] = Surface(nodes[i], LockedGround);
                    SoftShapes.Disc(grounds[i]);
                    Chunky(nodes[i].gameObject, WithAlpha(ShadowInk, 0.14f), 7);
                    arts[i] = Surface(Box("Art", nodes[i], Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero), Color.white);
                    arts[i].rectTransform.anchorMin = new Vector2(0.16f, 0.16f);
                    arts[i].rectTransform.anchorMax = new Vector2(0.84f, 0.84f);
                    arts[i].preserveAspect = true;
                    (locks[i], dones[i]) = CornerBadges(nodes[i], 42);
                    tags[i] = Box("Count", nodes[i], new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-52, -52), new Vector2(52, -10));
                    counts[i] = GoalTag(tags[i], out tagGrounds[i], out _);
                    // A tap on a stop says how to get there, or builds it once ready.
                    grounds[i].raycastTarget = true;
                    var stop = nodes[i].gameObject.AddComponent<Button>();
                    stop.targetGraphic = grounds[i];
                    stop.colors = Pressable();
                    stop.onClick.AddListener(Clicked);
                    stop.onClick.AddListener(() => tapArea(area));
                }

                arrow = Box("Next Arrow", path, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-26, -26), new Vector2(26, 26));
                SoftShapes.Disc(Surface(arrow, Coral));
                Chunky(arrow.gameObject, CoralEdge, 5);
                var down = IconAt("Down", arrow, "Back", Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, 30);
                down.rectTransform.localRotation = Quaternion.Euler(0, 0, 90);

                // You are here: the pet's face at the foot of the path.
                start = Box("You", path, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                SoftShapes.Disc(Surface(start, Color.white));
                Chunky(start.gameObject, WithAlpha(ShadowInk, 0.18f), 7);
                var face = Box("Face", start, Vector2.zero, Vector2.one, new Vector2(8, 8), new Vector2(-8, -8));
                SoftShapes.Disc(Surface(face, Hex(0xFFE3A3)));
                face.gameObject.AddComponent<Mask>().showMaskGraphic = true;
                avatar = Surface(Box("Pet", face, Vector2.zero, Vector2.one, new Vector2(-6, -26), new Vector2(6, 6)), Color.white);
                avatar.preserveAspect = true;
                avatarPaw = IconAt("Paw", face, "Paw", Hex(0xA87A0E), new Vector2(0.5f, 0.5f), Vector2.zero, 56);

                // What to do next, in words, and the way to today's goals.
                var card = Box("Road Tip", root, Vector2.zero, new Vector2(1, 0), new Vector2(30, 266), new Vector2(-30, 400));
                SoftShapes.Radius(Surface(card, Color.white), Px(26));
                Chunky(card.gameObject, WithAlpha(ShadowInk, 0.12f), 6);
                tip = Label("Tip", card, "", 27, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                FitText(tip, 19, 27);
                tip.rectTransform.offsetMin = new Vector2(26, 8);
                tip.rectTransform.offsetMax = new Vector2(-232, -8);
                var today = ActionButton("Today's goals", card, 0, 1, 0, 0, goals, GoalGreenDeep, Color.white);
                var todayRect = (RectTransform)today.transform;
                todayRect.anchorMin = todayRect.anchorMax = new Vector2(1, 0.5f);
                todayRect.offsetMin = new Vector2(-214, -42);
                todayRect.offsetMax = new Vector2(-18, 42);
                SoftShapes.Pill(today.image);
                FitText(today.GetComponentInChildren<Text>(), 18, 26);

                // The other journeys, as chips that open them.
                var chips = Box("Other Journeys", root, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-330, 170), new Vector2(330, 250));
                Chip(chips, 0, "Rescue", "Paw", Peach, Hex(0xE2523F), () => openJourney(4));
                Chip(chips, 1, "Album", "Photo", Lilac, Hex(0x7A5AF0), () => openJourney(1));
                Chip(chips, 2, "Badges", "Star", Butter, Hex(0xE0A81E), () => openJourney(0));

                var lets = ActionButton("Let's go!", root, 0.08f, 0.92f, 40, 138, close, Coral, Color.white);
                SoftShapes.Pill(lets.image);
                Chunky(lets.gameObject, CoralEdge, 9);
                var label = lets.GetComponentInChildren<Text>();
                label.fontSize = 40;
                SetRole(label, TextRole.Heading);
                root.gameObject.SetActive(false);
            }

            private void Ellipse(string name, Vector2 at, Vector2 size, Color color)
            {
                var rect = Box(name, root, at, at, -size / 2, size / 2);
                SoftShapes.Disc(Surface(rect, color));
            }

            private static void RuleText(RectTransform rule, string value)
            {
                var text = Label(value, rule, value, 30, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.zero, Vector2.zero,
                    FontStyle.Bold);
                SetRole(text, TextRole.Heading);
                text.horizontalOverflow = HorizontalWrapMode.Overflow;
            }

            private static void Sized(RectTransform rect, float size)
            {
                var element = rect.gameObject.AddComponent<LayoutElement>();
                element.preferredWidth = size;
                element.preferredHeight = size;
            }

            private RectTransform Leg()
            {
                var leg = Box("Road", path, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                SoftShapes.Pill(Surface(leg, Color.white));
                return leg;
            }

            private static void Chip(RectTransform row, int index, string name, string icon, Color tint, Color ink, Action tap)
            {
                const float width = 208, gap = 18;
                var left = index * (width + gap);
                var chip = Box(name, row, new Vector2(0, 0), new Vector2(0, 1), new Vector2(left, 0), new Vector2(left + width, 0));
                var ground = Surface(chip, Color.white);
                ground.raycastTarget = true;
                SoftShapes.Pill(ground);
                Chunky(chip.gameObject, WithAlpha(ShadowInk, 0.12f), 6);
                var disc = Box("Icon Ground", chip, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(10, -30), new Vector2(70, 30));
                SoftShapes.Disc(Surface(disc, tint));
                IconAt("Icon", disc, icon, ink, new Vector2(0.5f, 0.5f), Vector2.zero, 36);
                var label = Label("Label", chip, name, 28, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                SetRole(label, TextRole.Heading);
                FitText(label, 20, 28);
                label.rectTransform.offsetMin = new Vector2(80, 0);
                label.rectTransform.offsetMax = new Vector2(-12, 0);
                var button = chip.gameObject.AddComponent<Button>();
                button.targetGraphic = ground;
                button.colors = Pressable();
                button.onClick.AddListener(Clicked);
                button.onClick.AddListener(() => tap());
                chip.gameObject.AddComponent<PressBounce>();
            }

            public void SetTip(string text) => tip.text = text;

            public void Show(int built, long goals, Sprite pet, string tipText)
            {
                tip.text = tipText;
                var aim = GoalTarget(built, goals);
                target = aim.HasValue ? (int)aim.Value.Area : -1;
                for (var i = 0; i < DreamHome.Count; i++)
                {
                    var area = DreamHome.Areas[i];
                    var done = DreamHome.IsBuilt(built, area);
                    var next = i == target;
                    grounds[i].color = done ? DreamHomePage.Tint(area) : next ? Mint : LockedGround;
                    arts[i].sprite = AreaArt(area);
                    arts[i].enabled = arts[i].sprite != null;
                    arts[i].color = done || next ? Color.white : LockedArt;
                    locks[i].SetActive(!done && !next);
                    dones[i].SetActive(done);
                    tags[i].gameObject.SetActive(!done);
                    counts[i].text = next ? $"{aim.Value.Goals}/{aim.Value.Need}" : DreamHome.GoalsFor(area).ToString();
                    tagGrounds[i].color = next && aim.Value.Ready ? Coral : Color.white;
                    counts[i].color = next && aim.Value.Ready ? Color.white : Ink;
                }

                avatar.sprite = pet;
                avatar.enabled = pet != null;
                avatarPaw.enabled = pet == null;
                halo.gameObject.SetActive(target >= 0);
                arrow.gameObject.SetActive(target >= 0);
                laidOut = -1;
                root.SetAsLastSibling();
                root.gameObject.SetActive(true);
            }

            public void Hide() => root.gameObject.SetActive(false);

            // Where each stop sits: zigzagging up from the pet at the foot of the path.
            private Vector2 Spot(int index, Vector2 size)
            {
                if (index < 0)
                    return new Vector2(0, -size.y * 0.44f);
                var x = (index % 2 == 0 ? -0.23f : 0.23f) * size.x;
                var y = (-0.29f + index * 0.148f) * size.y;
                return new Vector2(x, y);
            }

            public void Tick(float now)
            {
                if (!Shown)
                    return;
                // Above the present and the hand hints, which lift themselves to the top every frame.
                root.SetAsLastSibling();
                var size = path.rect.size;
                if (!Mathf.Approximately(size.y, laidOut))
                    Layout(size);
                if (target < 0)
                    return;
                var spot = nodes[target].anchoredPosition;
                var node = nodes[target].sizeDelta.x;
                arrow.anchoredPosition = spot + new Vector2(0, node / 2 + 40 + 8 * Mathf.Abs(Mathf.Sin(now * 3f)));
                halo.localScale = Vector3.one * (1 + 0.05f * Mathf.Sin(now * 2.4f));
            }

            private void Layout(Vector2 size)
            {
                laidOut = size.y;
                var scale = Mathf.Clamp(size.y / 960f, 0.62f, 1f);
                var startSize = 150 * scale;
                start.anchoredPosition = Spot(-1, size);
                start.sizeDelta = Vector2.one * startSize;
                for (var i = 0; i < DreamHome.Count; i++)
                {
                    var node = (i == target ? Node * 1.2f : Node) * scale;
                    nodes[i].anchoredPosition = Spot(i, size);
                    nodes[i].sizeDelta = Vector2.one * node;
                    tags[i].localScale = Vector3.one * Mathf.Max(0.8f, scale);
                }

                if (target >= 0)
                {
                    halo.anchoredPosition = nodes[target].anchoredPosition;
                    halo.sizeDelta = Vector2.one * (nodes[target].sizeDelta.x + 34);
                }

                // A white road between the stops, dotted down its middle.
                for (var i = 0; i < DreamHome.Count; i++)
                {
                    var from = Spot(i - 1, size);
                    var to = Spot(i, size);
                    var delta = to - from;
                    var leg = legs[i];
                    leg.anchoredPosition = (from + to) / 2;
                    leg.sizeDelta = new Vector2(delta.magnitude + 40 * scale, 40 * scale);
                    leg.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
                    for (var d = 0; d < DotsPerLeg; d++)
                        dots[i * DotsPerLeg + d].anchoredPosition = Vector2.Lerp(from, to, (d + 1f) / (DotsPerLeg + 1));
                }
            }
        }

        // The celebration: confetti over a dimmed room, the area's picture on a white card, its gift, the next stop with
        // its count and bar, and See it.
        private sealed class UnlockCard
        {
            private static readonly Color[] Confetti =
                { Hex(0xFFC93C), Hex(0x3FA9F5), Hex(0xFF6B5B), Hex(0x8B6CFF), Hex(0x5BD69B), Hex(0xFF8FA3) };

            private readonly RectTransform root;
            private readonly RectTransform card;
            private readonly Image art;
            private readonly Text title;
            private readonly Image giftArt;
            private readonly Text gift;
            private readonly RectTransform teaser;
            private readonly Image nextArt;
            private readonly Text nextName;
            private readonly RectTransform nextFill;
            private readonly Text nextCount;
            private readonly List<(RectTransform Piece, Vector2 Velocity, float Spin)> pieces =
                new List<(RectTransform, Vector2, float)>();
            private float shownAt;

            public bool Shown => root.gameObject.activeSelf;

            public UnlockCard(RectTransform safeArea, Action close)
            {
                root = Box("Unlock", safeArea, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                Surface(root, WithAlpha(Ink, 0.5f)).raycastTarget = true;
                for (var i = 0; i < 22; i++)
                {
                    var piece = Box("Confetti", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-7, -12), new Vector2(7, 12));
                    SoftShapes.Radius(Surface(piece, Confetti[i % Confetti.Length]), 3);
                    pieces.Add((piece, Vector2.zero, 0));
                }

                card = Box("Card", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-316, -330), new Vector2(316, 300));
                Chunky(Card(card, Paper, Px(36), 0).gameObject, WithAlpha(ShadowInk, 0.22f), 12);

                var glow = Box("Glow", card, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-142, -142), new Vector2(142, 142));
                SoftShapes.Disc(Surface(glow, WithAlpha(GoalGreen, 0.4f)));
                var disc = Box("Picture", card, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-120, -120), new Vector2(120, 120));
                SoftShapes.Disc(Surface(disc, Color.white));
                SoftShapes.Disc(Surface(Box("Ground", disc, Vector2.zero, Vector2.one, new Vector2(12, 12), new Vector2(-12, -12)), Mint));
                art = Surface(Box("Art", disc, Vector2.zero, Vector2.one, new Vector2(38, 38), new Vector2(-38, -38)), Color.white);
                art.preserveAspect = true;

                title = Label("Title", card, "", 58, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                FitText(title, 36, 58);
                PlaceFromTop(title.rectTransform, 0, 1, 136, 210, 24, 24);

                // The gift it brings: a yellow pill with the prop's picture.
                var giftPill = Box("Gift", card, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-200, -306), new Vector2(200, -228));
                SoftShapes.Pill(Surface(giftPill, Butter));
                var giftDisc = Box("Gift Picture", giftPill, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(10, -29), new Vector2(68, 29));
                SoftShapes.Disc(Surface(giftDisc, Color.white));
                giftArt = Surface(Box("Art", giftDisc, Vector2.zero, Vector2.one, new Vector2(9, 9), new Vector2(-9, -9)), Color.white);
                giftArt.preserveAspect = true;
                gift = Label("Gift Name", giftPill, "", 32, Hex(0x6B4A00), TextAnchor.MiddleCenter, Vector2.zero, Vector2.one,
                    Vector2.zero, FontStyle.Bold);
                FitText(gift, 22, 32);
                SetRole(gift, TextRole.Heading);
                gift.rectTransform.offsetMin = new Vector2(76, 0);
                gift.rectTransform.offsetMax = new Vector2(-18, 0);

                // Next stop: its locked picture, its name, a bar and the count.
                teaser = Box("Next", card, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(teaser, 0, 1, 336, 470, 28, 28);
                SoftShapes.Radius(Surface(teaser, Hex(0xF4F1FA)), Px(24));
                var nextDisc = Box("Next Picture", teaser, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(18, -50), new Vector2(118, 50));
                SoftShapes.Disc(Surface(nextDisc, Color.white));
                nextArt = Surface(Box("Art", nextDisc, Vector2.zero, Vector2.one, new Vector2(18, 18), new Vector2(-18, -18)), LockedArt);
                nextArt.preserveAspect = true;
                CornerBadges(nextDisc, 36).Done.SetActive(false);
                nextName = Label("Next Name", teaser, "", 32, Ink, TextAnchor.LowerLeft, Vector2.zero, Vector2.one, Vector2.zero,
                    FontStyle.Bold);
                FitText(nextName, 22, 32);
                SetRole(nextName, TextRole.Heading);
                nextName.rectTransform.anchorMin = new Vector2(0, 0.5f);
                nextName.rectTransform.offsetMin = new Vector2(136, 2);
                nextName.rectTransform.offsetMax = new Vector2(-136, -10);
                var track = Box("Track", teaser, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(136, -30), new Vector2(-136, -10));
                SoftShapes.Pill(Surface(track, Hex(0xE2DCEE)));
                nextFill = Box("Fill", track, Vector2.zero, new Vector2(0, 1), Vector2.zero, Vector2.zero);
                SoftShapes.Pill(Surface(nextFill, GoalGreen));
                var countBox = Box("Next Count", teaser, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-126, -22), new Vector2(-16, 22));
                nextCount = GoalTag(countBox, out var countGround, out _);
                countGround.color = Color.white;

                var see = ActionButton("See it", card, 0.06f, 0.94f, 32, 126, close, Coral, Color.white);
                SoftShapes.Pill(see.image);
                Chunky(see.gameObject, CoralEdge, 9);
                var label = see.GetComponentInChildren<Text>();
                label.fontSize = 40;
                SetRole(label, TextRole.Heading);
                root.gameObject.SetActive(false);
            }

            public void Show(HomeArea area, (HomeArea Area, long Goals, long Need, float Share, bool Ready)? next)
            {
                art.sprite = AreaArt(area);
                art.enabled = art.sprite != null;
                giftArt.sprite = art.sprite;
                giftArt.enabled = art.enabled;
                title.text = DreamHome.Name(area) + " open!";
                var present = DreamHome.Gift(area);
                gift.text = "+ " + (present.StartsWith("A ", StringComparison.Ordinal) ? present.Substring(2) : present);
                teaser.gameObject.SetActive(next.HasValue);
                if (next.HasValue)
                {
                    nextArt.sprite = AreaArt(next.Value.Area);
                    nextArt.enabled = nextArt.sprite != null;
                    nextName.text = "Next: " + DreamHome.Name(next.Value.Area);
                    nextFill.anchorMax = new Vector2(next.Value.Share, 1);
                    nextFill.gameObject.SetActive(next.Value.Share > 0.03f);
                    nextCount.text = $"{next.Value.Goals}/{next.Value.Need}";
                }

                // Confetti scattered over the top of the screen, drifting down.
                var size = root.rect.size;
                for (var i = 0; i < pieces.Count; i++)
                {
                    var piece = pieces[i].Piece;
                    piece.anchoredPosition = new Vector2(UnityEngine.Random.Range(-0.48f, 0.48f) * size.x,
                        UnityEngine.Random.Range(0.1f, 0.62f) * size.y);
                    piece.localRotation = Quaternion.Euler(0, 0, UnityEngine.Random.Range(0, 360f));
                    pieces[i] = (piece, new Vector2(UnityEngine.Random.Range(-30f, 30f), -UnityEngine.Random.Range(70f, 150f)),
                        UnityEngine.Random.Range(-160f, 160f));
                }

                shownAt = Time.unscaledTime;
                root.SetAsLastSibling();
                root.gameObject.SetActive(true);
            }

            public void Hide() => root.gameObject.SetActive(false);

            public void Tick(float now, float delta)
            {
                if (!Shown)
                    return;
                root.SetAsLastSibling();
                // The card springs in, then the confetti keeps falling and wraps back to the top.
                var k = Mathf.Clamp01((now - shownAt) / 0.35f) - 1;
                card.localScale = Vector3.one * Mathf.Max(0.01f, 1 + 2.7f * k * k * k + 1.7f * k * k);
                var half = root.rect.size / 2;
                foreach (var (piece, velocity, spin) in pieces)
                {
                    var at = piece.anchoredPosition + velocity * delta;
                    if (at.y < -half.y - 20)
                        at.y = half.y + 20;
                    piece.anchoredPosition = at;
                    piece.localRotation *= Quaternion.Euler(0, 0, spin * delta);
                }
            }
        }
    }
}
