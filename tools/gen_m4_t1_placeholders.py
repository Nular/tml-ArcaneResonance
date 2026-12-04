"""M4 T1 placeholders (summon bell, the four resonance sigils and embers, the sky seal sigil, two counter icons): flat colours and simple shapes only.

Run from the repo root:  python tools/gen_m4_t1_placeholders.py
Only writes files that do not exist yet, so real art drawn later is never overwritten.
Item sizes follow the neighbours (sigils 30x30, buff icons 32x32, a 1x2 pedestal item 16x30); a 1x2 tile sheet is 18x36 (16x16 frames, 2 px padding).
Sigil art is drawn at the vanilla 2x art-pixel scale only in the sense that every shape is built from 2x2 blocks; the real art replaces these files.
"""
from pathlib import Path
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parent.parent
OUTLINE = (24, 20, 34, 255)
WHITE = (240, 240, 250, 255)
STONE = (120, 116, 130, 255)
STONE_DARK = (78, 74, 92, 255)
BRASS = (214, 176, 96, 255)

PILLARS = {
    "Solar": (255, 150, 60, 255),
    "Vortex": (60, 220, 190, 255),
    "Nebula": (255, 100, 200, 255),
    "Stardust": (90, 170, 255, 255),
}

BELL_DIR = "Content/Ritual/Arcana/Shared/"
PILLAR_DIR = "Content/Ritual/Arcana/PillarResonance/"
SEAL_DIR = "Content/Ritual/Arcana/SkySeal/"

made = []


def save(img, rel):
    p = ROOT / rel
    if p.exists():
        print(rel, "exists, skipped")
        return
    p.parent.mkdir(parents=True, exist_ok=True)
    img.save(p)
    made.append((rel, img.size))
    print(rel, img.size)


def canvas(w, h):
    return Image.new("RGBA", (w, h), (0, 0, 0, 0))


def shade(c, k):
    return (max(0, min(255, int(c[0] * k))), max(0, min(255, int(c[1] * k))), max(0, min(255, int(c[2] * k))), 255)


def bell_item():
    img = canvas(16, 30)
    d = ImageDraw.Draw(img)
    d.rectangle([3, 24, 12, 29], fill=STONE_DARK, outline=OUTLINE)
    d.rectangle([5, 14, 10, 24], fill=STONE, outline=OUTLINE)
    d.polygon([(2, 14), (13, 14), (11, 5), (4, 5)], fill=BRASS, outline=OUTLINE)
    d.rectangle([6, 1, 9, 5], fill=BRASS, outline=OUTLINE)
    d.point((7, 17), fill=WHITE)
    return img


def bell_tile():
    # 16x16 frames with 2 px padding: top frame rows 0-15, bottom frame rows 18-33. One style: 18 x 36.
    img = canvas(18, 36)
    d = ImageDraw.Draw(img)
    d.polygon([(2, 15), (13, 15), (11, 5), (4, 5)], fill=BRASS, outline=OUTLINE)
    d.rectangle([6, 1, 9, 5], fill=BRASS, outline=OUTLINE)
    d.rectangle([5, 18, 10, 26], fill=STONE, outline=OUTLINE)
    d.rectangle([2, 27, 13, 33], fill=STONE_DARK, outline=OUTLINE)
    d.point((7, 9), fill=WHITE)
    return img


def sigil(color):
    img = canvas(30, 30)
    d = ImageDraw.Draw(img)
    d.rectangle([3, 3, 26, 26], fill=shade(color, 0.45), outline=OUTLINE)
    d.rectangle([6, 6, 23, 23], outline=shade(color, 0.8))
    d.polygon([(15, 7), (22, 15), (15, 23), (8, 15)], fill=color, outline=OUTLINE)
    d.point((15, 15), fill=WHITE)
    return img


def ember(color):
    img = canvas(20, 24)
    d = ImageDraw.Draw(img)
    d.polygon([(10, 2), (17, 13), (10, 22), (3, 13)], fill=shade(color, 0.7), outline=OUTLINE)
    d.polygon([(10, 6), (14, 13), (10, 18), (6, 13)], fill=color)
    d.point((10, 12), fill=WHITE)
    return img


def debuff(color):
    img = canvas(32, 32)
    d = ImageDraw.Draw(img)
    d.rectangle([2, 2, 29, 29], fill=shade(color, 0.35), outline=OUTLINE)
    d.polygon([(16, 5), (26, 16), (16, 27), (6, 16)], outline=color)
    d.rectangle([13, 13, 18, 18], fill=color)
    return img


def seal_sigil():
    img = canvas(30, 30)
    d = ImageDraw.Draw(img)
    c = (150, 110, 230, 255)
    d.rectangle([3, 3, 26, 26], fill=shade(c, 0.4), outline=OUTLINE)
    d.polygon([(15, 5), (24, 10), (24, 20), (15, 25), (6, 20), (6, 10)], outline=c)
    d.polygon([(15, 9), (20, 12), (20, 18), (15, 21), (10, 18), (10, 12)], fill=c)
    d.line([(15, 2), (15, 27)], fill=WHITE)
    return img


def main():
    save(bell_item(), BELL_DIR + "SummonBellItem.png")
    save(bell_tile(), BELL_DIR + "SummonBellTile.png")
    for name, color in PILLARS.items():
        save(sigil(color), PILLAR_DIR + f"Pillar{name}Sigil.png")
        save(ember(color), PILLAR_DIR + f"Ember{name}.png")
    save(debuff(PILLARS["Stardust"]), PILLAR_DIR + "PillarResonanceDebuff.png")
    save(seal_sigil(), SEAL_DIR + "SkySealSigil.png")
    save(debuff((150, 110, 230, 255)), SEAL_DIR + "SkySealDebuff.png")
    print("wrote", len(made), "files")


if __name__ == "__main__":
    main()
