"""Placeholder textures for the M1 B line (herbs, clay crucible, brews): flat colours and simple geometry only.

Run from the repo root:  python Content/Alchemy/gen_alchemy_placeholders.py
Same shapes as tools/gen_placeholders.py. Only writes NEW files; it never touches existing art.
*.py is in build.txt buildIgnore, so this script is not packed into the mod.
"""
from pathlib import Path
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]


class g:  # same shapes as tools/gen_placeholders.py (copied: importing it would re-save the slice art)
    OUTLINE = (30, 24, 40, 255)

    @staticmethod
    def canvas(w, h):
        return Image.new("RGBA", (w, h), (0, 0, 0, 0))

    @staticmethod
    def frame_origin(col, row):
        return col * 18, row * 18

    @staticmethod
    def seeds(col):
        im = g.canvas(20, 20); d = ImageDraw.Draw(im)
        for x, y in ((5, 6), (12, 4), (9, 12), (14, 13)):
            d.ellipse([x - 3, y - 3, x + 3, y + 3], fill=col, outline=g.OUTLINE)
        return im

    @staticmethod
    def flower(col):
        im = g.canvas(24, 26); d = ImageDraw.Draw(im)
        d.line([(12, 25), (12, 10)], fill=(70, 140, 60, 255), width=2)
        for dx, dy in ((0, -5), (5, 0), (0, 5), (-5, 0)):
            d.ellipse([12 + dx - 4, 8 + dy - 4, 12 + dx + 4, 8 + dy + 4], fill=col, outline=g.OUTLINE)
        d.ellipse([9, 5, 15, 11], fill=(255, 240, 140, 255))
        return im

    @staticmethod
    def plant_tile(col_bloom):
        im = g.canvas(54, 18); d = ImageDraw.Draw(im)
        for stage in range(3):
            x, y = g.frame_origin(stage, 0)
            h = 5 + stage * 4
            d.line([(x + 8, y + 15), (x + 8, y + 15 - h)], fill=(70, 150, 60, 255), width=2)
            d.ellipse([x + 3, y + 11 - h // 2, x + 7, y + 14 - h // 2], fill=(80, 170, 70, 255))
            if stage == 2:
                d.ellipse([x + 4, y + 1, x + 12, y + 8], fill=col_bloom, outline=g.OUTLINE)
        return im

def save_new(img, rel):
    p = ROOT / rel
    if p.exists():
        print("skip (exists)", rel)
        return
    img.save(p)
    print(rel, img.size)


def bottle(liquid):
    im = g.canvas(20, 26); d = ImageDraw.Draw(im)
    d.rectangle([7, 1, 12, 4], fill=(150, 110, 70, 255), outline=g.OUTLINE)
    d.rectangle([8, 4, 11, 9], fill=(210, 230, 240, 160), outline=g.OUTLINE)
    d.ellipse([2, 8, 17, 24], fill=(210, 230, 240, 160), outline=g.OUTLINE)
    d.ellipse([4, 13, 15, 22], fill=liquid)
    return im


def pot_item():
    im = g.canvas(28, 24); d = ImageDraw.Draw(im)
    d.ellipse([2, 4, 25, 22], fill=(170, 100, 70, 255), outline=g.OUTLINE)
    d.rectangle([4, 3, 23, 7], fill=(190, 120, 85, 255), outline=g.OUTLINE)
    d.ellipse([6, 3, 21, 7], fill=(80, 140, 230, 255))
    return im


def pot_tile():
    im = g.canvas(36, 36); d = ImageDraw.Draw(im)
    body = Image.new("RGBA", (32, 32), (0, 0, 0, 0)); b = ImageDraw.Draw(body)
    b.ellipse([2, 8, 29, 31], fill=(170, 100, 70, 255), outline=g.OUTLINE)
    b.rectangle([4, 6, 27, 11], fill=(190, 120, 85, 255), outline=g.OUTLINE)
    b.ellipse([7, 6, 24, 11], fill=(60, 45, 40, 255))
    for col in range(2):
        for row in range(2):
            im.paste(body.crop((col * 16, row * 16, col * 16 + 16, row * 16 + 16)), g.frame_origin(col, row))
    return im


MOSS = (120, 170, 90, 255)
RAIN = (120, 170, 255, 255)

save_new(g.seeds((110, 120, 70, 255)), "Content/Alchemy/MossbellSeeds.png")
save_new(g.flower(MOSS), "Content/Alchemy/Mossbell.png")
save_new(g.plant_tile(MOSS), "Content/Alchemy/MossbellTile.png")
save_new(g.seeds((90, 110, 160, 255)), "Content/Alchemy/RainlilySeeds.png")
save_new(g.flower(RAIN), "Content/Alchemy/Rainlily.png")
save_new(g.plant_tile(RAIN), "Content/Alchemy/RainlilyTile.png")
save_new(pot_item(), "Content/Alchemy/ClayCrucibleItem.png")
save_new(pot_tile(), "Content/Alchemy/ClayCrucibleTile.png")
save_new(bottle((255, 170, 70, 255)), "Content/Alchemy/FireOrderDraught.png")
save_new(bottle((120, 170, 90, 255)), "Content/Alchemy/MossTonic.png")
save_new(bottle((110, 170, 255, 255)), "Content/Alchemy/RainDraught.png")
