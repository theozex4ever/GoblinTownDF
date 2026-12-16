"""The HUD art: iron and charcoal nine-patch frames and small icons, drawn at one art pixel per screen pixel.

    python3 tools/prototypes/goblin-town/generator/hud.py [--sheet <png>]

Writes game/art/ui/*.png. The editable sources under ../sources/ui/ are made from those with Aseprite (see game/art/ui/README.md).
Every colour of the frames is in the palette below, and every icon is graded by grade(), so the HUD is regraded here (and its text
and bars in game/scripts/UiTheme.cs). Frames are tiled, never scaled, so their wear does not smear.
"""
import pathlib
import sys

import numpy as np
from PIL import Image

ROOT = pathlib.Path(__file__).resolve().parents[4]
OUT = ROOT / "game" / "art" / "ui"

# ── palette ──
BLACK = "#060505"                                   # every outline
IRON = "#141311"                                    # a panel's face
IRON_DEEP = "#0d0c0b"                               # a recess
IRON_SHADE = "#0a0908"
IRON_RAISED, IRON_HOVER, IRON_LIP = "#1e1c19", "#28251f", "#121110"
STEEL_LIT, STEEL, STEEL_DIM = "#6a6355", "#4b463c", "#302c26"
BRONZE_LIT, BRONZE, BRONZE_DIM = "#8c7148", "#665131", "#40331f"
AMBER_LIT, AMBER, AMBER_FACE, AMBER_DIM = "#c0934a", "#8d6a2f", "#2b2113", "#1d170d"
RUST_LIT, RUST, RUST_FACE, RUST_DEEP = "#a4512f", "#7a3420", "#391510", "#1d0e0b"
WOOD_LIT, WOOD, WOOD_DARK, WOOD_LINE = "#3d2c1d", "#2b1f15", "#1f160f", "#150f0a"
STONE, STONE_LIT, STONE_LOW, MORTAR = "#0d0c0b", "#11100e", "#0b0a09", "#080707"


def rgba(c, a=255):
    c = c.lstrip("#")
    return (int(c[0:2], 16), int(c[2:4], 16), int(c[4:6], 16), a)


CLEAR = (0, 0, 0, 0)

# ── nine-patch geometry ──


def frame(w, h, cut, rings, fill, rings_br=None):
    """A chamfered box. rings[0] is the outermost pixel ring; rings_br, if given, colours the bottom and right sides."""
    img = np.zeros((h, w, 4), np.uint8)
    for y in range(h):
        for x in range(w):
            dx, dy = min(x, w - 1 - x), min(y, h - 1 - y)
            d = min(dx, dy, dx + dy - cut)
            if d < 0:
                continue
            br = (y > h / 2 and dy <= dx) or (x > w / 2 and dx < dy)
            table = rings_br if (br and rings_br) else rings
            img[y, x] = rgba(table[d]) if d < len(table) else (rgba(fill) if fill else CLEAR)
    return img


def stamp(img, x, y, rows, key, flip_x=False, flip_y=False):
    """Paints a character map onto img; '.' leaves the pixel alone."""
    if flip_x:
        rows = [r[::-1] for r in rows]
    if flip_y:
        rows = rows[::-1]
    for j, row in enumerate(rows):
        for i, ch in enumerate(row):
            if ch != "." and 0 <= y + j < img.shape[0] and 0 <= x + i < img.shape[1]:
                img[y + j, x + i] = rgba(key[ch])


def wear(img, inset, marks, seed):
    """Pits and nicks on a face, placed once each: a repeatable scatter from the seed, kept off the border."""
    rng = np.random.default_rng(seed)
    h, w = img.shape[:2]
    shapes = [["a"], ["aa"], ["a.", ".a"], ["b"], ["aaa"], ["a", "a"], [".b", "a."]]
    for _ in range(marks):
        x, y = int(rng.integers(inset, w - inset - 3)), int(rng.integers(inset, h - inset - 2))
        stamp(img, x, y, shapes[int(rng.integers(0, len(shapes)))], {"a": IRON_SHADE, "b": "#1b1916"})


STUD = [".aa.", "aHbc", "abbc", ".cc."]
STUD_KEY = {"a": STEEL, "H": STEEL_LIT, "b": STEEL_DIM, "c": BLACK}


def studs(img, inset):
    h, w = img.shape[:2]
    for x in (inset, w - inset - 4):
        for y in (inset, h - inset - 4):
            stamp(img, x, y, STUD, STUD_KEY)


def plate_of_iron(edge, edge_br, seed):
    img = frame(112, 112, 3, [BLACK, edge, BLACK], IRON, rings_br=[BLACK, edge_br, BLACK])
    wear(img, 12, 46, seed)
    studs(img, 5)
    # Where the edge has been knocked about, near the corners.
    for x, y in [(14, 1), (17, 1), (1, 19), (96, 110), (110, 92), (90, 1)]:
        img[y, x] = rgba(IRON_SHADE)
    return img


def panel():
    return plate_of_iron(STEEL, STEEL_DIM, 11)


def plate():
    """The title plate: the same iron with a bronze edge."""
    return plate_of_iron(BRONZE_LIT, BRONZE_DIM, 23)


def well():
    """A recess: the shadow falls on the top and left, the bottom and right lips catch the light."""
    return frame(16, 16, 2, [BLACK, "#090807"], IRON_DEEP, rings_br=[STEEL_DIM, "#0f0e0c"])


def stripe():
    return frame(8, 8, 1, [], "#181715")


def button(line, line_br, face, lip):
    img = frame(24, 24, 2, [BLACK, line], face, rings_br=[BLACK, line_br])
    img[20:22, 2:22] = rgba(lip)
    return img


def buttons():
    return {
        "button": button(STEEL, STEEL_DIM, IRON_RAISED, IRON_LIP),
        "button-hover": button(STEEL_LIT, STEEL, IRON_HOVER, IRON_LIP),
        "button-pressed": button(AMBER, AMBER, AMBER_FACE, AMBER_DIM),
        "button-disabled": button(STEEL_DIM, "#1b1917", IRON_DEEP, IRON_DEEP),
    }


def nav():
    hover = frame(24, 24, 2, [BLACK, STEEL_DIM], "#1b1917")
    active = frame(24, 24, 2, [BLACK, AMBER], AMBER_FACE, rings_br=[BLACK, "#5f481f"])
    active[3:21, 2:4] = rgba(AMBER_LIT)
    return {"nav-hover": hover, "nav-active": active}


def keycap(face, top, side):
    img = frame(16, 22, 2, [BLACK, top], face, rings_br=[BLACK, side])
    img[18:21, 1:15] = rgba(side)
    img[18, 2:14] = rgba(BLACK)
    return img


def sign():
    """A stained board held at either end by an iron strap."""
    w, h = 64, 44
    img = np.zeros((h, w, 4), np.uint8)
    board = frame(w - 8, h - 8, 1, [BLACK, WOOD_LIT, WOOD_LINE], WOOD, rings_br=[BLACK, WOOD_DARK, WOOD_LINE])
    for y in (10, 25):
        board[y, 3:-3] = rgba(WOOD_DARK)
    board[18, 3:-3] = rgba(WOOD_LINE)
    img[4:h - 4, 4:w - 4] = board
    strap = frame(10, h - 2, 1, [BLACK, STEEL], STEEL_DIM, rings_br=[BLACK, "#1b1917"])
    for x in (0, w - 10):
        part = img[1:h - 1, x:x + 10]
        img[1:h - 1, x:x + 10] = np.where(strap[:, :, 3:] > 0, strap, part)
        for y in (5, h - 9):
            stamp(img, x + 3, y, STUD, STUD_KEY)
    return img


def chip(edge, face, low):
    img = frame(16, 20, 2, [BLACK, edge], face, rings_br=[BLACK, low])
    img[17:19, 2:14] = rgba(low)
    return img


def portrait():
    """A square iron and bronze frame with a dim patch of floor behind whoever sits for it."""
    img = frame(56, 56, 3, [BLACK, BRONZE_LIT, BRONZE_DIM, BLACK], "#1a1612", rings_br=[BLACK, BRONZE, BRONZE_DIM, BLACK])
    img[4, 4:52] = rgba(IRON_SHADE)
    img[4:52, 4] = rgba(IRON_SHADE)
    img[43:52, 4:52] = rgba("#241e17")
    img[43, 4:52] = rgba("#2f271d")
    return img


def map_frame():
    """An iron band round the warren with a dull bronze inner edge and plated corners. Only the outer 6 px ever show."""
    img = frame(48, 48, 2, [BLACK, STEEL, STEEL_DIM, "#1e1c19", BRONZE_DIM, BLACK], BLACK,
                rings_br=[BLACK, STEEL_DIM, "#1e1c19", "#1e1c19", BRONZE_DIM, BLACK])
    corner = [
        "..bbbbbbbbbb",
        ".bHHHHHHHHHc",
        "bHggggggggcc",
        "bHgHbgccccc.",
        "bHgbcgc.....",
        "bHgggcc.....",
        "bHgcccc.....",
        "bHgc........",
        "bHgc........",
        "bHgc........",
        "bHcc........",
        "bcc.........",
    ]
    key = {"b": BLACK, "H": STEEL_LIT, "g": STEEL, "c": STEEL_DIM}
    for fx in (False, True):
        for fy in (False, True):
            stamp(img, 48 - 12 if fx else 0, 48 - 12 if fy else 0, corner, key, flip_x=fx, flip_y=fy)
    return img


def rule_h():
    img = np.zeros((2, 8, 4), np.uint8)
    img[0] = rgba(BLACK)
    img[1] = rgba(STEEL_DIM)
    return img


def rule_v():
    return np.transpose(rule_h(), (1, 0, 2))


def grabber(face, top):
    return frame(8, 12, 2, [BLACK, top], face, rings_br=[BLACK, face])


def backdrop():
    """Irregular flagstones, near black and very quiet. Wraps both ways."""
    size = 128
    base, high, low, gap = rgba(STONE), rgba(STONE_LIT), rgba(STONE_LOW), rgba(MORTAR)
    img = np.zeros((size, size, 4), np.uint8)
    img[:] = base
    courses = [(0, 30, [(6, 38), (44, 30), (74, 44), (118, 16)]), (30, 36, [(22, 46), (68, 26), (94, 56)]),
               (66, 28, [(2, 26), (28, 42), (70, 34), (104, 26)]), (94, 34, [(14, 52), (66, 30), (96, 46)])]
    for top, height, stones in courses:
        for left, width in stones:
            for j in range(height):
                for i in range(width):
                    x, y = (left + i) % size, (top + j) % size
                    edge = min(i, width - 1 - i) + min(j, height - 1 - j)
                    if i == width - 1 or j == height - 1 or edge < 2:
                        img[y, x] = gap
                    elif (j == 0 and i < width - 4) or (i == 0 and j < height - 4):
                        img[y, x] = high
                    elif j == height - 2 or i == width - 2:
                        img[y, x] = low
    for x, y, rows in [(16, 9, ["aa..", ".aaa"]), (83, 41, ["a..", "aa.", ".aa"]), (50, 79, ["..aa", "aaa."]), (109, 108, ["aa", ".a"]), (36, 112, ["a.", "aa"])]:
        stamp(img, x, y, rows, {"a": MORTAR})
    return img


# --- icons --------------------------------------------------------------------------------------------------------------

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
    "zoom": ({"k": K, "a": "#a4d5e9", "b": "#5aafd8", "r": "#e2b13c", "t": "#ae6f3b", "H": "#ffffff"}, [
        "...kkkkk........",
        ".kkrrrrrkk......",
        ".krrHHaarrk.....",
        "krrHHaaaarrk....",
        "krHHaaaabbrk....",
        "krHaaaaabbrk....",
        "kraaaaabbbrk....",
        "krraaabbbrrk....",
        ".krrbbbbrrk.....",
        ".kkrrrrrkttk....",
        "...kkkkk.kttk...",
        "..........kttk..",
        "...........kttk.",
        "............kk..",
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
    "eye": ({"k": K, "a": "#f8e0a0", "b": "#eec578", "i": "#2984ba", "p": "#123a5c", "H": "#ffffff"}, [
        "....kkkkkk....",
        "..kkaaaaaakk..",
        ".kaakkiikkaak.",
        "kaaakiHpikaabk",
        "kbaakippikabbk",
        ".kbbkkiikkbbk.",
        "..kkbbbbbbkk..",
        "....kkkkkk....",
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
    "bowl": ({"k": K, "a": "#dea367", "b": "#ae6f3b", "c": "#673b24", "r": "#f2705a"}, [
        ".......rr.......",
        "......rr........",
        ".......rr.......",
        "........r.......",
        "................",
        "kkkkkkkkkkkkkkkk",
        "kacccccccccccaak",
        "kbkkkkkkkkkkkkbk",
        ".kaaaaaaaaaabbk.",
        ".kbbbbbbbbbbbck.",
        "..kbbbbbbbbcck..",
        "...kkbbbbcckk...",
        "....kkkkkkkk....",
    ]),
    "mark": ({"k": K, "a": "#a89a80", "b": "#6d624f"}, [
        "kkkkk",
        "kaabk",
        "kaabk",
        "kbbbk",
        "kkkkk",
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
    out = {
        "panel": panel(), "plate": plate(), "well": well(), "stripe": stripe(), "sign": sign(), "portrait": portrait(),
        "map-frame": map_frame(), "backdrop": backdrop(), "rule-h": rule_h(), "rule-v": rule_v(),
        "keycap": keycap("#24211d", STEEL_LIT, "#141210"),
        "keycap-active": keycap("#4a3a1c", AMBER_LIT, AMBER_DIM),
        "cue-paused": chip(AMBER, AMBER_FACE, AMBER_DIM),
        "cue-arrival": chip(RUST_LIT, RUST_FACE, RUST),
        "cue-warning": chip(RUST, RUST_DEEP, RUST_FACE),
        "grabber": grabber(STEEL_DIM, STEEL), "grabber-hover": grabber(BRONZE, BRONZE_LIT),
    }
    out.update(buttons())
    out.update(nav())
    for name in ICONS:
        out[f"icon-{name}"] = icon(name)
    out["icon-speed-2"] = repeated("speed-1", 2, 6)
    out["icon-speed-4"] = repeated("speed-1", 3, 6)
    return out


def sheet(art, path):
    """All of it on the panel navy at 4×, for looking at."""
    scale, pad, width = 4, 6, 330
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
    canvas = Image.new("RGBA", (width, y + row + pad), rgba(IRON))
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
