# The painted swats

The Persian and the Norwegian Forest Cat answer a tap too many with GPT's own pictures of the four moves, from the `cat-reactions` folders of the pet packs on the branch `art/pet-wish-five`. Those are 176 pixels small; here each picture is four times as large, sharpened with Real-ESRGAN's model for line art, with GPT's colours. Nothing in them was redrawn. The other cats' moves are drawn by the game from GPT's drawing program (`CatReactionRig`), at any size.

There is a file for each breed and length of fur. The game fetches the one for the cat in the room (`CatReactionPictures`) from the commit that is pinned there. **After changing a file, pin the new commit.** `CatReactionPack` reads them:

- `SWAT`, the version (1), and how large a kitten is beside a grown cat (a 32-bit float);
- the names of the coats;
- sixteen pictures: a PNG of 256 colours in the first coat, and the 256 colours of every coat. All coats share the drawing;
- for each of the four moves, one place for every thirtieth of a second: which picture, and where the middle of its lower edge is from the cat's feet, to the right and up, for a grown cat and for a kitten, in hundredths of a pixel of GPT's 176-pixel cell.

All numbers are little-endian; a text is its length in one byte and then its letters. The moves go to the right; the game mirrors them for a tap on the left. A palette's colour is put over the list of colours, and what the cat wears stays off while it plays.
