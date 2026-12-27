# The Ribbon Show

Every week, from Monday to Sunday, one pet of the home is in the **Ribbon Show** against five that the game plays. It performs
**once a day**, its points add up, and after Sunday everybody gets a ribbon. It gives the big number somewhere to go, without
other players and without the internet.

It is not the pet show of a pet's life story ([life-journey.md](life-journey.md)), which every grown pet has once. That is why
this one has its own name.

- **A day missed only means fewer points.** Nothing is lost, and the ribbon waits as long as it takes.
- **Any home can win.** The rivals go by the home's own strongest pet.
- **Nothing in it is sold**, and no pack helps in it.

`RibbonShow`, `ShowEntry` and `ShowRecord` in `Simulation/Pets/RibbonShow.cs`, kept by `HouseholdSession.Show.cs`. It opens with
the home's first [title](home-fame.md).

## The week's theme

Each week the judges look for something else. A pet that fits scores **+50%**, so the strongest isn't always the one to send, and
a second and third pet are worth having. The themes come in this order, the same for every home, and the page names the next one:

| Theme | Who fits |
| --- | --- |
| Cat week, Dog week, Small pets week | cats; dogs; hamsters, rabbits and fish |
| Dress-up week | a pet that wears something |
| Smarts week, Energy week, Charm week | a pet whose best side that is (gifts and training; equal sides all count) |
| Fluffy week | fifteen fluffy breeds, from Persian to Teddy bear hamster |
| Golden week | the shiny coat, and coats that are golden by nature |
| Trick week | a pet that knows three tricks |

## A performance

Three moves (jump, spin, bow), each caught as the marker crosses the green: **Good** is one mark, the yellow middle is
**Perfect** and two.

`points = Paw Power × (70% + 10% a mark) × 1.5 when it fits`

So nobody goes home with nothing, ordinary good marks give the Paw Power itself, and a perfect show 130%. A pet that is out on a
trip, resting or sick can't perform. The first performance enters the pet for the week; another can enter only when it moves out.

## The rivals

Five, each of its own breed and in this week's style, drawn from the household's seed, so reloading changes nothing. They are
0.6, 0.8, 1, 1.2 and 1.5 times as strong as the home's strongest pet on the day it enters, give or take a tenth from week to
week, and stay away two days of a full week. Their points count from the day the home's pet enters, so any day is a good one to
start. Who comes where, in 2,000 weeks (`tests/Simulation/FameChecks.cs`):

| The home's pet | Place |
| --- | --- |
| its strongest, every day, three good marks | 2nd, and 1st in one week of five |
| the same with perfect marks | 1st |
| one that fits the theme, good marks | 1st |
| one that fits, three quarters as strong | 1st in three weeks of four, else 2nd |
| its strongest, four days | 4th or 5th |
| one day | 6th, with a ribbon |

A pet that grows during the week does better, because the rivals don't.

## The ribbon

| Place | Ribbon | Hearts | Treats of its breed |
| --- | --- | --- | --- |
| 1st | gold | its points | 5 |
| 2nd | silver | 70% of them | 3 |
| 3rd | bronze | 50% | 2 |
| 4th to 6th | green | 35% | 1 |

A good week is worth about half of what the same pet puts in the heart jar in that week. Hamsters, rabbits and fish never come
to the garden gate, so the show and the titles are where their treats come from.

## On screen

- **Home:** a purple card with the week's theme, how the pet stands and what to do. While there is something to do it stands above
  the family; when today's performance is done it moves below, so the pets are never pushed down for nothing. A dot on the Home
  button while the stage or a ribbon waits.
- **The page:** the stage; then who to send (the ones that fit are marked +50%), or the week's days and the score board; then the
  ribbons won and next week's theme. After a performance the points count up and the places move on the board.
- Leaving in the middle of a performance doesn't count it; the pet can start again.

## Saving

In the household manifest once a pet has performed:
`<show seed ribbons="1 0 2 5"><entry week from strength slot name breed coat points="0 700 …" /></show>`. The week is counted in
the player's own time zone. A clock set back gives no second performance. The developer's "Next day" is one for the show too
(`skipped`).
