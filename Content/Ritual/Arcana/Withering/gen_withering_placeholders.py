"""Placeholder textures for M3 T1 (the 枯荣轮转 arcanum): sigil, counter debuff icon, two herbs (item, seeds, 3-stage plant sheet).

Run from the repo root:  python Content/Ritual/Arcana/Withering/gen_withering_placeholders.py
Flat colours and simple shapes only, alpha 0 / 255 only. Only writes files that do not exist yet, so real art drawn later is never overwritten.
Plant sheets: three 16x16 stages side by side, 18 px stride (54 x 18), like the M1 herbs and Content/Alchemy/gen_b1_placeholders.py.
*.py is in build.txt buildIgnore, so this script is not packed into the mod.
"""
from pathlib import Path
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[4]
OUTLINE = (30, 24, 40, 255)
STEM = (70, 150, 60, 255)
LEAF = (80, 170, 70, 255)
LIFE = (110, 220, 90, 255)
LIFE_DARK = (60, 140, 60, 255)
ROT = (150, 90, 255, 255)
ROT_DARK = (90, 55, 150, 255)
ROT_GREY = (130, 110, 140, 255)
GOLD = (255, 240, 140, 255)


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


def wheel(size, ring_width):
    """A split disc: left half bloom (green), right half rot (violet), a dark rim and a small hub."""
    im = canvas(size, size)
    d = ImageDraw.Draw(im)
    c = size / 2 - 0.5
    r = size / 2 - 1.5
    d.ellipse([c - r, c - r, c + r, c + r], fill=OUTLINE)
    r2 = r - ring_width
    d.pieslice([c - r2, c - r2, c + r2, c + r2], 90, 270, fill=LIFE)
    d.pieslice([c - r2, c - r2, c + r2, c + r2], 270, 90, fill=ROT)
    # a leaf on the green side and a drooping leaf on the violet side
    d.polygon([(c - r2 * 0.7, c), (c - r2 * 0.1, c - r2 * 0.55), (c - r2 * 0.1, c + r2 * 0.05)], fill=LIFE_DARK)
    d.polygon([(c + r2 * 0.1, c - r2 * 0.05), (c + r2 * 0.7, c), (c + r2 * 0.1, c + r2 * 0.55)], fill=ROT_DARK)
    h = max(2, size // 10)
    d.ellipse([c - h, c - h, c + h, c + h], fill=GOLD, outline=OUTLINE)
    return im


def seeds(col):
    im = canvas(20, 20)
    d = ImageDraw.Draw(im)
    for x, y in ((5, 6), (12, 4), (9, 12), (14, 13)):
        d.ellipse([x - 3, y - 3, x + 3, y + 3], fill=col, outline=OUTLINE)
    return im


def flower(col, col2=None):
    im = canvas(24, 26)
    d = ImageDraw.Draw(im)
    d.line([(12, 25), (12, 10)], fill=STEM, width=2)
    for i, (dx, dy) in enumerate(((0, -5), (5, 0), (0, 5), (-5, 0))):
        c = col if col2 is None or i % 2 == 0 else col2
        d.ellipse([12 + dx - 4, 8 + dy - 4, 12 + dx + 4, 8 + dy + 4], fill=c)
    d.ellipse([9, 5, 15, 11], fill=GOLD)
    return im


def plant_tile(col, col2=None):
    im = canvas(54, 18)
    d = ImageDraw.Draw(im)
    for stage in range(3):
        x = stage * 18
        h = 5 + stage * 4
        d.line([(x + 8, 15), (x + 8, 15 - h)], fill=STEM, width=2)
        d.ellipse([x + 3, 11 - h // 2, x + 7, 14 - h // 2], fill=LEAF)
        if stage == 2:
            d.ellipse([x + 4, 1, x + 12, 8], fill=col)
            if col2 is not None:
                d.ellipse([x + 8, 3, x + 14, 9], fill=col2)
    return im


def main():
    save_new(wheel(30, 2), "Content/Ritual/Arcana/Withering/WitheringSigil.png")
    save_new(wheel(32, 2), "Content/Ritual/Arcana/Withering/WitheringDebuff.png")
    g = "Content/Alchemy/Garden/"
    save_new(flower(ROT_GREY), g + "Gloommoss.png")
    save_new(seeds(ROT_GREY), g + "GloommossSeeds.png")
    save_new(plant_tile(ROT_GREY), g + "GloommossTile.png")
    save_new(flower(LIFE, ROT), g + "Witherbloom.png")
    save_new(seeds(LIFE_DARK), g + "WitherbloomSeeds.png")
    save_new(plant_tile(LIFE, ROT), g + "WitherbloomTile.png")


if __name__ == "__main__":
    main()
