# Better food, crowns and crown coins

A pet that you feed by hand on enough days earns a **crown**. From then on it gives a **crown coin** every three days. Cats and
dogs can have better food, which keeps them full for longer and brings the crown closer:

> feed your pet each day → its crown → crown coins, for as long as it lives with you

Crown coins pay for [kittens and puppies](families.md) of two crowned parents, and later for legendary pets.

## Food

`PetFoods` in `Simulation/Pets/Crowns.cs`. Hamsters, rabbits and fish have their own food, which counts as everyday food.

| Bowl | Price | Hunger while awake | A day is worth | Crown after |
| --- | --- | --- | --- | --- |
| **Everyday** | free | as always | 5 | 60 days |
| **Special** | 1 bowl from a bag: 30 for $0.99 in the grown-ups' shop | two thirds as fast | 6 | 50 days |
| **Royal** | 1 bowl from a bag: 30 for $1.99 in the grown-ups' shop | half as fast | 10 | 30 days |

- **The switch.** Each cat and dog has one of the three foods as its own. **Feed** shows the three with a tick on the chosen one;
  a tap on another switches, also while the pet is still full, and it stays so until the next switch. The Feed button, the
  auto feeder and the dinner bell of the Big House then give that food. The feeder takes at most one bowl a day from a bag, and
  none for a pet that has its crown.
- With its bag empty a pet gets everyday food, and its choice waits for the next bag.
- A bowl goes only when the pet eats. A pet that is still full costs nothing: its meal is a nibble of everyday food, and what it
  had before keeps working.
- What it had last is saved with the pet (`food` on `<unlocks>`). At night every pet gets hungry at the same pace, so none is too
  full for breakfast.
- **Bags** (`food.special-pellets`, `food.royal-pellets`) hold 30 bowls and are the first two cards of the grown-ups' shop. A bag
  is used up, so it is never "owned": Restore can't bring it back, and the shop says so. Each payment brings its bag exactly once:
  `Pantry` saves the bowls and the payment's mark together, and only then is the store told (`StoreDesk`).
- Each has its look: Special is a blue bowl and bag on sea blue; Royal a golden goblet and a velvet pouch on purple with a gold edge
  and glitter, and stars over the pet when it eats them (`PelletCard`).
- Under a food without a bowl left **Get a bag** leads through the grown-ups' check to the shop. Nothing opens by itself.
- A new pet's very first meal is fed at once, without the sheet.

## The crown

`PetCrown`: 300 points. Each day counts once, at the best bowl of that day, so any mix adds up. A day without a meal only
pauses the count; nothing is ever taken away.

Small meals count as well, and so does a day on which only the auto feeder fed the pet, with the food it is switched to. Pellets are
the one thing in the shop that brings a crown closer, still a day at a time.

In a playtest, **Next day** counts each day it skips, and the one it leads to, as fed with the pet's own food (with empty bags
everyday food). "Day 60" on the name plate then always means a crown, also for a pet whose days were skipped in an older build.

A pet from before this feature starts with the days it has already been fully cared for, 5 points each. The most faithful ones
have their crown at once.

The day it is earned, a full screen shows the pet with its crown coming down (`CrownMoment`), once: `seen` is saved when it is
closed. Then the pet wears it in its room, walking about, asleep, on Home and in the Big House. A [hat](hats.md) takes its place while the pet wears one.

## Crown coins

`CrownRecord`: every crowned pet gives one each three days. They wait for as long as it takes, and one tap collects them all,
in the pet's crown sheet or on Home. A pet that says goodbye leaves its coins with the household.

## Where it is

| Part | File |
| --- | --- |
| Rules | `Simulation/Pets/Crowns.cs` |
| The household's side | `Application/Household/HouseholdSession.Crowns.cs` |
| Saves | `<pantry royal="" special="" bags=""><pet slot food/></pantry>`, `<crowns coins=""><pet slot points day worth crowned seen/></crowns>` in the household's file (`HouseholdManifestCodec`) |
| Screens | `Presentation/NurseryPreview.Crowns.cs` |
| Where the days are | the pet's Paw Power sheet ("Crown in 47 fed days"), which leads to the crown's own; each bowl in **Feed** |
| The crown on the pet | `Character/CrownOnHead.cs`; on the front drawing between the ears (`PetVisuals.HeadTop`), in side view by frame (`CatMotion/CrownSpots.cs`) |
| Pictures | `SpecialBowl`, `SpecialBag`, `RoyalBowl`, `RoyalBag`, `CrownCoin` in `tools/ui/render_stickers.py` |
| Checks | `tests/Simulation/CrownChecks.cs`, `StoreChecks.cs` (bags), `tests/crown-spots.test.mjs` |

**New side-view art needs new crown spots:** run `python3 tools/pets/crown_spots.py` after `art/cat-motion` or `art/dog-motion`
changes. The checks fail until every look has them. A pose with no clear top of the head (on its back, curled up, shaking) shows
no crown; those frames are listed in the script.
