"""Contact sheet of the scenery art on the Surface texture, at 4x (nearest) and 1x (bilinear half), for looking at."""
import glob
import os
import sys

from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", "..", "..", ".."))
ART = os.path.join(ROOT, "game", "art")

PLANTS = ("buried", "fern", "grass", "flowers", "mushrooms", "pebbles", "clover")


def ground(w, h):
    tex = Image.open(os.path.join(ART, "terrain", "surface.png")).convert("RGBA")
    img = Image.new("RGBA", (w, h))
    for y in range(0, h, tex.height):
        for x in range(0, w, tex.width):
            img.paste(tex, (x, y))
    return img


def main(out):
    files = sorted(glob.glob(os.path.join(ART, "scenery", "*.png")))
    big = [f for f in files if not os.path.basename(f).startswith(PLANTS)]
    small = [f for f in files if os.path.basename(f).startswith(PLANTS)]
    sheet = ground(420, 300)
    x = y = 4
    row = 0
    for f in big:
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
    os.makedirs(out, exist_ok=True)
    sheet.resize((sheet.width * 4, sheet.height * 4), Image.NEAREST).save(os.path.join(out, "sheet-4x.png"))
    sheet.resize((sheet.width // 2, sheet.height // 2), Image.BILINEAR).save(os.path.join(out, "sheet-1x.png"))


if __name__ == "__main__":
    main(sys.argv[1])
