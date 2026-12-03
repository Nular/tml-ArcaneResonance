"""M3 full art batch: everything listed in docs/design/m3-systems.md section 8 "art" row, except the
generic UI chrome (panel backgrounds, category icons) which belongs to the UI-branch art session.

Covers:
  1. 7 composite aspect icons (腐/晶构 redrawn again per the v3 user feedback; the other 5 unchanged)
  2. 1 codex "synthesis tree" page background
  3. 8 binding-tier book covers (铅/锡/铁/铜/汞/银/金/精粹)
  4. 七曜台 Seven-Luminaries Altar: tile + item (2)
  5. 秘银坩埚 Mithril Crucible: tile + item (2)
  6. 魔化汞液 Enchanted Mercury Liquid: 1 potion-style item
  7. 6 rune fragments (符文片 R1-R6)
  8. tier-4 crystal (item + one cluster-tile frame) + 6 trait markers
  9. 2 new inlay-socket states (locked / open-empty); the "open-filled" state already exists as
     Content/Inlay/InlaySocket.png and is only referenced, not redrawn.

Everything is written under docs/art/m3/ (NOT Content/). Does not build, does not commit.
Run from repo root:  python tools/art/m3_full_set.py
"""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont, ImageFilter

import m3_ui_mock as uim
import sprites2 as s2
from pxlib import PAL, hx, art, up, save, check, tile_sheet

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "docs/art/m3"
P2 = s2.P2

import sprites6 as s6
P6 = s6.P6

MANIFEST = []  # filled as we go: dict(file=, size=, frames=, section=, future=)


def record(rel, img, frames, section, future):
    p = OUT / rel
    p.parent.mkdir(parents=True, exist_ok=True)
    img.save(p)
    check(img, rel)
    MANIFEST.append(dict(file=rel, size=f"{img.width}x{img.height}", frames=frames, section=section, future=future))
    print("wrote", p.relative_to(ROOT), img.size)


# =====================================================================================
# 1) Seven composite aspect icons (3.2.1). 腐/晶构 redrawn a second time per v3 feedback;
#    雾/暴/光/灵/霜 unchanged from the accepted v2 (see docs/art/preview/m3-sample.md).
# =====================================================================================
ASPECT_COLOUR = {
    "雾": (150, 195, 210), "晶构": (225, 175, 90), "腐": (100, 62, 88), "暴": (130, 145, 210),
    "光": (255, 235, 185), "灵": (165, 195, 185), "霜": (190, 220, 245),
}
ASPECT_NAME = {"雾": "Mist", "晶构": "Crystalline", "腐": "Decay", "暴": "Storm", "光": "Light", "灵": "Spirit", "霜": "Frost"}
ASPECT_SYM = {
    "雾": [".......", "##.##..", ".......", ".##.##.", ".......", "##.##..", ".......", "......."],
    "暴": ["...##..", "..##...", ".##....", "######.", "....##.", "...##..", "..##...", "......."],
    "光": ["...#...", ".#.#.#.", "..###..", "#.###.#", "..###..", ".#.#.#.", "...#...", "......."],
    "灵": ["..###..", ".#####.", "#######", "#######", "#######", "##.#.##", "#.#.#.#", "......."],
    "霜": ["...#...", ".#.#.#.", "..#.#..", "#..#..#", "..#.#..", ".#.#.#.", "...#...", "......."],
}
EMPTY_SYM = ["......."] * 8

# v4 (this round): 晶构/腐 no longer use gem()'s generic "pale version of the base colour" symbol -
# they are painted by hand so the crystal reads white/pale with a lit+shaded facet per spike, and the
# skull reads bone-grey-purple instead of gem()'s automatic near-white.
CRYSTALLINE_SYM = [  # L = lit facet, D = shaded facet; one tall thin centre spike, two short 2-wide ones
    "...L...",
    "...L...",
    ".L.L.L.",
    "LD.L.LD",
    "LD.L.LD",
    "LD.L.LD",
    "DDDDDDD",
    ".DDDDD.",
]
CRYSTALLINE_COLOUR = {"L": (248, 250, 255), "D": (170, 190, 210)}

DECAY_SYM = [  # smaller than before (padded on all 4 sides), triangular eye sockets (narrow at top,
    # wide at the base), a nostril gap, a jaw ridge, a 2-tooth row - no round "face" curve anywhere
    ".......",
    "..###..",
    ".#####.",
    ".#.#.#.",
    ".#...#.",
    ".#####.",
    "..#.#..",
    ".......",
]
DECAY_BONE = (205, 195, 218)   # grey-white tinted purple, not pure white
DECAY_SHADOW = (92, 78, 104)

ASPECT_ORDER = ["雾", "晶构", "腐", "暴", "光", "灵", "霜"]
ASPECT_FILE = {k: f"Aspects/Aspect_{ASPECT_NAME[k]}.png" for k in ASPECT_ORDER}


def paint_two_tone(a, cx, cy, rows, colour_map):
    ox, oy = cx - 3, cy - 4
    for yy, row in enumerate(rows):
        for xx, ch in enumerate(row):
            c = colour_map.get(ch)
            if c:
                a.px(ox + xx, oy + yy, c)


def paint_bevel(a, cx, cy, rows, light, dark):
    ox, oy = cx - 3, cy - 4
    for yy, row in enumerate(rows):
        for xx, ch in enumerate(row):
            if ch == "#":
                a.px(ox + xx + 1, oy + yy + 1, dark)
    for yy, row in enumerate(rows):
        for xx, ch in enumerate(row):
            if ch == "#":
                a.px(ox + xx, oy + yy, light)


def make_aspect_icons():
    icons = {}
    for k in ASPECT_ORDER:
        uim.ASPECTS[k] = (ASPECT_NAME[k], ASPECT_COLOUR[k])
        uim.SYM[k] = EMPTY_SYM if k in ("晶构", "腐") else ASPECT_SYM[k]
        a = uim.Art(20, 22)
        uim.gem(a, 10, 11, k, r=9)
        if k == "晶构":
            paint_two_tone(a, 10, 11, CRYSTALLINE_SYM, CRYSTALLINE_COLOUR)
        elif k == "腐":
            paint_bevel(a, 10, 11, DECAY_SYM, DECAY_BONE, DECAY_SHADOW)
        img = a.finish()
        del uim.ASPECTS[k]
        del uim.SYM[k]
        icons[k] = img
        record(ASPECT_FILE[k], img, 1, "3.2.1 合成树配方表",
               "Content/UI/Aspects.png（追加到现有 10 格之后，第 11-17 格，40x44/格）")
    return icons


# =====================================================================================
# 2) Codex synthesis-tree page background (3.2.1 / 3.2 图). v4 (this round): the first version's
#    circle+line layout had an overlapping pair and crossing lines, and a default-font caption that
#    rendered as tofu boxes (no Chinese glyphs in PIL's default bitmap font). Per the user's own
#    fallback option, this version draws ONLY the parchment and a decorative border - no circles, no
#    lines, no text at all. The UI code draws the 18 nodes, the edges and every label at runtime.
# =====================================================================================
def make_tree_page():
    W, H = 280, 200  # art px; x2 -> 560x400, a book-spread-sized content area (future: confirm against
    # the panel the UI branch builds; this is a guess, flagged in the manifest)
    paper = hx("f2e6c4")
    border = hx("7a6448")
    inner = hx("c8b48a")
    im = Image.new("RGBA", (W, H), paper)
    d = ImageDraw.Draw(im)
    # subtle vertical grain / aged-paper mottling, no text anywhere on this layer
    for i in range(0, W, 7):
        d.line([(i, 0), (i, H)], fill=hx("ecd9ab"), width=1)
    d.rectangle([4, 4, W - 5, H - 5], outline=border, width=2)
    d.rectangle([9, 9, W - 10, H - 10], outline=inner, width=1)
    for cx, cy in ((16, 16), (W - 17, 16), (16, H - 17), (W - 17, H - 17)):
        d.ellipse([cx - 6, cy - 6, cx + 6, cy + 6], outline=border, width=1)
        d.ellipse([cx - 3, cy - 3, cx + 3, cy + 3], outline=inner, width=1)
    return up(im)


# =====================================================================================
# 3) Eight binding-tier book covers (5.7.1/5.7.2). v4 (this round): 铅/锡/铁/银 were all some shade
#    of grey and hard to tell apart at 1x. Each tier now gets its own HUE (not just a lightness step
#    of one shared grey ramp) plus a small tier-specific mark; the brass/violet tiers (金/精粹) were
#    already distinct and are unchanged.
# =====================================================================================
BIND_HEX = {  # (outline, dark, mid, light), dark -> bright
    1: ("171925", "262a38", "3e445a", "5c6684"),   # 铅 Lead: dark grey tinted BLUE
    2: ("38383c", "58585e", "88888e", "c2c2c6"),   # 锡 Tin: plain neutral grey, no colour tint
    3: ("15161c", "26272e", "3c3e46", "585a62"),   # 铁 Iron: near-black grey (+ rust spots below)
    4: ("2a0f08", "6e2012", "a84420", "d97a3e"),   # 铜 Copper: red-leaning copper (warmer than before)
    5: ("2e3238", "565c64", "8a909a", "c8ced6"),   # 汞 Mercury: metallic silver-grey (+ blue droplet)
    6: ("3a3c42", "6a6e76", "9ea4ac", "e4e8ee"),   # 银 Silver: bright near-white (+ blue glow ring)
}
BIND_RAMPS = {t: tuple(f"B{t}{s}" for s in "odml") for t in BIND_HEX}
BIND_RAMPS[7] = ("O", "b", "B", "g")    # 金 Gold: brass, unchanged
BIND_RAMPS[8] = ("V", "v", "p", "P")    # 精粹 Quintessence: arcane violet, unchanged
BIND_EMBLEM = {
    1: [".q.", "qsq", ".q."],
    2: [".3.", "313", ".3."],
    3: [".^.", "^!^", ".^."],
    4: [".I.", "IHI", ".I."],
    5: [".h.", "hoh", ".h."],
    6: [".w.", "w.w", ".w."],
    7: ["g.y.g", ".yBy.", "yBwBy", ".yBy.", "g.y.g"],
    8: ["i.P.i", ".PvP.", "PvwvP", ".PvP.", "i.P.i"],
}
BIND_STUDS = {7: "y", 8: "i"}  # the two highest tiers keep 4 corner highlights
BIND_MARKS = {  # tier -> list of (x, y, hex) spot marks painted on the 14x15 art-res cover
    3: [(4, 5), (10, 4), (5, 9)],          # Iron: scattered rust-orange spots
    5: [(6, 10), (7, 11), (8, 10)],        # Mercury: a small bright droplet below the emblem
    6: [(5, 5), (9, 5), (5, 8), (9, 8)],   # Silver: a cyan-blue glow ring around the emblem
}
BIND_MARK_COLOUR = {3: "c0601c", 5: "8ad8ff", 6: "6ee6c8"}
BIND_NAME = {1: "Lead", 2: "Tin", 3: "Iron", 4: "Copper", 5: "Mercury", 6: "Silver", 7: "Gold", 8: "Quintessence"}
BIND_CN = {1: "铅阶", 2: "锡阶", 3: "铁阶", 4: "铜阶", 5: "汞阶", 6: "银阶", 7: "金阶", 8: "精粹阶"}


def _ensure_book_palette():
    # sprites2.book() reads the module-level P2 dict directly; extend it once with every colour key
    # this file's ramps and emblems use, in place.
    for t, hexes in BIND_HEX.items():
        for suffix, h in zip("odml", hexes):
            s2.P2.setdefault(f"B{t}{suffix}", hx(h))
    for ch, v in P6.items():
        s2.P2.setdefault(ch, v)


def make_book(tier):
    ramp = BIND_RAMPS[tier]
    img = s2.book(14, 15, ramp, BIND_EMBLEM[tier])
    px = img.load()
    for x, y in BIND_MARKS.get(tier, []):
        if img.getpixel((x, y))[3]:
            px[x, y] = hx(BIND_MARK_COLOUR[tier])
    if tier in BIND_STUDS:
        stud = s2.P2.get(BIND_STUDS[tier], hx("ffe08a"))
        for x, y in ((2, 2), (11, 2), (2, 12), (11, 12)):
            if img.getpixel((x, y))[3]:
                px[x, y] = stud
    return up(img)


def make_books():
    _ensure_book_palette()
    books = {}
    for t in range(1, 9):
        img = make_book(t)
        books[t] = img
        tail = "T1 与现有 Content/Glyphs/GlyphBook.png 二选一，由实现者定）" if t == 1 else "新增）"
        record(f"Binding/GlyphBook_T{t}_{BIND_NAME[t]}.png", img, 1, "5.7.1-5.7.2 装订 8 档",
               f"Content/Glyphs/GlyphBookTier{t}.png（新增，按 tier 由 PreDrawInInventory/PreDrawInWorld 选帧；" + tail)
    return books


# =====================================================================================
# 4) 七曜台 Seven-Luminaries Altar: shared base for rebind rituals and socket-opening rituals.
#    Reuses sprites6.pedestal(top, name) with the shared stone COLUMN; only the top is new -
#    a small radiant star/orb on a brass mount (the "seven luminaries" = sun/moon/5 planets).
# =====================================================================================
QIYAO_TOP = ["...Y....", "..yYYy..", ".bYggYb.", "..ObBO..", "...gg...", "..OyBO..", ".OgBBbO."]


def make_qiyao():
    pal = dict(P6)
    rows = QIYAO_TOP + s6.COLUMN
    tile = up(tile_sheet(art(rows, pal, name="qiyao_tile"), 1, 2))
    item = up(art(rows[:9] + rows[10:], pal, name="qiyao_item"))
    record("QiyaoAltar/QiyaoAltarTile.png", tile, "1x2 瓦片", "5.7.3 七曜阵共用基座",
           "Content/Ritual/QiyaoAltarTile.png（新，1x2 多格物块，和开孔仪式共用）")
    record("QiyaoAltar/QiyaoAltarItem.png", item, 1, "5.7.3 七曜阵共用基座", "Content/Ritual/QiyaoAltarItem.png（新）")


# =====================================================================================
# 5) 秘银坩埚 Mithril Crucible: same shape as the existing clay/brass crucible, recoloured to a
#    cool teal "mithril" shine (ley-teal ramp) so it reads as a third, higher material tier.
# =====================================================================================
def make_mithril_crucible():
    pal = dict(P2)
    mapping = {"C": "0", "H": "$", "I": "8", "J": "c"}
    item_rows = s2.recolor(s2.CRUCIBLE_ITEM, mapping)
    tile_rows = s2.recolor(s2.CRUCIBLE_TILE, mapping)
    item = up(art(item_rows, pal, name="mithril_item"))
    tile = up(tile_sheet(art(tile_rows, pal, name="mithril_tile"), 2, 2))
    record("MithrilCrucible/MithrilCrucibleItem.png", item, 1, "3.3 坩埚三条合成渠道",
           "Content/Alchemy/MithrilCrucibleItem.png（新，归 E2）")
    record("MithrilCrucible/MithrilCrucibleTile.png", tile, "2x2 瓦片", "3.3 坩埚三条合成渠道",
           "Content/Alchemy/MithrilCrucibleTile.png（新，归 E2）")


# =====================================================================================
# 6) 魔化汞液 Enchanted Mercury Liquid: a bottled-potion item (same cork/flask template as the
#    existing draughts), liquid ramp = shiny cool silver-white, "quicksilver" look.
# =====================================================================================
def make_mercury_liquid():
    img = s2.potion(("1a1a24", "4a4a58", "8a8a98", "c8c8d4", "f0f0f8"))
    record("Mercury/EnchantedMercury.png", img, 1, "5.7.4 汞阶祭品", "Content/Alchemy/EnchantedMercury.png（新，归 E2）")


# =====================================================================================
# 7) Six rune fragments (4.4 符文片 R1-R6): small material-style icons, one motif each.
# =====================================================================================
PR = dict(PAL)
PR.update({k: hx(v) for k, v in {"W": "f0f8ff"}.items()})

RUNES = {
    "R1_晶泪_QueenSlime": ([
        "....r.....",
        "...rYr....",
        "..rhhhr...",
        "..rhwhr...",
        "..rhhhr...",
        "...rrr....",
        "....r.....",
        "..........",
    ], "r"),
    "R2_双瞳_Twins": ([
        "..........",
        ".ee....ff.",
        "eEeE..fFEf",
        ".eRe..fRf.",
        "..e......f",
        "..........",
        "..........",
        "..........",
    ], "e"),
    "R3_锈蚀_Destroyer": ([
        "..SSS.....",
        ".SssfS....",
        "SsfefsS...",
        "SsefeesS..",
        ".SsfesS...",
        "..SSsS....",
        "...SS.....",
        "..........",
    ], "s"),
    "R4_卡榫_SkeletronPrime": ([
        "...qQq....",
        "..qQsQq...",
        ".qQsSsQq..",
        "..qQsQq...",
        "...qQq....",
        "....q.....",
        "..........",
        "..........",
    ], "q"),
    "R5_荆刺_Plantera": ([
        "....k.....",
        "...kLk....",
        "..kLxLk...",
        ".kLxxxLk..",
        "..kLxLk...",
        "...kLk....",
        "....G.....",
        "..........",
    ], "k"),
    "R6_古砖_Golem": ([
        "AAAAAAAA..",
        "AzzzzzAa..",
        "AzaRazAa..",
        "AzzzzzAa..",
        "AAAAAAAA..",
        "..........",
        "..........",
        "..........",
    ], "A"),
}


def make_runes():
    for name, (rows, _k) in RUNES.items():
        img = up(art(rows, PR, name=name))
        record(f"Runes/{name}.png", img, 1, "4.4 符文片 R1-R6",
               f"Content/Inlay/Runes/{name.split('_')[0]}.png（新，归 E4，物品类型即效果）")


# =====================================================================================
# 8) Tier-4 crystal (4.3) + one new cluster-tile frame, and 6 trait markers (5.6.7).
# =====================================================================================
CRYSTAL4_MAIN = [
    "......1......",
    ".....161.....",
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
CRYSTAL4_SIDE = [  # a second, smaller spike sharing the main one's base - more facets, a wider cluster
    "......",
    ".11...",
    "1561..",
    "15631.",
    "145631",
    "145632",
    "145632",
    "122156",
    ".11156",
    "..1111",
]
CLUSTER_T4_FRAME = [
    ".11111..", "11561611", "1156311.", ".1563111", "51145631", "45145321", "43145321", "11111111",
]

TRAIT_SYM = {
    "T1_共鸣_Resonance": (["...#...", "..#.#..", ".#...#.", "#.....#", ".#...#.", "..#.#..", "...#...", "......."], "6ee6c8"),
    "T2_固灵_Fixation": (["...#...", "..###..", "...#...", "..###..", ".#####.", "...#...", "..###..", "......."], "c4c0d6"),
    "T3_汲池_PoolDraw": (["..###..", ".#####.", "...#...", "...#...", "..###..", "#######", ".#####.", "..###.."], "a8d8f4"),
    "T4_回环_Loop": (["..###..", ".#...#.", "#.....#", "#.....#", "#.....#", ".#...##", "..###.#", "....#.."], "e0aa48"),
    "T5_明辉_Radiance": (["...#...", ".#.#.#.", "..###..", "#.###.#", "..###..", ".#.#.#.", "...#...", "......."], "fad25a"),
    "T6_厚重_Heft": (["#######", "#.....#", "#.....#", "#######", "..#.#..", ".#...#.", "#.....#", "#######"], "9690ae"),
}


def make_tier4_crystal():
    # v4 (this round): tier 4 looked almost identical to the existing tier 1-3 crystal. Now it is a
    # wider two-spike cluster (more facets) AND noticeably taller, with a soft glow halo behind it.
    # The halo is NOT grey-ramp (code-tintable) art - it previews the idea; the real implementation
    # should split this into the tinted grey base (as before) plus a separate additive _Glow layer,
    # the same way other glowing items in this project use a *_Glow.png sidecar.
    main = art(CRYSTAL4_MAIN, name="crystal4_main")
    side = art(CRYSTAL4_SIDE, name="crystal4_side")
    w, h = main.width + 4, main.height
    body = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    body.alpha_composite(side, (0, h - side.height))
    body.alpha_composite(main, (4, 0))
    glow = Image.new("RGBA", (w + 10, h + 10), (0, 0, 0, 0))
    gd = ImageDraw.Draw(glow)
    gd.ellipse([2, 2, w + 7, h + 7], fill=(190, 160, 255, 130))
    glow = glow.filter(ImageFilter.GaussianBlur(3))
    combined = Image.new("RGBA", glow.size, (0, 0, 0, 0))
    combined.alpha_composite(glow)
    combined.alpha_composite(body, (5, 5))
    return up(combined)


def make_tier4_and_traits():
    img = make_tier4_crystal()
    record("Tier4/ArcaneCrystal_Tier4.png", img, 1, "4.3 复杂晶体阶 4",
           "Content/Alchemy/ArcaneCrystal.png 的阶 4 帧（code 按 Tier 选帧；现有文件只有阶 1-3；"
           "本图的光晕是预览效果，正式实现建议拆成灰阶本体 + 独立 _Glow 叠加层，不要整张都用灰阶）")
    frame = up(art(CLUSTER_T4_FRAME, name="cluster4"))
    record("Tier4/CrystalClusterTile_Tier4Frame.png", frame, "1 帧 (8x8 art)", "4.3 复杂晶体阶 4",
           "Content/Alchemy/CrystalClusterTile.png 追加的第 4 帧（现有 54x18 是 3 帧，加这帧变 72x18）")
    for name, (rows, colour) in TRAIT_SYM.items():
        pal = dict(PAL)
        pal["#"] = hx(colour)
        im = Image.new("RGBA", (7, 8), (0, 0, 0, 0))
        px = im.load()
        for y, row in enumerate(rows):
            for x, ch in enumerate(row):
                if ch == "#":
                    px[x, y] = pal["#"]
        img = up(im)
        record(f"Traits/{name}.png", img, 1, "5.6.7 淬晶特性表", f"Content/UI/TraitMarks/{name.split('_')[0]}.png（新，归 E2/UI）")


# =====================================================================================
# 9) Two new inlay-socket states. The existing Content/Inlay/InlaySocket.png (10x10, glowing
#    centre) already covers "open + filled"; only "locked" and "open + empty" are new.
# =====================================================================================
def make_socket_states():
    locked = up(art(["..1..", ".121.", "12221", ".121.", "..1.."], name="socket_locked"))
    empty = up(art(["..2..", ".2.2.", "2...2", ".2.2.", "..2.."], name="socket_empty"))
    record("Socket/InlaySocket_Locked.png", locked, 1, "4.2 孔位 0-3",
           "Content/Inlay/InlaySocket_Locked.png（新，未开的孔，灰暗无光）")
    record("Socket/InlaySocket_Empty.png", empty, 1, "4.2 孔位 0-3",
           "Content/Inlay/InlaySocket_Empty.png（新，已开但空的孔，空心圆环）")


# =====================================================================================
# Comparison sheet
# =====================================================================================
def font(size):
    return ImageFont.truetype(str(Path("C:/Windows/Fonts/NotoSansSC-VF.ttf")), size)


BG = (40, 34, 30, 255)


def build_full_sheet(icons, books):
    f_label, f_small, f_head = font(12), font(11), font(15)

    def row(items, z, cw, ch):
        im = Image.new("RGBA", (cw * len(items), ch), (0, 0, 0, 0))
        d = ImageDraw.Draw(im)
        for i, (label, icon) in enumerate(items):
            big = icon.resize((icon.width * z, icon.height * z), Image.NEAREST)
            x = i * cw + (cw - big.width) // 2
            y = ch - big.height - 4
            im.alpha_composite(big, (x, y))
            d.text((i * cw + 2, 2), label, font=f_label, fill=(235, 230, 215, 255))
        return im

    existing_sheet = Image.open(ROOT / "Content/UI/Aspects.png").convert("RGBA")
    fire = existing_sheet.crop((0, 0, 40, 44))
    order = existing_sheet.crop((6 * 40, 0, 6 * 40 + 40, 44))
    existing_book = Image.open(ROOT / "Content/Glyphs/GlyphBook.png").convert("RGBA")
    existing_brass_item = Image.open(ROOT / "Content/Alchemy/BrassCrucibleItem.png").convert("RGBA")
    existing_crystal = Image.open(ROOT / "Content/Alchemy/ArcaneCrystal.png").convert("RGBA")
    existing_socket = Image.open(ROOT / "Content/Inlay/InlaySocket.png").convert("RGBA")
    existing_pedestal_item = Image.open(ROOT / "Content/Ritual/StonePedestalItem.png").convert("RGBA")

    aspect_items = [(k, icons[k]) for k in ASPECT_ORDER] + [("火 Fire", fire), ("律 Order", order)]
    book_items = [(BIND_CN[t], books[t]) for t in range(1, 9)] + [("现有 字形书", existing_book)]

    mith_item = Image.open(OUT / "MithrilCrucible/MithrilCrucibleItem.png").convert("RGBA")
    mith_tile = Image.open(OUT / "MithrilCrucible/MithrilCrucibleTile.png").convert("RGBA")
    qiyao_item = Image.open(OUT / "QiyaoAltar/QiyaoAltarItem.png").convert("RGBA")
    qiyao_tile = Image.open(OUT / "QiyaoAltar/QiyaoAltarTile.png").convert("RGBA")
    mercury = Image.open(OUT / "Mercury/EnchantedMercury.png").convert("RGBA")
    misc_items = [
        ("七曜台", qiyao_item), ("七曜台瓦片", qiyao_tile), ("秘银坩埚", mith_item), ("秘银坩埚瓦片", mith_tile),
        ("魔化汞液", mercury), ("现有黄铜坩埚", existing_brass_item), ("现有基座", existing_pedestal_item),
    ]

    rune_items = [(n.split("_")[1], Image.open(OUT / f"Runes/{n}.png").convert("RGBA")) for n in RUNES]

    crystal4 = Image.open(OUT / "Tier4/ArcaneCrystal_Tier4.png").convert("RGBA")
    trait_items = [(n.split("_")[1], Image.open(OUT / f"Traits/{n}.png").convert("RGBA")) for n in TRAIT_SYM]
    socket_locked = Image.open(OUT / "Socket/InlaySocket_Locked.png").convert("RGBA")
    socket_empty = Image.open(OUT / "Socket/InlaySocket_Empty.png").convert("RGBA")
    tier_items = [("阶4晶体", crystal4), ("现有阶1-3晶体", existing_crystal)] + trait_items + \
        [("孔-未开", socket_locked), ("孔-已开空", socket_empty), ("孔-已开填(现有)", existing_socket)]

    tree_page = Image.open(OUT / "CodexTree/SynthesisTreePage.png").convert("RGBA")

    rows_spec = [
        ("魔素图标 1x / 4x", aspect_items, 64, 90, 180, 220),
        ("装订书 8 档 1x / 4x", book_items, 56, 72, 150, 170),
        ("七曜台/秘银坩埚/魔化汞液 1x / 4x", misc_items, 70, 90, 170, 210),
        ("符文片 1x / 4x", rune_items, 56, 60, 140, 150),
        ("阶4晶体/特性标记/孔位 1x / 4x", tier_items, 56, 72, 140, 170),
    ]

    rows_imgs = []
    for title, items, cw1, ch1, cw4, ch4 in rows_spec:
        rows_imgs.append((title, row(items, 1, cw1, ch1), row(items, 4, cw4, ch4)))

    W = max(max(r1.width, r2.width) for _, r1, r2 in rows_imgs) + 20
    W = max(W, tree_page.width + 20)
    gap = 26
    H = 34
    for _, r1, r2 in rows_imgs:
        H += 18 + r1.height + 10 + r2.height + gap
    H += 24 + tree_page.height + 20

    sheet = Image.new("RGBA", (W, H), BG)
    d = ImageDraw.Draw(sheet)
    y = 8
    d.text((10, y), "M3 美术全量小样（docs/design/m3-systems.md 第 8 节）", font=f_head, fill=(245, 240, 225, 255))
    y += 26
    for title, r1, r2 in rows_imgs:
        d.text((10, y), title, font=f_small, fill=(200, 195, 180, 255))
        y += 16
        sheet.alpha_composite(r1, (10, y)); y += r1.height + 8
        sheet.alpha_composite(r2, (10, y)); y += r2.height + gap
    d.text((10, y), "图录合成树页底图（原大）", font=f_small, fill=(200, 195, 180, 255))
    y += 18
    sheet.alpha_composite(tree_page, (10, y))

    out = ROOT / "docs/art/preview/m3-full.png"
    sheet.save(out)
    print("wrote", out.relative_to(ROOT), sheet.size)


def write_manifest():
    lines = []
    lines.append("M3 美术暂存清单（docs/art/m3/）")
    lines.append("")
    lines.append("依据：docs/design/m3-systems.md 第 8 节“美术”行。不改 Content/，不编译，不提交到 Content/。")
    lines.append("这些物品大多还没有代码，Content 路径是推测，标“推测”；实现时以写代码的会话为准。")
    lines.append("")
    lines.append("| 文件 | 尺寸(px) | 帧数 | 对应设计章节 | 将来 Content 路径（推测） |")
    lines.append("|---|---|---|---|---|")
    for m in MANIFEST:
        lines.append(f"| docs/art/m3/{m['file']} | {m['size']} | {m['frames']} | {m['section']} | 推测：{m['future']} |")
    lines.append("")
    lines.append("合计 " + str(len(MANIFEST)) + " 张。")
    lines.append("")
    lines.append("未覆盖/合并说明")
    lines.append("- UI 背景、通用面板、分类图标（Page.png、BookCover.png、CategoryIcons.png 等）按用户要求不做，归 UI 分支会话。")
    lines.append("- 孔位 UI 的“已开且已填”状态复用现有 Content/Inlay/InlaySocket.png，没有重画。")
    lines.append("- 装订 T1（铅阶）是给未来分档材质槽准备的新贴图；现有 Content/Glyphs/GlyphBook.png 是装订系统上线前的旧贴图，两者如何取舍由实现者定。")
    lines.append("- 阶 4 晶体的 CrystalClusterTile 第 4 帧只给了单帧参考图，不是现有 54x18 四连张（那张在 Content/ 下，没有改）。")
    lines.append("")
    lines.append("对比拼板：docs/art/preview/m3-full.png（原大/放大 4 倍，旁边放现有同类图对比）。")
    lines.append("")
    lines.append("本轮返修（第二次反馈）")
    lines.append("- 晶构：改为手绘三根竖立六棱柱（中间高两边矮，尖顶，每根左亮右暗两个切面），白色/浅色晶体，棕色底不变。")
    lines.append("- 腐：缩小头骨，眼窝改三角形收尖，加鼻孔和一排牙，骨色改灰白偏紫，不再用引擎自动的近白符号色。")
    lines.append("- 图录合成树页底图：去掉乱码文字和重叠/交叉的圆与连线，改成只画纸面和装饰边框，不画任何圆、线、文字。")
    lines.append("- 8 档装订书：铅/锡/铁/铜/汞/银六档改成各自独立的色相（不再是同一灰阶调深浅），铁加锈斑、汞加水滴、银加蓝光环；金/精粹沿用原配色。")
    lines.append("- 阶 4 晶体：改成两根晶体簇（更多面）+ 更高的主尖 + 紫白光晕，和阶 1-3 的尺寸差明显拉开；光晕是预览效果，正式实现建议拆成独立 _Glow 层。")
    lines.append("- 对比图：docs/art/preview/m3-full-v2.png（仅这 5 类，旧=commit dead9c5、新=本轮，并排）。")
    p = OUT / "manifest.md"
    text = "\r\n".join(lines) + "\r\n"
    import codecs
    with open(p, "w", encoding="utf-8", newline="") as f:
        f.write(text)
    print("wrote", p.relative_to(ROOT))


def main():
    icons = make_aspect_icons()
    tree = make_tree_page()
    record("CodexTree/SynthesisTreePage.png", tree, 1, "3.2 合成树示意图 / 3.2.1 配方表",
           "Content/Research/SynthesisTreePage.png（新，归 UI 分支叠加节点图标与连线）")
    books = make_books()
    make_qiyao()
    make_mithril_crucible()
    make_mercury_liquid()
    make_runes()
    make_tier4_and_traits()
    make_socket_states()
    build_full_sheet(icons, books)
    write_manifest()


if __name__ == "__main__":
    main()
