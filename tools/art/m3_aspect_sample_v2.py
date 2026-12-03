"""M3 art sample v2: revise only two of the seven new composite aspect icons after user feedback.

- 腐 Decay: old symbol read as a smiley face. New symbol is a cracked orb with a drip (alchemical
  "cracked vessel" feel), base colour moved to a muted purple family.
- 晶构 Crystalline: old symbol read as a hand/fingers. New symbol is a faceted hexagon silhouette
  (hex lattice look), kept clearly different from 霜 Frost's thin six-point snowflake.
The other 5 aspect icons and the 2 book icons are UNTOUCHED (not regenerated, not rewritten).
Does NOT touch anything under Content/, does not build, does not commit.

Run from repo root:  python tools/art/m3_aspect_sample_v2.py
Outputs:
  docs/art/preview/m3-sample/Aspect_Decay.png        (overwritten)
  docs/art/preview/m3-sample/Aspect_Crystalline.png  (overwritten)
  docs/art/preview/m3-sample-v2.png                  (1x row, 4x row; old 腐/晶构 shown beside new)
"""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

import m3_ui_mock as uim
from pxlib import check

ROOT = Path(__file__).resolve().parents[2]
SAMPLE_DIR = ROOT / "docs/art/preview/m3-sample"

# ---------------------------------------------------------------------------
# Revised colour + symbol for the two icons the user asked to change.
# ---------------------------------------------------------------------------
NEW_COLOUR = {
    "腐": (118, 74, 102),  # muted plum/aubergine purple - sickly, not the bright arcane violet used elsewhere
    "晶构": (225, 175, 90),  # colour unchanged (only the shape was the problem); kept for the record
}

NEW_SYM = {
    "腐": [  # cracked orb with a drip: a gap in the ring lets a drop of ooze fall out the bottom
        "..###..",
        ".#...#.",
        "#.....#",
        "#.....#",
        ".#...#.",
        "..#.#..",
        "...#...",
        "..###..",
    ],
    "晶构": [  # faceted hexagon: cut-gem look, alternating gaps read as facet lines, not a snowflake cross
        "..###..",
        ".#.#.#.",
        "##.#.##",
        "#######",
        "##.#.##",
        ".#.#.#.",
        "..###..",
        ".......",
    ],
}

KEYS = ["腐", "晶构"]


def make_icon(key):
    uim.ASPECTS[key] = ("Decay" if key == "腐" else "Crystalline", NEW_COLOUR[key])
    uim.SYM[key] = NEW_SYM[key]
    a = uim.Art(20, 22)
    uim.gem(a, 10, 11, key, r=9)
    img = a.finish()  # 40x44
    del uim.ASPECTS[key]
    del uim.SYM[key]
    return img


def font(size):
    return ImageFont.truetype(str(Path("C:/Windows/Fonts/NotoSansSC-VF.ttf")), size)


BG = (40, 34, 30, 255)


def row(items, z, cw, ch, f_label):
    im = Image.new("RGBA", (cw * len(items), ch), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    for i, (label, icon) in enumerate(items):
        big = icon.resize((icon.width * z, icon.height * z), Image.NEAREST)
        x = i * cw + (cw - big.width) // 2
        y = ch - big.height - 4
        im.alpha_composite(big, (x, y))
        d.text((i * cw + 4, 2), label, font=f_label, fill=(235, 230, 215, 255))
    return im


def main():
    old = {}
    for k in KEYS:
        p = SAMPLE_DIR / ("Aspect_Decay.png" if k == "腐" else "Aspect_Crystalline.png")
        old[k] = Image.open(p).convert("RGBA")

    new = {k: make_icon(k) for k in KEYS}
    for k in KEYS:
        name = "Aspect_Decay.png" if k == "腐" else "Aspect_Crystalline.png"
        p = SAMPLE_DIR / name
        new[k].save(p)
        check(new[k], name)
        print("wrote", p.relative_to(ROOT), new[k].size)

    other = {}
    for k, name in (("雾", "Aspect_Mist.png"), ("暴", "Aspect_Storm.png"), ("光", "Aspect_Light.png"),
                    ("灵", "Aspect_Spirit.png"), ("霜", "Aspect_Frost.png")):
        other[k] = Image.open(SAMPLE_DIR / name).convert("RGBA")

    sheet_src = Image.open(ROOT / "Content/UI/Aspects.png").convert("RGBA")
    fire = sheet_src.crop((0, 0, 40, 44))
    order = sheet_src.crop((6 * 40, 0, 6 * 40 + 40, 44))

    items = [
        ("雾", other["雾"]),
        ("晶构 旧", old["晶构"]),
        ("晶构 新", new["晶构"]),
        ("腐 旧", old["腐"]),
        ("腐 新", new["腐"]),
        ("暴", other["暴"]),
        ("光", other["光"]),
        ("灵", other["灵"]),
        ("霜", other["霜"]),
        ("火 Fire", fire),
        ("律 Order", order),
    ]

    f_label, f_small, f_head = font(13), font(11), font(16)
    r1 = row(items, 1, 64, 90, f_label)
    r2 = row(items, 4, 180, 220, f_label)

    W = max(r1.width, r2.width) + 20
    gap = 34
    H = 34 + 18 + r1.height + gap + r2.height + 16
    sheet = Image.new("RGBA", (W, H), BG)
    d = ImageDraw.Draw(sheet)
    y = 8
    d.text((10, y), "M3 魔素图标小样 v2：腐（换紫色系＋改掉笑脸）、晶构（改六边形结晶感）", font=f_head, fill=(245, 240, 225, 255))
    y += 28
    d.text((10, y), "原大 1x（“旧”＝上一轮 m3-sample.png 里的版本；火/律取自现有 Content/UI/Aspects.png 作对比）", font=f_small, fill=(200, 195, 180, 255))
    y += 18
    sheet.alpha_composite(r1, (10, y)); y += r1.height + gap
    d.text((10, y - gap + 6), "放大 4x", font=f_small, fill=(200, 195, 180, 255))
    sheet.alpha_composite(r2, (10, y))

    out = ROOT / "docs/art/preview/m3-sample-v2.png"
    sheet.save(out)
    print("wrote", out.relative_to(ROOT), sheet.size)


if __name__ == "__main__":
    main()
