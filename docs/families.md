# Kittens and puppies

Two crowned pets of the same kind, a girl and a boy, can have a baby. It is what [crown coins](crowns.md) are for:

> two crowns → 10 crown coins → a nest → the next day a baby that takes after them → it earns its own crown → its own babies

Each gift of a baby can be a point better than its parents'. So over some generations a home raises pets that no adoption gives.

## Who can

A cat or a dog (the other pets are neither girls nor boys) that

- has its **crown**, and has grown up,
- isn't on a break, out on a trip, resting or poorly,
- isn't family of the other: no parent, grandparent, brother or sister, not even a half one (`Families.AreFamily`).

The home needs **10 crown coins** and a **free room**. The nest holds that room, so nobody else can move into it. There is one
nest at a time.

## The nest

- It takes **24 hours**. Home shows a card with the time to go, and a word in the pets' rooms says when the baby is here. It waits
  for as long as it takes to be met.
- Both parents then have a **break of 14 days**, counted from the day the nest was made.
- Who the baby is gets decided and saved when the nest is made (`Families.Draw`, from the household's seed and the number of
  nests so far). Reloading changes nothing, and it still comes when a parent has moved out.
- **A note on the phone** says "Your kitten is here! Who is under the blanket?" when a grown-up asked for it: Grown-ups →
  **Reminders** → **A new kitten or puppy**, off by default. One that comes after 20:00 or before 07:00 is told at 08:00. It is one of the
  at most two notes a day, and none comes in Away mode or once the baby has moved in. Phone notes are on Android only so far.
- It moves in when it has its name. "Later" on the birth screen leaves it in the nest.

## What it takes from its parents

| | |
| --- | --- |
| Breed | its mother's or its father's |
| Coat | one of theirs if its breed has it; 1 in 8 has another coat of its breed. A dyed coat isn't handed on. A street cat's kitten looks like that parent |
| Shiny | 1 in 32; 1 in 8 with a shiny parent, 1 in 4 with two. The first one gives every pet of its breed the glitter, as at the garden gate |
| Character | its mother's or its father's; the skill that goes with it starts a star up |
| Gifts | each from its mother or its father, and 1 in 4 a point better, up to 10 |
| Girl or boy | either |

The page tells what a baby of the two can be before anything is paid: both breeds, and the least and the most of each gift.

Its gifts are its own. A shiny baby is in the friends book, but the book's "best" stays what came to the gate, because the next
pet adopted gets that.

## Never for money

Crown coins, nests, shorter waits and babies are not sold, and nothing that is sold brings them closer
([monetization.md](monetization.md)).

## Where it is

| Part | File |
| --- | --- |
| Rules | `Simulation/Pets/Families.cs` |
| The household's side | `Application/Household/HouseholdSession.Families.cs` |
| Saves | `<families born=""><nest ready breed coat sex trait gifts mother father kin/><child slot mother father kin/><break slot until/></families>` in the household's file (`HouseholdManifestCodec`). `kin` are the adoption times of its family, parents first |
| Screens | `Presentation/NurseryPreview.Families.cs`; the birth is a `MeetCard` (`NurseryPreview.GardenGate.cs`) |
| Pictures | `Nest`, `NestFull` (a kitten's ears under the blanket), `NestPup` (a puppy's) in `tools/ui/render_stickers.py` |
| The note | `Simulation/Care/ReminderPlanner.cs` (`BabyNoteAt`), `<reminders babies="true"/>` |
| On Home | the **Family** corner once a pet has its crown, with the time until the baby comes; a card over the family once it is here |
| Checks | `tests/Simulation/FamilyChecks.cs`, `tests/Simulation/ReminderChecks.cs` |
