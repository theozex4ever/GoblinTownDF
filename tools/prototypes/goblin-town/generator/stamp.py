"""Hand-placed pixel parts: each part is a character map stamped on a canvas, then one warm outline goes round the whole figure."""
from PIL import Image

OUT = "#1a110e"


def rgb(h, a=255):
    h = h.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), a)


class Canvas:
    def __init__(self, w=36, h=36):
        self.w, self.h = w, h
        self.px = {}

    def stamp(self, x0, y0, rows, pal):
        """'.' leaves what is there, '~' erases; every other character is a palette entry."""
        for j, row in enumerate(rows.strip("\n").split("\n")):
            for i, ch in enumerate(row):
                if ch in ". ":
                    continue
                p = (x0 + i, y0 + j)
                if ch == "~":
                    self.px.pop(p, None)
                elif 0 <= p[0] < self.w and 0 <= p[1] < self.h:
                    self.px[p] = rgb(pal[ch])
        return self

    def outline(self, colour=OUT):
        """One pixel round the silhouette, corners left open so curves stay round."""
        edge = {(x + dx, y + dy) for (x, y) in self.px for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))} - set(self.px)
        for p in edge:
            if 0 <= p[0] < self.w and 0 <= p[1] < self.h:
                self.px[p] = rgb(colour)
        return self

    def image(self, shadow=None):
        im = Image.new("RGBA", (self.w, self.h))
        if shadow:
            y0, spans = shadow
            for j, (a, b) in enumerate(spans):
                for x in range(a, b + 1):
                    im.putpixel((x, y0 + j), (26, 17, 14, 96))
        for p, c in self.px.items():
            im.putpixel(p, c)
        return im
