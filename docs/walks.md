# Walks

A cat or a dog goes for a walk with the player, and gets washed afterwards:

> steer it along the path → treats, friends, puddles → home, muddy → rub the mud off, rinse → clean again

About half a minute of walking and as long as it takes of washing. Nothing can be lost.

## The walk

- **Where:** a dog's **Walk** tile (Care), a cat's **Walk** tile (Play). A pet that is poorly says so at once, and so does
  an upset cat; a dog is never too upset, as its walk is what calms it. **Skip** is the plain walk it was before.
- **Steering:** the pet trots by itself, and goes where the finger is: nearer or further away on the path, and a little ahead or back.
  "Slide to steer!" shows until somebody does. The first finger on the screen steers; a second one does nothing until it has gone.
- **On the path** (`WalkPlan`, another way round every time):

| | |
| --- | --- |
| **Bones**, or fish biscuits for a cat | 1 point each |
| **Star** | 5 points; always right behind a puddle |
| **Friend** | one of those from the trips (but the fish), twice a walk: hearts, and 3 points |
| **Puddle** | a splash: the pet slows down, and comes home with one more spot of mud |
| **Stone** | stops it for a moment |

- There is always a dry way past the puddles and the stones (checked for hundreds of walks).
- At the end the points bring play stars, half of them and 20 at most, inside the day's allowance like the arcade's.
- Hats and crowns stay on, and a shiny pet keeps its glitter, also in the tub. A pet without a walk of its own (the street cats)
  hops along.

## The bath

The paws are always muddy; every splash adds a spot, seven at most. The pet stands in the tub: a sponge at the finger rubs the spots
off and leaves foam, then the shower rinses it away, and the pet sparkles. **Later** goes home muddy, and nothing is held against it.

## What counts

Nothing new in the rules. For a dog the walk is its **Walk**; for a cat it is its playtime (**Wand**). The bath is the day's **Brush**. Both are
done when the pet is back in its room, so a walk that is broken off never happened.
Then the room tells of the walk and the bath first, and after that what the helpers did meanwhile.
A bath that is done counts, also when Back is pressed during its last sparkles. What is new about the pet meanwhile (it grew up, a
milestone) waits until the room can say it.
For ten minutes afterwards that pet's bubble does not ask for a walk or a wash again, even if its bar was nearly empty before.

## Where it is

| Part | File |
| --- | --- |
| What lies on the path, points and mud | `Simulation/Pets/WalkPlan.cs` |
| The walk, and where it begins and ends | `Presentation/NurseryPreview.Walk.cs` |
| The bath | `Presentation/NurseryPreview.Wash.cs` |
| The finger | `Presentation/DragPad.cs` |
| The walking pet without its backpack | `TripPictures.Walking(..., packed: false)` |
| Pictures | `WalkPath`, `WashRoom`, `WashTubBack`, `WashTubFront` in `tools/trips/walk.py`; `Bone`, `FishBiscuit`, `Puddle`, `Rock`, `Mud`, `Foam`, `Shower` in `tools/ui/render_stickers.py` |
| Checks | `tests/Simulation/WalkChecks.cs` |
