# Pet Wish: a gacha for cats and dogs

**Status: design proposal, not built.** Numbers are placeholders for playtesting. Cats and dogs come first; the other
species keep today's adoption rules until this design proves out.

## Before building: this changes two earlier decisions

The game was designed with **nothing random to buy**:

- `docs/monetization.md` principle 3 says "nothing random or timed".
- `docs/store-release.md` says there are no loot boxes. It also plans Apple's Kids Category and Google's Families programme.

A gacha is a random draw. Store rules are strictest about random draws **paid for with real money**, above all in apps for
children. Some countries restrict or ban them (Belgium, for one). Every store also asks for the odds to be shown.

**Recommendation: pulls cost only stars earned through care. No real money ever buys a pull, directly or through a
currency.** Real-money products stay as they are: slots, helpers and look packs. Built that way:

- the Kids and Families plans hold;
- the age rating stays low;
- the "nothing random to buy" promise stays true, reworded as "nothing random is ever sold".

Selling pulls would need the kids-category plan dropped, and a legal check for each country. Decide this first: the
rest of the design works either way.

## How players get pets

| Way | Breeds | How |
| --- | --- | --- |
| **Basic** | Domestic Shorthair, Mixed Breed | Free to adopt any time, in any coat. |
| **Earned** | Tabby, Tuxedo, Siamese, Calico, Golden Retriever, Beagle, Shiba, the five street cats | Through play only: today's goals (first full care day, Bond 40, raised to grown, seven on-time days) and the rescue. Never in the gacha. |
| **Wish** | The premium cats and dogs, ranked below | Only through the gacha. They can no longer be bought on their own. |

After the welcome, the adoption page lists **only Basic and Earned breeds** the household has unlocked. A Wish pet
joins the collection the moment it is drawn; to live at home it takes a household slot like any other companion (see
"The collection and household slots").

## Rarity ranking

Four tiers. Breeds are ranked by how special they feel, not by stats: every breed keeps the same care rules and Bond
curve (this does not change).

| Tier | Badge | Cats | Dogs |
| --- | --- | --- | --- |
| **Basic** | none | Domestic Shorthair | Mixed Breed |
| **Rare** | blue, 1 star | British Shorthair, Russian Blue, Ragdoll | Dachshund, Poodle, Pomeranian, Dalmatian |
| **Exotic** | purple, 2 stars | Maine Coon, Sphynx | Husky, Border Collie, Samoyed |
| **Super premium** | gold, 3 stars, sparkle | Bengal | Corgi |

That is 7 Rare, 5 Exotic and 2 Super premium. The Corgi is the flagship (it already has the fullest art: feelings for
every coat). When a breed is added later, it gets a tier in the same table and joins the pool.

## The welcome: shortlist five, then wish

New households start here, before their first pet.

1. **Shortlist.** The player picks five cats or dogs in any mix: **1 Super premium, 1 Exotic and 3 Rare**. Each card
   shows the pet in its basic coat, with its tier badge and its odds.
2. **Wish.** One free draw picks one of the five. Odds:

   | Shortlisted | Chance each | Tier total |
   | --- | --- | --- |
   | The Super premium | 5% | 5% |
   | The Exotic | 15% | 15% |
   | Each Rare | 26.7% | 80% |

3. **Welcome home.** The winner arrives as the first pet, in its **basic coat** (the breed's first coat) and with
   **no accessory**. The coat and wear pickers are locked, with "Earn new coats by finding this pet again".
4. **The other four stay on the Wish list.** They get a rate-up in later pulls (below), so the shortlist still matters.

The first five Wish pets a household collects all arrive this way: basic coat, no accessory, no picker. Recommendation:
keep that rule for **every** Wish pet, so new coats always come from duplicates.

## Pulls after the welcome

- **Cost:** 50 stars a pull, or 450 for ten (one pull free). Stars come from care, goals, presents and the Arcade.
  The Arcade's daily cap of 150 full-rate stars bounds the grind.
- **Free daily wish:** one free pull a day, kept for 3 days if missed. It gives a reason to come back without punishing
  a break.
- **Odds per pull:**

  | Tier | Chance |
  | --- | --- |
  | Rare | 80% |
  | Exotic | 17% |
  | Super premium | 3% |

- **Wish list rate-up:** within a tier, half the chance goes to that tier's Wish-listed breeds. For example, a lone
  Wish-listed Rare gets 40% of all pulls instead of about 11%. Two Wish-listed Rares share that 40%.
- **Pity (guarantees):**
  - every 10th pull is at least Exotic;
  - from the 45th pull without a Super premium, its chance rises by 6 points a pull;
  - the 60th pull is a Super premium.

  The counter carries across days and resets only when a Super premium lands. On average a Super premium comes every
  25 to 30 pulls.
- **Odds on screen:** a "See the chances" button on the wish page lists every tier and breed, the rate-up and the pity
  count ("Super premium in 23 wishes at most"). Both stores require this, and kids deserve it.

## Duplicates unlock skins

Each breed's coats are its skins: the first is the basic coat, and the rest are earned.

| Pet | Skins |
| --- | --- |
| Corgi | Red (basic), Sable, Tricolor |
| Poodle | White (basic), Black, Chocolate, Cream |
| Bengal | Golden (basic), Silver, Brown |

- **5 duplicates unlock the next skin.** The 5th copy of an owned pet unlocks its next coat, the 10th the one after, and
  so on. The pet card shows the progress: "Corgi: 3 of 5 to Sable".
- **Wear is unlocked separately**, by the pet's Bond tiers (collar, then bow, then bandana). The gacha's "no picker"
  start then has a path forward that comes from care.
- **Once every skin is unlocked**, a duplicate becomes 10 **Paw sparkles**. 100 sparkles buy any Rare, 250 any
  Exotic and 600 a Super premium, or the next skin of any owned pet. Then no pull is ever wasted, and a favourite pet
  can always be reached through play.
- Breeds with one coat (Russian Blue, Dalmatian) need new coats drawn before their skins work. Until then their
  duplicates go straight to sparkles.

## The collection and household slots

A household has 2 free slots (4 with "More rooms"), but the gacha can give more pets than that.

- Drawn pets go into the **Pet collection**, a new Journey shelf: every Wish breed with its tier, its skins and its
  duplicate progress.
- **Bring home** moves a collected pet into a free slot, with a name and its adoption certificate. A pet sent back to
  the collection rests, like today's resting companions, and keeps its Bond and age.
- The album's sticker pages gain a **Wish pets** page (14 to collect) and a skins count.

## Rules the code keeps

These follow the architecture already in `docs/architecture.md`:

- **Draws live in the plain C# simulation** (`Simulation/Pets/Gacha.cs`), with seeded randomness and no Unity calls.
  Checks cover the odds, the rate-up, the pity and the duplicate counting.
- **A draw is saved before it is shown.** The result, the stars spent and the pity counter go into one save transaction
  first, then the reveal plays. Closing the app mid-reveal cannot re-roll a result or lose it.
- **The seed advances per pull and is saved**, so reloading a save never changes the next result.
- **New save fields** in the household manifest: the Wish list, the pity counters, copies per breed, unlocked skins,
  sparkles, the free-wish bank, and whether the welcome is done. All of them read back safely from older and newer
  saves, as the neighbour cats' mask does.
- **Content IDs** for the tiers, banners and the sparkle exchange go into `tests/content-ids.snapshot.json`.

## Existing saves

Households that already exist skip the welcome. Every premium breed they own, or already adopted, counts as
collected, with every coat they could use before. Nobody loses a pet or a coat they had.

## What has to change elsewhere

- `docs/monetization.md`:
  - retire the premium-breed products and breed packs (`breed.*`, `breedpack.*`);
  - rewrite principle 3 as "nothing random is ever sold";
  - keep the slots, helpers and look packs.
- `docs/store-release.md`:
  - "loot boxes" becomes "free in-game draws with stars, odds shown, never sold";
  - recheck the IARC and Apple age-rating answers.
- `docs/pet-mode.md`: the three unlock ways become Basic, Earned and Wish.
- The adoption page, the breed picker, the Premium shop's breed shelf, and the album.

## Open questions

1. **Paid pulls or not?** This design assumes not (see the top section).
2. **The welcome: one draw or five?** This design gives one pet from the shortlist and keeps the other four as the
   Wish list. The alternative is five draws from the shortlist, which can repeat and so seeds the duplicate system
   on day one.
3. **Basic coat for every Wish pet, or only the first five?**
4. **Ranking.** Are the Bengal and the Corgi the right Super premiums? The Sphynx could be Super premium instead of
   Exotic.
5. **Other species.** Rabbits and fish could join later with the same tiers.
