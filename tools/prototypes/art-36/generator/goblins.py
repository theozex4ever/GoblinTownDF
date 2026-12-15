"""Grunts and Brutes, with variants of skin, clothes and headgear."""
import os
from figure import Fig
from px import hexc, ramp, to_img

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "out", "goblins")
os.makedirs(OUT, exist_ok=True)

SKINS = {  # dark -> light
    "yellow": ramp("#5f5504", "#857a12", "#a99a1c", "#c9b82c", "#e3d140"),
    "olive":  ramp("#3e4a14", "#5f6e22", "#7d8f30", "#9db044", "#bccc62"),
    "moss":   ramp("#29451a", "#3b6125", "#507d31", "#68993f", "#88b956"),
    "sallow": ramp("#46462a", "#6a6740", "#878356", "#a39f6c", "#c3bf8a"),
    "ochre":  ramp("#553a10", "#79581c", "#9a7428", "#b98c34", "#d8ac56"),
    "ash":    ramp("#353f34", "#4f5b4a", "#697661", "#84927a", "#a2b096"),
}
EAR = ramp("#6e2a12", "#a8461f", "#d0682f", "#ec9250")
CLOTH = {  # dark -> light
    "brown":   ramp("#331e11", "#52341c", "#744b2b", "#966339"),
    "rust":    ramp("#40160b", "#652515", "#8c361d", "#b24f31"),
    "slate":   ramp("#222a38", "#334055", "#4b5c73", "#687b93"),
    "mustard": ramp("#45330e", "#664e13", "#8e6f1d", "#b69232"),
    "moss":    ramp("#272d14", "#373f1c", "#525c2a", "#6e7a3a"),
    "plum":    ramp("#2e1825", "#452237", "#663352", "#874b6e"),
    "hide":    ramp("#40301f", "#58432d", "#7a6043", "#9c7f5c"),
    "bone":    ramp("#6a6250", "#948a70", "#bcb294", "#e2dabc"),
}
EYE = hexc("#f6dc5c")
PUPIL = hexc("#1b100a")
MOUTH = hexc("#3a0e0a")
TOOTH = hexc("#f2ead0")
ROPE = hexc("#8e6c3a")
KNOT = hexc("#c09a5c")
GOLD = hexc("#f0c040")
STEEL = ramp("#3e4552", "#5d6878", "#8e9aa8", "#c8d0d8", "#eef2f4")
WOOD = ramp("#3e2412", "#5c3a1e", "#7e5530", "#a07044")


def spans(f, y0, widths, key, cx=18):
    """Symmetric rows about the centre line between columns 17 and 18: widths are half-widths."""
    for i, hw in enumerate(widths):
        for x in range(cx - hw, cx + hw):
            f.put(x, y0 + i, key)


def grunt_body(clothes="tunic"):
    f = Fig()
    # Left ear: long, swept out and up; the inner ear a warm stripe along it. Mirrored to the right below.
    f.grid(0, 4, [
        ".EE",
        ".EEEE",
        "..EEEEEE",
        "...EEEEEEE",
        "....EEEEEE",
        ".....EEEEE",
        "......EEEE",
        ".......EEE",
    ])
    f.grid(0, 5, [
        "..N",
        "...NNN",
        "....NNNN",
        "......NN",
    ])
    f.mirror()
    # Head: wide at the cheeks, a narrower crown and chin.
    spans(f, 3, [4, 6, 7, 8, 8, 9, 9, 9, 9, 9, 9, 8, 8, 7, 6, 4], "H")
    # Arms hang from the shoulders, skinny, with big clawed hands.
    for side, key in ((0, "A"), (1, "a")):
        xs = [9, 10] if side == 0 else [25, 26]
        for y in range(19, 26):
            off = 0 if y < 22 else -1 if side == 0 else 1
            for x in xs:
                f.put(x + off, y, key)
    f.grid(6, 26, ["KKKK", "KKKK", "K.K."])
    f.grid(26, 26, ["KKKK", "KKKK", ".K.K"])
    # Torso: narrow shoulders, a pot belly.
    spans(f, 18, [6, 7, 7, 7, 8, 8, 8, 7], "T")
    # Loincloth, ragged at the hem.
    spans(f, 26, [7, 6, 6], "L")
    f.grid(12, 29, ["LL.LLLL.LLL."])
    # Skinny legs, big feet turned out.
    f.rect(13, 29, 15, 31, "G")
    f.rect(20, 29, 22, 31, "g")
    f.grid(9, 32, ["FFFFFFF....FFFFFFF", ".FFFFF......FFFFF."])
    f.rect(11, 25, 24, 25, "b")
    f.put(16, 25, "k"); f.put(17, 25, "k")
    if clothes == "vest":
        spans(f, 18, [2, 2, 2, 2, 2, 2, 2], "C")
    elif clothes == "bare":
        spans(f, 18, [6, 7, 7, 7, 8, 8, 8], "C")
    elif clothes == "strap":
        spans(f, 18, [6, 7, 7, 7, 8, 8, 8], "C")
        f.line(11, 18, 23, 24, "s")
        f.line(12, 18, 24, 24, "s")
    elif clothes == "apron":
        spans(f, 21, [5, 5, 5, 5, 5, 5, 5, 4], "P")
        f.rect(15, 23, 20, 23, "x")
    # Face: angry brows, big yellow eyes, a nose, a wide grin with fangs.
    f.grid(11, 8, [
        "..xxx....xxx..",
        "....xx..xx....",
        "..pwww..wwwp..",
        "..pwwx..xwwp..",
    ])
    f.grid(12, 5, ["qq", "q."])
    f.grid(16, 12, ["Qn", "nn"])
    f.grid(16, 13, ["..", "xx"])
    f.grid(12, 15, [
        "..t......t..",
        ".mmmmmmmmmm.",
        "..mtm..mtm..",
    ])
    return f


HEADGEAR = {
    "bare": [],
    "tuft": [(14, 0, ["...Z..Z.", ".Z.ZZ.ZZ", "ZZZZZZZZ", ".ZZZZZZ."])],
    "bandana": [(10, 3, [
        "...hhhhhhhhhh...",
        "..hhhhhhhhhhhh..",
        ".hhhhhhhhhhhhhh.",
        ".jjjjjjjjjjjjjj.",
    ]), (24, 6, ["jj", "jjj", ".jj"])],
    "hood": [(8, 1, [
        "......hhhhhhhh......",
        "....hhhhhhhhhhhh....",
        "...hhhhhhhhhhhhhh...",
        "..hhhhhhhhhhhhhhhh..",
        "..hhhjjjjjjjjjjhhh..",
        "..hhh..........hhh..",
        "..hh............hh..",
        "..hh............hh..",
        "..hh............hh..",
        "..hh............hh..",
        "..hh............hh..",
        "..hhh..........hhh..",
        "...hh..........hh...",
        "...hhh........hhh...",
    ])],
    "cap": [(10, 2, [
        "....uuuuuuuu....",
        "..uuuuuuuuuuuu..",
        ".uuuuuuuuuuuuuu.",
        ".UUUUUUUUUUUUUU.",
    ])],
    "eyepatch": [(10, 7, [
        "zz..............",
        "..zz............",
        "...zzzz.........",
        "...zzzz.........",
    ])],
}


def grunt(skin, top, bottom, clothes="tunic", head="bare", hat="brown", extras=()):
    f = grunt_body(clothes)
    for x, y, rows in HEADGEAR[head]:
        f.grid(x, y, rows)
    if "earring" in extras:
        f.put(30, 9, "y")
    if "scar" in extras:
        f.grid(19, 4, ["v..", ".v.", "..v"])
    if "patch" in extras:
        for x, y, rows in HEADGEAR["eyepatch"]:
            f.grid(x, y, rows)
    s = SKINS[skin]
    parts = {
        "H": s, "E": s, "O": s, "A": s, "a": s, "K": s, "G": s, "g": s, "F": s, "C": s,
        "N": EAR, "T": CLOTH[top], "L": CLOTH[bottom], "P": CLOTH["hide"],
        "h": CLOTH[hat], "u": CLOTH[hat],
    }
    details = {
        "x": s[0], "n": s[1], "q": s[4], "Q": s[4], "w": EYE, "p": PUPIL, "m": MOUTH, "t": TOOTH, "b": ROPE, "k": KNOT,
        "j": CLOTH[hat][1], "U": CLOTH[hat][0], "Z": hexc("#24170e"), "y": GOLD, "v": s[1],
        "z": hexc("#24170e"), "s": WOOD[1],
    }
    return f.render(parts, details)


GRUNTS = {
    "grunt-1": dict(skin="yellow", top="brown", bottom="hide"),
    "grunt-2": dict(skin="olive", top="rust", bottom="brown", head="bandana", hat="rust", extras=("earring",)),
    "grunt-3": dict(skin="moss", top="slate", bottom="hide", clothes="vest", head="tuft"),
    "grunt-4": dict(skin="sallow", top="mustard", bottom="brown", head="hood", hat="moss"),
    "grunt-5": dict(skin="ochre", top="moss", bottom="plum", clothes="strap", extras=("scar",)),
    "grunt-6": dict(skin="ash", top="plum", bottom="slate", head="cap", hat="hide", extras=("patch",)),
    "grunt-7": dict(skin="olive", top="brown", bottom="rust", clothes="apron", head="tuft", extras=("earring",)),
    "grunt-8": dict(skin="yellow", top="slate", bottom="moss", clothes="bare", head="bandana", hat="slate", extras=("scar",)),
}


def brute_body(weapon="club"):
    f = Fig(48, 48)
    # Short, torn ears.
    f.grid(5, 9, [
        "EE",
        "EEEE",
        ".EEEEEE",
        "..EEEEEE",
        "....EEEE",
    ])
    f.grid(6, 10, ["NN", ".NNN", "...NN"])
    # Legs, short and thick.
    f.rect(16, 37, 21, 41, "G")
    f.grid(13, 42, ["FFFFFFFFF", ".FFFFFFF."])
    f.mirror(cx2=47)
    spans(f, 7, [4, 6, 7, 7, 8, 8, 8, 8, 8, 8, 8, 7, 7], "H", cx=24)
    # Huge torso, shoulders up round the head.
    spans(f, 16, [9, 12, 14, 15, 15, 15, 15, 14, 14, 14, 13, 13, 13, 12, 12], "T", cx=24)
    # Arms: big round shoulders, thick arms, huge fists.
    f.ellipse(9.5, 21, 5.5, 5, "A")
    f.rect(5, 22, 12, 31, "A")
    f.ellipse(38.5, 21, 5.5, 5, "a")
    f.rect(35, 22, 42, 31, "a")
    f.ellipse(8.5, 33, 4.6, 3.6, "K")
    f.ellipse(39.5, 33, 4.6, 3.6, "k")
    # Belt and loincloth.
    f.rect(13, 31, 34, 32, "b")
    f.rect(22, 31, 25, 32, "B")
    spans(f, 33, [11, 10, 10, 9], "L", cx=24)
    f.grid(15, 37, ["LLL.LLLLLLLLL.LLL."])
    # Harness: a strap from the left shoulder to the right hip.
    for i in range(16):
        f.put(13 + i, 17 + i, "s"); f.put(14 + i, 17 + i, "s"); f.put(15 + i, 17 + i, "S")
    # Spiked steel pauldron on the left shoulder.
    f.ellipse(9.5, 19.5, 6.2, 4.2, "M")
    f.grid(4, 13, ["..v...v...v", ".vv..vv..vv", ".VV..VV..VV"])
    # Face: a heavy brow over small mean eyes, a squashed nose, an underbite with tusks.
    f.grid(16, 10, [
        "xxxxxx....xxxxxx",
        "..xxxxx..xxxxx..",
        "...pww....wwp...",
    ])
    f.grid(22, 13, [".Qn.", "nnnn"])
    f.grid(18, 15, [
        "t..........t",
        "tt........tt",
        "tmmmmmmmmmmt",
        ".mtmtmmtmtm.",
    ])
    if weapon == "club":
        # A knotted club, nails through its head, resting on the right shoulder.
        f.line(40, 33, 44, 12, "W")
        f.line(41, 33, 45, 12, "W")
        f.ellipse(44, 9, 3.6, 5.4, "C")
        f.grid(39, 3, ["..v...v", "v.......v", "........", "v........", "........v"])
    elif weapon == "bone":
        f.line(40, 33, 44, 10, "Y")
        f.line(41, 33, 45, 10, "Y")
        f.ellipse(42.5, 7, 2.4, 2.2, "Y")
        f.ellipse(46, 8, 2.0, 2.2, "Y")
    elif weapon == "cleaver":
        f.line(40, 34, 41, 22, "W")
        f.line(41, 34, 42, 22, "W")
        f.poly([(36, 8), (47, 6), (47, 22), (40, 23)], "M")
        f.line(37, 9, 46, 7, "V")
    # The fist over the weapon's grip.
    f.ellipse(39.5, 33, 4.6, 3.6, "k")
    return f


def brute(skin, harness, loin, weapon="club"):
    f = brute_body(weapon)
    s = SKINS[skin]
    parts = {
        "H": s, "E": s, "A": s, "a": s, "K": s, "k": s, "G": s, "F": s, "T": s,
        "N": EAR, "L": CLOTH[loin], "M": STEEL, "C": WOOD, "W": WOOD, "Y": CLOTH["bone"],
    }
    details = {
        "x": s[0], "n": s[1], "Q": s[4], "w": hexc("#ff7a3a"), "p": PUPIL, "m": MOUTH, "t": TOOTH,
        "b": CLOTH[harness][1], "B": STEEL[3], "s": CLOTH[harness][2], "S": CLOTH[harness][0],
        "v": STEEL[4], "V": STEEL[2],
    }
    return f.render(parts, details)


BRUTES = {
    "brute-1": dict(skin="yellow", harness="hide", loin="brown", weapon="club"),
    "brute-2": dict(skin="moss", harness="rust", loin="slate", weapon="bone"),
    "brute-3": dict(skin="ash", harness="brown", loin="plum", weapon="cleaver"),
}

if __name__ == "__main__":
    for name, kw in GRUNTS.items():
        to_img(grunt(**kw)).save(os.path.join(OUT, name + ".png"))
    for name, kw in BRUTES.items():
        to_img(brute(**kw)).save(os.path.join(OUT, name + ".png"))
    print("ok")
