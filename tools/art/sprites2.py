"""Round 2 textures (M1-6): the items, tiles, buffs, UI and projectiles added by the R3 groups.

Run from the repo root:  python tools/art/sprites2.py [name ...]     (no name = all)
Same rules as sprites.py and docs/art/pixel-guide.md: art-pixel grids, x2, light from the top left.
"""
import sys
from PIL import Image
from pxlib import PAL, hx, art, up, save, check, tile_sheet, strip
from sprites import EMBER_SEEDS, BLOOM_STAGES

OUT = {}

# Extra ramps for this round (dark -> bright).
P2 = dict(PAL)
P2.update({k: hx(v) for k, v in {
    # clay / terracotta
    "C": "3e1a12", "H": "84391f", "I": "b85c34", "J": "e49058",
    # water, saturated blue
    "U": "102a6a", "X": "1e58c0", "Z": "3c9cf0", "7": "8ad8ff",
    # pale moss glow
    "9": "d6f7a0",
    # potion glass, cool grey
    "%": "2a3641", "#": "5e7081", "+": "a8bccc", "=": "dfe9f0",
    # buff frame (vanilla buff icons use a black frame)
    "@": "000000",
}.items()})


def sprite(rel, size):
    def deco(fn):
        OUT[fn.__name__] = (fn, rel, size)
        return fn
    return deco


def recolor(rows, mapping):
    return ["".join(mapping.get(ch, ch) for ch in r) for r in rows]


def outline_auto(im, colour, over=None):
    """Paint `colour` on transparent (or `over`) pixels next to opaque ones that are not themselves `over`."""
    px = im.load(); w, h = im.size; out = im.copy(); po = out.load()
    for y in range(h):
        for x in range(w):
            c = px[x, y]
            if c[3] and c != over:
                continue
            if any(0 <= x + dx < w and 0 <= y + dy < h and px[x + dx, y + dy][3] and px[x + dx, y + dy] != over
                   for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
                po[x, y] = colour
    return out


# ---- books: a cover diamond seen corner-on like vanilla tomes, pages showing along the lower-left edges ----
def book(w, h, ramp, emblem):
    """ramp = (outline, dark, mid, light). emblem = small char grid drawn at the cover's centre."""
    o, dk, md, lt = (P2[c] for c in ramp)
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0)); px = im.load()
    cx, cy, r = w / 2 + 0.5, h / 2 - 1.0, min(w, h) / 2 - 1.5

    def inside(x, y, sx=0, sy=0):
        return abs(x + 0.5 - sx - cx) + abs(y + 0.5 - sy - cy) <= r

    for y in range(h):
        for x in range(w):
            if inside(x, y, -2, 2) or inside(x, y, -1, 1):
                px[x, y] = P2["%"]  # page block outline
            if inside(x, y, -1, 1) and not inside(x, y):
                px[x, y] = P2["="] if (x + y) % 2 else P2["+"]  # page edges, ruled
    for y in range(h):
        for x in range(w):
            if inside(x, y):
                edge = not all(inside(x + dx, y + dy) for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))
                d = (x + 0.5 - cx) + (y + 0.5 - cy)
                px[x, y] = o if edge else (lt if d < -2 else md if d < 3 else dk)
    em = art(emblem, P2, name="emblem")
    im.alpha_composite(em, (round(cx - em.width / 2 - 0.5), round(cy - em.height / 2 - 0.5)))
    return im


CODEX_EMBLEM = [  # gold eye of the codex
    ".OOO.",
    "OgyBO",
    "OyVgO",
    ".OOO.",
]
GLYPH_EMBLEM = [  # gold three-stroke glyph
    "g.O.",
    ".yB.",
    "Og.g",
    ".B..",
]


@sprite("Content/Research/ArcaneCodex.png", (28, 30))
def codex():
    return up(book(14, 15, ("V", "v", "p", "P"), CODEX_EMBLEM))


@sprite("Content/Glyphs/GlyphBook.png", (28, 30))
def glyph_book():
    return up(book(14, 15, ("o", "D", "d", "m"), GLYPH_EMBLEM))


# ---- research board hex: WHITE/grey only, the UI tints it ----
@sprite("Content/Research/HexCell.png", (40, 46))
def hex_cell():
    w, h = 20, 23; cx, cy, R = 10, 11.5, 11.5
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0)); px = im.load()

    def inside(x, y, grow=0.0):
        dx, dy = abs(x + 0.5 - cx), abs(y + 0.5 - cy)
        return dx <= 10 - grow and dx * 0.5774 + dy <= R - grow

    for y in range(h):
        for x in range(w):
            if not inside(x, y):
                continue
            d = (x + 0.5 - cx) + (y + 0.5 - cy)
            if not inside(x, y, 1):
                px[x, y] = P2["3"]  # rim
            elif not inside(x, y, 2):
                px[x, y] = P2["6"] if d < 0 else P2["4"]  # bevel: lit top-left, shade bottom-right
            else:
                px[x, y] = P2["5"]
    return up(im)


# ---- glyph bolt body: GREY, the code tints it per aspect and may make it glow; points right ----
GLYPHBOLT = [
    "........",
    "...121..",
    ".124541.",
    "14566653",
    "13566652",
    ".123431.",
    "...121..",
    "........",
]


@sprite("Content/Glyphs/GlyphBoltProj.png", (16, 16))
def glyph_bolt():
    return up(art(GLYPHBOLT, P2, name="glyph_bolt"))


# ---- Glyph Chill buff: black frame, ice gradient, an eight-armed frost glyph ----
SNOW = [
    "h....h....h",
    ".w..hwh..w.",
    "..w..w..w..",
    "...w.w.w...",
    ".h..www..h.",
    "hwwwwhwwwwh",
    ".h..www..h.",
    "...w.w.w...",
    "..w..w..w..",
    ".w..hwh..w.",
    "h....h....h",
]


@sprite("Content/Glyphs/GlyphChill.png", (32, 32))
def glyph_chill():
    im = Image.new("RGBA", (16, 16), P2["@"]); px = im.load()
    for y in range(1, 15):
        for x in range(1, 15):
            s = x + y
            px[x, y] = P2["7"] if s < 9 else P2["Z"] if s < 17 else P2["X"] if s < 23 else P2["U"]
    flake = art(SNOW, P2, name="snow")
    layer = Image.new("RGBA", (16, 16), (0, 0, 0, 0)); layer.alpha_composite(flake, (3, 3))
    layer = outline_auto(layer, P2["U"])
    im.alpha_composite(layer)
    return up(im)


# ---- seeds: the same two-seed shape as Emberbloom Seeds, recoloured ----
SEED_KEYS = "FfeEj"


@sprite("Content/Alchemy/MossbellSeeds.png", (20, 20))
def mossbell_seeds():
    return up(art(recolor(EMBER_SEEDS, dict(zip(SEED_KEYS, "GkLx9"))), P2, name="moss_seeds"))


@sprite("Content/Alchemy/RainlilySeeds.png", (20, 20))
def rainlily_seeds():
    return up(art(recolor(EMBER_SEEDS, dict(zip(SEED_KEYS, "UXZ7w"))), P2, name="rain_seeds"))


# ---- Mossbell: a curled stem with a pale glowing bell hanging off it ----
MOSSBELL = [  # vanilla herbs have no dark outline: thin two-tone stem, the flower carries the colour
    "....kkLL....",
    "...k....L...",
    "..k......L..",
    "..k......L..",
    "..k.....x9x.",
    "..k....x999L",
    "..k....x99LL",
    "..k....k.k.k",
    ".Lk.....9.9.",
    "Lxk.........",
    ".Lkx..xL....",
    "..kLxLk.....",
    "..kk........",
]


@sprite("Content/Alchemy/Mossbell.png", (24, 26))
def mossbell():
    return up(art(MOSSBELL, P2, name="mossbell"))


MOSS_STAGES = [
    BLOOM_STAGES[0],
    ["........", "..kL....", ".k..L...", ".k..xL..", ".k..LL..", "Lk......", ".kx.....", "xkLx...."],
    ["..kLL...", ".k...L..", ".k..x9x.", ".k.x99L.", ".k.k.k..", "Lk...9..", ".kx.....", "xkLx...."],
]


@sprite("Content/Alchemy/MossbellTile.png", (54, 18))
def mossbell_tile():
    return up(strip([art(s, P2, name="moss_stage") for s in MOSS_STAGES]))


# ---- Rainlily: a blue-white lily with a yellow heart on broad leaves ----
RAINLILY = [
    ".U...UU...U.",
    "U7U.U7wU.U7U",
    "U7ZUZ7wZUZ7U",
    ".UZ7ZwwZ7ZU.",
    "..UZwYYwZU..",
    "...UZZZZU...",
    "....UXXU....",
    ".....GL.....",
    "..GG.GL.GG..",
    ".GxLGGLGLxG.",
    "GxLkGkLGkLxG",
    ".GGkGkLGkGG.",
    "..GGGGGGGG..",
]


@sprite("Content/Alchemy/Rainlily.png", (24, 26))
def rainlily():
    return up(art(RAINLILY, P2, name="rainlily"))


RAIN_STAGES = [
    BLOOM_STAGES[0],
    ["........", "...UU...", "..UZ7U..", "..UXZU..", "...GL...", "GG.GL.GG", "GxLGLkLG", ".GGkLGG."],
    ["U..UU..U", "7UU7wUU7", "UZ7wwZZU", ".UZYYZU.", "..UXXU..", "...GL...", "GG.GLkGG", "GxLGLkLG"],
]


@sprite("Content/Alchemy/RainlilyTile.png", (54, 18))
def rainlily_tile():
    return up(strip([art(s, P2, name="rain_stage") for s in RAIN_STAGES]))


# ---- Clay crucible: terracotta pot with violet brew; the tile stands on short legs (bubbles are drawn by code) ----
CRUCIBLE_ITEM = [
    ".CCCCCCCCCCCC.",
    "CJJIIIIIIHHHHC",
    "CHHvPPiPpvvHHC",
    ".CCHHHHHHHHCC.",
    ".CJIIIIIHHHHC.",
    "CJJIIIIIIHHHHC",
    "CJIIIIIIIHHHHC",
    "CIIIIIIIHHHHHC",
    "CIIIIIHHHHHHHC",
    ".CHIIHHHHHHHC.",
    "..CCHHHHHHCC..",
    "...CC....CC...",
]


@sprite("Content/Alchemy/ClayCrucibleItem.png", (28, 24))
def crucible_item():
    return up(art(CRUCIBLE_ITEM, P2, name="crucible_item"))


CRUCIBLE_TILE = [
    "................",
    "................",
    ".CCCCCCCCCCCCCC.",
    "CJJJIIIIIIHHHHHC",
    "CHHvPPPiPPppvHHC",
    ".CCHHHHHHHHHHCC.",
    ".CJIIIIIIIHHHHC.",
    "CJJIIIIIIIHHHHHC",
    "CJIIIIIIIIHHHHHC",
    "CIIIIIIIIIHHHHHC",
    "CIIIIIIIHHHHHHHC",
    "CHIIIIHHHHHHHHHC",
    ".CHHIHHHHHHHHHC.",
    "..CCHHHHHHHHCC..",
    "..CHC......CHC..",
    "..CCC......CCC..",
]


@sprite("Content/Alchemy/ClayCrucibleTile.png", (36, 36))
def crucible_tile():
    return up(tile_sheet(art(CRUCIBLE_TILE, P2, name="crucible_tile"), 2, 2))


# ---- potions: cork, glass neck, round flask, gold band; liquid ramp swapped per potion ----
POTION = [
    "...KKKK...",
    "...KTNK...",
    "..%%%%%%..",
    "...%=#%...",
    "...%=#%...",
    "..<{[[(<..",
    ".<{^[[[(<.",
    "<{^[[[[((<",
    "<yggggBBb<",
    "<{[[[[(((<",
    "<[[[[((((<",
    ".<([((((<.",
    "..<<<<<<..",
]


def potion(ramp):
    pal = dict(P2); pal.update({k: hx(v) for k, v in zip("<([{^", ramp)})
    return up(art(POTION, pal, name="potion"))


@sprite("Content/Alchemy/FireOrderDraught.png", (20, 26))
def fire_order():
    return potion(("4a0e0a", "a02818", "e05a1e", "ff9a3a", "ffe8b0"))


@sprite("Content/Alchemy/MossTonic.png", (20, 26))
def moss_tonic():
    return potion(("123a1c", "2a6a2c", "4aa03a", "8ad25a", "e0ffc0"))


@sprite("Content/Alchemy/RainDraught.png", (20, 26))
def rain_draught():
    return potion(("102a6a", "1e58c0", "3c9cf0", "8ad8ff", "f0fbff"))


# ---- chalk stick and chalk marks (marks are thin chalk lines, no outline, sitting on the floor) ----
CHALK = [
    "..........",
    "......22..",
    ".....2652.",
    "....26542.",
    "...26542..",
    "..26542...",
    ".25542....",
    "24432.....",
    "2332......",
    ".22.......",
]


@sprite("Content/Ritual/ChalkItem.png", (20, 20))
def chalk_item():
    return up(art(CHALK, P2, name="chalk"))


CHALK_MARKS = [
    ["........", "........", "...55...", "..5..4..", "..4.65..", "...54...", "........", "34555543"],
    ["........", "........", "....5...", "...5.4..", "..5.6.4.", "..54545.", "........", "34555543"],
    ["........", "........", "..5...4.", "...5.5..", "....6...", "...4.5..", "..5...5.", "34555543"],
]


@sprite("Content/Ritual/ChalkTile.png", (54, 18))
def chalk_tile():
    return up(strip([art(s, P2, name="chalk_mark") for s in CHALK_MARKS]))


# ---- stabilizing candle: wax on a brass dish ----
CANDLE = [
    "....j...",
    "...jE...",
    "...Ee...",
    "..KzzK..",
    "..KzAK..",
    "..KzAK..",
    "..KzAK..",
    "..KAaK..",
    ".OyBBbO.",
    "OgBBBbbO",
]


@sprite("Content/Ritual/RiteCandleItem.png", (16, 20))
def candle_item():
    return up(art(CANDLE, P2, name="candle"))


@sprite("Content/Ritual/RiteCandleTile.png", (18, 18))
def candle_tile():
    return up(tile_sheet(art(CANDLE[:5] + CANDLE[7:], P2, name="candle_tile"), 1, 1))


# ---- rain basin: a stone bowl of water on a column, same build as the mirror pedestal ----
BASIN = [
    "........",
    "........",
    "SSSSSSSS",
    "SZ77ZZXS",
    "SuQQqqsS",
    ".SQqqsS.",
    "..SQsS..",
    "..SuqS..",
    "..SQqS..",
    "..SQqS..",
    "..SQsS..",
    "..SQqS..",
    ".SuQqsS.",
    ".SSSSSS.",
    "SuQQqqsS",
    "SSSSSSSS",
]


@sprite("Content/Ritual/RainBasinTile.png", (18, 36))
def basin_tile():
    return up(tile_sheet(art(BASIN, P2, name="basin"), 1, 2))


@sprite("Content/Ritual/RainBasinItem.png", (16, 30))
def basin_item():
    return up(art(BASIN[:9] + BASIN[10:], P2, name="basin_item"))


# ---- enemy flare (fallback body; the projectile draws its ring with prims). Hot, small, solid: easy to read ----
FLARE = [
    "........",
    "...FF...",
    "..FeeF..",
    ".FeEEeF.",
    "FeEjjEeF",
    "FEjjjjEF",
    ".FEjjEF.",
    "..FFFF..",
]


@sprite("Content/Ritual/RiteFlareProj.png", (16, 16))
def flare():
    return up(art(FLARE, P2, name="flare"))


# ---- Discord wisp: a violet flame spirit with one staring eye; dark outline keeps it readable over glow ----
WISP = [
    ".....V......",
    "....VPV..V..",
    "...VPiPVVPV.",
    "..VPiPPPpPV.",
    ".VPiPPPPppV.",
    ".VPPiMiPppV.",
    ".VpPPiPPppV.",
    ".VppPPPpppV.",
    "..VppppppV..",
    "...VVpppV...",
    "....V.VpV...",
    "........V...",
]


@sprite("Content/World/DiscordWisp.png", (24, 24))
def wisp():
    return up(art(WISP, P2, name="wisp"))


def main(names):
    for n in names or OUT:
        fn, rel, size = OUT[n]
        im = fn()
        check(im, n)
        save(im, rel, size)


if __name__ == "__main__":
    main(sys.argv[1:])
