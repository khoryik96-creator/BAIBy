# Hats

Sixteen hats in four packs, for **every** pet: cats, dogs, hamsters, rabbits and fish, drawn breeds and street cats alike. A pet
wears one hat, together with whatever it has round its neck and its coat.

| Pack | Product | Hats |
| --- | --- | --- |
| **Party hats** | `petwear.hats.party` | party hat, top hat, propeller cap, star band |
| **Garden hats** | `petwear.hats.garden` | flower crown, straw hat, sunflower, strawberry |
| **Winter hats** | `petwear.hats.winter` | beanie, Santa hat, antlers, beret |
| **Magic hats** | `petwear.hats.magic` | wizard hat, halo, unicorn horn, tiara |

$1.99 a pack, bought once, for all pets there are and ever will be. A hat changes only how a pet looks.

## Rules

- `PetHat` in `Simulation/Pets/PetIds.cs`; the numbers are saved (`hat` in a pet's look) and never change. A hat a build doesn't
  know is taken off.
- `CosmeticCatalog` says which pack a hat is in. Without the pack a saved hat isn't shown, and comes back with it.
- A pet with a **crown** shows its hat instead while it wears one. The crown and its coins are untouched. **Its crown** in **Dress up** brings it back.

## Drawing

One picture per hat, drawn with the top of the head where the crown has it (`Hat*` in `tools/ui/render_stickers.py`), so a hat is
in place wherever [the crown](crowns.md) is: on the front drawing, in every side-view frame, asleep, in the Big House, and on the
pictures in the sheets. `PetHats` (`Character/PetHats.cs`) has each one's width and height over the head. New side-view art needs
`tools/pets/crown_spots.py`, nothing more.

## On screen

- **Style → Clothes** opens **Dress up**: **Hats**, **Neck** and **Coat**. A tap puts a thing on. One from a pack that isn't owned
  is tried on only, and **Get the pack** leads through the grown-ups' check to the shop.
- **Grown-ups' shop → Wear**: the four packs, each with a pet in one of its hats, then the cats' bandanas & bows.

Checks: `tests/Simulation/CosmeticChecks.cs` (`CheckHats`), `PremiumShopChecks.cs`.
