"""Placeholder textures for M2 B1 (brass crucible, table herbs, lingering plants, soul jar and seals, two brews).

Run from the repo root:  python Content/Alchemy/gen_b1_placeholders.py
Flat colours and simple shapes only. Only writes files that do not exist yet, so real art drawn later is never overwritten.
Plant sheets: three 16x16 stages side by side, 18 px stride (54 x 18), like the M1 herbs.
*.py is in build.txt buildIgnore, so this script is not packed into the mod.
"""
from pathlib import Path
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
OUTLINE = (30, 24, 40, 255)
STEM = (70, 150, 60, 255)
LEAF = (80, 170, 70, 255)
BRASS = (210, 160, 70, 255)
BRASS_DARK = (150, 105, 40, 255)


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


def seeds(col):
    im = canvas(20, 20); d = ImageDraw.Draw(im)
    for x, y in ((5, 6), (12, 4), (9, 12), (14, 13)):
        d.ellipse([x - 3, y - 3, x + 3, y + 3], fill=col, outline=OUTLINE)
    return im


def flower(col):
    im = canvas(24, 26); d = ImageDraw.Draw(im)
    d.line([(12, 25), (12, 10)], fill=STEM, width=2)
    for dx, dy in ((0, -5), (5, 0), (0, 5), (-5, 0)):
        d.ellipse([12 + dx - 4, 8 + dy - 4, 12 + dx + 4, 8 + dy + 4], fill=col)
    d.ellipse([9, 5, 15, 11], fill=(255, 240, 140, 255))
    return im


def plant_tile(col):
    im = canvas(54, 18); d = ImageDraw.Draw(im)
    for stage in range(3):
        x = stage * 18
        h = 5 + stage * 4
        d.line([(x + 8, 15), (x + 8, 15 - h)], fill=STEM, width=2)
        d.ellipse([x + 3, 11 - h // 2, x + 7, 14 - h // 2], fill=LEAF)
        if stage == 2:
            d.ellipse([x + 4, 1, x + 12, 8], fill=col)
    return im


def moss_tile(col, dark):
    # Low tufts that spread with each stage; no stem.
    im = canvas(54, 18); d = ImageDraw.Draw(im)
    for stage in range(3):
        x = stage * 18
        for k in range(stage + 2):
            cx = x + 3 + k * 4
            top = 13 - stage * 2 - (k % 2) * 2
            d.rectangle([cx - 2, top, cx + 1, 15], fill=dark)
            d.rectangle([cx - 1, top, cx, top + 1], fill=col)
    return im


def moss_item(col, dark):
    im = canvas(24, 26); d = ImageDraw.Draw(im)
    d.ellipse([3, 10, 21, 24], fill=dark)
    for x, y in ((7, 12), (12, 10), (16, 13), (10, 16)):
        d.ellipse([x - 2, y - 2, x + 2, y + 2], fill=col)
    return im


def bottle(liquid, glass=(210, 230, 240, 255)):
    im = canvas(20, 26); d = ImageDraw.Draw(im)
    d.rectangle([7, 1, 12, 4], fill=(150, 110, 70, 255), outline=OUTLINE)
    d.rectangle([8, 4, 11, 9], fill=glass, outline=OUTLINE)
    d.ellipse([2, 8, 17, 24], fill=glass, outline=OUTLINE)
    if liquid:
        d.ellipse([4, 13, 15, 22], fill=liquid)
    return im


def seal(col):
    im = canvas(22, 22); d = ImageDraw.Draw(im)
    d.ellipse([1, 1, 20, 20], fill=(40, 34, 60, 255), outline=OUTLINE)
    d.ellipse([4, 4, 17, 17], outline=col)
    d.polygon([(11, 5), (16, 15), (6, 15)], outline=col)
    d.ellipse([9, 9, 13, 13], fill=col)
    return im


def brass_item():
    im = canvas(28, 24); d = ImageDraw.Draw(im)
    d.ellipse([2, 4, 25, 22], fill=BRASS, outline=OUTLINE)
    d.rectangle([4, 3, 23, 7], fill=BRASS_DARK, outline=OUTLINE)
    d.ellipse([6, 3, 21, 7], fill=(120, 200, 160, 255))
    return im


def brass_tile():
    im = canvas(36, 36)
    body = canvas(32, 32); b = ImageDraw.Draw(body)
    b.rectangle([6, 28, 9, 31], fill=BRASS_DARK, outline=OUTLINE)
    b.rectangle([22, 28, 25, 31], fill=BRASS_DARK, outline=OUTLINE)
    b.ellipse([2, 8, 29, 29], fill=BRASS, outline=OUTLINE)
    b.rectangle([3, 6, 28, 11], fill=BRASS_DARK, outline=OUTLINE)
    b.ellipse([6, 6, 25, 11], fill=(60, 45, 40, 255))
    b.line([(5, 18), (26, 18)], fill=(240, 200, 110, 255))
    for col in range(2):
        for row in range(2):
            im.paste(body.crop((col * 16, row * 16, col * 16 + 16, row * 16 + 16)), (col * 18, row * 18))
    return im


TABLE = {  # name: (bloom colour, seed colour)
    "Windbell": ((170, 235, 210, 255), (150, 170, 120, 255)),
    "Snowpuff": ((235, 245, 255, 255), (170, 180, 200, 255)),
    "Sandthorn": ((230, 170, 80, 255), (170, 130, 80, 255)),
    "Vineheart": ((120, 200, 80, 255), (90, 120, 60, 255)),
    "Smokedew": ((190, 190, 215, 255), (120, 120, 140, 255)),
}

LINGER = {  # name: (tip colour, body colour)
    "Embermoss": ((255, 150, 60, 255), (150, 60, 30, 255)),
    "Frostfern": ((200, 235, 255, 255), (110, 160, 190, 255)),
    "Bloodmoss": ((220, 50, 70, 255), (110, 20, 35, 255)),
}

if __name__ == "__main__":
    save_new(brass_item(), "Content/Alchemy/BrassCrucibleItem.png")
    save_new(brass_tile(), "Content/Alchemy/BrassCrucibleTile.png")
    for name, (bloom, seed) in TABLE.items():
        save_new(seeds(seed), f"Content/Alchemy/Garden/{name}Seeds.png")
        save_new(flower(bloom), f"Content/Alchemy/Garden/{name}.png")
        save_new(plant_tile(bloom), f"Content/Alchemy/Garden/{name}Tile.png")
    for name, (tip, body) in LINGER.items():
        save_new(moss_tile(tip, body), f"Content/Alchemy/{name}Tile.png")
        save_new(moss_item(tip, body), f"Content/Alchemy/{name}Item.png")
    save_new(bottle((235, 150, 70, 255)), "Content/Alchemy/HeartyBroth.png")
    save_new(bottle((150, 20, 35, 255)), "Content/Alchemy/BloodWater.png")
    jar = bottle((200, 190, 255, 255), (170, 160, 220, 255))
    save_new(jar, "Content/Alchemy/EmptySoulJar.png")
    save_new(seal((150, 220, 230, 255)), "Content/Alchemy/SoulSealUndead.png")
    save_new(seal((170, 110, 230, 255)), "Content/Alchemy/SoulSealShatter.png")
    save_new(seal((230, 70, 80, 255)), "Content/Alchemy/SoulSealBlood.png")
    save_new(seal((210, 210, 225, 255)), "Content/Alchemy/SoulSealCommon.png")
