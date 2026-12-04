"""M3 R3 T2-E (boss fragments, cluster colours), T2-F (inlay debuffs, molten pool), T2-G (glyph set) art."""
import math
from PIL import Image, ImageDraw
import m3r3_lib as L
from m3r3_lib import P3, A, record, up, mask, shaded, outline, pad, hx, blank, put, rows_of, npc_sheet, strip
import m3r3_arcana as AR


def pip(pts):
    def fn(x, y):
        inside = False
        j = len(pts) - 1
        for i in range(len(pts)):
            xi, yi = pts[i]; xj, yj = pts[j]
            if (yi > y) != (yj > y) and x < (xj - xi) * (y - yi) / (yj - yi + 1e-9) + xi:
                inside = not inside
            j = i
        return inside
    return fn


def put_px(im, pts, key):
    for x, y in pts:
        if 0 <= x < im.width and 0 <= y < im.height and im.getpixel((x, y))[3]:
            im.putpixel((x, y), P3[key])


# ------------------------------------------------------------------ T2-E boss fragments (24x24 items, jagged, each its own silhouette)
def frag_queen():
    im = shaded(mask(12, 12, pip([(6, 0.3), (10.5, 5), (8.2, 11.6), (3.8, 10), (1.3, 4.6)])), ("な", "に", "ぬ", "ね"))
    put_px(im, [(4, 3), (5, 3), (5, 4), (4, 4)], "l"); put_px(im, [(5, 2)], "h")
    put_px(im, [(6, 5), (7, 6), (6, 7), (7, 8)], "な")          # a hairline crack
    return im


def frag_twins():
    m = mask(12, 12, lambda x, y: math.hypot(x - 6, y - 6) <= 5.6 and not (x > 7.4 and y > 7.8 and x - 7.4 > (y - 7.8) * 0.4 + 0.2))
    ml = [[v and x < 6 for x, v in enumerate(r)] for r in m]
    mr = [[v and x >= 6 for x, v in enumerate(r)] for r in m]
    a = shaded(ml, ("ケ", "コ", "サ", "シ")); b = shaded(mr, ("は", "ひ", "ふ", "へ"))
    a.alpha_composite(b)
    put_px(a, [(3, 3), (4, 2)], "ス"); put_px(a, [(8, 3)], "ほ")
    put_px(a, [(5, 5), (6, 6), (5, 7), (6, 8)], "w")             # the crack through the lens
    return a


def frag_destroyer():
    im = shaded(mask(12, 12, pip([(0.8, 2), (11, 0.8), (11.4, 8), (8.2, 11.4), (2, 10.2)])), ("!", "&", "*", "^"))
    put_px(im, [(2, 3), (3, 3), (3, 4), (8, 8), (9, 8), (9, 7), (7, 9)], "く"); put_px(im, [(3, 3), (8, 8)], "け")
    put_px(im, [(2, 2), (9, 2)], "~")                              # rivets
    return im


def frag_prime():
    im = shaded(mask(12, 12, pip([(2, 1), (10, 1), (11, 5), (9, 11.5), (3, 11.5), (1, 5)])), ("エ", "オ", "カ", "キ"))
    put_px(im, [(5, 4), (6, 4), (5, 5), (6, 5), (5, 6), (6, 6)], "エ")      # bolt hole
    put_px(im, [(5, 3), (6, 3), (4, 5)], "y")
    put_px(im, [(2, 2), (3, 2)], "ク")
    return im


def frag_plantera():
    im = shaded(mask(12, 12, pip([(1.5, 0.5), (6.5, 2.5), (10.5, 7), (11.5, 11.6), (8, 9.5), (4, 5.5)])), ("な", "に", "ぬ", "ね"))
    base = shaded(mask(12, 12, pip([(1, 5), (5, 7), (8, 12), (2, 12), (0.4, 8.5)])), ("は", "ひ", "ふ", "へ"))
    base.alpha_composite(im)
    put_px(base, [(3, 2), (4, 3)], "の")
    return base


def frag_golem():
    im = shaded(mask(12, 12, pip([(1, 2), (10, 0.8), (11.5, 9), (3.2, 11.5)])), ("か", "き", "く", "け"))
    put_px(im, [(5, 4), (6, 4), (5, 5), (6, 5), (4, 4), (7, 5), (6, 3), (5, 6)], "こ")   # a worn sun mark
    put_px(im, [(5, 5), (6, 4)], "ヌ")
    return im


FRAGMENTS = [
    ("QueenSlimeShard", "史莱姆皇后残片", frag_queen), ("TwinsShard", "双子魔眼残片", frag_twins),
    ("DestroyerShard", "毁灭者残片", frag_destroyer), ("PrimeShard", "机械骷髅王残片", frag_prime),
    ("PlanteraShard", "世纪花残片", frag_plantera), ("GolemShard", "石巨人残片", frag_golem),
]


def make_fragments():
    out = []
    for n, cn, fn in FRAGMENTS:
        key = {"QueenSlimeShard": "な", "TwinsShard": "ケ", "DestroyerShard": "!", "PrimeShard": "エ", "PlanteraShard": "な", "GolemShard": "か"}[n]
        im = up(outline(pad(fn(), 1, 1, 1, 1), P3[key]))
        im = L._fit_to(im, 28, 28) if hasattr(L, "_fit_to") else _fit(im, 28, 28)
        record(f"Crystal/{n}.png", im, 1, "T2-E Boss 残片", f"{cn}：不规则碎片，掉落物", f"Content/Alchemy/Fragments/{n}.png")
        out.append(im)
    return out


def _fit(im, w, h):
    o = Image.new("RGBA", (w, h), (0, 0, 0, 0)); o.paste(im, ((w - im.width) // 2, (h - im.height) // 2)); return o


def cluster_shape(ramp):
    fn = lambda x, y: (pip([(4.6, 0.2), (7, 2.6), (7, 8), (2.6, 8), (2.6, 2.6)])(x, y)
                       or pip([(1.2, 3.6), (2.8, 5), (2.8, 8), (0, 8), (0, 5)])(x, y))
    im = shaded(mask(8, 8, fn), ramp)
    px = im.load()
    for y in range(8):                       # a lit facet on the main spike's left, a shaded one on its right
        for x in range(8):
            if px[x, y][3] and 3 <= x <= 4 and 1 <= y <= 6:
                px[x, y] = P3[ramp[3]] if x == 3 else P3[ramp[2]]
    return im


def make_cluster():
    # pre-coloured, not code-tinted: 2 frames side by side with 1 art px of padding, like CrystalClusterTile's 3-frame strip
    fl = cluster_shape(("ま", "み", "む", "も"))
    fs = cluster_shape(("ネ", "ノ", "ハ", "フ"))
    sheet = up(strip([fl, fs]))
    record("Crystal/CrystalClusterTile_LightSpirit.png", sheet, "2 帧横排：光晶（暖白金）、灵晶（青白），每帧 16x16，间隔 2 px，已上色，代码不要再染色",
           "T2-E 晶簇配色帧", "光晶与灵晶不能用灰阶 × 魔素色，染出来发闷，所以单独给上色的帧", "Content/Alchemy/CrystalClusterTile_LightSpirit.png")
    return sheet

# ------------------------------------------------------------------ T2-F inlay debuffs and the molten pool
def mark_symbol():
    g = blank(12, 12)
    for y in range(12):
        for x in range(12):
            d = math.hypot(x - 5.5, y - 5.5)
            if 3.6 <= d <= 5.0:
                g[y][x] = "w" if x + y < 11 else "u"
    for k in (0, 1, 10, 11):
        g[k][5] = "w"; g[k][6] = "w"; g[5][k] = "w"; g[6][k] = "w"
    for x, y in ((5, 5), (6, 5), (5, 6), (6, 6)):
        g[y][x] = "R"
    return rows_of(g)


def lava_symbol():
    g = blank(12, 9)
    for y in range(9):
        for x in range(12):
            dx, dy = (x + 0.5 - 6) / 6.0, (y + 0.5 - 6) / 2.8
            if dx * dx + dy * dy <= 1:
                g[y][x] = "テ" if dx * dx + dy * dy > 0.72 else "ト" if dx + dy > 0.35 else "ナ" if dx + dy > -0.4 else "ニ"
    for x, y in ((4, 5), (8, 6), (6, 4)):
        g[y][x] = "ヌ"
    for x, y in ((3, 1), (4, 2), (8, 0), (9, 1), (6, 0)):
        g[y][x] = "ニ"
    g[2][3] = "ナ"; g[1][8] = "ナ"
    return rows_of(g)


def bolt_symbol():
    m = mask(12, 12, pip([(7.5, 0.2), (2.4, 6.4), (6, 6.4), (4, 11.8), (10, 4.6), (6.4, 4.6), (9.4, 0.2)]))
    im = shaded(m, ("B", "g", "y", "w"))
    out = blank(12, 12)
    for y in range(12):
        for x in range(12):
            p = im.getpixel((x, y))
            if p[3]:
                for k, v in P3.items():
                    if v == p:
                        out[y][x] = k; break
    return rows_of(out)


def soulfire_symbol():
    m = mask(12, 12, lambda x, y: (abs(x - 6) <= 1.2 + (y - 3) * 0.55 if 3 <= y < 8 else abs(x - 6) <= 4.4 - (y - 7.5) * 1.0 if y >= 8 else abs(x - 6.6) <= 0.7 + y * 0.2 and y > 0.3) and y < 11.2)
    im = shaded(m, ("ノ", "ハ", "ヒ", "フ"))
    out = blank(12, 12)
    for y in range(12):
        for x in range(12):
            p = im.getpixel((x, y))
            if p[3]:
                for k, v in P3.items():
                    if v == p:
                        out[y][x] = k; break
    out[6][5] = "ネ"; out[6][8] = "ネ"; out[7][5] = "ネ"; out[7][8] = "ネ"
    return rows_of(out)


def make_inlay():
    sets = [
        ("MarkDebuff", "镶嵌·标记：被标记的目标受伤增加", ("2a0a30", "6a1a70", "b040b0", "f090e0"), "な", mark_symbol()),
        ("MoltenPoolDebuff", "镶嵌·熔池：站在熔池里持续灼伤", ("5a0c04", "a02010", "e05a1e", "ffb030"), "テ", lava_symbol()),
        ("ThunderLureDebuff", "镶嵌·雷引：被雷引的目标招来落雷", ("101a48", "2040a0", "4a80e0", "a0d0ff"), "セ", bolt_symbol()),
        ("SoulFireDebuff", "镶嵌·魂火：魂火灼烧", ("0a2a30", "1a6a70", "3ad0c0", "c0fff0"), "ネ", soulfire_symbol()),
    ]
    out = []
    for n, label, ramp, ol, sym in sets:
        im = AR.debuff(ramp, sym, ol)
        record(f"Inlay/{n}.png", im, 1, "T2-F 镶嵌效果", label, f"Content/Inlay/Effects/{n}.png")
        out.append(im)
    return out


def make_pool_ground():
    W, H = 32, 8
    g = blank(W, H)
    for y in range(H):
        for x in range(W):
            dx, dy = (x + 0.5 - 16) / 16.0, (y + 0.5 - 4) / 4.0
            d = dx * dx + dy * dy
            if d <= 1:
                g[y][x] = "テ" if d > 0.8 else "ト" if d > 0.55 else "ナ" if dx + dy * 0.4 > -0.15 else "ニ"
    for x, y in ((9, 3), (14, 4), (20, 3), (23, 5), (12, 2)):
        g[y][x] = "ヌ"
    for x, y in ((6, 4), (17, 2), (26, 4)):
        g[y][x] = "ニ"
    im = up(A(rows_of(g), "pool"))
    record("Inlay/MoltenPoolGround.png", im, 1, "T2-F 熔池", "熔池地面贴图（扁椭圆，暗壳 + 亮心，贴在地面；热浪和火星由代码画）", "Content/Inlay/Effects/MoltenPoolGround.png")
    return im


# ------------------------------------------------------------------ T2-G glyph set
def glyph_frames():
    fr = {}

    def new():
        im = Image.new("RGBA", (16, 16), (0, 0, 0, 0)); return im, ImageDraw.Draw(im)
    W = (255, 255, 255, 255)

    im, d = new()                                      # 28 ray
    d.line([(1, 8), (13, 8)], fill=W); d.line([(10, 5), (14, 8)], fill=W); d.line([(10, 11), (14, 8)], fill=W)
    d.point([(1, 5), (1, 11), (3, 6), (3, 10)], fill=W); fr["28_ray"] = im
    im, d = new()                                      # 29 orbit
    d.ellipse([3, 4, 12, 13], outline=W); d.point([(7, 8), (8, 8), (7, 9), (8, 9)], fill=W)
    d.ellipse([10, 1, 13, 4], outline=W); d.point([(11, 2)], fill=W); fr["29_orbit"] = im
    im, d = new()                                      # 30 summon
    d.ellipse([6, 1, 9, 4], outline=W); d.line([(7, 5), (7, 9)], fill=W); d.line([(8, 5), (8, 9)], fill=W)
    d.line([(7, 9), (3, 13)], fill=W); d.line([(8, 9), (12, 13)], fill=W); d.line([(2, 14), (13, 14)], fill=W)
    d.line([(4, 7), (11, 7)], fill=W); fr["30_summon"] = im
    im, d = new()                                      # 31 phase
    d.ellipse([2, 4, 9, 11], outline=W)
    for a in range(0, 360, 40):
        x, y = 10 + 3.5 * math.cos(math.radians(a)), 8 + 3.5 * math.sin(math.radians(a))
        d.point([(round(x + 2), round(y))], fill=W)
    fr["31_phase"] = im
    im, d = new()                                      # 39 frostbind (ice crystal)
    d.polygon([(8, 1), (12, 5), (12, 11), (8, 15), (4, 11), (4, 5)], outline=W)
    d.line([(8, 1), (8, 15)], fill=W); d.line([(4, 8), (12, 8)], fill=W); fr["39_frost"] = im
    im, d = new()                                      # 40 mist-veil
    for y in (4, 8, 12):
        for x in range(1, 15):
            if (x + y // 4) % 4 < 2:
                d.point([(x, y + (1 if x % 4 == 1 else 0))], fill=W)
    fr["40_mist"] = im
    im, d = new()                                      # 41 crystal thorn
    for cx, h in ((4, 8), (8, 13), (12, 8)):
        d.line([(cx, 14), (cx, 14 - h)], fill=W); d.line([(cx - 2, 14), (cx, 14 - h)], fill=W); d.line([(cx + 2, 14), (cx, 14 - h)], fill=W)
    d.line([(1, 14), (14, 14)], fill=W); fr["41_thorn"] = im
    im, d = new()                                      # 42 decay
    d.line([(8, 2), (4, 6)], fill=W); d.line([(8, 2), (12, 6)], fill=W); d.line([(4, 6), (6, 10)], fill=W); d.line([(12, 6), (10, 10)], fill=W)
    d.line([(6, 10), (10, 10)], fill=W); d.line([(8, 4), (8, 8)], fill=W)
    d.point([(5, 13), (8, 12), (11, 13), (8, 15)], fill=W); fr["42_decay"] = im
    im, d = new()                                      # 43 thunder strike
    d.line([(9, 1), (4, 8)], fill=W); d.line([(4, 8), (11, 8)], fill=W); d.line([(11, 8), (6, 15)], fill=W)
    d.point([(2, 3), (13, 4), (2, 12), (14, 12)], fill=W); fr["43_thunder"] = im
    im, d = new()                                      # 44 spirit bind (two links)
    d.ellipse([1, 5, 8, 11], outline=W); d.ellipse([7, 5, 14, 11], outline=W); d.line([(5, 8), (10, 8)], fill=W)
    fr["44_bind"] = im
    for n, kind in ((45, "echo"), (46, "overload"), (47, "convert"), (48, "pact")):  # seal slots: corner brackets + a mark
        im, d = new()
        for (x0, y0, sx, sy) in ((0, 0, 1, 1), (15, 0, -1, 1), (0, 15, 1, -1), (15, 15, -1, -1)):
            d.line([(x0, y0), (x0 + 3 * sx, y0)], fill=W); d.line([(x0, y0), (x0, y0 + 3 * sy)], fill=W)
        if kind == "echo":
            d.point([(4, 8)], fill=W)
            for r in (3, 5, 7):
                d.arc([4 - r, 8 - r, 4 + r, 8 + r], -50, 50, fill=W)
        elif kind == "overload":
            d.ellipse([5, 5, 10, 10], outline=W); d.point([(7, 7), (8, 8), (7, 8), (8, 7)], fill=W)
            for (x1, y1, x2, y2) in ((7, 1, 7, 3), (8, 12, 8, 14), (1, 7, 3, 7), (12, 8, 14, 8)):
                d.line([(x1, y1), (x2, y2)], fill=W)
        elif kind == "convert":
            d.arc([3, 3, 12, 12], 200, 340, fill=W); d.arc([3, 3, 12, 12], 20, 160, fill=W)
            d.line([(11, 3), (12, 6)], fill=W); d.line([(12, 6), (9, 6)], fill=W)
            d.line([(4, 12), (3, 9)], fill=W); d.line([(3, 9), (6, 9)], fill=W)
        else:
            d.rectangle([4, 3, 11, 11], outline=W); d.line([(6, 6), (9, 6)], fill=W); d.line([(6, 8), (9, 8)], fill=W)
            d.ellipse([9, 10, 13, 14], outline=W)
        fr[f"{n}_{kind}"] = im
    return fr


def make_glyphs():
    fr = glyph_frames()
    order = list(fr.keys())
    sheet = Image.new("RGBA", (16 * len(order), 16), (0, 0, 0, 0))
    for i, k in enumerate(order):
        sheet.alpha_composite(fr[k], (16 * i, 0))
    record("Glyphs/GlyphRunes_M3.png", sheet,
           "14 帧横排，每帧 16x16，白色单像素线（和 GlyphRunes.png 一致）；顺序：" + "、".join(k.split("_")[0] + k.split("_")[1] for k in order) + "（数字 = Glyph id，接入时放到 GlyphRunes.png 里该 id 对应的格）",
           "T2-G 符文图", "字形图标：28-31 射线/环绕/召唤/相位；39-44 霜凝/雾隐/晶刺/腐朽/雷殛/灵缚；45-48 印位 回响/超载/转魔/契约（带四角括号）",
           "Content/Glyphs/GlyphRunes.png（追加到对应 id 的格；图集宽度要扩到包含 id 48）", lint=False)
    ray = up(A(["..2......2....2.", "3333343333343333", "4444544444454444", "5666666566666566", "4444544444454444", "3333343333343333", "..2......2....2."], "ray"))
    ray = up(A(["..2......2....2.", "3333343333343333", "4444544444454444", "5666666566666566", "4444544444454444", "3333343333343333", "..2......2....2."], "ray")) if False else ray
    record("Glyphs/GlyphRayStrip.png", ray, "1（横向无缝，周期 32 px）", "T2-G 射线", "射线条带：灰阶，代码按魔素色染色并沿射线平铺", "Content/Glyphs/GlyphRayStrip.png")
    orbit = up(A(["..1221..", ".134431.", "13455431", "14566541", "14566541", "13455431", ".134431.", "..1221.."], "orbit"))
    record("Glyphs/GlyphOrbitRune.png", orbit, 1, "T2-G 环绕", "环绕符文：灰阶小球，代码染色并让它绕玩家转", "Content/Glyphs/GlyphOrbitRune.png")
    frames = []
    for f in range(4):
        W, H = 12, 14
        bob = (0, 1, 0, -1)[f]

        def fn(x, y, f=f):
            if y < 7:
                return math.hypot(x - 6, y - 5.4) <= 4.6
            xi = int(x)
            return abs(x - 6) <= 4.4 - (y - 7) * 0.3 and y <= (13 if (xi + f) % 3 == 0 else 11 if (xi + f) % 3 == 1 else 9)
        im = shaded(mask(W, H, fn), ("ノ", "ハ", "ヒ", "フ"))
        px = im.load()
        for ex in (3, 7):
            for ey in (4, 5):
                if px[ex, ey][3]:
                    px[ex, ey] = P3["ネ"]; px[ex + 1, ey] = P3["ネ"]
        im = up(outline(pad(im, 1, 1, 1, 1), P3["ネ"]))
        frames.append(L._fit(im, 28, 32) if hasattr(L, "_fit") else _fit(im, 28, 32))
    sheet2 = npc_sheet(frames)
    record("Glyphs/GlyphFamiliar.png", sheet2, "4 帧纵向（飘），帧 28x32，帧间隔 2 px，整图 28x136", "T2-G 使灵", "使灵：青白色小幽灵，跟在玩家身边", "Content/Glyphs/GlyphFamiliar.png")
    return sheet, ray, orbit, frames
