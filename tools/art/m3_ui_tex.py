"""M3 UI textures for the codex book and the research desk (Content/UI/*.png).

Same palette and art-pixel scale as m3_ui_mock.py (1 art px = 2 texture px, alpha only 0/255).
9-slice textures are drawn at art resolution; the code (UiDraw.Nine) tiles their edges and centre, so
every tile region has a size that repeats cleanly. Grey sheets (icons, markers) are tinted by the code.
Run: python tools/art/m3_ui_tex.py
"""
import random
from pathlib import Path

from PIL import Image

import m3_ui_mock as M
from m3_ui_mock import Art, C, ASPECTS, SYM, mix

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "Content" / "UI"


def save(a, name, size_art):
    im = a.finish()
    assert im.size == (size_art[0] * 2, size_art[1] * 2), (name, im.size)
    OUT.mkdir(parents=True, exist_ok=True)
    im.save(OUT / name)
    print("wrote", name, im.size)


def clear_corners(a, r=1):
    for x, y in ((0, 0), (a.w - 1, 0), (0, a.h - 1), (a.w - 1, a.h - 1)):
        a.px(x, y, (0, 0, 0, 0))


# ---- book cover: 40x40 art, border 10, centre 20 ----
def book_cover():
    a = Art(40, 40)
    a.rect(0, 0, 39, 39, C["cD"])
    a.rect(1, 1, 38, 38, C["cm"])
    a.hline(1, 38, 1, C["cl"])
    a.vline(1, 1, 38, C["cl"])
    a.dither(2, 2, 37, 37, C["cm"], C["cd"])
    # brass trim line near the outer edge
    a.rect(4, 4, 35, 35, C["cd"])
    a.dither(4, 4, 35, 35, C["cm"], C["cd"], 1)
    a.hline(4, 35, 4, C["bB"]); a.hline(4, 35, 35, C["bb"])
    a.vline(4, 4, 35, C["bB"]); a.vline(35, 4, 35, C["bb"])
    # dark seam where the page block starts (9 = last art px of the border)
    a.rect(8, 8, 31, 31, C["cD"])
    a.rect(9, 9, 30, 30, C["cD"])
    # corner guards: brass triangles in the 10x10 corner squares
    for (cx, cy, sx, sy) in ((0, 0, 1, 1), (39, 0, -1, 1), (0, 39, 1, -1), (39, 39, -1, -1)):
        for k in range(10):
            for j in range(10 - k):
                x = cx + sx * k
                y = cy + sy * j
                c = C["by"] if (k + j) < 2 else (C["bg"] if (k + j) < 6 else C["bB"])
                if k + j == 9:
                    c = C["bO"]
                a.px(x, y, c)
    clear_corners(a)
    save(a, "BookCover.png", (40, 40))


# ---- page: 48x48 art, border 8, centre 32 ----
def page():
    a = Art(48, 48)
    a.rect(0, 0, 47, 47, C["pz"])
    rnd = random.Random(7)
    for _ in range(120):
        x = rnd.randrange(8, 40); y = rnd.randrange(8, 40)
        a.px(x, y, C["pl"] if rnd.random() < 0.7 else C["pw"])
    cols = [C["pl"], C["pl"], C["pA"], C["pA"], C["pm"], C["pm"]]
    for i in range(6):
        c = cols[i]
        a.dither(i, i, 47 - i, i, C["pz"], c)
        a.dither(i, 47 - i, 47 - i, 47 - i, C["pz"], c)
        a.dither(i, i, i, 47 - i, C["pz"], c)
        a.dither(47 - i, i, 47 - i, 47 - i, C["pz"], c)
    a.hline(0, 47, 0, C["pa"]); a.hline(0, 47, 47, C["pa"]); a.vline(0, 0, 47, C["pa"]); a.vline(47, 0, 47, C["pa"])
    clear_corners(a)
    save(a, "Page.png", (48, 48))


# ---- spine strip: 8x16 art, tiled vertically ----
def spine():
    a = Art(8, 16)
    a.rect(0, 0, 7, 15, C["pa"])
    a.vline(3, 0, 15, C["wK"]); a.vline(4, 0, 15, C["wK"])
    a.rect(1, 6, 6, 7, C["bb"])
    a.hline(1, 6, 6, C["bB"])
    save(a, "Spine.png", (8, 16))


def wood(a, x0, y0, x1, y1, seed, dark=False, ox=0, oy=0):
    """Planks with a 16 art px period, aligned to (ox, oy) so tiled regions line up."""
    rnd = random.Random(seed)
    base, hi, lo = (C["wn"], C["wN"], C["wK"]) if not dark else (C["wK"], C["wn"], C["cD"])
    a.rect(x0, y0, x1, y1, base)
    for y in range(y0, y1 + 1):
        r = (y - oy) % 16
        if r == 0:
            a.hline(x0, x1, y, lo)
        elif r == 1:
            a.hline(x0, x1, y, hi if not dark else base)
    for _ in range((x1 - x0 + 1) * (y1 - y0 + 1) // 40):
        x = rnd.randrange(x0, x1 + 1)
        y = rnd.randrange(y0, y1 + 1)
        if (y - oy) % 16 in (0, 1):
            continue
        ln = rnd.randrange(3, 10)
        c = hi if rnd.random() < 0.5 else lo
        a.hline(x, min(x + ln, x1), y, c)


# ---- desk frame: 56x56 art, border 12, centre 32 ----
def desk_frame():
    a = Art(56, 56)
    wood(a, 0, 0, 55, 55, 2, oy=12)
    a.rect(0, 0, 55, 1, C["wK"]); a.rect(0, 54, 55, 55, C["wK"])
    a.rect(0, 0, 1, 55, C["wK"]); a.rect(54, 0, 55, 55, C["wK"])
    a.hline(2, 53, 2, C["wT"]); a.vline(2, 2, 53, C["wt"])
    a.hline(2, 53, 53, C["wn"]); a.vline(53, 2, 53, C["wn"])
    # inner inlay border: dark groove, then a lighter lip toward the board
    for i in (9, 10):
        a.hline(i, 55 - i, i, C["wK"]); a.hline(i, 55 - i, 55 - i, C["wK"])
        a.vline(i, i, 55 - i, C["wK"]); a.vline(55 - i, i, 55 - i, C["wK"])
    a.hline(11, 44, 11, C["wt"]); a.vline(11, 11, 44, C["wt"])
    for (x, y) in ((5, 5), (50, 5), (5, 50), (50, 50)):
        a.d.ellipse([x - 3, y - 3, x + 3, y + 3], fill=C["bO"])
        a.d.ellipse([x - 2, y - 2, x + 2, y + 2], fill=C["bB"])
        a.px(x - 1, y - 1, C["by"])
    clear_corners(a)
    save(a, "DeskFrame.png", (56, 56))


# ---- tray (dark wood inset): 24x24 art, border 4, centre 16 ----
def tray():
    a = Art(24, 24)
    wood(a, 0, 0, 23, 23, 12, dark=True, oy=4)
    a.rect(0, 0, 23, 0, C["wK"]); a.rect(0, 23, 23, 23, C["wK"]); a.vline(0, 0, 23, C["wK"]); a.vline(23, 0, 23, C["wK"])
    a.hline(1, 22, 1, C["cD"]); a.vline(1, 1, 22, C["cD"])
    a.hline(2, 22, 22, C["wn"]); a.vline(22, 2, 22, C["wn"])
    save(a, "Tray.png", (24, 24))


# ---- brass plaque (buttons): 24x24 art, border 6, centre 12 ----
def plaque():
    a = Art(24, 24)
    a.rect(0, 0, 23, 23, C["bO"])
    a.rect(1, 1, 22, 22, C["bB"])
    a.hline(1, 22, 1, C["by"]); a.vline(1, 1, 22, C["bg"])
    a.hline(2, 22, 22, C["bb"]); a.vline(22, 2, 22, C["bb"])
    a.rect(3, 3, 20, 20, C["bb"])
    a.dither(3, 3, 20, 20, C["bb"], C["bB"], 1)
    for (x, y) in ((2, 2), (21, 2), (2, 21), (21, 21)):
        a.px(x, y, C["by"])
    clear_corners(a)
    save(a, "Plaque.png", (24, 24))


# ---- note slip: 16x16 art, border 4, centre 8 ----
def slip():
    a = Art(16, 16)
    a.rect(0, 0, 15, 15, C["pz"])
    a.hline(0, 15, 0, C["pw"])
    a.hline(0, 15, 15, C["pm"]); a.hline(0, 15, 14, C["pA"])
    a.vline(0, 0, 15, C["pA"]); a.vline(15, 0, 15, C["pA"])
    save(a, "Slip.png", (16, 16))


# ---- hover card: 24x24 art, border 6, centre 12 ----
def card():
    a = Art(24, 24)
    a.rect(0, 0, 23, 23, C["bO"])
    a.rect(1, 1, 22, 22, C["bB"])
    a.rect(2, 2, 21, 21, C["bb"])
    a.rect(3, 3, 20, 20, C["pz"])
    a.hline(3, 20, 3, C["pl"])
    a.hline(1, 22, 1, C["by"]); a.vline(1, 1, 22, C["bg"])
    a.rect(0, 0, 2, 2, C["by"]); a.rect(21, 0, 23, 2, C["bg"]); a.rect(0, 21, 2, 23, C["bg"]); a.rect(21, 21, 23, 23, C["bB"])
    save(a, "Card.png", (24, 24))


# ---- item slot: 16x16 art, border 5 (10 tex), centre 6 ----
def slot():
    a = Art(16, 16)
    a.rect(0, 0, 15, 15, C["bO"])
    a.rect(1, 1, 14, 14, C["bB"])
    a.hline(1, 14, 1, C["by"]); a.vline(1, 1, 14, C["bg"])
    a.rect(2, 2, 13, 13, C["pa"])
    a.rect(3, 3, 13, 13, C["pm"])
    a.hline(2, 13, 2, C["pa"])
    clear_corners(a)
    save(a, "Slot.png", (16, 16))


# ---- close seal: 14x14 art ----
def seal():
    a = Art(14, 14)
    a.d.ellipse([0, 0, 13, 13], fill=C["bO"])
    a.d.ellipse([1, 1, 12, 12], fill=C["bB"])
    a.d.ellipse([3, 3, 10, 10], fill=C["bg"])
    for k in range(4, 10):
        a.px(k, k, C["bO"]); a.px(k, 13 - k, C["bO"])
    a.d.arc([1, 1, 12, 12], 180, 270, fill=C["by"])
    save(a, "Seal.png", (14, 14))


# ---- grey sheets (tinted in code): category icons and keyword markers ----
GREY = {"o": (58, 58, 64, 255), "c": (170, 170, 178, 255), "#": (255, 255, 255, 255)}

ICONS = [
    # guide
    [".oo..oo.", "o##oo##o", "o#c##c#o", "o#c##c#o", "o#c##c#o", "o##oo##o", ".oo..oo.", "........"],
    # aspects
    ["...oo...", "..o##o..", ".o#cc#o.", "o#cccc#o", ".o#cc#o.", "..o##o..", "...oo...", "........"],
    # research
    ["........", "..oooo..", ".o####o.", "o#cooc#o", "o#cooc#o", ".o####o.", "..oooo..", "........"],
    # glyph
    ["oooooooo", "o#cccc#o", "o#c##c#o", "o#c#cc#o", "o#c##c#o", "o#cc#c#o", "o#cccc#o", "oooooooo"],
    # alchemy
    ["..oooo..", "..o##o..", "...oo...", "..o##o..", ".o#cc#o.", "o#cccc#o", "o#ccccco", ".oooooo."],
    # herbs
    [".....ooo", "...oo##o", "..o###co", ".o##cco.", ".o#cco..", ".occo...", "o.oo....", "o......."],
    # rite
    ["..oooo..", ".o####o.", "o#o##o#o", "o##oo##o", "o##oo##o", "o#o##o#o", ".o####o.", "..oooo.."],
    # arcana
    ["...oo...", "...##...", "oo#cc#oo", ".o#cc#o.", "..o##o..", ".o#oo#o.", ".o....o.", "........"],
    # world
    ["..oooo..", ".o#cc#o.", "o#c##cco", "o#cc#c#o", "o#ccc##o", "o##cc#co", ".o####o.", "..oooo.."],
    # npc
    ["..oooo..", ".o####o.", "o#o##o#o", "o######o", "o#o##o#o", ".o#oo#o.", "..oooo..", "........"],
    # settings
    ["...oo...", ".o.##.o.", "o#o##o#o", ".o#cc#o.", ".o#cc#o.", "o#o##o#o", ".o.##.o.", "...oo..."],
    # records
    [".oooooo.", "o######o", ".o#cc#o.", ".o#oo#o.", ".o#cc#o.", ".o#oo#o.", "o######o", ".oooooo."],
]


def grey_sheet(rows_list, cell_w, name):
    n = len(rows_list)
    a = Art(n * cell_w, 8)
    for i, rows in enumerate(rows_list):
        for y, row in enumerate(rows):
            for x, ch in enumerate(row):
                if ch in GREY:
                    a.px(i * cell_w + x, y, GREY[ch])
    save(a, name, (n * cell_w, 8))


MARKERS = [
    # item: box
    ["........", ".######.", ".#cccc#.", ".#c##c#.", ".#c##c#.", ".#cccc#.", ".######.", "........"],
    # aspect: hex
    ["........", "...oo...", "..o##o..", ".o####o.", ".o####o.", "..o##o..", "...oo...", "........"],
    # page: book
    ["........", ".##.##..", ".#c#c#..", ".#c#c#..", ".#c#c#..", ".#c#c#..", ".######.", "........"],
]


def aspects_sheet():
    keys = list(ASPECTS.keys())
    a = Art(20 * len(keys), 22)
    for i, k in enumerate(keys):
        M.gem(a, i * 20 + 10, 11, k, r=9)
    save(a, "Aspects.png", (20 * len(keys), 22))


def main():
    book_cover(); page(); spine(); desk_frame(); tray(); plaque(); slip(); card(); slot(); seal()
    grey_sheet(ICONS, 9, "CategoryIcons.png")
    grey_sheet(MARKERS, 9, "Markers.png")
    aspects_sheet()


if __name__ == "__main__":
    main()
