"""M3 R3 world art: tuning extras (T2-A), the rest of the grove (T2-B), the discord tide cast (T2-C)."""
import math
from PIL import Image
import m3r3_lib as L
from m3r3_lib import P3, A, record, up, tile_sheet, blank, put, rows_of, mask, shaded, stamp, outline, pad, npc_sheet, stack_v, ctr
import m3r3_tuning as T


# ------------------------------------------------------------------ T2-A extras
BEAM = [
    ".2.....2.....2..",
    "3333433333433333",
    "5656666566566656",
    "3333433333433333",
    ".2.....2.....2..",
]


def make_beam():
    im = up(A(BEAM, "beam"))
    record("Tuning/TuningBeam.png", im, "1（横向无缝，周期 32 px）", "T2-A 塔间光线",
           "灰阶条带，代码按魔素色染色并沿光线拉伸/平铺，流动感靠代码平移 UV", "Content/World/Tuning/TuningBeam.png")


UPGRADE = [
    "...OOOOOOOOOO...",
    ".OOyggggggggBOO.",
    "OyBOUUXXZZ7OBbbO",
    "OgBOUXXZZ77OBbbO",
    "OBbOUUXXZZZOBbbO",
    ".ObbOOOOOOOObbO.",
    "..OOObbbbbbOOO..",
    "....OOOOOOOO....",
]


def make_deep_pool():
    item = up(A(UPGRADE, "deep_up"))
    record("Tuning/DeepPoolUpgradeItem.png", item, 1, "T2-A 深池升级件", "工作台合成的黄铜水圈，放进调谐池升级为深池",
           "Content/Mana/DeepPoolUpgrade.png")
    # deep pool tile: same 3x2 footprint as ManaPoolTile (54x36) but taller rim, darker water, brass bands
    W, H = 24, 16
    g = blank(W, H)
    for y in range(H):
        for x in range(W):
            # basin rim: ellipse
            dx, dy = (x + 0.5 - 12) / 11.2, (y + 0.5 - 5.4) / 4.4
            d = dx * dx + dy * dy
            if d <= 1:
                inner = ((x + 0.5 - 12) / 9.0) ** 2 + ((y + 0.5 - 5.2) / 2.6) ** 2
                if inner <= 1:
                    # deep water: lit top-left, dark toward the bottom right, a pale gleam
                    s = (x - 3) / 18 + (y - 3) / 5
                    g[y][x] = "7" if (x, y) in ((8, 4), (9, 4), (7, 5)) else "Z" if s < 0.45 else "X" if s < 0.95 else "U"
                else:
                    lit = (x + 0.5 - 12) + (y + 0.5 - 5.4) * 2
                    g[y][x] = "O" if d > 0.86 else ("y" if lit < -8 else "g" if lit < 4 else "B")
    # body: stone barrel with two brass bands
    for y in range(7, 15):
        t = (y - 7) / 8
        x0, x1 = round(2 + t * 1.4), round(21 - t * 1.4)
        for x in range(x0, x1 + 1):
            g[y][x] = "S" if x in (x0, x1) else "u" if x == x0 + 1 else "Q" if x < x0 + 5 else "q" if x < x1 - 3 else "s"
    for y, key in ((8, "O"), (9, "g"), (10, "b"), (13, "O"), (14, "b")):
        for x in range(W):
            if g[y][x] != ".":
                g[y][x] = key if x not in (0,) else g[y][x]
    for x in range(3, 22, 4):  # rivets
        if g[9][x] != ".":
            g[9][x] = "y"
    for x in range(1, 23):
        if g[15][x] == ".":
            pass
    for x in range(4, 20):
        g[15][x] = "S"
    for x, y in ((6, 1), (15, 0), (11, 2), (18, 1)):  # a few spark dots above the water (the shallow pool has them too)
        g[y][x] = "h" if (x + y) % 2 else "7"
    body = A(rows_of(g), "deep_pool")
    tile = up(tile_sheet(body, 3, 2))
    record("Tuning/DeepPoolTile.png", tile, "3x2 方块，单帧（水位由代码画在水面上）", "T2-A 深池",
           "深池方块（同浅池 3x2，边更高、水更深、黄铜箍两道）", "Content/Mana/DeepPoolTile.png")
    return item, tile


# ------------------------------------------------------------------ T2-B altar and creatures
ALTAR = ctr([
    "ほへへふ",
    "ほへへへふふひひ",
    "ほへへふふふひひひは",
    "ほへへへふふふひひひひは",
    "へへふふふふふひひひはは",
    "ふふふふひひひひはは",
    "ふひひひひはは",
    "kN",
    "kN",
    "Nn",
    "tNnnt",
    "SuuuuuuuuuuuuS",
], 16) + [
    "SQQふQQQQQQふQQQqS",
    "SQQQQQQQQQQQQQqS",
    "SQQQcQQQQQcQQQqS",
    "SSSSSSSSSSSSSSSS",
]

def make_altar():
    rows = [r if len(r) == 16 else ctr([r], 16)[0] for r in ALTAR]
    assert len(rows) == 16, len(rows)
    tile = up(tile_sheet(A(rows, "altar"), 2, 2))
    item = up(A([r[1:15] for r in rows[:15]], "altar_item"))
    record("Grove/GroveAltarItem.png", item, 1, "T2-B 林地祭坛", "物品（石台上一棵小树苗）", "Content/World/Grove/GroveAltarItem.png")
    record("Grove/GroveAltarTile.png", tile, "2x2 方块，单帧", "T2-B 林地祭坛", "方块（叶光和阵光由代码画）",
           "Content/World/Grove/GroveAltarTile.png")
    return item, tile


HARE = [  # 16x14, facing right: tall ears with pink inner, mossy-gold fur, pale muzzle and tail tuft
    ".........[[.[[..",
    "........[ぬ[.[ぬ[.",
    "........[ぬ[.[ぬ[.",
    ".......[{{{{{{{[",
    "......[{{{{{{へ{[",
    ".....[[{{{{{{zz[",
    "....[[{{{{{{{zz[",
    "..[[[{{{{{{{{[[.",
    "z[}}{{{{{{{{{{[.",
    "z[}}{{{{{{{{{{[.",
    ".[{{{{{{{{{{{{[.",
    "..[{{{{{{{{{{[..",
    "..[}[.....[}[...",
    "..[[[.....[[[...",
]


def make_hare():
    base = [r.ljust(16, ".")[:16] for r in HARE]
    base[1] = "........[ぬ[.[ぬ[."
    base[2] = "........[ぬ[.[ぬ[."
    base[3] = ".......[{{{{{{{[."[:16].ljust(16, ".")
    pal = dict(P3)

    def frame(dy, legs=None, ear_flat=False):
        rows = list(base)
        if ear_flat:
            rows[0] = "." * 16
            rows[1] = "........[[[[[[[."
            rows[2] = "." * 16 if False else rows[2]
        if legs == "spread":
            rows[12] = "[}[.........[}[}["[:16].ljust(16, ".")
            rows[13] = "[[[.........[[[[["[:16].ljust(16, ".")
        rows = ["." * 16] * dy + rows
        rows = rows[:16] + ["." * 16] * (16 - len(rows))
        return up(A(rows, "hare", pal))

    frames = [frame(2), frame(2, ear_flat=True), frame(0, "spread"), frame(1)]
    sheet = npc_sheet(frames)
    record("Grove/GroveHare.png", sheet, "4 帧纵向（待机、耳动、起跳、落地），帧 32x32，帧间隔 2 px，整图 32x136",
           "T2-B 林地生物（小动物）", "林地灵兔：苔绿色耳尖、琥珀色皮毛（不攻击人）", "Content/World/Grove/GroveHare.png")
    return frames


def make_wisp():
    frames = []
    for f in range(4):
        W, H = 12, 14
        g = blank(W, H)
        cx, cy = 6, 8
        for y in range(H):
            for x in range(W):
                d = math.hypot(x + 0.5 - cx, (y + 0.5 - cy) * 1.1)
                if d <= 3.6:
                    g[y][x] = "ほ" if d < 1.3 else "へ" if d < 2.4 else "ふ" if d < 3.1 else "ひ"
        tip = [(6, 3), (5, 4), (6, 4), (7, 5)] if f % 2 == 0 else [(6, 2), (6, 3), (5, 4), (6, 4), (7, 4)]
        for k, (x, y) in enumerate(tip):
            g[y][x] = "へ" if k < 2 else "ふ"
        for x, y in ([(2, 4), (10, 11), (9, 3)], [(2, 5), (10, 10), (9, 4)], [(1, 5), (10, 9), (10, 5)], [(2, 6), (9, 10), (9, 5)])[f]:
            g[y][x] = "ほ"
        im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        im.alpha_composite(A(rows_of(g), "wisp"))
        frames.append(up(outline(im, P3["は"])))
    sheet = npc_sheet(frames)
    # outline() above is applied on the art image before scaling only for the non-spark pixels; sparks keep their own colour
    record("Grove/GroveWisp.png", sheet, "4 帧纵向（飘动），帧 24x28，帧间隔 2 px，整图 24x120", "T2-B 林地生物（灵光）",
           "林地灵光：不攻击人的小光团，绕着祭坛飘", "Content/World/Grove/GroveWisp.png")
    return frames


# ------------------------------------------------------------------ T2-C discord tide cast
VIO = ("や", "ゆ", "よ", "ら")


def ghost_frame(f):
    W, H = 15, 18
    ph = f * math.pi / 2

    def centre(y):
        return 7 + math.sin((y - 8) / 2.6 + ph) * 1.6 * min(1.0, (y - 8) / 6) if y > 8 else 7

    def fn(x, y):
        if math.hypot(x - 7, y - 6.0) <= 5.3 and y < 9:
            return True
        if 9 <= y <= 17:
            hw = 5.3 - (y - 9) * 0.6
            return abs(x - centre(y)) <= max(0.6, hw)
        arm = (0, -1, 0, 1)[f]
        # two thin arms reaching out and a little up, drifting with the frame
        for sx in (-1, 1):
            ax = 7 + sx * 6.2
            if abs(x - ax) <= 1.2 and 8 + arm <= y <= 11 + arm and (y > 9 + arm or abs(x - ax) <= 0.7):
                return True
        return False

    m = mask(W, H, fn)
    # arms are drawn as separate blobs next to the body
    for sx in (-1, 1):
        for dy in range(0, 3):
            ax = 7 + sx * 6
            m[9 + dy + (0, -1, 0, 1)[f]][ax] = True
            m[9 + dy + (0, -1, 0, 1)[f]][ax - sx] = True
    im = shaded(m, VIO)
    px = im.load()
    for ex in (4, 8):                                    # hollow eyes with an acid pupil
        for dy in range(0, 3):
            for dx in range(0, 2):
                if px[ex + dx, 4 + dy][3]:
                    px[ex + dx, 4 + dy] = P3["や"]
        px[ex + 1, 5] = P3["れ"]
    for dy in range(0, 3):                                # the wailing mouth
        for dx in range(0, 2):
            if px[6 + dx, 9 + dy][3]:
                px[6 + dx, 9 + dy] = P3["や"]
    return im

def make_ghost():
    frames = [up(outline(ghost_frame(f), P3["や"])) for f in range(4)]
    frames = [up(pad(ghost_frame(f), 1, 1, 1, 1)) if False else fr for f, fr in enumerate(frames)]
    w, h = max(f.width for f in frames), max(f.height for f in frames)
    frames = [L.fit(f, w, h) if False else _fit(f, w, h) for f in frames]
    sheet = npc_sheet(frames)
    record("Discord/DiscordGhost.png", sheet, f"4 帧纵向（飘、摆尾），帧 {w}x{h}，帧间隔 2 px", "T2-C 不谐怪 1",
           "失谐游魂：飘行，空洞的眼和张开的嘴", "Content/World/DiscordTide/DiscordGhost.png")
    return frames


def _fit(im, w, h):
    o = Image.new("RGBA", (w, h), (0, 0, 0, 0)); o.paste(im, ((w - im.width) // 2, (h - im.height) // 2)); return o


def golem_frame(f):
    W, H = 17, 23
    swing = (0, 1, 0, -1)[f]
    bob = (0, 0, 1, 0)[f]

    def fn(x, y):
        y2 = y - bob
        if 0 <= y2 < 6 and 4 <= x <= 12 and not (y2 == 0 and x in (4, 12)):
            return True                                   # head
        if 6 <= y2 < 14 and 3 <= x <= 13:
            return True                                   # torso
        if 7 <= y2 < 15 and (0 <= x <= 2 or 14 <= x <= 16):
            return True                                   # arms (hang apart from the torso)
        if y2 >= 14 and y <= 21:
            lx = 4 + swing if y2 < 18 else 4 + swing * 2
            rx = 10 - swing if y2 < 18 else 10 - swing * 2
            return lx <= x <= lx + 3 or rx <= x <= rx + 3
        return False

    m = mask(W, H, fn)
    im = shaded(m, ("S", "s", "q", "Q"))
    # glowing violet cracks and the eye slit
    for x, y in ((6, 3 + bob), (10, 3 + bob), (7, 3 + bob), (9, 3 + bob)):
        im.putpixel((x, y), P3["り"])
    for x, y in ((8, 8 + bob), (8, 9 + bob), (7, 10 + bob), (8, 11 + bob), (9, 12 + bob), (5, 9 + bob), (4, 10 + bob), (11, 8 + bob), (12, 9 + bob)):
        if 0 <= y < H and im.getpixel((x, y))[3]:
            im.putpixel((x, y), P3["ら"])
    return im


def make_golem():
    frames = [up(outline(pad(golem_frame(f), 1, 1, 1, 1), P3["S"])) for f in range(4)]
    sheet = npc_sheet(frames)
    record("Discord/DiscordGolem.png", sheet, f"4 帧纵向（走）,帧 {frames[0].width}x{frames[0].height}，帧间隔 2 px", "T2-C 不谐怪 2",
           "碎音傀儡：石身，紫光裂纹，走", "Content/World/DiscordTide/DiscordGolem.png")
    return frames


def bat_frame(f):
    W, H = 22, 14
    up_w = (0, 3, 5, 3)[f]

    def fn(x, y):
        # body
        if abs(x - 11) <= 2 and 4 <= y <= 10 and math.hypot(x + 0.5 - 11, (y - 7) * 0.7) <= 3.0:
            return True
        # wings: swept triangles that rise and fall with the flap
        for side in (-1, 1):
            dx = (x + 0.5 - 11) * side
            if 2 <= dx <= 10.5:
                top = 6 - up_w * (dx / 10.5) - (0 if dx < 8 else 0)
                bot = top + 4 + (1 if dx % 3 < 1.2 else 0) * 1 + (2 if int(dx) % 3 == 0 else 0)
                if top <= y <= bot - (dx - 2) * 0.25:
                    return True
        return False

    m = mask(W, H, fn)
    im = shaded(m, VIO)
    for ex in (10, 12):
        if im.getpixel((ex, 6))[3]:
            im.putpixel((ex, 6), P3["れ"])
    for ex in (9, 13):
        if im.getpixel((ex, 3))[3] == 0:
            im.putpixel((ex, 3), P3["や"])
    return im


def make_bat():
    frames = [up(outline(pad(bat_frame(f), 1, 1, 1, 1), P3["や"])) for f in range(4)]
    sheet = npc_sheet(frames)
    record("Discord/DiscordBat.png", sheet, f"4 帧纵向（振翅）,帧 {frames[0].width}x{frames[0].height}，帧间隔 2 px", "T2-C 不谐怪 3",
           "走音蝠：紫翼，酸黄的眼", "Content/World/DiscordTide/DiscordBat.png")
    return frames


def shard_frame(f):
    W, H = 14, 18
    glow = (0, 1, 2, 1)[f]
    m = mask(W, H, lambda x, y: (abs(x - 7) / (1.0 + 4.2 * min(y, 9 - 0) / 9 if y < 9 else 5.2 - (y - 9) * 0.55)) <= 1.0 and 0 <= y < 18 - 0
             if y < 15 else abs(x - 7) <= 1 - (y - 15) * 0.0 + 0 and y < 17 and False)
    # a tall hexagonal shard: point on top, a taper at the bottom
    m = mask(W, H, lambda x, y: abs(x - 7) <= (1 + y * 0.62 if y < 7 else 5.3 if y < 12 else 5.3 - (y - 11) * 0.8))
    im = shaded(m, ("や", "ゆ", "よ", "ら"))
    core = (["ゆ", "よ"], ["よ", "ら"], ["り", "り"])[glow]
    for y in range(7, 13):
        for x in (6, 7):
            if im.getpixel((x, y))[3]:
                im.putpixel((x, y), P3[core[0] if y % 2 else core[1]])
    if im.getpixel((6, 9))[3]:
        im.putpixel((6, 9), P3["れ"] if glow == 2 else P3["る"])
    return im


def make_noise_crystal():
    frames = [up(outline(pad(shard_frame(f), 1, 1, 1, 1), P3["や"])) for f in range(3)]
    sheet = npc_sheet(frames)
    record("Discord/DiscordShard.png", sheet, f"3 帧纵向（核心明灭）,帧 {frames[0].width}x{frames[0].height}，帧间隔 2 px", "T2-C 不谐怪 4",
           "噪晶：悬浮的紫色晶，核心带酸绿光", "Content/World/DiscordTide/DiscordShard.png")
    return frames


def boss_frame(f):
    W, H = 26, 33
    bob = (0, 1, 2, 1)[f]
    sway = (0, 1, 0, -1)[f]

    def fn(x, y):
        y2 = y - bob
        if 6 <= y2 < 12 and math.hypot(x - 13, (y2 - 8.5) * 1.1) <= 4.4:
            return True                                      # hood
        if 10 <= y2 < 30:                                    # robe widening toward the hem
            w = 5.0 + (y2 - 10) * 0.55 if y2 < 15 else 8.0 + (y2 - 15) * 0.2
            hem = 2 if (x + f) % 4 < 2 else 0
            return abs(x - 13 - sway * (y2 - 10) / 20) <= w and y2 <= 29 - hem
        return False

    m = mask(W, H, fn)
    im = shaded(m, VIO)
    # face void with two acid eyes
    for x in range(11, 16):
        for y in range(8 + bob, 11 + bob):
            im.putpixel((x, y), P3["や"])
    im.putpixel((11, 9 + bob), P3["れ"]); im.putpixel((14, 9 + bob), P3["れ"])
    # a broken tuning fork crown above the hood, two prongs of different length
    for y in range(1 + bob, 6 + bob):
        im.putpixel((10, y), P3["り"] if y % 2 else P3["ら"])
    for y in range(3 + bob, 6 + bob):
        im.putpixel((16, y), P3["ら"])
    im.putpixel((13, 5 + bob), P3["り"])
    for x in (11, 12, 13, 14, 15):
        im.putpixel((x, 6 + bob), P3["り"]) if x in (11, 15) else None
    # sleeves: two hands float out to each side holding a ring of off-key light
    for sx in (3, 21):
        for dy in range(0, 3):
            im.putpixel((sx, 14 + bob + dy), P3["ら"])
        im.putpixel((sx + (1 if sx < 10 else -1), 15 + bob), P3["り"])
    # robe seams in acid green
    for y in range(14, 29):
        if (y + f) % 3:
            x = 13 + (y - 14) // 4
            if im.getpixel((x, y))[3]:
                im.putpixel((x, y), P3["る"])
    return im


def make_boss():
    frames = [up(outline(pad(boss_frame(f), 1, 1, 1, 1), P3["や"])) for f in range(4)]
    sheet = npc_sheet(frames)
    record("Discord/OffKeyOne.png", sheet, f"4 帧纵向（浮动），帧 {frames[0].width}x{frames[0].height}，帧间隔 2 px", "T2-C 小 Boss 走调者",
           "走调者：兜帽长袍，头顶断开的音叉，酸绿的眼", "Content/World/DiscordTide/OffKeyOne.png")
    head = shaded(mask(12, 12, lambda x, y: math.hypot(x - 6, y - 6) <= 5.6), VIO)
    for x in range(3, 9):
        for y in range(5, 8):
            head.putpixel((x, y), P3["や"])
    head.putpixel((4, 6), P3["れ"]); head.putpixel((7, 6), P3["れ"])
    for y in range(0, 3):
        head.putpixel((4, y), P3["り"]) if head.getpixel((4, y))[3] == 0 else None
    hd = up(outline(pad(head, 1, 1, 1, 1), P3["や"]))
    record("Discord/OffKeyOne_Head.png", hd, 1, "T2-C 小 Boss 走调者", "头像（地图 Boss 图标，28x28，原版 Boss 头像约此大小）", "Content/World/DiscordTide/OffKeyOne_Head_Boss.png")
    return frames, hd


def rift_frame(f):
    W, H = 18, 30
    sw = (0, 1, 0, -1)[f]

    def fn(x, y):
        cx = 9 + sw * math.sin(y / 4.0 + f) * 0.8
        hw = 6.0 * math.sin(math.pi * (y + 1) / 31) ** 0.8
        return abs(x + 0.5 - cx) <= hw

    m = mask(W, H, fn)
    im = shaded(m, ("や", "ゆ", "よ", "ら"))
    px = im.load()
    for y in range(H):
        for x in range(W):
            if px[x, y][3]:
                inner = all(0 <= x + dx < W and 0 <= y + dy < H and m[y + dy][x + dx] for dx in (-2, 2) for dy in (0,))
                if inner and (y // 3 + f) % 4:
                    px[x, y] = P3["り"] if (x + y + f) % 7 == 0 else P3["ろ"] if (x * 3 + y + f) % 11 == 0 else P3["ら"]
    return im


def make_rift():
    frames = []
    for f in range(4):
        im = rift_frame(f)
        # acid rim
        rim = outline(pad(im, 1, 1, 1, 1), P3["れ"])
        frames.append(up(rim))
    sheet = npc_sheet(frames)
    record("Discord/DiscordRift.png", sheet, f"4 帧纵向（撕缝涌动），帧 {frames[0].width}x{frames[0].height}，帧间隔 2 px", "T2-C 裂隙",
           "裂隙：竖向的紫白光缝，酸绿边", "Content/World/DiscordTide/DiscordRift.png")
    return frames


def make_fragment_and_icon():
    FR = [
        "...よら..",
        "..よりりら",
        ".ゆよりらら",
        ".ゆよれらよ",
        "ゆゆよよらよ",
        ".ゆゆよよゆ",
        "..ゆゆゆ..",
    ]
    FR = ctr(FR, 10)
    FR = [r[:10].ljust(10, ".") for r in FR]
    g = blank(10, 10)
    put(g, FR, 0, 2)
    for y, x in ((3, 5), (4, 4), (5, 5)):
        g[y][x] = "れ"
    shard = up(outline(A(rows_of(g), "dshard"), P3["や"]))
    shard = _fit(shard, 20, 20)
    record("Discord/OffKeyShard.png", shard, 1, "T2-C 走调碎片", "走调碎片：紫色金属碎片，裂纹带酸绿光", "Content/World/DiscordTide/OffKeyShard.png")
    # progress icon: round medallion with a tuning fork above a rift
    im = Image.new("RGBA", (15, 15), (0, 0, 0, 0)); px = im.load()
    for y in range(15):
        for x in range(15):
            d = math.hypot(x - 7, y - 7)
            if d <= 7.3:
                px[x, y] = P3["や"] if d > 6.3 else P3["る"] if d > 5.4 else P3["ゆ"] if (x + y) > 14 else P3["よ"]
    sym = ["..り...り..", "..ら...ら..", "..ら...ら..", "...らりら...", "....ら....", "....Q....", "...れろれ..."]
    im.alpha_composite(A(["".join(r[:9]).center(9, ".") for r in sym], "icon"), (3, 3))
    icon = up(im)
    record("Discord/DiscordTideIcon.png", icon, 1, "T2-C 进度条图标", "事件进度条图标（30x30 圆章）", "Content/World/DiscordTide/DiscordTideIcon.png")
    return shard, icon
