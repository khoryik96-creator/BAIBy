# Better food, crowns and crown coins

A pet that you feed by hand on enough days earns a **crown**. From then on it gives a **crown coin** every three days. Cats and
dogs can have better food for stars, which keeps them full for longer and brings the crown closer:

> feed your pet each day → its crown → crown coins, for as long as it lives with you

Crown coins will pay for breeding (two crowned parents) and later for legendary pets. Until then they only collect.

## Food

`PetFoods` in `Simulation/Pets/Crowns.cs`. Hamsters, rabbits and fish have their own food, which counts as everyday food.

| Bowl | Price | Hunger while awake | A day is worth | Crown after |
| --- | --- | --- | --- | --- |
| **Everyday** | free | as always | 5 | 60 days |
| **Special** | 10 stars | two thirds as fast | 6 | 50 days |
| **Royal** | 30 stars | half as fast | 10 | 30 days |

- The price is in stars, never in money, and is taken only when the pet eats. A pet that is still full costs nothing: its meal
  is a nibble of everyday food, and what it had before keeps working.
- What it had last is saved with the pet (`food` on `<unlocks>`). At night every pet gets hungry at the same pace, so none is too
  full for breakfast.
- **Feed** asks which bowl only when there are stars for a better one and the pet would eat it. Otherwise it feeds at once.
- The dinner bell of the Big House serves everyday food.

## The crown

`PetCrown`: 300 points. Each day counts once, at the best bowl of that day, so any mix adds up. A day without a meal only
pauses the count; nothing is ever taken away.

Only meals **from the player's hand** count, also a small one. What the auto feeder serves never does, so nothing bought in the
shop brings a crown closer.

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
| Saves | `<crowns coins=""><pet slot points day worth crowned seen/></crowns>` in the household's file (`HouseholdManifestCodec`) |
| Screens | `Presentation/NurseryPreview.Crowns.cs` |
| The crown on the pet | `Character/CrownOnHead.cs`; on the front drawing between the ears (`PetVisuals.HeadTop`), in side view by frame (`CatMotion/CrownSpots.cs`) |
| Pictures | `SpecialBowl`, `RoyalBowl`, `CrownCoin` in `tools/ui/render_stickers.py` |
| Checks | `tests/Simulation/CrownChecks.cs`, `tests/crown-spots.test.mjs` |

**New side-view art needs new crown spots:** run `python3 tools/pets/crown_spots.py` after `art/cat-motion` or `art/dog-motion`
changes. The checks fail until every look has them. A pose with no clear top of the head (on its back, curled up, shaking) shows
no crown; those frames are listed in the script.
