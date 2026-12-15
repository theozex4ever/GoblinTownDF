"""Figure builder: lay out body parts as keyed regions, then shade each part from the top left, outline, and add details.

Part keys are shaded with a ramp (dark -> light). Detail keys are flat colours drawn as placed. '.' is empty.
"""
import numpy as np
from collections import deque
from px import hexc

OUTLINE = hexc("#1b100a")


class Fig:
    def __init__(self, w=36, h=36):
        self.w, self.h = w, h
        self.k = np.full((h, w), ".", dtype="<U1")

    # ------------------------------------------------ drawing regions
    def put(self, x, y, key):
        if 0 <= x < self.w and 0 <= y < self.h:
            self.k[y, x] = key

    def rect(self, x0, y0, x1, y1, key):
        """Inclusive."""
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                self.put(x, y, key)

    def ellipse(self, cx, cy, rx, ry, key, only=None):
        for y in range(int(cy - ry - 1), int(cy + ry + 2)):
            for x in range(int(cx - rx - 1), int(cx + rx + 2)):
                if ((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2 <= 1.0:
                    if only is None or self.k[y, x] in only:
                        self.put(x, y, key)

    def rows(self, y0, spans, key, cx=17.5):
        """Symmetric rows: spans is a list of half-widths (from the centre line, which sits between columns)."""
        for i, hw in enumerate(spans):
            if hw <= 0:
                continue
            for x in range(int(cx + 0.5 - hw), int(cx + 0.5 + hw)):
                self.put(x, y0 + i, key)

    def poly(self, pts, key):
        xs = [p[0] for p in pts]
        ys = [p[1] for p in pts]
        for y in range(int(min(ys)), int(max(ys)) + 2):
            for x in range(int(min(xs)), int(max(xs)) + 2):
                if _inside(x + 0.5, y + 0.5, pts):
                    self.put(x, y, key)

    def line(self, x0, y0, x1, y1, key):
        n = max(abs(x1 - x0), abs(y1 - y0))
        for i in range(n + 1):
            t = i / n if n else 0
            self.put(round(x0 + (x1 - x0) * t), round(y0 + (y1 - y0) * t), key)

    def grid(self, x0, y0, rows):
        """Stamp a text grid; '.' leaves what is there, ' ' clears."""
        for j, r in enumerate(rows):
            for i, ch in enumerate(r):
                if ch == ".":
                    continue
                self.put(x0 + i, y0 + j, "." if ch == " " else ch)

    def mirror(self, keys_swap=None, cx2=35):
        """Copy the left half onto the right, mirrored about the centre (between 17 and 18)."""
        for y in range(self.h):
            for x in range(18):
                ch = self.k[y, x]
                if keys_swap and ch in keys_swap:
                    ch = keys_swap[ch]
                self.k[y, cx2 - x] = ch

    def copy(self):
        f = Fig(self.w, self.h)
        f.k = self.k.copy()
        return f

    # ------------------------------------------------ rendering
    def render(self, parts, details, outline=OUTLINE, lines=None, shadow=True, flat=None):
        """parts: key -> ramp (dark..light). details: key -> colour. lines: key -> colour for internal seams."""
        h, w = self.h, self.w
        img = np.zeros((h, w, 4), np.uint8)
        filled = np.zeros((h, w), bool)
        comp = _components(self.k, set(parts))
        for cid, pix in comp.items():
            key = self.k[pix[0][1], pix[0][0]]
            pal = parts[key]
            for (x, y), i in _cel_shade(pix, len(pal), flat=key in (flat or ())).items():
                img[y, x] = pal[i]
                filled[y, x] = True
        for y in range(h):
            for x in range(w):
                ch = self.k[y, x]
                if ch in details:
                    img[y, x] = details[ch]
                    filled[y, x] = True
                elif lines and ch in lines:
                    img[y, x] = lines[ch]
                    filled[y, x] = True
        # Outline every empty pixel that touches the figure on a side.
        out = img.copy()
        for y in range(h):
            for x in range(w):
                if filled[y, x]:
                    continue
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    X, Y = x + dx, y + dy
                    if 0 <= X < w and 0 <= Y < h and filled[Y, X]:
                        out[y, x] = outline
                        break
        if shadow:
            out = _ground_shadow(out)
        return out


def _cel_shade(pix, n, flat=False):
    """Hand-style cel shading lit from the top left: a flat base, a shadow band down the right and along the bottom,
    a deep rim on the bottom-right edge, and a lit rim along the top and left. Returns {(x, y): ramp index}."""
    cset = set(pix)

    def run(x, y, dx, dy):
        k = 0
        while (x + dx * (k + 1), y + dy * (k + 1)) in cset:
            k += 1
        return k

    base = n - 2 if n >= 4 else n - 1
    out = {}
    for (x, y) in pix:
        if flat:
            out[(x, y)] = base
            continue
        l, r, u, d = run(x, y, -1, 0), run(x, y, 1, 0), run(x, y, 0, -1), run(x, y, 0, 1)
        width = l + r + 1
        height = u + d + 1
        t = base
        band = min(4, max(1, round(width * 0.3))) if width >= 4 else 0
        if r < band:
            t = base - 1
        if d == 0 and height >= 3:
            t = base - 1
        if (r == 0 and width >= 3) or (d == 0 and r <= band and height >= 3):
            t = max(0, base - 2) if n >= 4 else base - 1
        if u == 0 and r >= band and width >= 3:
            t = min(n - 1, base + 1)
        elif l == 0 and u <= height * 0.6 and width >= 4 and height >= 3:
            t = min(n - 1, base + 1)
        out[(x, y)] = max(0, min(n - 1, t))
    return out


def _ground_shadow(img):
    """A soft oval under the feet, behind everything else."""
    h, w = img.shape[:2]
    ys = [y for y in range(h) if img[y, :, 3].any()]
    bottom = max(ys)
    xs = [x for x in range(w) if img[bottom - 2:bottom + 1, x, 3].any()]
    cx = (min(xs) + max(xs)) / 2
    rx = (max(xs) - min(xs)) / 2 + 3
    sh = np.zeros_like(img)
    cy = bottom - 0.5
    for y in range(h):
        for x in range(w):
            d = ((x + 0.5 - cx - 0.5) / rx) ** 2 + ((y + 0.5 - cy) / 2.2) ** 2
            if d <= 1:
                sh[y, x] = (12, 8, 6, 90 if d < 0.55 else 55)
    out = sh.copy()
    m = img[:, :, 3] > 0
    out[m] = img[m]
    return out


def _components(keys, partset):
    h, w = keys.shape
    seen = np.zeros((h, w), bool)
    comps = {}
    cid = 0
    for y in range(h):
        for x in range(w):
            if seen[y, x] or keys[y, x] not in partset:
                continue
            k = keys[y, x]
            q = deque([(x, y)])
            seen[y, x] = True
            pix = []
            while q:
                px_, py_ = q.popleft()
                pix.append((px_, py_))
                for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                    X, Y = px_ + dx, py_ + dy
                    if 0 <= X < w and 0 <= Y < h and not seen[Y, X] and keys[Y, X] == k:
                        seen[Y, X] = True
                        q.append((X, Y))
            comps[cid] = pix
            cid += 1
    return comps


def _inside(x, y, pts):
    c = False
    n = len(pts)
    for i in range(n):
        x1, y1 = pts[i]
        x2, y2 = pts[(i + 1) % n]
        if (y1 > y) != (y2 > y) and x < (x2 - x1) * (y - y1) / (y2 - y1) + x1:
            c = not c
    return c
