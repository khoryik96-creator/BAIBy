# The garden gate

Every eight hours a pet comes to the garden gate on Home and waits there as a **shadow**. A rare one glows. Saying hello turns
the shadow into a friend: it goes in the **friends book**, it leaves a **treat**, its kind can move in, and one in 128 is
**shiny**. It is the reason to look in the morning, and the reason to keep a pet after it is adopted:

> who is at the gate? → a treat of its breed → my own pet's gifts grow → a bigger Paw Power → rarer visitors

Players look at one thing: the shadows. Friends in the book need no care; only the pets that live at home do.

## Who comes

`GardenGate` in `Simulation/Pets/GardenGate.cs`, kept by `HouseholdSession.Gate.cs`.

- One every **8 hours**, at most **3** waiting: a night brings one, a day brings three.
- **Nobody ever leaves.** While three wait the clock stands still, so a missed day or week only means fewer visitors.
- They come once a pet lives at home. The first comes eight hours after the first pet moved in; a home from before this feature
  finds three.
- Who it is comes from the household's own seed and how many came before, and is saved before anybody sees the shadow, so
  reloading changes nothing.

| Visitor | Chance |
| --- | --- |
| A breed that lives at home (any species) | 40% |
| Any other cat or dog | 60%, by tier: |
| – Rare | 8% of those, up to 16% |
| – Exotic | 2%, up to 6% |
| – Super premium | 0.5%, up to 2% |
| – everyday and earned breeds | the rest |

The chances climb with the strongest pet's Paw Power, from 0 to the top (5,000). Before Pet Wish's welcome no Wish pet comes.

**Shiny** is separate: 1 in 128, and never more than 200 visitors without one. A street cat is never shiny, because its coat is
who it is.

## What a visitor brings

| | |
| --- | --- |
| **A treat** of its breed | 1, or 10 from a shiny one |
| **A page in the friends book** | how often it came, the best gifts seen, whether one was shiny |
| **Its kind can move in** | an everyday or earned breed can be adopted from then on. The best one met is the one that moves in, unless the newborn has better gifts of its own |
| **One more copy** in Pet Wish | for a Wish breed: it unlocks the pet, then its coats, then brings Paw sparkles, exactly like one found by a wish. The guarantees of Pet Wish don't move |
| **Glitter** | from a shiny one, for every pet of its breed the household has or adopts (Style › Clothes) |

**Shiny is glitter, not a colour.** The pet keeps whichever coat it has, and little stars come and go around it: in its room, on
Home and on its picture. It is saved as the pet's special coat (`coat.<species>.shiny`, `PetAppearance.IsShiny`). A save from
when shiny was a gold coat opens with the breed's first coat and glitter.

## Treats

Besides visitors, the titles of [Home Fame](home-fame.md) and the [Ribbon Show](ribbon-show.md) bring treats, for hamsters,
rabbits and fish too.

A treat raises the pet's **smallest** gift by one, so no pet is stuck with the numbers it was born with. The closer to perfect,
the more a point costs:

| Gifts (of 30) | under 15 | 15 to 19 | 20 to 24 | 25 to 27 | 28 and 29 |
| --- | --- | --- | --- | --- | --- |
| Treats a point | 1 | 2 | 3 | 5 | 8 |

An ordinary pet (15) needs 56 treats to be perfect. With one breed at home and every visitor met that is about **seven weeks**;
`tests/Simulation/GateChecks.cs` holds it between 30 and 60 days.

## On screen

- **Home:** the **Gate** corner says "2 here", or how long until the next one. A tap says hello to the first who waits; with nobody
  there it opens the page.
- **The page:** a garden with up to three shadows and "Next visitor in 3h 20m", over the friends book. A glow behind a shadow is in its tier's colour; a shiny one twinkles.
- **A tap on a shadow:** it shakes, "Who's that?", and out it comes with its name, its tier, its gifts, its treat and what it
  opened. The green button is the best next step: **Bring it home** for a new kind while there is room, **Give to Miso** when a
  pet at home can grow, else **Next visitor**.
- **The friends book:** 29 cats and dogs, in shadow until met. A tap says how often it came and its best gifts.
- **The Paw Power sheet:** the pet's treats, and a button for the next point.
- **In the morning:** after the hearts are collected, **Who's at the gate?**
- A dot on the Home button, and a note in the room when somebody comes while you play.
- A shiny pet has little stars around it, in its own colour.

The parts are in `NurseryPreview.GardenGate.cs`; the scene, the treat and the twinkle come from `tools/ui/render_stickers.py`.
In code this is the *garden gate*; `HouseholdView.Gate` is the grown-ups' gate.

## Rules

- **Missing a day only means fewer visitors.** Nobody leaves, and no text says somebody was sad.
- **Never sold.** No visitor, treat, shiny coat or better chance can be bought. Luck grows by raising pets.
- **No draw to repeat.** A visitor is met once; there is no button that rolls again.

## Saves

`<gate seed="…" count="…" sinceshiny="…" last="…"><visitor breed="…" coat="…" gifts="7 0 10"/><friend breed="…" met="…" best="…"
shiny="1" treats="…"/></gate>` in the household manifest, written once somebody has come. A pet's grown gifts are in
`<hearts><pet … gifts="8 5 10"/></hearts>`; without them it has the ones it was born with. Older saves load without either.
