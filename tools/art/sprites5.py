"""M2 round 2 textures (M2-5 integrate list, docs/dev/m2/m2-5-integrate.md section 5): items, tiles, buffs, UI, glyph runes.

Run from the repo root:  python tools/art/sprites5.py [name ...]     (no name = all)
Town NPC sheets and the discord terrain sheets live in npc5.py and terrain5.py.
Same rules as docs/art/pixel-guide.md: art-pixel grids, x2, light from the top left.
"""
import math
import sys
from PIL import Image
from pxlib import hx, art, up, save, check, tile_sheet, strip
from sprites import EMBER_SEEDS, BLOOM_STAGES
from sprites2 import P2, outline_auto, book, POTION, CRUCIBLE_ITEM, CRUCIBLE_TILE, recolor

OUT = {}

P5 = dict(P2)
P5.update({k: hx(v) for k, v in {
    # ley teal (dark -> bright, then 'c' 6ee6c8 and 'w')
    "0": "0e3a3a", "$": "1a8080", "8": "3ad0c0",
    # earth / umber (same as sprites3)
    "[": "3a2410", "]": "6e4a26", "{": "a07440", "}": "cfa86a",
}.items()})


def sprite(rel, size):
    def deco(fn):
        OUT[fn.__name__] = (fn, rel, size)
        return fn
    return deco


def A(rows, name, pal=None):
    return art(rows, pal or P5, name=name)


def buff_frame(ramp4):
    """Vanilla buff icon: black 1-art-px frame, diagonal gradient light at the top left."""
    im = Image.new("RGBA", (16, 16), P5["@"]); px = im.load()
    c = [hx(v) for v in ramp4]
    for y in range(1, 15):
        for x in range(1, 15):
            s = x + y
            px[x, y] = c[3] if s < 9 else c[2] if s < 17 else c[1] if s < 23 else c[0]
    return im


# ======================= A1: research =======================
TRUENAME_EMBLEM = [
    ".gy.",
    "yOOg",
    ".gy.",
    "y..g",
]


@sprite("Content/Research/TrueNameBook.png", (28, 30))
def truename_book():
    return up(book(14, 15, ("M", "f", "R", "r"), TRUENAME_EMBLEM))


NOTE = [
    "...aaaa.....",
    ".aaAzzAaa...",
    ".aAzzzzzAa..",
    ".aznnnzzzAa.",
    ".aAzzzzzzza.",
    "..aznnnnzAa.",
    "..aAzzzzzza.",
    "..aznnzzzza.",
    ".aAzzzzzRRa.",
    ".azzzzzRrRa.",
    ".aaAzzaaRRa.",
    "...aaa..aa..",
]


@sprite("Content/Research/NoteFragment.png", (24, 24))
def note_fragment():
    return up(A(NOTE, "note"))


DESK_TILE = [
    "...................ooo..",
    "..................ohwho.",
    ".KK.KK............ohlmo.",
    ".Kv.KR.KK.........oDdo..",
    ".Kp.Kr.KA.aaaaaa...OBO..",
    ".Kv.KR.KA.azzzzA..OgBbO.",
    ".KpKKrKKAKaznnzAKKObbbOK",
    "K" + "T" * 22 + "K",
    "K" + "t" * 21 + "NK",
    "K" + "N" * 20 + "nnK",
    "." + "K" * 22 + ".",
    ".KtNK" + "KNNNNNNNNNNNNK" + "KNnK.",
    ".KtNK" + "KNNNNNygNNNNNK" + "KNnK.",
    ".KtNK" + "KnnnnnnnnnnnnK" + "KNnK.",
    ".KtNK" + "KKKKKKKKKKKKKK" + "KNnK.",
    ".KKKK" + "." * 14 + "KKKK.",
]
DESK_ITEM = [
    "................",
    "............oho.",
    ".KK.KK......ohwo",
    ".Kv.KR.aaaa..OBO",
    ".KpKKrKazzAKObbO",
    "K" + "T" * 14 + "K",
    "K" + "t" * 13 + "NK",
    "K" + "N" * 12 + "nnK",
    "." + "K" * 14 + ".",
    ".KtK" + "KNNygNNK" + "KnK.",
    ".KtK" + "KKKKKKKK" + "KnK.",
    ".KKK" + "........" + "KKK.",
]


@sprite("Content/Research/ResearchDeskTile.png", (54, 36))
def desk_tile():
    return up(tile_sheet(A(DESK_TILE, "desk_tile"), 3, 2))


@sprite("Content/Research/ResearchDeskItem.png", (32, 24))
def desk_item():
    return up(A(DESK_ITEM, "desk_item"))


# ======================= A2 / A3: glyph runes, buffs, UI =======================
def _line(px, w, h, x0, y0, x1, y1, c):
    n = max(abs(x1 - x0), abs(y1 - y0), 1)
    for k in range(n + 1):
        x = round(x0 + (x1 - x0) * k / n); y = round(y0 + (y1 - y0) * k / n)
        if 0 <= x < w and 0 <= y < h:
            px[x, y] = c


def _circle(px, w, h, cx, cy, r, c, rx=None):
    rx = rx or r
    for k in range(64):
        a = math.tau * k / 64
        x = round(cx + rx * math.cos(a)); y = round(cy + r * math.sin(a))
        if 0 <= x < w and 0 <= y < h:
            px[x, y] = c


# 12x12 designs drawn as 1 px white strokes (like the code-generated M1 runes in FxTextures.Runes), frame = id - 8.
RUNES = [
    ("Foot", [[(1, 10), (10, 10)], [(5, 1), (5, 8)], [(3, 6), (5, 8), (7, 6)]]),
    ("Heal", [[(5, 1), (5, 10)], [(1, 5), (10, 5)], [(2, 2), (3, 3)], [(9, 2), (8, 3)]]),
    ("Disrupt", [[(1, 3), (3, 8), (5, 3), (7, 8), (9, 3)], [(1, 10), (10, 10)]]),
    ("Soak", [[(5, 1), (2, 6), (2, 8), (4, 10), (7, 10), (9, 8), (9, 6), (6, 1)], [(4, 7), (4, 8)]]),
    ("Drain", [[(1, 1), (4, 4)], [(10, 1), (7, 4)], [(1, 10), (4, 7)], [(10, 10), (7, 7)], [(5, 5), (6, 6)], [(6, 5), (5, 6)]]),
    ("Pull", [[(10, 2), (4, 2), (2, 4), (2, 7), (4, 9), (8, 9)], [(8, 9), (6, 7)], [(8, 9), (6, 11)]]),
    ("Light", [[(5, 0), (5, 2)], [(5, 9), (5, 11)], [(0, 5), (2, 5)], [(9, 5), (11, 5)], [(2, 2), (3, 3)], [(9, 2), (8, 3)],
               [(2, 9), (3, 8)], [(9, 9), (8, 8)], [(4, 4), (7, 4), (7, 7), (4, 7), (4, 4)]]),
    ("Corrode", [[(1, 2), (10, 2)], [(3, 2), (3, 6)], [(6, 2), (6, 9)], [(9, 2), (9, 5)], [(3, 8), (3, 8)], [(9, 7), (9, 7)]]),
    ("Root", [[(5, 1), (5, 6)], [(5, 6), (2, 10)], [(5, 6), (9, 10)], [(5, 6), (5, 10)], [(2, 1), (8, 1)]]),
    ("Gust", [[(1, 3), (7, 3), (9, 1)], [(1, 6), (10, 6)], [(1, 9), (6, 9), (8, 11)]]),
    ("Shatter", [[(5, 0), (10, 5), (5, 11), (0, 5), (5, 0)], [(5, 0), (4, 4), (6, 7), (5, 11)], [(4, 4), (1, 5)]]),
    ("Purify", [[(5, 3), (6, 3), (6, 8), (5, 8), (5, 3)]], ("circle", 5.5, 5.5, 5)),
    ("Area", [[(3, 3), (8, 3), (8, 8), (3, 8), (3, 3)], [(0, 0), (2, 2)], [(11, 0), (9, 2)], [(0, 11), (2, 9)], [(11, 11), (9, 9)]]),
    ("Split", [[(5, 11), (5, 6), (1, 1)], [(5, 6), (10, 1)], [(5, 6), (5, 1)]]),
    ("Seek", [[(0, 5), (5, 2), (11, 5), (5, 8), (0, 5)], [(5, 4), (6, 4), (6, 5), (5, 5)]]),
    ("Delay", [[(2, 1), (9, 1), (2, 10), (9, 10), (2, 1)], [(4, 9), (7, 9)]]),
    ("Chain", [[(0, 2), (6, 2), (6, 6), (0, 6), (0, 2)], [(5, 5), (11, 5), (11, 9), (5, 9), (5, 5)]]),
    ("CircleTrap", [[(5, 2), (9, 8), (2, 8), (5, 2)]], ("circle", 5.5, 5.5, 5.5)),
    ("CircleAmp", [[(0, 5), (11, 5)], [(9, 3), (11, 5), (9, 7)]], ("circle", 5.5, 5.5, 5.5, 3)),
    ("CircleZone", [[(5, 0), (10, 3), (10, 8), (5, 11), (1, 8), (1, 3), (5, 0)], [(5, 3), (5, 8)], [(3, 5), (8, 5)]]),
]


@sprite("Content/Glyphs/GlyphRunes.png", (320, 16))
def glyph_runes():
    sheet = Image.new("RGBA", (320, 16), (0, 0, 0, 0)); px = sheet.load()
    white = (255, 255, 255, 255)
    for f, rune in enumerate(RUNES):
        ox, oy = f * 16 + 2, 2
        for poly in rune[1]:
            for a, b in zip(poly, poly[1:] or poly):
                _line(px, 320, 16, ox + a[0], oy + a[1], ox + b[0], oy + b[1], white)
        if len(rune) > 2:
            c = rune[2]
            _circle(px, 320, 16, ox + c[1], oy + c[2], c[3], white, c[4] if len(c) > 4 else None)
    return sheet


HEXGLYPH = [
    "...ww...",
    ".ww..ww.",
    "w......w",
    "w..ww..w",
    "w..ww..w",
    "w......w",
    ".ww..ww.",
    "...ww...",
]


@sprite("Content/Glyphs/GlyphHexBuff.png", (32, 32))
def glyph_hex_buff():
    im = buff_frame(("2a1240", "5a2a8c", "8a4ad0", "c08af0"))
    g = Image.new("RGBA", (16, 16), (0, 0, 0, 0)); g.alpha_composite(A(HEXGLYPH, "hexglyph"), (4, 4))
    im.alpha_composite(outline_auto(g, P5["V"]))
    return up(im)


@sprite("Content/Glyphs/UI/GlyphSlot.png", (24, 24))
def glyph_slot():
    """Grey bevelled socket: dark rim, lit top-left ring, shaded bottom-right ring, dark well."""
    n = 12; im = Image.new("RGBA", (n, n), (0, 0, 0, 0)); px = im.load()
    for y in range(n):
        for x in range(n):
            d = min(x, y, n - 1 - x, n - 1 - y)
            lit = x + y < n - 1
            px[x, y] = P5["1"] if d == 0 else (P5["5"] if lit else P5["3"]) if d == 1 else (P5["4"] if lit else P5["2"]) if d == 2 else P5["1"]
    return up(im)


@sprite("Content/Glyphs/UI/GlyphLink.png", (12, 6))
def glyph_link():
    return up(A(["333333", "666666", "222222"], "link"))


def _mark(polys, circles):
    """16x16 art grey mark: 1 art px strokes in white, with a darker shade copy offset to the bottom right."""
    base = Image.new("RGBA", (16, 16), (0, 0, 0, 0)); px = base.load()
    for poly in polys:
        for a, b in zip(poly, poly[1:]):
            _line(px, 16, 16, a[0], a[1], b[0], b[1], P5["6"])
    for c in circles:
        _circle(px, 16, 16, c[0], c[1], c[2], P5["6"], c[3] if len(c) > 3 else None)
    shade = Image.new("RGBA", (16, 16), (0, 0, 0, 0)); sp = shade.load()
    for y in range(15):
        for x in range(15):
            if px[x, y][3]:
                sp[x + 1, y + 1] = P5["3"]
    shade.alpha_composite(base)
    return up(shade)


@sprite("Content/Glyphs/CircleTrapMark.png", (32, 32))
def trap_mark():
    return _mark([[(7, 4), (10, 10), (4, 10), (7, 4)]], [(7, 7.5, 6.5)])


@sprite("Content/Glyphs/CircleAmpMark.png", (32, 32))
def amp_mark():
    return _mark([[(1, 7), (13, 7)], [(11, 5), (13, 7), (11, 9)]], [(7, 7, 6.5, 4), (7, 7, 3.5, 2)])


@sprite("Content/Glyphs/CircleZoneMark.png", (32, 32))
def zone_mark():
    return _mark([[(7, 0), (13, 3), (13, 11), (7, 14), (1, 11), (1, 3), (7, 0)], [(7, 4), (7, 10)], [(4, 7), (10, 7)]], [])


# ======================= B1: alchemy =======================
@sprite("Content/Alchemy/BrassCrucibleItem.png", (28, 24))
def brass_item():
    return up(A(recolor(CRUCIBLE_ITEM, {"C": "O", "H": "b", "I": "B", "J": "y"}), "brass_item"))


@sprite("Content/Alchemy/BrassCrucibleTile.png", (36, 36))
def brass_tile():
    return up(tile_sheet(A(recolor(CRUCIBLE_TILE, {"C": "O", "H": "b", "I": "B", "J": "y"}), "brass_tile"), 2, 2))


SEED_KEYS = "FfeEj"
SPROUT = BLOOM_STAGES[0]


def bud_stage(dark, light):
    return ["........", "........", "...%s%s..." % (dark, light), "...kL...", "...k....", "Lk.k....", ".kxk....", "..kk...."]


HERBS = {
    # name: (seed ramp, mature 12x13 grid, bud colours, mature 8x8 stage)
    "Windbell": ("oDmlh", [
        "........kk..",
        ".......k..L.",
        "......k....L",
        ".....k....h.",
        "....k....hlm",
        "...kL....D.D",
        "...k..L.....",
        "...k...h....",
        "..kk..hlm...",
        "..k...D.D...",
        ".Lk.x.......",
        "..kLxL......",
        "..kk........",
    ], "Dm", ["....kkL.", "...k...L", "..k...hl", "..k...D.", "..k.h...", ".Lk.lm..", "..kkD...", "...k...."]),
    "Snowpuff": ("23456", [
        "....5665....",
        "...566665...",
        "..56666654..",
        "..56665544..",
        "...4554443..",
        "....4443....",
        ".....L......",
        ".....k......",
        ".....k......",
        ".x...k...x..",
        "Lxk..k..kxL.",
        ".Lkk.k.kkL..",
        "...kkkkk....",
    ], "45", ["..5665..", ".566654.", ".565544.", "..4443..", "...L....", "...k....", "x.kk.kx.", "Lkk.kkL."]),
    "Sandthorn": ("KnNtT", [
        ".....E......",
        "....EjE.....",
        ".....e......",
        ".....N......",
        ".T...N...T..",
        ".tN..N..Nt..",
        "..tN.N.Nt...",
        "...tNNNt....",
        ".T...N...T..",
        ".tN..N..Nt..",
        "..tNNNNNt...",
        "....NnN.....",
        "....nnn.....",
    ], "eE", ["...E....", "..EjE...", "...N....", "T..N..T.", "tN.N.Nt.", ".tNNNt..", "...N....", "..nnn..."]),
    "Vineheart": ("MRRrw", [
        "..MM.MM.....",
        ".MrrMRRM....",
        ".MrwRRRM....",
        "..MRRRM.....",
        "...MRM......",
        "....M.......",
        "....kL......",
        "...k..L.....",
        "..k...kx....",
        "..k..k.L....",
        "..Lk.k......",
        "...kk..x....",
        "....kkkL....",
    ], "MR", [".MM.MM..", "MrwMRRM.", ".MRRRM..", "..MRM...", "...k....", "..k.L...", "..kk.x..", "...kk..."]),
    "Smokedew": ("SsqQu", [
        "....uu......",
        "...uQQu.....",
        "..uQQQqu....",
        "..uQqqqu....",
        "...uqqu.....",
        "....ss......",
        "....s.......",
        "...qsq..u...",
        "..q.s..uQu..",
        ".q..s..uqu..",
        "....s.q.s...",
        "...qsqs.....",
        "....ss......",
    ], "qQ", ["...uu...", "..uQQu..", "..uqqu..", "...ss...", "...s.u..", "..qs.Qu.", ".q.s....", "...ss..."]),
}


def _herb_fns(name, seed_ramp, grid, bud, mature):
    def seeds():
        return up(A(recolor(EMBER_SEEDS, dict(zip(SEED_KEYS, seed_ramp))), name + "_seeds"))

    def herb():
        return up(A(grid, name))

    def tile():
        return up(strip([A(s, name + "_stage") for s in (SPROUT, bud_stage(*bud), mature)]))

    base = "Content/Alchemy/Garden/" + name
    for fn, rel, size in ((seeds, base + "Seeds.png", (20, 20)), (herb, base + ".png", (24, 26)), (tile, base + "Tile.png", (54, 18))):
        OUT[name + "_" + fn.__name__] = (fn, rel, size)


for _n, _v in HERBS.items():
    _herb_fns(_n, *_v)

# Lingering mosses: grow where a spell landed. Template chars a dark, b mid, c light, d tip.
MOSS_ITEM_T = [
    "............",
    "............",
    "............",
    "....d...d...",
    "...dc..dc..d",
    "...c.b.c.bc.",
    ".d.b.a.b.a..",
    ".cbaabaabac.",
    "bcabcacbaaba",
    "abaacabaabaa",
    "aabaaaabaaaa",
    ".aaabaaaaaa.",
    "..aaaaaaaa..",
]
MOSS_ST_T = [
    ["........", "........", "........", "........", "........", "........", "..cb.c..", ".abbbba."],
    ["........", "........", "........", "...d....", "..dc..d.", "..c.c.c.", ".cbbcbb.", "abbbbbba"],
    ["........", "..d...d.", ".dc..dc.", "..c.c..c", "d.cbc.c.", "cbbcbbcb", "bbcbbbbb", "abbbbbba"],
]
FROSTFERN = [
    ".....h......",
    "....hlh.....",
    "...l.l.l....",
    "..hlhlhlh...",
    "...l.m.l....",
    "..hmhmhmh...",
    "...m.m.m....",
    ".hmDmDmDmh..",
    "..D.D.D.D...",
    ".....D......",
    "...o.D.o....",
    "....oDo.....",
    ".....o......",
]
FERN_ST = [
    ["........", "........", "........", "........", "........", "...h....", "..hmh...", "...o...."],
    ["........", "........", "...h....", "..hlh...", "..lml...", ".hmDmh..", "...D....", "..oDo..."],
    ["...h....", "..hlh...", ".hlhlh..", "..lml...", ".hmDmh..", "hmDmDmh.", "..oDo...", "...o...."],
]
MOSSES = {"Embermoss": dict(a="F", b="f", c="e", d="j"), "Bloodmoss": dict(a="M", b="R", c="r", d="r")}


def _moss_fns(name, item_rows, stages):
    def item():
        return up(A(item_rows, name))

    def tile():
        return up(strip([A(s, name + "_stage") for s in stages]))

    OUT[name + "_item"] = (item, "Content/Alchemy/%sItem.png" % name, (24, 26))
    OUT[name + "_tile"] = (tile, "Content/Alchemy/%sTile.png" % name, (54, 18))


for _n, _m in MOSSES.items():
    _moss_fns(_n, recolor(MOSS_ITEM_T, _m), [recolor(s, _m) for s in MOSS_ST_T])
_moss_fns("Frostfern", FROSTFERN, FERN_ST)


def potion(ramp):
    pal = dict(P5); pal.update({k: hx(v) for k, v in zip("<([{^", ramp)})
    return up(art(POTION, pal, name="potion"))


POTIONS = {
    "Content/Alchemy/HeartyBroth.png": ("3b2416", "8f5e36", "c88a40", "e8b860", "fff0c0"),
    "Content/Alchemy/BloodWater.png": ("3a0610", "7a0c1c", "c02838", "f0607a", "ffd0d8"),
    "Content/Potions2/BrightEyeDraught.png": ("0e3a3a", "1a8080", "3ad0c0", "9af0e0", "f0fffc"),
    "Content/Potions2/OrderDraught.png": ("3d2114", "b0702c", "e0aa48", "ffe08a", "ffffff"),
    "Content/Potions2/HeartguardDraught.png": ("4a0e24", "a0285a", "e0508a", "f8a0c0", "fff0f6"),
}
for _rel, _ramp in POTIONS.items():
    OUT[_rel.split("/")[-1][:-4]] = ((lambda r=_ramp: potion(r)), _rel, (20, 26))

JAR = [
    "..........",
    "...KKKK...",
    "...KTNK...",
    "..%%%%%%..",
    ".%=++++#%.",
    "%=++++++#%",
    "%=+=++++#%",
    "%+++++++#%",
    "%+++++++#%",
    "%++++++##%",
    "%+++++###%",
    ".%#####%%.",
    "..%%%%%%..",
]


@sprite("Content/Alchemy/EmptySoulJar.png", (20, 26))
def soul_jar():
    return up(A(JAR, "jar"))


SEALS = {
    "Undead": (("1e2a1e", "3c5a3a", "6c8a5a", "a8c48a", "e8f0d8"), [".www.", "wkwkw", "wwwww", ".www.", ".w.w."]),
    "Shatter": (("1e2654", "3a4f96", "6fa0dc", "a8d8f4", "ffffff"), ["..w..", ".w...", "..ww.", "...w.", "..w.."]),
    "Blood": (("4a0e0a", "5a0c18", "c02838", "f0607a", "ffe0e0"), ["..w..", ".www.", "wwwww", "wwwww", ".www."]),
    "Common": (("2a1240", "5a2a8c", "8a4ad0", "c08af0", "ecd2ff"), ["..w..", "..w..", "wwwww", "..w..", "..w.."]),
}


def soul_seal(ramp, sym):
    c = [hx(v) for v in ramp]
    im = Image.new("RGBA", (11, 11), (0, 0, 0, 0)); px = im.load()
    for y in range(11):
        for x in range(11):
            d = math.hypot(x - 5, y - 5)
            if d > 5.3:
                continue
            l = (x - 5) + (y - 5)
            px[x, y] = c[0] if d > 4.4 else c[3] if l < -4 else c[2] if l < 2 else c[1]
    sp = art(sym, {"w": c[4], "k": c[0]}, name="seal_sym"); im.alpha_composite(sp, (3, 3))
    return up(im)


for _n, (_r, _s) in SEALS.items():
    OUT["seal_" + _n] = ((lambda r=_r, s=_s: soul_seal(r, s)), "Content/Alchemy/SoulSeal%s.png" % _n, (22, 22))


# ======================= B2: inlay, mana, potions, buff =======================
@sprite("Content/Inlay/InlaySocket.png", (10, 10))
def inlay_socket():
    return up(A(["..2..", ".264.", "26542", ".242.", "..2.."], "socket"))


def row(w, marks):
    r = ["."] * w
    for x, ch in marks.items():
        r[x] = ch
    return "".join(r)


POOL_TILE = [
    row(24, {}), row(24, {7: "l"}), row(24, {15: "h", 3: "m"}), row(24, {10: "l"}), row(24, {6: "h", 18: "l"}), row(24, {12: "h"}),
    "S" * 24,
    "S" + "u" * 2 + "Q" * 16 + "q" * 3 + "s" + "S",
    "SS" + "hwhhllllmmmmmmmmlldd" + "SS",
    "SS" + "lhllmmmmmmddddddDDDD" + "SS",
    ".SuQQQQQQQQQQQQQQQQqqsS.",
    "..SQqqqqqqgqqqqgqqqqsS..",
    "..SQqqqqqqqqqqqqqqqqsS..",
    "..SQqqqqqqqqqqqqqqqssS..",
    ".SuQQqqqqqqqqqqqqqqsssS.",
    "S" * 24,
]
POOL_ITEM = [
    row(16, {}), row(16, {5: "h", 11: "l"}),
    "S" * 16,
    "S" + "u" * 2 + "Q" * 9 + "q" * 2 + "s" + "S",
    "SS" + "hwhllmmmmldd" + "SS",
    "SS" + "lhlmmmmddDDD" + "SS",
    ".SuQQQQQQQQQqqsS",
    "..SQqqgqqgqqsS..",
    "..SQqqqqqqqqsS..",
    ".SuQqqqqqqqqssS.",
    "S" * 16,
]


@sprite("Content/Mana/ManaPoolTile.png", (54, 36))
def pool_tile():
    return up(tile_sheet(A(POOL_TILE, "pool_tile"), 3, 2))


@sprite("Content/Mana/ManaPoolItem.png", (32, 22))
def pool_item():
    return up(A(POOL_ITEM, "pool_item"))


BLOOM_ST = [SPROUT, bud_stage("D", "m"),
            [".m...m..", "..mlm...", ".mlwlm..", "..mlm...", ".d.k.d..", "...k....", "x.kk.Lx.", ".Lk..kL."]]


@sprite("Content/Mana/ManaBloomTile.png", (54, 18))
def bloom_tile():
    return up(strip([A(s, "bloom_stage") for s in BLOOM_ST]))


@sprite("Content/Mana/ManaBloomSeeds.png", (20, 20))
def bloom_seeds():
    return up(A(recolor(EMBER_SEEDS, dict(zip(SEED_KEYS, "oDdmh"))), "bloom_seeds"))


HEART_SHIELD = [
    ".zzzzzzzz.",
    "zuuuuuuuuz",
    "zuRR.RRuuz",
    "zRrrRRRRuz",
    "zRrRRRRRuz",
    "zuRRRRRuuz",
    ".zuRRRuuz.",
    ".zuuRuuuz.",
    "..zuuuuz..",
    "...zzzz...",
]


@sprite("Content/Potions2/HeartguardBuff.png", (32, 32))
def heartguard_buff():
    im = buff_frame(("4a0e24", "a0285a", "e0508a", "f8a0c0"))
    g = Image.new("RGBA", (16, 16), (0, 0, 0, 0)); g.alpha_composite(A(HEART_SHIELD, "heart_shield"), (3, 3))
    im.alpha_composite(outline_auto(g, P5["M"]))
    return up(im)


# ======================= C1 / C2: pedestals, ley tools =======================
COLUMN = ["..SuqS..", "..SQqS..", "..SQqS..", "..SQsS..", "..SQqS..", ".SuQqsS.", ".SSSSSS.", "SuQQqqsS", "SSSSSSSS"]
TOPS = {
    "Ritual/Purify/PurifyPedestal": ["....j...", "...jwj..", "...wzw..", "..jwwzj.", "...jzj..", ".OyBBbO.", "..OgbO.."],
    "Ritual/Weather/WindPedestal": ["l...h...", ".l.hwo..", "...hmo.l", "..Dlmo.l", "...Dmo..", "..OgbO..", ".OyBBbO."],
    "Ritual/Weather/DuskPedestal": ["..OOOO..", ".OEEjvO.", "OEEjjPvO", "OeEjPPvO", "OeeVvpVO", ".OOOOOO.", "..OgbO.."],
}


def _ped_fns(key, top):
    rows = top + COLUMN

    def tile():
        return up(tile_sheet(A(rows, key + "_tile"), 1, 2))

    def item():
        return up(A(rows[:9] + rows[10:], key + "_item"))

    OUT[key.split("/")[-1] + "_tile"] = (tile, "Content/%sTile.png" % key, (18, 36))
    OUT[key.split("/")[-1] + "_item"] = (item, "Content/%sItem.png" % key, (16, 30))


for _k, _t in TOPS.items():
    _ped_fns(_k, _t)

LEYSTAKE = [
    "...00...",
    "..08c0..",
    ".08cwc0.",
    ".0$8c80.",
    "..0$80..",
    "...00...",
    "........",
    "..KTNK..",
    "..KtNK..",
    "..K8$K..",
    "..KtNK..",
    "..KtnK..",
    "..K$8K..",
    "..KNnK..",
    "...KnK..",
    "...KK...",
]


@sprite("Content/World/LeyStakeTile.png", (18, 36))
def ley_tile():
    return up(tile_sheet(A(LEYSTAKE, "ley_tile"), 1, 2))


@sprite("Content/World/LeyStakeItem.png", (16, 30))
def ley_item():
    return up(A(LEYSTAKE[:6] + LEYSTAKE[7:], "ley_item"))


ROD = [
    "..KK......KK..",
    ".KtNK....KtNK.",
    ".KtNK....KtNK.",
    "..KtNK..KtNK..",
    "..KtNK..KtNK..",
    "...KtNKKtNK...",
    "....K0880K....",
    "....08cc80....",
    "....K0880K....",
    ".....KtNK.....",
    ".....KtNK.....",
    ".....KtnK.....",
    ".....KNnK.....",
    "......KK......",
]


@sprite("Content/World/DiviningRod.png", (28, 28))
def divining_rod():
    return up(A(ROD, "rod"))


CHARM = [
    "..b......b..",
    "...b....b...",
    "....bbbb....",
    "....OOOO....",
    "..OOygggOO..",
    ".OygO00OBbO.",
    ".Og0zzzz0bO.",
    ".Ogz8cwzzbO.",
    ".Og0zzzz0bO.",
    ".ObbO00ObbO.",
    "..OObbbbOO..",
    "....OOOO....",
]


@sprite("Content/World/LeySightCharm.png", (24, 24))
def ley_charm():
    return up(A(CHARM, "charm"))


def main(names):
    ok = True
    for n in names or OUT:
        fn, rel, size = OUT[n]
        im = fn()
        ok &= check(im, n)
        save(im, rel, size)
    return ok


if __name__ == "__main__":
    main(sys.argv[1:])
