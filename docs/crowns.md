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
| **Special** | 10 stars | two thirds as fast | 6 | 50 days |
| **Royal** | 1 bowl from a bag: 30 for $1.99 in the grown-ups' shop | half as fast | 10 | 30 days |

- The stars, or the royal bowl, go only when the pet eats. A pet that is still full costs nothing: its meal
  is a nibble of everyday food, and what it had before keeps working.
- What it had last is saved with the pet (`food` on `<unlocks>`). At night every pet gets hungry at the same pace, so none is too
  full for breakfast.
- **Royal pellets** (`food.royal-pellets`) come in bags of 30, the first card of the grown-ups' shop. A bag is used
  up, so it is never "owned": Restore can't bring it back, and the shop says so. Each payment brings its bag exactly once:
  `Pantry` saves the bowls and the payment's mark together, and only then is the store told (`StoreDesk`).
- They look like nothing else in the game: a golden goblet and a velvet pouch, purple cards with a gold edge (`RoyalCard`) and
  glitter, and stars over the pet when it eats them.
- Without a bag the royal bowl is pale and says where it comes from. The shop never opens from a meal.
- **Feed** asks which bowl whenever the pet would eat, also with too few stars, so that a player sees what there is to save for.
  A pet that is still full, and a new pet's very first meal, are fed at once.
- The dinner bell of the Big House serves everyday food.

## The crown

`PetCrown`: 300 points. Each day counts once, at the best bowl of that day, so any mix adds up. A day without a meal only
pauses the count; nothing is ever taken away.

In a playtest, **Next day** counts each day it skips as a day of everyday food for that pet, unless it was fed that day already.

Only meals **from the player's hand** count, also a small one. What the auto feeder serves never does. Royal pellets are the one
thing in the shop that brings a crown closer: 30 days instead of 60, still a day at a time.

A pet from before this feature starts with the days it has already been fully cared for, 5 points each. The most faithful ones
have their crown at once.

The day it is earned, a full screen shows the pet with its crown coming down (`CrownMoment`), once: `seen` is saved when it is
closed. Then the pet wears it in its room, walking about, asleep, and on Home.

## Crown coins

`CrownRecord`: every crowned pet gives one each three days. They wait for as long as it takes, and one tap collects them all,
in the pet's crown sheet or on Home. A pet that says goodbye leaves its coins with the household.

## Where it is

| Part | File |
| --- | --- |
| Rules | `Simulation/Pets/Crowns.cs` |
| The household's side | `Application/Household/HouseholdSession.Crowns.cs` |
| Saves | `<pantry royal="" bags=""/>`, `<crowns coins=""><pet slot points day worth crowned seen/></crowns>` in the household's file (`HouseholdManifestCodec`) |
| Screens | `Presentation/NurseryPreview.Crowns.cs` |
| Where the days are | the pet's Paw Power sheet ("Crown in 47 fed days"), which leads to the crown's own; each bowl in **Feed** |
| The crown on the pet | `Character/CrownOnHead.cs`; on the front drawing between the ears (`PetVisuals.HeadTop`), in side view by frame (`CatMotion/CrownSpots.cs`) |
| Pictures | `SpecialBowl`, `RoyalBowl`, `RoyalBag`, `CrownCoin` in `tools/ui/render_stickers.py` |
| Checks | `tests/Simulation/CrownChecks.cs`, `StoreChecks.cs` (bags), `tests/crown-spots.test.mjs` |

**New side-view art needs new crown spots:** run `python3 tools/pets/crown_spots.py` after `art/cat-motion` or `art/dog-motion`
changes. The checks fail until every look has them. A pose with no clear top of the head (on its back, curled up, shaking) shows
no crown; those frames are listed in the script.
