"""Five Grunts. Shared head, ears and limbs; each has its own skin, hat, clothes and face."""
import os, sys
from PIL import Image
from stamp import Canvas

OUTDIR = os.path.join(os.path.dirname(os.path.abspath(__file__)), "out", "goblins")

# skin: 1 deep shadow, 2 shadow, 3 base, 4 light, 5 highlight; b blush / inner ear
SKIN = {
    "lime":  {"1": "#4f5f1c", "2": "#7c8f27", "3": "#a9bd35", "4": "#cbd94b", "5": "#e6ee7e", "b": "#cf8a3c"},
    "leaf":  {"1": "#27501f", "2": "#3f7a2b", "3": "#5fa23a", "4": "#86c24f", "5": "#b3dd79", "b": "#c98a52"},
    "olive": {"1": "#5a4a22", "2": "#857038", "3": "#ab9a4e", "4": "#cbbd6c", "5": "#e6dc9a", "b": "#c97f54"},
    "jade":  {"1": "#1f5040", "2": "#34785a", "3": "#52a076", "4": "#7cc095", "5": "#aedcb6", "b": "#d0896a"},
    "amber": {"1": "#7a4f14", "2": "#ad7a1f", "3": "#d9a72e", "4": "#f0c84a", "5": "#fbe588", "b": "#db7a3a"},
}
FACE = {"e": "#1c1410", "w": "#fdfaf0", "m": "#4a1d18", "t": "#f6eed2", "r": "#a23a2c"}

EARS = """
.44..............................44.
.4444..........................4443.
..4b444......................444b3..
..3bb444....................444bb2..
...3bb444..................444bb2...
....32b43..................33b22....
......32....................22......
"""

HEAD = """
......44444433......
....445555444333....
...44555554443333...
..4455555444433332..
..4555554444433332..
.445555444444333332.
.445554444443333332.
.444444444443333332.
.444444444433333322.
.344444444333333322.
.334444444333333222.
..33444443333332222.
..3333443333332222..
...33333333322222...
.....33332222221....
"""

# Eyes are three wide and four tall, a glint top left: alert, never glaring.
EYE = """
wee
eee
eee
.e.
"""


def eyes(c, y=13, left=12, right=21, pal=FACE, rows=EYE):
    c.stamp(left, y, rows, pal).stamp(right, y, rows, pal)


def nose(c, s, y=16):
    c.stamp(16, y, "55.\n4432\n.22.".replace("55.", ".55."), s)


def blush(c, s, y=18):
    c.stamp(10, y, "bb", s).stamp(24, y, "bb", s)


# Each limb is its own outlined layer, so arms tuck in behind the torso and the head sits over both.
TORSO = """
..AABBBBBB..
.AAABBBBBBC.
AAABBBBBBBCC
AAABBBBBBBCC
AABBBBBBBCCC
rrrrrqqrrrrr
AABBBBBBBCCC
ABBBBBBBCCCC
.BBB.BB.CCC.
"""
FEET = """
..333....332..
..332....322..
.4433...44332.
444333.4433322
"""
# Poses for the arm on the viewer's left; the right one is mirrored and shaded darker.
ARMS = {
    "down": """
...AA
..AAB
.AABB
.ABB.
.444.
4443.
4433.
.33..
""",
    "hip": """
...AA
..AAB
.AAB.
AAB..
AABB.
.4443
..443
.....
""",
    "out": """
...AA
..AAB
.AABB
444B.
4443.
.33..
.....
.....
""",
}


def mirror(rows, pal):
    """The far arm: flipped, each tone one step darker."""
    step = {"A": "B", "B": "C", "C": "C", "4": "3", "3": "2", "2": "2"}
    lines = [r[::-1] for r in rows.strip("\n").split("\n")]
    return "\n".join("".join(step.get(ch, ch) for ch in r) for r in lines)


def layer(c, x, y, rows, pal):
    part = Canvas(c.w, c.h).stamp(x, y, rows, pal).outline()
    c.px.update(part.px)


def body(c, s, cloth, belt, arms=None, pose=("down", "down")):
    pal = {**s, "A": cloth[2], "B": cloth[1], "C": cloth[0], "r": belt[0], "q": belt[1]}
    ap = {**pal, **({"A": arms[2], "B": arms[1], "C": arms[0]} if arms else {})}
    for side, (p, x) in enumerate(zip(pose, (7, 24))):
        layer(c, x, 22, ARMS[p] if side == 0 else mirror(ARMS[p], ap), ap)
    layer(c, 11, 30, FEET, pal)
    layer(c, 12, 22, TORSO, pal)
    return pal


def base(skin, cloth, belt, arms=None, pose=("down", "down")):
    s = SKIN[skin]
    c = Canvas()
    body(c, s, cloth, belt, arms, pose)
    h = Canvas()
    h.stamp(0, 10, EARS, s).stamp(8, 7, HEAD, s)
    return c, h, s


def detail(canvas, x, y, rows, /, **pal):
    canvas.stamp(x, y, rows, pal)


def finish(c, h):
    h.outline()
    c.px.update(h.px)
    return c


LEATHER = ("#4c2b1c", "#7a4a2a", "#a3683a")
MOSS = ("#33421f", "#4f6330", "#728846")
RED = ("#7a2a20", "#b8432e", "#e07a4a")
BLUE = ("#1d3550", "#2f5f9a", "#6fa6d8")
CREAM = ("#8a6f4c", "#bfa070", "#e6cf9c")
PLUM = ("#42264a", "#6a3f72", "#976a9c")
ROPE = ("#8a6230", "#d9ab5e")
DARKROPE = ("#3a241a", "#c9933c")


def digger():
    """Cheerful: a patched leather cap with a lit candle stub, a wide one-toothed grin."""
    c, h, s = base("lime", LEATHER, ROPE, arms=CREAM, pose=("out", "out"))
    eyes(h); nose(h, s); blush(h, s)
    h.stamp(14, 19, "m......m\n.mtmmmm.\n..mrrm..", FACE)
    detail(c, 14, 23, "c......c\n.c....c.\n.c....c.\n........\n.....pp.", c="#e6cf9c", p="#c98a4c")
    cap = {"a": "#c98a4c", "b": "#a3683a", "c": "#7a4a2a", "d": "#4c2b1c", "s": "#e6cf9c",
           "y": "#fdfacf", "o": "#fbc22e", "f": "#ee8b1c", "k": "#f3ead0", "g": "#b9a98a"}
    h.stamp(7, 1, """
......................
..........yo..........
.........kofg.........
......aabkkkgccc......
....aaaabkkkgbbccc....
...aaabbbbbbbbbbccc...
..aaabbbbbbbssbbbccc..
..aabbbbbbbbsbbbbbcc..
.aabbbbbbbbbbbbbbcccd.
.dccccccccccccccccddd.
""", cap)
    return finish(c, h)


def bandana():
    """Cheeky: a red headscarf knotted at the side, one brow up, a lopsided smirk."""
    c, h, s = base("leaf", CREAM, DARKROPE, arms=RED, pose=("hip", "hip"))
    eyes(h); nose(h, s); blush(h, s)
    h.stamp(20, 11, ".111\n1...", s).stamp(11, 12, "1111", s)
    h.stamp(15, 19, ".....mm\nmmmmmt.\n", FACE)
    detail(c, 15, 23, "zyyz\n.zz.", z="#8a6f4c", y="#5fa23a")
    detail(c, 19, 25, "pp\npq", p="#b8432e", q="#7a2a20")
    r = {"a": "#f0946a", "b": "#d2573a", "c": "#b8432e", "d": "#7a2a20", "w": "#f3e3bd"}
    h.stamp(7, 4, """
.......bbbbbbcc.......
....aabbbwbbbbccc.....
...aabbbbbbbbwbccc....
..aabwbbbbbbbbbbccc...
..abbbbbbwbbbbbbbcc...
.abbbbbbbbbbbbwbbccd..
.dcccccccccccccccccdd.
""", r)
    h.stamp(27, 6, "..bbc\nbbbc.\nccbbc\n.dccd", r)
    return finish(c, h)


def mushroom():
    """Shy: wears a whole spotted mushroom as a hat, freckles, a small pleased smile."""
    c, h, s = base("olive", MOSS, ROPE)
    eyes(h, y=14); blush(h, s, y=19); nose(h, s, y=17)
    h.stamp(15, 20, "m....m\n.mmmm.", FACE)
    h.stamp(11, 18, "2.2", s).stamp(22, 18, "2.2", s)
    detail(c, 17, 24, "y\n.\ny", y="#e6cf9c")
    detail(c, 20, 28, "gg\ngh", g="#976a9c", h="#4c2c55")
    m = {"a": "#c79bd0", "b": "#976a9c", "c": "#74487c", "d": "#4c2c55", "w": "#fbf1dc", "v": "#d9c4b4", "g": "#b39a86"}
    h.stamp(5, 1, """
.........abbbbb...........
......aaabwwbbbccc........
....aaaabbwwwbbbcccc......
...aawwbbbwwbbbbbwwccc....
..aawwwwbbbbbbbbwwwwccc...
.aabwwwwbbbbbbbbwwwvcccc..
.abbbwwbbbbwwbbbbwvbcccd..
abbbbbbbbbwwwwbbbbbbcccdd.
bbbbbbbbbbbwwbbbbbbcccccdd
.dccccccccccccccccccccddd.
...ggvvvvvvvvvvvvvvggg....
""", m)
    return finish(c, h)


def goggles():
    """Curious: scavenged goggles on a leather cap, a blue scarf, a little open mouth."""
    c, h, s = base("jade", LEATHER, DARKROPE, arms=LEATHER, pose=("out", "down"))
    eyes(h); nose(h, s); blush(h, s)
    h.stamp(16, 19, ".mm.\nmrrm\n.mm.", FACE)
    g = {"a": "#8a5a38", "b": "#673b24", "c": "#4c2b1c", "d": "#2c1a14", "r": "#b4b0a4", "q": "#6d675f",
         "l": "#d8f1fb", "m": "#6fb0e0", "n": "#2f5f9a"}
    h.stamp(7, 3, """
.......aabbbbcc.......
.....aaabbbbbbccc.....
...aaaabbbbbbbbcccc...
..aaarrrqbbbbrrrqccc..
..aarllmmqbbrllmmqcc..
.aabrlmmnrqqrlmmnrbccd
.ddbrmmnnrqqrmmnnrddd.
.dddbqrrqddddqrrqbddd.
""", g)
    c.stamp(10, 22, """
.xxxxyyyyyyyyzz.
xxxyyyyyyyyyyzzz
.zzyyyyzzzzzzzz.
...yyyz.........
...xyyz.........
...yyzz.........
""", {"x": "#8cc0ea", "y": "#4a7fbe", "z": "#2b4f82"})
    return finish(c, h)


def potlid():
    """Gruff old-timer: a dented cooking pot for a helmet, bushy brows, an underbite he is proud of."""
    c, h, s = base("amber", BLUE, ROPE, arms=CREAM, pose=("down", "hip"))
    eyes(h, y=14); nose(h, s, y=17); blush(h, s, y=19)
    h.stamp(11, 12, ".kkkk\nkkkkj", {"k": "#f3ead0", "j": "#c9b894"}).stamp(20, 12, "kkkk.\njkkkk", {"k": "#f3ead0", "j": "#c9b894"})
    h.stamp(14, 20, "t.....t.\nmmmmmmm.", FACE)
    detail(c, 14, 22, "s......s\n.s....s.\n.b....b.", s="#784e25", b="#eec578")
    p = {"a": "#c9c5bd", "b": "#948f8a", "c": "#6a656e", "d": "#4a4550", "e": "#322e38", "f": "#e8e4da"}
    h.stamp(6, 1, """
.........cddd...........
.........d..d...........
.......bbbbbccc.........
.....aabbbbbbcccdd......
....affbbbbbbbcccdd.....
...aaffbbbbbbdccccdd....
...aafbbbbbbddbccccd....
...aabbbbbbbbdbccccdd...
...abbbbbbbbbbbccccdd...
.abaaaaaabbbbbbbbbccccde
.cddddddddddddddddddeeee
""", p)
    return finish(c, h)


ALL = [digger, bandana, mushroom, goggles, potlid]
SHADOW = (33, [(8, 28), (8, 28), (10, 26)])

if __name__ == "__main__":
    os.makedirs(OUTDIR, exist_ok=True)
    ims = []
    for i, f in enumerate(ALL):
        im = f().image(SHADOW)
        im.save(os.path.join(OUTDIR, f"grunt-{i + 1}.png"))
        ims.append(im)
    bg = (112, 132, 56, 255)
    sheet = Image.new("RGBA", (5 * 37 * 8, 36 * 8 + 36 * 2 + 30), bg)
    for i, im in enumerate(ims):
        t = Image.new("RGBA", (36, 36), bg); t.alpha_composite(im)
        sheet.paste(t.resize((288, 288), Image.NEAREST), (i * 296, 0))
        half = t.resize((18, 18), Image.BOX)
        sheet.paste(half.resize((72, 72), Image.NEAREST), (i * 296, 296))
        sheet.paste(t, (i * 296 + 100, 310))
        sheet.paste(half, (i * 296 + 160, 320))
    sheet.save(os.path.join(OUTDIR, "..", "grunts-sheet.png"))
