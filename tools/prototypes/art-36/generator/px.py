"""Small pixel-art toolkit: deterministic noise, palettes, grids, shading and outlines on numpy RGBA canvases."""
import numpy as np
from PIL import Image

T = 36  # art tile


def hexc(c, a=255):
    c = c.lstrip("#")
    return (int(c[0:2], 16), int(c[2:4], 16), int(c[4:6], 16), a)


def ramp(*cs):
    return [hexc(c) for c in cs]


class Rng:
    """Seeded and local: art generation never touches anything else."""

    def __init__(self, seed):
        self.r = np.random.default_rng(seed)

    def f(self, a=0.0, b=1.0):
        return float(self.r.uniform(a, b))

    def i(self, a, b):
        return int(self.r.integers(a, b + 1))

    def pick(self, xs):
        return xs[int(self.r.integers(0, len(xs)))]


def value_noise(w, h, cell, seed, octaves=3):
    """Wrap-tileable value noise in [0,1]. w and h must be multiples of cell."""
    rng = np.random.default_rng(seed)
    out = np.zeros((h, w))
    amp, total = 1.0, 0.0
    c = cell
    for _ in range(octaves):
        gw, gh = max(1, w // c), max(1, h // c)
        g = rng.random((gh, gw))
        ys = np.arange(h) / c
        xs = np.arange(w) / c
        y0 = np.floor(ys).astype(int)
        x0 = np.floor(xs).astype(int)
        ty = ys - y0
        tx = xs - x0
        ty = ty * ty * (3 - 2 * ty)
        tx = tx * tx * (3 - 2 * tx)
        a = g[y0 % gh][:, x0 % gw]
        b = g[y0 % gh][:, (x0 + 1) % gw]
        cc = g[(y0 + 1) % gh][:, x0 % gw]
        d = g[(y0 + 1) % gh][:, (x0 + 1) % gw]
        top = a + (b - a) * tx[None, :]
        bot = cc + (d - cc) * tx[None, :]
        out += amp * (top + (bot - top) * ty[:, None])
        total += amp
        amp *= 0.5
        c = max(1, c // 2)
    return out / total


def seeds(w, h, n, seed, jitter=1.0):
    """About n points spread evenly: one per grid cell, jittered, so no two crowd into slivers."""
    rng = np.random.default_rng(seed)
    side = max(1, int(round((n * w / h) ** 0.5)))
    rows = max(1, int(round(n / side)))
    cw, ch = w / side, h / rows
    pts = []
    for j in range(rows):
        for i in range(side):
            jx, jy = rng.uniform(-jitter / 2, jitter / 2, 2)
            pts.append(((i + 0.5 + jx) * cw, (j + 0.5 + jy) * ch))
    return np.array(pts)


def voronoi(w, h, n, seed, jitter=1.0):
    """Wrap-tileable Voronoi: returns (cell id, f1 distance, f2-f1 edge distance)."""
    pts = seeds(w, h, n, seed)
    yy, xx = np.mgrid[0:h, 0:w]
    best = np.full((h, w), 1e9)
    second = np.full((h, w), 1e9)
    ids = np.zeros((h, w), int)
    for k, (px, py) in enumerate(pts):
        for ox in (-w, 0, w):
            for oy in (-h, 0, h):
                d = np.hypot(xx - (px + ox), yy - (py + oy))
                closer = d < best
                second = np.where(closer, best, np.minimum(second, d))
                ids = np.where(closer, k, ids)
                best = np.where(closer, d, best)
    return ids, best, second - best


def quantize(v, levels):
    """Map [0,1] field to integer bands 0..levels-1."""
    return np.clip((v * levels).astype(int), 0, levels - 1)


def paint(index_map, palette):
    pal = np.array(palette, dtype=np.uint8)
    return pal[index_map]


def to_img(arr):
    return Image.fromarray(arr.astype(np.uint8), "RGBA")


def grid(rows, legend):
    """Text grid -> RGBA array. legend maps char -> (r,g,b,a) or None."""
    h, w = len(rows), max(len(r) for r in rows)
    a = np.zeros((h, w, 4), np.uint8)
    for y, r in enumerate(rows):
        for x, ch in enumerate(r):
            c = legend.get(ch)
            if c is None:
                if ch not in legend and ch != ".":
                    raise KeyError(f"unknown key {ch!r} at {x},{y}")
                continue
            a[y, x] = c
    return a


def over(dst, src, x=0, y=0):
    """Alpha-over src onto dst at x,y (hard alpha: pixels with a>0 replace, partial alpha blends)."""
    h, w = src.shape[:2]
    H, W = dst.shape[:2]
    for j in range(h):
        for i in range(w):
            X, Y = x + i, y + j
            if 0 <= X < W and 0 <= Y < H:
                s = src[j, i]
                if s[3] == 255:
                    dst[Y, X] = s
                elif s[3] > 0:
                    a = s[3] / 255
                    d = dst[Y, X].astype(float)
                    rgb = s[:3] * a + d[:3] * (1 - a)
                    alpha = max(d[3], s[3])
                    dst[Y, X] = (*rgb.astype(np.uint8), alpha)
    return dst


def mix(c1, c2, t):
    return tuple(int(round(c1[i] + (c2[i] - c1[i]) * t)) for i in range(3)) + (255,)


def bayer(x, y):
    m = ((0, 8, 2, 10), (12, 4, 14, 6), (3, 11, 1, 9), (15, 7, 13, 5))
    return (m[y % 4][x % 4] + 0.5) / 16
