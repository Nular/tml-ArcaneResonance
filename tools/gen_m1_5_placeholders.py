"""M1-5 placeholders for the Mountain Seal rite: flat colours and simple shapes only.

Run from the repo root:  python tools/gen_m1_5_placeholders.py
Only writes files that do not exist yet, so real art drawn later is never overwritten.
Tile sheets follow the vanilla layout: 16x16 frames with 2 px padding (18 px stride).
"""
from pathlib import Path
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parent.parent
OUTLINE = (30, 24, 40, 255)
STONE = (120, 110, 100, 255)
STONE_DARK = (85, 76, 70, 255)
EARTH = (150, 110, 70, 255)
WATER = (90, 150, 230, 255)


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


def pedestal(d, ox, oy):
    # 16 x 32 pedestal: wide foot, column, heavy cap stone.
    d.rectangle([ox + 1, oy + 26, ox + 14, oy + 31], fill=STONE_DARK, outline=OUTLINE)
    d.rectangle([ox + 4, oy + 10, ox + 11, oy + 26], fill=STONE, outline=OUTLINE)
    d.rectangle([ox + 1, oy + 4, ox + 14, oy + 10], fill=STONE, outline=OUTLINE)
    d.polygon([(ox + 8, oy + 0), (ox + 12, oy + 4), (ox + 4, oy + 4)], fill=EARTH, outline=OUTLINE)


def stone_pedestal_item():
    im = canvas(16, 30)
    d = ImageDraw.Draw(im)
    # Same drawing squeezed into 30 px height.
    d.rectangle([1, 24, 14, 29], fill=STONE_DARK, outline=OUTLINE)
    d.rectangle([4, 10, 11, 24], fill=STONE, outline=OUTLINE)
    d.rectangle([1, 4, 14, 10], fill=STONE, outline=OUTLINE)
    d.polygon([(8, 0), (12, 4), (4, 4)], fill=EARTH, outline=OUTLINE)
    return im


def stone_pedestal_tile():
    # 1x2 tile: frames at y 0 and 18 (16 px each, 2 px padding).
    full = canvas(16, 32)
    pedestal(ImageDraw.Draw(full), 0, 0)
    im = canvas(18, 36)
    im.paste(full.crop((0, 0, 16, 16)), (0, 0))
    im.paste(full.crop((0, 16, 16, 32)), (0, 18))
    return im


def mountain_sigil():
    im = canvas(30, 30)
    d = ImageDraw.Draw(im)
    d.ellipse([1, 1, 28, 28], fill=(70, 60, 55, 255), outline=OUTLINE)
    d.polygon([(15, 5), (25, 23), (5, 23)], fill=EARTH, outline=OUTLINE)
    d.polygon([(15, 5), (19, 12), (11, 12)], fill=(235, 230, 220, 255))
    d.line([(6, 25), (24, 25)], fill=WATER, width=2)
    return im


def mountain_press_debuff():
    im = canvas(32, 32)
    d = ImageDraw.Draw(im)
    d.rectangle([0, 0, 31, 31], fill=(50, 44, 40, 255), outline=OUTLINE)
    d.polygon([(16, 3), (29, 22), (3, 22)], fill=EARTH, outline=OUTLINE)
    d.ellipse([9, 22, 23, 30], fill=(90, 170, 90, 255), outline=OUTLINE)  # a squashed slime under it
    for x in (8, 16, 24):
        d.line([(x, 0), (x, 4)], fill=WATER, width=1)
    return im


if __name__ == "__main__":
    save(stone_pedestal_item(), "Content/Ritual/StonePedestalItem.png")
    save(stone_pedestal_tile(), "Content/Ritual/StonePedestalTile.png")
    save(mountain_sigil(), "Content/Ritual/MountainSealSigil.png")
    save(mountain_press_debuff(), "Content/Ritual/MountainPressDebuff.png")
