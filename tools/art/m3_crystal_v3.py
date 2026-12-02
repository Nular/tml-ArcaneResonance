"""M3 晶构 aspect icon v3: a cluster of three hexagonal crystal columns on the brown hex gem.

Centre column tall, two short side columns leaning outward, pointed hex-pyramid tops, each column with
lit (left) / mid / dark (right) faces, one highlight pixel near each tip, outline = the crystal's own
darkest tone. Writes docs/art/m3/Aspects/Aspect_Crystalline.png and the comparison board
docs/art/preview/m3-crystal-v3.png. Does not build, does not commit.
Run from tools/art:  python m3_crystal_v3.py
"""
import io
import subprocess
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

import m3_ui_mock as uim

ROOT = Path(__file__).resolve().parents[2]
ICON = ROOT / "docs/art/m3/Aspects/Aspect_Crystalline.png"
FROST = ROOT / "docs/art/m3/Aspects/Aspect_Frost.png"
BOARD = ROOT / "docs/art/preview/m3-crystal-v3.png"

# pale aqua-white crystal: reads as glass/quartz on the amber base and stays apart from 霜's ice blue
COL = {
    "H": (255, 255, 255),
    "L": (226, 246, 240),
    "M": (156, 210, 204),
    "D": (92, 150, 156),
    "O": (40, 74, 86),
}

# 15x14 art-px symbol, top-left at gem art px (3, 4); centre column axis at local x 7 (= gem centre 10)
GRID = [
    "...............",
    "...............",
    "...............",
    "...............",
    "...............",
    "...............",
    "...............",
    "...............",
    "...............",
    "...............",
    "...............",
    "...............",
    "...............",
    "...............",
]
OX, OY = 3, 4


def column(g, axis, tip_row, bottom_row, half, lean):
    """Paint one hex column into grid g (list of lists). axis(r) -> centre x for row r.
    half = interior half width (faces); lean is unused for shading (light stays top-left)."""
    pyr = half + 1  # pyramid height so the slope is 1:1
    for r in range(tip_row, bottom_row + 1):
        c = axis(r)
        k = r - tip_row
        w = min(k, half + 1)  # half width incl. outline
        if r == bottom_row:
            for x in range(c - w, c + w + 1):
                g[r][x] = "O"
            continue
        if w == 0:
            g[r][c] = "O"
            continue
        g[r][c - w] = "O"
        g[r][c + w] = "O"
        for x in range(c - w + 1, c + w):
            dx = x - c
            if k < pyr:  # pyramid cap: lit left facet, ridge, mid / dark right facets
                if dx < 0:
                    ch = "L"
                elif dx == 0:
                    ch = "L"
                elif dx == w - 1 and w >= 2:
                    ch = "D"
                else:
                    ch = "M"
            else:  # prism shaft: left face lit, front mid, right face dark
                if dx < -half + 2 and dx < 0:
                    ch = "L"
                elif dx == half:
                    ch = "D"
                elif dx <= 0:
                    ch = "L" if dx < 0 else "M"
                else:
                    ch = "M"
            g[r][x] = ch
    # one highlight pixel just under the tip on the lit side
    r = tip_row + 2
    g[r][axis(r) - 1] = "H"


def build_grid():
    g = [list(row) for row in GRID]
    # side columns lean outward: top further out than bottom
    # centre first (it stands behind), the two short side columns in front of its foot
    column(g, lambda r: 7, 0, 12, 2, 0)
    column(g, lambda r: 2 + (r - 4) // 2, 4, 12, 1, -1)
    column(g, lambda r: 12 - (r - 4) // 2, 4, 12, 1, 1)
    return ["".join(r) for r in g]


def make_icon():
    k = "晶构"
    uim.ASPECTS[k] = ("Crystalline", (225, 175, 90))
    uim.SYM[k] = ["......."] * 8
    a = uim.Art(20, 22)
    uim.gem(a, 10, 11, k, r=9)
    for yy, row in enumerate(build_grid()):
        for xx, ch in enumerate(row):
            if ch in COL:
                a.px(OX + xx, OY + yy, COL[ch])
    return a.finish()


def git_png(rev, rel):
    data = subprocess.run(["git", "-C", str(ROOT), "show", f"{rev}:{rel}"], capture_output=True, check=True).stdout
    return Image.open(io.BytesIO(data)).convert("RGBA")


def font(size):
    for f in ("C:/Windows/Fonts/msyh.ttc", "C:/Windows/Fonts/simhei.ttf"):
        try:
            return ImageFont.truetype(f, size)
        except OSError:
            pass
    return ImageFont.load_default()


def board(new):
    rel = "docs/art/m3/Aspects/Aspect_Crystalline.png"
    items = [
        ("晶构 v1 (dead9c5)", git_png("dead9c5", rel)),
        ("晶构 v2 (1dc3096)", git_png("1dc3096", rel)),
        ("晶构 v3 (本轮)", new),
        ("霜", Image.open(FROST).convert("RGBA")),
        ("腐", Image.open(ROOT / "docs/art/m3/Aspects/Aspect_Decay.png").convert("RGBA")),
        ("雾", Image.open(ROOT / "docs/art/m3/Aspects/Aspect_Mist.png").convert("RGBA")),
    ]
    bg = (38, 34, 30)
    f_t, f_l = font(16), font(12)
    cw4 = 40 * 4 + 24
    W = 16 + cw4 * len(items)
    H = 300
    im = Image.new("RGBA", (W, H), bg + (255,))
    d = ImageDraw.Draw(im)
    d.text((12, 8), "M3 晶构魔素图标 v3：三根六棱晶柱（1x 原大 / 4x）", font=f_t, fill=(230, 225, 215))
    for i, (label, ic) in enumerate(items):
        x = 16 + i * cw4
        d.text((x, 36), label, font=f_l, fill=(200, 195, 180) if "v3" not in label else (150, 230, 200))
        im.alpha_composite(ic, (x, 58))  # 1x
        big = ic.resize((ic.width * 4, ic.height * 4), Image.NEAREST)
        im.alpha_composite(big, (x, 112))
    # 1x row as the game would show it, side by side tight
    BOARD.parent.mkdir(parents=True, exist_ok=True)
    im.save(BOARD)


def main():
    new = make_icon()
    new.save(ICON)
    for row in build_grid():
        print(row)
    board(new)
    print("wrote", ICON.relative_to(ROOT), new.size, "and", BOARD.relative_to(ROOT))


if __name__ == "__main__":
    main()
