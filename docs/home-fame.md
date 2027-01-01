# Home Fame

**Home Fame** is one big number for the whole home: the best **Paw Power** every breed ever reached there, added up. It is the
answer to "what is a second pet for?", and to "what now?" when one pet has gone far:

> a stronger pet, or another breed → a bigger Home Fame → the next title → hearts and treats → a stronger pet

- **It never goes down.** A breed's best stays, also when the pet moves out.
- **Another breed always helps.** Even a small newcomer adds its whole Paw Power.
- **So does a better one of a breed you have**, for the part it is better.
- **It can't be bought.** Paw Power isn't sold, and neither is anything here.

`HomeFame` and `FameRecord` in `Simulation/Pets/HomeFame.cs`, kept by `HouseholdSession.Fame.cs`. A home from before this
feature starts with the pets that live there.

## Titles

At each step a present waits; opening it gives the home its new title, hearts to spend and treats for the breed of the home's
strongest pet.

| Home Fame | Title | Hearts | Treats |
| --- | --- | --- | --- |
| 300 | Cozy Home | 100 | 2 |
| 1,000 | Happy Home | 300 | 3 |
| 2,500 | Lively Home | 800 | 4 |
| 5,000 | Beloved Home | 1,500 | 5 |
| 8,000 | Shining Home | 2,400 | 6 |
| 12,000 | Famous Home | 3,600 | 7 |
| 18,000 | Star Home | 5,400 | 8 |
| 25,000 | Golden Home | 7,500 | 9 |
| 35,000 | Royal Home | 10,000 | 10 |
| 50,000 | Magical Home | 15,000 | 12 |
| 75,000 | Wonder Home | 22,000 | 14 |
| 100,000 | World-Famous Home | 30,000 | 16 |
| 150,000 | Best Home Ever | 45,000 | 20 |

The first title comes within the first days and opens the [Ribbon Show](ribbon-show.md), so a new player isn't shown everything
at once. The number goes on growing after the last one.

## On screen

- **Home:** the title is the page's heading ("Happy Home"), and a plain line under it has the number, a bar and the next title. The
  number climbs to its new value when you come back from making it grow. With a present waiting the line becomes a yellow button.
- **The page** behind it: the number, the next title with what it brings, and the best of every breed, the strongest first. The
  last card asks for the next breed.
- **In a room**, a note says so when a level, a treat or training has just earned a title.

## Saving

`<fame titles="2"><best breed="101" power="812" /></fame>` in the household manifest, written as soon as a pet lives there. A
breed a build doesn't know is dropped.
