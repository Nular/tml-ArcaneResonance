"""M2 A3 placeholders: assembly UI cell and link, and the centre marks of the three circle kinds.

Run from the repo root:  python Content/Glyphs/UI/gen_a3_placeholders.py
Only writes files that do not exist yet, so real art drawn later is never overwritten.
All of them are drawn tinted in code, so they are greyscale. 2x art pixels (drawn small, scaled x2 nearest),
alpha 0 / 255 only. (*.py is in build.txt buildIgnore.)
"""
from pathlib import Path
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[3]
WHITE = (255, 255, 255, 255)
LIGHT = (200, 200, 210, 255)
MID = (130, 128, 145, 255)
DARK = (60, 58, 72, 255)


def save(img, rel):
    p = ROOT / rel
    if p.exists():
        print(rel, "exists, skipped")
        return
    p.parent.mkdir(parents=True, exist_ok=True)
    img.save(p)
    print(rel, img.size)


def x2(img):
    return img.resize((img.width * 2, img.height * 2), Image.NEAREST)


def slot():
    # 12x12 art px -> 24x24: bevelled frame, dark inside, light corners.
    im = Image.new("RGBA", (12, 12), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.rectangle([0, 0, 11, 11], fill=DARK, outline=MID)
    d.line([(1, 1), (10, 1)], fill=LIGHT)
    d.line([(1, 1), (1, 10)], fill=LIGHT)
    for p in ((0, 0), (11, 0), (0, 11), (11, 11)):
        d.point(p, fill=WHITE)
    return x2(im)


def link():
    # 6x3 art px -> 12x6: a bar with a bright middle line.
    im = Image.new("RGBA", (6, 3), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.line([(0, 0), (5, 0)], fill=MID)
    d.line([(0, 1), (5, 1)], fill=WHITE)
    d.line([(0, 2), (5, 2)], fill=MID)
    return x2(im)


def trap():
    # Triangle with three spikes.
    im = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.polygon([(8, 2), (14, 13), (2, 13)], outline=WHITE)
    d.polygon([(8, 6), (11, 11), (5, 11)], fill=LIGHT)
    for a, b in (((8, 0), (8, 2)), ((15, 15), (14, 13)), ((0, 15), (2, 13))):
        d.line([a, b], fill=WHITE)
    return x2(im)


def amp():
    # Ring with four inward arrows.
    im = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.ellipse([1, 1, 14, 14], outline=WHITE)
    d.ellipse([5, 5, 10, 10], outline=LIGHT)
    for (ax, ay), (bx, by) in (((8, 2), (8, 5)), ((8, 13), (8, 10)), ((2, 8), (5, 8)), ((13, 8), (10, 8))):
        d.line([(ax, ay), (bx, by)], fill=WHITE)
    return x2(im)


def zone():
    # Hexagon with a plus.
    im = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.polygon([(8, 1), (14, 4), (14, 11), (8, 14), (2, 11), (2, 4)], outline=WHITE)
    d.rectangle([7, 4, 8, 11], fill=LIGHT)
    d.rectangle([4, 7, 11, 8], fill=LIGHT)
    return x2(im)


if __name__ == "__main__":
    save(slot(), "Content/Glyphs/UI/GlyphSlot.png")
    save(link(), "Content/Glyphs/UI/GlyphLink.png")
    save(trap(), "Content/Glyphs/CircleTrapMark.png")
    save(amp(), "Content/Glyphs/CircleAmpMark.png")
    save(zone(), "Content/Glyphs/CircleZoneMark.png")
