"""F3: Scholar and Witch town NPC sheets redrawn in the vanilla town-NPC look.

40x1400 = 25 frames of 40x56 (FrameCount 25, AnimationType = Guide), plus 26x26 head icons. Art-pixel grid 20x28, x2.
Vanilla town NPCs (measured from the local Terraria install, see docs/dev/m2/f3-npc-art.md) are NOT profile views:
a three-quarter front view facing left, head about 10-12 art px wide, two eyes, arms hanging at the sides, a 13-16 art px
wide and 22-25 tall silhouette, about 25-35 colours, one dark outline per material, light from the top left.

Run from the repo root:
  python tools/art/npc_f3.py sample    preview sheets only (tools/art/cmp_f3_*.png), writes no Content file
  python tools/art/npc_f3.py           writes the 4 pngs under Content/Npcs
Frame roles (checked against the vanilla Merchant sheet, which has the same 25 frames):
  0 stand, 1-15 walk (body bobs up 1 art px on 3-5 and 10-12), 16 arm out low, 17 arm out forward, 18 sit,
  19 blink, 20 talk (mouth open), 21-24 throw (arm up, up-forward, forward, down-forward).
"""
import math
import sys
from PIL import Image
from pxlib import hx, up, save, check, ROOT

W, H = 20, 28
BOB = {3, 4, 5, 10, 11, 12}


def ramp(chars, cols):
    return {c: hx(v) for c, v in zip(chars, cols)}


def pal(*parts):
    p = {}
    for q in parts:
        p.update(q)
    return p


# Letters are shared by both NPCs, only the colours differ. Every ramp runs dark -> light.
# A-D robe/hat, e-h trim 1, 1-4 trim 2, p-s hair, t-w beard, k-n skin, x-z boots, W/P eye, M mouth.
SKIN = ramp("klmn", ["6e3220", "b85a38", "ee8a5c", "ffb892"])
BOOT = ramp("xyz", ["1c1612", "3a2c26", "5e4a3e"])
EYE = {"W": hx("f6f2ff"), "P": hx("1a1626"), "M": hx("a43a34")}

SCHOLAR = pal(
    ramp("ABCD", ["1a1840", "2a2c7a", "4052b4", "6c88e4"]),
    ramp("efgh", ["5a3612", "a8701e", "e0aa3c", "ffe494"]),
    ramp("1234", ["3a2a14", "7a5420", "b88a34", "e8c260"]),
    ramp("pqrs", ["48486a", "7a7aa2", "b0b0d2", "e2e2f4"]),
    ramp("tuvw", ["70708e", "a8a8c6", "dcdcee", "f8f8ff"]),
    SKIN, BOOT, EYE)

WITCH = pal(
    ramp("ABCD", ["120a22", "30194f", "54318a", "7e52bc"]),
    ramp("efgh", ["7a1c10", "c83c18", "f07a28", "ffd070"]),
    ramp("1234", ["0e3418", "1f6a2c", "3aa042", "86d460"]),
    ramp("pqrs", ["4a0c1c", "921c30", "c43a50", "ee7080"]),
    ramp("tuvw", ["70708e", "a8a8c6", "dcdcee", "f8f8ff"]),
    SKIN, BOOT, EYE)

GROUPS = ["ABCD", "efgh", "1234", "pqrs", "tuvw", "klmn", "xyz"]


def layer(rows, palette, name="?"):
    n = max(len(r) for r in rows)
    im = Image.new("RGBA", (n, len(rows)), (0, 0, 0, 0)); px = im.load()
    for y, r in enumerate(rows):
        for x, ch in enumerate(r):
            if ch in ". ":
                continue
            if ch not in palette:
                raise ValueError(f"{name}: unknown '{ch}' at {x},{y}")
            px[x, y] = palette[ch]
    return im


def outline(im, palette):
    """One outline pixel (4-neighbour) around the silhouette, in the darkest tone of the touching material."""
    dark = {}
    for g in GROUPS:
        for c in g:
            dark[palette[c]] = palette[g[0]]
    px = im.load(); w, h = im.size
    out = im.copy(); op = out.load()
    for y in range(h):
        for x in range(w):
            if px[x, y][3]:
                continue
            for dx, dy in ((0, 1), (-1, 0), (1, 0), (0, -1)):
                nx, ny = x + dx, y + dy
                if 0 <= nx < w and 0 <= ny < h and px[nx, ny][3]:
                    op[x, y] = dark.get(px[nx, ny], px[nx, ny]); break
    return out


def blit(dst, rows, palette, x, y, name="?"):
    dst.alpha_composite(layer(rows, palette, name), (x, y))


def line_pts(p0, p1):
    (x0, y0), (x1, y1) = p0, p1
    n = max(abs(x1 - x0), abs(y1 - y0), 1)
    return [(round(x0 + (x1 - x0) * i / n), round(y0 + (y1 - y0) * i / n)) for i in range(n + 1)]


def limb(dst, palette, p0, p1, hand=2, shade=0, wid=3):
    """A sleeve from p0 to p1 (art px) ending in `hand` skin steps, a cuff between. Thick line, light top-left,
    1 px dark contour so it reads over the body. shade=1 darkens it (the far arm)."""
    pts = line_pts(p0, p1)
    vertical = abs(p1[1] - p0[1]) >= abs(p1[0] - p0[0])
    cells = {}
    for i, (x, y) in enumerate(pts):
        kind = "hand" if i >= len(pts) - hand else "sleeve"
        for k in range(wid):
            c = (x + k, y) if vertical else (x, y + k)
            if kind == "hand" or c not in cells:
                cells[c] = kind
    S = set(cells)
    cuff = {c for c, k in cells.items() if k == "sleeve"
            and any(cells.get((c[0] + dx, c[1] + dy)) == "hand" for dx, dy in ((0, 1), (1, 0), (-1, 0), (0, -1)))}
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0)); px = im.load()
    sl = ("B", "C", "D") if not shade else ("A", "B", "C")
    sk = ("l", "m", "n") if not shade else ("k", "l", "m")
    for (x, y), kind in cells.items():
        lit = (x - 1, y) not in S or (x, y - 1) not in S
        dk = (x + 1, y) not in S or (x, y + 1) not in S
        if kind == "hand":
            col = sk[2] if lit and not dk else sk[0] if dk and not lit else sk[1]
        elif (x, y) in cuff:
            col = "f" if not shade else "e"
        else:
            col = sl[2] if lit and not dk else sl[0] if dk and not lit else sl[1]
        if 0 <= x < W and 0 <= y < H:
            px[x, y] = palette[col]
    cp = Image.new("RGBA", (W, H), (0, 0, 0, 0)); cpx = cp.load()
    for (x, y) in S:
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            c = (x + dx, y + dy)
            if c not in S and 0 <= c[0] < W and 0 <= c[1] < H:
                cpx[c] = palette["A"]
    cp.alpha_composite(im)
    dst.alpha_composite(cp)


def robe_rows(widths, seam, extra=None, trim=False, belt=None):
    """Robe rows, 14 wide: centred widths, light left edge, dark right edge, a vertical seam, optional belt and hem."""
    rows = []
    for i, w in enumerate(widths):
        l = (14 - w) // 2
        row = ["."] * 14
        for x in range(l, l + w):
            row[x] = "C"
        row[l] = "D"
        if w > 8:
            row[l + 1] = "D" if i % 3 != 1 else "C"
        row[l + w - 1] = "B"; row[l + w - 2] = "B"
        if w > 11:
            row[l + w - 3] = "B"
        if seam is not None and row[seam] != ".":
            row[seam] = "f"
        rows.append(row)
    for (r, c) in (extra or []):
        if rows[r][c] != ".":
            rows[r][c] = "B"
    if belt is not None:
        r = rows[belt]; xs = [x for x, ch in enumerate(r) if ch != "."]
        for x in xs[1:-1]:
            r[x] = "2"
        r[xs[1]] = "1"; r[xs[-2]] = "3"; r[xs[len(xs) // 2 - 1]] = "4"
    if trim:
        w = widths[-1]; l = (14 - w) // 2
        rows[-1] = ["."] * l + list("e" + "g" * (w - 2) + "e") + ["."] * l
        rows[-1][l + w // 2] = "h"
    return ["".join(r) for r in rows]


# ---------------------------------------------------------------- Scholar
SCHOLAR_HEAD = [
    "...ppqqpp...",
    "..pqrrsrqp..",
    ".pqrrrrrrqp.",
    ".pqrrrrrqqp.",
    ".pnnnnnnnqp.",
    "pnnnnnnnnqp.",
    "pgPWgPWgnqp.",
    "pnmmmmmmnqp.",
    ".lmmuvvummp.",
    "..ltuvvutl..",
]
# 13 rows (y 14..26); seam off-centre because the body is a three-quarter view
SCHOLAR_ROBE = robe_rows([6, 7, 7, 7, 7, 7, 8, 9, 10, 11, 12, 13, 14], 6, belt=4, trim=True,
                         extra=[(7, 8), (9, 4), (10, 9), (11, 3), (11, 10)])
SCHOLAR_BEARD = [
    ".tuvvut.",
    ".tuvvvt.",
    "..tuvt..",
    "...tt...",
]

# ---------------------------------------------------------------- Witch
WITCH_HEAD = [
    "..pqqqqqp...",
    ".pqqrrrqqqp.",
    ".pqqqqqqqqqp",
    ".pqqnqnnqqqp",
    ".pqnnnnnnqqp",
    ".pnPWnPWnqqp",
    ".pnnnnnnnqqp",
    "..lmmMmmmqqp",
    "...llmmlqqp.",
]
WITCH_HAT = [
    "..............CC..",
    "............DCCB..",
    "..........DCCB....",
    ".........DCCCB....",
    "........DCCCCCB...",
    ".......DCCCCCCCB..",
    ".......ffgggggghf.",
    "..DDDDCCCCCCCCCBB.",
    ".DDDCCCCCCCCCCCCBB",
    "..BBBBBBBBBBBBBB..",
]
WITCH_DRESS = robe_rows([6, 7, 7, 7, 7, 8, 9, 10, 10], None, belt=4, trim=True, extra=[(6, 6), (7, 9)])
WITCH_HAIR_BACK = [
    "..ppp",
    ".pqqp",
    ".pqqp",
    "pqqqp",
    "pqqpp",
    ".ppp.",
]

# ---------------------------------------------------------------- composer
SPECS = {
    "scholar": dict(pal=SCHOLAR, head=SCHOLAR_HEAD, head_xy=(4, 4), eye_row=6, mouth_row=8, body=SCHOLAR_ROBE,
                    body_y=14, stretch=6, legs_y=None, boots_y=27),
    "witch": dict(pal=WITCH, head=WITCH_HEAD, head_xy=(4, 6), eye_row=5, mouth_row=7, body=WITCH_DRESS,
                  body_y=15, stretch=5, legs_y=25, boots_y=26),
}

# near-arm pose per frame: (shoulder, hand end)
POSE = {16: ((4, 15), (1, 20)), 17: ((6, 15), (0, 17)), 21: ((4, 15), (0, 9)), 22: ((4, 15), (0, 12)),
        23: ((4, 15), (0, 15)), 24: ((4, 15), (0, 19))}


def swap(row, old, new):
    return "".join(new if ch in old else ch for ch in row)


def frame(name, f):
    sp = SPECS[name]; pl = sp["pal"]
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    dy = -1 if f in BOB else 0
    sit = f == 18
    walking = 1 <= f <= 15
    t = (f - 1) / 15 * math.tau
    off = round(2 * math.sin(t)) if walking else 0
    arm = round(math.sin(t)) if walking else 0
    by = sp["body_y"]
    # legs and boots (behind the skirt)
    if not sit:
        for bx in (7 + off, 11 - off):
            if sp["legs_y"]:
                blit(im, ["BB"], pl, bx + 1, sp["legs_y"], "leg")
            blit(im, ["yyy"], pl, bx, sp["boots_y"] - (0 if sp["legs_y"] is None else 0), "boot")
            if sp["boots_y"] < 27:
                blit(im, ["xyyy"], pl, bx, sp["boots_y"] + 1, "boot")
    # far arm and back hair (behind the body)
    if name == "witch":
        blit(im, WITCH_HAIR_BACK, pl, 14, 10 + dy, "hairback")
    limb(im, pl, (13, 15 + dy), (13 + arm, 21 + dy), shade=1)
    # body
    body = list(sp["body"])
    if dy:
        body.insert(sp["stretch"], body[sp["stretch"]])
    if sit:
        # lap and knees forward (left), shins hanging, boots on the floor row
        body = body[:8]
    blit(im, body, pl, 3, by + dy, "body")
    if sit:
        lap = ["DDCCCCCCCCCBB", "DCCCCCCCCCCBB", "DCCCBCCCCCBBB"]
        blit(im, lap, pl, 1, by + 8, "lap")
        for sx in (1, 6):
            for k in range(26 - (by + 11) + 1):
                row = "DCCB" if k < 26 - (by + 11) else "egge"
                blit(im, [row], pl, sx, by + 11 + k, "shin")
            blit(im, ["xyyy"], pl, sx - 1 if sx == 1 else sx, 27, "boot")
    # head
    hd = list(sp["head"]); er = sp["eye_row"]
    if f == 19:
        hd[er] = swap(hd[er], "PW", "l")
    if f == 20:
        mr = sp["mouth_row"]; c = 4 if name == "scholar" else 5
        hd[mr] = hd[mr][:c] + "MM" + hd[mr][c + 2:]
    blit(im, hd, pl, sp["head_xy"][0], sp["head_xy"][1] + dy, "head")
    if name == "scholar":
        blit(im, SCHOLAR_BEARD, pl, 7, 13 + dy, "beard")
    else:
        blit(im, WITCH_HAT, pl, 2, 0 + dy, "hat")
    # near arm
    if f in POSE:
        p0, p1 = POSE[f]
    else:
        p0, p1 = (4, 15), (4 - arm, 21)
    limb(im, pl, (p0[0], p0[1] + dy), (p1[0], p1[1] + dy))
    return outline(im, pl)


def sheet(name):
    s = Image.new("RGBA", (40, 1400), (0, 0, 0, 0))
    for f in range(25):
        s.paste(up(frame(name, f)), (0, f * 56))
    return s


VAN = ROOT / "tools/art/refs_npc/raw"


def van(nm, f):
    return Image.open(VAN / f"NPC_{nm}.png").convert("RGBA").crop((0, f * 56, 40, f * 56 + 56))


def sample(frames=(0, 4, 16, 17, 18, 20, 21, 22, 23, 24), z=4):
    rows = [[up(frame(name, f)) for f in frames] for name in SPECS]
    rows.append([van(n, 0) for n in (22, 108, 353, 17, 20, 18)])
    o = Image.new("RGBA", (len(frames) * 40 * z + 8, len(rows) * 56 * z + 8), (118, 160, 222, 255))
    for r, row in enumerate(rows):
        for c, im in enumerate(row):
            o.alpha_composite(im.resize((40 * z, 56 * z), Image.NEAREST), (c * 40 * z + 4, r * 56 * z + 4))
    out = ROOT / "tools/art/cmp_f3_sample.png"
    o.save(out); print("wrote", out.name, o.size)


def head_icon(name):
    """26x26 map/housing head: a 13x13 art crop of the stand frame (hat or hair and face)."""
    box = {"scholar": (3, 3, 16, 16), "witch": (3, 2, 16, 15)}[name]
    return up(frame(name, 0).crop(box))


def preview(z=3):
    from PIL import ImageDraw
    before = ROOT / "tools/art/before_f3/Npcs"
    pick = (0, 4, 18, 21)

    def strip(sheet_im):
        return [sheet_im.crop((0, f * 56, 40, f * 56 + 56)) for f in pick]

    rows = [("vanilla Guide / Wizard / Stylist / Merchant (frame 0), Merchant sit + attack",
             [van(22, 0), van(108, 0), van(353, 0), van(17, 0), van(17, 18), van(17, 21)], [])]
    for name, fn in (("scholar", "ScholarNPC"), ("witch", "WitchNpc")):
        bi = Image.open(before / f"{fn}.png").convert("RGBA")
        ai = sheet(name)
        bh = Image.open(before / f"{fn}_Head.png").convert("RGBA")
        rows.append((f"{fn}: before (stand, walk, sit, attack) | after", strip(bi) + strip(ai), [bh, head_icon(name)]))
    cols = 8
    w = cols * 40 * z + 12 * 2 + 2 * 26 * z + 40
    o = Image.new("RGBA", (w, len(rows) * (56 * z + 22) + 8), (118, 160, 222, 255))
    d = ImageDraw.Draw(o)
    for r, (label, ims, heads) in enumerate(rows):
        y = r * (56 * z + 22) + 4
        d.text((6, y), label, fill=(255, 255, 255, 255))
        for c, im in enumerate(ims):
            x = 6 + c * 40 * z + (12 if c >= 4 and len(ims) == 8 else 0)
            o.alpha_composite(im.resize((40 * z, 56 * z), Image.NEAREST), (x, y + 14))
        for k, hd in enumerate(heads):
            o.alpha_composite(hd.resize((26 * z, 26 * z), Image.NEAREST), (6 + cols * 40 * z + 24 + k * (26 * z + 8), y + 14))
    out = ROOT / "docs/art/preview/before-after-f3-npc.png"
    out.parent.mkdir(parents=True, exist_ok=True)
    o.save(out); print("wrote", out.relative_to(ROOT), o.size)


def main():
    if len(sys.argv) > 1 and sys.argv[1] == "sample":
        return sample()
    if len(sys.argv) > 1 and sys.argv[1] == "preview":
        return preview()
    jobs = [("Content/Npcs/ScholarNPC.png", sheet("scholar"), (40, 1400)),
            ("Content/Npcs/ScholarNPC_Head.png", head_icon("scholar"), (26, 26)),
            ("Content/Npcs/WitchNpc.png", sheet("witch"), (40, 1400)),
            ("Content/Npcs/WitchNpc_Head.png", head_icon("witch"), (26, 26))]
    for rel, im, size in jobs:
        check(im, rel.split("/")[-1])
        save(im, rel, size)


if __name__ == "__main__":
    main()