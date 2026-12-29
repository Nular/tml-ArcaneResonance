"""A brass wick between two crescent arms. Draw with the same 2px grid as the other pedestals."""
from pxlib import ROOT, PAL, art, hx, tile_sheet, up

# The ember floats above a split flame. The two metal arms repeat its shape.
LAMP = [
    "....i...",
    "...iP...",
    "...p.V..",
    "V...Pr.V",
    "gV.Pit.V",
    "ByVPwPoB",
    "VgipypgV",
    ".VgPPgV.",
    ".OBygBO.",
    "..SgsS..",
    "..SygS..",
    "..SgBS..",
    ".SgPpgS.",
    ".SyggBS.",
    "SuqQQqsS",
    "SssSSssS",
]
PALETTE = PAL | {
    "t": hx("feccad"), "P": hx("ff74a1"), "p": hx("c13b80"),
    "r": hx("ec6876"), "V": hx("53224b"), "i": hx("ffeecc"),
    "o": hx("722248"), "Q": hx("71649b"), "s": hx("433a64"),
    "g": hx("eda459"), "y": hx("ffe08e"),
}

if __name__ == "__main__":
    target = ROOT / "Content" / "Visitors"
    sprite = art(LAMP, PALETTE)
    up(sprite).save(target / "CallingLampItem.png")
    up(tile_sheet(sprite, 1, 2).crop((0, 0, 8, 18))).save(target / "CallingLampTile.png")
