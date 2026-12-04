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
    item_rows = TOWER[:14] + TOWER[22:32]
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


LEAF = ["ほへふひ", "ふふひは", "ひひはは"]  # one 4x3 leaf: bright tip upper left, shaded under-side


def leaf_painter(c):
    if c.k == "edge":
        return P3["は"]
    if c.k == "merge":
        return P3["ひ"]
    row = c.Y % 3
    col = (c.X + (2 if (c.Y // 3) % 2 else 0)) % 4
    ch = LEAF[row][col]
    if ch == "ほ" and L.rn(c, 4, 4) > 0.5:
        ch = "へ"
    return P3[ch]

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
