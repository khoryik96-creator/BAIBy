# Pet eyes for blinking

Finds the eye boxes in `unity/Assets/Resources/BAIby/PetArt/Eyes.txt` (see docs/pet-art-spec.md, "How it is wired in").
Needs Python with Pillow, NumPy and SciPy (`groomed.py`: OpenCV instead of SciPy). Run with `python3 -I`; each script
takes its paths as arguments.

- `invariant.py <PetArt> <out.json> <sheet.png>`: for each breed and awake pose, the dark shapes that stay the same in
  every coat (eyes, nose), opened to drop thin outlines, paired as two level blobs of similar size. Review the sheet.
- `highlights.py`: catchlight finder (white spots ringed by dark pixels) used by the other two.
- `number.py <this folder> <PetArt> <sheet.png> <Species/Breed/Pose>...`: numbers the catchlights on each pose and writes
  `<sheet.png>.json`; pick the two that are eyes.
- `picks.py <PetArt> <folder>`: the hand-picked pairs (21 poses), measured from their catchlights and clipped to a
  square around each, merged over the automatic boxes into `eyes_final.json`.

Then write `Eyes.txt` from the merged boxes (one line per `Species/Breed/Pose`: left x0 y0 x1 y1, right x0 y0 x1 y1) and run
`tests/Appearance` (PetArtChecks.Eyes). The panda hamster's boxes were measured by hand (the largest warm dark blob inside each
patch, so not the patch itself) and end in `most=1.05`, which keeps the lid off the dark patch round the eye.

The grown-out coats (Fluffy, Overgrown) come after that, for the eyes and the mouths alike:

- `groomed.py <PetArt> [<sheet.png>]`: finds each trimmed eye and muzzle on the grown-out drawings of the same coat and
  pose, and rewrites the lines below the marker in `Eyes.txt` and `Mouths.txt` (`Species/Breed/Coat/Fur/Pose`, only where
  something is off by more than a pixel, with the breed's own options). It names the drawings it is unsure of; look at
  those on the sheet. Lines below the marker are lost on the next run, so change a breed's own line, above it, and run it
  again.
