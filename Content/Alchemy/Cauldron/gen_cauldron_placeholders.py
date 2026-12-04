"""Placeholder textures for M4 T2-C (philosopher's cauldron item and tile, celestial draught, clarity potion).

Run from the repo root:  python Content/Alchemy/Cauldron/gen_cauldron_placeholders.py
Flat colours and simple shapes only, alpha 0 or 255 only, light from the top left, outline in the darkest tone of the material
(docs/art/pixel-guide.md). Only writes files that do not exist yet, so real art drawn later is never overwritten.
The tile is 3x2 tiles: 54 x 36 (an 18 px stride, 16 px of picture and 2 px gap per tile, like the 2x2 crucibles at 36 x 36).
*.py is in build.txt buildIgnore, so this script is not packed into the mod.
"""
from pathlib import Path
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[3]

OUTLINE = (28, 22, 38, 255)
BODY_DARK = (62, 52, 88, 255)
BODY = (94, 80, 128, 255)
BODY_LIGHT = (136, 120, 176, 255)
GOLD = (236, 196, 92, 255)
GOLD_DARK = (168, 124, 52, 255)
LIQUID = (176, 132, 240, 255)
LIQUID_LIGHT = (226, 204, 255, 255)
LIQUID_DARK = (120, 80, 190, 255)


def canvas(w, h):
    return Image.new("RGBA", (w, h), (0, 0, 0, 0))


def save_new(img, rel):
    p = ROOT / rel
    if p.exists():
        print("skip (exists)", rel)
        return
    p.parent.mkdir(parents=True, exist_ok=True)
    img.save(p)
    print(rel, img.size)


def pot(w, h):
    """A squat three-legged pot seen from the front, w x h, rim and glowing liquid on top."""
    im = canvas(w, h)
    d = ImageDraw.Draw(im)
    rim_h = max(4, h // 5)
    body_top = rim_h - 1
    leg_h = max(3, h // 6)
    # legs
    for x in (w // 8, w - w // 8 - 4):
        d.rectangle([x, h - leg_h - 1, x + 3, h - 1], fill=BODY_DARK, outline=OUTLINE)
    # belly
    d.ellipse([1, body_top, w - 2, h - leg_h + 1], fill=BODY, outline=OUTLINE)
    d.ellipse([4, body_top + 3, w // 2, h - leg_h - 2], fill=BODY_LIGHT)
    d.ellipse([w // 2 + 3, body_top + 6, w - 5, h - leg_h - 1], fill=BODY_DARK)
    # rim
    d.rectangle([0, 0, w - 1, rim_h], fill=GOLD, outline=OUTLINE)
    d.line([(1, 1), (w - 2, 1)], fill=(255, 232, 150, 255))
    d.line([(1, rim_h - 1), (w - 2, rim_h - 1)], fill=GOLD_DARK)
    # liquid showing over the rim
    d.rectangle([3, 0, w - 4, 2], fill=LIQUID, outline=None)
    for x in range(5, w - 6, 6):
        d.point((x, 0), fill=LIQUID_LIGHT)
        d.point((x + 1, 1), fill=LIQUID_DARK)
    # a gold band and a star mark on the belly
    mid = (body_top + h - leg_h) // 2
    d.line([(4, mid + 3), (w - 5, mid + 3)], fill=GOLD_DARK)
    cx, cy = w // 2, mid
    for dx, dy in ((0, 0), (-1, 0), (1, 0), (0, -1), (0, 1)):
        d.point((cx + dx, cy + dy), fill=LIQUID_LIGHT)
    return im


def tile_sheet():
    """3x2 tiles: draw one 48 x 32 picture, then cut it into 16 x 16 cells on an 18 px stride."""
    picture = pot(48, 32)
    sheet = canvas(54, 36)
    for row in range(2):
        for col in range(3):
            cell = picture.crop((col * 16, row * 16, col * 16 + 16, row * 16 + 16))
            sheet.paste(cell, (col * 18, row * 18))
    return sheet


def bottle(liquid, light, dark, sparkle=False):
    im = canvas(20, 26)
    d = ImageDraw.Draw(im)
    GLASS = (200, 220, 235, 255)
    d.rectangle([8, 1, 11, 4], fill=(150, 110, 70, 255), outline=OUTLINE)  # cork
    d.rectangle([8, 5, 11, 9], fill=GLASS, outline=OUTLINE)  # neck
    d.ellipse([2, 9, 17, 24], fill=GLASS, outline=OUTLINE)  # flask
    d.ellipse([4, 12, 15, 23], fill=liquid)
    d.ellipse([4, 12, 9, 17], fill=light)
    d.ellipse([11, 18, 15, 23], fill=dark)
    if sparkle:
        for x, y in ((11, 14), (7, 19), (13, 16)):
            d.point((x, y), fill=(255, 255, 255, 255))
            d.point((x + 1, y), fill=light)
    return im


def main():
    save_new(pot(34, 26), "Content/Alchemy/PhilosopherCauldronItem.png")
    save_new(tile_sheet(), "Content/Alchemy/PhilosopherCauldronTile.png")
    save_new(bottle((150, 150, 255, 255), (214, 214, 255, 255), (96, 90, 200, 255), sparkle=True), "Content/Potions2/CelestialDraught.png")
    save_new(bottle((140, 230, 240, 255), (222, 252, 255, 255), (80, 170, 190, 255)), "Content/Potions2/ClarityDraught.png")


if __name__ == "__main__":
    main()
