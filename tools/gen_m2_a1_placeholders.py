"""M2 A1 placeholders (true name book, note fragment, research desk, scholar): flat colours and simple shapes only.

Run from the repo root:  python tools/gen_m2_a1_placeholders.py
Only writes files that do not exist yet, so real art drawn later is never overwritten.
Tile sheets follow the vanilla layout: 16x16 frames with 2 px padding (18 px stride).
"""
from pathlib import Path
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parent.parent
OUTLINE = (30, 24, 40, 255)
VIOLET = (110, 70, 160, 255)
VIOLET_DARK = (70, 44, 100, 255)
GOLD = (255, 214, 120, 255)
PAPER = (225, 205, 160, 255)
PAPER_DARK = (170, 140, 100, 255)
WOOD = (120, 80, 50, 255)
WOOD_DARK = (80, 52, 34, 255)
ROBE = (60, 70, 130, 255)
SKIN = (235, 190, 150, 255)


def save(img, rel):
    p = ROOT / rel
    if p.exists():
        print(rel, "exists, skipped")
        return
    p.parent.mkdir(parents=True, exist_ok=True)
    img.save(p)
    print(rel, img.size)


def canvas(w, h):
    return Image.new("RGBA", (w, h), (0, 0, 0, 0))


def book():
    img = canvas(28, 30)
    d = ImageDraw.Draw(img)
    d.rectangle([3, 2, 24, 27], fill=VIOLET, outline=OUTLINE)
    d.rectangle([5, 4, 22, 25], outline=VIOLET_DARK)
    d.ellipse([9, 9, 18, 18], outline=GOLD)
    d.line([(13, 6), (13, 22)], fill=GOLD)
    d.line([(24, 4), (24, 26)], fill=PAPER)
    return img


def fragment():
    img = canvas(24, 24)
    d = ImageDraw.Draw(img)
    d.polygon([(4, 3), (19, 2), (21, 9), (18, 21), (6, 20), (3, 12)], fill=PAPER, outline=OUTLINE)
    for y in (7, 11, 15):
        d.line([(7, y), (16, y)], fill=PAPER_DARK)
    d.point((15, 17), fill=GOLD)
    return img


def desk_item():
    img = canvas(32, 24)
    d = ImageDraw.Draw(img)
    d.rectangle([1, 9, 30, 13], fill=WOOD, outline=OUTLINE)
    d.rectangle([3, 13, 6, 23], fill=WOOD_DARK, outline=OUTLINE)
    d.rectangle([25, 13, 28, 23], fill=WOOD_DARK, outline=OUTLINE)
    d.rectangle([5, 3, 14, 9], fill=VIOLET, outline=OUTLINE)
    d.rectangle([22, 1, 26, 9], fill=GOLD, outline=OUTLINE)
    return img


def desk_tile():
    # 3x2 tiles; draw the whole desk on a 48x32 picture, then cut into 16x16 frames with 2 px gaps.
    whole = canvas(48, 32)
    d = ImageDraw.Draw(whole)
    d.rectangle([0, 12, 47, 17], fill=WOOD, outline=OUTLINE)
    d.rectangle([2, 17, 7, 31], fill=WOOD_DARK, outline=OUTLINE)
    d.rectangle([40, 17, 45, 31], fill=WOOD_DARK, outline=OUTLINE)
    d.rectangle([6, 4, 20, 12], fill=VIOLET, outline=OUTLINE)
    d.rectangle([24, 7, 34, 12], fill=PAPER, outline=OUTLINE)
    d.rectangle([38, 1, 43, 12], fill=GOLD, outline=OUTLINE)
    sheet = canvas(54, 36)
    for ty in range(2):
        for tx in range(3):
            tile = whole.crop((tx * 16, ty * 16, tx * 16 + 16, ty * 16 + 16))
            sheet.paste(tile, (tx * 18, ty * 18))
    return sheet


def scholar_frame(d, oy, step):
    # 40x56 frame, body centred; legs swing with step.
    d.rectangle([14, oy + 10, 25, oy + 20], fill=SKIN, outline=OUTLINE)
    d.rectangle([13, oy + 6, 26, oy + 11], fill=VIOLET_DARK, outline=OUTLINE)
    d.rectangle([12, oy + 20, 27, oy + 44], fill=ROBE, outline=OUTLINE)
    d.line([(19, oy + 21), (19, oy + 43)], fill=GOLD)
    d.rectangle([14 + step, oy + 44, 18 + step, oy + 54], fill=VIOLET_DARK, outline=OUTLINE)
    d.rectangle([21 - step, oy + 44, 25 - step, oy + 54], fill=VIOLET_DARK, outline=OUTLINE)


def scholar():
    frames = 25
    img = canvas(40, 56 * frames)
    d = ImageDraw.Draw(img)
    for f in range(frames):
        step = (0, 1, 2, 1, 0, -1, -2, -1)[f % 8] if 2 <= f <= 15 else 0
        scholar_frame(d, f * 56, step)
    return img


def scholar_head():
    img = canvas(26, 26)
    d = ImageDraw.Draw(img)
    d.rectangle([6, 8, 19, 22], fill=SKIN, outline=OUTLINE)
    d.rectangle([4, 3, 21, 9], fill=VIOLET_DARK, outline=OUTLINE)
    d.point((10, 14), fill=OUTLINE)
    d.point((15, 14), fill=OUTLINE)
    return img


if __name__ == "__main__":
    save(book(), "Content/Research/TrueNameBook.png")
    save(fragment(), "Content/Research/NoteFragment.png")
    save(desk_item(), "Content/Research/ResearchDeskItem.png")
    save(desk_tile(), "Content/Research/ResearchDeskTile.png")
    save(scholar(), "Content/Npcs/ScholarNPC.png")
    save(scholar_head(), "Content/Npcs/ScholarNPC_Head.png")
