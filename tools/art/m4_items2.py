"""M4 art, set 'items2': 4 resonance embers, bell/disc pedestals, 2 potions, node tools, 3 accessories, aether crystal frame."""
import math
from PIL import Image
import m4_lib as L
from m4_lib import pal, A, I, up, hx, outline, pad, blank, put, rows_of, poly
import sprites5 as s5
from pxlib import tile_sheet


# =============================================================================================== 共振余烬 ×4 (11x11 art -> 22x22)
def _ember(rows_fn, ramp, ol):
    """ramp: 4 hex dark..light; draws a lit mask; returns 2x image. rows_fn(x, y) -> level 0..3 or None."""
    W = H = 11
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0)); px = im.load()
    c = [hx(v) for v in ramp]
    for y in range(H):
        for x in range(W):
            v = rows_fn(x, y)
            if v is not None:
                px[x, y] = c[v] if v >= 0 else hx(ol)
    return up(outline(pad(im, 1, 1, 1, 1), hx(ol)))


def ember_solar():
    """日耀: a flame-shaped coal, orange body, white-gold core, pointed top."""
    def f(x, y):
        # teardrop: wide at the bottom, point at the top
        t = y / 10.0
        hw = 0.6 + 4.4 * min(1.0, t * 1.15) ** 0.8 if y < 9 else 3.4 - (y - 9) * 1.4
        if y == 10:
            hw = 2.2
        d = abs(x - 5)
        if d > hw:
            return None
        e = (x - 5) / max(hw, 1) 
        core = math.hypot(x - 4.6, y - 6.2)
        if core < 1.5:
            return 3
        if core < 2.7 and d < hw - 1:
            return 2
        return 1 if (d < hw - 0.9 and x - 5 + (y - 5) * 0.3 < 1.5) else 0
    return _ember(f, ("a02818", "e05a1e", "ffa030", "fff0a0"), "4a0e0a")


def ember_vortex():
    """星旋: a ring with spiral arms, teal; the hole is dark."""
    def f(x, y):
        dx, dy = x - 5, y - 5
        r = math.hypot(dx, dy)
        if r > 5.2:
            return None
        if r < 1.6:
            return -1 if r < 1.1 else 0
        ang = math.atan2(dy, dx)
        arm = (ang / (2 * math.pi) * 3 + r * 0.32) % 1.0
        if r > 4.4:
            return 0
        return 3 if arm < 0.2 else 2 if arm < 0.55 else 1
    return _ember(f, ("0c3a40", "1a8a88", "58d8c8", "d8fff4"), "082a30")


NEBULA_ROWS = [
    "...ooooo...",
    "..oPPPPPo..",
    ".oPPwPPPPo.",
    "oPPPPPPmPPo",
    "oPmPPPPPwPo",
    "oPPPPmPPPpo",
    ".opPPPPppo.",
    ".oppmpppoo.",
    "..ooppooo..",
    "....oooo...",
]


def ember_nebula():
    """星云: a lumpy cloud of puffs with two white stars inside (hand-typed)."""
    return up(A(NEBULA_ROWS, pal("o=381038 p=9a2c90 m=d060c0 P=f080d8 w=ffffff"), "nebula"))

def ember_stardust():
    """星尘: a four-point star, bright blue; two small stars beside it."""
    def f(x, y):
        dx, dy = abs(x - 5), abs(y - 5)
        if dx ** 0.55 + dy ** 0.55 <= 2.55 ** 0.55 * 1.7 / 1.0 * 0.62 + 0.0 and True:
            pass
        r = (dx ** 0.6 + dy ** 0.6) ** (1 / 0.6)
        if r > 5.3:
            return None
        if r < 1.3:
            return 3
        return 2 if (x - 5 + y - 5) < 0 and r < 3.4 else 1 if r < 4.2 else 0
    return _ember(f, ("1a3a9a", "3c78e8", "98c8ff", "ffffff"), "0a1a50")


EMBERS = [("EmberSolar", "日耀", ember_solar, "火红橙的火苗形煤，白金芯"),
          ("EmberVortex", "星旋", ember_vortex, "青绿的螺旋圆环"),
          ("EmberNebula", "星云", ember_nebula, "粉紫云团，里面两点白星"),
          ("EmberStardust", "星尘", ember_stardust, "亮蓝的四芒星")]


# =============================================================================================== 唤引铃座、天穹盘 (1x2 pedestals; same shape as the existing ones)
COLUMN = ["..SuqS..", "..SQqS..", "..SQqS..", "..SQsS..", "..SQqS..", ".SuQqsS.", ".SSSSSS.", "SuQQqqsS", "SSSSSSSS"]
PED = "S=262236 s=4a4560 q=6e6888 Q=9690ae u=c4c0d6 O=3d2114 b=7a4520 B=b0702c g=e0aa48 y=ffe08a j=ffd27a w=ffffff v=0a0e2c m=2a3a78 n=5a6ad0 i=a8c0ff"

BELL_TOP = ["...OO...",
            "..OyyO..",
            "..OgyO..",
            ".OgyyBO.",
            ".OgyyBO.",
            "OgyygBbO",
            "OOOOjOOO"]
DISC_TOP = ["...jj...",
            "..jwwj..",
            ".jwwwwj.",
            "..jwwj..",
            "OyggggbO",
            ".ObbbbO.",
            "..OOOO.."]


def pedestal(top):
    rows = top + COLUMN
    p = pal(PED)
    tile = up(tile_sheet(A(rows, p, "ped_tile"), 1, 2))
    item = up(A(rows[:9] + rows[10:], p, "ped_item"))
    return item, tile


# =============================================================================================== potions (reuse the vanilla-style bottle of sprites5.potion)
CLARITY = ("2a5a68", "5aa8b8", "a8e4ec", "e8fcff", "ffffff")        # 清明剂: clear pale cyan
CELESTIAL = ("1c0a40", "5a2a98", "a05ae8", "e0b8ff", "ffe890")     # 天穹药剂: deep violet, gold sparkle


def potion(ramp):
    return s5.potion(ramp)


# =============================================================================================== 移脉钳、节点晶球
PLIERS = pal("O=3a2a20 s=5c6a7a S=8a9aae w=d8e4f0 h=ffffff K=3b2416 n=6b4428 t=b57f4c c=3ad0c0 C=a8fff0 d=1a8080")
PLIERS_ROWS = [
    "......dc....cd......",
    ".....dCc....cCd.....",
    ".....OccO..OccO.....",
    ".....OsSO..OSsO.....",
    ".....OsSO..OSsO.....",
    "......OsSOOSsO......",
    ".......OsSSsO.......",
    "........OwhO........",
    ".......OsSSsO.......",
    "......OKtOOntO......",
    ".....OKtO..OntO.....",
    "....OKtO....OntO....",
    "...OKtnO....OKntO...",
    "...OKKO......OKKO...",
]


def pliers():
    """移脉钳: crossed tongs - two wood-wrapped handles cross at a steel pivot, the jaws at the top end in cyan ley-crystal tips."""
    return up(A(PLIERS_ROWS, PLIERS, "pliers"))

def node_orb():
    """Grey glass sphere (code tints it with the node's aspect colour): dark rim, light shell, a bright core
    low right (the stored aspect), a curved white glint upper left. 13x13 art -> 26x26."""
    W = 13
    g = [hx(v) for v in ("34343c", "6c6c78", "a0a0ac", "d0d0da", "f4f4fa", "ffffff")]
    im = Image.new("RGBA", (W, W), (0, 0, 0, 0)); px = im.load()
    for y in range(W):
        for x in range(W):
            dx, dy = x + 0.5 - W / 2, y + 0.5 - W / 2
            r = math.hypot(dx, dy)
            if r > 6.3:
                continue
            if r > 5.3:
                px[x, y] = g[0]
                continue
            lit = dx + dy
            shell = g[3] if lit < -2.5 else g[2] if lit < 1.5 else g[1]
            cr = math.hypot(dx - 0.9, dy - 1.1)
            if cr < 1.2:
                shell = g[5]
            elif cr < 2.3:
                shell = g[4]
            elif cr < 3.2:
                shell = g[3] if lit > -2.5 else shell
            px[x, y] = shell
    for (x, y) in ((2, 4), (2, 5), (3, 3), (4, 2), (5, 2)):    # curved glint, upper left
        px[x, y] = g[5]
    px[9, 9] = g[2]; px[8, 10] = g[2]
    # three ley veins running from the core to the shell (darker curves), and a four-point flare on the core
    for path in (((7, 7), (8, 8), (9, 8), (10, 7), (10, 6)), ((6, 8), (5, 9), (4, 9), (3, 8)), ((7, 9), (7, 10), (8, 11), (9, 11))):
        for (x, y) in path:
            if px[x, y][3]:
                px[x, y] = g[1]
    for (x, y) in ((6, 7), (6, 6), (6, 8), (5, 7), (7, 7)):
        px[x, y] = g[5] if (x, y) == (6, 7) else g[4]
    return up(im)


# =============================================================================================== 饰品
RING = pal("O=3d2114 b=7a4520 B=b0702c g=e0aa48 y=ffe08a w=ffffff h=def4ff d=3a4f96 m=6fa0dc l=a8d8f4")
RING_ROWS = [
    ".....OOOO.....",
    "....OyhhlO....",
    "....OhwhmO....",
    "....OlmmdO....",
    ".....OddO.....",
    "...OOyBBgOO...",
    "..OyO....OBO..",
    ".OyO......OBO.",
    ".OgO......ObO.",
    ".OgO......ObO.",
    "..OgO....OBO..",
    "...OBbOOgbO...",
    "....OOBbOO....",
    "......OO......",
]
PEND = pal("O=3d2114 b=7a4520 B=b0702c g=e0aa48 y=ffe08a w=ffffff x=0e3a5a c=1a6aa8 d=3c9cf0 l=8ad8ff h=e8fbff")
PEND_ROWS = [
    "..O.......O..",
    "..OyO...OBO..",
    "...OyO.OBO...",
    "....OyOgO....",
    ".....OgbO....",
    "....OOyBOO...",
    "...OygggbBO..",
    "..OyOxccxOBO.",
    "..OgxcdlcxbO.",
    "..OgxdlhdxbO.",
    "..ObxcdddxbO.",
    "..OBOxcdxOBO.",
    "...OBOxxOBO..",
    "....OBbbBO...",
    ".....OOOO....",
]
AMUL = pal("O=2a2438 s=4a4560 q=6e6888 Q=9690ae u=c4c0d6 w=f0f0ff K=3b2416 n=6b4428 t=b57f4c p=8a4ad0 P=c08af0 g=e0aa48")
AMUL_ROWS = [
    "...K.....K...",
    "...nK...Kn...",
    "....nK.Kn....",
    ".....nKn.....",
    "....OOOOO....",
    "..OOuwwwQOO..",
    ".OuwQQQQQqsO.",
    ".OwQqqqqqqsO.",
    ".OQqQQPQQqsO.",
    ".OQqQPPPQqsO.",
    ".OqqQQPQQqsO.",
    ".OqsqqqqqssO.",
    "..OOqsssqOO..",
    "....OOOOO....",
    "......g......",
    "......g......",
]


def ring():
    return up(A(RING_ROWS, RING, "ring"))


def pendant():
    return up(A(PEND_ROWS, PEND, "pendant"))


def amulet():
    """静谧护符: cord, a round silver disc with calm concentric ripples and a lavender centre, a small gold tassel."""
    W, H = 13, 17
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0)); px = im.load()
    c = {k: v for k, v in AMUL.items()}
    cord = ["...K.....K...", "...nK...Kn...", "....nK.Kn....", ".....nKn....."]
    im.alpha_composite(A(cord, AMUL, "cord"), (0, 0))
    cx, cy = 6.0, 10.0
    for y in range(4, 16):
        for x in range(W):
            dx, dy = x + 0.5 - cx, y + 0.5 - cy
            r = math.hypot(dx, dy)
            if r > 5.6:
                continue
            lit = dx + dy
            if r > 4.7:
                px[x, y] = c["O"]
            elif r > 3.7:
                px[x, y] = c["w"] if lit < -3 else c["u"] if lit < 1 else c["Q"]
            elif r > 3.0:
                px[x, y] = c["q"]
            elif r > 1.7:
                px[x, y] = c["u"] if lit < -1 else c["Q"]
            else:
                px[x, y] = c["P"] if lit < 0 else c["p"]
    px[6, 16] = c["g"]
    return up(im)


# =============================================================================================== 以太晶配色帧 (18x18, coloured; left half = light/gold, right half = spirit/cyan)
def aether_frame():
    src = Image.open(L.ROOT / "docs/art/m3r3/Crystal/CrystalClusterTile_LightSpirit.png").convert("RGBA").crop((0, 0, 18, 18))
    px = src.load(); out = src.copy(); po = out.load()
    gold = [hx(v) for v in ("5a3a8a", "b8a0e0", "ffe9a0", "ffffff")]
    cyan = [hx(v) for v in ("1a4a7a", "5ac8e0", "c0f4ff", "ffffff")]
    for y in range(18):
        for x in range(18):
            r, g, b, a = px[x, y]
            if not a:
                continue
            lum = (0.3 * r + 0.59 * g + 0.11 * b) / 255
            k = 0 if lum < 0.28 else 1 if lum < 0.58 else 2 if lum < 0.86 else 3
            ramp = gold if x < 8 else cyan
            po[x, y] = ramp[k]
    return out


if __name__ == "__main__":
    ours = [(n, f()) for n, _, f, _ in EMBERS]
    it, tl = pedestal(BELL_TOP); ours += [("bellI", it), ("bellT", tl)]
    it, tl = pedestal(DISC_TOP); ours += [("discI", it), ("discT", tl)]
    ours += [("clarity", potion(CLARITY)), ("celest", potion(CELESTIAL)), ("pliers", pliers()), ("orb", node_orb()),
             ("ring", ring()), ("pend", pendant()), ("amul", amulet()), ("aether", up(aether_frame()) if False else aether_frame())]
    refs = [(n, L.ref(n)) for n in ["Wire_Cutter", "Band_of_Regeneration", "Charm_of_Myths", "Philosopher's_Stone", "Mana_Potion", "Celestial_Stone", "Solar_Fragment", "Vortex_Fragment", "Nebula_Fragment", "Stardust_Fragment", "Mana_Flower", "Crystal_Ball"]]
    L.comparison(r"C:\Users\yuanu\.kiro\crew\scratch\m4art\c4.png", ours, refs, rows=((3, 0), (1, 2)), wrap=1500)
