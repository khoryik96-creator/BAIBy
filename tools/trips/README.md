# Pet trip art

Draws everything pet trips show (`docs/pet-trips.md`) and packs it for the game.

    pip install -r tools/trips/requirements.txt
    python3 tools/trips/build.py

It takes about 20 seconds and writes the same files each time, so a change shows up in git only where a picture changed.

| File | What |
| --- | --- |
| `draw.py` | the brushes: flat shapes with the game's cocoa outline, as SVG, in the sticker colours of `tools/ui/render_stickers.py` |
| `places.py`, `lucky.py` | the nine places, the northern lights, and what only the lucky postcards show |
| `cards.py` | the postcards: what stands in each picture and where the pet goes |
| `poses.py` | the names of the motion drawings a dog or a cat can use on a postcard |
| `friends/` | the nine friends, cut from their own motion drawings |
| `stickers.py` | the trips' stickers: snacks, toys, little gifts, things to do |
| `presents.py` | the presents a friend gives, as loose pieces, and a picture of each for its button |
| `extras.py` | the bowl a fish travels in, the backpack every pet wears on its way, the big bag to pack, the empty bed |
| `roads.py` | the three roads, as bands that repeat while the pet walks |
| `worldmap.py`, `stamps.py` | the map, how each place looks on it, and the passport's stamps |
| `preview.py` | shows postcards with any pet, put together the way the game does it |

The game puts a postcard together itself, with the household's own pet: `PostcardPainting` (`Postcards.cs`) lays the things
of `Cards.txt` on the place, and the pet where its layer says. To see what a change does, build first and then run, for example:

    python3 tools/trips/preview.py cards.png --pet Dog/Corgi/Red --pet Fish/Koi/Red/Young --card Park/First --card Cave/Second

A pet is `Species/Breed/Coat`, with `/Young` for a young one and `/Still` for its portrait where it would use a motion drawing.
Without `--card` all thirty-six pictures are drawn; the fifth postcard of a place is the friend's again, in a gold frame.

Presents hang on the line round each drawn pet's neck, which `tools/pets/necks.py` finds (`PetArt/Necks.txt`). Run it again
after adding a breed or changing a drawing; `tests/Appearance` checks that every drawing has a neck and that every present fits it.
