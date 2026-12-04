"""M5 art (group A): redraw of the placeholder / self-rated weak images, plus staged additions.

Every sprite is a hand-typed character grid at art resolution (1 art px = 2x2 texture px), alpha 0/255, light top left,
outline = the material's darkest colour. Output goes to docs/art/m5/new/<Name>.png; `--install` also copies the
replacement images over their Content/ path (same name, same size).
Run:  python tools/art/m5_art.py [Name ...] [--install]
"""
import math
import shutil
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from m4_lib import pal, A, I, up, outline, debuff, medallion, check, ROOT, hx  # noqa: E402

NEW = ROOT / "docs/art/m5/new"
BUILD = {}      # name -> (function, content path or None, (w, h))


def sprite(name, content, size):
    def deco(fn):
        BUILD[name] = (fn, content, size)
        return fn
    return deco


# ------------------------------------------------------------------------------------------------ 1 BindDebuff
BIND_RAMP = ("16243f", "28406a", "3e66a0", "6a98d8")   # iron blue, dark -> light

BIND_SYM = [
    "...lhhhmd...",
    "...lh..md...",
    "...lh..md...",
    "...lh..md...",
    ".llssssssdd.",
    ".ccssccssCC.",
    "ckkcckkcckkc",
    ".CCssCCssCC.",
    ".lsskkkkssd.",
    ".lssskkssdd.",
    ".lddddddddd.",
]
BIND_PAL = pal("l=b4c6de h=eef4ff m=7a8cab d=2c3850 s=4a5a7c c=cfdcef C=8a9ab4 k=0c1424")

@sprite("BindDebuff", "Content/Ritual/Arcana/BasicBind/BindDebuff.png", (32, 32))
def bind():
    return debuff(BIND_RAMP, BIND_SYM, BIND_PAL, "070c18")


# ------------------------------------------------------------------------------------------------ 2 AnchorDebuff
ANCHOR_RAMP = ("07242c", "0f4a52", "1a7c80", "3eb4ae")  # deep sea teal, dark -> light

ANCHOR_SYM = [
    "....lhhm....",
    "....l..m....",
    "....lhhm....",
    ".lhhhhhhhmd.",
    "....lhmd....",
    "....lhmd....",
    "....lhmd....",
    "l...lhmd...m",
    "ll..lhmd..mm",
    ".lllhhmmmmd.",
    "..lhhhmmmd..",
    "....mmdd....",
]
ANCHOR_PAL = pal("l=a8e8e0 h=e6fffa m=62b8b4 d=2a6a70")


@sprite("AnchorDebuff", "Content/Ritual/Arcana/BasicAnchor/AnchorDebuff.png", (32, 32))
def anchor():
    return debuff(ANCHOR_RAMP, ANCHOR_SYM, ANCHOR_PAL, "04141a")


# ------------------------------------------------------------------------------------------------ 3 LeyPliers
PLIERS = [
    "KKKKK...............",
    "KTTTTtNK............",
    "KTTttNNnKKK.........",
    ".KKKtNNNnnnoooooo...",
    "....KKtNNnnhllmmmo..",
    "......KKKnnhlmmmwcoo",
    ".........KmmhlmmwWco",
    ".........Kmmmssooooo",
    "......KKKtNmmmmmwcoo",
    "....KKtNNnnmmmssso..",
    ".KKKNNnnnnnoooooo...",
    "KtNNnnnnKKK.........",
    "KNNnnKKK............",
    "KKKKK...............",
]
PLIERS_PAL = pal("o=1a2236 s=3c4a68 m=6e7e98 l=a4b4cc h=e4edf8 K=3b2416 N=8f5e36 n=6b4428 t=b57f4c T=d6a46c "
                 "c=1fa3a8 d=0e5a62 w=6ee6d8 W=d8fff6")

@sprite("LeyPliers", "Content/World/Nodes/LeyPliers.png", (40, 28))
def pliers():
    return I(PLIERS, PLIERS_PAL, "LeyPliers")


# ------------------------------------------------------------------------------------------------ 4 GenericMirrorSigil
MIRROR = [
    "..ooooo..",
    ".ouuuuuo.",
    "ouggWmmqo",
    "ougWmmWqo",
    "ouWmmWdqo",
    "oummmddqo",
    ".oqqqsso.",
    "...oyBo..",
    "...oooo..",
]
MIRROR_PAL = pal("y=ffe08a B=b0702c o=1c2638 u=e6e4f2 q=9690ae s=5a5878 g=b8ecff m=5aa0e0 d=2c64b0 W=ffffff")

@sprite("GenericMirrorSigil", "Content/Ritual/Arcana/BasicMirror/GenericMirrorSigil.png", (30, 30))
def mirror():
    return medallion(("0c1a42", "1e4080"), MIRROR, MIRROR_PAL)


def cloud(sil_rows, core, swirl, stars, core_r2):
    """Recolour a hand-kept silhouette ('#') by depth: o outline, v rim, p body, P light, i hot core; then hand-placed swirl (dark v),
    core pixels (W) and stars (char given). Depth shading, not a light direction: the cloud is turned by code or sits in a round seal."""
    h, w = len(sil_rows), len(sil_rows[0])
    sil = [[ch == "#" for ch in r] for r in sil_rows]
    g = [["." for _ in range(w)] for _ in range(h)]

    def inn(x, y):
        return 0 <= x < w and 0 <= y < h and sil[y][x]
    for y in range(h):
        for x in range(w):
            if not sil[y][x]:
                continue
            d = 1
            while d < 4 and all(inn(x + dx, y + dy) for dx in range(-d, d + 1) for dy in range(-d, d + 1)):
                d += 1
            g[y][x] = "o" if d == 1 else "v" if d == 2 else "p" if d == 3 else "P"
    cx, cy = (w - 1) / 2, (h - 1) / 2
    for y in range(h):
        for x in range(w):
            if g[y][x] == "P" and (x - cx) ** 2 + (y - cy) ** 2 <= core_r2:
                g[y][x] = "i"
    for x, y in swirl:
        if g[y][x] in "pPi":
            g[y][x] = "v"
    for x, y in core:
        g[y][x] = "W"
    for x, y, ch in stars:
        g[y][x] = ch
    return ["".join(r) for r in g]

# ------------------------------------------------------------------------------------------------ 5 PillarNebulaSigil
NEB_SYM = cloud([
    "...#.#...",
    "..#####..",
    ".#######.",
    "#########",
    "#########",
    "#########",
    ".#######.",
    "..#####..",
    "....#....",
], [(4, 4)], [(3, 5), (3, 4), (4, 3), (5, 3)], [(2, 2, "w"), (6, 5, "y"), (5, 7, "w")], 2.5)
NEB_PAL = pal("o=561670 v=8038b0 p=c070e0 P=f0a8f8 i=fff0ff w=ffffff W=ffffff y=fff0a0")

@sprite("PillarNebulaSigil", "Content/Ritual/Arcana/PillarResonance/PillarNebulaSigil.png", (30, 30))
def neb_sigil():
    return medallion(("1c0a2c", "3a1450"), NEB_SYM, NEB_PAL)


# ------------------------------------------------------------------------------------------------ 6 EmberNebula
EMBER = cloud([
    ".............",
    "..#.....#....",
    "..#########..",
    ".###########.",
    ".###########.",
    "############.",
    "#############",
    ".############",
    ".###########.",
    "..#########..",
    "...#######...",
    ".....###.....",
    ".............",
], [(6, 6), (7, 6), (6, 7)], [(4, 7), (4, 6), (5, 5), (6, 4), (8, 5), (8, 8), (7, 9), (6, 9)], [(4, 3, "w"), (9, 6, "w"), (3, 8, "y"), (8, 2, "y")], 4)
EMBER_PAL = NEB_PAL


@sprite("EmberNebula", "Content/Ritual/Arcana/PillarResonance/EmberNebula.png", (26, 26))
def ember():
    return I(EMBER, EMBER_PAL, "EmberNebula")


# ------------------------------------------------------------------------------------------------ 7 UltNebulaProj
# Silhouette of the cloud (hand-kept from the old one, which had a good lobed shape), recoloured by depth: outline, rim, body, light,
# plus a hand-placed two-arm swirl of dark lines, a white-hot core and stars. The code draws it untinted and spins it (time * 0.4),
# so the shading is by depth, not by a light direction.
ULT_SIL = [
    "....................",
    "....................",
    "........#...#.......",
    "......#########.....",
    ".....###########....",
    "....############....",
    "....#############...",
    "....############....",
    "...##############...",
    "..################..",
    ".#################..",
    ".##################.",
    ".#################..",
    "..################..",
    "...##############...",
    "....############....",
    "......#######.......",
    ".......#####........",
    ".........#..........",
    "....................",
]
ULT_SWIRL = [(8, 8), (7, 7), (6, 6), (6, 5), (7, 4), (8, 4), (9, 4), (11, 11), (12, 12), (13, 13), (13, 14), (12, 15), (11, 15), (10, 15)]
ULT_STARS = [(12, 6, "w"), (5, 10, "W"), (14, 11, "w"), (8, 14, "y"), (10, 5, "y")]


def ult_grid():
    return cloud(ULT_SIL, [(9, 9), (10, 9), (9, 10), (10, 10)], ULT_SWIRL, ULT_STARS, 6)


ULT_PAL = NEB_PAL

@sprite("UltNebulaProj", "Content/Glyphs/Fx/UltNebulaProj.png", (40, 40))
def ult():
    return I(ult_grid(), ULT_PAL, "UltNebulaProj")


# ------------------------------------------------------------------------------------------------ 9 CelestialDraughtBuff (staged)
CEL_RAMP = ("0c0a2c", "1e1a5a", "3a34a0", "6a62d8")   # night indigo, dark -> light
CEL_SYM = [
    "...hhhh.....",
    "..hhyyd.....",
    ".hhyd...w...",
    ".hyd...www..",
    "hhyd....w...",
    "hyyd........",
    "hyyd.....y..",
    "hhyd........",
    ".hyd........",
    ".hhyd.......",
    "..hhyyd.....",
    "...hhhh.....",
]
CEL_PAL = pal("h=fff4b0 y=e0b040 d=a07020 w=ffffff")


@sprite("CelestialDraughtBuff", None, (32, 32))   # staged: Content/Potions2/CelestialDraughtBuff.png, needs the Texture line in M4Potions.cs:56
def celestial_buff():
    return debuff(CEL_RAMP, CEL_SYM, CEL_PAL, "0a0820")


# ------------------------------------------------------------------------------------------------ 10-13 ultimate glyph items (staged)
# 32x32 tablets: a stone slab in a brass frame, one 8x8 emblem per pillar (same colours as that pillar's sigil, ember and projectile).
TABLET_PAL = pal("o=2a1810 y=ffe08a g=e0aa48 B=b0702c b=7a4520 S=1c1830 s=2c2646 q=3e3860")
SUN_EMB = ["...yy...", ".y.jj.y.", "..jEEj..", "yjEwwEjy", "yjEwwEjy", "..jEEj..", ".y.jj.y.", "...yy..."]
SUN_PAL = pal("y=ffe08a j=ffc040 E=ff7a1e w=ffffff")
SHARD_EMB = ["...dd...", "...cc...", "..cWWc..", "dcWWWWcd", "dcWWWWcd", "..cWWc..", "...cc...", "...dd..."]
FALL_EMB = [".......d", "......dc", ".....dcc", "....dccd", "...dcWc.", "..dcWWc.", ".dcWWWd.", ".cWWWc.."]
CLOUD_EMB = ["..###...", ".#####..", "########", "########", "########", ".######.", "..####.."]


def tablet(emblem, epal):
    g = [["." for _ in range(16)] for _ in range(16)]
    for y in range(16):
        for x in range(2, 14):
            corner = (x in (2, 13)) and (y in (0, 15))
            if corner:
                continue
            edge = x in (2, 13) or y in (0, 15)
            ring = x in (3, 12) or y in (1, 14)
            if edge:
                g[y][x] = "o"
            elif ring:
                g[y][x] = "y" if (x == 3 or y == 1) and not (x == 12 or y == 14) else "B" if (x == 12 or y == 14) and not (x == 3 or y == 1) else "g"
            else:
                g[y][x] = "S" if y > 3 and y < 12 else "s"
    rows = ["".join(r) for r in g]
    base = A(rows, TABLET_PAL, "tablet")
    emb = A(emblem, epal, "emblem")
    base.alpha_composite(emb, (4, 4))
    return up(base)


@sprite("SunfallGlyphItem", None, (32, 32))
def item_sun():
    return tablet(SUN_EMB, SUN_PAL)


@sprite("StarshatterGlyphItem", None, (32, 32))
def item_shard():
    return tablet(SHARD_EMB, pal("d=0e5a62 c=1fa3a8 W=d8fff6"))


@sprite("NebulaFallGlyphItem", None, (32, 32))
def item_cloud():
    rows = cloud(CLOUD_EMB + ["........"], [(3, 3), (4, 3)], [(2, 4), (3, 5)], [(2, 1, "w"), (6, 4, "y")], 2)
    return tablet(rows, NEB_PAL)


@sprite("StarfallGlyphItem", None, (32, 32))
def item_fall():
    return tablet(FALL_EMB, pal("d=1c3c9a c=3c7ae0 W=ffffff"))

# ------------------------------------------------------------------------------------------------ build
def main():
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    install = "--install" in sys.argv
    NEW.mkdir(parents=True, exist_ok=True)
    for name, (fn, content, size) in BUILD.items():
        if args and name not in args:
            continue
        im = fn()
        if im.size != size:
            raise SystemExit(f"{name}: size {im.size} != {size}")
        im.save(NEW / f"{name}.png")
        check(im, name)
        if install and content:
            shutil.copyfile(NEW / f"{name}.png", ROOT / content)
            print("  installed", content)


if __name__ == "__main__":
    main()
