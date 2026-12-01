"""M2-4 placeholders for the Abyss Nail (镇渊钉) slice: flat colours and simple shapes only.

Run from the repo root:  python tools/gen_m2_4_placeholders.py
Only writes files that do not exist yet, so real art drawn later is never overwritten.
Tile sheets follow the vanilla layout: 16x16 frames with 2 px padding (18 px stride).
"""
from pathlib import Path
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parent.parent
OUTLINE = (30, 24, 40, 255)
IRON = (110, 100, 105, 255)
IRON_DARK = (70, 62, 68, 255)
HOT = (255, 130, 60, 255)
GOLD = (255, 214, 120, 255)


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


def pile(d, ox, oy):
    # 16 x 48: heavy foot, iron shaft with glowing bands, nail head on top.
    d.rectangle([ox + 1, oy + 42, ox + 14, oy + 47], fill=IRON_DARK, outline=OUTLINE)
    d.rectangle([ox + 5, oy + 8, ox + 10, oy + 42], fill=IRON, outline=OUTLINE)
    for y in (16, 26, 36):
        d.line([(ox + 5, oy + y), (ox + 10, oy + y)], fill=HOT)
    d.rectangle([ox + 1, oy + 2, ox + 14, oy + 8], fill=IRON, outline=OUTLINE)
    d.point((ox + 7, oy + 4), fill=GOLD)


def pile_item():
    im = canvas(16, 48)
    pile(ImageDraw.Draw(im), 0, 0)
    return im


def pile_tile():
    full = canvas(16, 48)
    pile(ImageDraw.Draw(full), 0, 0)
    im = canvas(18, 54)
    for row in range(3):
        im.paste(full.crop((0, row * 16, 16, row * 16 + 16)), (0, row * 18))
    return im


def nail_debuff():
    im = canvas(32, 32)
    d = ImageDraw.Draw(im)
    d.rectangle([0, 0, 31, 31], fill=(50, 30, 30, 255), outline=OUTLINE)
    d.rectangle([13, 4, 18, 24], fill=IRON, outline=OUTLINE)
    d.rectangle([8, 3, 23, 7], fill=IRON, outline=OUTLINE)
    d.polygon([(13, 24), (18, 24), (15, 29)], fill=IRON, outline=OUTLINE)
    d.line([(4, 27), (27, 27)], fill=HOT, width=2)
    return im


if __name__ == "__main__":
    save(pile_item(), "Content/Ritual/Anchor/AnchorPileItem.png")
    save(pile_tile(), "Content/Ritual/Anchor/AnchorPileTile.png")
    save(nail_debuff(), "Content/Ritual/Anchor/AbyssNailDebuff.png")
