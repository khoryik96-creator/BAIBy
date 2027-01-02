# Interface style: Sticker book

The interface is drawn like the babies and pets: flat candy colours with a chunky lip under everything you can press. Strong
colours have the art's cocoa outline; paper and soft grounds only a shade of their own, so a page is calm and what matters
stands out. The tokens and basic shapes are in
[`NurseryPreview.Theme.cs`](../unity/Assets/BAIby/Presentation/NurseryPreview.Theme.cs), the shared parts in
[`NurseryPreview.Parts.cs`](../unity/Assets/BAIby/Presentation/NurseryPreview.Parts.cs) and the full-screen pages in
[`NurseryPreview.Pages.cs`](../unity/Assets/BAIby/Presentation/NurseryPreview.Pages.cs). New screens use them rather than
new colours or shapes.

## The rules

0. **One main thing per page.** A handful of buttons at most, the rest one tap away. Before a page gets one more button,
   number or line, something else leaves it or moves behind what it belongs to. A hub (the Journey) is doors only; a page
   behind a door does one thing.
1. **What you can press stands on a lip. What you can only read has none.** Buttons, tiles, cards that open something and
   tabs are stickers (`Sticker`, `Chunk`, `ActionButton`); notes and numbers sit flat on Mist or Butter, or wear an
   outline alone (`Edge`) where they lie over the room's art.
2. **One colour, one meaning.** Fern is the main action and progress, Honey is what is chosen (and stars and wishes),
   Berry asks for attention. Azure is the Rare rank and Grape the Exotic one. One Fern button a screen.
3. **Show the thing.** An action wears its picture (`Art`), a tab or a small control its line icon (`Icon`). An icon never
   stands without its word, except the cross and the grown-ups' lock.
4. **One way out.** Every sheet and page closes with the cross at its top right and goes back to where it was opened. The
   phone's Back key does the same.
5. **Few words, never tiny.** One short line under a title, and only when it says something the picture doesn't. Nothing a player reads is under 13 points.
6. **Rewards get the whole screen.** A new pet, a coat, a level or a new room is celebrated full screen, not in a line of
   text.
7. **Grown-ups' things are behind the gate.** Prices, the shop for grown-ups, settings, goodbyes and the playtest controls
   are never in reach of a child's tap.

## Units

The canvas is 720 units wide on a phone (CanvasScaler reference 720 x 1120, Expand). At the 390-point target one mockup
pixel is `Px(1)` = 1.85 units, so 13 points are 24 units and a 44-point touch target is 82. Keep touch targets at 82
units or more. The lip counts (`Sticker` adds it to the tap area), and a small control can take a taller tap than it looks
(`raycastPadding`, as `Segments` does). A sheet's contents are 644 units wide (`SheetPad` 38 on each side), a page's 660
(`StackWidth`). A sheet stays under about 55% of a phone's height, so the room stays in view.

## Type

| Role | Font | Use |
| --- | --- | --- |
| Heading | Baloo 2 ExtraBold | Titles, names, numbers, buttons, tile and tab names |
| Strong | Nunito ExtraBold | Chips, small labels |
| Body | Nunito Bold | Everything else |

`Label(...)` picks the role from the weight and size, and `SetRole` changes it. The fonts are in `Resources/BAIby/Fonts`
(SIL OFL, licence beside them); when they cannot load, the built-in font is used. `FitText(text, min, max)` lets a line
shrink to fit its box; the maximum is 24 units or more, and the box is at least 1.4 times that tall, so it shrinks only
for an unusually long name.

## Colour

| Token | Hex | Use |
| --- | --- | --- |
| Cream | `#FFF1DC` | The pages' ground |
| Paper | `#FFFBF3` | Sheets, cards, white buttons |
| Ink | `#4A2F22` | Text, icons, outlines and lips: the art's own outline |
| Secondary | `#6E4E3C` | Quiet lines |
| Mist | `#FFF1DC` | Quiet wells on paper: rows that only inform, tracks, fields |
| Divider | `#EBD5B8` | Dotted edges, lines and marks still to come |
| Fern | `#8CD17D` | The main action, progress, done |
| Honey | `#FFCF4A` | What is chosen, stars, wishes, the Super premium rank |
| Berry | `#FF9AAE` | Needs attention: a dot, "Late", "New!" on a new thing |
| Azure, Grape | `#9BD7FF`, `#C9B2FF` | The Rare and Exotic ranks |
| Royal, RoyalGold | `#B79DF6`, `#E3A021` | The Royal pellets and nothing else: `RoyalCard` (purple, a gold outline and lip) with `Glitter` |
| FernSoft, Butter, Blush, Sky, Lilac, Peach, Mint | `#DFF3D6`, `#FFE7A8`, `#FFDCE2`, `#DAF0FF`, `#EBE2FF`, `#FFE0CC`, `#D6F3E2` | The same families as soft grounds |
| FernDeep, ButterInk, BlushInk | `#35692C`, `#5E3F10`, `#96293D` | Coloured words |

Words on a full-strength colour are always Ink. Need bars have a colour each: Fullness `#FF8A5C`, Comfort `#B99BFF`,
Energy `#FFC83D`, Clean `#6CC3F5`, Health `#7BCB6B`. Text keeps a contrast of at least 4.5:1 against its ground.

## Shape

Outlines are 3 mockup pixels with a 4-pixel lip on buttons, cards and tiles, 2.5 with none on chips, bars and pictures.
On a quiet fill (Paper, Cream and the soft grounds) `StickerShape` draws both at 0.62 of that, in a deeper shade of the fill
(`IsQuiet`, `Deeper`); a strong fill keeps the Ink outline.
Radii: sheets 28 at the top, cards 20 to 22, tiles and buttons 16 to 20; chips and bars are fully round. Nothing has a
blurred shadow and nothing is see-through: sheets are solid, and a page behind a sheet is shaded.

Each shape is a mesh on an ordinary `Image`, smooth at any size with no texture and no mask:

- `StickerShape` draws the outline, the fill and the lip round whatever `SoftShapes` made the image: a card of any
  radius, a pill, a disc or a filled bar. The outline is inside the rect and the lip hangs below it. Its fill is one flat
  colour, so a picture needs `PictureShape`.
- `PictureShape` fills a round-cornered card with a picture, cropped and never stretched; it can centre on a face.
- `RingShape`, `RoadShape`, `HillShape` and `SunRays` draw a milestone's ring, the dream home's road, a round hill and the
  rays behind a reveal.

## Pictures

| What | Where | Made by |
| --- | --- | --- |
| Stickers, 192 px, never tinted | `Resources/BAIby/UI/Stickers`, `Art("Bottle")`, `ArtAt`, `SetArt` | [`tools/ui/render_stickers.py`](../tools/ui/render_stickers.py) |
| Line icons, 96 px white, tinted in game | `Resources/BAIby/UI/Icons`, `Icon("Heart")`, `IconAt` | [`tools/ui/render_icons.py`](../tools/ui/render_icons.py) |
| Room cards | `Resources/BAIby/UI/Rooms`, `ThemeCard(theme)` | [`tools/ui/render_room_cards.py`](../tools/ui/render_room_cards.py) |

A sticker is a 64 x 64 drawing with a 3-unit cocoa outline, a lighter glint and a darker shade. To add one, draw it in
the script and run it; existing files keep their GUIDs. Faces and portraits come from the pet and baby art itself
(`CompanionPortrait`, `PictureOf`), so a coat or an outfit always shows.

## Building blocks

- **Sheets:** `Tray(name, false, height)` is a bottom sheet; `SheetTitle` gives its title and cross, `SetSheetHeight` its
  height, `SheetNote` a line for what just happened.
- **Buttons:** `ActionButton` (Fern for the main action, Paper for the rest), `IconButton` and `ArtButton` for square
  ones, `Chunk` for a button you fill yourself. What cannot be pressed now loses its lip or fades.
- **Tiles:** `CareTile` makes an action's tile and `TileFace` places its picture, its name, its small line and the bar of
  the need it fills. In a low tile the picture stands beside the name, so it never shrinks to a speck. A tile turns yellow
  when the little one asks for it or its need is low. That is all it does: no second mark.
- **Choices:** `Segments` for two to six short choices (equal, unless a long word needs room from the short ones),
  `ChoiceRow` for a wide choice with its effects, `ListRow` for a row that opens something or carries a switch,
  `ChosenMark` for the tick on a chosen card.
- **Small parts:** `Pill` and `Tag` (chips), `PriceTag` (stars or money), `Pips` (levels), `Bar`, `TimingBar` (the mini
  games' green zone), `StepMark` with `StepLine` (steps on a line), `Strip` (a row of pictures to pick from; a swipe up or
  down on it moves the page, `RowScroll`), `FaceDisc` (someone's face), `StarChip` (the stars to spend).
- **Pages:** `Page` is a full screen on Cream that scrolls under its `PageHead`; `TabBar` is the row of tabs with icons
  and names. What just happened shows for a few seconds on a Butter card over the menu or the page's own button.
- **Special looks** (`CrownMark`): a premium look that is not owned wears a small crown on its corner, where an earned look
  has a tag with its days. Tapping it previews the item, and the sheet's line names the pack and Grown-ups. Never a price,
  a lock icon or a shop link in a picker.
- **Health** (`HealthBubble`): a cream disc beside the head with a picture of what is the matter: a thermometer or the
  medicine bottle. Under the weather only the chip at the top says so. The speech bubble takes the other side.

## Layout

- **Loading** (`WebGLTemplates/BAIby`): the web page waits on Cream with the toy-block logo and an outlined bar, and offers
  **Try again** if the game cannot open. Unity's own start screen has the same ground (`BuildPreview.CreamSplash`). In a
  wide window the game is a column with an outline down both sides.
- **One place for each thing.** A screen says something once: in the words, on the tile, in a bubble or on a chip, never in two
  of them. What is about later (the crown, gifts, rooms) has a page or a sheet of its own, and shows on the main screens only
  while something waits there.
- **Home** (`HomePanel`, `NurseryPreview.HomePage`) is one of the family at a time, large and alive in its own room, down to the
  edge of the screen. Under it one tag says its name and how it is ("Fern · Hungry"); a tap on the pet or the tag opens its room,
  and a swipe, an arrow or a face brings the next. Over the menu is one row of round **faces**: first the **house**, the way to the big room with everyone in
  it (with a lock while there is no Big House: a tap leads through the grown-ups' check to it), then the family, the chosen one
  ringed in Honey, with a dot for who needs something, a Moon for a resting one and a suitcase for one on a trip, and **+** to adopt.
- **The side of Home** (`HomeCorners`) has up to four round pictures: Hearts, Gate, Show and Family. They say nothing until something
  waits there; then one is yellow with a word ("Full", "3", "+3"), and its tap goes straight to that. At the top are the home's fame, the stars
  and the grown-ups' lock. Only a baby that waits to be met has a card on the page.
- **Say goodbye** is in the grown-ups' settings, for whoever is on Home, and the **Keepsakes** are at the end of the Fame page.
- **Main menu:** Home, Journey, Wish and Shop on a bar at the bottom of those pages. A pink dot marks a badge to claim, a
  room to build or a free wish. A sheet opened from a page lies over it, so closing it leads back there.
- **A room** fills the screen, with one sheet at the bottom. At the top: the house (Home), the name plate (name, day and
  stage, with the health bar for a baby or the Paw Power for a pet) and the star chip, which opens Today's goals. A
  tap on the name plate opens Growth, and on the Paw Power its sheet. The row under it is empty unless the little one is
  unwell, a present is on its way or crown coins wait.
- **A pet has room in its room** (`PetVisuals.RoomShare`): a kitten or a puppy is about a tenth of the screen's height, a grown one
  about a seventh, and it walks slower for it. Only Home shows one close up.
- **Room tabs** (`NurseryPreview.Tabs`): the care sheet shows one tab at a time; the yellow tab says which. **Care**
  has the tile for each need (meals, soothing, rest, washing, grooming, trims, the doctor or vet), **Play** toys, games,
  walks, Talk, Photo and the Arcade, **Grow** Growth, Routine, Upgrades and a dog's or cat's Tricks, **Style** outfits
  (a pet's Dress up), the room and the Shop. Up to five tiles share a row. Tiles of other tabs are hidden by a CanvasGroup and keep their state.
  Going Home opens the next room on Care.
  A pet's verbs split between Care and Play (petting, wand, walks, fetch, the wheel, holding, following a finger and floor
  time are Play), but the best way to fill a need is always on Care.
- **A walk** (`NurseryPreview.Walk`, [walks.md](walks.md)) fills the screen: the path below, a bar with the way home and **Skip** above,
  nothing else. Its bath has one line of words and a bar.
- **The Big House** (`NurseryPreview.BigHouse`, `HouseStage`) is a room wider than the screen: it swipes sideways, its pets
  are small enough for all six to stand on one screen, and its dock has three tiles that call everyone at once, one for friends
  and one for a photo of them all. Its own drawings come from [`tools/rooms/render_big_house.py`](../tools/rooms/render_big_house.py).
- **Family photos** (`NurseryPreview.HousePhotos`, `PhotoPlan`) are prints on white paper, laid out afresh from the room and
  the pets' portraits; no picture is saved. A golden one (six pets, every eye open) has Honey paper, three stars and a sunny
  page behind it. The newest hangs small under the stars.
- **Best friends** (`NurseryPreview.HouseFriends`, `HouseDuo`, `Housemates`) are told with hearts, never with numbers. The
  Friends sheet has one row of faces: the first tap picks one (Fern behind its face) and shows its three hearts with each of the
  others in place of their names, the second starts a playdate. A Moon marks who has played today. In the room the same three
  hearts show over the two that came closer. Best friends get one print on pink paper with three hearts, on a pink page.
- **Need bars** sit on the tile that fills them, so there is no separate card of rings. An active helper's floor is a
  small Ink dot on the bar (`NeedMeter.SetFloor`).
- **The sheet's first row** is what just happened, in two lines at most: whole sentences first, then "…", and a tap shows
  the rest. The other companion's face stands at its right, and once today's goals have opened a room of the dream home a yellow
  "Build it!" beside it. The goals themselves are behind the stars.
- **Timers** (`ActionClock`, `NurseryPreview.Timers`): a tile with a limit wears a pill on its top edge: Paper with a
  countdown or "2 left", Fern with **Now**, Berry with **Late**, Mist when used up until midnight. The next present shows
  as its picture and "1h 15m" under the stars.
- **Paw Power** (`NurseryPreview.PawPower`): a pet's number on the right end of its name plate, with a berry dot when a level
  can be paid for. Its sheet has the number at 104 units, the three gifts as ten
  steps each (Azure, Honey for a full ten), **Level up** in Fern with its price in hearts, and the way to the crown.
- **The heart jar** (`NurseryPreview.HeartJar`): the first picture at the side of Home, and a full Blush screen under turning rays when
  the game opens after four hours or more.
- **The garden gate** (`NurseryPreview.GardenGate`): the second. Its page has the drawn garden on top of the friends book. Visitors stand in it as shadows (their
  own picture under one dark tint) with a bobbing "?", a Wish pet in a pulsing glow of its tier's colour and a shiny one with
  twinkles. Meeting one fills the screen like the hearts do: Sky while it is a shadow, then Butter for a shiny one, the
  tier's tint for a Wish pet and soft green for the rest. The **friends book** is four across, shadows without a name until met.
- **Arcade** (`NurseryPreview.Arcade`): Bubble pop on a painted sky, golden bubbles worth 5, Play again in Fern. A bubble
  pops as it is touched (`TouchDown`); everything that stands still waits for the finger to lift, as a button does.
- The care sheet sizes its tiles to the screen height. Where a tall sheet still leaves the baby too little room, as in a
  short desktop window, the camera steps back and the feet go behind the sheet (`NurseryVisuals.SetOpenBand`): the face
  always shows. The speech bubble floats above the head. Where the header would push it onto the face it goes beside the
  face, with its tail on its side, and it waits while a note leaves room for neither.
- A **present** stands on the floor (`NurseryPreview.Drops`): beside the pet, or at the left of a baby's room, a little
  nearer than the baby's feet.
- The Talk sheet keeps its optional text field at the top, above the feeling chips, and rises over the on-screen keyboard
  while the field is focused on a phone.
- A diaper change and a fish's Wipe glass share one kind of sheet: smudges on a pane, wiped by tap or swipe
  (`DiaperWipeInput`), with a one-tap quick way.
- **Developer mode** (Settings, behind the gate, or `?dev=1`) opens everything and adds Next day to the Grow tab.

The speech bubble says what the little one wants. What just happened appears on the sheet's note line, and a finished goal
or a reminder on a card under the header (`ShowTopHint`). A reminder also shows on a page, under its title and tabs.
