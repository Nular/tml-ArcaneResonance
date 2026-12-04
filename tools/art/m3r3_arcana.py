"""M3 R3 arcana art: 7 seal items, 3 ward icons, 10 counter debuff icons, 2 projectiles. Writes docs/art/m3r3/Arcana."""
import math
from PIL import Image
import m3r3_lib as L
from m3r3_lib import P3, A, record, up, hx, outline, disc, gear, put, blank, rows_of

GOLD = ("O", "y", "g", "b")   # outline, lit, mid, shade
SILVER = ("S", "u", "Q", "q")


def medallion(bg, symbol, ring=GOLD):
    """15x15 art medallion like Content/Ritual/*Sigil.png: ring lit at the top left, two-tone inner disc, 7x7 symbol."""
    im = Image.new("RGBA", (15, 15), (0, 0, 0, 0)); px = im.load()
    dark, lite = hx(bg[0]), hx(bg[1])
    o, lt, md, sh = (P3[k] for k in ring)
    for y in range(15):
        for x in range(15):
            d = math.hypot(x - 7, y - 7); lit = (x - 7) + (y - 7)
            if d > 7.3:
                continue
            if d > 6.4 or 4.6 < d <= 5.3:
                px[x, y] = o
            elif d > 5.3:
                px[x, y] = lt if lit < -4 else md if lit < 3 else sh
            else:
                px[x, y] = lite if lit < -1 else dark
    im.alpha_composite(A(symbol, "sym"), (4, 4))
    return up(im)


def debuff(ramp4, symbol, outline_key, at=None):
    w = max(len(r) for r in symbol)
    symbol = [r.center(w, ".") for r in symbol]
    im = s6.buff_frame(ramp4) if False else _frame(ramp4)
    g = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
    ox = at[0] if at else (16 - w) // 2
    oy = at[1] if at else (16 - len(symbol)) // 2
    g.alpha_composite(A(symbol, "dsym"), (ox, oy))
    im.alpha_composite(outline(g, P3[outline_key]))
    return up(im)


def _frame(ramp4):
    im = Image.new("RGBA", (16, 16), P3["@"]); px = im.load()
    c = [hx(v) for v in ramp4]
    for y in range(1, 15):
        for x in range(1, 15):
            s = x + y
            px[x, y] = c[3] if s < 9 else c[2] if s < 17 else c[1] if s < 23 else c[0]
    return im


SEALS = {}  # file -> (bg, symbol, label)

# ------------------------------------------------------------------------------------------------ seals (7)
FLOWER = [
    "...r...",
    "..rYr..",
    ".LrrrT.",
    "xLkrnTt",
    "kk.k.nn",
    "...k...",
    "...k...",
]
RUST_BAR = [
    "!*^^^*!",
    "&&&&&&&",
    ".け.け.け",
    ".く.く.く.",
    ".く.こ.く.",
    ".き.く.き.",
    "...き...",
]
GEAR7 = gear(7, "^", ("&", "*", "~"), "エ")
GEAR7 = put([list(r) for r in GEAR7], ["yyyyyyy"], 0, 3)
GEAR7 = rows_of(GEAR7)
FORK = [
    ".ね...ぬ.",
    ".ね...ぬ.",
    ".に...ぬ.",
    "..に.な..",
    "...ぬ...",
    "...Q...",
    "...q...",
]
DOMAIN = [
    "..uuu..",
    ".u...u.",
    "u..Q..u",
    "u.QwQ.u",
    "u..Q..u",
    ".u...u.",
    "..uuu..",
]
TWINS = [
    ".ササ.ふふ.",
    "サシシ.へへふ",
    "サシ.w.へふ",
    "サシシwへへふ",
    ".ササ.ふふ.",
]
ECLIPSE = [
    "..もめめ..",
    ".もまままむ.",
    "めまままままむ",
    "めまままままみ",
    "もまままままみ",
    ".むまままみ.",
    "..みみむ..",
]


def fix7(rows):
    out = []
    for r in rows:
        r = r[:7] if len(r) > 7 else r
        out.append(r.ljust(7, "."))
    return out


SEAL_DROPS = fix7(["!*^^^*!", "&&&&&&&", ".け...け.", ".くけ.くけ", ".きく.きく", "..き...き", "......."]) if False else None


def _seal_drops():
    g = blank(7, 7)
    put(g, ["!*^^^*!", "&&&&&&&"], 0, 0)
    put(g, [".け.", "けこく", ".き."], 0, 2)
    put(g, [".け.", "けこく", ".き."], 4, 3)
    return rows_of(g)


def _seal_shard():
    g = blank(7, 7)
    put(g, rows_of(rhombus(5, 7, "な", "ぬ", "ね", "の")), 1, 0)
    g[2][3] = "な"; g[3][3] = "な"; g[4][3] = "な"
    return rows_of(g)


def make_seals():
    SEAL_DROPS, SEAL_SHARD = _seal_drops(), _seal_shard()
    sets = [
        ("PlanteraSigil", "枯荣轮转·世纪之花", ("123a1c", "2a6a2c"), FLOWER),
        ("DestroyerSigil", "锈蚀雨·毁灭者", ("3a1408", "7a3010"), SEAL_DROPS),
        ("SkeletronPrimeSigil", "齿轮卡锁·机械骷髅王", ("181c2c", "34425e"), GEAR7),
        ("QueenSlimeSigil", "碎晶音叉·史莱姆皇后", ("1e4a6a", "3a8ab0"), SEAL_SHARD),
        ("DomainSigil", "领域（通用，无签名）", ("262236", "4a4560"), DOMAIN),
        ("TwinsSigil", "双镜棱光·双子魔眼", ("2c0610", "6a1426"), TWINS),
        ("EclipseSigil", "伪日轮·日食", ("2a0c04", "7a3010"), ECLIPSE),
    ]
    out = {}
    for n, label, bg, sym in sets:
        im = medallion(bg, fix7(sym))
        out[n] = im
        record(f"Arcana/{n}.png", im, 1, "秘仪·秘印物品", f"{label}",
               f"Content/Ritual/Arcana/<目录>/{n}.png")
    return out


WARDS = [
    ("PirateWard", "海雾帷·海盗入侵", ("1e2a3a", "3a6070"), [
        ".せそせ..", "そせ..せそ.", "..SqS..", ".SqQsS.", ".SQqsS.", "..SSS..", "せそせ.せそせ"]),
    ("DefenseWard", "守晶叠阵·旧日军团", ("1a1648", "3a3a90"), [
        "...ツ...", "..チタ..", "..チタソ.", ".ツ.タ.ソ.", "チタ.タソ.", "ソソソソソソソ", "......."]),
    ("TideWard", "调律长鸣·不谐潮", ("180a2c", "3c1a5c"), [
        "れ.り.り.れ", ".れら.られ.", "..ら.ら..", "..ら.ら..", "...らら...", "....Q....", "....q...."]),
]


def make_wards():
    out = {}
    for n, label, bg, sym in WARDS:
        im = medallion(bg, fix7(sym), SILVER)
        out[n] = im
        record(f"Arcana/{n}.png", im, 1, "秘仪·镇印图标", f"{label}（银环 = 镇印，金环 = 秘印）",
               f"Content/Ritual/Arcana/<目录>/{n}.png")
    return out


# ------------------------------------------------------------------------------------------------ counter debuffs (10)
def d_gear():
    g = gear(10, "^", ("&", "*", "~"), "エ")
    return put(blank(11, 11), g, 0, 0) and rows_of(put(blank(11, 11), g, 0, 0))


DEBUFFS = [
    ("WitherBloomDebuff", "枯荣轮转·世纪之花：钩索减速", ("123a1c", "2a6a2c", "4aa03a", "8ad25a"), "G", [
        "....rr......",
        "...rYYr.....",
        "..rYYYYr....",
        "...rrrr.t...",
        "..xL.k.TN...",
        ".xLL.k.tTN..",
        "xLLx.k..tNt.",
        "xLx..k...tN.",
        "kk...k...nn.",
    ]),
    ("RustRainDebuff", "锈蚀雨·毁灭者：体节标记", ("3a1408", "7a3010", "c0601c", "e8a050"), "か", [
        "&^~~~~~~~^&",
        "&*&&&&&&&*&",
        ".け...け...け.",
        ".く...く...く.",
        ".く...こ...く.",
        ".き...く...き.",
        "..く.....き..",
    ]),
    ("GearLockDebuff", "齿轮卡锁·机械骷髅王：手臂减速", ("181c2c", "34425e", "5c70a0", "98b0dc"), "エ", None),
    ("ShardChimeDebuff", "碎晶音叉·史莱姆皇后：召唤减半", ("1e4a6a", "3a8ab0", "7ad0e0", "e0fcff"), "な", [
        "..ね....ぬ..",
        ".ねの....ぬ.",
        ".ね.ぬ..に.",
        "..に.ぬ.に..",
        "...にぬに...",
        "....ぬ.....",
        "..ぬ.に.に..",
        ".にぬ....に.",
    ]),
    ("DomainDebuff", "领域（通用）：受创增加", ("262236", "4a4560", "6e6888", "9690ae"), "S", [
        "...uuuuuu...",
        "..uQQQQQQu..",
        ".uQ.....sQu.",
        "uQ..uuuu..su",
        "uQ.uQwwQu.su",
        "uQ.uQwwQs.su",
        "uQ..uQQs..su",
        ".uQ.....sQu.",
        "..uQssssQu..",
        "...uuuuuu...",
    ]),
    ("PrismBeamDebuff", "双镜棱光·双子魔眼：激光折回", ("2c0610", "6a1426", "c02838", "ff7080"), "ケ", [
        "......へ.....",
        ".....へふ....",
        "シ...へ.ふ...",
        "シシ.へ..ふ..",
        ".シシw....ふ.",
        "..シシwwwww.ふ",
        "...ササw....",
        "....サシ.....",
    ]),
    ("FalseSunDebuff", "伪日轮·日食：蛾魔产蛋减半", ("2a0c04", "7a3010", "c06020", "ffd060"), "ま", None),
    ("SeaFogDebuff", "海雾帷·海盗入侵：炮弹偏移", ("1e2a3a", "3a6070", "70a0a8", "c8e8e8"), "さ", [
        "..SSSS......",
        ".SqQQsS.....",
        "SqQQQqsS....",
        "SqQQQssS....",
        ".SqsssS.....",
        "..SSSS......",
        ".そせそ..せそせ",
        "せそ...せそ....",
        "...せそせそ....",
    ]),
    ("CrystalGuardDebuff", "守晶叠阵·旧日军团：水晶受伤减半", ("1e1a4a", "3a3a90", "6a68d0", "c8c8ff"), "セ", [
        ".....ツ......",
        "....ツチ.....",
        "...ツチタ....",
        "...チタタソ...",
        "...チタタソ...",
        "...タタソソ...",
        "....タソソ....",
        ".ツ..ソソ..ツ.",
        ".チツ.....ツチ.",
        ".ソソソソソソソ.",
    ]),
    ("HarmonyDebuff", "调律长鸣·不谐潮：裂隙刷怪放缓", ("140a24", "3a1860", "7a9a20", "c8e860"), "や", [
        "..り.....り..",
        "..り.....り..",
        ".れり....りれ.",
        "れ.ら....ら.れ",
        "れ.ら....ら.れ",
        ".れら.らら.られ.",
        "...ららら....",
        "....ら.....",
        "....Q......",
    ]),
]


def eclipse_debuff_rows():
    r = [list(x) for x in disc(9, "ま", "ま", "ま")]
    # bright ring (the corona) round a dark disc
    g = blank(11, 11)
    for y in range(11):
        for x in range(11):
            dx, dy = x - 5, y - 5
            d = math.hypot(dx, dy)
            if d <= 5.2:
                g[y][x] = "も" if dx + dy < -3 else "め" if d > 3.6 else "ま"
    for y in range(11):
        for x in range(11):
            dx, dy = x - 6, y - 6   # the dark disc sits a little to the lower right of the corona
            if math.hypot(dx, dy) <= 3.3:
                g[y][x] = "か"
    for y in range(11):
        for x in range(11):
            dx, dy = x - 5, y - 5
            if 4.3 < math.hypot(dx, dy) <= 5.2 and g[y][x] != "か":
                g[y][x] = "め" if dx + dy < 2 else "む"
    return rows_of(g)


def rhombus(w, h, dark, mid, lit, hi=None):
    g = blank(w, h)
    for y in range(h):
        for x in range(w):
            dx, dy = abs(x + 0.5 - w / 2) / (w / 2), abs(y + 0.5 - h / 2) / (h / 2)
            if dx + dy > 1.0:
                continue
            edge = dx + dy > 0.62 and not (x + 0.5 - w / 2 < 0 and y + 0.5 - h / 2 < 0 and dx + dy > 0.62 and False)
            g[y][x] = dark if dx + dy > 0.78 else (lit if (x + 0.5 - w / 2) < 0 else mid)
    if hi:
        g[max(1, h // 3)][max(1, w // 2 - 1)] = hi
    return g


DROP = [".け.", "けこく", "くくき", ".き."]


def drops_canvas(w=11, h=9, bar=True):
    g = blank(w, h)
    if bar:
        put(g, ["&^~~~~~~~^&"[:w], "&*&&&&&&&*&"[:w]], 0, 0)
    for x, y in ((0, 2), (4, 4), (8, 3)):
        put(g, DROP, x, y)
    return rows_of(g)


def shard_canvas():
    g = blank(12, 11)
    put(g, rows_of(rhombus(8, 11, "な", "ぬ", "ね", "の")), 2, 0)
    for y, x in ((1, 5), (2, 6), (3, 5), (4, 6), (5, 5), (6, 6), (7, 5), (8, 6)):  # zig-zag crack, dark
        g[y][x] = "な"
    g[9][0] = "ね"; g[10][1] = "ぬ"; g[9][11] = "ぬ"; g[10][10] = "ね"
    return rows_of(g)


def twins_canvas():
    g = blank(12, 9)
    put(g, rows_of(rhombus(5, 9, "ケ", "サ", "シ", "ス")), 0, 0)
    put(g, rows_of(rhombus(5, 9, "ひ", "ふ", "へ", "ほ")), 7, 0)
    put(g, ["wwww"], 4, 4)
    g[3][5] = "w"; g[5][6] = "w"
    return rows_of(g)


def make_debuffs():
    gear10 = gear(10, "^", ("&", "*", "~"), "エ")
    gl = put(blank(12, 11), gear10, 1, 0)
    gl = put(gl, ["..yyyyyyyyy.", "..yBBBBBBBy."], 0, 4)
    out = {}
    for n, label, ramp, ol, sym in DEBUFFS:
        if n == "GearLockDebuff":
            sym = rows_of(gl)
        if n == "RustRainDebuff":
            sym = drops_canvas()
        if n == "ShardChimeDebuff":
            sym = shard_canvas()
        if n == "PrismBeamDebuff":
            sym = twins_canvas()
        if n == "FalseSunDebuff":
            sym = eclipse_debuff_rows()
        im = debuff(ramp, sym, ol)
        out[n] = im
        record(f"Arcana/{n}.png", im, 1, "秘仪·克制减益图标", label, f"Content/Ritual/Arcana/<目录>/{n}.png")
    return out


# ------------------------------------------------------------------------------------------------ projectiles
PRISM = [
    "....h.....",
    "...hwl....",
    "..hwlmd...",
    "..hlmmdo..",
    ".hlwmmdo..",
    ".hlmmmdd..",
    ".hlmmdddo.",
    "..hlmddo..",
    "..Dlmddo..",
    "...Dmdo...",
    "....Do....",
]


def make_projs():
    prism = up(A(["." + r for r in PRISM] + ["..........."], "prism")) if False else up(A(PRISM, "prism"))
    prism = L.pad(prism, 0, 0, 0, 0)
    record("Arcana/TwinsPrismProj.png", prism, 1, "秘仪·双子魔眼", "棱镜弹幕（朝上，由代码旋转；折回的激光由代码画）",
           "Content/Ritual/Arcana/Twins/TwinsPrismProj.png")
    sun = disc(15, "ま", "む", "め", "も")
    sun = [list(r) for r in sun]
    for y in range(15):
        for x in range(15):
            if abs(x - 7) <= 1 or abs(y - 7) <= 1 or abs(abs(x - 7) - abs(y - 7)) <= 0:
                pass
    # rays: short pixel rays at the 8 compass points round the disc
    big = blank(21, 21)
    put(big, rows_of(sun), 3, 3)
    for dx, dy in ((0, -1), (0, 1), (-1, 0), (1, 0)):
        for k in range(1, 3):
            x, y = 10 + dx * (8 + k), 10 + dy * (8 + k)
            if 0 <= x < 21 and 0 <= y < 21:
                big[y][x] = "め"
    for k in range(7, 9):
        for sx, sy in ((1, 1), (-1, -1), (1, -1), (-1, 1)):
            x, y = 10 + sx * k, 10 + sy * k
            if 0 <= x < 21 and 0 <= y < 21 and big[y][x] == ".":
                big[y][x] = "む"
    # the eclipse: a dark disc covering the lower right of the sun
    for y in range(21):
        for x in range(21):
            if math.hypot(x - 12, y - 12) <= 5.2 and math.hypot(x - 10, y - 10) <= 7.6:
                big[y][x] = "か" if math.hypot(x - 12, y - 12) > 4.2 else "ま"
    im = up(A(rows_of(big), "sun"))
    record("Arcana/FalseSunProj.png", im, 1, "秘仪·日食", "伪日轮弹幕（金盘 + 暗盘偏下遮蔽；光晕和旋转由代码画）",
           "Content/Ritual/Arcana/Eclipse/FalseSunProj.png")
    return prism, im


import sprites6 as s6  # noqa: E402  (kept at the bottom: only the P6 palette import chain needs it)
