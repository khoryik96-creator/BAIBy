# Pet Wish: a gacha for cats and dogs

**Status: draw logic and screens built.** The logic is `Simulation/Pets/PetWish.cs`, the household save and
`HouseholdSession`'s welcome, star pulls and sparkle exchange, with `tests/Simulation/PetWishChecks.cs`. The screens are
`Presentation/NurseryPreview.Wish.cs` and `NurseryPreview.WishPages.cs`:

- **Choose five**, the welcome shortlist: five places to fill on top, then the pets by tier, each tier with its stars and
  colour (Rare blue, Exotic purple, Super premium gold). A pick says its chance.
- **Pet Wish**, a page on the main menu: the wish list in a picture, **1 wish** and **10 wishes** with their prices, a bar
  for each guarantee, **Paw sparkles**, where they are spent, and **How wishes work**, which opens the chances and the rules.
- **The reveal**, full screen in the tier's colour: a capsule shakes and opens on the pet's card. **Bring home** leads
  through the adoption page in its unlocked coats. Ten wishes end on one page with all ten.

It opens from the menu, from the Wish tile in a pet's Play tab (a cat has its **Walk** there instead), from **Make a wish** on Home, and from adopting a first
cat or dog. The five new breeds (Persian, Norwegian Forest Cat, French Bulldog, Shih Tzu, Pekingese) are in the game and
in the Super premium tier, so the pool is 7 Rare, 5 Exotic and 7 Super premium. The **free daily wish** is built: the
one-wish button wears "Free today!" (or "2 free!") while one is waiting, a household gets its first right after the
welcome, and missed days wait, up to 3. The grown-ups' shop no longer sells cat or dog breeds or the breed packs
(`PremiumCatalog.Retired`); earlier purchases and Developer mode still unlock them. No tickets, spending limit or store
yet: draws cost stars only. Numbers are placeholders for playtesting. Cats and dogs come first; the other species keep
today's adoption rules until this design proves out.

## Decided: pulls cost stars or real money

Players can pull with **stars earned through care**, or with **Wish tickets bought with real money**. The odds, the
pity and the duplicate rules are the same for both, and no pet or skin is paid-only.

This reverses two earlier decisions, so those docs change when this is built (see "What has to change elsewhere"):

- `docs/monetization.md` principle 3 ("nothing random or timed") and principle 5 (no consumables or currency);
- `docs/store-release.md`, which says there are no loot boxes and plans Apple's Kids Category and Google's Families
  programme.

Stores and some countries are strictest about random draws bought with real money, above all in apps for children.
The paid side is therefore built with these safeguards:

- **Tickets, not a currency.** A pull costs 1 ticket or 50 stars. Tickets are priced in real money at the store, so
  a price is never hidden behind gems.
- **A grown-ups gate on every purchase**, as today, plus a **monthly spending limit** set in Grown-ups. It is on by
  default, and when it is reached the shop says so.
- **Odds and pity on screen** before every paid pull (both stores require this), with the count to the next guarantee.
- **Shared pity.** Star and ticket pulls fill the same counters, so paying never resets anything.
- **Sparkles are the sure route.** Any pet can be reached through play by exchanging duplicates (see below), so
  money only speeds things up.
- **No time pressure.** No limited-time banners or pets that leave the pool, and no countdown offers.
- **Stars only where paid draws are not allowed.** The ticket shop is hidden in countries that ban or restrict paid
  random items (Belgium, for one), using the store's region. Check the list with a lawyer before launch.
- **Store category.** Before submitting, check whether Apple's Kids Category and Google's Families programme accept
  paid random draws under their current rules. If they do not, list the app in the general Games › Simulation category
  and redo the age rating there.

## How players get pets

| Way | Breeds | How |
| --- | --- | --- |
| **Basic** | Domestic Shorthair, Mixed Breed | Free to adopt any time, in any coat. |
| **Earned** | Tabby, Tuxedo, Siamese, Calico, Golden Retriever, Beagle, Shiba, the five street cats | Through play only: today's goals (first full care day, Bond 40, raised to grown, seven on-time days) and the rescue. Never in the gacha. |
| **Wish** | The premium cats and dogs, ranked below | Only through the gacha. They can no longer be bought on their own. |

After the welcome, the adoption page lists **only Basic and Earned breeds** the household has unlocked. A Wish pet
joins the collection the moment it is drawn; to live at home it takes a household slot like any other companion (see
"The collection and household slots").

Wish breeds also come to the [garden gate](garden-gate.md) now and then, for nothing. One that is met there counts as one more copy
found (the pet, then its coats, then sparkles) and leaves the guarantees where they are. The earned breeds come there too, and one
that was met can be adopted.

## Rarity ranking

Four tiers. Breeds are ranked by how special they feel, not by stats: every breed keeps the same care rules and Bond
curve (this does not change).

| Tier | Badge | Cats | Dogs |
| --- | --- | --- | --- |
| **Basic** | none | Domestic Shorthair | Mixed Breed |
| **Rare** | blue, 1 star | British Shorthair, Russian Blue, Ragdoll | Dachshund, Poodle, Pomeranian, Dalmatian |
| **Exotic** | purple, 2 stars | Maine Coon, Sphynx | Husky, Border Collie, Samoyed |
| **Super premium** | gold, 3 stars, sparkle | Bengal, Persian\*, Norwegian Forest Cat\* | Corgi, French Bulldog\*, Shih Tzu\*, Pekingese\* |

\* The five new breeds (see "New Super premium breeds"), now in the game.

That makes 7 Rare, 5 Exotic and 7 Super premium. The Bengal and the Corgi stay (decided), and the Corgi is the flagship
because it already has the fullest art (feelings for every coat). When a breed is added later, it gets a tier in the
same table and joins the pool.

### New Super premium breeds

The Super premium tier gets five new breeds, so it isn't the smallest tier. New breeds are used rather than promoting
Exotics, because the welcome shortlist needs an Exotic of each species to choose from.

| Breed | Species | Skins (basic first) | Look |
| --- | --- | --- | --- |
| Persian | Cat | White, Cream, Blue, Black | Round flat face, a cloud of long fur, copper eyes |
| Norwegian Forest Cat | Cat | Brown tabby, Silver, Red | Big and shaggy, a lion's ruff and a plumed tail |
| French Bulldog ("Frenchie") | Dog | Fawn, Cream, Brindle, Blue | Bat ears, a squashed nose and a sturdy little body |
| Shih Tzu | Dog | Gold and white, Black and white, Liver and white | A long silky coat with a topknot bow and a flat little face |
| Pekingese | Dog | Red, Cream, Black | A lion's mane, a rolling walk and a flat face |

Each one needs what the other drawn breeds have before it joins the pool:

- the four room poses, kitten and grown, for each coat (`docs/pet-art-spec.md`);
- the neck wear layers;
- the eye and mouth lines for the feeling faces;
- the side-view motion sheets (`art/cat-motion`, `art/dog-motion`).

A new breed joins the pool the day its art ships. All five shipped together, with their room art, wear, faces and
motion sheets. The catalog needs new
`PetBreed` IDs (cats 112 and 113, after the street cats' 111; dogs 212 to 214), new `PetCoat` IDs for coats the game lacks (Brindle, and the two-colour Shih Tzu coats) and content IDs.

## The welcome: shortlist five, then wish

New households start here, before their first pet.

1. **Shortlist.** The player picks five cats or dogs in any mix: **1 Super premium, 1 Exotic and 3 Rare**. Each card
   shows the pet in its basic coat, with its tier badge and its odds.
2. **Wish.** One free draw (decided: one, not five) picks one of the five. Odds:

   | Shortlisted | Chance each | Tier total |
   | --- | --- | --- |
   | The Super premium | 5% | 5% |
   | The Exotic | 15% | 15% |
   | Each Rare | 26.7% | 80% |

3. **Welcome home.** The winner arrives as the first pet, in its **basic coat** (the breed's first coat) and with
   **no accessory**. The coat and wear pickers are locked, with "Earn new coats by finding this pet again".
4. **The other four stay on the Wish list.** They get a rate-up in later pulls (below), so the shortlist still matters.

**Every** Wish pet arrives this way (decided): basic coat, no accessory, no picker. New coats always come from
duplicates, and wear from Bond.

## Pulls after the welcome

- **With stars:** 50 stars a pull, or 450 for ten (one pull free). Stars come from care, goals, presents and the
  Arcade. The Arcade's daily cap of 150 full-rate stars bounds the grind.
- **With tickets:** 1 ticket a pull, or 10 for a ten-pull. Placeholder packs:

  | Product | Tickets | Placeholder |
  | --- | --- | --- |
  | `wish.tickets5` | 5 | $1.99 |
  | `wish.tickets12` | 12 | $4.99 |
  | `wish.tickets30` | 30 | $9.99 |

  Tickets are store consumables. They are saved in the same transaction that finishes the purchase, so a crash never
  loses one. A refunded purchase takes back only tickets not yet used.
- **Free daily wish:** one free pull a day, kept for 3 days if missed. It gives a reason to come back without punishing
  a break.
- **Odds per pull:**

  | Tier | Chance |
  | --- | --- |
  | Rare | 80% |
  | Exotic | 17% |
  | Super premium | 3% |

- **Within a tier,** each breed has an equal share. A Super premium pull therefore lands on one of the seven, which is why
  the Wish list matters.
- **Wish list rate-up:** within a tier, half the chance goes to that tier's Wish-listed breeds. For example, a lone
  Wish-listed Rare gets 40% of all pulls instead of about 11%. Two Wish-listed Rares share that 40%.
- **Pity (guarantees):**
  - every 10th pull is at least Exotic;
  - from the 45th pull without a Super premium, its chance rises by 6 points a pull;
  - the 60th pull is a Super premium.

  The counter carries across days and resets only when a Super premium lands. On average a Super premium comes every
  25 to 30 pulls.
- **Odds on screen:** the wish page always shows both guarantees ("Super premium within 23 wishes"), and **How wishes
  work** on it lists each tier's chance, the rate-up and the rules. Both stores require this, and kids deserve it.

## Duplicates unlock skins

Each breed's coats are its skins: the first is the basic coat, and the rest are earned.

| Pet | Skins |
| --- | --- |
| Corgi | Red (basic), Sable, Tricolor |
| Poodle | White (basic), Black, Chocolate, Cream |
| Bengal | Golden (basic), Silver, Brown |

- **5 duplicates unlock the next skin.** The 5th copy of an owned pet unlocks its next coat, the 10th the one after, and
  so on. The pet card shows the progress: "Corgi: 3 of 5 to Sable".
- **An unlocked skin goes on the pet already at home** (**Style → Room → Coat** in its room), and on the next one
  brought home. Coats still to unlock are not in the round; the button says how many more finds the next one takes.
- **Wear is unlocked separately**, by the pet's Bond tiers (collar, then bow, then bandana). The gacha's "no picker"
  start then has a path forward that comes from care.
- **Once every skin is unlocked**, a duplicate becomes 10 **Paw sparkles**. 100 sparkles buy any Rare, 250 any
  Exotic and 600 a Super premium, or the next skin of an owned pet for half its pet price (50, 125 or 300). Then no pull is ever wasted, and a favourite pet
  can always be reached through play. They are spent on their own page, behind the wish page's **Paw sparkles** row
  (`NurseryPreview.WishSparkles.cs`): every pet with its price, or the next coat of one the household has. A bought skin leaves the
  repeats already found counting toward the one after it, and no guarantee moves.
- Breeds with one coat (Russian Blue, Dalmatian) need new coats drawn before their skins work. Until then their
  duplicates go straight to sparkles.

## The collection and household slots

A household has 2 free slots (4 with "More rooms"), but the gacha can give more pets than that.

- Drawn pets go into the **Pet collection**, a new Journey shelf: every Wish breed with its tier, its skins and its
  duplicate progress.
- **Bring home** moves a collected pet into a free slot, with a name and its adoption certificate. A pet sent back to
  the collection rests, like today's resting companions, and keeps its Bond and age.
- The album's sticker pages gain a **Wish pets** page (19 to collect) and a skins count.

## Rules the code keeps

These follow the architecture already in `docs/architecture.md`:

- **Draws live in the plain C# simulation** (`Simulation/Pets/Gacha.cs`), with seeded randomness and no Unity calls.
  Checks cover the odds, the rate-up, the pity and the duplicate counting.
- **A draw is saved before it is shown.** The result, the stars spent and the pity counter go into one save transaction
  first, then the reveal plays. Closing the app mid-reveal cannot re-roll a result or lose it.
- **The seed advances per pull and is saved**, so reloading a save never changes the next result.
- **New save fields** in the household manifest: the Wish list, the pity counters, copies per breed, unlocked skins,
  sparkles, tickets, the free-wish bank, the spending limit, and whether the welcome is done. All of them read back safely from older and newer
  saves, as the neighbour cats' mask does.
- **Content IDs** for the tiers, banners and the sparkle exchange go into `tests/content-ids.snapshot.json`.

## Existing saves

Households that already exist get the welcome too, the next time they adopt a cat or dog or open Pet Wish, because
pulls wait for it. A premium breed they bought before stays theirs with every coat and accessory it had
(`HouseholdSession.IsWishOnly`). Nobody loses a pet or a coat they had.

Still to do here: a premium breed they adopted but never bought (a helper or rescue) isn't counted as collected yet.

## What has to change elsewhere

- `docs/monetization.md` (done for cats and dogs: their breed products, packs and Every breed are retired):
  - retire the premium-breed products and breed packs (`breed.*`, `breedpack.*`);
  - add the ticket packs, the spending limit and the safeguards above;
  - rewrite principles 3 and 5;
  - keep the slots, helpers and look packs.
- `docs/store-release.md`:
  - describe the draws (stars or tickets, odds shown, pity, region-gated);
  - redo the IARC and Apple age-rating answers, which now include in-game purchases with random items;
  - redo the store-category decision (see the safeguards).
- The store code (`BAIby.Store`): consumable tickets, region gating and the spending limit, on top of the planned
  Unity IAP work.
- `docs/pet-mode.md`: the three unlock ways become Basic, Earned and Wish (done for cats and dogs).
- The adoption page, the breed picker and the grown-ups' shop's breed shelf (done); the album (not yet).

## Open questions

1. **Ticket prices and the default spending limit.**
2. **Other species.** Rabbits and fish could join later with the same tiers.
