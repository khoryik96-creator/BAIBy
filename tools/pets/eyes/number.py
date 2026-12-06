import sys, glob, json
sys.path.insert(0, sys.argv[1])
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from eyes3 import load, highlights
root, out, keys = sys.argv[2], sys.argv[3], sys.argv[4:]
font = ImageFont.load_default(size=22) if hasattr(ImageFont, 'load_default') else None
tiles = []; cands = {}
for k in keys:
    sp, br, pose = k.split('/')
    f = sorted(glob.glob(f'{root}/{sp}/{br}/*/{pose}.bytes'))[0]
    im, a = load(f); hs, bb = highlights(a, 215)
    hs = [h for h in hs if h[2] >= 12]
    hs.sort(key=lambda h: -h[2]); keep = []
    for h in hs:
        if all(np.hypot(h[0]-q[0], h[1]-q[1]) > 12 for q in keep): keep.append(h)
    keep = keep[:9]; cands[k] = [[round(h[0]), round(h[1]), int(h[2])] for h in keep]
    x0, y0, x1 = bb[0], bb[1], bb[2]; y1 = y0 + int((bb[3] - bb[1]) * 0.55)
    c = Image.new('RGBA', (x1 - x0, y1 - y0), (235, 230, 220, 255)); c.alpha_composite(im.crop((x0, y0, x1, y1)))
    c = c.convert('RGB'); sc = 380 / c.width; c = c.resize((380, int(c.height * sc))); d = ImageDraw.Draw(c)
    for i, h in enumerate(keep):
        X, Y = (h[0] - x0) * sc, (h[1] - y0) * sc
        d.ellipse([X-4, Y-4, X+4, Y+4], fill=(255, 0, 0)); d.text((X + 5, Y - 24), str(i), fill=(255, 0, 0), font=font)
    d.text((4, c.height - 26), k.split('/', 1)[1], fill=(0, 0, 0), font=font); tiles.append(c)
json.dump(cands, open(out + '.json', 'w'))
rows = [tiles[i:i + 3] for i in range(0, len(tiles), 3)]
H = sum(max(t.height for t in r) + 4 for r in rows); s = Image.new('RGB', (3 * 384, H), 'white'); y = 0
for r in rows:
    for i, t in enumerate(r): s.paste(t, (i * 384, y))
    y += max(t.height for t in r) + 4
s.save(out)
