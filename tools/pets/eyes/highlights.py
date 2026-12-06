import numpy as np
from PIL import Image
from scipy import ndimage as nd

def load(p):
    im = Image.open(p).convert('RGBA'); return im, np.asarray(im).astype(float)

def highlights(a, t):
    rgb, al = a[..., :3], a[..., 3]
    L = rgb @ [0.299, 0.587, 0.114]
    ys, xs = np.nonzero(al > 128); top, bot = ys.min(), ys.max()
    dark = (L < 130) & (al > 200)
    hi = (L > t) & (al > 200); hi[int(top + (bot - top) * 0.6):] = False
    lab, n = nd.label(hi); out = []
    for i, sl in enumerate(nd.find_objects(lab), 1):
        m = lab[sl] == i; s = int(m.sum())
        if s < 3 or s > 1500: continue
        cy, cx = nd.center_of_mass(m); cy += sl[0].start; cx += sl[1].start
        r = max(2.5, np.sqrt(s / np.pi))
        # dark pixels must surround it closely on most sides (pupil / iris outline)
        hits = 0
        for ang in np.linspace(0, 2 * np.pi, 12, endpoint=False):
            for step in np.arange(r, r + 3 * r + 6):
                y, x = int(cy + np.sin(ang) * step), int(cx + np.cos(ang) * step)
                if 0 <= y < a.shape[0] and 0 <= x < a.shape[1] and dark[y, x]: hits += 1; break
        if hits >= 8: out.append((cx, cy, s))
    return out, (xs.min(), top, xs.max(), bot)

def eye_box(a, cx, cy, fur, limit):
    rgb = a[..., :3]; box = [cx, cy, cx, cy]
    for ang in np.linspace(0, 2 * np.pi, 24, endpoint=False):
        last = (cx, cy)
        for step in range(1, int(limit)):
            x, y = cx + np.cos(ang) * step, cy + np.sin(ang) * step
            xi, yi = int(round(x)), int(round(y))
            if not (0 <= yi < a.shape[0] and 0 <= xi < a.shape[1]) or a[yi, xi, 3] < 128: break
            if np.abs(rgb[yi, xi] - fur).sum() < 60: break
            last = (x, y)
        box = [min(box[0], last[0]), min(box[1], last[1]), max(box[2], last[0]), max(box[3], last[1])]
    return box

def find_pair(a):
    for t in (232, 220, 205):
        hs, (bx0, top, bx1, bot) = highlights(a, t)
        W = bx1 - bx0
        # merge highlights of one eye: keep the biggest within reach
        hs.sort(key=lambda h: -h[2]); eyes = []
        for h in hs:
            if all(np.hypot(h[0] - e[0], h[1] - e[1]) > max(14, 3.5 * np.sqrt(e[2] / np.pi)) for e in eyes): eyes.append(h)
        best = None
        for A in eyes:
            for B in eyes:
                if A[0] >= B[0]: continue
                dx, dy = B[0] - A[0], abs(B[1] - A[1])
                if dx < W * 0.1 or dx > W * 0.55 or dy > W * 0.06: continue
                ratio = min(A[2], B[2]) / max(A[2], B[2])
                if ratio < 0.3: continue
                score = ratio + (A[2] + B[2]) / 400 - dy / (W * 0.06) - ((A[1] + B[1]) / 2 - top) / (bot - top)
                if not best or score > best[0]: best = (score, A, B)
        if best:
            _, A, B = best
            mx, my = int((A[0] + B[0]) / 2), int((A[1] + B[1]) / 2)
            patch = a[my - 3:my + 4, mx - 3:mx + 4, :3].reshape(-1, 3)
            fur = np.median(patch, axis=0)
            lim = (B[0] - A[0]) * 0.48
            return [eye_box(a, A[0], A[1], fur, lim), eye_box(a, B[0], B[1], fur, lim)], fur
    return [], None

def valid(e):
    if len(e) != 2: return False
    (a0, a1, a2, a3), (b0, b1, b2, b3) = e
    wa, ha, wb, hb = a2 - a0, a3 - a1, b2 - b0, b3 - b1
    if min(wa, ha, wb, hb) < 8: return False
    if not (0.65 < wa / ha < 1.5 and 0.65 < wb / hb < 1.5): return False
    if min(wa * ha, wb * hb) / max(wa * ha, wb * hb) < 0.6: return False
    d = (b0 + b2) / 2 - (a0 + a2) / 2
    if not (0.3 < (wa + wb) / 2 / d < 0.95): return False
    if abs((a1 + a3) / 2 - (b1 + b3) / 2) > 0.25 * (ha + hb) / 2: return False
    return True
