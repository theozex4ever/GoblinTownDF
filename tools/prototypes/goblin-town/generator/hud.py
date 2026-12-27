"""The HUD art: timber, cloth, iron and parchment pieces, and small icons.

    python3 tools/prototypes/goblin-town/generator/hud.py [--sheet <png>]

Writes game/art/ui/*.png. The editable sources under ../sources/ui/ are made from those with Aseprite (see game/art/ui/README.md).
The pieces are drawn at half size and saved doubled, so one of their pixels is two of the screen's; the icons are saved as drawn.
Colours of the words and of the flat boxes are in game/scripts/UiTheme.cs. Every piece draws its wear from its own seed, so a change
to one leaves the others alone.
"""
import pathlib
import random
import sys

import numpy as np
from PIL import Image, ImageDraw

ROOT = pathlib.Path(__file__).resolve().parents[4]
OUT = ROOT / "game" / "art" / "ui"


def rgba(c, a=255):
    c = c.lstrip("#")
    return (int(c[0:2], 16), int(c[2:4], 16), int(c[4:6], 16), a)


def ramp(*colours):
    """Five steps of one material, dark to light."""
    return [rgba(c) for c in colours]


CLEAR = (0, 0, 0, 0)
INK = rgba("0e0b09")                                # every outline
WOOD = ramp("241810", "35241a", "463022", "57402c", "6b5039")
IRON = ramp("151517", "232326", "35353a", "4c4c52", "6e6e74")
PAPER = ramp("5b4a30", "8f7a52", "b39c6e", "cbb688", "dccaa0")
CLOTH = ramp("1d0f0e", "3a1917", "55231d", "6f3026", "8a4030")
EARTH = ramp("1c130d", "2b1e15", "3b2a1d", "4c3827", "5e4833")
STONE = ramp("121316", "1e2024", "2c2f34", "3e4249", "565b63")
GRASS = ramp("2a321f", "39432a", "4b5634")
AMBER, AMBER_DIM, AMBER_FACE = rgba("d59a3a"), rgba("8a5a1c"), rgba("4a3518")


# --- the pieces, at half size --------------------------------------------------------------------------------------------


def blank(w, h):
    img = Image.new("RGBA", (w, h), CLEAR)
    return img, ImageDraw.Draw(img)


def planks(img, box, rng, board=9):
    """Boards laid lengthwise, each with its own tone, a lit top edge and a dark joint, and the odd knot or split."""
    px = img.load()
    x0, y0, x1, y1 = box
    y = y0
    while y <= y1:
        bottom = min(y1, y + board - 1)
        base = rng.choice([1, 2, 2, 3])
        for yy in range(y, bottom + 1):
            left, tone = 0, base
            for x in range(x0, x1 + 1):
                if left == 0:
                    tone, left = base + rng.choice([-1, 0, 0, 0, 0, 1]), rng.randint(5, 22)
                left -= 1
                step = min(4, base + 1) if yy == y else 0 if yy == bottom else tone
                px[x, yy] = WOOD[max(0, min(4, step))]
        for _ in range((x1 - x0) // 40 + 1):
            x, yy = rng.randint(x0 + 3, x1 - 6), min(bottom, rng.randint(y + 2, max(y + 2, bottom - 2)))
            for i in range(rng.randint(2, 6)):
                if x + i < x1:
                    px[x + i, yy] = WOOD[0]
        y = bottom + 1


def edge(draw, box, tones):
    """An inked border with the light on its top and left."""
    x0, y0, x1, y1 = box
    draw.rectangle(box, outline=INK)
    draw.line((x0 + 1, y0 + 1, x1 - 1, y0 + 1), fill=tones[4])
    draw.line((x0 + 1, y0 + 1, x0 + 1, y1 - 1), fill=tones[3])
    draw.line((x0 + 1, y1 - 1, x1 - 1, y1 - 1), fill=tones[0])
    draw.line((x1 - 1, y0 + 1, x1 - 1, y1 - 1), fill=tones[1])


def rivet(draw, x, y):
    draw.rectangle((x - 1, y - 1, x + 1, y + 1), fill=IRON[2])
    draw.point((x - 1, y - 1), fill=IRON[4])
    draw.point((x + 1, y + 1), fill=IRON[0])


def corners(draw, w, h, x=3, y=4):
    for at in ((x, y), (w - 1 - x, y), (x, h - 1 - y), (w - 1 - x, h - 1 - y)):
        rivet(draw, *at)


def strap(draw, x, y0, y1, width):
    draw.rectangle((x, y0, x + width - 1, y1), fill=IRON[1], outline=INK)
    draw.line((x + 1, y0 + 1, x + 1, y1 - 1), fill=IRON[3])
    rivet(draw, x + width // 2, y0 + 4)
    rivet(draw, x + width // 2, y1 - 4)


def banner():
    """The horde's cloth on its pole: torn along the bottom. The middle of it repeats, so it hangs as long as it needs to."""
    rng = random.Random(4)
    w, h = 62, 74
    img, draw = blank(w, h)
    px = img.load()
    folds = [2, 2, 3, 3, 2, 1, 1, 2]
    for y in range(4, h):
        for x in range(3, w - 3):
            worn = (rng.random() < 0.04) - (rng.random() < 0.08)
            px[x, y] = CLOTH[max(0, min(4, folds[(x // 4) % 8] + worn))]
    for x in (3, w - 4):
        draw.line((x, 4, x, h - 9), fill=INK)
    for x in (6, w - 7):
        draw.line((x, 6, x, h - 11), fill=rgba("8a6a34"))
    for x in range(3, w - 3):
        cut = 6 - abs(x - w // 2) * 6 // (w // 2)
        for y in range(h - 1 - cut - rng.randint(0, 1), h):
            px[x, y] = CLEAR
    planks(img, (0, 0, w - 1, 4), rng, 5)
    edge(draw, (0, 0, w - 1, 5), WOOD)
    return img


def chain(draw, x, y0, y1):
    for y in range(y0, y1):
        draw.point((x + y % 2, y), fill=IRON[4 if y % 2 else 2])
        draw.point((x + 1 - y % 2, y), fill=INK)


def link():
    """Two links of chain, to repeat."""
    img, draw = blank(2, 4)
    chain(draw, 0, 0, 4)
    return img


def store():
    """A tag on two chains, for one material."""
    rng = random.Random(9)
    w, h = 38, 34
    img, draw = blank(w, h)
    for x in (8, w - 9):
        chain(draw, x, 0, 9)
    planks(img, (0, 8, w - 1, h - 1), rng, 13)
    edge(draw, (0, 8, w - 1, h - 1), WOOD)
    for x in (8, w - 9):
        rivet(draw, x, 11)
    return img


def board(w, h, seed, course):
    """A board with a rivet in each corner."""
    img, draw = blank(w, h)
    planks(img, (0, 0, w - 1, h - 1), random.Random(seed), course)
    edge(draw, (0, 0, w - 1, h - 1), WOOD)
    corners(draw, w, h)
    return img


def iron():
    """A plain iron plate."""
    rng = random.Random(21)
    w, h = 104, 44
    img, draw = blank(w, h)
    px = img.load()
    for y in range(h):
        for x in range(w):
            worn = rng.random()
            px[x, y] = IRON[max(0, (2 if y < h * 0.55 else 1) + (worn < 0.05) - (0.05 <= worn < 0.10))]
    for _ in range(14):
        x, y = rng.randint(3, w - 14), rng.randint(3, h - 4)
        draw.line((x, y, x + rng.randint(3, 9), y), fill=IRON[3])
    edge(draw, (0, 0, w - 1, h - 1), IRON)
    corners(draw, w, h, 4, 4)
    return img


def belt():
    """The timber the Tools hang on, with straps at its ends and between its groups. Its foot runs off the screen."""
    rng = random.Random(3)
    w, h = 316, 43
    img, draw = blank(w, h)
    planks(img, (4, 5, w - 5, h - 1), rng, 10)
    edge(draw, (4, 5, w - 5, h + 1), WOOD)
    for x in (0, w - 9):
        strap(draw, x, 1, h + 1, 9)
    for x in (86, 262):
        strap(draw, x, 3, h, 6)
    return img


def slot(rim, face, lit=False):
    """A square iron socket."""
    img, draw = blank(32, 32)
    draw.rectangle((0, 0, 31, 31), fill=INK)
    draw.rectangle((1, 1, 30, 30), fill=IRON[1])
    draw.rectangle((2, 2, 29, 29), fill=rim)
    draw.rectangle((4, 4, 27, 27), fill=face)
    draw.line((2, 2, 29, 2), fill=IRON[4])
    draw.line((2, 2, 2, 29), fill=IRON[4])
    draw.line((4, 4, 27, 4), fill=INK)
    draw.line((4, 4, 4, 27), fill=INK)
    if lit:
        draw.rectangle((1, 1, 30, 30), outline=AMBER)
        draw.rectangle((2, 2, 29, 29), outline=AMBER_DIM)
    for at in ((3, 3), (28, 3), (3, 28), (28, 28)):
        draw.point(at, fill=IRON[4])
    return img


def tag():
    """A bone tag with a key's letter on it."""
    img, draw = blank(9, 10)
    draw.rectangle((0, 1, 8, 9), fill=PAPER[3], outline=INK)
    draw.line((1, 2, 7, 2), fill=PAPER[4])
    draw.line((1, 8, 7, 8), fill=PAPER[1])
    return img


def note():
    """Parchment, chewed along every edge."""
    rng = random.Random(5)
    w, h = 96, 40
    img, _ = blank(w, h)
    px = img.load()
    for y in range(h):
        for x in range(w):
            tone = 2 if x < 3 or y < 3 or x > w - 4 or y > h - 4 else 3
            tone -= rng.random() < 0.05
            px[x, y] = PAPER[4 if rng.random() < 0.03 else tone]
    for along, across, at in ((w, h, lambda i, d: (i, d)), (w, h, lambda i, d: (i, h - 1 - d)),
                              (h, w, lambda i, d: (d, i)), (h, w, lambda i, d: (w - 1 - d, i))):
        depth = 0
        for i in range(along):
            depth = max(0, min(2, depth + rng.choice([-1, 0, 0, 1])))
            for d in range(depth):
                px[at(i, d)] = CLEAR
            if px[at(i, depth)][3]:
                px[at(i, depth)] = INK
    return img


def stratum(tones, seed, top=False):
    """One level of the shaft, with its ladder; the topmost has the turf on it."""
    rng = random.Random(seed)
    w, h = 44, 38
    img, draw = blank(w, h)
    px = img.load()
    for y in range(h):
        for x in range(w):
            worn = rng.random()
            px[x, y] = tones[1 if worn < 0.10 else 3 if worn < 0.16 else 2]
    for _ in range(9):
        x, y, l = rng.randint(1, w - 7), rng.randint(8 if top else 1, h - 5), rng.randint(2, 5)
        draw.rectangle((x, y, x + l, y + rng.randint(1, 3)), fill=tones[1])
        draw.line((x, y, x + l - 1, y), fill=tones[3])
    start = 12 if top else 0
    if top:
        for x in range(w):
            blade = rng.randint(3, 6)
            for y in range(12):
                px[x, y] = CLEAR if y < 12 - blade else rng.choice(GRASS)
    draw.rectangle((16, start, 27, h), fill=rgba("0c0a08"))
    draw.line((15, start, 15, h), fill=WOOD[3])
    draw.line((28, start, 28, h), fill=WOOD[2])
    for y in range(start + 2, h, 5):
        draw.line((17, y, 26, y), fill=WOOD[3])
        draw.line((17, y + 1, 26, y + 1), fill=WOOD[0])
    return img


def lantern():
    img, draw = blank(11, 15)
    draw.rectangle((3, 0, 7, 1), fill=IRON[3])
    draw.rectangle((1, 3, 9, 13), fill=INK)
    draw.rectangle((2, 4, 8, 12), fill=rgba("e0a23c"))
    draw.rectangle((4, 6, 6, 11), fill=rgba("ffe39a"))
    draw.rectangle((1, 2, 9, 3), fill=IRON[2])
    draw.rectangle((1, 13, 9, 14), fill=IRON[2])
    return img


def pieces():
    return {
        "banner": banner(), "store": store(), "sign": board(208, 24, 2, 12), "chain": link(), "board": board(169, 118, 11, 11),
        "iron": iron(), "belt": belt(), "slot": slot(IRON[2], IRON[0]), "slot-hover": slot(IRON[3], IRON[1]),
        "slot-on": slot(IRON[3], AMBER_FACE, lit=True), "tag": tag(), "note": note(),
        "shaft-surface": stratum(EARTH, 1, top=True), "shaft-dirt": stratum(EARTH, 2), "shaft-stone": stratum(STONE, 3), "lantern": lantern(),
    }


# --- icons --------------------------------------------------------------------------------------------------------------


def stamp(img, x, y, rows, key):
    """Paints a character map onto img; '.' leaves the pixel alone."""
    for j, row in enumerate(rows):
        for i, ch in enumerate(row):
            if ch != "." and 0 <= y + j < img.shape[0] and 0 <= x + i < img.shape[1]:
                img[y + j, x + i] = rgba(key[ch])


K = "#0a0807"

ICONS = {
    # 18 px, shown at 18: a pick with a steel head swept across a timber haft.
    "pickaxe": ({"k": K, "a": "#d9d3c8", "b": "#aea59d", "c": "#6a656e", "t": "#dea367", "u": "#ae6f3b", "v": "#673b24"}, [
        "..................",
        "....kkkkkkk.......",
        "..kkaaaaaabkk.....",
        ".kabbbbbbbbbbk....",
        "..kkkkkccbbbbbk...",
        ".......kkcbbbck...",
        "........ktucbbbk..",
        ".......ktuvkcbbk..",
        "......ktuvk.kcbk..",
        ".....ktuvk...kbk..",
        "....ktuvk....kbk..",
        "...ktuvk.....kck..",
        "..ktuvk.......k...",
        ".ktuvk............",
        ".kuvk.............",
        "..kk..............",
        "..................",
        "..................",
    ]),
    # A stone flight going down into the dark, seen from above, lit from the top left.
    "stairs": ({"k": K, "a": "#d6ccc0", "b": "#b8aea4", "c": "#97857e", "d": "#786e6f", "e": "#5f5854", "f": "#4c473d",
                "g": "#36342a", "h": "#1d1d18", "o": "#fbc22e"}, [
        "..................",
        ".kkkkkkkkkkkkkkkk.",
        ".kaaaaaaaaaaaaaak.",
        ".kbbbbbbbbbbbbbbk.",
        ".keeeeeeeeeeeeeek.",
        ".khcccccccccccchk.",
        ".khccccccccccccck.",
        ".khffffffffffffhk.",
        ".khhdddddddddddhk.",
        ".khhddddddddddhhk.",
        ".khhggggggggggghk.",
        ".khhheeeeeeeehhhk.",
        ".khhhffffffffhhhk.",
        ".khhhhhhhhhhhhhhk.",
        ".khhhhhoohhhhhhhk.",
        ".khhhhhhhhhhhhhhk.",
        ".kkkkkkkkkkkkkkkk.",
        "..................",
    ]),
    "pause": ({"k": K, "a": "#fdfacf", "b": "#eec578"}, [
        "kkkkk..kkkkk",
        "kaaak..kaaak",
        "kaabk..kaabk",
        "kaabk..kaabk",
        "kaabk..kaabk",
        "kaabk..kaabk",
        "kaabk..kaabk",
        "kaabk..kaabk",
        "kaabk..kaabk",
        "kbbbk..kbbbk",
        "kkkkk..kkkkk",
    ]),
    "speed-1": ({"k": K, "a": "#fdfacf", "b": "#eec578"}, [
        "kk......",
        "kakk....",
        "kaaakk..",
        "kaaaaak.",
        "kaaaaaak",
        "kaaaaaak",
        "kaaaaak.",
        "kbbbkk..",
        "kbkk....",
        "kk......",
        "........",
    ]),
    "up": ({"k": K, "a": "#fdfacf", "b": "#eec578"}, [
        ".....kk.....",
        "....kaak....",
        "...kaaaak...",
        "..kaaaaaak..",
        ".kaaaaaaaak.",
        "kkkkaaaakkkk",
        "...kaabbk...",
        "...kbbbbk...",
        "...kkkkkk...",
    ]),
    "down": ({"k": K, "a": "#fdfacf", "b": "#eec578"}, [
        "...kkkkkk...",
        "...kaaaak...",
        "...kaaabk...",
        "kkkkaaabkkkk",
        ".kaaaaabbbk.",
        "..kaaabbbk..",
        "...kaabbk...",
        "....kbbk....",
        ".....kk.....",
    ]),
    "overview": ({"k": K, "p": "#fdf0c4", "q": "#e3bd7c", "g": "#7c9638", "w": "#5aafd8", "r": "#e07a4a"}, [
        "kkkkk......kkkkk..",
        "kpppqkkkkkkpppqk..",
        "kpggpqqqqqqpprpk..",
        "kpgggqqqqqprrrpk..",
        "kppgggqqqwpprrpk..",
        "kpppggqqwwppprpk..",
        "kpwwppqqwpppgppk..",
        "kpwwwpqqpppgggpk..",
        "kppwppqqppggggpk..",
        "kpppppqqqqpggppk..",
        "kkkkkqqqqqqkkkkk..",
        ".....kkkkkk.......",
    ]),
    "hourglass": ({"k": K, "t": "#cd8d51", "u": "#814c2d", "g": "#a4d5e9", "s": "#f8d878", "S": "#e2b13c"}, [
        "kkkkkkkkkkkk",
        "ktttttttttuk",
        "kkkkkkkkkkkk",
        ".kggggggggk.",
        ".kgssssSSgk.",
        "..kgssSSgk..",
        "...kgsSgk...",
        "...kggsgk...",
        "..kgggsggk..",
        ".kgggsSgggk.",
        ".kgsSSSSSgk.",
        "kkkkkkkkkkkk",
        "ktttttttttuk",
        "kkkkkkkkkkkk",
    ]),
    "goblin": ({"k": K, "a": "#93a072", "b": "#68754a", "c": "#3f4a30", "e": "#d79a2b", "t": "#c9b98f", "m": "#2f1f0f"}, [
        "..................",
        "......kkkkkk......",
        ".....kaaaabbk.....",
        "kk..kaaaaaabbk..kk",
        "kakkkaaaaaabbkkkbk",
        "kaaakaabbbbbbkabbk",
        ".kbakeekbbkeekbbk.",
        "..kbkekkbbkkekbk..",
        "...kkaabaabbbkk...",
        "....kaabcbbbbk....",
        "....kbmmmmmmck....",
        ".....kmtmmtmk.....",
        ".....kbbbbbck.....",
        "......kkkkkk......",
        "..................",
        "..................",
    ]),
    "skull": ({"k": K, "a": "#e9e2d0", "b": "#b8aea4"}, [
        "....kkkkkkkk....",
        "..kkaaaaaaaakk..",
        ".kaaaaaaaaaaabk.",
        ".kaaaaaaaaaaabk.",
        "kaakkkaaaakkkabk",
        "kaakkkaaaakkkabk",
        "kaakkkaaaakkkabk",
        "kaaaaaakkaaaaabk",
        ".kaaaakkkkaaabk.",
        "..kkaaaaaaaakk..",
        "...kakakakakk...",
        "...kakakakakk...",
        "...kkkkkkkkkk...",
    ]),
}


def grade(img, keep=0.45, light=0.86):
    """One grade over every icon: most of the colour drained and the whole a shade darker."""
    rgb = img[:, :, :3].astype(float)
    grey = (rgb * (0.299, 0.587, 0.114)).sum(axis=2, keepdims=True)
    out = img.copy()
    out[:, :, :3] = np.clip((grey + (rgb - grey) * keep) * light, 0, 255).astype(np.uint8)
    return out


def icon(name):
    key, rows = ICONS[name]
    w = max(len(r) for r in rows)
    bad = [r for r in rows if len(r) != w]
    assert not bad, f"{name}: rows of uneven width {bad}"
    img = np.zeros((len(rows), w, 4), np.uint8)
    stamp(img, 0, 0, rows, key)
    return grade(img)


def repeated(name, count, step):
    one = icon(name)
    h, w = one.shape[:2]
    img = np.zeros((h, step * (count - 1) + w, 4), np.uint8)
    for i in range(count):
        part = img[:, i * step:i * step + w]
        img[:, i * step:i * step + w] = np.where(one[:, :, 3:] > 0, one, part)
    return img


def everything():
    out = {name: np.array(img.resize((img.width * 2, img.height * 2), Image.NEAREST)) for name, img in pieces().items()}
    for name in ICONS:
        out[f"icon-{name}"] = icon(name)
    out["icon-speed-2"] = repeated("speed-1", 2, 6)
    out["icon-speed-4"] = repeated("speed-1", 3, 6)
    return out


def sheet(art, path):
    """All of it on one page, for looking at."""
    scale, pad, width = 2, 6, 700
    x = y = pad
    row = 0
    places = []
    for name, img in art.items():
        h, w = img.shape[:2]
        if x + w + pad > width:
            x, y, row = pad, y + row + pad, 0
        places.append((name, img, x, y))
        x += w + pad
        row = max(row, h)
    canvas = Image.new("RGBA", (width, y + row + pad), IRON[1])
    for _, img, px, py in places:
        canvas.alpha_composite(Image.fromarray(img, "RGBA"), (px, py))
    canvas.resize((canvas.width * scale, canvas.height * scale), Image.NEAREST).save(path)


def main():
    art = everything()
    OUT.mkdir(parents=True, exist_ok=True)
    for name, img in art.items():
        Image.fromarray(img, "RGBA").save(OUT / f"{name}.png")
    if "--sheet" in sys.argv:
        sheet(art, sys.argv[sys.argv.index("--sheet") + 1])
    print(f"wrote {len(art)} pictures to {OUT}")


if __name__ == "__main__":
    main()
