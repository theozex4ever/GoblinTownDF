"""The three Floor atlases: trampled surface, packed mud and grimy paving. Damp, overcast and worn; detail in small hand-drawn clusters."""
import numpy as np
from gt_common import *

# --- Trampled surface ---------------------------------------------------------------------------------------------------------------
MUD = ramp("#383226", "#3d372a", "#423b2d")
TURF = ramp("#40402c", "#44442e", "#484931")
STRAW = ramp("#4a432e", "#504832", "#554d35")
BLADE = {"l": hexc("#63643f"), "h": hexc("#6f6e48"), "m": hexc("#565834"), "d": hexc("#2b2f20"), "k": hexc("#373824")}
DEAD = {"l": hexc("#756b4c"), "h": hexc("#877b57"), "m": hexc("#5e553b"), "d": hexc("#2a251a"), "k": hexc("#332d20")}

TUFTS = [
    ["h.....h",
     "lm.h..l",
     ".mlml.m",
     ".dmmmm.",
     "..dddd."],
    ["..h....",
     "..ml..h",
     "l.mm.lm",
     "mlmmlm.",
     ".mdmmd.",
     "..ddd.."],
    ["h...h",
     "l..lm",
     "mmlm.",
     ".dmd.",
     "..d.."],
    [".h..",
     ".l.h",
     "lmlm",
     ".dd."],
    ["h.l",
     "mlm",
     ".d."],
]
# Trodden flat and gone to straw.
SPENT = [
    ["h......h",
     ".ll...l.",
     "h.mmlm..",
     ".dddmmlh",
     "....dd.."],
    ["...h.h",
     "h..ll.",
     ".lmm.h",
     "kkddl.",
     "..k..."],
    [".hh...",
     "...lmh",
     ".kmm..",
     "h.dk.."],
    ["h.h",
     ".lk",
     ".k."],
]
STROKES = [["l", "m"], ["l.", ".m"], [".l", "m."], ["m", "k"], ["k.", ".k"], ["ll"], ["kk"]]
CRUMBS = [["a", "s"], ["aa", ".s"], ["a.", ".s"], ["s"], ["ss", ".a"]]
PEBBLE = {"o": hexc("#211e18"), "a": hexc("#706b60"), "b": hexc("#5a564e"), "c": hexc("#444139"), "s": hexc("#282519")}
PEBBLES = [
    [".oo..", "oaabo", "obbco", ".sss."],
    [".oo.", "oabo", ".ocs", "..s."],
    ["oo..", "abo.", "scoo", "..as", "..s."],
    [".o.", "oao", "sbs"],
]
TWIGS = [["t.....", ".tt...", "..stt.", "...s.t", "......"], ["...t", "tt.t", "sstt", "..s."], [".t....", "t.ttt.", "s..s.t"]]
TWIG = {"t": hexc("#695a41"), "s": hexc("#262017")}


def puddle(img, rng, x, y, dark, deeper, glint, dim):
    """A shallow wet hollow: ragged, darker than the ground round it, with a thin cold glint along its near side."""
    rx, ry = rng.i(7, 14), rng.i(3, 6)
    wob = rng.f(0, 6.28)
    for yy in range(-ry - 1, ry + 2):
        for xx in range(-rx - 2, rx + 3):
            u, v = xx / rx, yy / ry
            r = np.hypot(u, v) * (1 + 0.18 * np.sin(3 * np.arctan2(v, u) + wob) + 0.1 * np.sin(5 * np.arctan2(v, u)))
            if r < 1:
                img[(y + yy) % A, (x + xx) % A] = dark if r > 0.62 else deeper
    for k in range(-rx // 2, rx // 2):
        if k % 7 != 4:
            img[(y + ry // 2) % A, (x + k) % A] = glint if -rx // 3 < k < 1 else dim
    for k in range(rx // 5, rx // 2):
        img[(y - ry // 3) % A, (x + k) % A] = dim


def surface(seed=31):
    rng = Rng(seed)
    # Thin turf over mud. No broad feature big enough to remember: the atlas meets itself twice across the map.
    broad = field(seed, broad=72, fine=12, ragged=0.24)
    small = field(seed + 7, broad=24, fine=6, ragged=0.30)
    cover = broad * 0.55 + small * 0.45
    turf = cover > np.quantile(cover, 0.56)
    thin = (cover > np.quantile(cover, 0.26)) & ~turf
    mud_n = field(seed + 11, broad=48, fine=9, ragged=0.2)
    mud = despeckle(np.digitize(mud_n, np.quantile(mud_n, [0.3, 0.8])), 2)
    grass_n = field(seed + 13, broad=36, fine=6, ragged=0.25)
    grass = despeckle(np.digitize(grass_n, np.quantile(grass_n, [0.3, 0.82])), 2)
    dry = field(seed + 17, broad=72, fine=9, ragged=0.3)
    dry = dry > np.quantile(dry, 0.76)
    img = np.where(turf[..., None], np.where(dry[..., None], np.array(STRAW, np.uint8)[grass], np.array(TURF, np.uint8)[grass]),
                   np.array(MUD, np.uint8)[mud])
    # Thin ground is mud showing through single blades and small mats of them.
    mats = [["gg.g", ".ggg", "g.g."], [".g.g", "ggg.", ".g.."], ["g..", "gg.", ".gg"], ["g.g", ".g."], ["gg"], ["g", "g"]]
    for x, y in scatter(rng, A, 4, skip=0.3):
        if thin[y, x]:
            tone = tuple(STRAW[0] if dry[y, x] else TURF[rng.pick([0, 1, 1, 2])])
            stamp(img, x, y, rng.pick(mats), {"g": tone})
    crumbs = {"a": hexc("#4d4536"), "s": hexc("#2c271d")}
    for x, y in scatter(rng, A, 9, skip=0.45):
        if not turf[y, x]:
            stamp(img, x, y, rng.pick(CRUMBS), crumbs)
    for x, y in scatter(rng, A, 8, skip=0.45):      # short blades, thick on the turf and straggling into the mud
        if turf[y, x] or (thin[y, x] and rng.f() < 0.4):
            stamp(img, x, y, rng.pick(STROKES), DEAD if dry[y, x] else BLADE)
    for x, y in scatter(rng, A, 72, skip=0.3):
        if not turf[y, x] and not thin[y, x]:
            stamp(img, x, y, rng.pick(SCUFFS), {"d": hexc("#2d281f"), "c": hexc("#332e23"), "l": hexc("#484131")})
    for x, y in scatter(rng, A, 130, skip=0.35):
        if not turf[y, x] and not thin[y, x]:
            puddle(img, rng, x, y, hexc("#312d24"), hexc("#2a2a26"), hexc("#6d726f"), hexc("#474a44"))
    for x, y in scatter(rng, A, 46, skip=0.2):
        for _ in range(rng.pick([1, 1, 2, 2, 3])):
            px, py = x + rng.i(-10, 10), y + rng.i(-8, 8)
            if turf[py % A, px % A]:
                stamp(img, px, py, rng.pick(TUFTS), BLADE)
    for x, y in scatter(rng, A, 52, skip=0.25):    # dead tufts, mostly out on the bare ground
        if not turf[y, x] or rng.f() < 0.25:
            stamp(img, x, y, rng.pick(SPENT), DEAD)
    for x, y in scatter(rng, A, 120, skip=0.45):
        stamp(img, x, y, rng.pick(TWIGS), TWIG)
    for x, y in scatter(rng, A, 72, skip=0.35):
        stamp(img, x, y, rng.pick(PEBBLES), PEBBLE)
        if rng.f() < 0.35:
            stamp(img, x + rng.pick([-7, 7]), y + rng.i(-2, 5), PEBBLES[3], PEBBLE)
    return img


# --- Flagged ground: shared by the earth and stone floors -----------------------------------------------------------------------------
def cells(seed, spacing, size=A, squash=1.0, jitter=0.85):
    """Wrapping Voronoi on a jittered grid: cell id per pixel. Fast: each pixel only looks at nearby seeds."""
    rng = np.random.default_rng(seed)
    n = int(round(size / spacing))
    m = int(round(size / (spacing * squash)))
    cw, ch = size / n, size / m
    jx = rng.uniform(-jitter / 2, jitter / 2, (m, n))
    jy = rng.uniform(-jitter / 2, jitter / 2, (m, n))
    yy, xx = np.mgrid[0:size, 0:size]
    gx = (xx // cw).astype(int)
    gy = (yy // ch).astype(int)
    best = np.full((size, size), 1e9)
    ids = np.zeros((size, size), int)
    for dj in (-2, -1, 0, 1, 2):
        for di in (-2, -1, 0, 1, 2):
            i, j = gx + di, gy + dj
            px = (i + 0.5 + jx[j % m, i % n]) * cw
            py = (j + 0.5 + jy[j % m, i % n]) * ch
            d = np.hypot(xx - px, (yy - py) / squash)
            closer = d < best
            best = np.where(closer, d, best)
            ids = np.where(closer, (j % m) * n + i % n, ids)
    return ids


def boundary(ids):
    """One-pixel seams: a pixel is a seam if its right or lower neighbour is another cell."""
    return (ids != np.roll(ids, -1, 1)) | (ids != np.roll(ids, -1, 0))


# --- Packed mud -------------------------------------------------------------------------------------------------------------------------
EARTH = ramp("#4c443c", "#524a41", "#585046", "#5e554a")
EARTH_CRACK = hexc("#3a332c")
EARTH_CRACK_SOFT = hexc("#443d35")
EARTH_LIT = hexc("#655c51")
STONE = {"o": hexc("#2d2924"), "a": hexc("#827d73"), "b": hexc("#6b665e"), "c": hexc("#534e47"), "s": hexc("#3a342d")}
EARTH_STONES = [
    [".oooo..", "oaaabo.", "oabbbco", ".occcs.", "..sss.."],
    [".ooo.", "oaabo", "obbco", ".sss."],
    [".oo.", "oabs", ".ss."],
    [".o.", "obs", ".s."],
]
GRIT = [["ll", ".d"], ["d"], ["dd"], ["l.", ".d"], ["ld"], ["d.", ".d"]]
# Heel dents and dragged scrapes.
SCUFFS = [
    [".ddd.", "dcccd", "dccc.", ".lll."],
    ["dd..", "ccd.", ".ll."],
    ["dd......", "..ddd...", ".ll..dd.", "...lll.."],
    ["ddddd...", ".lllll..", "...ddddd", "....llll"],
    ["d...", ".dd.", "l..d", ".ll."],
]
SCUFF = {"d": hexc("#3d362f"), "c": hexc("#463f37"), "l": hexc("#675e52")}


def dirt_floor(seed=11):
    rng = Rng(seed)
    n = field(seed, broad=72, fine=9, ragged=0.22) * 0.6 + field(seed + 3, broad=24, fine=6, ragged=0.26) * 0.4
    q = np.quantile(n, [0.16, 0.55, 0.87])
    index = despeckle(np.digitize(n, q), 2)
    img = np.array(EARTH, np.uint8)[index]

    # A few drying cracks, in broken stretches.
    ids = cells(seed + 5, 23, squash=0.8, jitter=1.0)
    seam = boundary(ids)
    keep = field(seed + 9, broad=36, fine=9, ragged=0.25)
    hard = seam & (keep > np.quantile(keep, 0.90))
    soft = seam & (keep > np.quantile(keep, 0.80)) & ~hard
    img[np.roll(hard, 1, 0) & ~seam] = EARTH_LIT
    img[hard] = EARTH_CRACK
    img[soft] = EARTH_CRACK_SOFT

    for x, y in scatter(rng, A, 115, skip=0.35):
        puddle(img, rng, x, y, hexc("#453f39"), hexc("#3e3b39"), hexc("#868d91"), hexc("#585d5e"))
    for x, y in scatter(rng, A, 40, skip=0.3):
        stamp(img, x, y, rng.pick(SCUFFS), SCUFF)
    for x, y in scatter(rng, A, 13, skip=0.5):
        stamp(img, x, y, rng.pick(GRIT), {"l": hexc("#6e665a"), "d": hexc("#37312a")})
    for x, y in scatter(rng, A, 52, skip=0.3):
        stamp(img, x, y, rng.pick(EARTH_STONES), STONE)
        if rng.f() < 0.45:
            stamp(img, x + rng.pick([-6, 7]), y + rng.i(1, 5), EARTH_STONES[3], STONE)
    for x, y in scatter(rng, A, 150, skip=0.55):
        stamp(img, x, y, rng.pick(TWIGS), {"t": hexc("#7a6c55"), "s": hexc("#3a332b")})
    return img


# --- Cut-stone paving -------------------------------------------------------------------------------------------------------------------
PAVE = ramp("#454449", "#4b4a4e", "#515054")
GRIME = ramp("#3d3d3b", "#424240", "#474743")
GROUT = hexc("#302e30")
PAVE_LIT = hexc("#5c5b60")
PAVE_SHADE = hexc("#3c3b40")
PAVE_CHIP = hexc("#313034")


def slabs(seed, spacing_x, spacing_y, size=A, jitter=0.7):
    """Wrapping cells under a squared-off distance, in staggered courses: irregular cut slabs rather than bricks or cobbles."""
    rng = np.random.default_rng(seed)
    n, m = int(round(size / spacing_x)), int(round(size / spacing_y))
    m -= m % 2
    cw, ch = size / n, size / m
    jx = rng.uniform(-jitter / 2, jitter / 2, (m, n))
    jy = rng.uniform(-jitter / 4, jitter / 4, (m, n))
    yy, xx = np.mgrid[0:size, 0:size]
    gy = (yy // ch).astype(int)
    best = np.full((size, size), 1e9)
    ids = np.zeros((size, size), int)
    for dj in (-2, -1, 0, 1, 2):
        j = gy + dj
        stagger = (j % 2) * 0.5
        gx = np.floor(xx / cw - stagger).astype(int)
        for di in (-2, -1, 0, 1, 2):
            i = gx + di
            px = (i + 0.5 + stagger + jx[j % m, i % n]) * cw
            py = (j + 0.5 + jy[j % m, i % n]) * ch
            dx, dy = np.abs(xx - px) / cw, np.abs(yy - py) / ch
            d = np.maximum(dx, dy) * 0.85 + np.hypot(dx, dy) * 0.15
            closer = d < best
            best = np.where(closer, d, best)
            ids = np.where(closer, (j % m) * n + i % n, ids)
    return ids


def stone_floor(seed=21):
    rng = Rng(seed)
    ids = slabs(seed, 21, 16)
    seam = boundary(ids)
    pick = np.random.default_rng(seed + 1).choice(3, ids.max() + 1, p=[0.2, 0.62, 0.18])
    tone = pick[ids]
    wear = field(seed + 2, broad=72, fine=9, ragged=0.18)
    tone = np.clip(tone + (wear > np.quantile(wear, 0.86)) - (wear < np.quantile(wear, 0.12)), 0, 2)
    img = np.array(PAVE, np.uint8)[tone]
    lit = np.roll(seam, 1, 0) | np.roll(seam, 1, 1)
    shade = np.roll(seam, -1, 0) | np.roll(seam, -1, 1)
    img[shade & ~seam] = PAVE_SHADE
    img[lit & ~seam] = PAVE_LIT
    img[seam] = GROUT
    # Worn joints: here and there the grout has filled level with the stone.
    gone = field(seed + 4, broad=48, fine=9, ragged=0.2)
    faded = seam & (gone > np.quantile(gone, 0.82))
    img[faded] = PAVE_SHADE
    # Grime settles in patches over slab and joint alike, and mud packs some of the joints.
    dirt = field(seed + 6, broad=48, fine=6, ragged=0.3)
    grimy = dirt > np.quantile(dirt, 0.68)
    for k, c in enumerate(PAVE):
        img[grimy & np.all(img == c, axis=2)] = GRIME[k]
    img[seam & (dirt > np.quantile(dirt, 0.80))] = hexc("#342f29")
    # Corners rub round: a seam pixel's diagonal neighbours take the grout where two seams meet.
    nb = sum(np.roll(seam, s_, a).astype(int) for s_, a in ((1, 0), (-1, 0), (1, 1), (-1, 1)))
    img[(~seam) & (nb >= 2)] = GROUT
    for x, y in scatter(rng, A, 26, skip=0.35):
        kind = rng.f()
        if kind < 0.3:      # cracks, some running right across a slab
            d = rng.pick([-1, 1])
            for k in range(rng.i(4, 13)):
                if not seam[(y + k) % A, x % A]:
                    img[(y + k) % A, x % A] = PAVE_CHIP
                    img[(y + k) % A, (x + 1) % A] = PAVE_LIT if k % 3 else img[(y + k) % A, (x + 1) % A]
                x += d if rng.f() < 0.55 else 0
        elif kind < 0.6:    # broken-off chips
            stamp(img, x, y, rng.pick([["cc.", "ccc", ".ll"], ["cc", "cl"], [".c", "cc", "ll"]]), {"c": PAVE_CHIP, "l": PAVE_LIT})
        elif kind < 0.85:   # pits
            stamp(img, x, y, ["c", "l"], {"c": PAVE_CHIP, "l": PAVE_LIT})
        else:
            stamp(img, x, y, rng.pick([["cc", ".l"], ["c..", ".cc"]]), {"c": GROUT, "l": PAVE_LIT})
    for x, y in scatter(rng, A, 150, skip=0.45):
        puddle(img, rng, x, y, hexc("#3c3c41"), hexc("#37383e"), hexc("#7d868e"), hexc("#565c63"))
    return img


if __name__ == "__main__":
    save("surface", surface())
    save("dirt-floor", dirt_floor())
    save("stone-floor", stone_floor())
