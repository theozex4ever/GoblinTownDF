"""Three Brutes on a 48 px canvas: the Grunts' faces on bodies that mean well and break doors."""
import os
from PIL import Image
from stamp import Canvas
from goblins import FACE, LEATHER, MOSS, RED, BLUE, CREAM, PLUM, ROPE, DARKROPE, layer, detail

OUTDIR = os.path.join(os.path.dirname(os.path.abspath(__file__)), "out", "goblins")

SKIN = {
    "moss":  {"1": "#2c4a1e", "2": "#48702b", "3": "#6b983b", "4": "#92ba54", "5": "#bcd984", "b": "#cf8a52"},
    "slate": {"1": "#2f4a4a", "2": "#4b6f6a", "3": "#6f978c", "4": "#98bbab", "5": "#c5dbcb", "b": "#cf8f78"},
    "ochre": {"1": "#6d4416", "2": "#9c6d22", "3": "#c79736", "4": "#e2ba55", "5": "#f3da90", "b": "#d4733a"},
}

HEAD = """
.......44444443.......
.....4455555444333....
...445555555444433333.
..44555555544444333332
..45555555444444433332
.445555554444444433332
.444555444444444433332
.444444444444444333332
.444444444444444333322
.344444444444443333322
.334444444444433333222
.333444444443333333222
..33334444333333332222
..3333333333333332222.
...33333333333322222..
.....3333333222222....
"""
EARS = """
.44..............................44.
.4444..........................4443.
..4bb44......................44bb3..
...3bb444..................444bb2...
....33b44..................33bb2....
......332..................222......
"""
TORSO = """
....AAABBBBBBBBBB.......
..AAAABBBBBBBBBBBCCC....
.AAAAABBBBBBBBBBBBCCCC..
AAAAABBBBBBBBBBBBBBCCCC.
AAAABBBBBBBBBBBBBBBCCCCC
AAAABBBBBBBBBBBBBBBCCCCC
AAABBBBBBBBBBBBBBBCCCCCC
AAABBBBBBBBBBBBBBBCCCCCC
AABBBBBBBBBBBBBBBCCCCCCC
AABBBBBBBBBBBBBBBCCCCCCC
rrrrrrrrrqqqqrrrrrrrrrrr
rrrrrrrrrqqqqrrrrrrrrrrr
.ABBBBBBBBBBBBBBCCCCCCC.
.ABBBBB.BBBBBB.CCCCCCCC.
..BB.BB..BBB...CC.CCC...
"""
ARM = """
....4443
..444433
.4444333
44443333
44443333
44433332
44433332
.4433332
.4433332
44444333
444444332
444443332
444433332
.43313312
..33.332.
"""
FEET = """
...33333.....33333...
...33333.....33322...
.44443333..444433322.
444443333.44444333322
444433333.44443333222
"""
EYE = "wee\neee\neee\n.e."


def flip(rows):
    step = {"4": "3", "3": "2", "2": "1"}
    lines = rows.strip("\n").split("\n")
    w = max(map(len, lines))
    return "\n".join("".join(step.get(ch, ch) for ch in r.ljust(w, ".")[::-1]) for r in lines)


def brute(skin, cloth, belt, held=None):
    s = SKIN[skin]
    c = Canvas(48, 48)
    if held:
        held(c)
    layer(c, 14, 41, FEET, s)
    pal = {**s, "A": cloth[2], "B": cloth[1], "C": cloth[0], "r": belt[0], "q": belt[1]}
    layer(c, 12, 27 - 1, TORSO, pal)
    layer(c, 4, 25, ARM, s)
    layer(c, 35, 25, flip(ARM), s)
    h = Canvas(48, 48)
    h.stamp(6, 12, EARS, s).stamp(13, 9, HEAD, s)
    h.stamp(17, 16, EYE, FACE).stamp(27, 16, EYE, FACE)
    h.stamp(22, 17, ".55.\n5443\n4432\n.22.", s)
    h.stamp(14, 20, "bbb", s).stamp(30, 20, "bbb", s)
    return c, h, s


def tusks(h):
    h.stamp(17, 21, "t..........t\nt..........t\nmmmmmmmmmmmm", FACE)


def finish(c, h):
    h.outline()
    c.px.update(h.px)
    return c


def club(c):
    w = {"a": "#cd8d51", "b": "#975e33", "c": "#673b24", "d": "#4c2b1c", "n": "#d8d3c6"}
    layer(c, 37, 12, """
..abbbb..
.aabnbbc.
.abbbbbc.
.anbbbcc.
.abbbnbc.
.abbbbcc.
..abbbc..
..abbbc..
..abbcc..
...abc...
...abc...
...abc...
...abc...
...abc...
...abc...
...abc...
...abc...
...abc...
...abc...
...abc...
...abc...
""", w)


def pan(c):
    w = {"a": "#8d8794", "b": "#4a4550", "c": "#322e38", "d": "#26222c", "h": "#673b24", "g": "#975e33"}
    layer(c, 35, 8, """
...aaaaaa...
..abbbbbbc..
.abbccccbbc.
abbccccccbbc
abccccccccbc
abccccccccbc
abccccccccbc
abbccccccbbc
.abbccccbbc.
..bbbbbbcc..
...cccccc...
.....gh.....
.....gh.....
.....gh.....
.....gh.....
.....gh.....
.....gh.....
.....gh.....
.....gh.....
""", w)


def door(c):
    """He was asked to mind the door. He has it here."""
    w = {"a": "#cd8d51", "b": "#ae6f3b", "c": "#814c2d", "d": "#4c2b1c", "n": "#b4b0a4", "m": "#6d675f"}
    layer(c, 34, 21, """
..aabcbbcbb.
.aabbcbbcbbc
.abbbcbbcbbc
nnnnnnnnnnnm
.abbbcbbcbbc
.abbbcbbcbbc
.abbbcbbcbbc
.abbbcbbcbnc
.abbbcbbcbbc
.abbbcbbcbbc
.abbbcbbcbbc
nnnnnnnnnnnm
.abbbcbbcbbc
.abbbcbbcbbc
.bbbbcbbcbcc
.bbbbcbbcbcc
""", w)


def horns():
    """Two-horned leather helm and a bone on a string."""
    c, h, s = brute("moss", LEATHER, ROPE, club)
    tusks(h)
    detail(c, 16, 28, "n......n.......n\n.n...nnnn.....n.\n..nnnn..nnnnnn..", n="#e6cf9c")
    detail(c, 21, 30, "kk..kk\nkkkkkk\nkk..kk", k="#f3ead0")
    detail(c, 15, 32, "yyyy\nyzzy\nyyyy", y="#a3683a", z="#4c2b1c")
    h.stamp(10, 3, """
..kk....................kkg.
.kkk....................kkgg
.kkg....................kkgg
.kkkg..................kkkg.
..kkkg..aabbbbbbccc...kkkgg.
...kkkaaabbbbbbbbcccckkkgg..
....aaabbbbbbbbbbbbcccd.....
....abbbbbbbbbbbbbbcccd.....
...dsddddsddddddsddddsddd...
""", {"k": "#f3ead0", "g": "#b9a98a", "a": "#c98a4c", "b": "#975e33", "c": "#673b24", "d": "#4c2b1c", "s": "#d8d3c6"})
    return finish(c, h)


def cook():
    """A tuft of hair, a patched apron and a frying pan: the last thing a hero sees."""
    c, h, s = brute("slate", PLUM, DARKROPE, pan)
    tusks(h)
    detail(c, 17, 27, "aaaaaaaaaabbbb\naaaaaaaaaabbbb\naaaaaaaaaabbbb\naaaaaaaaabbbbb\naaaaaaaaabbbbb\naaarraaaabbbbb\naaarraaaabbbbb\naaaaaaaaabbbbb\naaaaaaaabbbbbb", a="#e6cf9c", b="#bfa070", r="#b8432e")
    detail(c, 17, 38, "aaaaaaaabbbbbb\naaaaaaaabbbbbb\n.aaaaaaabbbbb.", a="#d8be88", b="#a98c5c")
    h.stamp(16, 2, """
......d..........
...d.dd.dd.......
...dddbdd.d......
..ddbbbbddd......
..dbbabbbddd.....
.dbbaabbbbddd....
.dbbbbbbbbbddd...
..dbbbbbbbdd.....
""", {"a": "#e07a4a", "b": "#b8432e", "d": "#7a2a20"})
    return finish(c, h)


def doorman():
    """Minding the door. A straw hat, a blue neckerchief, one tusk."""
    c, h, s = brute("ochre", MOSS, ROPE, door)
    h.stamp(17, 21, "t...........\nt..........m\nmmmmmmmmmmm.", FACE)
    detail(c, 15, 26, ".xxxxyyyyyyyyyyzz.\n..xxyyyyyyyyyzzz..\n....xyyyyyyzz.....\n......yyyz........\n.......yz.........", x="#8cc0ea", y="#4a7fbe", z="#2b4f82")
    h.stamp(8, 4, """
..........aabbbbbb..............
........aaabbbbbbbcc............
.......aaabbbbbbbbbcc...........
.......aabbbbbbbbbbccc..........
.......rrrrrrrrrrrrrrr..........
...aaaabbbbbbbbbbbbbbbbbbccc....
.aaaabbcbbbbbcbbbbcbbbbbcbbbccc.
..ddccccccccccccccccccccccccdd..
""", {"a": "#f8e0a0", "b": "#eec578", "c": "#d19d5d", "d": "#a87a2e", "r": "#b8432e"})
    return finish(c, h)


ALL = [horns, cook, doorman]
SHADOW = (45, [(9, 39), (8, 40), (10, 38)])

if __name__ == "__main__":
    os.makedirs(OUTDIR, exist_ok=True)
    bg = (112, 132, 56, 255)
    sheet = Image.new("RGBA", (3 * 392, 384 + 110), bg)
    for i, f in enumerate(ALL):
        im = f().image(SHADOW)
        im.save(os.path.join(OUTDIR, f"brute-{i + 1}.png"))
        t = Image.new("RGBA", (48, 48), bg); t.alpha_composite(im)
        sheet.paste(t.resize((384, 384), Image.NEAREST), (i * 392, 0))
        half = t.resize((24, 24), Image.BOX)
        sheet.paste(half.resize((96, 96), Image.NEAREST), (i * 392, 390))
        sheet.paste(t, (i * 392 + 130, 410))
        sheet.paste(half, (i * 392 + 210, 425))
    sheet.save(os.path.join(OUTDIR, "..", "brutes-sheet.png"))
