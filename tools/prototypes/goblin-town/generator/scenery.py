"""Scenery for the Goblin Town look: an old, dark, hostile wood. Gaunt pines, dead trees, mossy rock, rot, brambles, fog and dead weeds.

Every branch, limb, facet and plant below was placed by hand: pines branch by branch, dead trees limb by limb, small things as character
maps. Muted and low in saturation, lit weakly from the top left. Run from anywhere: `python3 scenery.py` writes into game/art/scenery/.
"""
import glob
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


def ramp(*cs):
    return [rgb(c) for c in cs]


OUTLINE = rgb("#0a0807")
SHADOW = (4, 5, 4)

# Dark to light. Everything is pulled towards grey: an overcast sky, no warm light anywhere.
PINE = ramp("#0a0f0c", "#0e1411", "#151d18", "#1f2a21", "#2c3829", "#3d4a38")
PINE_OLD = ramp("#0b0e0c", "#101511", "#181e18", "#242c22", "#32392a", "#454a37")
RUST = ramp("#100c0a", "#1b1310", "#2a1d16", "#3d2a1d", "#523a26", "#68503a")
DEAD = ramp("#141110", "#1f1a17", "#2e2722", "#3f362e", "#53483d", "#6b5d4e")
ROCK = ramp("#0f0f0d", "#181816", "#232320", "#30302c", "#3f3f39", "#525148", "#66645a")
MOSS = ramp("#12180f", "#1a2113", "#242c18", "#30381f", "#3d4326", "#4a4e2d", "#5a5a36")
STRAW = ramp("#1e1c12", "#33301e", "#4a432a", "#635838", "#7d7049", "#978a5e")
BONE = ramp("#3a362e", "#4c483e", "#6c6759", "#8b8574", "#a19a87")
BOLE = ramp("#0d0b0a", "#13100e", "#1d1815", "#28211c", "#362d26", "#463b31")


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
    """One art pixel of near-black round everything opaque."""
    solid = img[..., 3] == 255
    ring = (shift(solid, 1, 0) | shift(solid, -1, 0) | shift(solid, 0, 1) | shift(solid, 0, -1)) & ~solid
    img[ring] = colour
    return img


def shadow(w, h, cx, cy, rx, ry, alpha=(80, 140)):
    """A ground shadow in two flat rings, no gradient."""
    img = canvas(w, h)
    yy, xx = np.mgrid[0:h, 0:w]
    for scale, a in ((1.0, alpha[0]), (0.68, alpha[1])):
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


def line(mask, x0, y0, x1, y1, w0, w1):
    """A tapering stroke into a mask: wide at (x0, y0), w1 wide at the other end."""
    steps = int(max(abs(x1 - x0), abs(y1 - y0))) * 2 + 1
    h, w = mask.shape
    for k in range(steps + 1):
        t = k / steps
        x, y, width = x0 + (x1 - x0) * t, y0 + (y1 - y0) * t, w0 + (w1 - w0) * t
        left, top = int(round(x - width / 2)), int(round(y - width / 2))
        size = max(1, int(round(width)))
        for j in range(size):
            for i in range(size):
                if 0 <= left + i < w and 0 <= top + j < h:
                    mask[top + j, left + i] = True


# ---------------------------------------------------------------- dead wood

def wood(img, limbs, ramp_=DEAD, bark=()):
    """Limbs as (points, width at the foot, width at the tip), shaded as one piece: lit on the left, dark on the right."""
    h, w = img.shape[:2]
    mask = np.zeros((h, w), bool)
    for pts, w0, w1 in limbs:
        n = len(pts) - 1
        for k, ((x0, y0), (x1, y1)) in enumerate(zip(pts, pts[1:])):
            line(mask, x0, y0, x1, y1, w0 + (w1 - w0) * k / n, w0 + (w1 - w0) * (k + 1) / n)
    img[mask] = ramp_[3]
    left = mask & ~shift(mask, 1, 0)
    lit_in = mask & ~shift(mask, 2, 0) & ~left
    right = mask & ~shift(mask, -1, 0)
    right_in = mask & ~shift(mask, -2, 0) & ~right
    img[right_in] = ramp_[2]
    img[left] = ramp_[4]
    img[lit_in] = ramp_[4]
    img[mask & ~shift(mask, 0, 1) & left] = ramp_[5]
    img[right] = ramp_[1]
    for pts in bark:
        for (x0, y0), (x1, y1) in zip(pts, pts[1:]):
            crack = np.zeros((h, w), bool)
            line(crack, x0, y0, x1, y1, 1, 1)
            img[crack & mask] = ramp_[1]
            img[shift(crack, 1, 0) & mask & ~crack] = ramp_[4]
    return mask


def dead_tree(w, h, limbs, bark, shade, holes=()):
    body = canvas(w, h)
    wood(body, limbs, bark=bark)
    for x, y in holes:
        stamp(body, x, y, [".00.", "0000", "0000", ".00."], {"0": DEAD[0]})
        put(body, x + 1, y + 4, DEAD[4])
        put(body, x + 2, y + 4, DEAD[4])
    outline(body)
    return over(shadow(w, h, *shade), body)


def make_dead():
    save("dead-a", dead_tree(68, 94, [
        ([(36, 83), (34, 74), (36, 62), (33, 50), (34, 40)], 11, 6),
        # roots
        ([(34, 80), (28, 85), (21, 87)], 6, 1), ([(38, 79), (44, 84), (51, 85)], 6, 1), ([(34, 82), (32, 88), (29, 90)], 4, 1),
        ([(39, 82), (40, 87)], 4, 1),
        # the crown: three limbs, each ending in claws
        ([(34, 44), (26, 36), (22, 26), (12, 20), (7, 11)], 6, 1),
        ([(22, 26), (23, 17), (19, 10), (20, 4)], 3, 1), ([(12, 20), (5, 22), (2, 27)], 2, 1), ([(12, 20), (13, 13)], 1, 1),
        ([(34, 40), (37, 30), (33, 20), (36, 10), (33, 3)], 5, 1),
        ([(36, 10), (41, 5), (41, 2)], 2, 1), ([(33, 20), (28, 15), (28, 9)], 2, 1),
        ([(35, 46), (45, 39), (48, 29), (56, 22), (60, 12), (58, 7)], 5, 1),
        ([(48, 29), (47, 20), (50, 14)], 3, 1), ([(56, 22), (63, 22), (65, 28)], 2, 1), ([(60, 12), (65, 8)], 1, 1),
        ([(35, 60), (44, 54), (52, 54), (56, 59)], 3, 1), ([(44, 54), (46, 49)], 1, 1),
        ([(34, 66), (27, 62), (25, 56)], 2, 1),
    ], bark=[[(33, 80), (35, 70), (32, 62)], [(38, 76), (37, 66)], [(33, 56), (35, 46)]], shade=(37, 87, 22, 5), holes=[(33, 68)]))

    save("dead-b", dead_tree(48, 78, [
        ([(27, 67), (29, 60), (25, 50), (27, 40), (23, 30)], 8, 4),
        ([(26, 66), (21, 71), (17, 72)], 5, 1), ([(29, 65), (35, 69), (40, 69)], 5, 1), ([(27, 67), (28, 73), (31, 75)], 3, 1),
        ([(23, 30), (17, 22), (19, 13), (13, 6), (13, 2)], 4, 1),
        ([(19, 13), (25, 8), (24, 3)], 2, 1), ([(17, 22), (8, 19), (4, 22), (3, 28)], 3, 1), ([(8, 19), (6, 12)], 1, 1),
        ([(23, 32), (31, 24), (33, 16), (40, 11), (43, 4)], 4, 1), ([(33, 16), (31, 9)], 2, 1), ([(40, 11), (45, 14), (45, 19)], 1, 1),
        ([(27, 45), (37, 41), (41, 46)], 3, 1), ([(37, 41), (39, 35)], 1, 1),
    ], bark=[[(28, 64), (26, 54), (28, 46)], [(25, 36), (24, 30)]], shade=(28, 71, 15, 4)))

    save("dead-c", dead_tree(72, 68, [
        ([(36, 54), (34, 46), (37, 38)], 13, 9),
        ([(33, 51), (25, 58), (18, 59)], 7, 1), ([(39, 51), (47, 56), (55, 56)], 7, 1), ([(34, 54), (30, 61), (27, 64)], 5, 1),
        ([(39, 54), (43, 61)], 5, 1),
        ([(35, 40), (24, 34), (18, 24), (8, 22), (3, 14)], 7, 1),
        ([(18, 24), (20, 14), (15, 8), (16, 3)], 3, 1), ([(8, 22), (4, 29), (5, 36)], 2, 1), ([(24, 34), (14, 36), (11, 42)], 2, 1),
        ([(37, 38), (36, 26), (30, 18), (31, 8), (27, 3)], 5, 1), ([(36, 26), (43, 19), (42, 10), (46, 5)], 3, 1), ([(31, 8), (35, 3)], 1, 1),
        ([(38, 41), (50, 34), (55, 24), (64, 20), (69, 11)], 6, 1),
        ([(55, 24), (52, 16), (55, 10)], 3, 1), ([(64, 20), (69, 25), (68, 31)], 2, 1), ([(50, 34), (60, 37), (63, 43)], 2, 1),
    ], bark=[[(32, 54), (35, 46), (33, 40)], [(40, 54), (39, 44)]], shade=(37, 59, 26, 5), holes=[(34, 45)]))

    body = canvas(30, 58)
    wood(body, [
        ([(15, 47), (14, 36), (16, 22), (15, 14)], 11, 9),
        ([(12, 44), (7, 50), (3, 52)], 5, 1), ([(18, 43), (23, 49), (27, 49)], 5, 1), ([(14, 46), (13, 53), (10, 55)], 4, 1),
        ([(12, 28), (5, 24), (3, 18)], 3, 1), ([(18, 36), (24, 33)], 3, 2),
        # the break: splinters
        ([(12, 16), (10, 7), (10, 3)], 4, 1), ([(16, 15), (17, 9)], 3, 1), ([(19, 16), (20, 6), (21, 2)], 3, 1),
    ], bark=[[(13, 44), (14, 32), (13, 24)], [(18, 46), (17, 34), (19, 24)]])
    stamp(body, 11, 17, ["..0...", ".000..", "00000.", "0000..", ".000..", "..0..."], {"0": DEAD[0]})
    stamp(body, 9, 41, ["..65", ".6544", "54433", ".32"], {str(k): MOSS[k] for k in range(7)})
    outline(body)
    save("snag", over(shadow(30, 58, 17, 52, 13, 4), body))


# ---------------------------------------------------------------- pines

# A ragged hank of needles hanging from a branch. Digits are tones above the hank's base; '.' is air.
SPRAY_BIG = [
    "........3.....",
    ".....33222....",
    "..3322221111..",
    ".322221111110.",
    "3221.21111010.",
    "21..21.10.10..",
    "1...1..1...0..",
    "....0..0......",
]
SPRAY_MID = [
    ".....3....",
    "..33222...",
    ".32221111.",
    "322111110.",
    "21.11.100.",
    "1..1...0..",
    "...0......",
]
SPRAY_SMALL = [
    "...3..",
    ".3221.",
    "322110",
    "1.1.0.",
    "0..0..",
]
SPRAY_TIP = ["..3", "221", "1.0", "0.."]
SPRAYS = {"B": SPRAY_BIG, "M": SPRAY_MID, "S": SPRAY_SMALL, "T": SPRAY_TIP}


def spray_pixels(x, y, size, side):
    """The hank's pixels with its stem at (x, y): hanging out to the left, or mirrored to the right."""
    rows = SPRAYS[size]
    width = len(rows[0])
    for j, row in enumerate(rows):
        for i, ch in enumerate(row):
            if ch != ".":
                px = x - width * 2 // 3 + i if side < 0 else x + width * 2 // 3 - i
                yield px, y - 2 + j, int(ch)


def lichen(img, x, y, length, tone=3):
    """A grey-green beard hanging from a branch: one pixel wide, kinked."""
    for k in range(length):
        put(img, x + (1 if (k // 2) % 2 else 0), y + k, MOSS[tone if k < length - 2 else tone - 1])


def pine(w, h, needles, trunk, limbs, shade, broken=False, beards=(), stubs=()):
    """A gaunt pine. trunk is (foot x, foot y, top x, top y, width); limbs are (y, reach, sag, kind): kind 'n' needled to the tip, 'h' only
    near the trunk with the tip bare, 'b' a bare broken stick."""
    fx, fy, tx, ty, width = trunk
    at = lambda y: fx + (tx - fx) * (fy - y) / (fy - ty)
    body = canvas(w, h)
    wood(body, [
        ([(fx, fy - 4), (at((fy + ty) // 2), (fy + ty) // 2), (tx, ty)], width, 1),
        ([(fx, fy - 7), (fx - width + 2, fy - 1), (fx - width - 3, fy + 1)], width // 2 + 1, 1),
        ([(fx, fy - 6), (fx + width - 1, fy - 2), (fx + width + 3, fy - 1)], width // 2 + 1, 1),
        ([(fx - 1, fy - 5), (fx - 2, fy + 1), (fx - 4, fy + 3)], 3, 1), ([(fx + 1, fy - 5), (fx + 3, fy + 1)], 3, 1),
    ], ramp_=BOLE)
    # Old breaks: short jags of pale wood where a branch came off.
    for y, reach in stubs:
        side = 1 if reach > 0 else -1
        wood(body, [([(at(y), y), (at(y) + reach * 0.6, y - 1), (at(y) + reach, y - 4)], 2, 1)])
    for y, reach, sag, kind in sorted(limbs, key=lambda limb: -limb[0]):
        side = 1 if reach > 0 else -1
        x0, x1 = at(y), at(y) + reach
        curve = lambda t: ((x0 + (x1 - x0) * t), (y - 3 * 4 * t * (1 - t) * 0.6 + sag * t * t))
        if kind == "b":
            end = curve(1)
            elbow = curve(0.55)
            wood(body, [([(x0, y), elbow, (end[0], end[1] - 2)], 2.4, 1), ([elbow, (elbow[0] + side * 2, elbow[1] + 5)], 1, 1),
                        ([curve(0.8), (curve(0.8)[0] + side, curve(0.8)[1] - 5)], 1, 1)])
            continue
        hanks = max(2, int(abs(reach) / 5.0))
        far = 1.0 if kind == "n" else 0.55
        pieces = []
        for k in range(hanks):
            t = far * (k + 0.7) / hanks
            px, py = curve(t)
            size = "T" if k == hanks - 1 and kind == "n" else ("B" if t < 0.55 and abs(reach) > 15 else "M" if abs(reach) > 10 else "S")
            # Needles are lit from the top left: the outer left ones catch what light there is, the right side stays dull.
            base = (2 if t > 0.35 else 1) if side < 0 else (1 if t > 0.45 else 0)
            pieces.append((int(round(px)), int(round(py)) + (k % 2), size, base))
        cover = np.zeros((h, w), bool)
        for px, py, size, _ in pieces:
            for x, yy, _t in spray_pixels(px, py, size, side):
                if 0 <= x < w and 0 <= yy < h:
                    cover[yy, x] = True
        solid = body[..., 3] == 255
        body[shift(cover, 1, 3) & ~cover & solid] = needles[0]
        branch = np.zeros((h, w), bool)
        last = (x0, y)
        for k in range(1, 9):
            point = curve(k / 8 * (1.0 if kind == "n" else 1.0))
            line(branch, last[0], last[1], point[0], point[1], 2 if k < 4 else 1, 1)
            last = point
        body[branch] = DEAD[2]
        for px, py, size, base in pieces:
            for x, yy, tone in spray_pixels(px, py, size, side):
                put(body, x, yy, needles[max(0, min(5, base + tone))])
    for x, y, length in beards:
        lichen(body, x, y, length)
    if broken:
        stamp(body, tx - 2, ty - 5, ["..5..", "..4..", "5.43.", "43432", ".332."], {str(k): DEAD[k] for k in range(6)})
    else:
        for dx, dy, tone in ((0, -3, 3), (0, -2, 4), (0, -1, 3), (-1, 0, 4), (0, 0, 2), (1, 1, 2), (-2, 2, 3), (-1, 2, 2), (0, 2, 2)):
            put(body, tx + dx, ty + dy, needles[tone])
    outline(body)
    return over(shadow(w, h, *shade), body)


def make_pines():
    # tall, leaning, and bald down one side where something took its branches
    save("pine-a", pine(64, 102, PINE, (34, 95, 26, 6, 7), [
        (8, -5, 3, "n"), (12, 6, 4, "n"), (16, -10, 6, "n"), (22, 11, 7, "n"), (25, -16, 8, "n"), (30, 14, -5, "b"),
        (36, 21, 11, "n"), (38, -8, 1, "h"), (45, -22, 13, "n"), (48, 10, -4, "b"), (55, -17, -6, "b"), (55, 25, 13, "n"),
        (61, -14, 7, "h"), (67, -28, 13, "n"), (69, 14, 4, "n"), (76, 24, 11, "h"), (79, -19, 6, "h"), (85, 15, -2, "b"),
    ], (36, 94, 20, 5), beards=[(13, 34, 6), (47, 46, 8), (17, 78, 5), (54, 67, 5), (21, 56, 4)], stubs=[(50, -6), (71, -8), (87, -5)]))

    save("pine-b", pine(56, 90, PINE_OLD, (24, 84, 35, 11, 6), [
        (16, -10, 5, "n"), (18, 6, 2, "h"), (25, -15, 7, "n"), (30, 13, -6, "b"), (34, -13, -5, "b"), (38, 16, 9, "n"),
        (46, -18, 11, "n"), (47, 9, 0, "b"), (57, 21, 13, "n"), (60, -17, -4, "b"), (64, 8, -4, "b"), (66, -20, 9, "n"),
        (72, 15, 6, "h"),
    ], (26, 83, 17, 4), broken=True, beards=[(42, 46, 7), (11, 57, 4), (46, 68, 4), (15, 75, 3)], stubs=[(52, -7), (71, -6), (78, 5)]))

    save("pine-c", pine(36, 62, PINE, (18, 56, 15, 4, 4), [
        (7, -5, 3, "n"), (11, 5, 4, "n"), (15, -8, 5, "n"), (20, 8, 5, "n"), (26, -11, 7, "n"), (31, 9, -3, "b"),
        (35, -12, 5, "h"), (38, 12, 8, "n"), (44, -9, -3, "b"), (46, 11, 6, "n"),
    ], (20, 55, 12, 3), stubs=[(50, -5)]))

    save("pine-d", pine(76, 114, PINE, (39, 106, 39, 6, 10), [
        (9, -6, 4, "n"), (13, 7, 5, "n"), (18, -13, 8, "n"), (24, 12, 7, "n"), (28, -20, 11, "n"), (32, 19, -5, "b"),
        (39, 17, 9, "n"), (42, -27, 15, "n"), (46, 9, 1, "h"), (52, 28, 16, "n"), (55, -18, -7, "b"), (63, -30, 15, "n"),
        (66, 15, -4, "b"), (73, -23, 10, "h"), (77, 32, 15, "n"), (86, -31, 13, "n"), (87, 17, -2, "b"), (94, -16, 4, "h"),
        (95, 23, 7, "h"),
    ], (41, 105, 25, 6), beards=[(17, 57, 9), (60, 69, 7), (24, 76, 6), (67, 94, 4), (11, 99, 4), (31, 46, 5)],
        stubs=[(49, -9), (69, 6), (99, -7)]))

    # all but dead: sticks, and a few last hanks of needles
    save("pine-e", pine(52, 92, PINE_OLD, (26, 86, 24, 6, 6), [
        (11, -6, 3, "h"), (14, 7, -2, "b"), (21, -12, -5, "b"), (24, 11, 6, "n"), (31, -15, -3, "b"), (34, 15, -6, "b"),
        (41, -17, 11, "n"), (44, 10, 1, "b"), (51, 20, -3, "b"), (55, -12, -6, "b"), (60, 19, 10, "h"), (66, -19, 3, "b"),
        (70, 12, -5, "b"), (76, -10, 0, "b"),
    ], (28, 85, 15, 4), broken=True, beards=[(13, 51, 7), (43, 67, 5), (33, 30, 4)], stubs=[(48, -5), (65, 6), (80, 5)]))

    save("pine-rust", pine(56, 86, RUST, (28, 80, 25, 7, 6), [
        (11, -6, 3, "n"), (14, 6, 3, "h"), (19, -9, 2, "h"), (25, 12, 6, "n"), (30, -17, 9, "n"), (33, 13, -6, "b"),
        (40, -16, -4, "b"), (45, 19, 12, "n"), (52, -20, 11, "n"), (55, 12, 1, "b"), (61, -14, 0, "b"), (65, 18, 7, "h"),
        (69, -15, 6, "h"),
    ], (30, 79, 16, 4), stubs=[(37, -6), (59, 7), (73, -6)]))


# ---------------------------------------------------------------- brambles

def bramble(w, h, canes, leaves, shade):
    body = canvas(w, h)
    for pts, tone in canes:
        stroke = np.zeros((h, w), bool)
        for k, ((x0, y0), (x1, y1)) in enumerate(zip(pts, pts[1:])):
            line(stroke, x0, y0, x1, y1, 2 if k == 0 else 1, 1)
        body[stroke] = DEAD[tone]
        body[stroke & ~shift(stroke, 0, 1)] = DEAD[min(5, tone + 1)]
        # thorns, every few pixels along the cane
        for n, (y, x) in enumerate(zip(*np.nonzero(stroke))):
            if n % 7 == 3:
                put(body, x + (1 if n % 2 else -1), y - 1, DEAD[5])
    for x, y, tone in leaves:
        stamp(body, x, y, [".ab.", "abbc", ".cc."], {"a": MOSS[min(6, tone + 1)], "b": MOSS[tone], "c": MOSS[tone - 1]})
    outline(body)
    return over(shadow(w, h, *shade), body)


def make_brambles():
    save("bramble-a", bramble(46, 30, [
        ([(8, 25), (10, 15), (18, 9), (27, 12), (33, 20), (38, 25)], 2),
        ([(22, 26), (19, 17), (11, 12), (4, 16), (3, 21)], 3),
        ([(28, 26), (30, 13), (37, 8), (43, 13), (43, 19)], 2),
        ([(14, 25), (19, 20), (26, 19), (36, 14), (41, 6)], 3),
        ([(20, 24), (16, 6), (10, 3)], 2), ([(30, 25), (24, 8), (31, 3)], 1),
        ([(6, 26), (13, 22), (25, 24), (34, 23)], 1),
    ], [(12, 17, 4), (23, 13, 3), (33, 17, 4), (7, 20, 3), (28, 20, 3), (38, 11, 4), (17, 21, 2)], (23, 25, 21, 5)))

    save("bramble-b", bramble(32, 24, [
        ([(8, 20), (7, 11), (13, 6), (20, 9), (26, 18)], 3), ([(16, 20), (12, 13), (3, 14)], 2),
        ([(19, 20), (21, 8), (28, 5), (29, 11)], 2), ([(10, 20), (17, 13), (19, 3)], 3), ([(5, 20), (14, 17), (25, 20)], 1),
    ], [(9, 11, 3), (19, 14, 4), (14, 16, 2), (23, 9, 3)], (16, 20, 15, 4)))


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
    ["..5554....", ".5444433..", "54433332..", "4333222211", ".322.2111.", "..2..1..1.", "..1.....1."],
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
    ], cracks=[([(9, 22), (13, 24), (12, 29)], 1), ([(26, 7), (24, 11), (26, 14)], 2), ([(18, 19), (19, 24), (17, 27), (18, 31)], 1), ([(31, 17), (30, 23), (33, 27), (33, 31)], 1), ([(22, 16), (23, 21), (21, 23)], 2)],
        chips=[(12, 12, 0, 1), (23, 9, 1, -1), (8, 22, 1, -1), (22, 25, 2, 1), (34, 18, 1, 1), (25, 19, 3, 1), (36, 27, 3, 1)],
        moss=[(11, 7, 0), (17, 5, 0), (25, 6, 2), (33, 11, 2), (6, 14, 1), (4, 26, 2), (28, 30, 3), (8, 29, 3)], shade=(25, 31, 21, 6)))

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
        moss=[(17, 6, 0), (24, 5, 0), (30, 3, 3), (12, 12, 1), (13, 16, 2), (19, 16, 1), (44, 23, 0), (49, 22, 1), (54, 24, 3), (41, 9, 2),
              (6, 41, 1), (10, 46, 0), (50, 47, 0), (21, 47, 2), (27, 48, 0), (34, 49, 3)],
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


# ---------------------------------------------------------------- rot

def make_rot():
    body = canvas(42, 34)
    wood(body, [
        ([(20, 22), (20, 15)], 19, 16),
        ([(20, 20), (9, 24), (3, 24)], 5, 1), ([(20, 20), (31, 23), (38, 22)], 5, 1), ([(20, 22), (17, 26)], 4, 1),
        # one tall splinter and a ragged rim
        ([(27, 15), (29, 8), (28, 2)], 6, 1), ([(14, 14), (12, 9)], 4, 1), ([(20, 13), (21, 10)], 2, 1), ([(31, 17), (34, 13)], 2, 1),
    ], bark=[[(15, 23), (14, 17), (16, 12)], [(25, 23), (26, 16), (28, 9)], [(20, 24), (21, 18)]])
    rot = poly_mask(42, 34, [(12, 13), (16, 12), (18, 15), (23, 16), (24, 18), (19, 18), (17, 21), (16, 27), (15, 22), (14, 17)])
    body[rot] = DEAD[0]
    body[rot & ~shift(rot, 0, 1)] = DEAD[2]
    stamp(body, 6, 17, ["..665...", ".654433.", "5443322.", ".3.32.2.", "....2..."], {str(k): MOSS[k] for k in range(7)})
    stamp(body, 26, 17, [".65.", "6544", ".332", "..2."], {str(k): MOSS[k] for k in range(7)})
    stamp(body, 27, 22, ["544.", "3332"], {str(k): STRAW[k] for k in range(6)})
    outline(body)
    save("stump", over(shadow(42, 34, 23, 24, 19, 5), body))

    log = canvas(62, 30)
    trunk_ = poly_mask(62, 30, [(8, 12), (20, 10), (42, 8), (50, 9), (49, 12), (55, 11), (51, 15), (56, 17), (50, 18), (52, 21),
                                  (44, 20), (24, 23), (9, 24), (6, 21), (6, 15)])
    for y, x in zip(*np.nonzero(trunk_)):
        v = (y - (12 - (x - 9) * 0.09)) / 12
        log[y, x] = DEAD[4] if v < 0.18 else DEAD[3] if v < 0.5 else DEAD[2] if v < 0.82 else DEAD[1]
    for x0, y0, n in ((15, 14, 9), (30, 12, 8), (20, 20, 11), (37, 16, 9), (13, 18, 4), (34, 19, 6)):
        for k in range(n):
            put(log, x0 + k, y0 - k // 7, DEAD[1])
            put(log, x0 + k, y0 - k // 7 + 1, DEAD[4])
    end = poly_mask(62, 30, [(8, 12), (11, 13), (13, 16), (13, 20), (10, 24), (7, 23), (5, 20), (5, 15)])
    log[end] = DEAD[4]
    log[end & ~shift(end, 0, -1)] = DEAD[2]
    stamp(log, 7, 15, [".000.", "00000", "00001", "00011", ".011."], {"0": DEAD[0], "1": DEAD[2]})
    stamp(log, 22, 7, ["...6655.....", ".65554433...", "6544433322..", ".3.3222.22..", "....2....1.."], {str(k): MOSS[k] for k in range(7)})
    stamp(log, 40, 7, [".655.", "65433", ".3.2."], {str(k): MOSS[k] for k in range(7)})
    # dull shelf fungus on the flank
    for x, y in ((28, 19), (33, 18), (30, 22)):
        stamp(log, x, y, ["5554", ".332"], {str(k): STRAW[k] for k in range(6)})
    wood(log, [([(37, 9), (39, 3), (38, 1)], 3, 1), ([(17, 11), (14, 6)], 2, 1)])
    outline(log)
    save("log", over(shadow(62, 30, 31, 22, 29, 6), log))


# ---------------------------------------------------------------- fog

def fog(w, h, puffs):
    """A bank of mist: two flat steps of thin grey, ragged along its edges."""
    img = canvas(w, h)
    yy, xx = np.mgrid[0:h, 0:w]
    outer = np.zeros((h, w), bool)
    inner = np.zeros((h, w), bool)
    for cx, cy, rx, ry in puffs:
        d = ((xx - cx) / rx) ** 2 + ((yy - cy) / ry) ** 2
        outer |= d <= 1
        inner |= d <= 0.4
    img[outer] = (116, 124, 122, 22)
    img[inner] = (126, 134, 132, 40)
    return img


def make_fog():
    save("fog-a", fog(128, 36, [(30, 20, 28, 7), (52, 15, 18, 9), (70, 19, 34, 6), (96, 22, 30, 7), (112, 17, 14, 5), (14, 25, 13, 4),
                                (58, 27, 26, 4), (84, 11, 16, 4), (38, 10, 9, 3)]))
    save("fog-b", fog(96, 26, [(24, 13, 22, 6), (44, 16, 30, 5), (62, 10, 18, 6), (80, 14, 15, 4), (34, 21, 20, 3), (14, 8, 9, 2)]))


# ---------------------------------------------------------------- ground weeds

# Every plant sits on a 36 px tile and covers little of it, with no black edge: ground, not a thing lying there to be picked up.
SOFT = rgb("#1b1d12")
K = {str(k): STRAW[k] for k in range(6)}
M = {str(k): MOSS[k] for k in range(7)}
# Weeds gone sallow: pale enough to read as leaves, not as holes in the ground.
SALLOW = {str(k): c for k, c in enumerate(ramp("#23241a", "#2f3122", "#42442d", "#55563a", "#6b6946", "#817c54", "#999367"))}


def plant(name, pieces, edge=SOFT, shade_alpha=(40, 86)):
    """Stamps the pieces on a tile with a shadow under each. An edge of None leaves fine things, like blades of grass, unringed."""
    body = canvas(36, 36)
    shades = canvas(36, 36)
    for x, y, rows, legend in pieces:
        stamp(body, x, y, rows, legend)
        w, h = max(len(r) for r in rows), len(rows)
        shades = np.maximum(shades, shadow(36, 36, x + w / 2 + 1, y + h - 0.5, w / 2 + 0.5, 2.0, shade_alpha))
    if edge is not None:
        solid = body[..., 3] == 255
        ring = (shift(solid, 1, 0) | shift(solid, -1, 0) | shift(solid, 0, 1)) & ~solid
        body[ring] = edge
    save(name, over(shades, body))


def make_plants():
    # Dry grass, bent and broken: single-pixel blades, pale at the tips.
    tuft = [
        "......5.......",
        ".5....4....5..",
        "..4...4...4...",
        "..4.5.3..4....",
        "5..4.33.34..45",
        ".43.3.3.3..43.",
        "...33233333...",
        "....232232....",
    ]
    tuft_small = [
        "....5...",
        ".5..4..5",
        "..4.3.4.",
        "5.3.33..",
        ".43333..",
        "..2232..",
    ]
    plant("deadgrass-a", [(7, 11, tuft, K), (21, 22, tuft_small, K)], edge=None)
    plant("deadgrass-b", [(17, 8, tuft_small, K), (6, 18, tuft, K), (23, 25, tuft_small, K)], edge=None)

    # Rank weeds gone sallow, with seed heads.
    weed = [
        "..66........",
        "..66....66..",
        "...4....66..",
        "...4...4....",
        "44.4..4..44.",
        ".4434.3.443.",
        "..333434433.",
        "....233322..",
    ]
    weed_small = [
        "..66....",
        "..66.6..",
        "...4.4..",
        "44.43..4",
        ".443344.",
        "..2332..",
    ]
    plant("weeds-a", [(9, 12, weed, SALLOW), (21, 23, weed_small, SALLOW)], edge=None)
    plant("weeds-b", [(19, 9, weed_small, SALLOW), (7, 20, weed, SALLOW)], edge=None)

    stone = {"l": ROCK[6], "m": ROCK[5], "d": ROCK[3]}
    plant("stones-a", [(10, 15, [".ll.", "lmmd", ".dd."], stone), (19, 21, ["lm", "md"], stone), (22, 14, ["ld"], stone),
                       (14, 25, ["lm"], stone)], edge=ROCK[2], shade_alpha=(34, 70))
    plant("stones-b", [(21, 12, [".lm.", "lmmd", ".dd."], stone), (11, 19, ["lm", "md"], stone), (17, 25, [".l.", "lmd"], stone)],
          edge=ROCK[2], shade_alpha=(34, 70))

    bone = {str(k): BONE[k] for k in range(5)}
    skull = [".3443.", "344432", "304032", "344321", ".3231.", "..2.1."]
    shank = ["43.......", "332......", "..321....", "....321..", "......332", ".......21"]
    ribs = ["3...3...3.", "23..23..2.", ".2...2...1", ".1...1...."]
    plant("bones-a", [(10, 13, skull, bone), (17, 20, shank, bone)], edge=rgb("#24211a"))
    plant("bones-b", [(9, 14, ribs, bone), (19, 23, ["34....43", ".333333.", "........"], bone)], edge=rgb("#24211a"))

    # Dull, sickly caps: nothing like the purple Fungus a goblin farms.
    cap = {"c": rgb("#6e6247"), "l": rgb("#918363"), "d": rgb("#4a4130"), "s": rgb("#8a8572"), "t": rgb("#56523f")}
    plant("toadstools", [
        (12, 14, [".llc.", "lcccd", ".dsd.", "..s..", "..t.."], cap),
        (19, 18, [".lc.", "lccd", ".st.", ".s.."], cap),
        (10, 22, ["lc.", "ccd", ".s."], cap),
        (20, 26, ["5.5.5", ".444.", "..3.."], K),
    ], edge=rgb("#231d12"))

    twig = {str(k): DEAD[k] for k in range(6)}
    plant("twigs", [(9, 15, ["4..........", ".43....4...", "...3..3....", "....443....", "...3...344.", ".43.......3"], twig),
                    (17, 24, ["..5...", "543...", "...345"], twig)], edge=rgb("#171310"))


def main():
    for old in glob.glob(os.path.join(OUT, "*.png")):
        os.remove(old)
    make_pines()
    make_dead()
    make_brambles()
    make_boulders()
    make_buried()
    make_rot()
    make_fog()
    make_plants()
    print(f"wrote {len(glob.glob(os.path.join(OUT, '*.png')))} files to {OUT}")


if __name__ == "__main__":
    sys.exit(main())
