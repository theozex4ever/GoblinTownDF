"""Scenery for the Goblin Town look: trees, bushes, boulders, deadwood and ground plants.

Objects are built from hand-placed leaf clumps and facets, not noise: every clump, facet and plant below is a character map or a polygon
somebody chose. Light comes from the top left. Run from anywhere: `python3 scenery.py` writes into game/art/scenery/.
"""
import os
import sys

import numpy as np
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", "..", "..", ".."))
OUT = os.path.join(ROOT, "game", "art", "scenery")


def rgb(c, a=255):
    c = c.lstrip("#")
    return (int(c[0:2], 16), int(c[2:4], 16), int(c[4:6], 16), a)


OUTLINE = rgb("#17100f")
SHADOW = (10, 13, 8)

# Dark to light. Shadows run cooler, lights warmer and yellower.
CONIFER = [rgb(c) for c in ("#0b1810", "#103320", "#1a4d35", "#256546", "#3f794e", "#6a9a5a")]
CONIFER_B = [rgb(c) for c in ("#0d1a12", "#143a22", "#1f5231", "#2e6a3c", "#4a8246", "#789c4e")]
LEAFY = [rgb(c) for c in ("#19221d", "#1d3e1d", "#2c4f21", "#376127", "#4d7228", "#7d9a35")]
LEAFY_B = [rgb(c) for c in ("#18241c", "#1f3819", "#31441f", "#47622a", "#5f7f2c", "#9db04a")]
AUTUMN = [rgb(c) for c in ("#2f292e", "#553320", "#874d24", "#ab682e", "#c67f39", "#e2a24e")]
ROCK = [rgb(c) for c in ("#141318", "#26242a", "#37343a", "#4e474b", "#6a656e", "#897f7d", "#aea59d")]
TIMBER = [rgb(c) for c in ("#231b19", "#4c2b1c", "#673b24", "#814c2d", "#975e33", "#ae6f3b", "#cd8d51", "#dea367")]
MOSS = [rgb(c) for c in ("#1f3819", "#31441f", "#3f5a23", "#4d7228", "#5f7f2c", "#7c9638", "#9db04a")]


# ---------------------------------------------------------------- canvas helpers

def canvas(w, h):
    return np.zeros((h, w, 4), np.uint8)


def put(img, x, y, c):
    if 0 <= x < img.shape[1] and 0 <= y < img.shape[0]:
        img[y, x] = c


def stamp(img, x, y, rows, legend):
    for j, row in enumerate(rows):
        for i, ch in enumerate(row):
            if ch in legend:
                put(img, x + i, y + j, legend[ch])


def poly_mask(w, h, pts):
    m = Image.new("1", (w, h), 0)
    ImageDraw.Draw(m).polygon([(float(x), float(y)) for x, y in pts], fill=1, outline=1)
    return np.array(m, dtype=bool)


def shift(mask, dx, dy):
    out = np.zeros_like(mask)
    h, w = mask.shape
    out[max(0, dy):min(h, h + dy), max(0, dx):min(w, w + dx)] = mask[max(0, -dy):min(h, h - dy), max(0, -dx):min(w, w - dx)]
    return out


def outline(img, colour=OUTLINE):
    """One art pixel of warm near-black round everything opaque."""
    solid = img[..., 3] == 255
    ring = (shift(solid, 1, 0) | shift(solid, -1, 0) | shift(solid, 0, 1) | shift(solid, 0, -1)) & ~solid
    img[ring] = colour
    return img


def shadow(w, h, cx, cy, rx, ry, alpha=(62, 112)):
    """A soft ground shadow: two flat rings, no gradient."""
    img = canvas(w, h)
    yy, xx = np.mgrid[0:h, 0:w]
    for scale, a in ((1.0, alpha[0]), (0.7, alpha[1])):
        inside = ((xx + 0.5 - cx) / (rx * scale)) ** 2 + ((yy + 0.5 - cy) / (ry * scale)) ** 2 <= 1
        img[inside] = (*SHADOW, a)
    return img


def over(under, top):
    out = under.copy()
    solid = top[..., 3] == 255
    out[solid] = top[solid]
    partial = (top[..., 3] > 0) & ~solid
    for y, x in zip(*np.nonzero(partial)):
        a = top[y, x, 3] / 255
        d = out[y, x].astype(float)
        da = d[3] / 255
        oa = a + da * (1 - a)
        c = (top[y, x, :3] * a + d[:3] * da * (1 - a)) / oa
        out[y, x] = (*c.round().astype(np.uint8), int(round(oa * 255)))
    return out


def save(name, img):
    os.makedirs(OUT, exist_ok=True)
    Image.fromarray(img, "RGBA").save(os.path.join(OUT, f"{name}.png"))


# ---------------------------------------------------------------- conifers

def tier_points(cx, top, bottom, hw, teeth, lean=0):
    """One skirt: a pointed top, sagging flanks and a row of drooping points along the bottom."""
    pts = [(cx + lean, top)]
    height = bottom - top
    left = [(cx - hw * 0.34, top + height * 0.36), (cx - hw * 0.52, top + height * 0.42), (cx - hw * 0.62, top + height * 0.62),
            (cx - hw * 0.82, top + height * 0.66), (cx - hw, bottom - 2)]
    pts += left
    n = len(teeth)
    span = 2 * hw
    for k, drop in enumerate(teeth):
        x0 = cx - hw + span * k / n
        x1 = cx - hw + span * (k + 1) / n
        mid = (x0 + x1) / 2
        lift = 5 if 0 < k < n - 1 else 4
        pts += [(x0 + 1.5, bottom - 2 + drop), (mid, bottom + drop), (x1 - 1, bottom - lift + drop * 0.3)]
    right = [(cx + hw, bottom - 2), (cx + hw * 0.84, top + height * 0.66), (cx + hw * 0.62, top + height * 0.62),
             (cx + hw * 0.54, top + height * 0.43), (cx + hw * 0.34, top + height * 0.36)]
    return pts + right


# A drooping bunch of needles. The digits are tones above the bunch's base tone; '-' is the dark under it.
BUNCH_LEFT = [
    "....221.",
    "..22211.",
    ".2211110",
    "221110..",
    "21.10-..",
    "1..-....",
]
BUNCH_MID = [
    "...22...",
    "..2211..",
    ".221110.",
    "22111100",
    "1.11.10.",
    "..1..-..",
    "..-.....",
]
BUNCH_RIGHT = [
    ".11.....",
    ".1110...",
    "011100..",
    "..01100.",
    "..0-.00.",
    "......-.",
]
TUFT = ["221", "11.", "1.."]


def bunch(img, mask, x, y, rows, ramp, base):
    for j, row in enumerate(rows):
        for i, ch in enumerate(row):
            px, py = x + i, y + j
            if ch == "." or not (0 <= px < img.shape[1] and 0 <= py < img.shape[0]) or not mask[py, px]:
                continue
            tone = base - 1 if ch == "-" else base + int(ch)
            img[py, px] = ramp[max(0, min(len(ramp) - 1, tone))]


def conifer(w, h, ramp, tiers, trunk, bunches, shade):
    body = canvas(w, h)
    cx = w // 2
    # Trunk first: the lowest skirt hides its top.
    tx, ty0, ty1, tw = trunk
    for y in range(ty0, ty1):
        flare = 1 if y >= ty1 - 3 else 0
        flare += 1 if y >= ty1 - 1 else 0
        for x in range(tx - tw // 2 - flare, tx + tw // 2 + flare):
            t = (x - (tx - tw // 2)) / max(1, tw - 1)
            body[y, x] = TIMBER[4] if t < 0.22 else TIMBER[3] if t < 0.45 else TIMBER[2] if t < 0.75 else TIMBER[1]
    for y in range(ty0, ty1 - 4, 1):
        put(body, tx - 1, y, TIMBER[1] if (y // 3) % 2 else TIMBER[2])

    # Skirts from the bottom up, each throwing a shadow on the one below.
    for index in range(len(tiers) - 1, -1, -1):
        top, bottom, hw, teeth, lean = tiers[index]
        mask = poly_mask(w, h, tier_points(cx, top, bottom, hw, teeth, lean))
        solid = body[..., 3] == 255
        cast = shift(mask, 1, 4) & ~mask & solid
        body[cast] = ramp[0]
        cast2 = shift(mask, 2, 6) & ~mask & ~shift(mask, 1, 4) & solid
        body[cast2] = ramp[1]

        yy, xx = np.mgrid[0:h, 0:w]
        side = (xx - cx) / hw          # -1 left edge, +1 right edge
        down = (yy - top) / (bottom - top)
        tone = np.full((h, w), 2)
        tone[side > 0.38] = 1
        tone[down > 0.86] = 1
        tone[(side < -0.25) & (down < 0.72)] = 3
        for y, x in zip(*np.nonzero(mask)):
            body[y, x] = ramp[tone[y, x]]
        # A dark rim keeps each skirt apart from its neighbour.
        rim = mask & ~shift(mask, 0, -1)
        body[rim] = ramp[0]
        for dx, dy, kind, base in bunches[index]:
            rows = {"l": BUNCH_LEFT, "m": BUNCH_MID, "r": BUNCH_RIGHT, "t": TUFT}[kind]
            bunch(body, mask, cx + dx, top + dy, rows, ramp, base)

    top, _, _, _, lean = tiers[0]
    for dx, dy, tone in ((0, -2, 4), (0, -1, 3), (-1, 1, 5), (0, 1, 3), (-1, 2, 4), (-2, 4, 5), (-2, 5, 4)):
        put(body, cx + lean + dx, top + dy, ramp[tone])
    outline(body)
    return over(shadow(w, h, *shade), body)


def make_conifers():
    # (top, bottom, half width, how far each bottom point droops, lean of the apex)
    tiers = [
        (4, 21, 10, (0, 2, 0), 0),
        (13, 33, 16, (0, 2, 3, 0), 0),
        (24, 46, 21, (1, 3, 1, 3, 0), 0),
        (36, 59, 26, (0, 3, 1, 4, 2, 0), 0),
        (49, 71, 29, (0, 2, 4, 1, 3, 2, 0), 0),
    ]
    bunches = [
        [(-7, 8, "l", 2), (-1, 9, "m", 2), (3, 11, "r", 1), (-3, 3, "t", 3)],
        [(-13, 11, "l", 2), (-7, 8, "l", 3), (-4, 13, "m", 2), (3, 11, "r", 1), (7, 13, "r", 1), (-1, 5, "t", 3)],
        [(-18, 15, "l", 2), (-12, 10, "l", 3), (-9, 17, "m", 2), (-2, 12, "m", 2), (4, 17, "m", 1), (9, 13, "r", 1), (13, 17, "r", 0),
         (-5, 5, "t", 3)],
        [(-23, 16, "l", 2), (-16, 11, "l", 3), (-14, 17, "m", 2), (-6, 14, "m", 3), (-3, 19, "m", 2), (4, 13, "r", 1), (7, 18, "m", 1),
         (13, 15, "r", 1), (17, 18, "r", 0), (-9, 6, "t", 3), (2, 7, "t", 1)],
        [(-27, 15, "l", 2), (-20, 10, "l", 3), (-18, 17, "m", 2), (-11, 13, "m", 3), (-7, 19, "m", 2), (1, 14, "m", 2), (6, 19, "m", 1),
         (11, 13, "r", 1), (15, 17, "r", 1), (21, 16, "r", 0), (-12, 5, "t", 3), (0, 6, "t", 2)],
    ]
    save("conifer-a", conifer(64, 84, CONIFER, tiers, (32, 64, 81, 9), bunches, (36, 79, 25, 5)))

    tiers_b = [
        (3, 18, 8, (0, 2, 0), 0),
        (11, 29, 13, (0, 3, 0), 0),
        (21, 41, 17, (0, 2, 3, 0), 0),
        (32, 52, 21, (0, 3, 1, 3, 0), 0),
        (43, 63, 24, (0, 2, 4, 1, 3, 0), 0),
    ]
    bunches_b = [
        [(-6, 6, "l", 2), (0, 7, "m", 2), (-2, 2, "t", 3)],
        [(-11, 9, "l", 2), (-5, 8, "m", 3), (2, 10, "r", 1), (-1, 4, "t", 3)],
        [(-15, 12, "l", 2), (-9, 9, "l", 3), (-5, 14, "m", 2), (2, 11, "m", 1), (8, 13, "r", 1), (-4, 4, "t", 3)],
        [(-19, 12, "l", 2), (-12, 9, "l", 3), (-8, 15, "m", 2), (-1, 11, "m", 2), (5, 15, "m", 1), (10, 12, "r", 1), (-6, 5, "t", 3)],
        [(-22, 13, "l", 2), (-15, 9, "l", 3), (-12, 15, "m", 2), (-5, 11, "m", 3), (0, 16, "m", 2), (6, 11, "r", 1), (10, 15, "r", 1),
         (16, 13, "r", 0), (-8, 4, "t", 3)],
    ]
    save("conifer-b", conifer(56, 76, CONIFER_B, tiers_b, (28, 57, 73, 8), bunches_b, (31, 71, 21, 5)))

    tiers_c = [
        (3, 16, 7, (0, 2, 0), 0),
        (10, 27, 12, (0, 3, 0), 0),
        (19, 39, 16, (0, 2, 3, 0), 0),
    ]
    bunches_c = [
        [(-6, 5, "l", 3), (0, 6, "m", 2)],
        [(-10, 9, "l", 3), (-4, 8, "m", 3), (2, 9, "r", 1)],
        [(-14, 11, "l", 2), (-8, 8, "l", 3), (-4, 13, "m", 2), (2, 10, "m", 2), (7, 12, "r", 1), (-3, 3, "t", 3)],
    ]
    save("conifer-c", conifer(40, 50, CONIFER, tiers_c, (20, 34, 47, 6), bunches_c, (23, 45, 15, 4)))


# ---------------------------------------------------------------- broad-leaved trees

# Leaf clumps, lit from the top left: a (deep) to e (lit tips). Pointed leaves round the edge, small dark pockets inside.
CLUMP_BIG = [
    ".......e...d.....",
    "...e..ede.dd.....",
    "...ddeeeeded.d...",
    ".e.eeecddeedddd..",
    "..deeeeddcdedcc.c",
    ".eddcdeddddccdcc.",
    "..dddeeccdcbccbc.",
    "ddeddcddccccbcbbb",
    ".cddcbcdccbccbbb.",
    "cccccccbccbbbabbb",
    "..cbbcccbbabbbba.",
    ".bbbabbbbbbbaabaa",
    "..a.bbabaabbab.a.",
    ".....a..aa.a.a...",
]
CLUMP_MID = [
    ".....e..d....",
    "..e.ede.dd...",
    "..ddeeeddedd.",
    "e.eeecddedcc.",
    ".deddeeddccbc",
    "dddcddccccbc.",
    ".ccccbccbcbbb",
    "cbccccbbabbb.",
    ".bbabbbbbbaaa",
    "..a.abaaab.a.",
    "....a...a....",
]
CLUMP_SMALL = [
    "...e.d...",
    ".e.edd.d.",
    "..deecdd.",
    "eeddddccc",
    ".dcddccb.",
    "ccccbcbbb",
    ".bbabbba.",
    "..a.a.a..",
]
CLUMPS = {"B": CLUMP_BIG, "M": CLUMP_MID, "S": CLUMP_SMALL}


def clumps(img, ramp, layout):
    """Draws the clumps back to front. Each entry is (centre x, centre y, shape, light): light moves the clump up or down the ramp."""
    h, w = img.shape[:2]
    for x, y, shape, light in layout:
        rows = CLUMPS[shape]
        ox, oy = x - len(rows[0]) // 2, y - len(rows) // 2
        # A dark crescent under the clump cuts it from what lies behind.
        for j, row in enumerate(rows):
            for i, ch in enumerate(row):
                if ch == ".":
                    continue
                px, py = ox + i + 1, oy + j + 2
                if 0 <= px < w and 0 <= py < h and img[py, px, 3] == 255:
                    img[py, px] = ramp[0] if light > -1 else OUTLINE
        legend = {ch: ramp[max(0, min(5, k + light))] for ch, k in zip("abcde", (1, 2, 3, 4, 5))}
        stamp(img, ox, oy, rows, legend)


def trunk(img, cx, top, base, width):
    """A short forked bole with roots."""
    for y in range(top, base):
        t = (y - top) / max(1, base - top)
        half = width / 2 + (1 if t > 0.7 else 0) + (2 if y >= base - 2 else 0)
        for x in range(int(cx - half), int(cx + half) + 1):
            u = (x - (cx - half)) / (2 * half)
            put(img, x, y, TIMBER[4] if u < 0.2 else TIMBER[3] if u < 0.45 else TIMBER[2] if u < 0.72 else TIMBER[1])
    for y in range(top, base - 3):
        put(img, cx + (1 if (y // 4) % 2 else 0), y, TIMBER[1])
    for dx in range(1, 9):
        put(img, cx - width // 2 - 1 + dx // 3, top + 8 - dx, TIMBER[3])
        put(img, cx + width // 2 + 1 - dx // 4, top + 9 - dx, TIMBER[1])
    for x, y, c in ((cx - width // 2 - 3, base - 1, 3), (cx - width // 2 - 4, base - 1, 2), (cx + width // 2 + 4, base - 1, 1),
                    (cx + width // 2 + 5, base - 1, 1), (cx, base, 1)):
        put(img, x, y, TIMBER[c])


def leafy_tree(w, h, ramp, layout, bole, shade, backing):
    wood = canvas(w, h)
    trunk(wood, *bole)
    outline(wood)
    crown = canvas(w, h)
    # The dark heart of the crown, so no gap between clumps shows the ground through the middle.
    for cx, cy, rx, ry in backing:
        yy, xx = np.mgrid[0:h, 0:w]
        crown[((xx - cx) / rx) ** 2 + ((yy - cy) / ry) ** 2 <= 1] = ramp[1]
    clumps(crown, ramp, layout)
    outline(crown)
    return over(over(shadow(w, h, *shade), wood), crown)


def make_leafy():
    layout_a = [
        # back and top
        (30, 13, "M", 0), (42, 16, "M", -1), (20, 18, "M", 0),
        (13, 29, "M", 0), (52, 26, "M", -1), (32, 22, "B", 0),
        (22, 30, "B", 0), (45, 31, "B", -1), (55, 38, "S", -1),
        (10, 40, "S", 0), (34, 34, "B", 0),
        (18, 44, "M", -1), (48, 45, "M", -1), (31, 47, "B", -1), (41, 51, "S", -1), (21, 52, "S", -1),
        # lit faces over the top left
        (24, 17, "S", 1), (36, 12, "S", 0), (16, 31, "S", 1), (28, 32, "M", 0),
    ]
    save("leafy-a", leafy_tree(68, 76, LEAFY, layout_a, (34, 46, 71, 8), (38, 68, 27, 7),
                               [(33, 33, 22, 19)]))

    layout_b = [
        (26, 12, "M", 0), (37, 16, "M", -1),
        (16, 21, "M", 0), (45, 25, "M", -1), (29, 22, "B", 0),
        (13, 33, "M", 0), (40, 34, "B", -1), (24, 33, "B", 0),
        (16, 43, "S", -1), (45, 41, "S", -1), (31, 45, "M", -1),
        (21, 17, "S", 1), (20, 29, "S", 1), (33, 30, "S", 0),
    ]
    save("leafy-b", leafy_tree(58, 66, LEAFY_B, layout_b, (29, 42, 61, 6), (33, 59, 22, 6),
                               [(29, 28, 17, 17)]))

    layout_c = [
        (32, 12, "S", 0), (41, 17, "M", -1), (23, 15, "M", 0),
        (14, 25, "M", 0), (48, 29, "M", -1), (31, 23, "B", 0),
        (22, 35, "B", 0), (41, 36, "B", -1), (10, 37, "S", 0), (52, 40, "S", -1),
        (31, 42, "M", -1), (17, 45, "S", -1), (44, 46, "S", -1),
        (26, 13, "S", 1), (18, 27, "S", 1), (33, 30, "M", 0),
    ]
    save("autumn", leafy_tree(62, 68, AUTUMN, layout_c, (31, 43, 63, 7), (35, 61, 24, 6),
                              [(31, 31, 19, 17)]))


# ---------------------------------------------------------------- bushes

def bush(w, h, ramp, layout, shade, berries=()):
    crown = canvas(w, h)
    clumps(crown, ramp, layout)
    for x, y in berries:
        put(crown, x, y, rgb("#b8432e"))
        put(crown, x + 1, y, rgb("#7a2a20"))
        put(crown, x, y + 1, rgb("#7a2a20"))
        put(crown, x, y - 1, rgb("#e07a4a"))
    outline(crown)
    return over(shadow(w, h, *shade), crown)


def make_bushes():
    save("bush-a", bush(38, 30, LEAFY, [
        (20, 10, "M", 0), (11, 15, "S", 0), (28, 16, "S", -1), (19, 18, "M", -1), (15, 11, "S", 1),
    ], (21, 24, 17, 5)))
    save("bush-b", bush(34, 28, LEAFY_B, [
        (20, 11, "S", -1), (12, 11, "S", 1), (16, 16, "M", 0), (25, 17, "S", -1), (9, 18, "S", 0),
    ], (19, 22, 15, 5), berries=((12, 12), (20, 17), (25, 13), (9, 19))))


# ---------------------------------------------------------------- boulders

def facets(w, h, faces, cracks=(), moss=(), shade=None, chips=()):
    """A rock built face by face: (tone, polygon) pairs, drawn in order, then cracks and moss."""
    body = canvas(w, h)
    for tone, pts in faces:
        mask = poly_mask(w, h, pts)
        body[mask] = ROCK[tone]
        # Each face's lower edge falls into shade, its upper edge catches the light.
        body[mask & ~shift(mask, 0, -1)] = ROCK[max(0, tone - 2)]
        body[mask & ~shift(mask, 0, 1) & (tone >= 3)] = ROCK[min(6, tone + 1)]
        body[mask & ~shift(mask, 1, 0) & (tone >= 3)] = ROCK[min(6, tone + 1)]
    # Weathering: a few hand-placed patches a step lighter or darker than the face they lie on.
    tones = {tuple(c): k for k, c in enumerate(ROCK)}
    for x, y, shape, step in chips:
        for j, row in enumerate(CHIPS[shape]):
            for i, ch in enumerate(row):
                px, py = x + i, y + j
                if ch != "." and 0 <= px < w and 0 <= py < h and body[py, px, 3] == 255:
                    k = tones[tuple(body[py, px])]
                    body[py, px] = ROCK[max(1, min(6, k + (step if ch == "#" else -step)))]
    for line, tone in cracks:
        for (x0, y0), (x1, y1) in zip(line, line[1:]):
            steps = max(abs(x1 - x0), abs(y1 - y0), 1)
            for k in range(steps + 1):
                x = round(x0 + (x1 - x0) * k / steps)
                y = round(y0 + (y1 - y0) * k / steps)
                if 0 <= x < w and 0 <= y < h and body[y, x, 3] == 255:
                    body[y, x] = ROCK[tone]
    for x, y, shape in moss:
        solid = body[..., 3] == 255
        rows = MOSS_SHAPES[shape]
        for j, row in enumerate(rows):
            for i, ch in enumerate(row):
                px, py = x + i, y + j
                if ch != "." and 0 <= px < w and 0 <= py < h and solid[py, px]:
                    body[py, px] = MOSS[int(ch)]
    outline(body)
    return over(shadow(w, h, *shade), body)


CHIPS = [
    [".###.", "####o", ".oo.."],
    ["##.", "###", ".oo"],
    [".##..##", "####.#o", "..ooo.."],
    ["#", "o"],
    ["####...", ".######", "..oooo."],
]


MOSS_SHAPES = [
    ["..6665....", ".6555544..", "65544443..", "5444333322", ".433.3222.", "..3..2..1."],
    ["..665..", ".65544.", "6554433", ".443322", "..3.2.."],
    [".65.", "6543", ".32."],
    ["665544....", ".44433333.", "...32222..", ".....1...."],
]


def make_boulders():
    save("boulder-a", facets(46, 38, [
        (3, [(5, 20), (8, 11), (13, 9), (15, 6), (24, 4), (31, 7), (33, 10), (38, 12), (40, 19), (42, 27), (36, 33), (27, 32), (20, 34), (10, 32), (4, 27)]),
        (5, [(9, 14), (13, 10), (16, 7), (23, 5), (30, 8), (32, 11), (29, 16), (22, 15), (17, 18), (10, 17)]),
        (4, [(6, 20), (10, 18), (17, 19), (18, 26), (16, 31), (10, 31), (5, 26)]),
        (3, [(18, 19), (23, 16), (30, 17), (29, 23), (32, 31), (21, 33), (17, 30)]),
        (2, [(31, 17), (34, 12), (38, 13), (39, 20), (41, 27), (36, 32), (33, 31), (30, 23)]),
    ], cracks=[([(18, 19), (19, 24), (17, 27), (18, 31)], 1), ([(31, 17), (30, 23), (33, 27), (33, 31)], 1), ([(22, 16), (23, 21), (21, 23)], 2)],
        chips=[(12, 12, 0, 1), (23, 9, 1, -1), (8, 22, 1, -1), (22, 25, 2, 1), (34, 18, 1, 1), (25, 19, 3, 1), (36, 27, 3, 1)],
        moss=[(11, 7, 0), (25, 6, 2), (33, 11, 2), (4, 26, 2), (28, 30, 3)], shade=(25, 31, 21, 6)))

    save("boulder-b", facets(70, 58, [
        # a tall stack with a shoulder, like a broken piece of cliff
        (2, [(10, 24), (13, 17), (12, 13), (19, 7), (26, 6), (30, 3), (40, 6), (44, 11), (43, 17), (46, 22), (53, 21), (62, 27), (61, 34),
             (65, 44), (59, 49), (57, 53), (44, 52), (34, 54), (23, 51), (13, 52), (5, 45), (8, 36), (6, 30)]),
        (5, [(14, 13), (20, 8), (27, 7), (31, 4), (40, 7), (43, 11), (37, 14), (38, 18), (29, 17), (23, 20), (15, 18)]),
        (4, [(10, 25), (14, 20), (23, 21), (21, 29), (25, 37), (22, 50), (14, 51), (7, 44), (10, 36), (8, 30)]),
        (3, [(24, 21), (30, 18), (38, 19), (37, 27), (42, 34), (38, 40), (37, 52), (24, 50), (26, 37), (22, 29)]),
        (2, [(39, 18), (43, 14), (45, 23), (43, 27), (45, 35), (42, 33), (38, 27)]),
        (5, [(46, 25), (53, 22), (61, 28), (56, 32), (50, 33), (45, 32)]),
        (3, [(44, 33), (50, 35), (55, 34), (53, 42), (55, 50), (44, 51), (38, 50), (39, 41)]),
        (2, [(56, 34), (61, 30), (61, 35), (64, 43), (58, 49), (56, 52), (54, 42)]),
    ], cracks=[([(24, 21), (23, 29), (27, 36), (24, 43), (25, 50)], 1), ([(39, 19), (38, 27), (43, 34), (39, 40), (37, 50)], 1),
               ([(31, 21), (32, 29), (30, 33)], 1), ([(45, 34), (49, 41), (47, 45), (48, 50)], 1), ([(10, 33), (17, 35), (21, 33)], 1),
               ([(27, 43), (33, 42), (36, 44)], 2), ([(55, 35), (54, 42), (56, 50)], 1)],
        chips=[(18, 10, 0, 1), (30, 9, 4, -1), (12, 24, 2, 1), (13, 39, 0, -1), (27, 24, 1, 1), (29, 33, 2, -1), (32, 45, 1, 1),
               (47, 27, 1, -1), (46, 40, 0, 1), (59, 39, 3, 1), (16, 46, 1, 1), (50, 46, 3, 1), (34, 11, 3, 1), (11, 30, 3, 1)],
        moss=[(17, 6, 0), (30, 3, 3), (13, 16, 2), (49, 22, 1), (41, 9, 2), (6, 41, 1), (50, 47, 0), (21, 47, 2), (34, 49, 3)],
        shade=(38, 49, 32, 9)))

    save("boulder-c", facets(30, 24, [
        (3, [(3, 14), (6, 9), (10, 6), (17, 4), (22, 7), (24, 10), (27, 16), (22, 20), (15, 19), (8, 21), (3, 17)]),
        (5, [(7, 10), (10, 7), (17, 5), (22, 8), (19, 11), (14, 11), (10, 13)]),
        (4, [(4, 14), (9, 12), (13, 14), (13, 19), (8, 20), (4, 17)]),
        (2, [(19, 12), (23, 9), (26, 15), (22, 19), (18, 18)]),
    ], cracks=[([(13, 13), (15, 16), (14, 19)], 1)], chips=[(13, 8, 1, 1), (6, 15, 3, 1), (20, 13, 3, 1)],
        moss=[(7, 6, 2), (15, 4, 2), (22, 17, 2)], shade=(16, 19, 13, 4)))


def buried(w, h, faces, chips):
    """A stone bedded in the earth: no shadow and no moss, only its faces."""
    img = facets(w, h, faces, chips=chips, shade=(0, 0, 1, 1))
    img[img[..., 3] < 255] = 0
    return img


def make_buried():
    save("buried-a", buried(26, 18, [
        (3, [(2, 9), (5, 4), (12, 2), (20, 4), (23, 9), (21, 14), (12, 16), (4, 14)]),
        (4, [(4, 8), (7, 5), (13, 3), (19, 5), (16, 8), (9, 9)]),
        (2, [(17, 9), (20, 6), (22, 10), (20, 13), (16, 14)]),
    ], chips=[(8, 10, 3, 1), (11, 5, 3, 1)]))
    save("buried-b", buried(16, 12, [
        (3, [(2, 6), (4, 3), (9, 2), (13, 5), (12, 9), (6, 10), (3, 9)]),
        (4, [(4, 5), (6, 3), (10, 3), (11, 5), (7, 6)]),
    ], chips=[(7, 7, 3, 1)]))


# ---------------------------------------------------------------- deadwood

def make_deadwood():
    body = canvas(32, 28)
    for y in range(10, 22):
        flare = max(0, y - 18)
        for x in range(8 - flare, 24 + flare):
            u = (x - 8) / 16
            body[y, x] = TIMBER[5] if u < 0.16 else TIMBER[4] if u < 0.36 else TIMBER[3] if u < 0.66 else TIMBER[2]
    for x, y0, y1 in ((11, 14, 20), (15, 16, 21), (19, 13, 19), (22, 15, 20)):
        for y in range(y0, y1):
            put(body, x, y, TIMBER[1])
    for x, y in ((3, 22), (4, 22), (5, 21), (27, 22), (28, 22), (16, 22), (17, 22)):
        put(body, x, y, TIMBER[2])
    top = poly_mask(32, 28, [(8, 9), (11, 6), (20, 6), (23, 9), (23, 11), (20, 13), (11, 13), (8, 11)])
    body[top] = TIMBER[6]
    body[top & ~shift(top, 0, -1)] = TIMBER[3]
    body[top & ~shift(top, 0, 1)] = TIMBER[7]
    stamp(body, 11, 8, ["..444444..", ".4......4.", ".4..44..4.", ".4......4.", "..444444.."], {"4": TIMBER[4]})
    for x, y, c in ((14, 5, 7), (13, 6, 6), (13, 7, 5), (22, 7, 4)):
        put(body, x, y, TIMBER[c])
    stamp(body, 6, 17, ["..65", ".6544", "55433", ".32"], {str(k): MOSS[k] for k in range(7)})
    outline(body)
    save("stump", over(shadow(32, 28, 18, 21, 14, 5), body))

    log = canvas(54, 28)
    bark = poly_mask(54, 28, [(9, 9), (45, 5), (49, 8), (49, 17), (45, 20), (9, 23), (6, 20), (6, 12)])
    for y, x in zip(*np.nonzero(bark)):
        v = (y - (9 - (x - 9) * 0.11)) / 14
        log[y, x] = TIMBER[5] if v < 0.18 else TIMBER[4] if v < 0.4 else TIMBER[3] if v < 0.66 else TIMBER[2] if v < 0.86 else TIMBER[1]
    for x0, y0, n in ((17, 11, 7), (30, 13, 9), (21, 17, 8), (37, 9, 6), (13, 19, 5), (38, 16, 6)):
        for k in range(n):
            put(log, x0 + k, y0 - k // 8, TIMBER[1])
            put(log, x0 + k, y0 - k // 8 + 1, TIMBER[5])
    cut = poly_mask(54, 28, [(8, 9), (11, 9), (14, 12), (14, 20), (11, 23), (8, 23), (5, 20), (5, 12)])
    log[cut] = TIMBER[6]
    log[cut & ~shift(cut, 0, -1)] = TIMBER[3]
    stamp(log, 7, 12, [".5555.", "5....5", "5.55.5", "5.55.5", "5....5", ".5555."], {"5": TIMBER[4]})
    stamp(log, 26, 6, ["..6665....", ".6555444..", "654443333.", ".3.322.22.", "...2......"], {str(k): MOSS[k] for k in range(7)})
    for y in range(2, 7):
        for x in range(34 + (6 - y) // 2, 37 + (6 - y) // 2):
            put(log, x, y, TIMBER[3 if x % 2 else 4])
    put(log, 36, 1, TIMBER[6])
    put(log, 37, 1, TIMBER[5])
    outline(log)
    save("log", over(shadow(54, 28, 29, 21, 25, 6), log))


# ---------------------------------------------------------------- ground plants

# Every plant sits on a 36 px tile and covers little of it. Low things wear a deep green edge instead of the black one, so that they read as
# ground and never as something lying there to be picked up.
SOFT = rgb("#22371a")
G = {str(k): MOSS[k] for k in range(7)}


def plant(name, pieces, edge=SOFT, shade_alpha=(34, 70)):
    body = canvas(36, 36)
    shades = canvas(36, 36)
    for x, y, rows, legend in pieces:
        stamp(body, x, y, rows, legend)
        w, h = len(rows[0]), len(rows)
        shades = np.maximum(shades, shadow(36, 36, x + w / 2 + 1, y + h - 0.5, w / 2 + 0.5, 2.2, shade_alpha))
    solid = body[..., 3] == 255
    # The edge only along the sides and underneath: an outline all round would lift the plant off the ground.
    ring = (shift(solid, 1, 0) | shift(solid, -1, 0) | shift(solid, 0, 1)) & ~solid
    body[ring] = edge
    save(name, over(shades, body))


def make_plants():
    fern = [
        "......6.........",
        "..6...55....6...",
        "..55..54...55...",
        "...544.4..54....",
        ".6..544445544.6.",
        ".554..444444455.",
        "...5444343444...",
        "....3443333.....",
        "..555433233455..",
        ".54..32.23..344.",
        "......2..2....3.",
    ]
    fern_b = [
        "....6.......",
        ".6..5...6...",
        ".55.54.55...",
        "..544445...6",
        "6...4434.455",
        "5544343344..",
        "..3433233...",
        ".54.32.2455.",
        "4....2....4.",
    ]
    plant("fern-a", [(9, 14, fern, G)])
    plant("fern-b", [(6, 9, fern_b, G), (21, 21, [".6..6.", ".55.5.", "..554.", "5.443.", ".4433.", "...2.."], G)])

    grass = ["..6.....", "..5..6..", "6.5..5.6", "55.5.55.", ".545.4..", ".54446..", "..4334..", "..323..."]
    grass_small = [".6..6.", ".5.5..", "65455.", ".4434.", ".323.."]
    plant("grass-a", [(8, 12, grass, G), (19, 19, grass_small, G), (12, 24, grass_small, G)])
    plant("grass-b", [(18, 9, grass, G), (8, 21, grass, G), (22, 25, grass_small, G)])

    leaves = ["..5.6.", "6.545.", "545434", ".3233.", "..2..."]
    for name, petal, light, dark, heart in (
        ("flowers-red", "#c9503a", "#f09060", "#7a2a20", "#f8e0a0"),
        ("flowers-white", "#e8e4d0", "#fdfacf", "#a8a494", "#e2b13c"),
        ("flowers-gold", "#eec03c", "#f8e0a0", "#a87a2e", "#7a4019"),
    ):
        legend = {"p": rgb(petal), "l": rgb(light), "d": rgb(dark), "h": rgb(heart), **G}
        bloom = [".ll.", "lhhp", "lppd", ".dd."]
        bud = ["lp", "pd"]
        plant(name, [
            (8, 17, leaves, G), (17, 12, leaves, G), (19, 22, leaves, G),
            (8, 12, bloom, legend), (19, 8, bloom, legend), (23, 19, bloom, legend),
            (15, 18, bud, legend), (27, 15, bud, legend), (13, 25, bud, legend),
        ])

    # Small tan caps with cream stems: nothing like the purple Fungus a goblin farms.
    cap = {"c": rgb("#c99159"), "l": rgb("#ebb878"), "d": rgb("#93683c"), "s": rgb("#d8c8a0"), "t": rgb("#9a8a6a")}
    plant("mushrooms", [
        (12, 14, [".llc.", "lcccd", ".dsd.", "..s..", "..t.."], cap),
        (19, 18, [".lc.", "lccd", ".st.", ".s.."], cap),
        (10, 22, ["lc.", "ccd", ".s."], cap),
        (15, 24, grass_small, G),
    ], edge=rgb("#3a2a16"))

    stone = {"l": ROCK[5], "m": ROCK[4], "d": ROCK[3]}
    plant("pebbles-a", [(10, 15, [".ll.", "lmmd", ".dd."], stone), (19, 21, ["lm", "md"], stone), (22, 14, ["ld"], stone),
                        (14, 25, ["lm"], stone)], edge=ROCK[2], shade_alpha=(26, 54))
    plant("pebbles-b", [(21, 12, [".lm.", "lmmd", ".dd."], stone), (11, 19, ["lm", "md"], stone), (17, 25, [".l.", "lmd"], stone)],
          edge=ROCK[2], shade_alpha=(26, 54))

    clover = [".55.55.", "5665554", "55455.4", ".43.443", "..3..3."]
    plant("clover", [(9, 13, clover, G), (19, 20, clover, G), (10, 23, [".55.", "5654", ".43."], G)])


def main():
    make_conifers()
    make_leafy()
    make_bushes()
    make_boulders()
    make_buried()
    make_deadwood()
    make_plants()
    print(f"wrote {len(os.listdir(OUT))} files to {OUT}")


if __name__ == "__main__":
    sys.exit(main())
