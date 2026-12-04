"""M3 round 3 art: shared helpers. Everything is written under docs/art/m3r3/ (never Content/).

1 art px = 2x2 texture px, alpha only 0/255, light from the top left, outline = the material's darkest colour.
Run the sets from the repo root:  python tools/art/m3r3_build.py [set ...]
"""
import random
from pathlib import Path
from PIL import Image

import sprites6 as s6
from pxlib import hx, art, up, check, tile_sheet, strip, ROOT

OUT = ROOT / "docs/art/m3r3"
REFS = ROOT / "tools/art/refs"

P3 = dict(s6.P6)
_NEW = {
    # rust, dark -> bright
    "か": "3a1408", "き": "7a3010", "く": "b05a1c", "け": "d98a3c", "こ": "f8d08a",
    # mist (cool grey-teal)
    "さ": "2a3e48", "し": "56788a", "す": "8cb0be", "せ": "c4e0e8", "そ": "f0fcff",
    # bone
    "た": "4a4036", "ち": "8a7c68", "つ": "c8bca4", "て": "ece4d0", "と": "fffaf0",
    # pink crystal
    "な": "5a1a5a", "に": "a03a9a", "ぬ": "e070c8", "ね": "ffa8e8", "の": "fff0fc",
    # grove jade
    "は": "0c3a2c", "ひ": "1a6a48", "ふ": "3aa066", "へ": "7ad890", "ほ": "d4fcc8",
    # sun gold
    "ま": "5a2008", "み": "b05a10", "む": "f0a020", "め": "ffd850", "も": "fff4b0",
    # discord violet / acid
    "や": "180a2c", "ゆ": "3c1a5c", "よ": "6a2a98", "ら": "a05ad8", "り": "d8a0ff",
    "る": "7a9a20", "れ": "c8e83c", "ろ": "f4ff9a",
    # deep soil
    "わ": "20140e", "ん": "3e2618", "ア": "5a3a24", "イ": "7e5434", "ウ": "a47a4c",
    # steel blue
    "エ": "181c2c", "オ": "34425e", "カ": "5c70a0", "キ": "98b0dc", "ク": "d8e8ff",
    # crimson
    "ケ": "2c0610", "コ": "6a1426", "サ": "b02838", "シ": "f06070", "ス": "ffb0b8",
    # periwinkle
    "セ": "1a1648", "ソ": "3a3a90", "タ": "6a68d0", "チ": "a8a8f8", "ツ": "e0e0ff",
    # warm lava
    "テ": "5a0c04", "ト": "c02c0c", "ナ": "f06a14", "ニ": "ffb030", "ヌ": "fff0a0",
    # spirit teal-white
    "ネ": "10404a", "ノ": "2a8890", "ハ": "6cd0c8", "ヒ": "b8f4ec", "フ": "f0fffc",
}
P3.update({k: hx(v) for k, v in _NEW.items()})

MANIFEST = []  # dicts: rel, size, frames, src, use, future


def A(rows, name="?", pal=None):
    return art(rows, pal or P3, name=name)


def ctr(rows, w):
    """Centre every row of a hand-typed grid inside w columns (shortcut: asymmetric shading is typed in the row itself)."""
    out = []
    for r in rows:
        left = (w - len(r)) // 2
        out.append("." * left + r + "." * (w - len(r) - left))
    return out


def record(rel, im, frames, src, use, future, lint=True):
    p = OUT / rel
    p.parent.mkdir(parents=True, exist_ok=True)
    im.save(p)
    ok = check(im, rel) if lint else True
    MANIFEST.append(dict(rel=rel, size=f"{im.width}x{im.height}", frames=frames, src=src, use=use, future=future, ok=ok))
    return im


def recolor(rows, mapping):
    return ["".join(mapping.get(ch, ch) for ch in r) for r in rows]


def stack_v(frames, gap=0):
    h = sum(f.height for f in frames) + gap * (len(frames) - 1)
    s = Image.new("RGBA", (frames[0].width, h), (0, 0, 0, 0))
    y = 0
    for f in frames:
        s.paste(f, (0, y)); y += f.height + gap
    return s


def strip_h(frames, gap=0):
    w = sum(f.width for f in frames) + gap * (len(frames) - 1)
    s = Image.new("RGBA", (w, max(f.height for f in frames)), (0, 0, 0, 0))
    x = 0
    for f in frames:
        s.paste(f, (x, 0)); x += f.width + gap
    return s


def npc_sheet(frames, pad=2):
    """Vanilla NPC sheet: frames stacked, 2 px of padding under each frame."""
    h = frames[0].height + pad
    s = Image.new("RGBA", (frames[0].width, h * len(frames)), (0, 0, 0, 0))
    for i, f in enumerate(frames):
        s.paste(f, (0, i * h))
    return s


def outline(im, colour, over=None):
    """Outline (4-neighbour) painted on transparent pixels next to opaque ones."""
    px = im.load(); w, h = im.size; out = im.copy(); po = out.load()
    for y in range(h):
        for x in range(w):
            if px[x, y][3]:
                continue
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + dx, y + dy
                if 0 <= nx < w and 0 <= ny < h and px[nx, ny][3]:
                    po[x, y] = colour
                    break
    return out


def pad(im, l=0, t=0, r=0, b=0):
    o = Image.new("RGBA", (im.width + l + r, im.height + t + b), (0, 0, 0, 0))
    o.paste(im, (l, t))
    return o


def rn(c, n=0, s=1):
    """Deterministic noise in 0..1 for the art pixel of ctx c; s = cell size (art px) for clumpy noise."""
    return random.Random(f'{c.X // s},{c.Y // s},{n}').random()


BGS = [(118, 160, 222), (40, 34, 30), (14, 16, 32)]  # sky, cave, night


def load(path):
    return Image.open(path).convert("RGBA")


def comparison(out, ours, refs, rows=((1, 0), (1, 1), (1, 2), (2, 0), (2, 1)), label=True, wrap=1500):
    """ours / refs: lists of (label, Image). Each row is (zoom, background index). Ours (marked *) first, then vanilla.
    Items wrap onto extra lines when a row would be wider than `wrap`."""
    from PIL import ImageDraw
    items = [(n, i, True) for n, i in ours] + [(n, i, False) for n, i in refs]
    pad_ = 8
    bands = []
    for z, bgi in rows:
        lines, cur, w = [], [], pad_
        for it in items:
            iw = it[1].width * z + pad_
            if cur and w + iw > wrap:
                lines.append(cur); cur, w = [], pad_
            cur.append(it); w += iw + (14 if it[2] and (not items[items.index(it) + 1:] or not items[items.index(it) + 1][2]) else 0)
        lines.append(cur)
        bands.append((z, bgi, lines))
    W = wrap
    hs = [[max(i.height for _, i, _ in ln) * z + 2 * pad_ + 10 for ln in lines] for z, _, lines in bands]
    H = sum(sum(h) for h in hs)
    sheet = Image.new("RGBA", (W, H), (0, 0, 0, 255)); d = ImageDraw.Draw(sheet)
    y = 0
    for (z, bgi, lines), hl in zip(bands, hs):
        for ln, h in zip(lines, hl):
            d.rectangle([0, y, W, y + h], fill=BGS[bgi] + (255,))
            x = pad_
            for k, (n, i, mine) in enumerate(ln):
                b = i.resize((i.width * z, i.height * z), Image.NEAREST)
                sheet.alpha_composite(b, (x, y + h - pad_ - b.height))
                if label and (z, bgi) == rows[0]:
                    d.text((x, y + 1), ("*" if mine else "") + n[: max(2, (i.width * z + pad_) // 6)], fill=(255, 255, 255, 255))
                x += b.width + pad_
                if mine and (k + 1 == len(ln) or not ln[k + 1][2]):
                    x += 14
            y += h
    sheet.save(out)
    print("wrote", out, sheet.size)

# ---------------------------------------------------------------- terrain sheets (vanilla 16x15 layout) and walls
def _template():
    tpl = Image.open(REFS / "ExampleBlock.png").convert("RGBA"); tp = tpl.load()
    OUTSIDE = {(247, 119, 249), (18, 18, 46)}
    EDGE = {(45, 46, 77), (69, 71, 94)}
    MERGE = {(114, 81, 56), (151, 107, 75)}
    aw, ah = tpl.width // 2, tpl.height // 2
    cls = [[("out" if tp[x * 2, y * 2][:3] in OUTSIDE else "edge" if tp[x * 2, y * 2][:3] in EDGE
             else "merge" if tp[x * 2, y * 2][:3] in MERGE else "in") for x in range(aw)] for y in range(ah)]
    for fy in range(15):
        for fx in range(16):
            x0, y0 = fx * 9, fy * 9
            keep = set(); stack = []
            for y in range(y0, y0 + 8):
                for x in range(x0, x0 + 8):
                    if cls[y][x] == "edge" and (x in (x0, x0 + 7) or y in (y0, y0 + 7)):
                        stack.append((x, y))
            while stack:
                p = stack.pop()
                if p in keep:
                    continue
                keep.add(p)
                for dx in (-1, 0, 1):
                    for dy in (-1, 0, 1):
                        q = (p[0] + dx, p[1] + dy)
                        if x0 <= q[0] < x0 + 8 and y0 <= q[1] < y0 + 8 and cls[q[1]][q[0]] == "edge" and q not in keep:
                            stack.append(q)
            for y in range(y0, y0 + 8):
                for x in range(x0, x0 + 8):
                    if cls[y][x] == "edge" and (x, y) not in keep:
                        cls[y][x] = "in"
    return cls, aw, ah


_CLS = None


def terrain_sheet(painter, seed=1):
    """288x270 tile sheet. painter(ctx) -> RGBA tuple for each art pixel; ctx has x,y (frame-local 0-7), X,Y (sheet),
    k ('edge'|'merge'|'in'), d (art px distance to the nearest exposed edge, 0 = touching it), rnd, fx, fy, nb(dx,dy)."""
    global _CLS
    if _CLS is None:
        _CLS = _template()
    cls, aw, ah = _CLS
    rnd = random.Random(seed)
    im = Image.new("RGBA", (aw, ah), (0, 0, 0, 0)); px = im.load()

    def at(x, y):
        return cls[y][x] if 0 <= x < aw and 0 <= y < ah else "out"

    class Ctx:
        pass

    for fy in range(15):
        for fx in range(16):
            x0, y0 = fx * 9, fy * 9
            for y in range(8):
                for x in range(8):
                    X, Y = x0 + x, y0 + y
                    k = cls[Y][X]
                    if k == "out":
                        continue
                    d = 9
                    if k == "in":
                        for r in range(1, 5):
                            if any(at(X + dx, Y + dy) in ("edge",) for dx in range(-r, r + 1) for dy in range(-r, r + 1)
                                   if max(abs(dx), abs(dy)) == r):
                                d = r - 1; break
                    c = Ctx(); c.x, c.y, c.X, c.Y, c.k, c.d, c.rnd, c.fx, c.fy = x, y, X, Y, k, d, rnd, fx, fy
                    c.nb = lambda dx, dy, X=X, Y=Y: at(X + dx, Y + dy)
                    px[X, Y] = painter(c)
    return up(im)


def terrain_mock(sheet, shape):
    """Assemble a small landscape from a terrain sheet for the preview. shape: list of strings, '#' = block.
    The frame for each block is the one in the template whose exposed sides match its free neighbours (diagonals ignored)."""
    global _CLS
    if _CLS is None:
        _CLS = _template()
    cls, aw, ah = _CLS
    best = {}
    for fy in range(15):
        for fx in range(16):
            x0, y0 = fx * 9, fy * 9
            e = lambda xs, ys: sum(1 for x in xs for y in ys if cls[y0 + y][x0 + x] == "edge")
            sig = (e(range(1, 7), [0]) >= 5, e(range(1, 7), [7]) >= 5, e([0], range(1, 7)) >= 5, e([7], range(1, 7)) >= 5)
            tot = sum(1 for y in range(8) for x in range(8) if cls[y0 + y][x0 + x] == "edge") + 100 * sum(1 for y in range(8) for x in range(8) if cls[y0 + y][x0 + x] == "merge")
            if sig not in best or tot < best[sig][0]:
                best[sig] = (tot, fx, fy)
    h, w = len(shape), len(shape[0])
    out = Image.new("RGBA", (w * 16, h * 16), (0, 0, 0, 0))
    for y, row in enumerate(shape):
        for x, ch in enumerate(row):
            if ch != "#":
                continue
            nb = lambda dx, dy: 0 <= x + dx < w and 0 <= y + dy < h and shape[y + dy][x + dx] == "#"
            sig = (not nb(0, -1), not nb(0, 1), not nb(-1, 0), not nb(1, 0))
            _, fx, fy = best.get(sig, best[(False, False, False, False)])
            out.alpha_composite(sheet.crop((fx * 18, fy * 18, fx * 18 + 16, fy * 18 + 16)), (x * 16, y * 16))
    return out


def _wall_classes():
    im = Image.open(REFS / "ExampleWall.png").convert("RGBA")
    M = {(129, 148, 154): "a", (89, 106, 114): "g", (18, 18, 46): "F", (69, 71, 94): "k"}
    cols, rows = im.width // 36, im.height // 36
    cells = {}
    for cy in range(rows):
        for cx in range(cols):
            g = [[None] * 16 for _ in range(16)]
            for y in range(16):
                for x in range(16):
                    p = im.getpixel((cx * 36 + x * 2, cy * 36 + y * 2))
                    g[y][x] = M.get(p[:3]) if p[3] == 255 and p[:3] in M else None
            cells[cx, cy] = g
    for g in cells.values():  # template marker dots inside a frame are body, not outline
        for y in range(1, 15):
            for x in range(1, 15):
                if g[y][x] == "F" and all(g[y + dy][x + dx] is not None for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                    g[y][x] = "a"
    return cells, cols, rows


def wall_sheet(body, rim_dark, rim_mid, rim_corner):
    """468x180 wall sheet. body(x, y) -> colour for art pixel x,y of the 16x16 frame (period 16 so neighbours match)."""
    cells, cols, rows = _wall_classes()
    im = Image.new("RGBA", (cols * 18, rows * 18), (0, 0, 0, 0)); px = im.load()
    for (cx, cy), g in cells.items():
        for y in range(16):
            for x in range(16):
                k = g[y][x]
                if k is None:
                    continue
                px[cx * 18 + x, cy * 18 + y] = (rim_dark if k == "F" else rim_corner if k == "k" else rim_mid if k == "g" else body(x, y))
    return up(im)


# ---------------------------------------------------------------- grid helpers (char grids at art resolution)
def blank(w, h):
    return [["."] * w for _ in range(h)]


def put(g, rows, x0, y0, skip="."):
    for y, r in enumerate(rows):
        for x, ch in enumerate(r):
            if ch != skip and 0 <= y0 + y < len(g) and 0 <= x0 + x < len(g[0]):
                g[y0 + y][x0 + x] = ch
    return g


def rows_of(g):
    return ["".join(r) for r in g]


def disc(n, dark, mid, lit, hi=None, m=None):
    """Round shaded disc n px across (m rows tall, default n): dark rim, lit upper-left, one highlight."""
    m = m or n
    g = blank(n, m)
    for y in range(m):
        for x in range(n):
            dx, dy = (x + 0.5 - n / 2) / (n / 2), (y + 0.5 - m / 2) / (m / 2)
            d = dx * dx + dy * dy
            if d > 1:
                continue
            if d > 0.62:
                g[y][x] = dark
            else:
                s = dx + dy
                g[y][x] = lit if s < -0.55 else mid if s < 0.35 else dark if s > 1.0 else mid if False else mid
    if hi:
        g[max(1, m // 4)][max(1, n // 4)] = hi
    return rows_of(g)


def gear(n, teeth_ch, body, hole, tooth=2):
    """Gear: disc of body chars (dark, mid, lit) with square teeth round the rim and a centre hole."""
    c = n // 2
    g = blank(n, n)
    r_out = n / 2 - 1.0
    for y in range(n):
        for x in range(n):
            dx, dy = x - (n - 1) / 2, y - (n - 1) / 2
            d = (dx * dx + dy * dy) ** 0.5
            if d <= r_out - 1:
                s = dx + dy
                g[y][x] = body[2] if s < -r_out * 0.5 else body[1] if s < r_out * 0.45 else body[0]
            elif d <= r_out + 0.3 and (abs(dx) < 1.0 or abs(dy) < 1.0 or abs(abs(dx) - abs(dy)) < 0.9):
                g[y][x] = teeth_ch
    for y in range(n):
        for x in range(n):
            dx, dy = x - (n - 1) / 2, y - (n - 1) / 2
            if (dx * dx + dy * dy) ** 0.5 <= n / 6.5:
                g[y][x] = hole
    return rows_of(g)

# ---------------------------------------------------------------- mask-shaded blobs (monsters, crystals, clouds)
def mask(w, h, fn):
    return [[bool(fn(x + 0.5, y + 0.5)) for x in range(w)] for y in range(h)]


def shaded(m, ramp, rim=None, hi=None):
    """m: bool grid. ramp = 4 palette keys dark..light. Lit from the top left: a pixel with an empty neighbour above or to the
    left steps up one level, below or to the right steps down, the interior follows a soft diagonal. rim = outline key."""
    h, w = len(m), len(m[0])
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0)); px = im.load()
    at = lambda x, y: 0 <= x < w and 0 <= y < h and m[y][x]
    for y in range(h):
        for x in range(w):
            if not m[y][x]:
                continue
            s = (x / max(1, w - 1) + y / max(1, h - 1)) / 2
            t = 3 if s < 0.28 else 2 if s < 0.58 else 1 if s < 0.88 else 0
            if not at(x, y - 1) or not at(x - 1, y):
                t = min(3, t + 1)
            elif not at(x, y + 1) or not at(x + 1, y):
                t = max(0, t - 1)
            px[x, y] = P3[ramp[t]]
    if hi:
        for (x, y) in hi:
            if 0 <= x < w and 0 <= y < h and m[y][x]:
                px[x, y] = P3["w"]
    if rim:
        im = outline(pad(im, 1, 1, 1, 1), P3[rim])
    return im


def stamp(im, rows, x, y, pal=None):
    im.alpha_composite(art(rows, pal or P3, name="stamp"), (x, y))
    return im