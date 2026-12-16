"""Contact sheet of the scenery art on a dark forest floor, at 4x (nearest) and 1x (bilinear half), for looking at."""
import glob
import os
import sys

from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", "..", "..", ".."))
ART = os.path.join(ROOT, "game", "art")

PLANTS = ("buried", "deadgrass", "weeds", "stones", "bones", "toadstools", "twigs")


def ground(w, h):
    """The Surface texture under the surround's wash, as the game lays it just past the map's edge."""
    tex = Image.open(os.path.join(ART, "terrain", "surface.png")).convert("RGBA")
    img = Image.new("RGBA", (w, h))
    for y in range(0, h, tex.height):
        for x in range(0, w, tex.width):
            img.paste(tex, (x, y))
    img.alpha_composite(Image.new("RGBA", (w, h), (22, 23, 17, 150)))
    return img


def main(out):
    files = sorted(glob.glob(os.path.join(ART, "scenery", "*.png")))
    big = [f for f in files if not os.path.basename(f).startswith(PLANTS)]
    small = [f for f in files if os.path.basename(f).startswith(PLANTS)]
    sheet = ground(440, 340)
    x = y = 4
    row = 0
    for f in sorted(big, key=lambda f: -Image.open(f).height):
        im = Image.open(f).convert("RGBA")
        if x + im.width > sheet.width:
            x, y, row = 4, y + row + 4, 0
        sheet.alpha_composite(im, (x, y))
        x += im.width + 4
        row = max(row, im.height)
    x, y = 4, y + row + 4
    for f in small:
        im = Image.open(f).convert("RGBA")
        if x + im.width > sheet.width:
            x, y = 4, y + 38
        sheet.alpha_composite(im, (x, y))
        x += 38
    sheet = sheet.crop((0, 0, sheet.width, y + 40))
    os.makedirs(out, exist_ok=True)
    sheet.resize((sheet.width * 4, sheet.height * 4), Image.NEAREST).save(os.path.join(out, "sheet-4x.png"))
    sheet.resize((sheet.width // 2, sheet.height // 2), Image.BILINEAR).save(os.path.join(out, "sheet-1x.png"))


if __name__ == "__main__":
    main(sys.argv[1])
