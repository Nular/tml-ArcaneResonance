"""M4 art: shared helpers. Everything is written under docs/art/m4/<category>/ (never Content/).

1 art px = 2x2 texture px, alpha only 0/255, light from the top left, outline = the material's darkest colour.
Every sprite is a hand-typed character grid at art resolution with its own small local palette (pal("k=rrggbb ...")),
so the characters are plain ASCII and mean one thing inside one sprite.
Run:  python tools/art/m4_build.py [set ...]      (sets: sigils items ui glyphs ...)
"""
import math
import sys
from pathlib import Path
from PIL import Image, ImageDraw

sys.path.insert(0, str(Path(__file__).resolve().parent))
from pxlib import hx, art, up, check, tile_sheet, ROOT  # noqa: E402

OUT = ROOT / "docs/art/m4"
REFS = ROOT / "tools/art/refs"
MANIFEST = []   # dicts: rel, size, frames, use, future, group, ok


def pal(spec):
    d = {}
    for t in spec.split():
        k, v = t.split("=")
        d[k] = hx(v)
    return d


def rows_pad(rows, fill="."):
    w = max(len(r) for r in rows)
    return [r.ljust(w, fill) for r in rows]


def A(rows, p, name="?"):
    """Art-res RGBA image from a char grid (rows are right-padded with '.')."""
    return art(rows_pad(rows), p, name=name)


def I(rows, p, name="?"):
    """2x texture image from a char grid."""
    return up(A(rows, p, name))


def record(cat, name, im, frames, use, future, group, lint=True):
    rel = f"{cat}/{name}.png"
    p = OUT / rel
    p.parent.mkdir(parents=True, exist_ok=True)
    im.save(p)
    ok = check(im, rel) if lint else True
    MANIFEST.append(dict(rel=rel, size=f"{im.width}x{im.height}", frames=frames, use=use, future=future, group=group, ok=ok))
    return im


def load(path):
    return Image.open(path).convert("RGBA")


def outline(im, colour, diag=False):
    """Outline painted on transparent pixels next to opaque ones (4-neighbour; diag=True also 8-neighbour)."""
    px = im.load(); w, h = im.size; out = im.copy(); po = out.load()
    nb = ((1, 0), (-1, 0), (0, 1), (0, -1)) + (((1, 1), (-1, -1), (1, -1), (-1, 1)) if diag else ())
    for y in range(h):
        for x in range(w):
            if px[x, y][3]:
                continue
            for dx, dy in nb:
                nx, ny = x + dx, y + dy
                if 0 <= nx < w and 0 <= ny < h and px[nx, ny][3]:
                    po[x, y] = colour
                    break
    return out


def pad(im, l=0, t=0, r=0, b=0):
    o = Image.new("RGBA", (im.width + l + r, im.height + t + b), (0, 0, 0, 0))
    o.paste(im, (l, t))
    return o


def blank(w, h, ch="."):
    return [[ch] * w for _ in range(h)]


def put(g, rows, x0, y0, skip="."):
    for y, r in enumerate(rows):
        for x, ch in enumerate(r):
            if ch != skip and 0 <= y0 + y < len(g) and 0 <= x0 + x < len(g[0]):
                g[y0 + y][x0 + x] = ch
    return g


def rows_of(g):
    return ["".join(r) for r in g]


def ctr(rows, w):
    out = []
    for r in rows:
        left = (w - len(r)) // 2
        out.append("." * left + r + "." * (w - len(r) - left))
    return out


def poly(w, h, pts):
    """bool grid: art pixels whose centre lies inside the polygon pts (art coords, floats)."""
    def inside(x, y):
        c = False
        n = len(pts)
        for i in range(n):
            x1, y1 = pts[i]; x2, y2 = pts[(i + 1) % n]
            if (y1 > y) != (y2 > y) and x < (x2 - x1) * (y - y1) / (y2 - y1) + x1:
                c = not c
        return c
    return [[inside(x + 0.5, y + 0.5) for x in range(w)] for y in range(h)]


# ----------------------------------------------------------------------------------------- medallions and buff frames
def medallion(bg, sym_rows, sym_pal, ring="gold"):
    """30x30 seal item: 15x15 art medallion like Content/Ritual/Arcana/*Sigil.png. ring: 'gold' (sigil) or 'silver' (ward).
    bg = (dark, lite) hex strings; sym_rows = 7x7 (or smaller, centred) char grid."""
    rp = {
        "gold": ("3d2114", "ffe08a", "e0aa48", "7a4520"),
        "silver": ("262236", "c4c0d6", "9690ae", "6e6888"),
    }[ring]
    o, lt, md, sh = (hx(v) for v in rp)
    dark, lite = hx(bg[0]), hx(bg[1])
    im = Image.new("RGBA", (15, 15), (0, 0, 0, 0)); px = im.load()
    for y in range(15):
        for x in range(15):
            d = math.hypot(x - 7, y - 7); lit = (x - 7) + (y - 7)
            if d > 7.3:
                continue
            if d > 6.4 or 4.6 < d <= 5.3:
                px[x, y] = o
            elif d > 5.3:
                px[x, y] = lt if lit < -4 else md if lit < 3 else sh
            else:
                px[x, y] = lite if lit < -1 else dark
    w = max(len(r) for r in sym_rows); h = len(sym_rows)
    sym = A(sym_rows, sym_pal, "medallion-symbol")
    im.alpha_composite(sym, (7 - w // 2, 7 - h // 2))
    return up(im)


def buff_frame(ramp4):
    """16x16 art buff frame: 1 art px pure black rim (vanilla debuff rule), diagonal 4-step fill, light top left."""
    im = Image.new("RGBA", (16, 16), (0, 0, 0, 255)); px = im.load()
    c = [hx(v) for v in ramp4]
    for y in range(1, 15):
        for x in range(1, 15):
            s = x + y
            px[x, y] = c[3] if s < 9 else c[2] if s < 17 else c[1] if s < 23 else c[0]
    return im


def debuff(ramp4, sym_rows, sym_pal, outline_hex, at=None):
    """32x32 counter-debuff icon: buff frame + outlined symbol (sym_rows up to 12x12)."""
    im = buff_frame(ramp4)
    s = A(sym_rows, sym_pal, "debuff-symbol")
    g = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
    ox, oy = at if at else ((16 - s.width) // 2, (16 - s.height) // 2)
    g.alpha_composite(s, (ox, oy))
    im.alpha_composite(outline(g, hx(outline_hex)))
    return up(im)


# ----------------------------------------------------------------------------------------- comparison sheets
BGS = [(118, 160, 222), (40, 34, 30), (14, 16, 32)]  # sky, cave, night


def comparison(out, ours, refs, rows=((2, 0), (2, 2)), wrap=1500, title=None):
    """ours / refs: lists of (label, Image). Each band = (zoom, background index); ours (marked *) first, then vanilla."""
    items = [(n, i, True) for n, i in ours] + [(n, i, False) for n, i in refs]
    pad_ = 8
    bands = []
    for z, bgi in rows:
        lines, cur, w = [], [], pad_
        for it in items:
            iw = it[1].width * z + pad_
            if cur and w + iw > wrap:
                lines.append(cur); cur, w = [], pad_
            cur.append(it); w += iw
        lines.append(cur)
        bands.append((z, bgi, lines))
    hs = [[max(i.height for _, i, _ in ln) * z + 2 * pad_ + 10 for ln in lines] for z, _, lines in bands]
    H = sum(sum(h) for h in hs)
    sheet = Image.new("RGBA", (wrap, H), (0, 0, 0, 255)); d = ImageDraw.Draw(sheet)
    y = 0
    for (z, bgi, lines), hl in zip(bands, hs):
        for ln, h in zip(lines, hl):
            d.rectangle([0, y, wrap, y + h], fill=BGS[bgi] + (255,))
            x = pad_
            for n, i, mine in ln:
                b = i.resize((i.width * z, i.height * z), Image.NEAREST)
                sheet.alpha_composite(b, (x, y + h - pad_ - b.height))
                if (z, bgi) == rows[0]:
                    d.text((x, y + 1), ("*" if mine else "") + n[: max(2, (i.width * z + pad_) // 6)], fill=(255, 255, 255, 255))
                x += b.width + pad_
            y += h
    sheet.save(out)
    return sheet


def ref(name):
    return load(REFS / f"{name}.png")


def tint(im, rgb, strength=1.0):
    """Multiply-tint a grey sprite the way code does (Item.color / light.MultiplyRGB) - for previews only."""
    px = im.load(); out = im.copy(); po = out.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]
            if a:
                po[x, y] = (int(r * rgb[0] / 255), int(g * rgb[1] / 255), int(b * rgb[2] / 255), 255)
    return out
