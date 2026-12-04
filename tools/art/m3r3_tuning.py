"""M3 R3 T2-A (aura tuning) and T2-B (arcane grove) art. Writes docs/art/m3r3/Tuning and /Grove."""
from PIL import Image
import m3r3_lib as L
from m3r3_lib import P3, A, ctr, record, up, tile_sheet, stack_v

# ------------------------------------------------------------------ tuning tower (2x4 tile, 4 pulse frames) and item
TOWER = [
    "......oooo......",
    ".....oαδββo.....",
    ".y..oαδββγγo..y.",
    ".gO.oαββγγγo.Og.",
    ".BO.oββγγγγo.OB.",
    ".BO..oγγγγo..OB.",
    ".bO...oooo...Ob.",
    "..ObB......BbO..",
    "...ObB....BbO...",
    "....ObB..BbO....",
    ".....ObBBbO.....",
    "......ObbO......",
] + ctr([
    "OyBbO",
    "SuQqsS",
    "SQcqqS",
    "SQQqqS",
    "SQQqsS",
    "OgBBbO",
    "SuQqsS",
    "SQQqqS",
    "ScqqqS",
    "SQQqsS",
    "OgBBbO",
    "SuQQqqsS",
    "SuQQQQqqsS",
    "SQQQcQqqqS",
    "SSSSSSSSSS",
    "SuQQQQQQqqqqsS",
    "SQQQQQQQqqqqqS",
    "SQQQcQQQqqqqqS",
    "SQQQQQQqqqqqqS",
    "SSSSSSSSSSSSSS",
], 16)
ORB = {  # per pulse frame: lit, mid, dark, spark
    0: ("d", "D", "o", "m"),
    1: ("l", "m", "d", "h"),
    2: ("w", "h", "l", "w"),
    3: ("l", "m", "d", "h"),
}


def tower_pal(f):
    p = dict(P3)
    for ch, key in zip("αβγδ", (ORB[f][0], ORB[f][1], ORB[f][2], ORB[f][3])):
        p[ch] = P3[key]
    return p


def make_tower():
    assert len(TOWER) == 32, len(TOWER)
    frames = [up(tile_sheet(A(TOWER, f"tower{f}", tower_pal(f)), 2, 4)) for f in range(4)]
    tile = stack_v(frames)
    item_rows = TOWER[:18] + TOWER[22:32]   # 5 shaft rows (was 1): item 32x56, closer to the placed tower
    item = up(A(item_rows, "tower_item", tower_pal(2)))
    record("Tuning/TuningTowerItem.png", item, 1, "T2-A 调律塔", "物品，立在节点 8 格内",
           "Content/World/Tuning/TuningTowerItem.png")
    record("Tuning/TuningTowerTile.png", tile, "2x4 方块 × 4 个脉动帧（纵向叠放，每帧 36x72，AnimationFrameHeight=72）",
           "T2-A 调律塔", "方块（晶球脉动：暗 → 亮 → 暗），晶球光晕和塔间光线由代码画",
           "Content/World/Tuning/TuningTowerTile.png")
    return item, tile


# ------------------------------------------------------------------ terrain painters for the grove
def grass_painter(c):
    if c.k == "edge":
        return P3["は"]
    if c.k == "merge":
        return P3["ア"] if L.rn(c, 1) < 0.6 else P3["イ"]
    r = L.rn(c, 3)
    if c.d == 0:
        if c.nb(-1, 0) == "edge" or c.nb(0, -1) == "edge":
            return P3["ほ"] if r < 0.1 else P3["へ"]
        return P3["ふ"] if r < 0.65 else P3["ひ"] if r < 0.88 else P3["へ"]
    if c.d == 1 and L.rn(c, 4) < 0.55:  # ragged fringe: tufts reach down, soil shows between them
        return P3["ひ"] if r < 0.4 else P3["ふ"]
    if L.rn(c, 7) < 0.006:
        return P3["ウ"]  # a pale pebble in the soil
    t = L.rn(c, 5, 2)
    base = P3["ん"] if t < 0.2 else P3["ア"] if t < 0.7 else P3["イ"] if t < 0.96 else P3["ウ"]
    return P3["ん"] if L.rn(c, 6) < 0.05 else base


def stone_painter(c):
    if c.k == "edge":
        return P3["S"]
    if c.k == "merge":
        return P3["ア"] if L.rn(c, 1) < 0.6 else P3["イ"]
    base = [P3["S"], P3["s"], P3["q"], P3["Q"], P3["u"]]
    # cool violet-grey stone in lumps, a jade moss tuft here and there on the lit side, a rare pale fleck
    t = L.rn(c, 5, 2)
    tone = 1 if t < 0.28 else 2 if t < 0.72 else 3 if t < 0.95 else 4
    if c.nb(0, -1) == "edge" or c.nb(-1, 0) == "edge":
        tone = min(4, tone + 1)
    elif c.nb(0, 1) == "edge" or c.nb(1, 0) == "edge":
        tone = max(0, tone - 1)
    if c.d <= 1 and L.rn(c, 8, 2) < 0.3 and c.nb(0, -1) != "merge":
        return P3["ふ"] if L.rn(c, 9) < 0.55 else P3["ひ"]
    if L.rn(c, 7) < 0.01:
        return P3["ヒ"]
    return base[tone]


import math
import random as _random

# Every 8x8 frame is its own little pile of 4 big leaves at different angles, drawn over each other with dark under-sides,
# so a tiled leaf block reads as foliage and not as one small repeating cell. Leaves are clipped at the frame border, and
# the border ring is kept mid-green so neighbouring frames (any of the 3 interior variants, edge frames) join softly.
_LEAF_CACHE = {}


def leaf_frame(fx, fy):
    key = (fx, fy)
    if key in _LEAF_CACHE:
        return _LEAF_CACHE[key]
    rnd = _random.Random(f"leaf{fx},{fy}")
    angles = [rnd.choice((-60, -30, 0, 30, 60, 90)) for _ in range(3)]
    if len(set(a // 30 for a in angles)) < 3:          # force direction variety
        angles[1] = -angles[0] + rnd.choice((-12, 12))
        angles[2] = 85
    spots = [(2.6, 2.4), (5.6, 3.4), (3.6, 6.0)]
    rnd.shuffle(spots)
    leaves = [(sx + rnd.uniform(-0.7, 0.7), sy + rnd.uniform(-0.7, 0.7), a, rnd.uniform(3.8, 4.5), rnd.uniform(2.0, 2.5))
              for (sx, sy), a in zip(spots, angles)]
    tex = [["は"] * 8 for _ in range(8)]
    for cx, cy, ang, rx, ry in leaves:
        ca, sa = math.cos(math.radians(ang)), math.sin(math.radians(ang))
        for y in range(8):
            for x in range(8):
                dx, dy = x + 0.5 - cx, y + 0.5 - cy
                u, v = dx * ca + dy * sa, -dx * sa + dy * ca
                r2 = (u / rx) ** 2 + (v / ry) ** 2
                if r2 > 1.0:
                    continue
                s = dx + dy
                if r2 > 0.62:
                    tex[y][x] = "は" if s > -0.6 else "ひ"       # rim: dark under-side lower right, mid on the lit side
                elif abs(v) < 0.45:
                    tex[y][x] = "へ" if u < 0 else "ふ"          # midrib, brightest toward the stem end
                else:
                    tex[y][x] = "ふ" if s < 0.9 else "ひ"
    for i in range(8):                                     # soften the frame ring so frames join
        for (x, y) in ((i, 0), (i, 7), (0, i), (7, i)):
            if tex[y][x] == "は":
                tex[y][x] = "ひ"
    _LEAF_CACHE[key] = tex
    return tex


def leaf_painter(c):
    if c.k == "edge":
        return P3["は"]
    if c.k == "merge":
        return P3["ひ"]
    return P3[leaf_frame(c.fx, c.fy)[c.y][c.x]]
 
def make_terrain(name, painter, seed, rel, what):
    im = L.terrain_sheet(painter, seed)
    record(f"Grove/{rel}", im, "标准 1.4 地形表 16x15 帧（16 px 帧 + 2 px 间隔），布局取自 ExampleMod 的 ExampleBlock", "T2-B 奥术林地", what,
           f"Content/World/Grove/{rel}")
    return im


def make_wall():
    soil = [P3[k] for k in "はひふ"]

    def body(x, y):
        # period-16 pattern so neighbouring wall frames line up: curling vine strokes on dark jade
        v = (x * 5 + y * 3) % 16
        h = ((x // 2) * 7 + (y // 2) * 5) % 11
        if (x + 2 * y) % 16 in (0, 1) or (3 * x - y) % 16 == 5:
            return P3["ふ"]
        if (x * y) % 13 == 4:
            return P3["へ"]
        return P3["は"] if h % 3 else P3["ひ"]

    im = L.wall_sheet(body, P3["は"], P3["ひ"], P3["ふ"])
    record("Grove/GroveWall.png", im, "标准墙表 13x5 格（每格 32x32 美术帧 + 4 px 间隔），布局取自 ExampleMod 的 ExampleWall",
           "T2-B 奥术林地", "林地墙（暗玉绿，藤纹）", "Content/World/Grove/GroveWall.png")
    return im
