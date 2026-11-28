"""Round 3 textures (M1-7): the Mountain Seal rite (重山印) placeholders.

Run from the repo root:  python tools/art/sprites3.py [name ...]     (no name = all)
Same rules as docs/art/pixel-guide.md: art-pixel grids, x2, light from the top left.
"""
import sys
from PIL import Image
from pxlib import hx, art, up, save, check, tile_sheet
from sprites2 import P2, outline_auto

OUT = {}

P3 = dict(P2)
P3.update({k: hx(v) for k, v in {
    # earth / umber (Earth aspect)
    "[": "3a2410", "]": "6e4a26", "{": "a07440", "}": "cfa86a",
}.items()})


def sprite(rel, size):
    def deco(fn):
        OUT[fn.__name__] = (fn, rel, size)
        return fn
    return deco


# Mountain seal sigil: the same gold medallion family as the mirror veil sigil,
# with a snow-capped stone peak over a band of water inside.
MOUNTAIN_SIGIL = [
    ".....OOOOO.....",
    "...OOyyggBOO...",
    "..OygOOOOOBbO..",
    ".OygO[[[[[ObbO.",
    ".OgO[[[w[[[ObO.",
    "OygO[[[wu[[[ObO",
    "OgO[[[uuQq[[ObO",
    "OgO[[uQQqs[[ObO",
    "OgO[uQQqqss[ObO",
    "ObOuQQqqsssSObO",
    ".ObOZZ7ZZZXObO.",
    ".ObbOXXZXXObbO.",
    "..ObbOOOOObbO..",
    "...OObbbbbOO...",
    ".....OOOOO.....",
]


@sprite("Content/Ritual/MountainSealSigil.png", (30, 30))
def mountain_sigil():
    return up(art(MOUNTAIN_SIGIL, P3, name="mountain_sigil"))


# Mountain press debuff: vanilla buff frame, umber ground, a boulder bearing down with two chevrons under it.
BOULDER = [
    "..SSSSSS..",
    ".SuQQQqqS.",
    "SuQQQqqqsS",
    "SQQqqqqssS",
    "SQqqqsssSS",
    "SqqssssssS",
    ".SSSSSSSS.",
]
CHEVRON = [  # one solid two-pixel chevron reads better than thin lines (thin outlined lines turned into a net)
    "yy...gg",
    "yyy.ggg",
    ".yygBg.",
    "..yBb..",
    "...b...",
]


@sprite("Content/Ritual/MountainPressDebuff.png", (32, 32))
def mountain_press():
    im = Image.new("RGBA", (16, 16), P3["@"]); px = im.load()
    for y in range(1, 15):
        for x in range(1, 15):
            s = x + y
            px[x, y] = P3["}"] if s < 9 else P3["{"] if s < 17 else P3["]"] if s < 23 else P3["["]
    im.alpha_composite(art(BOULDER, P3, name="boulder"), (3, 1))
    chev = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
    chev.alpha_composite(art(CHEVRON, P3, name="chevron"), (5, 9))
    im.alpha_composite(outline_auto(chev, P3["O"]))
    return up(im)


# Stone pedestal, 1x2 tiles: a squat rough column carrying an umber boulder with a gold rune.
STONE_PED = [
    "........",
    "..[[[[..",
    ".[}{{][.",
    "[}{y{]][",
    "[{{y]]][",
    ".[]]]][.",
    "SSSSSSSS",
    "SuQQqqsS",
    ".SQqqsS.",
    ".SQqssS.",
    ".SQqqsS.",
    ".SuqqsS.",
    ".SQqssS.",
    "SSSSSSSS",
    "SuQQqqsS",
    "SSSSSSSS",
]


@sprite("Content/Ritual/StonePedestalTile.png", (18, 36))
def stone_ped_tile():
    return up(tile_sheet(art(STONE_PED, P3, name="stone_ped"), 1, 2))


@sprite("Content/Ritual/StonePedestalItem.png", (16, 30))
def stone_ped_item():
    return up(art(STONE_PED[:9] + STONE_PED[10:], P3, name="stone_ped_item"))


def main(names):
    for n in names or OUT:
        fn, rel, size = OUT[n]
        im = fn()
        check(im, n)
        save(im, rel, size)


if __name__ == "__main__":
    main(sys.argv[1:])
