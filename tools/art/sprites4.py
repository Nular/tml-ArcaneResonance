"""M2 round 1 textures (M2-4 vertical slice, 镇渊钉): anchor pile and the Abyss Nail debuff.

Run from the repo root:  python tools/art/sprites4.py [name ...]     (no name = all)
Same rules as docs/art/pixel-guide.md: art-pixel grids, x2, light from the top left.
"""
import sys
from PIL import Image
from pxlib import hx, art, up, save, check, tile_sheet
from sprites2 import P2, outline_auto

OUT = {}

P4 = dict(P2)
P4.update({k: hx(v) for k, v in {
    # wrought iron, cool blue-grey (dark -> bright)
    "!": "1a1a24", "&": "3c3e4e", "*": "686c80", "^": "a2a8bc", "~": "dde2ee",
}.items()})


def sprite(rel, size):
    def deco(fn):
        OUT[fn.__name__] = (fn, rel, size)
        return fn
    return deco


# Anchor pile, 1x3 tiles: a wrought-iron stake with a wide head, three iron bands,
# a molten rune in the middle (glows by meaning: it binds the Underworld), driven into a stone foot.
PILE = [
    "..!!!!..",
    ".!~^^*!.",
    "!~^^**&!",
    "!^***&&!",
    "!*&&&&&!",
    ".!!!!!!.",
    "..!^*!..",
    "..!^&!..",
    ".!!!!!!.",
    ".!~^*&!.",
    ".!!!!!!.",
    "..!^&!..",
    "..!jE!..",
    "..!Ee!..",
    "..!ef!..",
    "..!^&!..",
    ".!!!!!!.",
    ".!~^*&!.",
    ".!!!!!!.",
    "..!^&!..",
    ".S!*&!S.",
    "SuQ!!qsS",
    "SuQQqqsS",
    "SSSSSSSS",
]


@sprite("Content/Ritual/Anchor/AnchorPileTile.png", (18, 54))
def pile_tile():
    return up(tile_sheet(art(PILE, P4, name="pile"), 1, 3))


@sprite("Content/Ritual/Anchor/AnchorPileItem.png", (16, 48))
def pile_item():
    return up(art(PILE, P4, name="pile_item"))


# Abyss Nail debuff: vanilla buff frame, flesh-red ground, an iron nail driven down into a molten crack.
NAIL = [
    "!!!!!!",
    "!~^*&!",
    "!!!!!!",
    ".!^&!.",
    ".!^&!.",
    ".!^&!.",
    ".!^&!.",
    ".!*&!.",
    "..!!..",
]
CRACK = [
    "j..E..e",
    ".E.j.E.",
    "..eje..",
]


@sprite("Content/Ritual/Anchor/AbyssNailDebuff.png", (32, 32))
def abyss_nail():
    im = Image.new("RGBA", (16, 16), P4["@"]); px = im.load()
    for y in range(1, 15):
        for x in range(1, 15):
            s = x + y
            # darker flesh ground so the iron nail is the brightest thing (first try with pink was too loud)
            px[x, y] = P4["R"] if s < 9 else P4["f"] if s < 17 else P4["M"] if s < 23 else P4["F"]
    im.alpha_composite(art(CRACK, P4, name="crack"), (5, 11))
    nail = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
    nail.alpha_composite(art(NAIL, P4, name="nail"), (5, 2))
    im.alpha_composite(nail)
    return up(im)


def main(names):
    for n in names or OUT:
        fn, rel, size = OUT[n]
        im = fn()
        check(im, n)
        save(im, rel, size)


if __name__ == "__main__":
    main(sys.argv[1:])
