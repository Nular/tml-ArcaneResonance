"""ArcaneResonance textures, hand-placed at art-pixel resolution (1 art px = 2x2 texture px).

Run from the repo root:  python tools/art/sprites.py [name ...]     (no name = all)
Sizes and tile frame layouts must match the code; save() refuses a wrong size.
Light comes from the top left. Outlines use each material's darkest colour, lighter on lit edges.
"""
import sys
from pxlib import art, up, save, check, tile_sheet, fit, PAL

OUT = {}


def sprite(rel, size):
    def deco(fn):
        OUT[fn.__name__] = (fn, rel, size)
        return fn
    return deco


# Observation prism: a cut glass prism in a brass cradle with a short grip.
# Left face catches the light, a white ridge, the right face in shade with a little spectrum leaking out.
PRISM = [
    ".......oo.......",
    "......Dwho......",
    "......Dwmo......",
    ".....Dhwmmo.....",
    ".....Dhwmdo.....",
    "....Dhhwmmdo....",
    "....Dlhwmldo....",
    "...Dhlhwmcldo...",
    "..Oglhlwmmldb...",
    "..Oglllwmmmrbo..",
    ".OygggBBBBbbbbO.",
    "..OgBBBrBbbbbO..",
    "....OObbbbOO....",
    "......OgbO......",
    "......OgbO......",
    ".......OO.......",
]


@sprite("Content/Research/ObservationPrism.png", (32, 32))
def prism():
    return up(art(PRISM, name="prism"))


# Arcane crystal: GREY ramp only (1..6). Item.color multiplies it with the crystal's aspect colour,
# so the dark grey outline turns into a dark tinted outline in game.
CRYSTAL = [
    "......11.....",
    ".....1561....",
    ".....15631...",
    "....145631...",
    "....1456321..",
    "....1456321..",
    "...14456321..",
    "...14556321..",
    ".1.14456321..",
    "151144563221.",
    "15414456321..",
    "15431456321..",
    "1433156321...",
    ".122115621...",
    "..11..1111...",
]


@sprite("Content/Alchemy/ArcaneCrystal.png", (26, 30))
def crystal():
    return up(art(CRYSTAL, name="crystal"))


# Crystal seed: three violet points growing out of a stone nugget.
SEED = [
    "....V.....",
    "...ViV....",
    "...VPV.V..",
    ".V.VPpVPV.",
    "ViVVPpVpV.",
    "VPpVPpVpV.",
    "SQQqqqqssS",
    "SQqqqsssS.",
    ".SqsssssS.",
    "..SSSSSS..",
]


@sprite("Content/Alchemy/CrystalSeed.png", (20, 20))
def crystal_seed():
    return up(art(SEED, name="crystal_seed"))


# Emberbloom seeds: two dark-red seeds with an ember speck, like vanilla herb seeds.
EMBER_SEEDS = [
    "..FFF.....",
    ".FjEfF....",
    ".FEeffF...",
    "..FfffF...",
    "...FFF.FF.",
    ".FF...FjEF",
    "FEfF..FEfF",
    "FefF...FF.",
    ".FF.......",
    "..........",
]


@sprite("Content/Alchemy/EmberbloomSeeds.png", (20, 20))
def ember_seeds():
    return up(art(EMBER_SEEDS, name="ember_seeds"))


# Emberbloom: three flame-tongue petals round a hot core, on a leafy stem.
EMBERBLOOM = [
    ".....FF.....",
    "....FeEF....",
    ".FF.FEjF.FF.",
    "FeEFFEjFFEeF",
    ".FEjEjjEEeF.",
    "..FfEjjEfF..",
    "...FfeefF...",
    ".....GLG....",
    ".GGG.GLG....",
    "GxLLGGLGGGG.",
    ".GLkkGLGLxLG",
    "..GGG.GLkGG.",
    "......GG....",
]


@sprite("Content/Alchemy/Emberbloom.png", (24, 26))
def emberbloom():
    return up(art(EMBERBLOOM, name="emberbloom"))


# Herb tile: 3 growth stages in frameX (0 / 18 / 36), one 16x16 frame each.
BLOOM_STAGES = [
    ["........", "........", "........", "........", "..GG.GG.", ".GxLGLkG", "..GGLGG.", "...GLG.."],
    ["........", "...FF...", "..FefF..", "..FffF..", "...GG...", "GG.GLGG.", "GxLGLkG.", ".GG.LG.."],
    ["FF.FF.FF", "FEFEjFeF", ".FEjjEF.", "..FeeF..", "...GL...", ".GG.LGG.", "GxLGLkG.", "..GGLG.."],
]


@sprite("Content/Alchemy/EmberbloomTile.png", (54, 18))
def emberbloom_tile():
    from pxlib import strip
    return up(strip([art(s, name="bloom_stage") for s in BLOOM_STAGES]))


# Crystal cluster tile: 3 tiers in frameX, grey ramp (tinted by code like the item).
CLUSTER = [
    ["........", "........", "........", "...11...", "..1561..", "..15631.", "..14531.", ".111111."],
    ["........", "....11..", "...1561.", "...15631", ".1.14531", "15114531", "14314321", "11111111"],
    ["...11...", "..1561..", "..15631.", "1.156311", "51145631", "45145321", "43145321", "11111111"],
]


@sprite("Content/Alchemy/CrystalClusterTile.png", (54, 18))
def crystal_tile():
    from pxlib import strip
    return up(strip([art(s, name="cluster") for s in CLUSTER]))


# Research table, 3x2 tiles: a wooden desk with a candle, an open book and a small prism.
TABLE_TILE = [
    "...j....................",
    "..jE.............oo.....",
    "...e............Dwmo....",
    "..KzK..........Dhwmdo...",
    "..KzK.aaaa.aaaa.Dlwmdo..",
    "..KAKazAAzazAAzaOgBBbO..",
    "..KAKaAAAAaAAAAa.OObO...",
    "KTTTTTTTTTTTTTTTTTTTTTTK",
    "K" + "t" * 21 + "NK",
    "K" + "N" * 20 + "nnK",
    "." + "K" * 22 + ".",
    ".KtNK" + "." * 14 + "KNnK.",
    ".KtNK" + "K" * 14 + "KNnK.",
    ".KtNK" + "N" * 14 + "KNnK.",
    ".KtNK" + "K" * 14 + "KNnK.",
    ".KKKK" + "." * 14 + "KKKK.",
]


@sprite("Content/Research/ResearchTableTile.png", (54, 36))
def table_tile():
    return up(tile_sheet(art(TABLE_TILE, name="table_tile"), 3, 2))


TABLE_ITEM = [
    "..j.............",
    "..E.aaaaaaaaaaa.",
    ".KzKazAAzazAAza.",
    ".KAKaAAAAaAAAAa.",
    "KTTTTTTTTTTTTTTK",
    "K" + "t" * 13 + "NK",
    "K" + "N" * 12 + "nnK",
    "." + "K" * 14 + ".",
    ".KtK........KnK.",
    ".KtKKKKKKKKKKnK.",
    ".KtKNNNNNNNNKnK.",
    "." + "K" * 14 + ".",
]


@sprite("Content/Research/ResearchTableItem.png", (32, 24))
def table_item():
    return up(art(TABLE_ITEM, name="table_item"))


# Rite core, 2x2 tiles: a stone altar with gold rune inlay and a floating Order-gold orb.
RITE_CORE = [
    "......OOOO......",
    ".....OyygBO.....",
    "....OyyggBbO....",
    "....OygggBbO....",
    "....OgBBBbbO....",
    ".....ObbbbO.....",
    "......OOOO......",
    "................",
    "..SSSSSSSSSSSS..",
    "..SuuQQQQQQqqS..",
    "...SqqqqqqqsS...",
    "...SQqgqqgqsS...",
    "...SQqqyyqqsS...",
    "...SqqqqqqssS...",
    "..SuQQqqqqqssS..",
    "..SSSSSSSSSSSS..",
]


@sprite("Content/Ritual/RiteCoreTile.png", (36, 36))
def core_tile():
    return up(tile_sheet(art(RITE_CORE, name="core"), 2, 2))


@sprite("Content/Ritual/RiteCoreItem.png", (32, 32))
def core_item():
    return up(art(RITE_CORE, name="core"))


# Mirror pedestal, 1x2 tiles: a slim stone column holding a glass mirror in brass prongs.
PEDESTAL = [
    "...oo...",
    "..Dwho..",
    ".Dhwmdo.",
    ".Dlwmdo.",
    "..Dlmo..",
    "..OyBO..",
    ".OgBBbO.",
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


@sprite("Content/Ritual/MirrorPedestalTile.png", (18, 36))
def pedestal_tile():
    return up(tile_sheet(art(PEDESTAL, name="pedestal"), 1, 2))


@sprite("Content/Ritual/MirrorPedestalItem.png", (16, 30))
def pedestal_item():
    return up(art(PEDESTAL[:9] + PEDESTAL[10:], name="pedestal_item"))


# Mirror veil sigil: gold medallion, a ring of fire, a mirror diamond at its heart.
SIGIL = [
    ".....OOOOO.....",
    "...OOyyggBOO...",
    "..OygOOOOOBbO..",
    ".OygOFeeeFObbO.",
    ".OgOFEeoefFObO.",
    "OygOFEohofFObbO",
    "OgOFEohwmofFObO",
    "OgOFohwwmdofObO",
    "OgOFEolmdofFObO",
    "ObOFEeodofFFObO",
    ".ObOFeeoffFObO.",
    ".ObbOFfffFObbO.",
    "..ObbOOOOObbO..",
    "...OObbbbbOO...",
    ".....OOOOO.....",
]


@sprite("Content/Ritual/MirrorVeilSigil.png", (30, 30))
def sigil():
    return up(art(SIGIL, name="sigil"))


# Debuff icon: vanilla buff icons keep a black 1-art-px frame; inside, a dazzled red eye and a glare star.
BUFF = [
    "XXXXXXXXXXXXXXXX",
    "XbbbBBBBBBgggwgX",
    "XbbBBBBBBBggwwwX",
    "XbbBBBBBBBBggwgX",
    "XbbBBBBBBBBBBggX",
    "XbBBBOOOOOOBBBgX",
    "XbBOOzzzzzzOOBBX",
    "XBOzzzRRMRzzzOBX",
    "XOzzzRwMMMRzzzOX",
    "XBOzzzRMMRzzzOBX",
    "XbBOOzzzzzzOOBBX",
    "XbbBBOOOOOOBBBBX",
    "XbbbBBBBBBBBBBbX",
    "XObbbbbbbbbbbbbX",
    "XOObbbbbbbbbbbOX",
    "XXXXXXXXXXXXXXXX",
]


@sprite("Content/Ritual/MirrorGlareDebuff.png", (32, 32))
def buff():
    pal = dict(PAL); pal["X"] = (0, 0, 0, 255)
    return up(art(BUFF, pal, name="buff"))


# Arcane debugger: a steel rod with a cyan gem in a claw, brass pommel; held diagonally like vanilla staffs.
DEBUGGER = [
    "............oo..",
    "...........ohlo.",
    "..........ohlmdo",
    ".........SSmmdo.",
    "........SuqSoo..",
    ".......SuqS.....",
    "......SuqS......",
    ".....SuqS.......",
    "....SuqS........",
    "...SuqS.........",
    "..SuqS..........",
    ".SuqS...........",
    "OyRO............",
    "OBbO............",
    ".OO.............",
    "................",
]


@sprite("Content/Debug/ArcaneDebugger.png", (32, 32))
def debugger():
    return up(art(DEBUGGER, name="debugger"))


@sprite("icon.png", (80, 80))
def icon():
    """Mod icon: the observation prism over a gold magic circle on deep violet."""
    import math
    from PIL import Image
    a = Image.new("RGBA", (40, 40), PAL["V"]); px = a.load()
    cx = cy = 19.5
    for y in range(40):
        for x in range(40):
            d = math.hypot(x - cx, y - cy)
            lit = (x - cx) + (y - cy) < 0  # top-left half of a ring catches the light
            if x in (0, 39) or y in (0, 39):
                px[x, y] = PAL["S"]
            elif 16.5 <= d < 17.6:
                px[x, y] = PAL["y"] if lit and d < 17.1 else PAL["g"]
            elif 17.6 <= d < 18.6:
                px[x, y] = PAL["b"]
            elif 13.6 <= d < 14.5:
                px[x, y] = PAL["B"] if lit else PAL["b"]
            elif d < 11:
                px[x, y] = PAL["v"]

    def line(x0, y0, x1, y1, c):
        n = max(abs(x1 - x0), abs(y1 - y0))
        for k in range(n + 1):
            px[round(x0 + (x1 - x0) * k / n), round(y0 + (y1 - y0) * k / n)] = c

    for k in range(2):  # hexagram: two triangles inscribed in the inner ring
        pts = [(cx + 13 * math.sin(math.radians(120 * i + 180 * k)), cy - 13 * math.cos(math.radians(120 * i + 180 * k))) for i in range(3)]
        for i in range(3):
            (x0, y0), (x1, y1) = pts[i], pts[(i + 1) % 3]
            line(round(x0), round(y0), round(x1), round(y1), PAL["m"] if k == 0 else PAL["d"])
    pr = art(PRISM, name="prism"); ppx = pr.load()
    for y in range(pr.height):  # 1 art px dark halo so the hexagram lines do not touch the prism
        for x in range(pr.width):
            if ppx[x, y][3]:
                for dx in (-1, 0, 1):
                    for dy in (-1, 0, 1):
                        px[12 + x + dx, 11 + y + dy] = PAL["V"]
    a.alpha_composite(pr, (12, 11))
    return up(a)


def main(names):
    for n in names or OUT:
        fn, rel, size = OUT[n]
        im = fn()
        check(im, n)
        save(im, rel, size)


if __name__ == "__main__":
    main(sys.argv[1:])
