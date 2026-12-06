"""Imports the registered baby hair growth release (BabyHair/{Age}/{Awake|Rest}/{Style}/{State}.png and
...{State}Regions.png) for the game's four baby ages.

Usage: python3 -I tools/appearance/import_hair_growth.py <release BabyHair folder> [write]

Each style has one growth state that is the hair already shipped (Hair/{Style}/{Pose}): GrowingOut for Coils,
Smooth and Tuft (the same drawing, checked here), ReadyForTrim for Curls (the shipped curls are fuller still than the
release's ReadyForTrim, so they serve as the longest state; checked to be bigger than GrowingOut). The other two states become overlays
HairGrowth/{Style}/{State}/{Pose}(.Regions).bytes, cropped to the hair and its weights with the same box, stored as
lossless RGBA PNGs (region maps keep their green weights at zero alpha), and listed in layout.json like every
other overlay. Older ages (Toddler and up) have no base art in the game yet and are skipped.
"""
import json, os, sys, uuid
import numpy as np
from PIL import Image

src = sys.argv[1]
write = len(sys.argv) > 2 and sys.argv[2] == "write"
repo = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
out = os.path.join(repo, "unity/Assets/Resources/BAIby/Baby/Appearance")
AGES = ["Newborn", "Sitter", "Crawler", "Walker"]
STYLES = ["Curls", "Coils", "Smooth", "Tuft"]
STATES = ["FreshTrim", "GrowingOut", "ReadyForTrim"]
SHIPPED = {"Curls": "ReadyForTrim", "Coils": "GrowingOut", "Smooth": "GrowingOut", "Tuft": "GrowingOut"}

layout_path = os.path.join(out, "layout.json")
layout = json.load(open(layout_path))
overlays = {o["path"]: o for o in layout["overlays"]}
sizes = {p["name"]: (p["width"], p["height"]) for p in layout["poses"]}


def rgba(path):
    return np.array(Image.open(path).convert("RGBA"))


def shipped_full(style, pose):
    o = overlays[f"Hair/{style}/{pose}"]
    w, h = sizes[pose]
    full = np.zeros((h, w, 4), np.uint8)
    img = rgba(os.path.join(out, f"Hair/{style}/{pose}.bytes"))
    full[o["y"]:o["y"] + o["height"], o["x"]:o["x"] + o["width"]] = img
    return full


def meta(path, folder=False):
    if os.path.exists(path + ".meta"):
        return
    kind = "folderAsset: yes\nDefaultImporter:" if folder else "TextScriptImporter:"
    with open(path + ".meta", "w") as f:
        f.write(f"fileFormatVersion: 2\nguid: {uuid.uuid4().hex}\n{kind}\n  externalObjects: {{}}\n  userData:\n"
                "  assetBundleName:\n  assetBundleVariant:\n")


def ensure(folder):
    parts = os.path.relpath(folder, out).split(os.sep)
    cur = out
    for part in parts:
        cur = os.path.join(cur, part)
        os.makedirs(cur, exist_ok=True)
        meta(cur, folder=True)


added = []
worst = 0.0
for age in AGES:
    for pose_kind, suffix in (("Awake", ""), ("Rest", "Rest")):
        pose = age + suffix
        w, h = sizes[pose]
        for style in STYLES:
            folder = os.path.join(src, age, pose_kind, style)
            areas = []
            for state in STATES:
                img = rgba(os.path.join(folder, state + ".png"))
                reg = rgba(os.path.join(folder, state + "Regions.png"))
                if img.shape[:2] != (h, w) or reg.shape != img.shape:
                    raise SystemExit(f"{pose} {style} {state}: {img.shape} / {reg.shape} on a {w}x{h} pose")
                if state == SHIPPED[style]:
                    shipped = shipped_full(style, pose)
                    areas.append(int((shipped[..., 3] > 40).sum()))
                    if style == "Curls":
                        continue
                    # The shipped hair stands in for this state: it must be (nearly) the same drawing.
                    diff = np.abs(shipped[..., 3].astype(int) - img[..., 3].astype(int)).mean()
                    worst = max(worst, diff)
                    continue
                areas.append(int((img[..., 3] > 40).sum()))
                used = (img[..., 3] > 0) | (reg[..., :3].sum(axis=-1) > 0)
                ys, xs = np.nonzero(used)
                x0, x1, y0, y1 = int(xs.min()), int(xs.max()) + 1, int(ys.min()), int(ys.max()) + 1
                rel = f"HairGrowth/{style}/{state}/{pose}"
                entry = {"path": rel, "pose": pose, "x": x0, "y": y0, "width": x1 - x0, "height": y1 - y0}
                added.append(entry)
                if write:
                    dest = os.path.join(out, rel)
                    ensure(os.path.dirname(dest))
                    Image.fromarray(img[y0:y1, x0:x1], "RGBA").save(dest + ".bytes", format="PNG", optimize=True)
                    Image.fromarray(reg[y0:y1, x0:x1], "RGBA").save(dest + "Regions.bytes", format="PNG", optimize=True)
                    meta(dest + ".bytes")
                    meta(dest + "Regions.bytes")
            if not areas[0] < areas[1] < areas[2]:
                raise SystemExit(f"{pose} {style}: hair does not grow {areas}")

print(f"{len(added)} overlays; shipped-state mismatch at most {worst:.1f}/255 mean alpha")
if worst > 8:
    raise SystemExit("a shipped hair layer no longer matches its growth state")
if write:
    layout["overlays"] = [o for o in layout["overlays"] if not o["path"].startswith("HairGrowth/")] + added
    with open(layout_path, "w") as f:
        json.dump(layout, f, indent=1)
        f.write("\n")
