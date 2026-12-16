"""Terrain atlases: each is 144x144, four by four 36 px tiles, and wraps, so any tile meets any neighbour seamlessly."""
import os
import numpy as np
from px import *

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "out", "terrain")
os.makedirs(OUT, exist_ok=True)
A = 288
K = (A // 144) ** 2  # feature counts scale with the atlas's area


def bevel_cells(ids, edge, seam_w=1.0):
    """For raised cells: seam mask, lit (top-left facing) and shaded (bottom-right facing) rims."""
    h, w = ids.shape
    seam = edge < seam_w
    up = np.roll(seam, 1, 0) | np.roll(seam, 1, 1) | np.roll(np.roll(seam, 1, 0), 1, 1)
    down = np.roll(seam, -1, 0) | np.roll(seam, -1, 1) | np.roll(np.roll(seam, -1, 0), -1, 1)
    lit = up & ~seam & ~down
    shade = down & ~seam
    return seam, lit, shade


def domes(w, h, n, seed, levels):
    """Voronoi lumps lit as domes from the top left: returns tone in 0..levels-1 plus the seam mask."""
    pts = seeds(w, h, n, seed)
    yy, xx = np.mgrid[0:h, 0:w]
    best = np.full((h, w), 1e9); second = np.full((h, w), 1e9)
    vx = np.zeros((h, w)); vy = np.zeros((h, w))
    for (px_, py_) in pts:
        for ox in (-w, 0, w):
            for oy in (-h, 0, h):
                dx = xx - (px_ + ox); dy = yy - (py_ + oy)
                d = np.hypot(dx, dy)
                closer = d < best
                second = np.where(closer, best, np.minimum(second, d))
                vx = np.where(closer, dx, vx); vy = np.where(closer, dy, vy)
                best = np.where(closer, d, best)
    edge = second - best
    r = np.maximum(best + edge / 2, 1)
    light = -(vx + vy) / np.sqrt(2) / r  # +1 at the lit top-left of a lump
    rim = np.clip(edge / 3.0, 0, 1)      # lumps fall off toward their seams
    b = light * 0.65 + rim * 0.55 - 0.15
    tone = np.clip(((b + 0.6) / 1.4 * levels).astype(int), 0, levels - 1)
    return tone, edge < 0.9


def stamp(canvas, x, y, rows, legend):
    h, w = canvas.shape[:2]
    for j, r in enumerate(rows):
        for i, ch in enumerate(r):
            c = legend.get(ch)
            if c is not None:
                canvas[(y + j) % h, (x + i) % w] = c


PEBBLES = [
    [".ab", "abc", ".cd"],
    ["ab.", "bcd", ".dd"],
    [".a.", "abd", ".d."],
    ["ab", "cd"],
    [".ab.", "abbc", ".ccd"],
]


def pebbles(canvas, rng, n, cols, shadow, keep_out=None):
    legend = {"a": cols[0], "b": cols[1], "c": cols[2], "d": shadow}
    for _ in range(n):
        p = rng.pick(PEBBLES)
        x, y = rng.i(0, A - 1), rng.i(0, A - 1)
        stamp(canvas, x, y, p, legend)


def dirt_floor(seed=11):
    rng = Rng(seed)
    pal = ramp("#5e3826", "#7a4a31", "#8f5a3b", "#a06a46", "#b27c55")
    n = value_noise(A, A, 72, seed, 2) * 0.35 + value_noise(A, A, 12, seed + 5, 2) * 0.4 + value_noise(A, A, 6, seed + 1, 2) * 0.25
    band = np.digitize(n, [0.36, 0.47, 0.6, 0.7]) + 0
    band = np.clip(band, 0, 4)
    band = np.where(band == 0, 1, band)
    img = paint(band, pal)
    # Fine grit: single specks, light and dark, sparse.
    g = np.random.default_rng(seed + 2).random((A, A))
    img[g < 0.018] = pal[0]
    img[(g > 0.985)] = pal[4]
    # Cracks: short dark wandering lines.
    for _ in range(9 * K):
        x, y = rng.i(0, A - 1), rng.i(0, A - 1)
        dx = rng.pick([-1, 1])
        for _ in range(rng.i(4, 8)):
            img[y % A, x % A] = pal[0]
            if rng.f() < 0.6:
                x += dx
            else:
                y += 1
    pebbles(img, rng, 26 * K, ramp("#c9a07a", "#a27a58", "#7d5a40"), pal[0])
    pebbles(img, rng, 10 * K, ramp("#a8a4ac", "#85808c", "#615c68"), pal[0])
    return img


def stone_floor(seed=21):
    rng = Rng(seed)
    pal = ramp("#45424e", "#585562", "#64616e", "#6e6b79", "#797683", "#8a8794")
    ids, f1, edge = voronoi(A, A, 12 * K, seed)
    tone = np.random.default_rng(seed).integers(2, 4, ids.max() + 1)[ids]
    n = value_noise(A, A, 12, seed + 3, 2)
    base = tone + (n > 0.62).astype(int) - (n < 0.3).astype(int)
    base = np.clip(base, 1, 4)
    seam, lit, shade = bevel_cells(ids, edge, 1.1)
    base = np.where(lit, np.minimum(base + 1, 5), base)
    base = np.where(shade, np.maximum(base - 1, 1), base)
    base = np.where(seam, 0, base)
    img = paint(base, pal)
    g = np.random.default_rng(seed + 4).random((A, A))
    img[(g < 0.012) & ~seam] = pal[1]
    img[(g > 0.99) & ~seam] = pal[5]
    # Chisel marks: short diagonal ticks.
    for _ in range(30 * K):
        x, y = rng.i(0, A - 1), rng.i(0, A - 1)
        if seam[y, x]:
            continue
        for k in range(rng.i(2, 3)):
            img[(y + k) % A, (x + k) % A] = pal[1]
            img[(y + k) % A, (x + k + 1) % A] = pal[4]
    return img


def surface(seed=31):
    rng = Rng(seed)
    soil = ramp("#5a4630", "#6e563a", "#826846")
    grass = ramp("#334a24", "#405c2a", "#4b6a2f", "#567834", "#6f8f42")
    n = value_noise(A, A, 72, seed, 2) * 0.3 + value_noise(A, A, 12, seed + 5, 2) * 0.45 + value_noise(A, A, 6, seed + 1, 2) * 0.25
    m = value_noise(A, A, 12, seed + 2, 2)
    img = np.zeros((A, A, 4), np.uint8)
    is_grass = n > 0.3
    gb = np.clip(np.digitize(m, [0.35, 0.5, 0.65]) + 1, 1, 3)
    sb = np.clip(np.digitize(m, [0.4, 0.6]), 0, 2)
    img[:] = paint(np.where(is_grass, gb, 0), grass)
    soil_img = paint(sb, soil)
    img[~is_grass] = soil_img[~is_grass]
    # Grass edge: darker rim where grass meets soil, below the tuft.
    below_soil = np.roll(~is_grass, -1, 0) & is_grass
    img[below_soil] = grass[0]
    # Blades: little two-pixel tufts, tip lit.
    for _ in range(170 * K):
        x, y = rng.i(0, A - 1), rng.i(0, A - 1)
        if not is_grass[y, x]:
            continue
        img[y % A, x % A] = grass[4]
        img[(y + 1) % A, x % A] = grass[2]
        if rng.f() < 0.5:
            img[(y + 1) % A, (x + 1) % A] = grass[4]
            img[(y + 2) % A, (x + 1) % A] = grass[1]
    for _ in range(14 * K):
        x, y = rng.i(0, A - 1), rng.i(0, A - 1)
        if is_grass[y, x]:
            img[y, x] = rng.pick([hexc("#f0d860"), hexc("#f4f0e0"), hexc("#d87ab0")])
            img[(y + 1) % A, x] = grass[0]
    pebbles(img, rng, 12 * K, ramp("#b8b0a4", "#948c80", "#6c665c"), soil[0])
    return img


def dirt_wall(seed=41):
    rng = Rng(seed)
    pal = ramp("#170d08", "#24150d", "#331f13", "#432a1a", "#543522", "#66422b")
    tone, seam = domes(A, A, 45 * K, seed, 5)
    n = value_noise(A, A, 6, seed + 1, 2)
    tone = np.clip(tone + (n > 0.7).astype(int) - (n < 0.25).astype(int), 0, 4) + 1
    tone = np.where(seam, 0, tone)
    img = paint(tone, pal)
    root = ramp("#9a7450", "#6e5034")
    for _ in range(8 * K):
        x, y = rng.i(0, A - 1), rng.i(0, A - 1)
        dx = rng.pick([-1, 1])
        for k in range(rng.i(6, 14)):
            img[y % A, x % A] = root[0]
            img[(y + 1) % A, x % A] = pal[1]
            x += dx if rng.f() < 0.7 else 0
            y += 1 if rng.f() < 0.45 else 0
    pebbles(img, rng, 26 * K, ramp("#8a8590", "#6a6570", "#4c4852"), pal[0])
    return img


def stone_wall(seed=51):
    pal = ramp("#16141c", "#211f29", "#2c2a35", "#383543", "#464251", "#55515f", "#686474")
    tone, seam = domes(A, A, 22 * K, seed, 6)
    n = value_noise(A, A, 6, seed + 1, 2)
    tone = np.clip(tone + (n > 0.72).astype(int) - (n < 0.22).astype(int), 0, 5) + 1
    tone = np.where(seam, 0, tone)
    img = paint(tone, pal)
    rng = Rng(seed + 7)
    # Hairline cracks inside the boulders.
    for _ in range(16 * K):
        x, y = rng.i(0, A - 1), rng.i(0, A - 1)
        dx = rng.pick([-1, 1])
        for k in range(rng.i(3, 6)):
            img[y % A, x % A] = pal[1]
            x += dx if rng.f() < 0.6 else 0
            y += 1
    for _ in range(6 * K):
        x, y = rng.i(0, A - 2), rng.i(0, A - 2)
        if not seam[y, x]:
            img[y, x] = hexc("#a8dce4")
            img[y + 1, x] = hexc("#4a7a88")
    return img


ATLASES = {
    "surface": surface,
    "dirt-floor": dirt_floor,
    "stone-floor": stone_floor,
    "dirt-wall": dirt_wall,
    "stone-wall": stone_wall,
}

if __name__ == "__main__":
    for name, fn in ATLASES.items():
        to_img(fn()).save(os.path.join(OUT, name + ".png"))
    print("ok")
