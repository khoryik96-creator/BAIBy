# UI and progression overhaul

**Status: slices 1 to 5 built** (room tabs, star pill, goal bars, species portraits; `ActionClock` badges, the present chip, the care-star notice and Home's Today card; the Arcade's Bubble pop and tap hearts on a daily play allowance; upgrades; the Journey with a streak and seven claimable badges). The Journey has three pages: Badges (with the streak), Collection (six shelves) and Life path (a row per companion, `LifeStages`).

The goal: a cleaner, more modern look that is easy to read at a glance, and a game where progress is always visible and earning something always feels good. Some things are worth grinding by tapping; others wait on a timer, and every timer shows how long is left.

**The look has moved on.** These slices still hold, but every screen has since been redrawn in the
[Sticker book style](interface-style.md), which replaces what this plan says about colours, sheets and navigation.

## What the play-through found

### Interface

| # | Where | Problem |
| --- | --- | --- |
| 1 | Room top | Three floating strips stack up (name card, five need rings, six routine dots). The routine dots have no explanation, and the room art is covered. |
| 2 | Room bottom | 7 or 8 care tiles plus 2 or 3 buttons (Next day, Routine, Growth) on one sheet. Everything has the same weight, so nothing says "do this next". |
| 3 | Everywhere | Stars and level only appear on Home, as a small chip. Earning "+2 stars" shows as a toast and then disappears; nothing visibly fills up. |
| 4 | Sub-sheets (Feeding, Growth) | Opening one hides the Home, outfit and room buttons. The way back is labelled "Done" in some places and "Back" or "Home" in others. |
| 5 | Today's goals | Three flat grey rows with "1 of 3" text. No progress bars, nothing to claim, and no countdown to new goals. |
| 6 | Star Shop | Text-only buttons, most of them "Opens at level N". There are no pictures and almost nothing to buy early on. |
| 7 | Home | "Say goodbye" sits right under Visit, where a child can tap it. Half the screen is empty. |
| 8 | Pet picker | All five species show the same paw icon. "Here now" chips and 10 px help text. The "A pet" card text is cut off. |
| 9 | Rescue | The pets up for adoption are text rows with no portraits. |
| 10 | Messages | Long helper messages float over the room in a bubble and push into the art. |

### Progression and pacing

- **Stars** come from every care (+2, on time +5, photos +1) but stop silently at 120 a day. A player tapping Feed again sees nothing happen and no reason why.
- **Nothing shows a cooldown.** Presents (2 to 4 hours), photos (3 a day), meals ("Next meal in 3h 50m", shown only on the sheet subtitle), daily goals (reset at day start) and chapter moments (one a day) all run on hidden timers.
- **There is nothing to grind.** Mini-games give a "perfect" bonus but sit inside care actions that are limited by needs.
- **There is little to spend stars on.** Seven colours and outfits, gated by level, and no upgrades.
- **Progress is scattered.** It's split across the level chip, Growth, the Baby report, the Journal, chapter goals and the life album, with no single "how far have I come" screen.

## The plan

### A. A cleaner shell (slice 1)

1. **One header card in every room:** the name and stage on the left; a **level ring** (the carer level, filled by progress to the next level) and a **star counter** on the right. The five needs become one row of small rings inside the same card, and the routine dots fold into a single **"Next up: Dinner in 1h 20m"** chip.
2. **A bottom tab bar** in rooms: **Care · Play · Grow · Style · Home**. Each tab shows at most four big tiles, so the bottom sheet goes from 11 controls to 4 plus the tab bar. Playtest buttons (Next day) move into the developer drawer.
3. **Tiles show their state:**
   - **Ready:** a coloured tile with a soft pulse when the need is low.
   - **Cooling down:** a dimmed tile with a ring that drains and a countdown ("2h 10m").
   - **Daily limit:** a dimmed tile showing "2 of 3 today", with the countdown to tomorrow.
   - **Locked:** shows the level or age that opens it.
4. **Earned stars fly to the counter**, and the level ring fills. A level-up gets a full-screen moment.
5. **Consistent navigation:** every sheet has a back arrow at the top left and a grabber. Home and the tab bar always stay visible.
6. **Home:**
   - Companion cards with a mini need bar and a "needs you" dot.
   - A **Today** card with the goal bars, the next present timer and the streak.
   - "Say goodbye" moves into a "⋯" menu behind the grown-ups check.
7. **Pet picker and rescue:** a drawn portrait for each species and each candidate, larger text, and no clipped labels.

### B. Clear time gates (slice 2)

A pure `ActionClock` (Simulation) gives every action one state: **Ready**, **Cooling (until)**, **Limit (n of m, resets at)** or **Locked (why)**. The tiles, Home and notifications all read from it.

| Time-gated (with a visible timer) | Why it waits |
| --- | --- |
| Meals | Hunger and the routine window: "Next meal in 1h 20m". Feeding early still works, but the tile says "not hungry yet" and pays no stars. |
| Bath, nap and bed | Once per window. |
| Present | Every 2 to 4 hours, with a ring on the present spot. |
| Photos | 3 a day. |
| Daily goals | New goals at day start: "New goals in 6h". |
| Chapter moments, wants, vet | One a day, or as now. |
| Upgrades (see D) | Building takes real time, shown with a ring. |

**Always free and grindable:** cuddles and petting, Play mini-games and the Arcade (see C).

### C. Something to grind (slice 3)

1. **Tap play:** tapping the baby or pet fills a **combo meter** of hearts. Each full meter pays a heart; hearts add to Bond and give stars.
2. **Arcade tab** (under Play), with short tap games that are always playable:
   - **Bubble pop:** tap bubbles before they float away.
   - **Treat catch:** drag a bowl.
   - **Sock match:** a memory game.

   Each round pays stars by score.
3. **Generous but bounded:** the first 150 grind stars a day pay full rate; after that a round pays 1 star, and a chip says so ("Bonus stars left today: 40"). Nothing is ever taken away, and there are no paid skips. This keeps it fair for kids (Kids Category and Families rules).

### D. Upgrades (slice 4)

**As built:** four household upgrades with effects the game applies directly. The bottle, bath and bed upgrades below
would change care numbers in the simulation, and are left for later.

- **Present basket:** presents come 10 minutes sooner per level; at level 5 each holds 2 more stars.
- **Toy box:** Bubble pop lasts 3 seconds longer per level, with more golden bubbles.
- **Star jar:** 20 more full-rate play stars a day per level.
- **Cuddle cushion:** one tap fewer to fill a heart.

They cost 40, 90, 160, 250 and 400 stars. Levels 3 to 5 build for 10 minutes, 1 hour and 4 hours, one at a time
(`Upgrades`, `UpgradeChecks`, saved as `<upgrades levels="…" build="…" ready="…">`).

**First plan:**

Room items that level up with stars and make care better. Higher levels take real time to finish, shown with a ring.

| Item | Each level |
| --- | --- |
| Bottle or bowl | +5 to each meal |
| Bath | Wash fills more |
| Toy box | More play points and an extra Arcade game |
| Bed or basket | Naps restore more energy |
| Present basket | Presents come about 10 minutes sooner and are a little bigger |
| Photo frame | One more photo a day |

These are levels 1 to 5, with costs rising, for example 40, 90, 160, 250 and 400 stars. Levels 3 to 5 also take 10 minutes, 1 hour and 4 hours to finish. Upgrades are shared by the household. The Star Shop becomes **Shop**, with tabs: Upgrades, Looks and Room.

### E. One place for progress (slice 5)

A **Journey** screen, reached from the level ring:

1. The carer level bar, with the next unlock shown ("Level 4: Cherry outfit").
2. A **life path** for each companion: Newborn, then Sitter, Crawler, Walker, Toddler, Little kid, School kid, Teen and Grown up. Each stop shows its chapter goals as ticks.
3. **Badges** in bronze, silver and gold tiers. For example:
   - Meals given: 10, 100, 500
   - Presents opened
   - Perfect mini-games
   - Days in a row
   - Friends made
4. A **collection book**: outfits, coats, palettes, keepsakes and gifts, with "12 of 40" counts.
5. **Claim to collect:** finished goals and badges wait with a "Claim" button, so the reward is a deliberate tap with a little burst.
6. A **7-day streak calendar**, with a bigger present on day 7. Missing a day never resets anything already earned.

### F. Long-term goals

Weeks-long goals that only grow, never lapse:

1. **Dream home** (built): the Journey's **Home** page is a little house of six rooms under a roof: Garden, Playroom, Kitchen, Bedroom, Pool and Treehouse, built in that order. Each opens when enough daily goals have been met over the household's whole life (3, 9, 18, 30, 45 and 63; at most three a day, so the last is about three weeks of steady play away), and a tap on it builds it, free. A built room fills with colour and brings a drawn gift: a flower pot, a toy chest, a treat jar, a night lamp, a paddling pool and a climbing tree. They all stand in the Big House; a pet's own room has the flower pot and the newest one (`HomeProps`), so it stays clear. A quiet week only means the next room waits; nothing built is ever lost. Rules in `Simulation/Care/DreamHome.cs`, saved as `<dreamhome built="n">`.
2. **Rescue center** (built): the Journey's **Rescue** page. Volunteer at Little Paws once a day: the meet-and-greet game with the pet staying there. After three visits (any three days) a family adopts it, its photo goes on the wall (the newest six show; twelve are kept) and the next pet arrives: cats, dogs, rabbits and hamsters in turn, from the breeds the household can adopt. From its first visit on the guest is saved, so it stays the same pet whatever breeds open or names are given before its last. Titles at 1, 3, 6 and 10 pets helped (Kind helper, Foster friend, Rescue hero, Shelter of the year) pay 15, 25, 40 and 60 stars once. No room or purchase is needed, and nothing lapses. Rules in `Simulation/Pets/Shelter.cs`, saved as `<shelter>` with its guest and photos.
3. **Journey map** (built): the Journey's **Path** page is a winding trail of each companion's life, stop by stop (a baby's nine stages; a pet's Arrival, First trick, Grown, Adventure, Pet show, Best friend and Golden years), with name pills to switch companions.
4. **Collection album** (built): the Journey's **Album** page counts stickers across eight pages (pets met, medals, home rooms, rescued, looks, palettes, pet gifts, upgrades) with a total on top.

The Journey itself is five doors: Badges, Sticker album, Life paths, Dream home and Little Paws. Each opens a page of its own.

## Order of work

1. **Slice 1: the shell** (header, tab bar, tile states, star counter, level ring, Home and picker clean-up).
2. **Slice 2: `ActionClock`** and countdowns on every gated action.
3. **Slice 3: tap combo and Arcade**, with daily bonus stars.
4. **Slice 4: upgrades** and the new Shop.
5. **Slice 5: Journey**, with badges, the collection book and the streak.

Each slice is play-tested at 390 px and merged before the next starts.
