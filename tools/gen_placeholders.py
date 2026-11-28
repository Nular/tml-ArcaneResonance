"""Placeholder textures for the M1-1 vertical slice: flat colours and simple geometry only.

Run from the repo root:  python tools/gen_placeholders.py
Tile sheets follow the vanilla layout: 16x16 frames with 2 px padding (18 px stride).
Replace any of these with real art later; only the size and frame layout must stay.
"""
from pathlib import Path
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parent.parent
OUTLINE = (30, 24, 40, 255)


def save(img, rel):
    p = ROOT / rel
    if p.exists():
        # Never overwrite: real art (M1-3) replaces these placeholders in place.
        print(rel, "exists, skipped")
        return
    p.parent.mkdir(parents=True, exist_ok=True)
    img.save(p)
    print(rel, img.size)


def canvas(w, h):
    return Image.new("RGBA", (w, h), (0, 0, 0, 0))


def diamond(d, cx, cy, rx, ry, fill):
    d.polygon([(cx, cy - ry), (cx + rx, cy), (cx, cy + ry), (cx - rx, cy)], fill=fill, outline=OUTLINE)


# ---- items (32x32 unless noted) ----
def prism():
    im = canvas(32, 32); d = ImageDraw.Draw(im)
    d.polygon([(16, 3), (28, 26), (4, 26)], fill=(170, 220, 255, 255), outline=OUTLINE)
    d.line([(16, 3), (16, 26)], fill=(255, 255, 255, 200))
    d.rectangle([12, 26, 20, 29], fill=(150, 110, 60, 255), outline=OUTLINE)
    return im


def table_item():
    im = canvas(32, 24); d = ImageDraw.Draw(im)
    d.rectangle([1, 6, 30, 11], fill=(140, 95, 55, 255), outline=OUTLINE)
    d.rectangle([3, 11, 6, 22], fill=(110, 75, 45, 255), outline=OUTLINE)
    d.rectangle([25, 11, 28, 22], fill=(110, 75, 45, 255), outline=OUTLINE)
    d.rectangle([11, 1, 21, 6], fill=(235, 225, 190, 255), outline=OUTLINE)
    return im


def seeds(col):
    im = canvas(20, 20); d = ImageDraw.Draw(im)
    for x, y in ((5, 6), (12, 4), (9, 12), (14, 13)):
        d.ellipse([x - 3, y - 3, x + 3, y + 3], fill=col, outline=OUTLINE)
    return im


def flower(col):
    im = canvas(24, 26); d = ImageDraw.Draw(im)
    d.line([(12, 25), (12, 10)], fill=(70, 140, 60, 255), width=2)
    for dx, dy in ((0, -5), (5, 0), (0, 5), (-5, 0)):
        d.ellipse([12 + dx - 4, 8 + dy - 4, 12 + dx + 4, 8 + dy + 4], fill=col, outline=OUTLINE)
    d.ellipse([9, 5, 15, 11], fill=(255, 240, 140, 255))
    return im


def crystal_seed():
    im = canvas(20, 20); d = ImageDraw.Draw(im)
    diamond(d, 10, 10, 6, 8, (200, 200, 220, 255))
    return im


def crystal_white():
    # White so Item.color can tint it with the crystal's aspect colour.
    im = canvas(26, 30); d = ImageDraw.Draw(im)
    diamond(d, 13, 15, 10, 14, (235, 235, 245, 255))
    d.line([(13, 1), (13, 29)], fill=(255, 255, 255, 255))
    d.polygon([(13, 1), (23, 15), (13, 15)], fill=(200, 200, 215, 255))
    return im


def core_item():
    im = canvas(32, 32); d = ImageDraw.Draw(im)
    d.rectangle([4, 20, 27, 29], fill=(120, 110, 130, 255), outline=OUTLINE)
    d.ellipse([9, 4, 22, 19], fill=(255, 200, 110, 255), outline=OUTLINE)
    return im


def pedestal_item():
    im = canvas(16, 30); d = ImageDraw.Draw(im)
    d.rectangle([4, 8, 11, 27], fill=(170, 170, 185, 255), outline=OUTLINE)
    d.rectangle([1, 26, 14, 29], fill=(130, 130, 145, 255), outline=OUTLINE)
    d.polygon([(8, 0), (14, 7), (2, 7)], fill=(190, 235, 255, 255), outline=OUTLINE)
    return im


def sigil():
    im = canvas(30, 30); d = ImageDraw.Draw(im)
    d.ellipse([1, 1, 28, 28], fill=(255, 210, 120, 255), outline=OUTLINE)
    d.ellipse([6, 6, 23, 23], fill=(255, 130, 60, 255), outline=OUTLINE)
    diamond(d, 15, 15, 5, 7, (240, 250, 255, 255))
    return im


def debugger():
    im = canvas(32, 32); d = ImageDraw.Draw(im)
    d.rectangle([3, 3, 28, 28], fill=(60, 60, 80, 255), outline=OUTLINE)
    d.line([(8, 8), (24, 24)], fill=(255, 90, 90, 255), width=3)
    d.line([(24, 8), (8, 24)], fill=(90, 200, 255, 255), width=3)
    return im


def buff():
    im = canvas(32, 32); d = ImageDraw.Draw(im)
    d.rectangle([0, 0, 31, 31], fill=(60, 40, 30, 255), outline=OUTLINE)
    d.ellipse([6, 10, 26, 22], fill=(255, 255, 255, 255), outline=OUTLINE)
    d.ellipse([12, 12, 20, 20], fill=(220, 60, 40, 255))
    d.line([(4, 4), (28, 28)], fill=(255, 220, 120, 255), width=2)
    return im


# ---- tile sheets ----
def frame_origin(col, row):
    return col * 18, row * 18


def table_tile():
    im = canvas(54, 36); d = ImageDraw.Draw(im)
    for col in range(3):
        for row in range(2):
            x, y = frame_origin(col, row)
            if row == 0:
                d.rectangle([x, y + 10, x + 15, y + 15], fill=(140, 95, 55, 255), outline=OUTLINE)
                if col == 1:
                    d.rectangle([x + 2, y + 4, x + 13, y + 10], fill=(235, 225, 190, 255), outline=OUTLINE)
            else:
                if col != 1:
                    d.rectangle([x + 5, y, x + 10, y + 15], fill=(110, 75, 45, 255), outline=OUTLINE)
    return im


def plant_tile(col_bloom):
    im = canvas(54, 18); d = ImageDraw.Draw(im)
    for stage in range(3):
        x, y = frame_origin(stage, 0)
        h = 5 + stage * 4
        d.line([(x + 8, y + 15), (x + 8, y + 15 - h)], fill=(70, 150, 60, 255), width=2)
        d.ellipse([x + 3, y + 11 - h // 2, x + 7, y + 14 - h // 2], fill=(80, 170, 70, 255))
        if stage == 2:
            d.ellipse([x + 4, y + 1, x + 12, y + 8], fill=col_bloom, outline=OUTLINE)
    return im


def crystal_tile():
    im = canvas(54, 18); d = ImageDraw.Draw(im)
    for stage in range(3):
        x, y = frame_origin(stage, 0)
        ry = 3 + stage * 2
        diamond(d, x + 8, y + 15 - ry, 2 + stage, ry, (235, 235, 245, 255))
        if stage >= 1:
            diamond(d, x + 3, y + 13, 2, 2 + stage, (215, 215, 230, 255))
        if stage == 2:
            diamond(d, x + 13, y + 12, 2, 3, (215, 215, 230, 255))
    return im


def core_tile():
    im = canvas(36, 36); d = ImageDraw.Draw(im)
    body = Image.new("RGBA", (32, 32), (0, 0, 0, 0)); b = ImageDraw.Draw(body)
    b.rectangle([1, 18, 30, 31], fill=(120, 110, 130, 255), outline=OUTLINE)
    b.rectangle([6, 12, 25, 18], fill=(150, 140, 160, 255), outline=OUTLINE)
    b.ellipse([10, 2, 21, 13], fill=(200, 190, 210, 255), outline=OUTLINE)
    for col in range(2):
        for row in range(2):
            im.paste(body.crop((col * 16, row * 16, col * 16 + 16, row * 16 + 16)), frame_origin(col, row))
    return im


def pedestal_tile():
    im = canvas(18, 36)
    body = Image.new("RGBA", (16, 32), (0, 0, 0, 0)); b = ImageDraw.Draw(body)
    b.polygon([(8, 1), (14, 8), (2, 8)], fill=(190, 235, 255, 255), outline=OUTLINE)
    b.rectangle([4, 8, 11, 29], fill=(170, 170, 185, 255), outline=OUTLINE)
    b.rectangle([1, 28, 14, 31], fill=(130, 130, 145, 255), outline=OUTLINE)
    im.paste(body.crop((0, 0, 16, 16)), (0, 0))
    im.paste(body.crop((0, 16, 16, 32)), (0, 18))
    return im


EMBER = (255, 120, 50, 255)

save(prism(), "Content/Research/ObservationPrism.png")
save(table_item(), "Content/Research/ResearchTableItem.png")
save(table_tile(), "Content/Research/ResearchTableTile.png")
save(seeds((150, 90, 50, 255)), "Content/Alchemy/EmberbloomSeeds.png")
save(flower(EMBER), "Content/Alchemy/Emberbloom.png")
save(plant_tile(EMBER), "Content/Alchemy/EmberbloomTile.png")
save(crystal_seed(), "Content/Alchemy/CrystalSeed.png")
save(crystal_white(), "Content/Alchemy/ArcaneCrystal.png")
save(crystal_tile(), "Content/Alchemy/CrystalClusterTile.png")
save(core_item(), "Content/Ritual/RiteCoreItem.png")
save(core_tile(), "Content/Ritual/RiteCoreTile.png")
save(pedestal_item(), "Content/Ritual/MirrorPedestalItem.png")
save(pedestal_tile(), "Content/Ritual/MirrorPedestalTile.png")
save(sigil(), "Content/Ritual/MirrorVeilSigil.png")
save(buff(), "Content/Ritual/MirrorGlareDebuff.png")
save(debugger(), "Content/Debug/ArcaneDebugger.png")
