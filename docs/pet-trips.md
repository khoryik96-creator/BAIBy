# Pet trips

**Status: being built.** The rules, the save and the household's side are in the game with their checks; the screens and
the last of the art follow.

A pet goes out for a few hours of real time with a bag its player packs, and comes home with a postcard, little finds and
stars. It is something to look forward to between two visits, and something to work on for weeks: nine places, forty-five
postcards, nine friends with a present each, and a passport for every pet.

What a trip never does: cost stars or money, sell a shortcut, run out, take anything away, or make a player feel bad for
being late. A bag nobody opens waits.

## A trip from start to end

1. **Pack the bag.** Who goes, a snack (how far) and a toy (which road). A little gift from the shelf is optional: it is for
   a friend the pet might meet.
2. **On the way.** The pet sets off at once. It says where it might be heading, never the name of a new place.
3. **Halfway it asks one thing**, such as "Dig or splash?". The answer decides the postcard. Not answered, the pet picks one
   the household doesn't have yet.
4. **Home again** with a closed bag. Inside: the postcard, little finds, stars and a passport stamp; sometimes a lucky
   postcard; and, when the gift was one the friend loves, a new friend, a present or a best friend.

| Snack | Real time | Stars | Finds | Toy | Road |
| --- | --- | --- | --- | --- | --- |
| Apple | 2 hours | 5 | 1 | Ball | Over the meadow: park, farm, snowy mountain |
| Lunch box | 4 hours | 10 | 2 | Bucket | Along the water: duck pond, seaside, palm island |
| Picnic | 8 hours | 20 | 3 | Lantern | Into a story: whispering wood, old castle, crystal cave |

Snacks and toys are never used up. A postcard the household already has pays 5 stars more instead. Trip stars don't count
toward the daily cap of 120.

## The nine places

| Place | Bag | Friend | Loves | Its present | Finds there |
| --- | --- | --- | --- | --- | --- |
| The park | Apple + ball | Sunny | Stick, tennis ball | A winner's medal | Clover, dandelion |
| The farm | Lunch box + ball | Poppy | Clover, dandelion | A little bell | Sunflower seed, daisy |
| Snowy mountain | Picnic + ball | Yuki | Sock | A warm scarf | Pebble, acorn |
| The duck pond | Apple + bucket | Kiki | Shell, pebble | A water lily | Feather, stick |
| The seaside | Lunch box + bucket | Captain Finn | Feather | Sunglasses | Shell, tennis ball |
| Palm island | Picnic + bucket | Coco | Daisy, leaf | A flower garland | Ribbon, sock |
| Whispering wood | Apple + lantern | Hazel | Acorn, sunflower seed | A leaf bow tie | Leaf, stick |
| The old castle | Lunch box + lantern | Lady Pearl | Ribbon | Pearls | Button, sock |
| Crystal cave | Picnic + lantern | Digby | Button | A cave crystal | Ribbon, pebble |

What a friend loves is always found somewhere else (never at its own place), so one place leads to the next. The friend's
clue on the place's page says it in a riddle ("One of my paws is cold").

- **First gift it loves:** you meet, with a postcard of the two together.
- **Second:** something to wear, for every pet of the home. Presents are never sold and never offered at adoption.
- **Third:** best friends, with the fourth postcard. From then on the friend drops by on some days, one friend a day at
  most, between 8 am and 8 pm, always with a little gift.
- A gift the friend doesn't love, or one more after the third, comes home again.

**Five postcards a place:** its two things to do, the friend, the best friend, and a **lucky** one. The lucky one turns up
on one trip in six to a place still missing it, and never later than the sixth.

**Stamps are the pet's own.** Its first trip to a place stamps its passport; all nine earn it the golden backpack. Postcards,
friends, presents and places on the map are the household's.

## The rules around it

- **Trips open with the garden** (3 daily goals of the dream home), with the apple, lunch box, ball and bucket. The
  playroom brings the lantern, the kitchen the picnic.
- **One pet at a time**, and never the baby. The bag has to be opened before the next one is packed.
- **Home by seven.** A bag packed too late for its snack stands by the door, and the pet leaves at ten the next morning.
  Until then it can be unpacked. A trip never crosses a night.
- **Who may go:** any pet that is well. A very sleepy one (energy under 20) naps first; a grumpy one may go, since an
  outing cheers it up; a day-napper finishes its nap in the backpack. A pet that is poorly when its time comes stays home,
  and its gift is back on the shelf.
- **While it is out nothing gets worse.** The snack keeps fullness at 60 or more, energy, cleanliness and litter hold, and
  no meal is missed or owed: what closes meanwhile is excused. The outing is that day's walk and playtime, on time, and its
  time together. The pet comes home glad (comfort at least 90).
- **Nobody cares for a pet that is out:** its record is left alone until it is home, and then the whole trip is counted at
  once (`PetCare.Trip`). It makes no wants, life events or presents meanwhile.
- **Resting and goodbye** wait until the pet is home and its bag is open. If a home loses rooms while a pet is out, the pet
  rests as it was and only its bag comes home.
- **Clocks.** Trips run on real time. A clock turned back before the packing moves the trip along with it; a changed time
  zone changes nothing about when it is home.
- **Reminders** are off by default. "Home again" is a switch of its own beside the four moments, one of at most two notes a
  day, and says only "Mochi is home with a full bag". A pet that is out is not called to dinner.

## Where it lives

| Part | File |
| --- | --- |
| Places, words, times, luck, the book of postcards | `Simulation/Pets/PetTrips.cs` |
| What an outing does to a pet | `PetCare.Trip`, `CareRules.Trip` |
| Packing, leaving, coming home, the bag, visits | `Application/Household/HouseholdSession.Trips.cs` |
| The save | the `<trips>` element of the household manifest (`HouseholdManifestCodec`); nothing is written before the first trip, and whatever doesn't read is left out on its own |
| Checks | `tests/Simulation/TripChecks.cs` (`dotnet run --project tests/Simulation/SimulationChecks.csproj -- trips` runs only these) |

`TripSnack`, `TripToy`, `TripPlace`, `TripCard` and the present values of `PetAccessory` are saved as numbers: append only.

A step whose write failed (setting off, coming home, opening the bag) did not happen: it is taken again the next time the
household is asked, and nothing is lost or counted twice.

## Pace

Modelled over 500 made-up households of 180 days (medians):

| Player | First trip home | All nine places | All 45 postcards |
| --- | --- | --- | --- |
| Evenings only | Day 4 | Day 19 | Day 54 |
| Around school, about 1.9 trips a day | Day 2 | Day 12 | Day 33 to 36 |
| All day, two pets | Day 2 | Day 10 | Day 26 |

Around school, a first friend comes on day 3, the first present on day 5 or 6 and all nine around day 24. 98% of the trips of
the first week bring something new, 91% of the second, and 46% of weeks three and four. Trip stars come to about 17 a day.
