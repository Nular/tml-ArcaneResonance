"""M3 UI static mock: Arcane Codex as an open book, Research Desk as wood + parchment.

Offline simulation only (not an in-game screenshot). Shapes are drawn at art resolution (1 art px = 2 texture px,
the vanilla Terraria scale), text is drawn on the upscaled image the way the game draws it over the panel.
Run: python tools/art/m3_ui_mock.py   ->  docs/art/preview/m3-ui-mock*.png
"""
import math
import random
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "docs/art/preview"
S = 2


def hx(s):
    s = s.lstrip("#")
    return (int(s[0:2], 16), int(s[2:4], 16), int(s[4:6], 16), 255)


C = {k: hx(v) for k, v in dict(
    # wood
    wK="3b2416", wn="6b4428", wN="8f5e36", wt="b57f4c", wT="d6a46c",
    # brass
    bO="3d2114", bb="7a4520", bB="b0702c", bg="e0aa48", by="ffe08a",
    # parchment
    pa="7a6448", pm="a8946a", pA="c8b48a", pl="e0d0a4", pz="f2e6c4", pw="fff6dc",
    # leather cover
    cD="1c0f26", cd="2c1838", cm="43264f", cl="5e3a6a", ch="7c5688",
    # ink
    ink="3b2416", ink2="5a4028", red="c02838", redD="5a0c18", gold="b0702c",
    link_item="1d5a86", link_page="6a2a9c",
    # backdrop
    sk1="1a1838", sk2="2c2858", sk3="4a3a78", sk4="7a5a8c", hill="14122c", hill2="1e1a3c",
    # vanilla tooltip
    tipBg="1a1a5a", tipEdge="0c0c34",
).items()}

ASPECTS = {
    "火": ("Fire", (255, 128, 48)), "水": ("Water", (64, 150, 255)), "土": ("Earth", (170, 120, 70)),
    "风": ("Air", (170, 235, 210)), "生": ("Life", (110, 220, 90)), "虚": ("Void", (150, 90, 255)),
    "律": ("Order", (255, 214, 120)), "混": ("Chaos", (255, 70, 170)), "熔": ("Magma", (255, 96, 40)),
    "育": ("Growth", (90, 210, 170)),
}
SYM = {
    "火": ["...#...", "...##..", "..###.#", ".#####.", ".######", "#######", ".#####.", "..###.."],
    "水": ["...#...", "...#...", "..###..", ".#####.", "#######", "#######", ".#####.", "..###.."],
    "土": [".......", "...#...", "..###..", "..####.", ".######", ".######", "#######", "#######"],
    "风": [".####..", "#...##.", ".....#.", "######.", ".......", ".#####.", "#....#.", "..###.."],
    "生": ["....###", "..#####", ".######", "#######", ".#####.", ".###...", "#.#....", "#......"],
    "虚": ["..###..", ".#...#.", "#..#..#", "#.###.#", "#..#..#", ".#...#.", "..###..", "......."],
    "律": ["...#...", "..###..", ".#.#.#.", "#######", ".#.#.#.", "..###..", "...#...", "......."],
    "混": ["#..#..#", ".#.#.#.", "..###..", "#######", "..###..", ".#.#.#.", "#..#..#", "......."],
    "熔": ["...#...", "..###..", ".#####.", "#######", ".......", "#######", ".#####.", "......."],
    "育": [".##.##.", "#######", ".#####.", "..###..", "...#...", "...#...", ".#####.", "......."],
}

FONT_DIR = Path("C:/Windows/Fonts")


def font(size, bold=False):
    name = "NotoSansSC-VF.ttf"
    f = ImageFont.truetype(str(FONT_DIR / name), size)
    try:
        f.set_variation_by_axes([700 if bold else 500])
    except Exception:
        pass
    return f


def mix(a, b, t):
    return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(3)) + (255,)


class Art:
    """Art-resolution canvas with tiny drawing helpers."""

    def __init__(self, w, h):
        self.im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
        self.d = ImageDraw.Draw(self.im)
        self.w, self.h = w, h

    def px(self, x, y, c):
        if 0 <= x < self.w and 0 <= y < self.h:
            self.im.putpixel((int(x), int(y)), c if len(c) == 4 else c + (255,))

    def rect(self, x0, y0, x1, y1, c):
        self.d.rectangle([x0, y0, x1, y1], fill=c)

    def hline(self, x0, x1, y, c):
        self.d.line([x0, y, x1, y], fill=c)

    def vline(self, x, y0, y1, c):
        self.d.line([x, y0, x, y1], fill=c)

    def dither(self, x0, y0, x1, y1, c1, c2, phase=0):
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                self.px(x, y, c1 if (x + y + phase) % 2 == 0 else c2)

    def paste(self, im, x, y):
        self.im.alpha_composite(im, (int(x), int(y)))

    def poly(self, pts, fill=None, outline=None):
        if fill:
            self.d.polygon(pts, fill=fill)
        if outline:
            self.d.line(pts + [pts[0]], fill=outline)

    def finish(self):
        return self.im.resize((self.w * S, self.h * S), Image.NEAREST)


# ---------- shared pieces ----------

def backdrop(a, seed=3):
    rnd = random.Random(seed)
    bands = [C["sk1"], C["sk2"], C["sk3"], C["sk4"]]
    n = len(bands)
    for i in range(n):
        y0 = int(a.h * i / n * 0.8)
        y1 = int(a.h * (i + 1) / n * 0.8)
        a.rect(0, y0, a.w, y1, bands[i])
        if i + 1 < n:
            a.dither(0, y1 - 5, a.w, y1, bands[i], bands[i + 1])
    a.rect(0, int(a.h * 0.8), a.w, a.h, C["sk4"])
    for _ in range(40):
        a.px(rnd.randrange(a.w), rnd.randrange(int(a.h * 0.45)), mix((255, 240, 200), (120, 100, 160), rnd.random()))
    # hills and trees
    for x in range(a.w):
        h1 = int(a.h * 0.70 + 10 * math.sin(x / 38.0) + 5 * math.sin(x / 11.0))
        a.rect(x, h1, x, a.h, C["hill2"])
        h2 = int(a.h * 0.80 + 8 * math.sin(x / 27.0 + 2) + 3 * math.sin(x / 9.0))
        a.rect(x, h2, x, a.h, C["hill"])
    for tx in range(10, a.w, 46):
        base = int(a.h * 0.80 + 8 * math.sin(tx / 27.0 + 2))
        th = rnd.randrange(22, 40)
        a.rect(tx, base - th, tx + 1, base, C["hill"])
        a.d.ellipse([tx - 7, base - th - 8, tx + 8, base - th + 10], fill=C["hill"])
    # dim like the game's own darkened background
    dim = Image.new("RGBA", (a.w, a.h), (8, 6, 22, 120))
    a.im.alpha_composite(dim)


def drop_shadow(a, x0, y0, x1, y1, off=4):
    for i in range(3):
        sh = Image.new("RGBA", (x1 - x0 + 1, y1 - y0 + 1), (0, 0, 0, 40))
        a.im.alpha_composite(sh, (x0 + off + i, y0 + off + i))


def load_item(name):
    im = Image.open(ROOT / "Content" / name).convert("RGBA")
    return im.resize((im.width // 2, im.height // 2), Image.NEAREST)


def item_slot(a, x, y, icon, selected=False, size=20):
    """Small inset item slot: brass rim, dark parchment well, item art centred."""
    a.rect(x, y, x + size - 1, y + size - 1, C["bO"])
    a.rect(x + 1, y + 1, x + size - 2, y + size - 2, C["bB"])
    a.hline(x + 1, x + size - 2, y + 1, C["by"])
    a.vline(x + 1, y + 1, y + size - 2, C["bg"])
    a.rect(x + 2, y + 2, x + size - 3, y + size - 3, C["pa"] if not selected else C["bb"])
    a.rect(x + 3, y + 3, x + size - 3, y + size - 3, C["pm"])
    a.hline(x + 2, x + size - 3, y + 2, C["pa"])
    if icon is not None:
        ix = x + (size - icon.width) // 2
        iy = y + (size - icon.height) // 2
        a.paste(icon, ix, iy)


def gem(a, cx, cy, key, r=8, raised=False):
    """Hex aspect gem with a hand-made 7x8 symbol. (cx, cy) is the centre in art px."""
    base = ASPECTS[key][1]
    dark = mix(base, (10, 8, 24), 0.62)
    mid = mix(base, (10, 8, 24), 0.2)
    light = mix(base, (255, 255, 255), 0.55)
    w = r * 0.866
    pts = [(cx, cy - r), (cx + w, cy - r / 2), (cx + w, cy + r / 2), (cx, cy + r), (cx - w, cy + r / 2), (cx - w, cy - r / 2)]
    pts = [(round(x), round(y)) for x, y in pts]
    if raised:
        a.poly([(x, y) for x, y in pts], fill=mix(base, (255, 255, 255), 0.25), outline=None)
        a.d.ellipse([cx - r - 3, cy - r - 3, cx + r + 3, cy + r + 3], outline=mix(base, (255, 255, 255), 0.3))
    a.poly(pts, fill=mid, outline=dark)
    # lit upper-left bevel
    a.d.line([pts[4], pts[5], pts[0]], fill=light)
    a.d.line([pts[2], pts[3], pts[4]], fill=dark)
    sym = SYM[key]
    ox, oy = cx - 3, cy - 4
    for yy, row in enumerate(sym):
        for xx, ch in enumerate(row):
            if ch == "#":
                a.px(ox + xx + 1, oy + yy + 1, dark)
    for yy, row in enumerate(sym):
        for xx, ch in enumerate(row):
            if ch == "#":
                a.px(ox + xx, oy + yy, mix(base, (255, 255, 255), 0.82))


def mini_marker(a, x, y, kind, col=None):
    """7x7 keyword kind marker: item box, aspect hex, page book."""
    if kind == "item":
        pat = ["..###..", ".#...#.", "#.###.#", "#.#.#.#", "#.###.#", ".#...#.", "..###.."]
        c = C["link_item"]
        pat = [".#####.", "#.....#", "#.###.#", "#.###.#", "#.###.#", "#.....#", ".#####."]
    elif kind == "page":
        pat = ["##.#.##", "#.#.#.#", "#.#.#.#", "#.#.#.#", "#.#.#.#", "#.#.#.#", "###.###"]
        c = C["link_page"]
    else:
        pat = ["..###..", ".#####.", "#######", "#######", "#######", ".#####.", "..###.."]
        c = col
    for yy, row in enumerate(pat):
        for xx, ch in enumerate(row):
            if ch == "#":
                a.px(x + xx, y + yy, c)


def cat_icon(a, x, y, kind, c1, c2):
    """8x8 category icons (drawn by hand, 2 colours)."""
    P = {
        "book": ["########", "#cccc#c#", "#cccc#c#", "#cccc#c#", "#cccc#c#", "#cccc#c#", "########", "..####.."],
        "aura": ["...c....", "..ccc...", ".ccccc..", "cc#c#cc.", ".ccccc..", "..ccc...", "...c....", "........"],
        "eye": ["........", "..####..", ".#cccc#.", "#cc##cc#", "#cc##cc#", ".#cccc#.", "..####..", "........"],
        "flask": ["..####..", "...##...", "...##...", "..#cc#..", ".#cccc#.", "#cccccc#", "#cccccc#", ".######."],
        "gem": ["..####..", ".#cccc#.", "#cc##cc#", "#c#cc#c#", ".#cccc#.", "..#cc#..", "...##...", "........"],
        "rite": ["..#..#..", ".#c##c#.", "#cccccc#", ".#c##c#.", "#cccccc#", ".#c##c#.", "..#..#..", "........"],
        "star": ["...#....", "...#....", "#######.", ".#ccc#..", "..#c#...", ".#c#c#..", ".#...#..", "........"],
        "leaf": ["....####", "..#cccc#", ".#ccccc#", "#ccccc#.", "#cccc#..", "#ccc#...", "##c#....", "#.#.....",],
    }[kind]
    for yy, row in enumerate(P):
        for xx, ch in enumerate(row):
            if ch == "#":
                a.px(x + xx, y + yy, c1)
            elif ch == "c":
                a.px(x + xx, y + yy, c2)


# ---------- text layout ----------

class Text:
    """Drawn on the upscaled image. Positions are art px, converted to texture px here."""

    def __init__(self, img):
        self.img = img
        self.d = ImageDraw.Draw(img)
        self.d.fontmode = "1"

    def put(self, ax, ay, s, f, col, shadow=None):
        if shadow:
            self.d.text((ax * S + 1, ay * S + 1), s, font=f, fill=shadow)
        self.d.text((ax * S, ay * S), s, font=f, fill=col)

    def width(self, s, f):
        return f.getlength(s) / S


def layout(t, ax, ay, width, lh, segs, f, hover=None):
    """Word-wrap [(text, kind)] segments by character. kind: None | 'item' | 'page' | aspect char. Returns end y and hit boxes."""
    x, y = ax, ay
    boxes = {}
    for s, kind in segs:
        if kind:
            if x + 9 > ax + width:
                x, y = ax, y + lh
            _draw_marker(t, (x, y), kind)
            x += 9
        buf, bx, by = "", x, y
        for ch in s:
            cw = t.width(ch, f)
            if x + cw > ax + width:
                run = ""
                while ch.isascii() and ch.isalnum() and buf and buf[-1].isascii() and buf[-1].isalnum():
                    run, buf = buf[-1] + run, buf[:-1]  # keep a number or word whole across the wrap
                _flush(t, buf, bx, by, f, kind, boxes, hover)
                buf, x, y = run, ax + t.width(run, f), y + lh
                bx, by = ax, y
            buf += ch
            x += cw
        _flush(t, buf, bx, by, f, kind, boxes, hover)
        if kind and s not in boxes:
            boxes[s] = (bx, by, t.width(buf, f))
    return y + lh, boxes

def _draw_marker(t, pos, kind):
    # markers are drawn through a tiny Art so they stay hand-pixelled
    mx, my = pos
    a = Art(8, 8)
    if kind == "item":
        mini_marker(a, 0, 0, "item")
    elif kind == "page":
        mini_marker(a, 0, 0, "page")
    else:
        col = mix(ASPECTS[kind][1], (10, 8, 24), 0.25)
        mini_marker(a, 0, 0, "aspect", col)
    im = a.finish()
    t.img.alpha_composite(im, (int(mx * S), int(my * S + 6)))


def kind_color(kind):
    if kind is None:
        return C["ink"]
    if kind == "item":
        return C["link_item"]
    if kind == "page":
        return C["link_page"]
    return mix(ASPECTS[kind][1], (10, 8, 24), 0.45)


def _flush(t, buf, x, y, f, kind, boxes, hover):
    if not buf:
        return
    w = t.width(buf, f)
    if kind and hover and hover == buf:
        t.d.rectangle([x * S - 2, y * S + 2, (x + w) * S + 2, y * S + 24], fill=hx("f3dc86"))
    t.put(x, y, buf, f, kind_color(kind))
    if kind:
        # dotted underline in the keyword colour
        col = kind_color(kind)
        for ux in range(int(x * S), int((x + w) * S), 4):
            t.d.rectangle([ux, y * S + 22, ux + 1, y * S + 22], fill=col)
        boxes[buf] = (x, y, w)


# ---------- Codex (open book) ----------

def codex():
    W, H = 580, 352
    a = Art(W, H)
    backdrop(a)
    # book geometry
    bx0, by0, bx1, by1 = 16, 12, 548, 332
    drop_shadow(a, bx0, by0, bx1, by1, 5)
    # cover
    a.rect(bx0, by0, bx1, by1, C["cD"])
    a.rect(bx0 + 1, by0 + 1, bx1 - 1, by1 - 1, C["cm"])
    a.hline(bx0 + 1, bx1 - 1, by0 + 1, C["cl"])
    a.vline(bx0 + 1, by0 + 1, by1 - 1, C["cl"])
    a.dither(bx0 + 2, by0 + 2, bx1 - 2, by1 - 2, C["cm"], C["cd"], 0)
    a.rect(bx0 + 5, by0 + 5, bx1 - 5, by1 - 5, C["cd"])
    a.hline(bx0 + 5, bx1 - 5, by0 + 5, C["bB"])
    a.hline(bx0 + 5, bx1 - 5, by1 - 5, C["bb"])
    # page block (stack edge at the bottom: three thin lines)
    px0, py0, px1, py1 = 24, 20, 540, 316
    for i, c in enumerate([C["pm"], C["pl"], C["pA"], C["pl"]]):
        a.hline(px0 + 2, px1 - 2, py1 + 1 + i, c)
    a.hline(px0 + 4, px1 - 4, py1 + 5, C["pa"])
    # pages
    a.rect(px0, py0, px1, py1, C["pz"])
    rnd = random.Random(7)
    for _ in range(420):
        x = rnd.randrange(px0 + 2, px1 - 2)
        y = rnd.randrange(py0 + 2, py1 - 2)
        a.px(x, y, C["pl"] if rnd.random() < 0.7 else C["pw"])
    # darker paper toward the outer edge and toward the spine
    for i in range(6):
        c = [C["pl"], C["pl"], C["pA"], C["pA"], C["pm"], C["pm"]][i]
        a.dither(px0 + i, py0 + i, px1 - i, py0 + i, C["pz"], c)
        a.dither(px0 + i, py1 - i, px1 - i, py1 - i, C["pz"], c)
        a.dither(px0 + i, py0 + i, px0 + i, py1 - i, C["pz"], c)
        a.dither(px1 - i, py0 + i, px1 - i, py1 - i, C["pz"], c)
    spine = 282
    for i in range(14):
        t = i / 13
        c = mix(hx("c8b48a")[:3], (240, 230, 196), t)
        for sgn in (-1, 1):
            xx = spine + sgn * (i + 1)
            for y in range(py0 + 1, py1):
                a.px(xx, y, c if (i > 8 or (xx + y) % 2 == 0) else mix(c[:3], (150, 128, 90), 0.35 * (1 - t)))
    a.rect(spine - 1, py0, spine + 1, py1, C["pa"])
    a.vline(spine, py0, py1, C["wK"])
    for y in range(py0 + 6, py1 - 4, 14):  # stitching
        a.rect(spine - 2, y, spine + 2, y + 1, C["bb"])
    # brass corner guards
    for (cx, cy, sx, sy) in [(bx0, by0, 1, 1), (bx1, by0, -1, 1), (bx0, by1, 1, -1), (bx1, by1, -1, -1)]:
        for k in range(14):
            for j in range(14 - k):
                x = cx + sx * (k + 1) - (1 if sx < 0 else 0)
                y = cy + sy * (j + 1) - (1 if sy < 0 else 0)
                c = C["by"] if (k + j) < 3 else (C["bg"] if (k + j) < 9 else C["bB"])
                if k + j == 13:
                    c = C["bO"]
                a.px(x + sx * 0, y, c)
        a.px(cx + sx * 4, cy + sy * 4, C["bO"])
    # clasp-tab bookmarks on the right edge (category jump tabs)
    tabs = [("book", (220, 190, 120)), ("aura", (170, 235, 210)), ("eye", (150, 90, 255)), ("flask", (255, 128, 48)),
            ("gem", (64, 150, 255)), ("rite", (255, 70, 170)), ("star", (255, 214, 120)), ("leaf", (110, 220, 90))]
    active = 3
    for i, (ic, col) in enumerate(tabs):
        y = 34 + i * 33
        ext = 12 if i == active else 8
        d0, m0, l0 = mix(col, (10, 8, 24), 0.6), mix(col, (10, 8, 24), 0.25), mix(col, (255, 255, 255), 0.45)
        a.rect(bx1 - 1, y, bx1 + ext, y + 24, d0)
        a.rect(bx1, y + 1, bx1 + ext - 1, y + 23, m0)
        a.hline(bx1, bx1 + ext - 1, y + 1, l0)
        cat_icon(a, bx1 + ext - 9, y + 8, ic, mix(col, (10, 8, 24), 0.7), mix(col, (255, 255, 255), 0.6))
    # ribbon bookmark hanging out of the bottom
    for y in range(py1, py1 + 17):
        a.rect(300, y, 307, y, C["red"])
        a.px(300, y, C["redD"]); a.px(307, y, C["redD"])
    for k in range(4):
        a.px(301 + k, py1 + 17 + (3 - k) if k < 4 else 0, C["red"])
        a.px(306 - k, py1 + 17 + (3 - k), C["red"])
    # close seal (top-right corner of the cover)
    cx, cy = bx1 - 10, by0 + 10
    a.d.ellipse([cx - 7, cy - 7, cx + 7, cy + 7], fill=C["bO"])
    a.d.ellipse([cx - 6, cy - 6, cx + 6, cy + 6], fill=C["bB"])
    a.d.ellipse([cx - 4, cy - 4, cx + 4, cy + 4], fill=C["bg"])
    for k in range(-3, 4):
        a.px(cx + k, cy + k, C["bO"]); a.px(cx + k, cy - k, C["bO"])
    a.d.arc([cx - 6, cy - 6, cx + 6, cy + 6], 180, 270, fill=C["by"])

    # ---- left page widgets ----
    # title flourish
    a.hline(34, 270, 40, C["gold"])
    a.hline(34, 270, 41, C["pm"])
    for xx in (34, 270):
        a.rect(xx - 1, 39, xx + 1, 42, C["gold"])
    a.rect(150, 38, 154, 43, C["gold"])
    # buttons (首页 / 返回): brass plates
    for bx, w in ((205, 30), (238, 30)):
        a.rect(bx, 26, bx + w - 1, 37, C["bO"])
        a.rect(bx + 1, 27, bx + w - 2, 36, C["bB"])
        a.hline(bx + 1, bx + w - 2, 27, C["by"])
        a.rect(bx + 2, 28, bx + w - 3, 35, C["bb"])
        a.dither(bx + 2, 28, bx + w - 3, 35, C["bb"], C["bB"])
    # search box (ink well)
    a.rect(34, 46, 270, 58, C["pa"])
    a.rect(35, 47, 269, 57, C["pl"])
    a.hline(35, 269, 47, C["pm"])
    a.d.ellipse([38, 49, 45, 56], outline=C["ink2"])
    a.d.line([44, 55, 47, 58], fill=C["ink2"])
    # list well
    list_y0, list_y1 = 64, 288
    a.rect(34, list_y0 - 1, 270, list_y1 + 1, C["pm"])
    a.rect(35, list_y0, 269, list_y1, C["pl"])
    # scrollbar track + thumb
    a.rect(262, list_y0 + 1, 268, list_y1 - 1, C["pA"])
    a.rect(263, list_y0 + 20, 267, list_y0 + 100, C["bB"])
    a.hline(263, 267, list_y0 + 20, C["by"])
    a.rect(34, 296, 270, 312, C["pl"])  # footer ribbon area
    a.rect(34, 294, 270, 294, C["pm"])

    # selected-row ribbon (drawn before text); rows: see rows list below
    rows = []  # (kind, label, extra)
    rows += [("entry", "炼金台（工作台）", None), ("entry", "魔素的炼取", None)]
    rows += [("cat", "炼金与晶体", "(9/12)")]
    rows += [("entry", "黄铜坩埚", None), ("entry", "嬗变表", "sel"), ("entry", "粘土坩埚", None),
             ("entry", "晶体架", None), ("entry", "晶体簇", "new"), ("entry", "产能花与魔力池", None)]
    rows += [("cat", "仪式与灵气", "(6/9)")]
    rows += [("cat", "秘仪与 Boss", "(3/11)")]
    rows += [("cat", "草药", "(4/4)")]
    rows += [("cat", "NPC", "(2/2)")]

    y = list_y0 + 1
    layout_rows = []
    for kind, label, extra in rows:
        h = 14 if kind == "cat" else 11
        if kind == "cat":
            y += 3
        layout_rows.append((kind, label, extra, y, h))
        y += h
    # selection ribbon
    for kind, label, extra, ry, rh in layout_rows:
        if extra == "sel":
            a.rect(36, ry - 1, 258, ry + rh - 2, C["pA"])
            a.rect(36, ry - 1, 38, ry + rh - 2, C["gold"])
            a.hline(36, 258, ry - 1, C["pm"])
            a.hline(36, 258, ry + rh - 2, C["pm"])
        if kind == "cat":
            a.hline(36, 258, ry - 2, C["pm"])
    # category icons
    cat_icons = {"炼金与晶体": ("flask", (255, 128, 48)), "仪式与灵气": ("rite", (255, 70, 170)),
                 "秘仪与 Boss": ("star", (255, 214, 120)), "草药": ("leaf", (110, 220, 90)), "NPC": ("eye", (150, 90, 255))}
    for kind, label, extra, ry, rh in layout_rows:
        if kind == "cat":
            ic, col = cat_icons[label]
            cat_icon(a, 38, ry + 2, ic, mix(col, (10, 8, 24), 0.65), mix(col, (255, 255, 255), 0.35) if False else mix(col, (10, 8, 24), 0.05))
        elif extra != "sel":
            a.px(48, ry + 4, C["pm"]); a.px(49, ry + 4, C["pm"])
        else:
            a.px(48, ry + 4, C["gold"]); a.px(49, ry + 4, C["gold"]); a.px(48, ry + 5, C["gold"]); a.px(49, ry + 5, C["gold"])
    # clip: cover top partial rows with the list's top edge (simple: repaint the thin strip above the well after text)

    # footer ribbon: next step hint
    a.rect(34, 296, 270, 312, C["pA"])
    a.hline(34, 270, 296, C["pm"]); a.hline(34, 270, 312, C["pm"])
    for xx in (34, 270):
        a.rect(xx - 2, 297, xx - 1, 311, C["pm"] if xx == 34 else C["pm"])
    a.rect(34, 296, 36, 312, C["red"])

    # ---- right page widgets ----
    rx0, rx1 = 304, 528
    # title block: framed item slot + underline
    item_slot(a, rx0, 28, load_item("Alchemy/BrassCrucibleItem.png"), size=22)
    a.hline(rx0 + 28, rx1, 54, C["gold"]); a.hline(rx0 + 28, rx1, 55, C["pm"])
    a.rect(rx1 - 2, 52, rx1 + 1, 57, C["gold"])
    # section ornaments
    def section_rule(y):
        a.hline(rx0, rx0 + 14, y, C["gold"]); a.rect(rx0 + 16, y - 1, rx0 + 18, y + 1, C["gold"])
    # related-page chips + item slots (bottom of right page)
    a.hline(rx0, rx1, 252, C["pm"])
    slots = [load_item("Alchemy/BrassCrucibleItem.png"), load_item("Research/ObservationPrism.png"), load_item("Research/ResearchDeskItem.png"),
             load_item("Alchemy/ClayCrucibleItem.png")]
    for i, ic in enumerate(slots):
        item_slot(a, rx0 + 52 + i * 24, 258, ic, selected=(i == 3), size=22)
    # related-page chips
    a.hline(rx0, rx1, 286, C["pm"])
    chips = [(rx0 + 52, 66), (rx0 + 52 + 72, 98)]
    for cx0, cw in chips:
        a.rect(cx0, 292, cx0 + cw, 306, C["pm"])
        a.rect(cx0 + 1, 293, cx0 + cw - 1, 305, C["pl"])
        a.hline(cx0 + 1, cx0 + cw - 1, 293, C["pw"])
        a.rect(cx0 + 1, 293, cx0 + 2, 305, C["link_page"])

    img = a.finish()
    t = Text(img)
    F = font(17); FB = font(17, True); FT = font(30, True); FS = font(14); FH = font(19, True); FM = font(15)

    # title / header
    t.put(34, 20, "奥术图录", font(24, True), C["ink"])
    t.put(213, 29, "首页", FM, C["pw"], shadow=C["bO"]); t.put(246, 29, "返回", FM, C["pw"], shadow=C["bO"])
    t.put(50, 47, "搜索…", FS, C["pm"])
    # left rows
    for kind, label, extra, ry, rh in layout_rows:
        if kind == "cat":
            t.put(50, ry - 1, label, font(16, True), C["gold"] if True else C["ink"])
            w = t.width(label, font(16, True))
            t.put(50 + w + 4, ry, extra, font(14), C["ink2"])
            if True:
                t.d.rectangle([(50 + w + 4 + t.width(extra, font(14)) + 4) * S, ry * S + 6, (50 + w + 4 + t.width(extra, font(14)) + 4) * S + 5, ry * S + 11], fill=C["red"])
        else:
            col = C["ink"]
            fo = F if extra != "sel" else FB
            t.put(54, ry - 1, label, fo, col)
            if extra == "new":
                t.d.rectangle([(54 + t.width(label, fo) + 4) * S, ry * S + 6, (54 + t.width(label, fo) + 4) * S + 5, ry * S + 11], fill=C["red"])
    t.put(42, 297, "下一步：研究笔记“书斋”，做出研究书斋", FS, C["ink"])
    # right title
    t.put(rx0 + 28, 20, "嬗变表", FT, C["ink"])
    t.d.text(((rx0 + 28) * S, 40 * S), "炼金与晶体", font=FS, fill=C["ink2"])
    # page number
    t.put(rx0, 236, "高亮词：", FS, C["ink2"])
    for i, (kk, lab) in enumerate((("item", "物品"), ("page", "页面"), ("律", "魔素"))):
        lx = rx0 + 52 + i * 46
        _draw_marker(t, (lx, 236), kk)
        t.put(lx + 10, 236, lab, FS, kind_color(kk))
    t.put(rx0, 262, "关联物品", FS, C["ink2"])
    t.put(rx0, 294, "相关页面", FS, C["ink2"])
    t.put(rx0 + 52 + 6, 293, "黄铜坩埚", FM, C["link_page"])
    t.put(rx0 + 52 + 72 + 6, 293, "魔素点与扫描", FM, C["link_page"])
    # body
    y = 64
    t.put(rx0 + 12, y - 1, "是什么", FH, C["gold"])
    section_rule(y + 9)
    y += 15
    segs = [("黄铜坩埚", "item"), ("里有水，", None), ("律", "律"), ("不少于 2 点，手持 3 个以上可嬗变的矿或锭，右键，3 个换 1 个“搭档”，扣", None),
            ("律", "律"), (" 2。搭档表：铜↔锡、铁↔铅、银↔钨、金↔铂。不跨 Boss 阶段。", None)]
    y, b1 = layout(t, rx0, y, rx1 - rx0, 12, segs, F)
    y += 6
    t.put(rx0 + 12, y - 1, "怎么用", FH, C["gold"])
    section_rule(y + 9)
    y += 15
    segs = [("想要自己缺的那种矿，就多挖一种来这里换。每次嬗变花 20 点魔力，还会加 10 点", None), ("不谐", "page"), ("。先用", None),
            ("观测棱镜", "item"), ("扫描矿，得到", None), ("魔素点", "page"), ("，再来换。", None)]
    y, b2 = layout(t, rx0, y, rx1 - rx0, 12, segs, F, hover="魔素点")
    # hovered keyword card
    hx0, hy0, hw = b2["魔素点"][0], b2["魔素点"][1], b2["魔素点"][2]
    return img, t, dict(card_anchor=(hx0, hy0), rx0=rx0, rx1=rx1, a=a)


def card(img, t, ax, ay, w, h, title, brief, icon=None, tag="页面", fn=None):
    """Keyword hover card: parchment mini-panel with brass rim, drawn after the base mock."""
    a = Art(w, h)
    a.rect(0, 0, w - 1, h - 1, C["bO"])
    a.rect(1, 1, w - 2, h - 2, C["bB"])
    a.rect(2, 2, w - 3, h - 3, C["bb"])
    a.rect(3, 3, w - 4, h - 4, C["pz"])
    a.hline(3, w - 4, 3, C["pl"])
    a.hline(1, w - 2, 1, C["by"]); a.vline(1, 1, h - 2, C["bg"])
    for (x, y) in ((0, 0), (w - 1, 0), (0, h - 1), (w - 1, h - 1)):
        a.rect(x - 1 if x else 0, y - 1 if y else 0, x + 1 if x == 0 else x, y + 1 if y == 0 else y, C["by"]) if False else None
    a.rect(0, 0, 2, 2, C["by"]); a.rect(w - 3, 0, w - 1, 2, C["bg"]); a.rect(0, h - 3, 2, h - 1, C["bg"]); a.rect(w - 3, h - 3, w - 1, h - 1, C["bB"])
    if icon is not None:
        item_slot(a, 6, 6, icon, size=20)
    im = a.finish()
    img.alpha_composite(im, (int(ax * S), int(ay * S)))
    tt = Text(img)
    tt.put(ax + (30 if icon is not None else 8), ay + 5, title, font(17, True), C["ink"])
    tt.put(ax + (30 if icon is not None else 8), ay + 19, tag, font(13), C["link_page"] if tag == "页面" else C["link_item"])
    lines, cur = [], ""
    ff = font(15)
    for ch in brief:
        if ff.getlength(cur + ch) / S > w - 16:
            lines.append(cur); cur = ""
        cur += ch
    lines.append(cur)
    for i, ln in enumerate(lines):
        tt.put(ax + 8, ay + 32 + i * 11, ln, font(15), C["ink"])


def vanilla_tip(img, ax, ay, w, lines):
    """Vanilla-style item tooltip (blue panel, rounded). Terraria draws this itself; shown to mark the hover."""
    a = Art(w, 12 + 11 * len(lines))
    a.rect(0, 0, a.w - 1, a.h - 1, C["tipEdge"])
    a.rect(1, 1, a.w - 2, a.h - 2, C["tipBg"])
    a.px(0, 0, (0, 0, 0, 0)); a.px(a.w - 1, 0, (0, 0, 0, 0)); a.px(0, a.h - 1, (0, 0, 0, 0)); a.px(a.w - 1, a.h - 1, (0, 0, 0, 0))
    im = a.finish()
    img.alpha_composite(im, (int(ax * S), int(ay * S)))
    tt = Text(img)
    cols = [hx("ffffff"), hx("f0c860"), hx("dcdcdc"), hx("a8d8f4")]
    for i, ln in enumerate(lines):
        tt.put(ax + 6, ay + 4 + i * 11, ln, font(15, i == 0), cols[min(i, len(cols) - 1)])


def clip_list_top(img, a_list_top):
    pass


def build_codex():
    img, t, info = codex()
    # fade-clip the top of the left list: partial rows above the well are hidden by repainting a strip
    # (rows start inside the well; nothing to repaint here, the list begins at a whole row)
    ax, ay = info["card_anchor"]
    card(img, t, 386, ay + 12, 142, 58, "魔素点", "观测棱镜扫描得到的货币，拿去研究桌铺格子。", icon=load_item("Research/ObservationPrism.png"), tag="页面 · 魔素与灵气")
    vanilla_tip(img, 454, 262, 80, ["粘土坩埚", "炼金站", "按 P 查看图录"])
    # legend
    t2 = Text(img)
    t2.put(300, 322, "", font(12), C["pm"])
    t2.put(24, 336, "离线模拟：不是游戏内截图。两种悬停实际一次只出现一个。", font(13), hx("c8c0e0"))
    return img


# ---------- Research desk (wood + parchment) ----------

def wood_plank(a, x0, y0, x1, y1, seed=1, dark=False):
    rnd = random.Random(seed)
    base, hi, lo = (C["wn"], C["wN"], C["wK"]) if not dark else (C["wK"], C["wn"], C["cD"])
    a.rect(x0, y0, x1, y1, base)
    for y in range(y0, y1 + 1):
        if (y - y0) % 14 == 0:
            a.hline(x0, x1, y, lo)
        elif (y - y0) % 14 == 1:
            a.hline(x0, x1, y, hi if not dark else base)
    for _ in range((x1 - x0) * (y1 - y0) // 55):
        x = rnd.randrange(x0, x1)
        y = rnd.randrange(y0, y1)
        ln = rnd.randrange(4, 14)
        c = hi if rnd.random() < 0.5 else lo
        if (y - y0) % 14 in (0, 1):
            continue
        a.hline(x, min(x + ln, x1), y, c)


def parchment_sheet(a, x0, y0, x1, y1, seed=5):
    drop_shadow(a, x0, y0, x1, y1, 3)
    rnd = random.Random(seed)
    a.rect(x0, y0, x1, y1, C["pz"])
    for _ in range((x1 - x0) * (y1 - y0) // 12):
        a.px(rnd.randrange(x0, x1), rnd.randrange(y0, y1), C["pl"] if rnd.random() < 0.7 else C["pw"])
    for i in range(5):
        c = [C["pl"], C["pA"], C["pA"], C["pm"], C["pm"]][i]
        a.dither(x0 + i, y0 + i, x1 - i, y0 + i, C["pz"], c)
        a.dither(x0 + i, y1 - i, x1 - i, y1 - i, C["pz"], c)
        a.dither(x0 + i, y0 + i, x0 + i, y1 - i, C["pz"], c)
        a.dither(x1 - i, y0 + i, x1 - i, y1 - i, C["pz"], c)
    a.hline(x0, x1, y0, C["pa"]); a.hline(x0, x1, y1, C["pa"]); a.vline(x0, y0, y1, C["pa"]); a.vline(x1, y0, y1, C["pa"])
    for (x, y) in ((x0, y0), (x1, y0), (x0, y1), (x1, y1)):
        a.px(x, y, (0, 0, 0, 0))


def pin(a, x, y):
    a.d.ellipse([x - 2, y - 2, x + 2, y + 2], fill=C["bO"])
    a.d.ellipse([x - 1, y - 1, x + 1, y + 1], fill=C["red"])
    a.px(x - 1, y - 1, hx("ff8c98"))


def plaque(a, x0, y0, x1, y1, pressed=False):
    a.rect(x0, y0, x1, y1, C["bO"])
    a.rect(x0 + 1, y0 + 1, x1 - 1, y1 - 1, C["bB"])
    a.hline(x0 + 1, x1 - 1, y0 + 1, C["by"]); a.vline(x0 + 1, y0 + 1, y1 - 1, C["bg"])
    a.rect(x0 + 3, y0 + 3, x1 - 3, y1 - 3, C["bb"])
    a.dither(x0 + 3, y0 + 3, x1 - 3, y1 - 3, C["bb"], C["bB"], 1)
    for (x, y) in ((x0 + 2, y0 + 2), (x1 - 2, y0 + 2), (x0 + 2, y1 - 2), (x1 - 2, y1 - 2)):
        a.px(x, y, C["by"])


def hexagon(a, cx, cy, r, fill=None, outline=None):
    w = r * 0.866
    pts = [(cx, cy - r), (cx + w, cy - r / 2), (cx + w, cy + r / 2), (cx, cy + r), (cx - w, cy + r / 2), (cx - w, cy - r / 2)]
    pts = [(round(x), round(y)) for x, y in pts]
    a.poly(pts, fill=fill, outline=outline)
    return pts


def build_desk():
    W, H = 580, 352
    a = Art(W, H)
    backdrop(a, seed=9)
    # --- desk frame ---
    fx0, fy0, fx1, fy1 = 14, 10, 566, 338
    drop_shadow(a, fx0, fy0, fx1, fy1, 5)
    wood_plank(a, fx0, fy0, fx1, fy1, seed=2)
    a.rect(fx0, fy0, fx1, fy0 + 1, C["wK"]); a.rect(fx0, fy1 - 1, fx1, fy1, C["wK"])
    a.rect(fx0, fy0, fx0 + 1, fy1, C["wK"]); a.rect(fx1 - 1, fy0, fx1, fy1, C["wK"])
    a.hline(fx0 + 2, fx1 - 2, fy0 + 2, C["wT"]); a.vline(fx0 + 2, fy0 + 2, fy1 - 2, C["wt"])
    # inner dark inlay border
    a.rect(fx0 + 8, fy0 + 8, fx1 - 8, fy1 - 8, C["wK"])
    wood_plank(a, fx0 + 9, fy0 + 9, fx1 - 9, fy1 - 9, seed=4)
    # brass corner studs
    for (x, y) in ((fx0 + 4, fy0 + 4), (fx1 - 4, fy0 + 4), (fx0 + 4, fy1 - 4), (fx1 - 4, fy1 - 4)):
        a.d.ellipse([x - 3, y - 3, x + 3, y + 3], fill=C["bO"])
        a.d.ellipse([x - 2, y - 2, x + 2, y + 2], fill=C["bB"])
        a.px(x - 1, y - 1, C["by"])
    # --- title plaque (top left) and level/aura strip ---
    plaque(a, 26, 20, 112, 40)
    item_slot(a, 28, 22, load_item("Research/ResearchDeskItem.png"), size=17)
    a.rect(26, 44, 540, 45, C["wK"]); a.rect(26, 46, 540, 46, C["wt"])
    # --- left: note tray ---
    tx0, ty0, tx1, ty1 = 26, 52, 134, 284
    a.rect(tx0 - 1, ty0 - 1, tx1 + 1, ty1 + 1, C["wK"])
    wood_plank(a, tx0, ty0, tx1, ty1, seed=8, dark=True)
    a.hline(tx0, tx1, ty0, C["wK"]); a.vline(tx0, ty0, ty1, C["wK"])
    notes = ["镜", "山", "初阶字形", "字形之形", "世界字形", "草木", "晶体", "祈雨", "锚", "真名", "书斋", "字形深层 II"]
    slip_y = []
    for i, n in enumerate(notes):
        y = ty0 + 6 + i * 18
        slip_y.append(y)
        sel = (i == 4)
        deep = n.endswith("II")
        x0 = tx0 + 5 + (3 if sel else 0)
        x1 = tx1 - 14 + (3 if sel else 0)
        a.rect(x0, y + 1, x1, y + 15, C["wK"]) if False else None
        col = C["pz"] if not deep else hx("d8c8e8")
        a.rect(x0 + 1, y + 2, x1 + 1, y + 16, C["wK"])  # shadow
        a.rect(x0, y, x1, y + 14, col)
        a.hline(x0, x1, y, C["pw"] if not deep else hx("f0e4fa"))
        a.hline(x0, x1, y + 14, C["pm"] if not deep else hx("8a6aa8"))
        a.vline(x0, y, y + 14, C["pA"]); a.vline(x1, y, y + 14, C["pA"])
        a.px(x1 - 1, y + 1, C["pm"]); a.px(x1, y + 2, C["pm"]); a.px(x1, y + 1, (0, 0, 0, 0)) if False else None
        if sel:
            a.rect(x0 - 1, y - 1, x1 + 1, y + 15, C["bg"]); a.rect(x0, y, x1, y + 14, C["pz"])
            a.rect(x0, y, x0 + 2, y + 14, C["bB"])
        if deep:
            a.d.ellipse([x1 - 9, y + 3, x1 - 3, y + 9], fill=C["link_page"])
            a.px(x1 - 7, y + 4, hx("c08af0"))
    # scrollbar
    a.rect(tx1 - 9, ty0 + 5, tx1 - 3, ty1 - 5, C["wK"])
    a.rect(tx1 - 8, ty0 + 6, tx1 - 4, ty0 + 90, C["bB"])
    a.hline(tx1 - 8, tx1 - 4, ty0 + 6, C["by"])
    # --- centre: parchment sheet with the hex board ---
    sx0, sy0, sx1, sy1 = 146, 52, 352, 284
    parchment_sheet(a, sx0, sy0, sx1, sy1)
    pin(a, sx0 + 6, sy0 + 6); pin(a, sx1 - 6, sy0 + 6)
    rows = [4, 5, 6, 7, 6, 5, 4]
    R = 15
    wcell = R * 0.866 * 2
    pitch = R * 1.5
    ccx = (sx0 + sx1) / 2
    ccy = (sy0 + sy1) / 2 + 2
    cells = {}
    placed = {(2, 1): "火", (2, 2): "火", (3, 1): "土", (3, 2): "律", (3, 3): "生", (4, 2): "水", (3, 4): "育", (2, 3): "生", (4, 3): "水", (1, 2): "虚", (4, 1): "风"}
    anchors = {(2, 1), (4, 3), (3, 4), (1, 2)}
    for ri, n in enumerate(rows):
        for ci in range(n):
            cx = ccx + (ci - (n - 1) / 2) * wcell
            cy = ccy + (ri - 3) * pitch
            cells[(ri, ci)] = (cx, cy)
    for (ri, ci), (cx, cy) in cells.items():
        k = placed.get((ri, ci))
        hexagon(a, cx, cy, R - 1, fill=C["pl"] if k is None else None, outline=C["pm"] if k is None else C["ink2"])
    for (ri, ci), (cx, cy) in cells.items():
        k = placed.get((ri, ci))
        if k:
            gem(a, round(cx), round(cy), k, r=R - 3)
        if (ri, ci) in anchors:
            a.d.ellipse([round(cx) - 10, round(cy) - 10, round(cx) + 10, round(cy) + 10], outline=C["gold"])
    # ink connecting lines between some placed neighbours
    def link(c1, c2):
        (x1_, y1_), (x2_, y2_) = cells[c1], cells[c2]
        a.d.line([round(x1_), round(y1_), round(x2_), round(y2_)], fill=C["ink2"])
    link((2, 1), (2, 2)); link((2, 2), (3, 2)); link((3, 2), (3, 3)); link((3, 3), (3, 4)); link((3, 2), (3, 1))
    hover_cell = (3, 2)
    # --- right: instructions scrap + button plaques ---
    nx0, ny0, nx1, ny1 = 364, 52, 554, 184
    parchment_sheet(a, nx0, ny0, nx1, ny1, seed=11)
    pin(a, nx0 + 8, ny0 + 6)
    for i, y in enumerate((196, 224, 252)):
        plaque(a, 364, y, 554, y + 22)
    # --- bottom: aspect tray (centre column only; never reaches the button column) ---
    ax0, ay0, ax1, ay1 = 26, 292, 352, 330
    a.rect(ax0 - 1, ay0 - 1, ax1 + 1, ay1 + 1, C["wK"])
    wood_plank(a, ax0, ay0, ax1, ay1, seed=12, dark=True)
    keys = list(ASPECTS.keys())
    step = (ax1 - ax0 - 8) / 10
    gem_pos = {}
    for i, k in enumerate(keys):
        cx = round(ax0 + 4 + step * (i + 0.5))
        cy = ay0 + 14
        a.d.ellipse([cx - 11, cy - 11, cx + 11, cy + 11], fill=C["wK"])
        a.d.ellipse([cx - 10, cy - 10, cx + 10, cy + 10], outline=C["bb"])
        gem(a, cx, cy, k, r=9, raised=(k == "生"))
        gem_pos[k] = (cx, cy)
    # right-bottom plaque row sits in the button column, with its own margin
    a.rect(364, 280, 554, 280, C["wK"])

    img = a.finish()
    t = Text(img)
    F = font(17); FB = font(17, True); FS = font(14); FM = font(16)
    t.put(52, 22, "研究桌", font(20, True), C["pw"], shadow=C["bO"])
    t.put(150, 26, "1 级桌 · 灵气 246", font(15), hx("f2e6c4"), shadow=C["wK"])
    t.put(tx0 + 4, 40, "", FS, C["pw"])
    for i, n in enumerate(notes):
        sel = (i == 4)
        deep = n.endswith("II")
        w = t.width(n, FM)
        t.put(tx0 + 5 + (3 if sel else 0) + 4, slip_y[i] + 0, n, FM, C["ink"] if not deep else hx("3a1c5a"))
    # instructions
    paras = ["把所有锚点连起来。相邻两格是同一魔素、在魔素环上相邻、或是复合魔素和它的一个母魔素时相连。左键放下选中的魔素，右键拿掉。完成时每个放下的格花 1 点该魔素。"]
    segs = [(paras[0], None)]
    t.put(nx0 + 10, ny0 + 5, "世界字形", font(19, True), C["gold"])
    layout(t, nx0 + 10, ny0 + 22, nx1 - nx0 - 20, 12, [("把所有", None), ("锚点", "page"), ("连起来。相邻两格是同一", None), ("魔素", "page"), ("、在魔素环上相邻、或是复合魔素和它的一个母魔素时相连。左键放下选中的魔素，右键拿掉。完成时每个放下的格花 1 点该魔素。", None)], F)
    for y, label in zip((196, 224, 252), ("完成研究", "辅助完成（花费 ×2）", "清空")):
        w = t.width(label, FM)
        t.put(364 + (190 - w) / 2, y + 3, label, FM, C["pw"], shadow=C["bO"])
    # aspect counts
    counts = [100, 99, 70, 93, 101, 100, 49, 114, 0, 0]
    for k, n in zip(keys, counts):
        cx, cy = gem_pos[k]
        s = str(n)
        w = t.width(s, FS)
        t.put(cx - w / 2, cy + 11, s, FS, C["pz"], shadow=C["wK"])
    # hover card on the aspect gem 生
    cx, cy = gem_pos["生"]
    cd = Art(1, 1)
    card(img, t, cx - 12, cy - 78, 150, 58, "生 · 母魔素", "与“育”相邻时相连。余 101 点。", icon=None, tag="魔素")
    # hover on a hex cell is out of scope; show the pressed/hover band under the selected note instead
    t.put(22, 340, "离线模拟：不是游戏内截图。", font(13), hx("c8c0e0"))
    return img


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    c = build_codex()
    d = build_desk()
    c.save(OUT / "m3-ui-mock-codex.png")
    d.save(OUT / "m3-ui-mock-desk.png")
    gap = 12
    both = Image.new("RGBA", (c.width, c.height + d.height + gap), (14, 12, 30, 255))
    both.alpha_composite(c, (0, 0))
    both.alpha_composite(d, (0, c.height + gap))
    both.save(OUT / "m3-ui-mock.png")
    print("wrote", OUT, both.size)


if __name__ == "__main__":
    main()
