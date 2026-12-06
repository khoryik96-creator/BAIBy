import sys, glob, collections, json
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage as nd
g = collections.defaultdict(list)
for f in sorted(glob.glob(sys.argv[1] + '/*/*/*/*Awake.bytes')):
    if '/Wear/' in f or '/Fish/' in f: continue
    p = f.split('/'); g[(p[-4], p[-3], p[-1][:-6])].append(f)
res = {}; tiles = []
for k, fs in sorted(g.items()):
    ims = [np.asarray(Image.open(f).convert('RGBA')).astype(float) for f in fs]
    A = ims[0]; al = A[..., 3] > 200
    L = [im[..., :3] @ [0.299, 0.587, 0.114] for im in ims]
    dark = np.all([l < 110 for l in L], axis=0) & al
    if len(ims) > 1:
        var = np.max([np.abs(im[..., :3] - A[..., :3]).sum(-1) for im in ims[1:]], axis=0)
        dark &= var < 40
    ys, xs = np.nonzero(al); top, bot, x0, x1 = ys.min(), ys.max(), xs.min(), xs.max(); W = x1 - x0
    dark[int(top + (bot - top) * 0.6):] = False
    r = max(3, int(W * 0.012))
    blob = nd.binary_opening(dark, structure=np.ones((2 * r + 1, 2 * r + 1)))
    blob = nd.binary_fill_holes(nd.binary_closing(blob | (np.all([l > 225 for l in L], axis=0) & nd.binary_dilation(blob, iterations=r * 2)), iterations=2))
    lab, n = nd.label(blob); objs = []
    for i, sl in enumerate(nd.find_objects(lab), 1):
        m = lab[sl] == i; s = m.sum()
        h, w = sl[0].stop - sl[0].start, sl[1].stop - sl[1].start
        if s < 40 or w > W * 0.3 or h > W * 0.3: continue
        objs.append((sl[1].start, sl[0].start, sl[1].stop, sl[0].stop, s))
    best = None
    for a in objs:
        for b in objs:
            if a[0] >= b[0] or a[2] > b[0]: continue
            ca, cb = (a[1] + a[3]) / 2, (b[1] + b[3]) / 2
            wa, wb = a[2] - a[0], b[2] - b[0]
            dx = (b[0] + b[2]) / 2 - (a[0] + a[2]) / 2
            if abs(ca - cb) > 0.3 * max(a[3] - a[1], b[3] - b[1]) or dx > W * 0.6: continue
            ratio = min(a[4], b[4]) / max(a[4], b[4])
            if ratio < 0.55: continue
            sc = ratio + (a[4] + b[4]) / (W * W) * 30
            if not best or sc > best[0]: best = (sc, a, b)
    im = Image.fromarray(A.astype(np.uint8)); d = ImageDraw.Draw(im)
    if best:
        res['/'.join(k)] = [list(map(int, best[1][:4])), list(map(int, best[2][:4]))]
        for b in best[1:]: d.rectangle(b[:4], outline=(255, 0, 0, 255), width=2)
        e = best[1:]; cx0 = min(e[0][0], e[1][0]) - 20; cy0 = min(e[0][1], e[1][1]) - 20; cx1 = max(e[0][2], e[1][2]) + 20; cy1 = max(e[0][3], e[1][3]) + 20
        t = Image.new('RGBA', (cx1 - cx0, cy1 - cy0), (235, 230, 220, 255)); t.alpha_composite(im.crop((cx0, cy0, cx1, cy1)))
    else:
        t = Image.new('RGBA', (100, 50), (255, 0, 0, 255))
    t.thumbnail((150, 70)); tiles.append(t.convert('RGB'))
json.dump(res, open(sys.argv[2], 'w'), indent=1)
print('found', len(res), 'of', len(g)); print([k for k in g if '/'.join(k) not in res])
cols = 8; s = Image.new('RGB', (cols * 154, ((len(tiles) + cols - 1) // cols) * 74), 'white')
for i, t in enumerate(tiles): s.paste(t, ((i % cols) * 154, (i // cols) * 74))
s.save(sys.argv[3])
