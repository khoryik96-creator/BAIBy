#!/usr/bin/env python3
"""Leave the composed pet layers out of a build, in a CI checkout only.

Every breed and coat has its own drawings (Resources/BAIby/PetArt), so the game never loads the layers pets were composed
from before that: Base, Markings and Accessories in Resources/BAIby/Pets/{Species}, about 10 MB. Unity packs everything in
a Resources folder, loaded or not, so the build workflows take them out of their own checkout first. Nothing here is
committed: tools/pets and the appearance checks still use the layers.

It stops, changing nothing, if a breed that has layers is missing a drawing.

Usage: python3 tools/build/leave_out_composed_pets.py unity
"""

import shutil
import sys
from pathlib import Path

SPECIES = ("Cat", "Dog", "Rabbit", "Hamster", "Fish")
LAYERS = ("Base", "Markings", "Accessories")
POSES = ("YoungAwake", "YoungRest", "GrownAwake", "GrownRest")


def undrawn(drawn, layers):
    """The drawings missing for the breeds of one species that the layers could stand in for."""
    breeds = sorted(folder for folder in drawn.iterdir() if folder.is_dir()) if drawn.is_dir() else []
    names = {folder.name for folder in breeds}
    composed = {folder.name for part in ("Base", "Markings") if (layers / part).is_dir()
                for folder in (layers / part).iterdir() if folder.is_dir()}
    missing = [str(drawn / name) for name in sorted(composed - names)]
    if not breeds:
        missing.append(str(drawn))
    for breed in breeds:
        coats = [folder for folder in breed.iterdir() if folder.is_dir() and folder.name != "Wear"]
        if not coats:
            missing.append(str(breed))
        missing += [str(coat / (pose + ".bytes")) for coat in coats for pose in POSES if not (coat / (pose + ".bytes")).is_file()]
    return missing


def main(project):
    art = Path(project) / "Assets" / "Resources" / "BAIby"
    missing = [name for species in SPECIES for name in undrawn(art / "PetArt" / species, art / "Pets" / species)]
    if missing:
        raise SystemExit("These drawings are missing, so the composed layers stay in the build:\n" + "\n".join(missing))

    freed = 0
    for species in SPECIES:
        for part in LAYERS:
            folder = art / "Pets" / species / part
            if not folder.is_dir():
                continue
            size = sum(file.stat().st_size for file in folder.rglob("*") if file.is_file())
            shutil.rmtree(folder)
            Path(str(folder) + ".meta").unlink(missing_ok=True)
            freed += size
            print(f"{species}/{part}: left out, {size / 1048576:.1f} MB")
    if freed == 0:
        raise SystemExit(f"No composed layers found under {art / 'Pets'}")
    print(f"{freed / 1048576:.1f} MB the game never loads is left out of this build")


if __name__ == "__main__":
    if len(sys.argv) != 2:
        raise SystemExit(__doc__)
    main(sys.argv[1])
