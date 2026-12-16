"""The five Rooms as joined areas: a wrapping fill atlas, a quarter-tile edge sheet, a sheet of sparse props and a tool icon each.

Run from anywhere: python3 rooms.py. It writes game/art/rooms/*.png; save-sources.sh turns them into the .aseprite masters.

Fill atlases are 144x144 (four by four 36 px tiles) and wrap. Edge sheets are 144x72: four pieces in a row (side edge, top or
bottom edge, outer corner, inner corner), each holding all four of its quarters, in two variants, as the terrain edge sheets do.
Prop sheets are a row of 36x36 cells.
"""
import math
import os
import sys

import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, os.path.join(HERE, "..", "..", "art-36", "generator"))
from px import T, Rng, grid, hexc, mix, value_noise  # noqa: E402

OUT = os.path.abspath(os.path.join(HERE, "..", "..", "..", "..", "game", "art", "rooms"))
ATLAS = 4 * T
OUTLINE = hexc("#17100f")

# How far in from an open side each Room's ground starts, in art pixels. WarrenView.Rooms.cs holds the same table.
INSET = {"pile": 4, "grub-pit": 6, "fungus-farm": 6, "brewery": 4, "sleeping-heap": 6}


def shade(a=90):
    return (20, 10, 8, a)


def blank(w, h):
    return np.zeros((h, w, 4), np.uint8)


def fill(w, h, c):
    a = blank(w, h)
    a[:, :] = c
    return a


def blend(dst, x, y, c):
    """One pixel of c over dst, wrapping."""
    h, w = dst.shape[:2]
    x, y = x % w, y % h
    if c[3] == 255:
        dst[y, x] = c
        return
    a = c[3] / 255
    d = dst[y, x].astype(float)
    rgb = np.array(c[:3]) * a + d[:3] * (1 - a)
    dst[y, x] = (*rgb.round().astype(np.uint8), max(int(d[3]), c[3]))


def paste(dst, src, x, y):
    """src over dst at (x, y), dropping what falls outside."""
    h, w = src.shape[:2]
    for j in range(h):
        for i in range(w):
            if src[j, i, 3] and 0 <= x + i < dst.shape[1] and 0 <= y + j < dst.shape[0]:
                blend(dst, x + i, y + j, tuple(int(v) for v in src[j, i]))


def cluster(dst, x, y, rows, legend):
    for j, r in enumerate(rows):
        for i, ch in enumerate(r):
            if ch in legend:
                blend(dst, x + i, y + j, legend[ch])


def rect(dst, x0, y0, x1, y1, c):
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            blend(dst, x, y, c)


def spread(rng, per_side, jitter):
    """Evenly spread points over a wrapping atlas: one per grid cell, jittered."""
    step = ATLAS / per_side
    for j in range(per_side):
        for i in range(per_side):
            yield (int((i + 0.5) * step + rng.f(-jitter, jitter)) % ATLAS,
                   int((j + 0.5) * step + rng.f(-jitter, jitter)) % ATLAS)


# ---------------------------------------------------------------------------------------------------------------- fills

def pile_fill():
    """A trodden yard: weathered duckboards laid on packed earth, with bare patches between them."""
    rng = Rng(41)
    earth = [hexc(c) for c in ("#6b4426", "#7a4f2c", "#855a33")]
    a = fill(ATLAS, ATLAS, earth[1])
    n = value_noise(ATLAS, ATLAS, 18, 4, 2)
    a[n < 0.40] = earth[0]
    a[n > 0.62] = earth[2]
    pebble = {"a": hexc("#a57a4c"), "b": hexc("#8b623a"), "s": hexc("#523019")}
    for x, y in spread(rng, 9, 6):
        cluster(a, x, y, rng.pick([["aa", "bs"], ["ab.", ".ss"], ["a", "s"]]), pebble)

    # Duckboards: rows of 12 px, three to a tile, each board narrower than its row so earth shows between. A row is a run
    # of boards and bare stretches that wraps.
    tones = [
        ("#a5774a", "#bd8d5a", "#86582f"),
        ("#98683f", "#ae7c4c", "#7a502c"),
        ("#ad8053", "#c69865", "#8e6038"),
    ]
    edge, cast = hexc("#4a2c18"), hexc("#5d3a21")
    for row in range(ATLAS // 12):
        y = row * 12
        x = rng.i(0, ATLAS - 1)
        end = x + ATLAS
        while x < end - 8:
            length = rng.i(22, 46)
            if end - x - length < 20:
                length = end - x
            if rng.f() < 0.30:
                x += min(length, rng.i(12, 26))
                continue
            base, light, dark = (hexc(c) for c in rng.pick(tones))
            lift = rng.pick([0, 0, 1])
            rect(a, x + 1, y + 2 + lift, x + length - 2, y + 8 + lift, base)
            rect(a, x + 1, y + 2 + lift, x + length - 3, y + 3 + lift, light)
            rect(a, x + 1, y + 8 + lift, x + length - 2, y + 8 + lift, dark)
            rect(a, x + 1, y + 9 + lift, x + length - 2, y + 9 + lift, edge)
            rect(a, x + 2, y + 10 + lift, x + length - 1, y + 10 + lift, cast)
            rect(a, x, y + 3 + lift, x, y + 8 + lift, edge)
            rect(a, x + length - 1, y + 2 + lift, x + length - 1, y + 9 + lift, edge)
            for _ in range(length // 18):
                gx = x + rng.i(5, max(6, length - 12))
                gy = y + rng.i(5, 6) + lift
                rect(a, gx, gy, gx + rng.i(3, 8), gy, dark)
            for nx in (x + 3, x + length - 5):
                cluster(a, nx, y + 5 + lift, ["nn"], {"n": hexc("#3a2416")})
            x += length
    return a


def grub_pit_fill():
    """A damp compost floor, olive and lumpy. Nothing here is pale or curled: it must never pass for a Grub."""
    rng = Rng(7)
    pal = [hexc(c) for c in ("#3d3114", "#4a3c19", "#55461e", "#625225")]
    a = fill(ATLAS, ATLAS, pal[1])
    n = value_noise(ATLAS, ATLAS, 24, 9, 2) * 0.6 + value_noise(ATLAS, ATLAS, 8, 10, 2) * 0.4
    a[n < 0.40] = pal[0]
    a[n > 0.57] = pal[2]
    a[n > 0.70] = pal[3]
    wet = {"a": hexc("#322710"), "b": hexc("#3d3114"), "g": hexc("#8a7a3c")}
    for x, y in spread(rng, 3, 14):
        cluster(a, x, y, rng.pick([
            ["...bbbbb...", ".bbaaaaabb.", "baaggaaaaab", "bbaaaaaaabb", "..bbbbbbb.."],
            ["..bbbb..", "baagaaab", "baaaaabb", ".bbbbb.."],
        ]), wet)
    clod = {"h": hexc("#7d6a30"), "m": hexc("#5e4d21"), "s": hexc("#2a2009")}
    for x, y in spread(rng, 8, 7):
        cluster(a, x, y, rng.pick([
            [".hh..", "hmmm.", "hmmms", ".sss."],
            [".hh.", "hmms", ".ss."],
            ["hm.", "mss"],
        ]), clod)
    twig = {"a": hexc("#8c6a2c"), "s": hexc("#2a2009")}
    for x, y in spread(rng, 5, 12):
        cluster(a, x, y, rng.pick([["aaaa..", "sssaaa", "...sss"], ["...aa", ".aass", "ass.."]]), twig)
    return a


def fungus_fill():
    """One bed of dark soil, ploughed in furrows that run the whole width of an area: three to a tile."""
    rng = Rng(19)
    crest, top, side, low, deep = (hexc(c) for c in ("#6e4742", "#4d2d2e", "#362026", "#27171d", "#180d12"))
    profile = [top, crest, top, top, side, side, low, deep, deep, low, side, side]
    a = blank(ATLAS, ATLAS)
    wob = value_noise(ATLAS, ATLAS, 18, 5, 1)
    for y in range(ATLAS):
        for x in range(ATLAS):
            # The furrow wanders one pixel, so it reads as turned earth and not as a ruled line.
            k = (y + (1 if wob[(y // 12) * 12, x] > 0.6 else 0)) % 12
            a[y, x] = profile[k]
    clod = {"h": hexc("#86594c"), "m": top, "s": deep}
    for row in range(ATLAS // 12):
        for i in range(6):
            x = i * 24 + rng.i(0, 17)
            cluster(a, x, row * 12 + rng.pick([0, 1, 2, 3]), rng.pick([["hh.", "mms", ".ss"], ["hm", "ss"], ["hhm", "mss"]]), clod)
        for i in range(3):
            x = i * 48 + rng.i(0, 40)
            rect(a, x, row * 12 + 8, x + rng.i(2, 6), row * 12 + 9, side)
    return a


def brewery_fill():
    """A boarded workshop floor in a deep stained red: boards running up and down, four to a tile."""
    rng = Rng(23)
    tones = [
        ("#6e2f22", "#80392a", "#5b251b"),
        ("#673022", "#773a29", "#54241a"),
        ("#76352a", "#8a4232", "#612a21"),
    ]
    seam = hexc("#34140f")
    a = fill(ATLAS, ATLAS, seam)
    for col in range(ATLAS // 9):
        x = col * 9
        y = rng.i(0, ATLAS - 1)
        end = y + ATLAS
        while y < end:
            length = rng.i(30, 64)
            if end - y - length < 24:
                length = end - y
            base, light, dark = (hexc(c) for c in rng.pick(tones))
            rect(a, x + 1, y + 1, x + 8, y + length - 1, base)
            rect(a, x + 1, y + 1, x + 2, y + length - 2, light)
            rect(a, x + 8, y + 1, x + 8, y + length - 1, dark)
            rect(a, x + 1, y, x + 8, y, seam)
            for _ in range(length // 18):
                gx, gy = x + rng.i(4, 6), y + rng.i(6, max(7, length - 12))
                rect(a, gx, gy, gx, gy + rng.i(3, 7), dark)
            for ny in (y + 3, y + length - 4):
                cluster(a, x + 4, ny, ["nn", ".h"], {"n": hexc("#2a100c"), "h": light})
            y += length
    ring = {"a": hexc("#4c2016", 150)}
    for x, y in spread(rng, 2, 24):
        cluster(a, x, y, ["..aaaaa..", ".a.....a.", "a.......a", "a.......a", "a.......a", ".a.....a.", "..aaa.a.."], ring)
    return a


def heap_fill():
    """A nest of straw: short crossing stalks in clumps over a shaded bed."""
    rng = Rng(31)
    a = fill(ATLAS, ATLAS, hexc("#a87a2e"))
    n = value_noise(ATLAS, ATLAS, 18, 3, 2)
    a[n < 0.42] = hexc("#8f6428")
    a[n > 0.60] = hexc("#b98a36")
    strands = [("#d9a640", "#8a5f26"), ("#e2b13c", "#8a5f26"), ("#d19d5d", "#784e25"), ("#eec578", "#976b29")]
    for k, (x, y) in enumerate(spread(rng, 18, 4)):
        light, under = (hexc(c) for c in strands[3 if rng.f() < 0.12 else k % 3])
        dx, dy = rng.pick([(1, 0), (1, 1), (1, -1), (2, 1), (2, -1), (1, 0)])
        length = rng.i(5, 9)
        for i in range(length):
            px = x + (i * dx) // max(1, abs(dx)) if abs(dx) == 1 else x + i
            py = y + (i * dy) // 2 if abs(dx) == 2 else y + i * dy
            blend(a, px, py, light)
            blend(a, px, py + 1, under)
    return a


# ---------------------------------------------------------------------------------------------------------------- edges

def corner_depth(u, v, m, r):
    """Depth into the area at (u, v) from an outer corner rounded to radius r, m pixels in from the tile's sides."""
    cu, cv = u - m + 0.5, v - m + 0.5
    if cu < r and cv < r:
        d = r - math.hypot(r - cu, r - cv)
        return m + d - 0.5, ((r - cu) > (r - cv))
    return float(min(u, v)), u < v


def edge_sheet(paint, m, r, reach, caps=None):
    """
    paint(side, depth, t, variant) -> colour or None, where side is N, S, W or E (the open side), depth is pixels in from the
    tile's edge and t runs along it. caps(dst, piece, qx, qy, variant) adds posts and the like on top of a quarter.
    """
    sheet = blank(4 * T, 2 * T)
    for variant in range(2):
        for piece in range(4):
            cell = blank(T, T)
            for Y in range(T):
                for X in range(T):
                    qx, qy = X >= T // 2, Y >= T // 2
                    u, v = (T - 1 - X if qx else X), (T - 1 - Y if qy else Y)
                    sx, sy = ("E" if qx else "W"), ("S" if qy else "N")
                    if piece == 0:
                        side, d, t = sx, u, Y
                    elif piece == 1:
                        side, d, t = sy, v, X
                    elif piece == 2:
                        depth, is_x = corner_depth(u, v, m, r)
                        d = int(math.floor(depth + 0.5))
                        side, t = (sx, Y) if is_x else (sy, X)
                        if depth < m - 0.5:
                            continue
                    else:
                        if u > reach or v > reach:
                            continue
                        d = int(math.hypot(u, v))
                        side, t = (sy, X) if u <= v else (sx, Y)
                    if d > reach:
                        continue
                    c = paint(side, d, t, variant)
                    if c is not None:
                        cell[Y, X] = c
            if caps:
                for qy in (0, 1):
                    for qx in (0, 1):
                        layer = blank(T, T)
                        caps(layer, piece, qx, qy, variant)
                        h = T // 2
                        paste(cell, layer[qy * h:(qy + 1) * h, qx * h:(qx + 1) * h], qx * h, qy * h)
            sheet[variant * T:(variant + 1) * T, piece * T:(piece + 1) * T] = cell
    return sheet


def pile_edge():
    """Posts at every corner and tile end, a straw rope slung between them, and a trodden earth lip under it."""
    lip = hexc("#56351f")
    rope_hi, rope_lo, rope_dk = hexc("#eec578"), hexc("#b98a40"), hexc("#5c3a1a")

    def paint(side, d, t, variant):
        twist = (t // 2) % 2
        if d == 0:
            return None
        if d == 1:
            return OUTLINE
        if d == 2:
            return rope_hi if twist else rope_lo
        if d == 3:
            return rope_lo if twist else rope_dk
        if d == 4:
            return OUTLINE
        if d == 5:
            return lip
        if d == 6:
            return shade(70)
        return None

    post = grid([
        ".oooooo.",
        "oHHHHhho",
        "oHhhhhmo",
        "ohhhhmmo",
        "ommmmdmo",
        "odmdmddo",
        "oddddddo",
        ".oooooo.",
    ], {"o": OUTLINE, "H": hexc("#dea367"), "h": hexc("#cd8d51"), "m": hexc("#975e33"), "d": hexc("#673b24")})
    half = post[:, :4], post[:, 4:]

    def caps(a, piece, qx, qy, variant):
        right = T - 8
        bottom = T - 8
        if piece == 2:
            paste(a, post, right if qx else 0, bottom if qy else 0)
        elif piece == 1:
            # Half a post at each tile end, so two tiles make one.
            y = bottom if qy else 0
            paste(a, half[0] if qx else half[1], T - 4 if qx else 0, y)
        elif piece == 0:
            x = right if qx else 0
            paste(a, post[:4] if qy else post[4:], x, T - 4 if qy else 0)

    return edge_sheet(paint, 1, 7, 8, caps)


def pit_edge():
    """A ring of fieldstones. The wall of the pit shows under the far stones, so the floor reads sunken."""
    top = [("#b8aea4", "#97857e", "#6a5e5c"), ("#aea59d", "#897f7d", "#5f5450"), ("#c4bab0", "#a2928a", "#74686a")]
    front = hexc("#4e474b")
    wall, wall_dk = hexc("#3a2818"), hexc("#261a10")

    def stone(side, k, t, variant):
        """Pixel k (0 outermost .. 6 innermost) of the stone band."""
        i, s = divmod(t, 12)
        tone = top[(i * 2 + variant + (1 if side in "SE" else 0)) % 3]
        hi, mid, lo = (hexc(c) for c in tone)
        # Stones are rounded off where they meet: a dark joint with clipped corners.
        if s == 11 or (s in (10, 0) and k in (0, 6)):
            return OUTLINE
        if k == 0 or s == 0:
            return hi if side in "NW" else mid
        if k >= 5 or s >= 9:
            return lo
        if k <= 2 and s <= 6:
            return hi
        return mid

    def paint(side, d, t, variant):
        if d == 0:
            return None
        if side == "N":
            if d == 1:
                return OUTLINE
            if d <= 7:
                return stone(side, d - 2 + (d > 6), t, variant)
            if d == 8:
                return OUTLINE
            if d <= 10:
                return wall if (t + variant * 5) % 9 not in (0,) else wall_dk
            if d <= 12:
                return wall_dk
            if d <= 14:
                return shade(110)
            return shade(55) if d <= 16 else None
        if side == "S":
            # Seen from the front: the outer face of the near stones, then their tops.
            if d == 1:
                return OUTLINE
            if d <= 3:
                s = t % 12
                return OUTLINE if s == 11 else front
            if d <= 8:
                return stone(side, 8 - d + 1, t, variant)
            return OUTLINE if d == 9 else None
        if d == 1:
            return OUTLINE
        if d <= 7:
            return stone(side, d - 2 + (d > 6), t, variant)
        if d == 8:
            return OUTLINE
        if side == "W":
            if d <= 10:
                return wall
            return shade(110) if d <= 12 else shade(55) if d == 13 else None
        if d == 9:
            return wall_dk
        return shade(60) if d <= 11 else None

    return edge_sheet(paint, 1, 12, 17)


def farm_edge():
    """Pale peeled logs laid round the bed, one to a tile, with a sawn post end at every corner."""
    hi, light, mid, dark, under = (hexc(c) for c in ("#e8b877", "#cd8d51", "#ae6f3b", "#814c2d", "#5a3420"))

    def paint(side, d, t, variant):
        if d == 0:
            return None
        if d == 1 or d == 8:
            return OUTLINE
        if d > 8:
            if side in "NW":
                return shade(120) if d <= 10 else shade(60) if d <= 12 else None
            return shade(70) if d == 9 else None
        # A round log: lit along its upper or left shoulder, whichever way it lies.
        k = d - 2 if side in "NW" else 7 - d
        band = [light, hi, light, mid, dark, under][k]
        if t in (0, 35):
            return OUTLINE
        if t in (1, 34):
            return dark if k < 4 else under
        if variant == 1 and 13 <= t <= 15 and k in (2, 3):
            return under if (t, k) == (14, 2) else dark
        if (t + variant * 7) % 17 in (5, 6, 7) and k == 3:
            return dark
        return band

    end = grid([
        "..oooooo..",
        ".oEEEEeeo.",
        "oEErrrreeo",
        "oEreeeereo",
        "oEreddereo",
        "oereeeerko",
        "oeerrrrkko",
        "okbbbbbbko",
        ".okkkkkko.",
        "..oooooo..",
    ], {"o": OUTLINE, "E": hexc("#f2cd8c"), "e": hexc("#dea367"), "r": hexc("#ae6f3b"), "d": hexc("#814c2d"),
        "b": hexc("#814c2d"), "k": hexc("#5a3420")})

    def caps(a, piece, qx, qy, variant):
        if piece == 2:
            paste(a, end, T - 10 if qx else 0, T - 10 if qy else 0)

    return edge_sheet(paint, 1, 4, 13, caps)


def brewery_edge():
    """A heavy dark beam round the boards, strapped with iron."""
    hi, mid, low, front = (hexc(c) for c in ("#8a5838", "#5e3a26", "#432819", "#2e1b12"))
    iron_hi, iron = hexc("#aea59d"), hexc("#4e474b")

    def paint(side, d, t, variant):
        if d == 0:
            return None
        if d == 1 or d == 7:
            return OUTLINE
        if d > 7:
            if side in "NW":
                return shade(100) if d <= 9 else None
            return None
        if side == "N":
            c = [hi, hi, mid, low, front][d - 2]
        elif side == "S":
            c = [front, front, low, mid, hi][d - 2]
        elif side == "W":
            c = [hi, mid, mid, low, low][d - 2]
        else:
            c = [low, low, mid, mid, hi][d - 2]
        # An iron strap across the beam, twice to a tile, with a rivet on it.
        s = (t + 9) % 18
        if s in (0, 5):
            return OUTLINE
        if 1 <= s <= 4:
            if s in (2, 3) and d in (3, 4):
                return iron_hi
            return iron
        if (t * 3 + variant * 11) % 23 < 2 and d == 4:
            return low
        return c

    return edge_sheet(paint, 1, 6, 10)


def straw_strip(seed, lit):
    """A 36 px length of the nest's rim, depth 0 (outside) to 12: crossing stalks, the ends poking out unevenly. It wraps."""
    rng = Rng(seed)
    a = blank(T, 16)
    tones = (["#f8e0a0", "#eec578", "#e2b13c", "#b98a34"] if lit else ["#eec578", "#e2b13c", "#c79a3a", "#a87a2e"])
    hi, gold, mid, low = (hexc(c) for c in tones)
    dark = hexc("#784e25")
    # The packed body of the rim.
    for t in range(T):
        for d in range(5, 11):
            a[d, t] = mid if d < 8 else low if d < 10 else dark
    # Stalks laid over it, then the loose ends.
    for i in range(22):
        t = (i * T) // 22 + rng.i(-1, 1)
        d = rng.i(5, 8)
        slope = rng.pick([1, 1, -1, -1, 2])
        light = rng.pick([gold, gold, hi, mid])
        for k in range(rng.i(3, 6)):
            y = d - k // 2 if slope == 2 else d - (k * slope) // 2
            if 3 <= y <= 10:
                a[y, (t + k) % T] = light
                if y + 1 <= 10:
                    a[y + 1, (t + k) % T] = low
    t = 1
    while t < T - 1:
        length = rng.i(1, 4)
        lean = rng.pick([-1, 0, 1])
        light = rng.pick([gold, hi, mid])
        for k in range(length):
            a[4 - k, (t + (k * lean) // 2) % T] = light
        t += rng.i(2, 4)
    # A keyline round everything that sticks out.
    outline = []
    for t in range(T):
        for d in range(11):
            if a[d, t, 3] == 0 and ((d < 15 and a[d + 1, t, 3]) or a[d, (t + 1) % T, 3] or a[d, (t - 1) % T, 3]) and d <= 6:
                outline.append((d, t))
    for d, t in outline:
        a[d, t] = OUTLINE
    a[11, :] = shade(100)
    a[12, :] = shade(50)
    return a


def heap_edge():
    """No kerb: a loose rim of straw with stalks poking out of it."""
    strips = {(variant, lit): straw_strip(5 + variant * 9 + (0 if lit else 1), lit) for variant in range(2) for lit in (True, False)}
    # Both variants of a strip end the same way, so any two tiles join.
    for lit in (True, False):
        strips[1, lit][:, :3] = strips[0, lit][:, :3]
        strips[1, lit][:, -3:] = strips[0, lit][:, -3:]

    def paint(side, d, t, variant):
        if d > 12:
            return None
        c = strips[variant, side in "NW"][d, t % T]
        return tuple(int(v) for v in c) if c[3] else None

    return edge_sheet(paint, 0, 11, 14)


# ---------------------------------------------------------------------------------------------------------------- props

INK = {
    "o": OUTLINE,
    # timber, light to dark
    "H": hexc("#dea367"), "h": hexc("#cd8d51"), "m": hexc("#ae6f3b"), "d": hexc("#814c2d"), "k": hexc("#673b24"), "K": hexc("#4c2b1c"),
    # iron and stone
    "A": hexc("#d8d0c6"), "a": hexc("#aea59d"), "i": hexc("#897f7d"), "I": hexc("#6a656e"), "n": hexc("#4e474b"), "N": hexc("#26242a"),
    # straw, parchment, gold
    "Y": hexc("#f8e0a0"), "y": hexc("#eec578"), "g": hexc("#e2b13c"), "G": hexc("#a87a2e"),
    # cloth
    "r": hexc("#e07a4a"), "R": hexc("#b8432e"), "Q": hexc("#7a2a20"), "b": hexc("#6fb0e0"), "B": hexc("#2f5f9a"), "V": hexc("#1d3550"),
    "v": hexc("#7c9638"), "F": hexc("#4d7228"), "E": hexc("#2c4f21"),
    "w": hexc("#efe4cf"), "W": hexc("#cdbfa4"), "u": hexc("#9c8a72"),
    # clay
    "C": hexc("#d8975a"), "c": hexc("#b06a38"), "j": hexc("#874d24"), "J": hexc("#553320"),
    # brew, foam, lantern
    "f": hexc("#f8e0a0"), "z": hexc("#c99159"), "Z": hexc("#6a3414"), "L": hexc("#fdfacf"), "l": hexc("#fbc22e"), "M": hexc("#ee8b1c"),
    "s": shade(105), "S": shade(60),
}


def prop(rows, x=None, y=None):
    """A 36x36 cell holding a character map, centred unless placed."""
    art = grid(rows, INK)
    h, w = art.shape[:2]
    cell = blank(T, T)
    paste(cell, art, (T - w) // 2 if x is None else x, (T - h) // 2 if y is None else y)
    return cell


CRATE = [
    ".oooooooooooooooo...",
    "oHHHHHHHHHHHHHHHho..",
    "oHhhhhhhhhhhhhhhmo..",
    "oooooooooooooooooo..",
    "odhoooooooooooohdo..",
    "odhommmmmmmmhhohdoS.",
    "odhommmmmmhhdoohdoss",
    "odhommmmhhddmmohdoss",
    "odhommhhddmmmmohdoss",
    "odhohhddmmmmmmohdoss",
    "odhoddkkkkkkkkohdoss",
    "odhoooooooooooohdoss",
    "okddddddddddddddkoss",
    "oKkkkkkkkkkkkkkkKoss",
    ".oooooooooooooooosss",
    "..sssssssssssssssss.",
]

SIGN = [
    "..oooooooooooooooooo..",
    ".oHHHHHHHHHHHHHHHHhho.",
    "oHhhhhhhhhhhhhhhhhhmmo",
    "ohhovhhhhhhhhhhhhvohmo",
    "ohhovFohhooooohhoFvohm",
    "ohhhoFFoovvvvvooFFohhm",
    "ohhhhooFFvFFFFFFoohhhm",
    "ohhhhhhoFooFFooFohhhhm",
    "ohhhhhhoFLoFFLoFohhhhm",
    "ohhhhhhoEFFEEFFEohhhhm",
    "ommmmmmmoEwEwEEommmmmd",
    "odddddddddoooooddddddk",
    ".oooooooooohmdooooooo.",
    ".........ohmdo........",
    ".........ohmdo........",
    ".........ohmdo........",
    "........sohmdoss......",
    ".......sssoooosssss...",
    "........sssssssss.....",
]

PAIL = [
    "....oooooooo......",
    "..oonnnnnnnnoo....",
    ".oniiiiiiiiiino...",
    ".oaNNNNNNNNNNao...",
    ".oaNNNNNNNNNNio...",
    ".ohaNNNNNNNNamo...",
    ".ohhaaaaaaaaddo...",
    ".oooooooooooooo...",
    "..ohhhmmmmdddoS...",
    "..oaaaiiiInnnoss..",
    "..ohhmmmmmddkoss..",
    "..ohhmmmmddkkoss..",
    "...oiiiInnnnosss..",
    "...ooooooooooss...",
    "....ssssssssss....",
]

SHOVEL = [
    ".............oooo.....",
    "............ohhhho....",
    "...........ohooohho...",
    "...........ohooomdo...",
    "............ohhhhdo...",
    "...........ohmooo.....",
    "..........ohmo........",
    ".........ohmo.........",
    "........ohmo..........",
    ".....oooomo...........",
    "....oAanNNo...........",
    "...oAAanNNNo..........",
    "..oAAaaanNNno.........",
    "..oAaaaaaannoS........",
    "..oaaaaaaiinos........",
    "..oaaaaaiiInoss.......",
    "...oaiiiIInosss.......",
    "..dkooooooooJJJkk.....",
    ".dkkJJkkJJJJkkJJJSS...",
    "..SSSSSSSSSSSSSSSS....",
]

BONES = [
    "..oo..........oo....",
    ".owwo........owwo...",
    "owwwwoo....ooWwwwo..",
    "owwwwwwo..owwwwWWo..",
    ".oooowwwoowwwoooo...",
    "......owwwwwo.......",
    ".......owwwWo.......",
    "......owwWwwwo......",
    ".ooooowWWooWwwooo...",
    "owwwwwWWo..oWwwwwo..",
    "owwWWWWo....ooWwWWo.",
    ".oWWooo.......oWWuo.",
    "..ooss.........oooSS",
    "...ssss.........sss.",
]

CAN = [
    "......oooooo........",
    ".....oAaaaio........",
    ".....oaoooio........",
    "..ooooooooooo.....oo",
    ".oAAaaaaaaiino...oAo",
    ".oaNNNNNNNNNIo..oaio",
    ".oAaaaaaaiiInno.oio.",
    ".oAaaaaaiiInnnooio..",
    ".oaaaaiiiInnniiino..",
    ".oaaiiiIInnnnooo....",
    ".oaiiIIInnnnnoss....",
    ".oiiIInnnnnNNoss....",
    "..oooooooooooss.....",
    "...sssssssssss......",
]

HOE = [
    ".oooooooo.....",
    "oAaaaaiiIo....",
    "oaiiiIInnoo...",
    "oioooooohmo...",
    "onoss..ohmo...",
    ".oss...ohmo...",
    "........ohmo..",
    "........ohmo..",
    "........ohmo..",
    ".........ohmo.",
    ".........ohmo.",
    ".........ohdo.",
    "..........ohdo",
    "..........oddo",
    "..........soos",
    ".........ssss.",
]

LANTERN = [
    "....oooo....",
    "...oIooIo...",
    "..oooooooo..",
    ".oaiiiiInno.",
    "..onnnnnno..",
    "..oMlLLlMo..",
    "..oMLLLLMo..",
    "..onnnnnno..",
    "..oMlLLlMo..",
    "..oMllllMo..",
    "..oMMMMMMo..",
    ".oaiiIInnNo.",
    ".oooooooooo.",
    "....okko....",
    "....okko....",
    "...sokkoss..",
    "..sssoossss.",
    "...ssssss...",
]

VAT = [
    ".........oooooooooo.........",
    "......ooohhhhhhhmmmooo......",
    "....oohhhooooooooooddmoo....",
    "...ohhoooZZZZZZZZZZooooko...",
    "..ohhoZZZZZjjjjZZZZZZZokko..",
    "..ohoZZZjjjjjfffjjZZZZZoko..",
    ".ohoZZjjfffjjjjffwwfjZZZoko.",
    ".ohoZZjffwfffjjjjffffjjZoko.",
    ".ohoZZZjfffjjfjjjjfjjZZZoko.",
    ".ohhoZZZjjjjfffjjjjjZZZokko.",
    ".ohhhoooZZZjjjjjZZZZoooddko.",
    ".ohmmhhhooooooooooooddkkdko.",
    ".oaAaaaiiiiiiIIIIIInnnnNNno.",
    ".onnnnnnnnnnnnnnNNNNNNNNNNo.",
    ".ohhmohhmmohmmdomddodkkokko.",
    ".ohhmohhmmohmmdomddodkkokko.",
    ".ohhmohhmmohmmdomddodkkokko.",
    ".ohhmohhmmohmmdomddodkkokkoS",
    ".oaAaaaiiiiiiIIIIIInnnnNNnos",
    ".onnnnnnnnnnnnnnNNNNNNNNNNos",
    ".ohhmohhmmohmooommdodkkokkos",
    ".ohhmohhmmohoAaaomdodkkokkos",
    "..ohmohhmmohooaoomdodkkoKoss",
    "..ookohhmmohmmaommdodkkooss.",
    "....ooooooooooaoooooooosss..",
    "........ssssssssssssssss....",
]

BARREL = [
    ".....oooooooo.....",
    "...oohhhhhhmmoo...",
    "..ohhmmmmmmmmddo..",
    "..ohmKKKKKKKKmdo..",
    "..ohhhmmmmmmdddo..",
    "..oooooooooooooo..",
    ".oAaaiiiiIInnnNNo.",
    ".ohhohmmommdodkko.",
    "ohhmohmmommdodkkko",
    "ohhmohmmommdodkkko",
    "ohhmohmmommdodkkkoS",
    ".oAaaiiiiIInnnNNoss",
    ".ohhohmmommdodkkoss",
    "..ohohmmommdodkoss.",
    "..ooooooooooooooss.",
    "...oiiiIInnnnNoss..",
    "....ooooooooooss...",
    ".....sssssssss.....",
]

BOTTLES = [
    "....oo....oo....oo.....",
    "...ozzo..ozzo..ozzo....",
    "...oJJo..oJJo..oJJo....",
    "..oCccjooCccjooCccjo...",
    "..oCccjooCccjooCccjo...",
    ".oooooooooooooooooooo..",
    ".oHHHHHHHHHHHHHHHHhho..",
    ".oooooooooooooooooooo..",
    ".ohhhhhmmmmmmmmmmmddo..",
    ".okkkkkkkkkkkkkkkkkKoS.",
    ".ohhhhmmmmmmmmmmmmddoss",
    ".oddddddddddddddddkkoss",
    ".oooooooooooooooooooss.",
    "..ssssssssssssssssss...",
]

SACK = [
    "........oooo...........",
    ".......oyYyyo..........",
    "........oggo....oooo...",
    "......ooGGGGoo.ohhhmo..",
    "....ooyyyyyygooohmmdo..",
    "...oYyyyyyygggGoohdoo..",
    "..oYyyyyyyygggGGohmo...",
    "..oYyyywwwwgggGGohmo...",
    ".oYyyywwwwwwggGGGohmo..",
    ".oYyyyywwwwgggGGGohmo..",
    ".oyyyyyyyggggGGGGoHHhdo",
    ".oyyyyggggggGGGGGohhmdo",
    "..oyggggggGGGGGGoohmddo",
    "...ooGGGGGGGGGoo.ooooos",
    ".....ooooooooosssssssss",
    "......ssssssssssss.....",
]

FLAT = [
    "....oooooooooooooooooooo....",
    "...owwwwwwwwwwwwwwwwwwwwo...",
    "..owwwwwwwwwwwwwwwwwwwWWuo..",
    "..oWWWWWWWWWWWWWWWWWWWWuuo..",
    "..ooooooooooooooooooooooooS.",
    ".ollllmmmmmmmmmmmmmmmmmmmdoS",
    ".olllmmmmmmmmmmmmmmmmmmmddos",
    ".oPPPPPPPPPPPPPPPPPPPPPPppos",
    ".oppppppppppppppppppppppppos",
    "ollmmmmmmmmmmmdmmmmmmmmmmdos",
    "olmmmmmmmmmmmdmmmmmmmmmmmdos",
    "olmmmmmmmmmmdmmmmmmmmmmmmdds",
    "oPPPPPPPPPPPPPPPPPPPPPPPPpps",
    "opppppppppppppppppppppppppps",
    "olmmmmmmmmdmmmmmmmmmmmmmmddo",
    "olmmmmmmmdmmmmmmmmmmmmmmdddo",
    ".odmmmmmdmmmmmmmmmmmdmmddddo",
    ".oddddddmmmmddddddddddddddos",
    "..ooooooodddooooooooooooooss",
    "...ssssssooosssssssssssssss.",
]

CRUMPLED = [
    "..oooooo....................",
    ".ollllllooooo...............",
    ".olmmmmmllllloooooooo.......",
    ".olmmmmmmmmmllllllllloooo...",
    "..olmmmmmmmmmmmmmmmmmllllo..",
    "..olPPPPmmmmmmmmmmmmmmmmmdo.",
    "..olppppPPPPPPmmmmmmmmmmmdo.",
    "...olmmmppppppPPPPPmmmmmmddo",
    "...olmmmmdmmmmpppppPPPPPPddo",
    "...olmmmdmmmmmmmmmmppppppdos",
    "..olmmmdmmmmmllllmmmmmmmddos",
    "..olmmdmmmmllmmmmddmmmmmddos",
    "..olmmmmmmlmmmmmmmmdmmmddoss",
    ".olPPPmmmlmmmmmmmmmmdmmddos.",
    ".olpppPPPmmmmmmmmmmmmmmddos.",
    ".odmmmpppPPPPmmmmmmmmmdddos.",
    "..odddmmmppppPPPPPmmddddoss.",
    "...oooddddmmmppppPPPPddoss..",
    "......oooodddddddpppdoosss..",
    "..........oooooooooooossss..",
    "..............ssssssssss....",
]


def cloth(rows, main, light, dark, stripe, stripe_lo, x=4, y=8, flip=False):
    legend = dict(INK)
    legend.update({"l": INK[light], "m": INK[main], "d": INK[dark], "P": INK[stripe], "p": INK[stripe_lo]})
    art = grid([r[::-1] for r in rows] if flip else rows, legend)
    cell = blank(T, T)
    paste(cell, art, x, y)
    return cell


PILLOW = [
    "...ooooooooooo....",
    "..owwwwwwwwwwWo...",
    ".owwwwwwwwwwwWWo..",
    "owwwwwwwwwwWWWWuo.",
    ".owwwWWWWWWWWWuos.",
    ".oWWWWWWWWWWuuoss.",
    "owuWWWuuuuuuuuuoss",
    "ooouuuuuuuuuuooos.",
    "....ooooooooosss..",
    ".....sssssssss....",
]

PILLOWS = [
    "..ooooooooooooo...........",
    ".orrrrrrrrrrrrRo..........",
    "orrrrrrrrrrrrRRRo.........",
    "orrrrrrrrrrrRRRQo.........",
    "orrrrRRRRRRRRRRQo.........",
    "orrRRRRRRRRRQQQQo.........",
    ".oRRQQQQQQQQQQQooooooo....",
    "oRQooooooooooowwwwwwwWoo..",
    ".oo.........owwwwwwwwwWWo.",
    "............owwwwwwwwWWWuo",
    "............owwwWWWWWWWuuo",
    "............oWWWWWWWWuuuuos",
    "............oWWuuuuuuuuuoss",
    "............oWuooooooooooss",
    ".............oo..ssssssss..",
]


def sheets():
    return {
        "pile": [prop(CRATE, 12, 14), prop(SIGN, 7, 9)],
        "grub-pit": [prop(PAIL, 11, 13), prop(SHOVEL, 9, 8), prop(BONES, 8, 11)],
        "fungus-farm": [prop(CAN, 9, 13), prop(HOE, 11, 10), prop(LANTERN, 13, 8)],
        "brewery": [prop(VAT, 4, 4), prop(BARREL, 9, 8), prop(BOTTLES, 6, 11), prop(SACK, 7, 10)],
        "sleeping-heap": [
            cloth(FLAT, "R", "r", "Q", "g", "G", 4, 8),
            cloth(CRUMPLED, "B", "b", "V", "W", "u", 5, 10),
            cloth(FLAT, "F", "v", "E", "y", "G", 4, 8, flip=True),
            prop(PILLOW, 7, 12),
            cloth(CRUMPLED, "R", "r", "Q", "g", "G", 5, 9, flip=True),
            prop(PILLOWS, 5, 11),
        ],
    }


# ---------------------------------------------------------------------------------------------------------------- icons

def icon(name, fills, edges, props):
    """One tile of the Room as the map draws a lone tile, with the prop that says what it is for."""
    inset = INSET[name]
    cell = blank(T, T)
    cell[inset:T - inset, inset:T - inset] = fills[name][inset:T - inset, inset:T - inset]
    paste(cell, edges[name][0:T, 2 * T:3 * T], 0, 0)
    shift = {"pile": (-4, -5), "brewery": (0, 1), "sleeping-heap": (0, -1)}.get(name)
    if shift:
        paste(cell, props[name][0], *shift)
    return cell


def save(a, name):
    Image.fromarray(a, "RGBA").save(os.path.join(OUT, name + ".png"))


def main():
    fills = {"pile": pile_fill(), "grub-pit": grub_pit_fill(), "fungus-farm": fungus_fill(), "brewery": brewery_fill(),
             "sleeping-heap": heap_fill()}
    edges = {"pile": pile_edge(), "grub-pit": pit_edge(), "fungus-farm": farm_edge(), "brewery": brewery_edge(),
             "sleeping-heap": heap_edge()}
    props = sheets()
    for name in fills:
        save(fills[name], name + "-fill")
        save(edges[name], name + "-edge")
        save(np.concatenate(props[name], axis=1), name + "-props")
        save(icon(name, fills, edges, props), name)
    print("ok")


if __name__ == "__main__":
    main()
