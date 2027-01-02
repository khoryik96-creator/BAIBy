# Paw Power and the heart jar

Every pet has one number, its **Paw Power**. Pets fill a **heart jar** by the hour, awake or asleep, and hearts raise a pet's
level, which makes its number bigger; a bigger number earns more hearts. That is the whole loop:

> collect in the morning → level up a pet → a bigger number → more hearts by tomorrow

Players only need to read one number a pet. Babies take no part.

## The number

`PawPower.Of` in `Simulation/Pets/PawPower.cs`. It is made of three things:

| Part | What it is | Changes? |
| --- | --- | --- |
| **Gifts** | Smarts, Energy and Charm, 0 to 10 each, drawn once from the pet's own seed. Ten in all three is **Perfect**: 1 pet in 1,331 is born so | Only up, with treats from the [garden gate](garden-gate.md) |
| **Training** | A dog's or cat's trained points. A hamster, fish or rabbit, which learns no tricks, uses its highest Bond instead | Only up |
| **Level** | 1 to 50, bought with hearts | Only up |

A new pet starts between about 90 and 262, most near 180. A perfect pet that is fully taught and at level 50 reaches 5,000, the
top. The breed, the coat and the shop play no part: **nothing bought makes the number bigger**, and the gifts can't be drawn
again. A treat of the pet's breed adds a point to the smallest one.

The gifts come from the seed every pet already has, so pets from before this feature have theirs too, and reloading can't
change them.

## The heart jar

`HeartRecord` in `Simulation/Pets/HeartJar.cs`, kept by `HouseholdSession.Hearts.cs`.

- Each pet earns `power × 0.1 × (1 + happiness)` hearts an hour. Happiness is the mean of its needs (0 to 1), read before the
  time away is counted, so a pet tucked in well earns up to twice as much overnight.
- The jar holds **9 hours**, one night, and then waits. Nothing in it is ever lost.
- Resting pets don't earn; pets on a trip do.
- The next level costs `20 + 10 × level²` hearts: 30 for the first, 24,030 for the last, 405,230 for all of them.
- When a pet says goodbye, what it put in the jar stays with the household and its level goes with it.
- A household from before this feature finds a full jar the first time it opens.

The pace, for one pet that is collected from twice a day: about 390 on the first day, 1,000 after a week, 3,200 after a month,
and level 50 after about 53 days. Once a day takes about 100.

## On screen

- **The room:** the number stands on the pet's name plate. A berry dot means there are hearts enough for the next level. A tap
  opens the sheet: the number, the level, its gifts with the treats that make them grow, and **Level up** with what it costs and
  adds, and how far its crown is.
- **Home:** the **Hearts** corner has the jar and the number of hearts in it, and turns yellow when it is full. A tap collects.
- **Opening the game after four hours or more:** "Good morning!", the hearts counting up and each pet's share. **Collect**, then
  **Level up Miso** goes straight to the pet whose next level costs least, and **Who's at the gate?** to whoever came overnight.
- **Training** says how much Paw Power it added.

The parts are `NurseryPreview.PawPower.cs` and `NurseryPreview.HeartJar.cs`.

## Two rules

- **Missing a day only means fewer hearts.** No number goes down, no pet is sad about it, and no text says so.
- **Hearts are never sold,** and neither is anything that makes them.

## Saves

`<hearts have="…" filled="…" hours="…"><pet slot="…" level="…" jar="…"/></hearts>` in the household manifest, written once there
is something in it. Older saves load without it.
