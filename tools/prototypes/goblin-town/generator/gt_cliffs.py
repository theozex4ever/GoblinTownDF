"""Undug ground and its cliffs: the two Solid atlases, their edge sheets, the wall shadows and the stairs.

The edge sheet keeps the layout WarrenView expects: four 36 px pieces in a row (side lip, top lip and face, outer corner, inner corner),
each holding all four 18 px quarters, two variants stacked. Every rim and face is built from whole stones inside one quarter, each
closing its own trailing seam, so any quarter joins any other with one outline and no step. Lighting comes from position, never from
mirroring, so the light stays top left.
"""
import numpy as np
from gt_common import *
from gt_ground import cells, boundary

Q = 18       # a quarter, and so the whole height of a south face and its overhang

STYLES = {
    "dirt": dict(
        outline=hexc("#0b0807"),
        rim=ramp("#8d8a80", "#54473a", "#41352a", "#2c231b"),        # cold glint, then dull earth: lit, mid, shade
        rim_e=ramp("#64625c", "#473b30", "#372d24", "#261e17"),      # the east rim, turned from the light
        face=ramp("#46372a", "#35291f", "#261d16", "#0f0b08"),       # lit, mid, dark, crevice
        foot=ramp("#5c5043", "#40362c"),
    ),
    "stone": dict(
        outline=hexc("#09090b"),
        rim=ramp("#9ea6ac", "#56555c", "#45444b", "#302f35"),
        rim_e=ramp("#6f757b", "#47464d", "#38373e", "#28272d"),
        face=ramp("#4b4a52", "#393840", "#29282f", "#0e0d11"),
        foot=ramp("#5d5c61", "#434247"),
    ),
}
TIMBER = ramp("#8d795c", "#69573f", "#48392a", "#261e16")
CLEAR = (0, 0, 0, 0)
SHADE = (6, 5, 6, 130)


def blank():
    return np.zeros((Q, Q, 4), np.uint8)


def put(q, x, y, c):
    if 0 <= x < Q and 0 <= y < Q:
        q[y, x] = c


def under(q, x, y, c):
    """Paint only where nothing is yet."""
    if 0 <= x < Q and 0 <= y < Q and q[y, x, 3] == 0:
        q[y, x] = c


def rock(q, mask, tones, outline):
    """One lit stone: highlight on its top and left edges, shade on its bottom and right, two tones between."""
    ys, xs = np.nonzero(mask)
    if len(ys) == 0:
        return
    mid_y = (ys.min() + ys.max()) / 2
    mid_x = (xs.min() + xs.max()) / 2
    hl, lit, mid, shade = tones
    for y, x in zip(ys, xs):
        up = y == 0 or mask[y - 1, x]
        left = x == 0 or mask[y, x - 1]
        down = y + 1 >= Q or mask[y + 1, x]
        right = x + 1 >= Q or mask[y, x + 1]
        up = up if y > 0 else False
        left = left if x > 0 else False
        if not down or not right:
            c = shade
        elif not up or not left:
            c = hl
        else:
            c = lit if (y - mid_y) + (x - mid_x) < 2 else mid
        q[y, x] = c


def box(x0, y0, x1, y1, cut=()):
    """Mask of the inclusive rectangle, less the listed corner pixels ('tl', 'tr', 'bl', 'br') to the given radius."""
    m = np.zeros((Q, Q), bool)
    m[max(0, y0):min(Q, y1 + 1), max(0, x0):min(Q, x1 + 1)] = True
    for corner, r in cut:
        for j in range(r):
            for i in range(r - j):
                x = x0 + i if "l" in corner else x1 - i
                y = y0 + j if "t" in corner else y1 - j
                if 0 <= x < Q and 0 <= y < Q:
                    m[y, x] = False
    return m


# --- Rims ----------------------------------------------------------------------------------------------------------------------------
# Every run is 6 px deep where it enters and leaves a quarter, so neighbouring quarters meet without a step.


def rim_run(q, st, edge, profile, splits, start=0):
    """A ragged lip of rock along the north, west or east edge. `profile` is its depth at each step along the edge from `start`; `splits`
    are the steps where one stone ends and the next begins, cut as a short crevice rather than a full outline."""
    out = st["outline"]
    tones = st["rim_e"] if edge == "e" else st["rim"]
    hl, lit, mid, shade = tones

    def at(a, d):
        return {"n": (a, d), "w": (d, a), "e": (Q - 1 - d, a)}[edge]

    n = len(profile)
    for k, depth in enumerate(profile):
        a = start + k
        put(q, *at(a, 0), out)
        for d in range(1, depth):
            if edge == "e":
                c = shade if d == 1 else mid if d >= depth - 1 else lit if d < depth - 2 else mid
            else:
                c = (lit if (a * 7 + depth) % 13 < 3 else hl) if d == 1 else shade if d == depth - 1 else lit if d <= depth // 2 else mid
            put(q, *at(a, d), c)
        # The inner outline, closed across any jump in depth.
        before = profile[k - 1] if k > 0 else depth
        after = profile[k + 1] if k + 1 < n else depth
        for d in range(depth, max(depth, before - 1, after - 1) + 1):
            put(q, *at(a, d), out)
        deepest = max(depth, before - 1, after - 1)
        under(q, *at(a, deepest + 1), SHADE)
    for k, depth in splits:
        a = start + k
        for d in range(1, depth):
            put(q, *at(a, d), out if d == depth - 1 else shade)
            if d < depth - 2:
                put(q, *at(a + 1, d), lit)
        a += 1
        if a < start + n:
            put(q, *at(a, depth - 1), shade)
    # A chip or two in the surface.
    rng = Rng(sum(profile) * 31 + len(splits) * 7 + start)
    for _ in range(2):
        k = rng.i(2, max(3, n - 4))
        put(q, *at(start + k, 2), mid if edge != "e" else shade)
        put(q, *at(start + k + 1, 2), mid if edge != "e" else shade)
        put(q, *at(start + k + 1, 3), lit)


def corner_stone(q, st, west, x0, y0, x1, y1, cut):
    mask = box(x0, y0, x1, y1, cut=cut)
    rock(q, mask, st["rim"] if west else st["rim_e"], st["outline"])
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            if not mask[y, x]:
                put(q, x, y, st["outline"])


# --- The south face --------------------------------------------------------------------------------------------------------------------
def face(q, st, name, lip, splits, columns, detail="", west_end=False, east_end=False, prop=False):
    """The lower quarter of a tile whose south is open: a lit lip, a tall dark face of boulders, a grounded foot.

    `lip` is the lip's bottom row at each column. `columns` are (width, crevice wander, facet row at the left, facet row at the right, how
    far the foot stands short of the ground); a facet row of 0 leaves the boulder plain. `detail` sets a stone or a root into the face."""
    out = st["outline"]
    lit, mid, dark, crev = st["face"]
    soft = name == "dirt"

    a = 0
    lefts = [0] * Q
    for y in range(3, Q - 1):
        a, left = 0, 0
        for width, wander, facet_l, facet_r, short in columns:
            # A boulder's right-hand crevice wanders, but closes at the quarter's own edge.
            right = Q - 1 if a + width >= Q else a + width - 1 + (wander if y >= 12 else 0)
            span = max(1, right - left)
            for x in range(left, right + 1):
                k = x - left
                facet = facet_l + (facet_r - facet_l) * k // span if facet_l else 99
                if x == right:
                    c = dark if soft and y < (facet_r or 11 + width % 4) else crev
                elif y == facet and 0 < k < span - 1:
                    c = dark if soft else crev
                elif y == facet + 1 and 0 < k < span - 3:
                    c = lit
                elif k < (3 if span > 9 else 2):
                    c = lit
                elif k >= span - max(2, span // 3):
                    c = dark
                else:
                    c = mid
                if y <= lip[x] + 1 and c in (lit, mid):     # the lip's own shadow
                    c = mid if c == lit else dark
                if y >= Q - 3 and c != crev:                # the foot sinks into shade
                    c = mid if c == lit else dark
                foot = Q - 2 - short                        # rounded feet, some standing short of the ground
                if y > foot or (y == foot and (k == 0 or x == right - 1)) or (soft and y == foot - 1 and k == 0):
                    c = crev
                put(q, x, y, c)
            left = right + 1
            a += width

    rng = Rng(sum(lip) * 17 + columns[0][0])
    # Rough rock and clodded earth: pits with a lit lower edge, and short slanting breaks.
    for _ in range(5):
        x, y = rng.i(2, Q - 4), rng.i(8, Q - 5)
        put(q, x, y, crev)
        put(q, x, y + 1, lit)
    for _ in range(2):
        x, y, d = rng.i(3, Q - 7), rng.i(8, Q - 7), rng.pick([-1, 1])
        for k in range(rng.i(3, 5)):
            put(q, x + d * (k // 2), y + k, crev)
    if "stone" in detail or "rubble" in detail:
        x, y = rng.i(3, Q - 6), rng.i(8, 11) if "stone" in detail else Q - 3
        for dx, dy, c in ((0, 0, st["foot"][0]), (1, 0, st["foot"][0]), (0, 1, st["foot"][1]), (1, 1, st["foot"][1]),
                          (2, 1, crev), (1, 2, crev), (0, 2, crev)):
            if y + dy < Q - 1:
                put(q, x + dx, y + dy, c)
    if "root" in detail and soft:
        x = rng.i(3, Q - 5)
        for k in range(rng.i(6, 9)):
            put(q, x, lip[x] + 1 + k, TIMBER[0] if k < 2 else TIMBER[1])
            put(q, x + 1, lip[x] + 1 + k, crev)
            x = max(1, min(Q - 3, x + rng.pick([0, 0, 1, -1])))

    # The lip: the cliff's top surface turning over, ragged along its lower edge.
    hl, rlit, rmid, shade = st["rim"]
    for x in range(Q):
        bottom = lip[x]
        put(q, x, 0, CLEAR)
        put(q, x, 1, rlit if (x * 5 + lip[0]) % 13 < 3 else hl)          # the glint is broken, as on wet rock
        for y in range(2, bottom):
            put(q, x, y, rlit if y < bottom - 2 else rmid if y < bottom - 1 else shade)
        before, after = lip[max(0, x - 1)], lip[min(Q - 1, x + 1)]
        for y in range(bottom, max(bottom, before - 1, after - 1) + 1):
            put(q, x, y, out)
    for x in splits:
        for y in range(1, lip[x]):
            put(q, x, y, shade if y < lip[x] - 1 else out)
        put(q, x + 1, 2, rlit)
    if prop:
        post(q, st)
    # The grounded foot.
    for x in range(Q):
        put(q, x, Q - 1, out)
    if west_end:
        for y in range(1, Q):
            put(q, 0, y, out)
            if lip[1] < y < Q - 2:
                put(q, 1, y, lit)
        put(q, 1, Q - 2, out)
    if east_end:
        for y in range(1, Q):
            put(q, Q - 1, y, out)
            if lip[Q - 2] < y < Q - 2:
                put(q, Q - 2, y, crev)
        put(q, Q - 2, Q - 2, out)
    return q


def post(q, st):
    """A timber prop holding up the lip: a capped post."""
    out = st["outline"]
    for y in range(6, Q - 1):
        for x, c in zip(range(6, 13), (out, TIMBER[0], TIMBER[1], TIMBER[1], TIMBER[2], TIMBER[3], out)):
            put(q, x, y, c)
        put(q, 13, y, hexc("#120d09"))
    put(q, 8, 11, TIMBER[3])
    put(q, 8, 12, TIMBER[3])
    put(q, 9, 13, TIMBER[3])
    for x in range(3, 16):
        for y, c in zip(range(3, 9), (out, TIMBER[0], TIMBER[1], TIMBER[2], TIMBER[3], out)):
            put(q, x, y, out if x in (3, 15) else c)
    for x in (5, 13):
        put(q, x, 4, hexc("#7d4a30"))
        put(q, x, 5, out)
    for x in range(6, 13):
        put(q, x, Q - 2, out if x in (6, 12) else TIMBER[3])


# --- Assembly --------------------------------------------------------------------------------------------------------------------------
# Hand-set profiles, one digit of depth per pixel along the quarter. Each starts and ends 6 deep.
P = lambda text: [int(c) for c in text]
TOP = [
    {0: (P("667788877766555666"), [(11, 6)]), 1: (P("665555677888877666"), [])},
    {0: (P("666665556667888766"), [(6, 5)]), 1: (P("677777665566677766"), [(10, 6)])},
]
SIDE = [
    {(0, 0): (P("667777665556677766"), [(9, 5)]), (1, 0): (P("665556667777666666"), [(5, 5)]),
     (0, 1): (P("666555556778887766"), []), (1, 1): (P("677666555667777666"), [(11, 6)])},
    {(0, 0): (P("665566777777655566"), [(12, 6)]), (1, 0): (P("666777765556666666"), []),
     (0, 1): (P("677788765556665666"), [(7, 6)]), (1, 1): (P("665555667776666766"), [(8, 6)])},
]
# (lip bottom row per column, lip splits, face boulders, detail)
FACE = [
    {0: (P("444555544433334444"), [12], [(12, 1, 0, 0, 0), (6, 0, 12, 10, 1)], ""),
     1: (P("433333444555554444"), [6], [(7, -1, 0, 0, 1), (11, 0, 9, 11, 0)], "rubble")},
    {0: (P("444443333444555544"), [8], [(18, 0, 9, 13, 0)], "stone"),
     1: (P("455555444333344444"), [], [(5, 1, 0, 0, 2), (13, 0, 11, 9, 0)], "root")},
]


def quarter(st, name, v, piece, qx, qy):
    q = blank()
    west, upper = qx == 0, qy == 0
    side = "w" if west else "e"
    mx = (lambda x: x) if west else (lambda x: Q - 1 - x)
    if piece == 0:
        rim_run(q, st, side, *SIDE[v][(qx, qy)])
    elif piece in (1, 2) and not upper:
        lip, splits, columns, detail = FACE[v][qx]
        face(q, st, name, lip, splits, columns, detail, west_end=piece == 2 and west, east_end=piece == 2 and not west,
             prop=name == "dirt" and v == 1 and west and piece == 1)
    elif piece == 1:
        rim_run(q, st, "n", *TOP[v][qx])
    elif piece == 2:
        # Outer corner: one squared stone turns it and the runs carry on from there, JOIN deep at both their ends.
        x0, x1 = (1, 5) if west else (12, 16)
        corner_stone(q, st, west, x0, 1, x1, 5, cut=[("tl" if west else "tr", 2)])
        for k in range(7):
            put(q, mx(k), 0, st["outline"])
            put(q, mx(0), k, st["outline"])
        for y in range(1, 7):
            put(q, mx(6), y, st["rim"][3])
        for x in range(1, 7):
            put(q, mx(x), 6, st["rim"][3])
        profile = P("66777766656") if v == 0 else P("66555667766")
        if west:
            rim_run(q, st, "n", profile, [], start=7)
        else:
            rim_run(q, st, "n", profile[::-1], [], start=0)
        rim_run(q, st, side, profile, [], start=7)
    elif upper:
        # Inner corner above: a stone joining the lip coming down from the north with the one coming in from the side.
        x0, x1 = (0, 5) if west else (12, 17)
        corner_stone(q, st, west, x0, 0, x1 if west else 16, 5, cut=[("br" if west else "bl", 2)])
        for k in range(7):
            put(q, mx(k), 6, st["outline"])
            put(q, mx(6), k, st["outline"])
            under(q, mx(k), 7, SHADE)
            under(q, mx(7), k, SHADE)
        put(q, mx(0), 0, st["outline"])
    else:
        # Inner corner below: the neighbour's face ends here, its lip turning down into this tile's side lip.
        x0, x1 = (0, 5) if west else (12, 16)
        corner_stone(q, st, west, x0, 1, x1, 5, cut=[("tr" if west else "tl", 2)])
        for k in range(7):
            put(q, mx(k), 0, st["outline"])
            put(q, mx(6), k, st["outline"])
            under(q, mx(7), k, SHADE)
        for y in range(7):
            put(q, mx(0), y, st["outline"] if y in (0, 6) else q[y, mx(1)])
        for x in range(1, 7):
            put(q, mx(x), 6, st["rim"][3])
        rim_run(q, st, side, P("66777766666"), [], start=7)
    return q


def sheet(name):
    st = STYLES[name]
    out = np.zeros((2 * T, 4 * T, 4), np.uint8)
    for v in range(2):
        for piece in range(4):
            for qy in range(2):
                for qx in range(2):
                    x, y = piece * T + qx * Q, v * T + qy * Q
                    out[y:y + Q, x:x + Q] = quarter(st, name, v, piece, qx, qy)
    return out


# --- Wall shadows ------------------------------------------------------------------------------------------------------------------------
def shadow_sheet():
    """Soft cold shadow on the Floor: under a north wall, right of a west wall, and in the nook of a wall touching only diagonally."""
    cold = (8, 8, 11)
    out = np.zeros((T, 3 * T, 4), np.uint8)
    north = [165, 165, 130, 130, 92, 92, 54, 54, 24, 24]
    west = [130, 130, 95, 95, 60, 60, 28, 28]
    for y, a in enumerate(north):
        out[y, 0:T] = (*cold, a)
    for x, a in enumerate(west):
        out[:, T + x] = (*cold, a)
    for y in range(len(north)):
        for x in range(len(west)):
            d = np.hypot(x / len(west), y / len(north))
            if d < 0.95:
                a = 120 if d < 0.45 else 80 if d < 0.7 else 40
                out[y, 2 * T + x] = (*cold, a)
    return out


# --- Stairs ------------------------------------------------------------------------------------------------------------------------------
def stairs():
    """A timber-lined shaft with its mouth to the south, the treads narrowing and dimming as they go down into the dark."""
    a = np.zeros((T, T, 4), np.uint8)
    out = hexc("#0b0807")

    def rect(x0, y0, x1, y1, c):
        a[max(0, y0):min(T, y1 + 1), max(0, x0):min(T, x1 + 1)] = c

    rect(2, 3, 33, 35, out)
    # The shaft: black at the far end, its earth sides catching a little light (the east side more, the light coming from the west).
    rect(7, 8, 28, 35, hexc("#060505"))
    for y in range(8, 36):
        width = 1 + max(0, 29 - y) // 4
        rect(7, y, 6 + width, y, hexc("#120e0b" if y < 24 else "#1e1813"))
        rect(29 - width, y, 28, y, hexc("#1e1813" if y < 24 else "#332a20"))
    # Treads: (top row, depth, left, right, nosing, tread, riser), nearest first.
    for y, h, x0, x1, nose, tread, riser in (
        (29, 7, 8, 27, "#a09583", "#6e604d", "#352b20"),
        (23, 5, 10, 25, "#7e7364", "#534637", "#272018"),
        (18, 4, 12, 23, "#5c5349", "#3d3329", "#1c1611"),
        (14, 3, 13, 22, "#40392f", "#2b241d", "#14100d"),
        (11, 2, 15, 20, "#2a251f", "#1d1814", "#0f0c0a"),
    ):
        rect(x0 - 1, y - 1, x1 + 1, y + h - 1, out)
        rect(x0, y, x1, y + h - 1, hexc(tread))
        rect(x0, y, x1, y, hexc(nose))
        if h > 3:
            rect(x0, y + h - 2, x1, y + h - 1, hexc(riser))
            rect(x0 + 7, y + 1, x0 + 7, y + h - 3, hexc(riser))     # a plank joint
        else:
            rect(x0, y + h - 1, x1, y + h - 1, hexc(riser))
    # The timber lining: a beam across the far end and down both sides.
    def beam(x0, x1, y0, y1, along_x):
        rect(x0, y0, x1, y1, TIMBER[1])
        if along_x:
            rect(x0, y0, x1, y0, TIMBER[0])
            rect(x0, y1, x1, y1, TIMBER[2])
            for x in (x0 + 9, x0 + 18):
                rect(x, y0, x, y1, TIMBER[3])
        else:
            rect(x0, y0, x0, y1, TIMBER[0])
            rect(x1, y0, x1, y1, TIMBER[2])
            for y in range(y0 + 8, y1 - 2, 9):
                rect(x0, y, x1, y, TIMBER[3])

    beam(3, 32, 4, 7, True)
    beam(3, 6, 8, 34, False)
    beam(29, 32, 8, 34, False)
    rect(7, 8, 28, 8, out)
    # Two posts stand at the far corners and two stubs mark the mouth.
    for x in (1, 28):
        rect(x, 0, x + 6, 10, out)
        rect(x + 1, 1, x + 5, 3, TIMBER[0])
        rect(x + 1, 4, x + 5, 9, TIMBER[1])
        rect(x + 1, 4, x + 1, 9, TIMBER[0])
        rect(x + 4, 4, x + 5, 9, TIMBER[2])
        rect(x + 3, 2, x + 3, 2, TIMBER[2])
        rect(x + 1, 6, x + 5, 6, TIMBER[3])
        rect(x + 1, 30, x + 5, 35, out)
        rect(x + 2, 31, x + 4, 32, TIMBER[0])
        rect(x + 2, 33, x + 4, 34, TIMBER[2])
    # A shadow grounds the lining, down and to the right.
    solid = a[:, :, 3] == 255
    near = np.zeros_like(solid)
    near[1:, :] |= solid[:-1, :]
    near[:, 1:] |= solid[:, :-1]
    a[near & ~solid] = (6, 5, 6, 140)
    return a


# --- Undug ground seen from above ----------------------------------------------------------------------------------------------------------
def clods(seed, spacing, gap, base, lit, shade, part):
    """Soft lumps: a gap where neighbouring lumps part, a lighter top-left edge and a darker bottom-right one."""
    ids = cells(seed, spacing, jitter=1.0)
    seam = boundary(ids)
    n = field(seed + 3, broad=72, fine=12, ragged=0.15)
    img = np.zeros((A, A, 4), np.uint8)
    img[:] = hexc(base[1])
    pick = np.random.default_rng(seed + 4).choice(3, ids.max() + 1, p=[0.2, 0.6, 0.2])
    tone = pick[ids]
    for k, c in enumerate(base):
        img[tone == k] = hexc(c)
    # Wide lit and shaded edges, two and three pixels in from the seam.
    def near(dy, dx):
        return np.roll(np.roll(seam, dy, 0), dx, 1)
    lit_edge = near(1, 0) | near(2, 0) | near(0, 1) | near(1, 1)
    shade_edge = near(-1, 0) | near(-2, 0) | near(0, -1) | near(-1, -1) | near(0, -2)
    img[lit_edge] = hexc(lit)
    img[shade_edge] = hexc(shade)
    keep = field(seed + 8, broad=36, fine=9, ragged=0.2)
    closed = keep > np.quantile(keep, part)
    img[seam & closed] = hexc(gap)
    img[seam & ~closed] = hexc(shade)
    return img, seam


ROOT_ART = [
    ["r.......", ".rr....r", "..srr.rs", "...ssrs.", "....rs..", "...rs...", "...s...."],
    ["....r", "...rs", "rrrs.", "sssr.", "...sr", "....s"],
    ["r..r...", ".rrs...", "..ss.r.", "...rrs.", "....ss."],
]
BURIED = [[".aab.", "abbbc", ".bcc.", "..s.."], [".ab.", "abbc", ".cc."], [".aa..", "abbb.", "abbcc", ".ccc."]]


def blob(img, cx, cy, rx, ry, wobble, base, lit, shade, under_):
    """One soft clod: an irregular lump with a thin lit crescent on its upper left and a shadow tucked under its lower right."""
    a = np.random.default_rng(wobble).uniform(0, 6.28, 2)
    ys, xs = np.mgrid[-ry - 4:ry + 5, -rx - 4:rx + 5]

    def inside(dx, dy):
        u, v = (xs - dx) / rx, (ys - dy) / ry
        ang = np.arctan2(v, u)
        edge = 1 + 0.13 * np.sin(3 * ang + a[0]) + 0.08 * np.sin(5 * ang + a[1])
        return np.hypot(u, v) < edge

    body = inside(0, 0)
    fall = inside(2, 2) & ~body
    top = body & ~inside(2, 2)
    bottom = body & ~inside(-2, -3)
    for mask, c in ((fall, under_), (body, base), (bottom, shade), (top, lit)):
        img[(cy + ys[mask]) % A, (cx + xs[mask]) % A] = hexc(c)


def dirt_solid(seed=41):
    rng = Rng(seed)
    n = field(seed, broad=96, fine=12, ragged=0.2)
    index = despeckle(np.digitize(n, np.quantile(n, [0.35, 0.8])), 2)
    img = np.array(ramp("#19130f", "#1b1511", "#1e1713"), np.uint8)[index]
    for k, (x, y) in enumerate(scatter(rng, A, 29, skip=0.22)):
        tone = rng.pick([("#1d1612", "#261d17", "#171210"), ("#1f1813", "#292019", "#19130f"), ("#1c1511", "#241b15", "#16110e")])
        blob(img, x, y, rng.i(7, 13), rng.i(5, 9), k + 5, tone[0], tone[1], tone[2], "#110d0b")
    crumbs = {"a": hexc("#2a211a"), "s": hexc("#110d0b")}
    for x, y in scatter(rng, A, 18, skip=0.55):
        stamp(img, x, y, rng.pick([["a.", ".s"], ["aa", ".s"], ["a"], ["s"]]), crumbs)
    for x, y in scatter(rng, A, 104, skip=0.35):
        stamp(img, x, y, rng.pick(ROOT_ART), {"r": hexc("#302418"), "s": hexc("#100c0a")})
    for x, y in scatter(rng, A, 80, skip=0.35):
        stamp(img, x, y, rng.pick(BURIED), {"a": hexc("#37312b"), "b": hexc("#2c2723"), "c": hexc("#231f1c"), "s": hexc("#100c0a")})
    return img


def stone_solid(seed=51):
    rng = Rng(seed)
    img, seam = clods(seed, 36, "#131215", ["#19181c", "#1b1a1f", "#1e1d22"], "#27262c", "#161519", part=0.45)
    # Facet breaks across some slabs, a dark line with a lit one under it.
    for x, y in scatter(rng, A, 40, skip=0.45):
        dx, dy = rng.pick([1, 1, -1]), rng.pick([0.4, 0.7, 1.0])
        fx, fy = float(x), float(y)
        for _ in range(rng.i(5, 11)):
            px, py = int(fx) % A, int(fy) % A
            if seam[py, px]:
                break
            img[py, px] = hexc("#111013")
            img[(py + 1) % A, px] = hexc("#27262c")
            fx += dx
            fy += dy
    for x, y in scatter(rng, A, 130, skip=0.5):
        stamp(img, x, y, rng.pick([["a.", "ab"], ["aa", ".b"], ["b"]]), {"a": hexc("#2e2d34"), "b": hexc("#111013")})
    return img


if __name__ == "__main__":
    save("dirt-solid", dirt_solid())
    save("stone-solid", stone_solid())
    for name in STYLES:
        save(f"{name}-solid-edges", sheet(name))
    save("solid-shadows", shadow_sheet())
    save("stairs", stairs())
