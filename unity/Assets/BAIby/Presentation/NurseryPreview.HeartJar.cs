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
    // The heart jar (docs/paw-power.md): the pets fill it on their own, asleep or awake. Home shows it filling; opening the
    // game after some hours away shows what they earned, and a tap collects it. Then the hearts wait to raise somebody a level.
    public sealed partial class NurseryPreview
    {
        // Hours of hearts that are worth stopping the player for when the game opens.
        private const double HeartsWorthTelling = 4;
        private HeartsCard heartsCard;
        // When the jar was last offered: closed without collecting, it waits on Home instead of coming back at every return.
        private DateTimeOffset? heartsOffered;

        private bool HeartsCardShown => heartsCard != null && heartsCard.Shown;

        // When the game opens or comes back: what was earned meanwhile, unless the player is in the middle of something.
        private void OfferHearts()
        {
            if (household == null || HeartsCardShown || CrownMomentShown || MeetCardShown || road?.Shown == true || unlockCard?.Shown == true ||
                !HeartsMayInterrupt ||
                heartsOffered.HasValue && Math.Abs((household.Now - heartsOffered.Value).TotalHours) < HeartsWorthTelling ||
                household.HeartJar.Hours < HeartsWorthTelling)
                return;
            heartsOffered = household.Now;
            ShowHearts(true);
        }

        // On Home, and in a room that is at rest or where a little moment has just opened, which waits behind the hearts.
        private bool HeartsMayInterrupt =>
            view == HouseholdView.Home ||
            view == HouseholdView.PetRoom && (petPanel == PetPanel.Care || petPanel == PetPanel.Moment) && !PetIsOut(petSlot) && !visit.Here ||
            view == HouseholdView.Nursery && session?.State != null && (activePanel == NurseryPanel.Care || activePanel == NurseryPanel.Moment);

        private void ShowHearts(bool afterTime)
        {
            var jar = household.HeartJar;
            if (jar.InJar <= 0)
                return;
            heartsCard ??= new HeartsCard(safeArea, CollectHearts, SpendHearts, LookAtGate);
            var hour = household.Now.Hour;
            var night = afterTime && hour >= 4 && hour < 12;
            var given = new List<(string Name, long Hearts, PetPicture Face)>();
            foreach (var companion in household.Companions)
            {
                if (companion.PetState != null && jar.Jar.TryGetValue(companion.Slot, out var its) && its >= 1)
                    given.Add((companion.Name, (long)Math.Floor(its), PictureOf(PetPortrait(companion.PetState))));
            }

            heartsCard.Show(night ? "Good morning!" : afterTime ? "Welcome back!" : "Your heart jar", jar.InJar,
                night ? "hearts earned while you slept" : afterTime ? "hearts earned while you were away" : "hearts from your pets",
                given.OrderByDescending(one => one.Hearts).ToList());
            Sfx("chime", 0.8f);
        }

        private void CollectHearts()
        {
            var had = household.Hearts;
            try
            {
                household.CollectHearts();
            }
            catch (Exception error)
            {
                heartsCard.Hide();
                ReportFailure(error, "The hearts couldn't be saved. Please try again.");
                return;
            }

            Sfx("present");
            var next = NextToRaise();
            LetVisitorsIn();
            heartsCard.Collected(had, household.Hearts, next?.Name, WaitingAtGate > 0);
            PaintPawChip();
            UpdateHomeDot();
            if (view == HouseholdView.Home)
                home.Refresh(household);
        }

        // The morning goes on at the garden gate.
        private void LookAtGate()
        {
            heartsCard.Hide();
            ShowHome();
            MeetVisitor(0);
        }

        // Who the hearts could raise: the pet whose room is open, or the one whose next level costs least.
        private HouseholdCompanion NextToRaise()
        {
            var can = household.CanRaise.Where(slot => !PetIsOut(slot)).ToList();
            return can.Count == 0 ? null : FindCompanion(view == HouseholdView.PetRoom && can.Contains(petSlot) ? petSlot : can[0]);
        }

        private void SpendHearts()
        {
            var next = NextToRaise();
            heartsCard.Hide();
            if (next == null)
                return;
            if (view != HouseholdView.PetRoom || petSlot != next.Slot)
                OpenCompanion(next.Slot);
            if (view == HouseholdView.PetRoom && petSlot == next.Slot)
                OpenPawPower();
        }

        private void UpdatePawPower()
        {
            heartsCard?.Tick(Time.unscaledTime, Time.unscaledDeltaTime);
            pawPanel?.Tick();
            UpdateCrowns();
        }

        // Home's card of the jar: how full it is, the hearts in it, climbing while you watch, and those to spend.
        private sealed class JarCard
        {
            public const float Height = 176;
            private const float Lead = 168;

            private readonly NurseryPreview game;
            private readonly RectTransform root;
            private readonly RectTransform art;
            private readonly Text count;
            private readonly Text detail;
            private readonly Image fill;
            private readonly Button collect;
            private readonly PriceTag purse;
            private float nextAt;
            private bool full;

            public JarCard(NurseryPreview game, RectTransform parent)
            {
                this.game = game;
                root = Box("Heart jar", parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                var ground = Surface(root, Blush);
                SoftShapes.Radius(ground, Px(22));
                Edge(ground, 3);
                art = ArtAt("Heart jar Art", root, "HeartJar", new Vector2(0, 0.5f), new Vector2(90, 0), 136).rectTransform;
                count = Label("Heart jar Count", root, "", 52, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                count.horizontalOverflow = HorizontalWrapMode.Overflow;
                PlaceFromTop(count.rectTransform, 0, 1, 16, 80, Lead, 220);
                var track = Box("Heart jar Bar", root, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                PlaceFromTop(track, 0, 1, 84, 110, Lead, 230);
                fill = Bar("Fill", track, Berry);
                detail = Label("Heart jar Detail", root, "", 25, Ink, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, Vector2.zero);
                FitText(detail, 20, 25);
                PlaceFromTop(detail.rectTransform, 0, 1, 116, 156, Lead, 226);
                purse = new PriceTag("Heart jar Purse", root, Vector2.one, new Vector2(-20, -42));
                collect = ActionButton("Collect hearts", root, 1, 1, 0, 0, () => game.ShowHearts(false), Fern, Ink);
                collect.GetComponentInChildren<Text>().text = "Collect";
                NurseryPreview.Place((RectTransform)collect.transform, new Vector2(1, 0), new Vector2(-20, 20), new Vector2(188, 78));
                root.gameObject.SetActive(false);
            }

            // False while no pet lives here.
            public bool Show()
            {
                var until = game.household.HeartsFullAt;
                root.gameObject.SetActive(until.HasValue);
                nextAt = Time.unscaledTime + 1;
                if (!until.HasValue)
                    return false;
                var jar = game.household.HeartJar;
                full = jar.IsFull;
                count.text = Number(jar.InJar);
                SetBar(fill, (float)(jar.Hours / HeartRecord.FullAfter));
                detail.text = full ? "The jar is full!" : "Full in " + ActionClock.Countdown(until.Value - game.household.Now);
                collect.gameObject.SetActive(jar.InJar > 0);
                purse.Show("Heart", Number(game.household.Hearts), Paper);
                return true;
            }

            public void Place(float top) => PlaceFromTop(root, 0, 1, top, top + Height);

            public void Tick()
            {
                if (!root.gameObject.activeInHierarchy)
                    return;
                if (Time.unscaledTime >= nextAt)
                    Show();
                // A full jar wiggles.
                var beat = Time.unscaledTime % 2.4f;
                art.localRotation = Quaternion.Euler(0, 0, full && beat < 0.6f ? 7 * Mathf.Sin(beat / 0.6f * Mathf.PI * 4) : 0);
            }
        }

        // What the pets earned, over the whole screen: the number counts up under turning rays, each pet with its share. Once
        // collected the hearts fly out of the jar and it shows how many there are to spend, and on whom.
        private sealed class HeartsCard
        {
            private const float ArtTop = 92, ArtSize = 250;
            private const float NumberTop = ArtTop + ArtSize + 14;
            private const float WordsTop = NumberTop + 128;
            private const float RowsTop = WordsTop + 66;
            private const float RowHeight = 92;
            private const int Most = 8;
            private const float ButtonHeight = 100;
            private const float CountTime = 1.1f;

            private readonly RectTransform root;
            private readonly RectTransform rays;
            private readonly Confetti confetti;
            private readonly RectTransform stack;
            private readonly RectTransform jar;
            private readonly Text title;
            private readonly Text number;
            private readonly Image heart;
            private readonly Text words;
            private readonly GameObject[] rows = new GameObject[Most];
            private readonly FaceDisc[] faces = new FaceDisc[Most];
            private readonly Text[] names = new Text[Most];
            private readonly Text[] shares = new Text[Most];
            private readonly Button collect;
            private readonly Button spend;
            private readonly Button later;
            private readonly Button gate;
            private readonly List<(RectTransform Rect, Vector2 Speed)> flying = new List<(RectTransform, Vector2)>();
            private float shownAt, countAt, burstAt = -10;
            private long from, to;
            private bool closing;

            public bool Shown => root.gameObject.activeSelf;

            public HeartsCard(RectTransform safeArea, Action collect, Action spend, Action look)
            {
                root = Box("Hearts", safeArea, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                Surface(Box("Sky", root, Vector2.zero, Vector2.one, new Vector2(-800, -800), new Vector2(800, 800)), Blush).raycastTarget = true;
                rays = Box("Rays", root, new Vector2(0.5f, 0.64f), new Vector2(0.5f, 0.64f), new Vector2(-1500, -1500), new Vector2(1500, 1500));
                Surface(rays, Hex(0xFFECEF));
                rays.gameObject.AddComponent<SunRays>();
                confetti = new Confetti(root);

                stack = Box("Earned", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                title = Label("Title", stack, "", 62, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                FitText(title, 40, 62);
                PlaceFromTop(title.rectTransform, 0, 1, 0, 88);
                jar = ArtAt("Jar", stack, "HeartJar", new Vector2(0.5f, 1), new Vector2(0, -ArtTop - ArtSize / 2), ArtSize).rectTransform;
                number = Label("Number", stack, "", 118, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                number.horizontalOverflow = HorizontalWrapMode.Overflow;
                PlaceFromTop(number.rectTransform, 0, 1, NumberTop, NumberTop + 128, 90, 0);
                heart = ArtAt("Heart", stack, "Heart", new Vector2(0.5f, 1), new Vector2(0, -NumberTop - 64), 88);
                words = Label("Words", stack, "", 31, Ink, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, Vector2.zero, FontStyle.Bold);
                FitText(words, 24, 31);
                PlaceFromTop(words.rectTransform, 0, 1, WordsTop, WordsTop + 46);
                for (var i = 0; i < Most; i++)
                {
                    var row = Box("Share " + i, stack, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
                    rows[i] = row.gameObject;
                    var paper = Surface(row, Paper);
                    SoftShapes.Pill(paper);
                    Edge(paper);
                    faces[i] = new FaceDisc("Face", row, new Vector2(0, 0.5f), new Vector2(39, 0), 66, Cream);
                    names[i] = Label("Name", row, "", 30, Ink, TextAnchor.MiddleLeft, new Vector2(84, 0), new Vector2(0.64f, 1), Vector2.zero,
                        FontStyle.Bold);
                    FitText(names[i], 20, 30);
                    shares[i] = Label("Hearts", row, "", 32, Ink, TextAnchor.MiddleRight, new Vector2(0, 0), Vector2.one, new Vector2(-26, 0),
                        FontStyle.Bold);
                }

                this.collect = Wide("Collect", collect, Fern);
                this.spend = Wide("Spend hearts", spend, Fern);
                later = Wide("Later", Hide, Paper);
                gate = Wide("Who's at the gate?", look, Paper);
                root.gameObject.SetActive(false);

                Button Wide(string name, Action tap, Color colour)
                {
                    var button = ActionButton(name, stack, 0, 1, 0, 0, tap, colour, Ink);
                    FitText(button.GetComponentInChildren<Text>(), 26, 40);
                    return button;
                }
            }

            public void Show(string heading, long hearts, string line, IReadOnlyList<(string Name, long Hearts, PetPicture Face)> given)
            {
                title.text = heading;
                words.text = line;
                // Two to a row once there are more than three.
                var columns = given.Count > 3 ? 2 : 1;
                for (var i = 0; i < Most; i++)
                {
                    rows[i].SetActive(i < given.Count);
                    if (i >= given.Count)
                        continue;
                    var top = RowsTop + i / columns * RowHeight;
                    var column = i % columns;
                    PlaceFromTop((RectTransform)rows[i].transform, columns == 1 ? 0.14f : column * 0.5f, columns == 1 ? 0.86f : column * 0.5f + 0.5f,
                        top, top + RowHeight - 14, column == 0 ? 0 : 7, columns == 2 && column == 0 ? 7 : 0);
                    names[i].text = given[i].Name;
                    shares[i].text = "+" + Number(given[i].Hearts);
                    faces[i].ShowPet(given[i].Face);
                }

                Layout((Math.Min(Most, given.Count) + columns - 1) / columns);
                collect.gameObject.SetActive(true);
                spend.gameObject.SetActive(false);
                later.gameObject.SetActive(false);
                gate.gameObject.SetActive(false);
                jar.gameObject.SetActive(true);
                closing = false;
                Count(0, hearts);
                shownAt = Time.unscaledTime;
                root.SetAsLastSibling();
                root.gameObject.SetActive(true);
                collect.Select();
            }

            private void Layout(int lines)
            {
                var buttons = RowsTop + lines * RowHeight + 26;
                PlaceFromTop((RectTransform)collect.transform, 0.12f, 0.88f, buttons, buttons + ButtonHeight);
                PlaceFromTop((RectTransform)spend.transform, 0.12f, 0.88f, buttons, buttons + ButtonHeight);
                foreach (var other in new[] { later, gate })
                {
                    var inset = other == later ? 0.28f : 0.18f;
                    PlaceFromTop((RectTransform)other.transform, inset, 1 - inset, buttons + ButtonHeight + 30, buttons + 2 * ButtonHeight + 16);
                }

                // The second button's room is kept from the start, so nothing jumps when it comes.
                var height = buttons + 2 * ButtonHeight + 16;
                stack.offsetMin = new Vector2(-StackWidth / 2, -height / 2);
                stack.offsetMax = new Vector2(StackWidth / 2, height / 2);
            }

            public void Collected(long had, long have, string next, bool visitors)
            {
                title.text = "Collected!";
                words.text = "hearts to spend";
                Count(had, have);
                foreach (var row in rows)
                    row.SetActive(false);
                collect.gameObject.SetActive(false);
                spend.gameObject.SetActive(next != null);
                later.gameObject.SetActive(next != null && !visitors);
                gate.gameObject.SetActive(visitors);
                gate.image.color = next == null ? Fern : Paper;
                if (next != null)
                    spend.GetComponentInChildren<Text>().text = "Level up " + next;
                closing = next == null && !visitors;
                Burst();
                confetti.Start();
            }

            private void Count(long start, long end)
            {
                from = start;
                to = end;
                countAt = Time.unscaledTime;
            }

            private void Burst()
            {
                Clear();
                burstAt = Time.unscaledTime;
                for (var i = 0; i < 16; i++)
                {
                    var piece = ArtAt("Flying heart", stack, "Heart", new Vector2(0.5f, 1), new Vector2(0, -ArtTop - ArtSize / 2),
                        UnityEngine.Random.Range(44, 80)).rectTransform;
                    var angle = (i + 0.5f) / 16 * Mathf.PI * 2;
                    flying.Add((piece, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * UnityEngine.Random.Range(420, 760)));
                }
            }

            private void Clear()
            {
                foreach (var (rect, _) in flying)
                    if (rect != null)
                        UnityEngine.Object.Destroy(rect.gameObject);
                flying.Clear();
            }

            public void Hide()
            {
                Clear();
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
                var k = Mathf.Clamp01((now - shownAt) / 0.35f) - 1;
                stack.localScale = Vector3.one * Mathf.Max(0.01f, (1 + 2.7f * k * k * k + 1.7f * k * k) * Mathf.Min(1, Fitting()));

                var t = Mathf.Clamp01((now - countAt) / CountTime);
                number.text = Number(from + (long)Math.Round((to - from) * (1 - Math.Pow(1 - t, 3))));
                heart.rectTransform.anchoredPosition = new Vector2(45 - TextWidth(number) / 2 - 58, heart.rectTransform.anchoredPosition.y);
                jar.localRotation = Quaternion.Euler(0, 0, 5 * Mathf.Sin(now * 3));
                jar.localScale = Vector3.one * (1 + 0.18f * Mathf.Sin(Mathf.PI * Mathf.Clamp01((now - burstAt) / 0.4f)));

                var age = now - burstAt;
                foreach (var (rect, speed) in flying)
                {
                    rect.anchoredPosition += speed * delta;
                    rect.localScale = Vector3.one * Mathf.Clamp01(1.2f - age);
                }

                if (age > 1.2f && flying.Count > 0)
                    Clear();
                if (closing && now - countAt > CountTime + 0.9f)
                    Hide();
            }

            // A small screen shows it all a little smaller.
            private float Fitting() => root.rect.height <= 0 ? 1 : (root.rect.height - 40) / Mathf.Max(1, stack.rect.height);
        }
    }
}
