"""M3 art sample: 7 new composite aspect gem icons + 2 bound-book tiers (Lead / Gold).

Design-only art sample for user nod-off (docs/design/m3-systems.md 3.2.1 and section 8 "art" row).
Does NOT touch anything under Content/, does not build, does not commit.

Reuses the exact drawing code that produced the current production art, so size and style match:
- aspect gem icon: tools/art/m3_ui_mock.py gem()  (hex gem, 20x22 art canvas -> 40x44 texture, matches
  Content/UI/Aspects.png, read by Content/Research/ResearchPanel.cs DrawGem as "40x44 per aspect").
- glyph book: tools/art/sprites2.py book()        (14x15 art canvas -> 28x30 texture, matches
  Content/Glyphs/GlyphBook.png, Item.width/height = 28/30).

Run from repo root:  python tools/art/m3_aspect_sample.py
Outputs:
  docs/art/preview/m3-sample/*.png   (single textures, real size)
  docs/art/preview/m3-sample.png     (1x row, 4x row, vanilla/existing comparison)
"""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

import m3_ui_mock as uim
import sprites2 as s2
from pxlib import PAL, up, check

ROOT = Path(__file__).resolve().parents[2]
OUT_DIR = ROOT / "docs/art/preview/m3-sample"
OUT_DIR.mkdir(parents=True, exist_ok=True)

# ---------------------------------------------------------------------------
# 1) Seven new composite aspect icons.
#    Colour = a felt blend of the two parent aspects' existing colours (see AspectRegistry.cs /
#    m3_ui_mock.ASPECTS), not a literal RGB average, so each reads clearly against the other nine.
#    Symbol = a hand-placed 7x8 glyph in the same idiom as the existing ones (flame/drop/diamond/leaf).
# ---------------------------------------------------------------------------
NEW_ASPECTS = {
    # key: (english_name, colour, parents_cn)
    "雾": ("Mist", (150, 195, 210), "水+风"),
    "晶构": ("Crystalline", (225, 175, 90), "土+律"),
    "腐": ("Decay", (120, 115, 85), "生+虚"),
    "暴": ("Storm", (130, 145, 210), "风+混"),
    "光": ("Light", (255, 235, 185), "火+律"),
    "灵": ("Spirit", (165, 195, 185), "腐+雾"),
    "霜": ("Frost", (190, 220, 245), "晶构+水"),
}

NEW_SYM = {
    # 7 cols x 8 rows, same convention as m3_ui_mock.SYM
    "雾": [  # three offset dash bands: drifting fog layers
        ".......",
        "##.##..",
        ".......",
        ".##.##.",
        ".......",
        "##.##..",
        ".......",
        ".......",
    ],
    "晶构": [  # three crystal spikes of different height on a base
        ".#.#.#.",
        ".#.#.#.",
        "##.#.##",
        "##.#.##",
        "#######",
        ".#####.",
        "..###..",
        ".......",
    ],
    "腐": [  # skull: two eye holes, open jaw with teeth
        "..###..",
        ".#####.",
        "##.#.##",
        "#######",
        "##...##",
        ".#.#.#.",
        "..###..",
        ".......",
    ],
    "暴": [  # lightning bolt kink
        "...##..",
        "..##...",
        ".##....",
        "######.",
        "....##.",
        "...##..",
        "..##...",
        ".......",
    ],
    "光": [
        "...#...",
        ".#.#.#.",
        "..###..",
        "#.###.#",
        "..###..",
        ".#.#.#.",
        "...#...",
        ".......",
    ],
    "灵": [  # ghost: rounded body, scalloped tail
        "..###..",
        ".#####.",
        "#######",
        "#######",
        "#######",
        "##.#.##",
        "#.#.#.#",
        ".......",
    ],
    "霜": [
        "...#...",
        ".#.#.#.",
        "..#.#..",
        "#..#..#",
        "..#.#..",
        ".#.#.#.",
        "...#...",
        ".......",
    ],
}

FILE_FOR = {
    "雾": "Aspect_Mist.png",
    "晶构": "Aspect_Crystalline.png",
    "腐": "Aspect_Decay.png",
    "暴": "Aspect_Storm.png",
    "光": "Aspect_Light.png",
    "灵": "Aspect_Spirit.png",
    "霜": "Aspect_Frost.png",
}

ORDER = ["雾", "晶构", "腐", "暴", "光", "灵", "霜"]


def make_aspect_icon(key):
    # gem() reads the module-level ASPECTS/SYM dicts, so extend them for the duration of the call.
    uim.ASPECTS[key] = (NEW_ASPECTS[key][0], NEW_ASPECTS[key][1])
    uim.SYM[key] = NEW_SYM[key]
    a = uim.Art(20, 22)
    uim.gem(a, 10, 11, key, r=9)
    img = a.finish()  # 40x44
    del uim.ASPECTS[key]
    del uim.SYM[key]
    return img


# ---------------------------------------------------------------------------
# 2) Two bound-book tiers: 铅阶 (Lead, bind 1 - plain) and 金阶 (Gold, bind 7 - ornate).
#    Uses the same book() cover-diamond shape as the existing GlyphBook.png, different material ramp.
# ---------------------------------------------------------------------------
LEAD_EMBLEM = [  # plain, barely-there pip: the lowest, unadorned binding
    ".Q.",
    "QsQ",
    ".Q.",
]
GOLD_EMBLEM = [  # radiant star: the highest binding before the M4 quintessence tier
    "g.y.g",
    ".yBy.",
    "yBwBy",
    ".yBy.",
    "g.y.g",
]


def make_book(ramp, emblem, studs=False):
    img = s2.book(14, 15, ramp, emblem)
    if studs:
        px = img.load()
        for x, y in ((2, 2), (11, 2), (2, 12), (11, 12)):
            if img.getpixel((x, y))[3]:
                px[x, y] = PAL["y"]
    return up(img)  # 28x30


def main():
    icons = {k: make_aspect_icon(k) for k in ORDER}
    for k in ORDER:
        p = OUT_DIR / FILE_FOR[k]
        icons[k].save(p)
        check(icons[k], FILE_FOR[k])
        print("wrote", p.relative_to(ROOT), icons[k].size)

    book_lead = make_book(("S", "s", "q", "Q"), LEAD_EMBLEM, studs=False)
    book_gold = make_book(("O", "b", "B", "g"), GOLD_EMBLEM, studs=True)
    for name, img in (("GlyphBook_Lead.png", book_lead), ("GlyphBook_Gold.png", book_gold)):
        p = OUT_DIR / name
        img.save(p)
        check(img, name)
        print("wrote", p.relative_to(ROOT), img.size)

    build_sheet(icons, book_lead, book_gold)


# ---------------------------------------------------------------------------
# 3) Comparison sheet: 1x row, 4x row, and 2-3 existing/vanilla icons alongside for a side-by-side look.
# ---------------------------------------------------------------------------
def font(size):
    return ImageFont.truetype(str(Path("C:/Windows/Fonts/NotoSansSC-VF.ttf")), size)


BG = (40, 34, 30, 255)


def crop_existing_aspect(name, index):
    sheet = Image.open(ROOT / "Content/UI/Aspects.png").convert("RGBA")
    return name, sheet.crop((index * 40, 0, index * 40 + 40, 44))


def build_sheet(icons, book_lead, book_gold):
    f_label = font(13)
    f_small = font(11)
    f_head = font(16)

    existing_aspects = [crop_existing_aspect("火 Fire", 0), crop_existing_aspect("律 Order", 6)]
    existing_book = Image.open(ROOT / "Content/Glyphs/GlyphBook.png").convert("RGBA")

    aspect_items = [(k, icons[k]) for k in ORDER] + existing_aspects
    book_items = [("铅阶 装订1", book_lead), ("金阶 装订7", book_gold), ("现有 字形书", existing_book)]

    cell_w, cell_h = 56, 72
    cols_aspect = len(aspect_items)
    row1_h = 22 + cell_h  # label strip above each cell + icon
    Z = 4

    def row(items, z, cw, ch):
        w = cw * len(items)
        h = ch
        im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
        d = ImageDraw.Draw(im)
        for i, (label, icon) in enumerate(items):
            big = icon.resize((icon.width * z, icon.height * z), Image.NEAREST)
            x = i * cw + (cw - big.width) // 2
            y = h - big.height - 4
            im.alpha_composite(big, (x, y))
            d.text((i * cw + 4, 2), label, font=f_label, fill=(235, 230, 215, 255))
        return im

    r1 = row(aspect_items, 1, 64, 90)
    r2 = row(aspect_items, Z, 180, 220)
    r3 = row(book_items, 1, 56, 72)
    r4 = row(book_items, Z, 150, 170)

    W = max(r1.width, r2.width, r3.width, r4.width) + 20
    gap = 34
    H = 34 + r1.height + gap + r2.height + gap + r3.height + gap + r4.height + 16
    sheet = Image.new("RGBA", (W, H), BG)
    d = ImageDraw.Draw(sheet)
    y = 8
    d.text((10, y), "M3 新增复合魔素图标 + 装订书小样（docs/design/m3-systems.md 3.2.1、第 8 节）", font=f_head, fill=(245, 240, 225, 255))
    y += 28
    d.text((10, y), "魔素图标 原大 1x（最后两个“火/律”取自现有 Content/UI/Aspects.png 作对比）", font=f_small, fill=(200, 195, 180, 255))
    y += 18
    sheet.alpha_composite(r1, (10, y)); y += r1.height + gap
    d.text((10, y - gap + 6), "放大 4x", font=f_small, fill=(200, 195, 180, 255))
    sheet.alpha_composite(r2, (10, y)); y += r2.height + gap
    d.text((10, y - gap + 6), "装订书 原大 1x（“现有 字形书”取自 Content/Glyphs/GlyphBook.png 作对比）", font=f_small, fill=(200, 195, 180, 255))
    sheet.alpha_composite(r3, (10, y)); y += r3.height + gap
    d.text((10, y - gap + 6), "放大 4x", font=f_small, fill=(200, 195, 180, 255))
    sheet.alpha_composite(r4, (10, y))

    out = ROOT / "docs/art/preview/m3-sample.png"
    sheet.save(out)
    print("wrote", out.relative_to(ROOT), sheet.size)


if __name__ == "__main__":
    main()
