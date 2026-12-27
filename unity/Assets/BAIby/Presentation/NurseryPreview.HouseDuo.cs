using System;
using System.Collections.Generic;
using BAIby.Character;
using BAIby.Simulation;
using BAIby.Simulation.Pets;
using UnityEngine;
using UnityEngine.UI;

namespace BAIby.Presentation
{
    // What two pets of the Big House do together. A playdate the player asked for (they meet in the middle, romp, race round the
    // rug and sit down side by side), and what friends do by themselves: with one heart they go and sit with each other, with
    // two they race, and best friends lie down side by side. How close they are shows as three hearts over the two of them.
    public sealed partial class NurseryPreview
    {
        private sealed partial class HouseStage
        {
            // How far apart two sit face to face, and close together.
            private const float FaceToFace = 158, SideBySide = 126;
            // How long the hearts show.
            private const float BondFor = 2.6f;

            private static readonly Vector2 Meeting = new Vector2(HousePlan.Centre, 1165);

            // One thing after another: each begins when the one before is done, or has taken too long.
            private readonly Queue<(Action Begin, Func<bool> Done, float AtMost)> steps = new Queue<(Action, Func<bool>, float)>();
            private Func<bool> stepDone;
            private float stepTime, stepAtMost;
            private Dweller first, second;
            private bool playdate;
            private Action afterDuo;
            // Until friends do something by themselves again.
            private float nextVisit = 6;

            // The two that come closer during a call, and the hearts over them.
            private FriendStep expected;
            private Dweller bondLeft, bondRight;
            private float bondFrom, bondTo, bondTime = -1;
            private RectTransform bond;
            private CanvasGroup bondFade;
            private readonly Image[] bondFills = new Image[Housemates.MostHearts];

            // Two are on a playdate the player asked for.
            public bool OnPlaydate => playdate && first != null;
            // There are hearts to show yet, or they show now.
            public bool Bonding => expected != null || bondTime >= 0;

            private int HeartsOf(Dweller one, Dweller other) => game.household.Housemates.HeartsOf(one.Slot, other.Slot);

            private bool InDuo(Dweller one) => one == first || one == second;

            private Dweller Find(int slot) => dwellers.Find(one => one.Slot == slot);

            // ---- A playdate

            // `then`: when they are done and the hearts have shown.
            public void Playdate(FriendStep step, Action then)
            {
                Rest();
                var (one, other) = (Find(step.First), Find(step.Second));
                if (one == null || other == null)
                {
                    then();
                    return;
                }

                Gather();
                (first, second) = one.Pet.At.x <= other.Pet.At.x ? (one, other) : (other, one);
                (playdate, afterDuo) = (true, then);
                Watch();
                Then(() => Meet(FaceToFace, HouseAct.Romp, true), BothThere, 7);
                Then(() => Hearts(2), () => stepTime > 2.2f, 9);
                Race(3);
                Then(() => Meet(SideBySide, HouseAct.Sit, true), BothThere, 5);
                Then(() => ShowBond(first, second, (float)step.From, (float)step.To), () => !Bonding, 6);
                Next(0);
            }

            // The others leave the two the middle: each sits down at the nearest free place around it. A hamster watches from
            // its home.
            private void Watch()
            {
                var places = new List<Vector2>(HousePlan.Audience);
                foreach (var one in dwellers)
                {
                    if (InDuo(one) || one.Pet.Species == Species.Hamster)
                        continue;
                    var at = places[0];
                    foreach (var place in places)
                        if ((place - one.Pet.At).sqrMagnitude < (at - one.Pet.At).sqrMagnitude)
                            at = place;
                    places.Remove(at);
                    one.Pet.Go(at, one.Pet.Walks ? HouseAct.Sit : HouseAct.Pose, at.x > Meeting.x, true, 0.4f * (float)random.NextDouble());
                }
            }

            private void Then(Action begin, Func<bool> done, float atMost) => steps.Enqueue((begin, done, atMost));

            // Face to face in the middle, whoever does not walk set down there.
            private void Meet(float apart, HouseAct act, bool hurry)
            {
                Send(first, -1);
                Send(second, 1);

                void Send(Dweller one, int side) => one.Pet.Go(Meeting + new Vector2(side * apart / 2, one.Pet.Walks ? 0 : 14),
                    one.Pet.Walks ? act : HouseAct.Pose, side > 0, hurry);
            }

            private bool BothThere() => There(first) && There(second);

            private static bool There(Dweller one) => one.Pet.Walks ? one.Pet.SettledFor > 0.35f : one.Pet.Posed;

            // Round the rug, one after the other; the one behind catches up at every turn. One that does not walk is run round.
            private void Race(int legs)
            {
                if (!first.Pet.Walks && !second.Pet.Walks)
                    return;
                var way = random.Next(2) * 2 - 1;
                for (var i = 0; i < legs; i++)
                {
                    var side = i % 2 == 0 ? way : -way;
                    var row = Meeting.y + (i % 2 == 0 ? -105 : 95);
                    Then(() =>
                    {
                        var ahead = first.Pet.Walks && (!second.Pet.Walks || (first.Pet.At.x - second.Pet.At.x) * side >= 0) ? first : second;
                        var behind = ahead == first ? second : first;
                        ahead.Pet.Go(new Vector2(Meeting.x + side * 285, row), HouseAct.Romp, side > 0, true, 0, true);
                        if (behind.Pet.Walks)
                            behind.Pet.Go(new Vector2(Meeting.x + side * 130, row + 12), HouseAct.Romp, side < 0, true, 0.16f, true);
                    }, () => (!first.Pet.Walks || first.Pet.Settled) && (!second.Pet.Walks || second.Pet.Settled), 3);
                }
            }

            private void Hearts(int each)
            {
                foreach (var one in new[] { first, second })
                    for (var i = 0; i < each; i++)
                        Rise("Heart", Art("Heart"), one.Pet.At + new Vector2(random.Next(-26, 27), -one.Pet.Tall * 0.8f), 34, FloatLife,
                            0.1f + 0.45f * i + (one == first ? 0 : 0.2f));
            }

            private void Next(float dt)
            {
                stepTime += dt;
                if (stepDone != null && !stepDone() && stepTime < stepAtMost)
                    return;
                if (steps.Count == 0)
                {
                    var then = afterDuo;
                    EndDuo(true);
                    then?.Invoke();
                    return;
                }

                var (begin, done, atMost) = steps.Dequeue();
                (stepDone, stepAtMost, stepTime) = (done, atMost, 0);
                begin();
            }

            // `release`: they go back to what they like.
            private void EndDuo(bool release)
            {
                steps.Clear();
                stepDone = null;
                afterDuo = null;
                if (release && first != null)
                    foreach (var one in dwellers)
                        if (InDuo(one) || playdate)
                            one.Pet.Roam(one == first ? 0 : 0.8f + 2.5f * (float)random.NextDouble());

                (first, second, playdate) = (null, null, false);
                nextVisit = 9 + 9 * (float)random.NextDouble();
            }

            private void TickDuo(float dt)
            {
                if (first != null)
                {
                    Next(dt);
                    return;
                }

                if (now != null || Posing || game.PickingFriends)
                    return;
                nextVisit -= dt;
                if (nextVisit <= 0)
                    Visit();
            }

            // ---- What friends do by themselves

            // Two friends get together: the closer they are, the sooner it is them, and the more they do.
            private void Visit()
            {
                nextVisit = 4;
                var pairs = new List<(Dweller One, Dweller Other, int Hearts)>();
                var sum = 0;
                for (var i = 0; i < dwellers.Count; i++)
                    for (var j = i + 1; j < dwellers.Count; j++)
                    {
                        var (one, other) = (dwellers[i], dwellers[j]);
                        var hearts = HeartsOf(one, other);
                        if (hearts == 0 || !MayVisit(one) || !MayVisit(other) || !one.Pet.Walks && !other.Pet.Walks)
                            continue;
                        pairs.Add((one, other, hearts));
                        sum += hearts;
                    }

                var lot = random.Next(Mathf.Max(1, sum));
                foreach (var (one, other, hearts) in pairs)
                {
                    lot -= hearts;
                    if (lot >= 0)
                        continue;
                    if (Together(one, other) is Vector2 middle)
                        Visit(one, other, middle, hearts);
                    return;
                }
            }

            // A hamster keeps to its home, and whoever naps is left to it.
            private static bool MayVisit(Dweller one) => one.Pet.Species != Species.Hamster && (!one.Pet.Walks || one.Pet.Ready && one.Pet.Idles) &&
                !one.Pet.Drowsy && !one.Pet.Asleep;

            // The middle between two when they sit together, where nobody else is and a phone shows both: about half way, or
            // next to the one that does not walk.
            private Vector2? Together(Dweller one, Dweller other)
            {
                const float inView = HousePlan.HalfPhone - 190;
                var stays = !one.Pet.Walks ? one : !other.Pet.Walks ? other : null;
                var half = (one.Pet.At + other.Pet.At) / 2;
                for (var tries = 0; tries < 12; tries++)
                {
                    var middle = stays != null ? stays.Pet.At + new Vector2((tries % 2 == 0 ? -1 : 1) * FaceToFace / 2, 0)
                        : half + tries * new Vector2(random.Next(-30, 31), random.Next(-20, 21));
                    if (stays == null)
                        middle = new Vector2(Mathf.Clamp(middle.x, HousePlan.Centre - inView, HousePlan.Centre + inView),
                            Mathf.Clamp(middle.y, HousePlan.Floor.yMin, HousePlan.Floor.yMax));
                    var free = Mathf.Abs(middle.x - HousePlan.Centre) <= inView;
                    foreach (var by in dwellers)
                        free &= by == one || by == other || Mathf.Abs(by.Pet.At.x - middle.x) > 190 || Mathf.Abs(by.Pet.At.y - middle.y) > 60;
                    if (free)
                        return middle;
                }

                return null;
            }

            private void Visit(Dweller one, Dweller other, Vector2 middle, int hearts)
            {
                var stays = !one.Pet.Walks ? one : !other.Pet.Walks ? other : null;
                (first, second) = stays != null ? (stays == one) == (stays.Pet.At.x < middle.x) ? (one, other) : (other, one)
                    : one.Pet.At.x <= other.Pet.At.x ? (one, other) : (other, one);
                // Two who race do it more often than not, and best friends lie down together as often.
                var lot = random.NextDouble();
                var naps = hearts == Housemates.MostHearts && lot < 0.45;
                var races = !naps && stays == null && hearts >= 2 && lot < 0.85;
                Then(() => Both(middle, FaceToFace, naps ? HouseAct.Sit : HouseAct.Romp), Settled, 9);
                Then(() => Hearts(1), () => stepTime > (naps ? 0.8f : 2.4f), 4);
                if (races)
                {
                    // To the emptier side of the room and back.
                    var side = middle.x > HousePlan.Centre ? -1 : 1;
                    Then(() => Run(middle.x + side * 330, side), Settled, 4);
                    Then(() => Run(middle.x, -side), Settled, 4);
                    Then(() => { }, () => stepTime > 1.6f, 3);
                }

                if (naps)
                    Then(() => Both(middle, SideBySide, HouseAct.Sleep), () => stepTime > 17, 18);
                else
                    Then(() => Both(null, 0, HouseAct.Sit), () => stepTime > 4, 5);
                Next(0);

                bool Settled() => (first == stays || first.Pet.SettledFor > 0.4f) && (second == stays || second.Pet.SettledFor > 0.4f);

                // Left and right of a place, or where they are; the one that does not walk stays as it is.
                void Both(Vector2? place, float apart, HouseAct act)
                {
                    foreach (var pet in new[] { first, second })
                    {
                        if (pet == stays)
                            continue;
                        var half = pet == first ? -apart / 2 : apart / 2;
                        if (place is Vector2 to)
                            pet.Pet.Go(to + new Vector2(half, 0), act, pet == second, false);
                        else
                            pet.Pet.Stay(act, pet == second);
                    }
                }

                // One ahead, the other after it; they stay on the side they were.
                void Run(float x, int side)
                {
                    var (ahead, behind) = side > 0 ? (second, first) : (first, second);
                    var to = new Vector2(x, middle.y);
                    ahead.Pet.Go(to + new Vector2(side * FaceToFace / 2, 0), HouseAct.Romp, side > 0, true, 0, true);
                    behind.Pet.Go(to - new Vector2(side * FaceToFace / 2, 0), HouseAct.Romp, side < 0, true, 0.2f, true);
                }
            }

            // ---- Closer at dinner, in a game or in bed

            private void Expect(FriendStep step)
            {
                HideBond();
                expected = step;
            }

            private bool IsBetween(Dweller one, Dweller other) => expected != null &&
                (expected.First == one.Slot && expected.Second == other.Slot || expected.First == other.Slot && expected.Second == one.Slot);

            // The two that come closer eat side by side: one that walks takes the bowl next to the other's.
            private void SeatTogether()
            {
                if (expected == null || !(Find(expected.First) is Dweller one) || !(Find(expected.Second) is Dweller other))
                    return;
                if (!one.Pet.Walks)
                    (one, other) = (other, one);
                if (!one.Pet.Walks)
                    return;
                Dweller swaps = null;
                var nearest = Mathf.Abs(one.Bowl.x - other.Bowl.x) + 3 * Mathf.Abs(one.Bowl.y - other.Bowl.y);
                foreach (var by in dwellers)
                {
                    var far = Mathf.Abs(by.Bowl.x - other.Bowl.x) + 3 * Mathf.Abs(by.Bowl.y - other.Bowl.y);
                    if (by != other && by.Pet.Walks && far < nearest)
                        (swaps, nearest) = (by, far);
                }

                if (swaps != null)
                    (one.Bowl, swaps.Bowl) = (swaps.Bowl, one.Bowl);
            }

            // It is over: the hearts over the two that came closer.
            private void ShowExpected()
            {
                if (expected == null)
                    return;
                var step = expected;
                expected = null;
                if (Find(step.First) is Dweller one && Find(step.Second) is Dweller other)
                    ShowBond(one, other, (float)step.From, (float)step.To);
            }

            private void ShowBond(Dweller one, Dweller other, float from, float to)
            {
                if (bond == null)
                    BuildBond();
                (bondLeft, bondRight, bondFrom, bondTo, bondTime) = (one, other, from, to, 0);
                bond.gameObject.SetActive(true);
                bond.SetAsLastSibling();
                DrawBond(0);
            }

            private void HideBond()
            {
                expected = null;
                bondTime = -1;
                bondLeft = bondRight = null;
                if (bond != null)
                    bond.gameObject.SetActive(false);
            }

            private void BuildBond()
            {
                bond = Box("Friend Hearts", overhead, Vector2.up, Vector2.up, Vector2.zero, Vector2.zero);
                bond.pivot = new Vector2(0.5f, 0);
                bond.sizeDelta = new Vector2(196, 74);
                bondFade = bond.gameObject.AddComponent<CanvasGroup>();
                bondFade.blocksRaycasts = false;
                var pill = Surface(bond, Paper);
                SoftShapes.Pill(pill);
                Edge(pill, 3);
                for (var i = 0; i < bondFills.Length; i++)
                    bondFills[i] = HeartAt(bond, i, new Vector2((i - 1) * 56, 1), 50);
            }

            // Fills from what it was to what it is; a heart that is full gives a little jump.
            private void DrawBond(float dt)
            {
                if (bondTime < 0)
                    return;
                var before = bondTime;
                bondTime += dt;
                if (bondTime > BondFor)
                {
                    HideBond();
                    return;
                }

                const float from = 0.45f, during = 0.7f;
                var way = Mathf.SmoothStep(0, 1, (bondTime - from) / during);
                var close = Mathf.Lerp(bondFrom, bondTo, way);
                for (var i = 0; i < bondFills.Length; i++)
                {
                    bondFills[i].fillAmount = HeartFill(close - i);
                    var fresh = i < (int)bondTo && i >= (int)bondFrom;
                    var jump = fresh ? Mathf.Clamp01((bondTime - from - during) / 0.35f) : 0;
                    bondFills[i].transform.parent.localScale = Vector3.one * (1 + 0.35f * Mathf.Sin(Mathf.PI * jump));
                }

                if (before < from + during && bondTime >= from + during)
                    Sfx((int)bondTo > (int)bondFrom ? "chime" : "pop", (int)bondTo > (int)bondFrom ? 0.9f : 0.5f);
                bondFade.alpha = Mathf.Clamp01(Mathf.Min(bondTime * 6, (BondFor - bondTime) * 4));
                var (a, b) = (bondLeft.Pet, bondRight.Pet);
                var middle = (a.At + b.At) / 2;
                var top = Mathf.Min(a.At.y - a.Tall, b.At.y - b.Tall);
                bond.anchoredPosition = new Vector2(middle.x, -top + 16);
                bond.localScale = Vector3.one * (0.7f + 0.3f * Spring(bondTime / 0.3f));
            }
        }

        // One of three hearts in a row: its fill, over an empty one.
        private static Image HeartAt(RectTransform parent, int index, Vector2 at, float size)
        {
            var middle = new Vector2(0.5f, 0.5f);
            var empty = ArtAt("Heart " + (index + 1), parent, "HeartEmpty", middle, at, size);
            var fill = Surface(Box("Fill", empty.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero), Color.white);
            SetArt(fill, "Heart");
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Vertical;
            fill.fillOrigin = (int)Image.OriginVertical.Bottom;
            fill.fillAmount = 0;
            return fill;
        }

        // How much of a heart's picture to show for a share of it: its red begins and ends a little way in.
        private static float HeartFill(float share) => share <= 0 ? 0 : share >= 1 ? 1 : 0.19f + 0.63f * share;
    }
}
