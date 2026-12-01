"""M2-7 textures: the arcana placeholders of docs/dev/m2/m2-6-integrate.md section 7 (Content/Ritual/Arcana/).

Run from the repo root:  python tools/art/sprites6.py [name ...]     (no name = all)
Same rules as docs/art/pixel-guide.md: art-pixel grids, x2, light from the top left.
Sigils share the gold medallion of MirrorVeilSigil / MountainSealSigil; debuffs use the vanilla black buff frame.
"""
import math
import sys
from PIL import Image
from pxlib import hx, art, up, save, check, tile_sheet
from sprites2 import outline_auto
from sprites5 import P5, buff_frame, COLUMN

OUT = {}
P6 = dict(P5)
P6.update({k: hx(v) for k, v in {
    # bronze (bell), dark -> bright
    "ア": "2e1a10", "イ": "6a4220", "ウ": "a06a30", "エ": "d49a50", "オ": "f4d090",
    # wrought iron (as sprites4)
    "!": "1a1a24", "&": "3c3e4e", "*": "686c80", "^": "a2a8bc", "~": "dde2ee",
}.items()})
BASE = "Content/Ritual/Arcana/"


def sprite(rel, size):
    def deco(fn):
        OUT[fn.__name__] = (fn, BASE + rel, size)
        return fn
    return deco


def A(rows, name):
    return art(rows, P6, name=name)


def sigil(bg, symbol):
    """15x15 art medallion: gold ring lit at the top left, a two-tone inner disc, a 7x7 symbol in the middle."""
    im = Image.new("RGBA", (15, 15), (0, 0, 0, 0)); px = im.load()
    dark, lite = hx(bg[0]), hx(bg[1])
    for y in range(15):
        for x in range(15):
            d = math.hypot(x - 7, y - 7); lit = (x - 7) + (y - 7)
            if d > 7.3:
                continue
            if d > 6.4 or 4.6 < d <= 5.3:
                px[x, y] = P6["O"]
            elif d > 5.3:
                px[x, y] = P6["y"] if lit < -4 else P6["g"] if lit < 3 else P6["b"]
            else:
                px[x, y] = lite if lit < -1 else dark
    im.alpha_composite(A(symbol, "sym"), (4, 4))
    return up(im)


def debuff(ramp4, symbol, outline, at=(2, 2)):
    w = max(len(r) for r in symbol)
    symbol = [r.center(w, ".") for r in symbol]  # shortcut: hand-typed rows of uneven length are centred, fine for symmetric symbols
    im = buff_frame(ramp4)
    g = Image.new("RGBA", (16, 16), (0, 0, 0, 0)); g.alpha_composite(A(symbol, "dsym"), at)
    im.alpha_composite(outline_auto(g, P6[outline]))
    return up(im)


def pedestal(top, name):
    rows = top + COLUMN
    return (lambda: up(tile_sheet(A(rows, name + "_tile"), 1, 2))), (lambda: up(A(rows[:9] + rows[10:], name + "_item")))


# ---------------- VeinChain (脉锁链) ----------------
@sprite("VeinChain/VeinChainSigil.png", (30, 30))
def vein_sigil():
    # two interlocked iron links; the first try with thin pale strokes read as a scribble
    return sigil(("2a1240", "5a2a8c"), [
        ".!!!...",
        "!~^*!..",
        "!^.!!!.",
        "!*!~^*!",
        ".!!^.*!",
        "...!*&!",
        "....!!.",
    ])


@sprite("VeinChain/VeinChainLink.png", (8, 12))
def vein_link():
    return up(A([".^~.", "^..*", "~..&", "^..&", "*..&", ".&&."], "link"))


@sprite("VeinChain/VeinLockDebuff.png", (32, 32))
def vein_debuff():
    return debuff(("2a1240", "5a2a8c", "8a4ad0", "c08af0"), [
        "....^~^.....",
        "...^...^....",
        "...~...*....",
        "...^...*....",
        "..!!!!!!!!..",
        "..!^~~^**!..",
        "..!~^^**&!..",
        "..!^*!!*&!..",
        "..!*&!!&&!..",
        "..!**&&&&!..",
        "..!!!!!!!!..",
    ], "V")


_t, _i = pedestal(["..^~^...", ".^...^..", ".~...*..", ".^...&..", "..*&&...", "..!^*!..", ".!~^*&!."], "chain")
OUT["chain_tile"] = (_t, BASE + "VeinChain/ChainStakeTile.png", (18, 36))
OUT["chain_item"] = (_i, BASE + "VeinChain/ChainStakeItem.png", (16, 30))


# ---------------- Requiem (安魂钟) ----------------
@sprite("Requiem/RequiemSigil.png", (30, 30))
def requiem_sigil():
    return sigil(("1e2654", "3a4f96"), [
        "...エ...",
        "..エオウ..",
        "..オエウ..",
        ".エオエウイ.",
        ".エエウウイ.",
        "イイイイイイイ",
        "...ウ...",
    ])


@sprite("Requiem/RequiemDebuff.png", (32, 32))
def requiem_debuff():
    return debuff(("1e2654", "3a4f96", "6fa0dc", "a8d8f4"), [
        "...h..h.....",
        "..h....h....",
        "....オエ.....",
        "...オエエウ...",
        "...エエウウ...",
        "..エオエウウイ..",
        "..エエウウウイ..",
        ".エエエウウウイイ.",
        ".イイイイイイイイ.",
        "....ウウ.....",
        "..h......h..",
    ], "ア")


BELL = [
    ".......アア.......",
    "......アイイア......",
    "......アウイア......",
    ".....アアアアアア.....",
    "....アエオエウウイア....",
    "...アエオエウウウイイア...",
    "...アオエエウウウイイア...",
    "...アオエウウウイイイア...",
    "...アエエウウウイイイア...",
    "...アオエウウウイイイア...",
    "..アエオエウウウウイイイア..",
    "..アエエウウウウイイイイア..",
    ".アエオエウウウウウイイイイア.",
    ".アエエエウウウウウイイイイア.",
    "アオオエエエウウウウウイイイイア",
    "アアアアアアアアアアアアアアアア",
    "......アウウア......",
    ".......アア.......",
]


@sprite("Requiem/RequiemBellProj.png", (32, 36))
def requiem_bell():
    return up(A(BELL, "bell"))


# ---------------- Hearth (炉心篝火) ----------------
FLAME7 = [
    "...j...",
    "..jE...",
    "..EEj..",
    ".jEeEj.",
    ".EeweE.",
    "EefwfeE",
    ".KnNnK.",
]


@sprite("Hearth/HearthSigil.png", (30, 30))
def hearth_sigil():
    return sigil(("4a0e0a", "a02818"), FLAME7)


@sprite("Hearth/HearthfireDebuff.png", (32, 32))
def hearth_debuff():
    return debuff(("4a0e0a", "a02818", "e05a1e", "ff9a3a"), [
        ".....j......",
        "....jE......",
        "....EEj..j..",
        "...jEeE.jE..",
        "..jEeeEjEE..",
        "..EejeeEeEj.",
        ".jEjwjeeeEE.",
        ".EewwwjeeeE.",
        ".EejwjjeeeE.",
        "..EejjjeeE..",
        "...EEEEEE...",
    ], "F")


# ---------------- Burst (通用爆发) ----------------
TRI7 = [
    "...y...",
    "...g...",
    "..ygB..",
    "..gBb..",
    ".ygBBb.",
    ".gBBbb.",
    "yggBBbb",
]


@sprite("Burst/BurstSigil.png", (30, 30))
def burst_sigil():
    return sigil(("3d2114", "7a4520"), [
        "...w...",
        "..wlw..",
        "..lml..",
        ".wlmDl.",
        ".lmmDD.",
        "wlmmDDD",
        "DDDDDDD",
    ])


_t, _i = pedestal(["...h....", "...lh...", "..hlmo..", "..lmmo..", ".hlmmDo.", ".lmmDDo.", ".OyBBbO."], "burst")
OUT["burst_tile"] = (_t, BASE + "Burst/BurstPedestalTile.png", (18, 36))
OUT["burst_item"] = (_i, BASE + "Burst/BurstPedestalItem.png", (16, 30))


# ---------------- TrueSight (真视之眼) ----------------
EYE7 = [
    ".......",
    "..yyy..",
    ".yzzzy.",
    "yz0c0zy",
    ".yzzzy.",
    "..yyy..",
    ".......",
]


@sprite("TrueSight/TrueSightSigil.png", (30, 30))
def truesight_sigil():
    return sigil(("2a1240", "5a2a8c"), [".......", "..yyy..", ".yzVzy.", "yzVwVzy", ".yzVzy.", "..yyy..", "......."])


@sprite("TrueSight/TrueSightDebuff.png", (32, 32))
def truesight_debuff():
    return debuff(("2a1240", "5a2a8c", "8a4ad0", "c08af0"), [
        ".....y......",
        "..y..y..y...",
        "............",
        "...yyyyyy...",
        "..yzzzzzzy..",
        ".yzzVVVzzzy.",
        "yzzzVwVzzzzy",
        ".yzzVVVzzzy.",
        "..yzzzzzzy..",
        "...yyyyyy...",
    ], "V")


# ---------------- SleepCloud (安眠香云) ----------------
@sprite("SleepCloud/SleepCloudSigil.png", (30, 30))
def sleep_sigil():
    return sigil(("123a1c", "2a6a2c"), [
        ".....56",
        "....4..",
        "..556..",
        ".56665.",
        "5666665",
        "4555554",
        ".44444.",
    ])


@sprite("SleepCloud/SleepCloudDebuff.png", (32, 32))
def sleep_debuff():
    return debuff(("4a3a08", "9a7a10", "e0c030", "fae878"), [
        ".......6666.",
        ".........6..",
        "........6...",
        ".......6666.",
        "....666.....",
        "...55666....",
        "..5666665...",
        ".566666665..",
        ".455555554..",
        "..4444444...",
    ], "2")


# ---------------- CrimsonTide (朱月潮汐) ----------------
@sprite("CrimsonTide/CrimsonTideDebuff.png", (32, 32))
def crimson_debuff():
    return debuff(("1a0410", "5a0c18", "a02818", "c02838"), [
        "....rrr.....",
        "..rRR.......",
        ".rR.........",
        ".rR.........",
        ".RR.........",
        ".RRr........",
        "..RRrr.rr...",
        "...RRRR.....",
        "............",
        "r.rr.rr.rr.r",
        ".r..r..r..r.",
    ], "M", at=(2, 3))


# ---------------- BrokenPath (断途石圈) ----------------
STONE_UP = ["..SSSS..", ".SuQQqS.", ".SQgqqS.", ".SQqyqS.", ".SQgqsS.", ".SQqqsS.", ".SuqqsS."]


@sprite("BrokenPath/BrokenPathDebuff.png", (32, 32))
def brokenpath_debuff():
    return debuff(("3d2114", "7a4520", "b0702c", "e0aa48"), [
        "..yyyyyyyy..",
        ".y..SSSS..y.",
        "y..SuQqS...y",
        "y.RRQqqsRR.y",
        "y..RRqsRR..y",
        "y...RRRR...y",
        "y..RRqsRR..y",
        "y.RRQqqsRR.y",
        ".y.SuqssS.y.",
        "..yyyyyyyy..",
    ], "O", at=(2, 3))


_t, _i = pedestal(STONE_UP, "brokenstone")
OUT["brokenstone_tile"] = (_t, BASE + "BrokenPath/BrokenPathStoneTile.png", (18, 36))
OUT["brokenstone_item"] = (_i, BASE + "BrokenPath/BrokenPathStoneItem.png", (16, 30))


def main(names):
    for n in names or OUT:
        fn, rel, size = OUT[n]
        im = fn()
        check(im, n)
        save(im, rel, size)


if __name__ == "__main__":
    main(sys.argv[1:])
