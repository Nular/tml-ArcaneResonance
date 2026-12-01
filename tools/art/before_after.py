"""Before/after collage of one art round, plus the code-tinted sprites in sample aspect colours.

Run from the repo root after tools/art/sprites*.py:
  python tools/art/before_after.py      round 1 (M1-3): tools/art/before/  -> docs/art/preview/before-after.png
  python tools/art/before_after.py 2    round 2 (M1-6): tools/art/before2/ -> docs/art/preview/before-after-2.png
  python tools/art/before_after.py 3    round 3 (M1-7): tools/art/before3/ -> docs/art/preview/before-after-3.png
The before folders hold copies of the placeholder textures; only textures with a before copy are shown.
"""
import sys
from pathlib import Path
from PIL import Image, ImageDraw

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
Z = 4
BG = (40, 34, 30, 255)
TINTS = [(255, 120, 50), (120, 200, 255), (150, 230, 110), (200, 120, 255)]
ROUNDS = {
    "1": ("before", "before-after.png", ["Content/Alchemy/ArcaneCrystal.png", "Content/Alchemy/CrystalClusterTile.png"], True),
    "2": ("before2", "before-after-2.png", ["Content/Glyphs/GlyphBoltProj.png", "Content/Research/HexCell.png"], False),
    "3": ("before3", "before-after-3.png", [], False),
    "m2-1": ("before4", "before-after-m2-1.png", [], False),
}


def tint(im, c):
    out = im.copy(); px = out.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]
            px[x, y] = (r * c[0] // 255, g * c[1] // 255, b * c[2] // 255, a)
    return out


def main(rnd):
    bdir, outname, tinted, with_icon = ROUNDS[rnd]
    before = HERE / bdir
    after = sorted(p for p in ROOT.glob("Content/**/*.png") if (before / p.name).exists())
    pairs = [(p.stem, Image.open(before / p.name).convert("RGBA"), Image.open(p).convert("RGBA")) for p in after]
    cw = max(max(b.width, a.width) for _, b, a in pairs) * Z
    rh = max(max(b.height, a.height) for _, b, a in pairs) * Z + 26
    cols = 3
    rows = (len(pairs) + cols - 1) // cols
    cellw = cw * 2 + 30
    crys = [Image.open(ROOT / t).convert("RGBA") for t in tinted]
    th = max(c.height for c in crys) * Z + 24 if crys else 0
    ih = 0
    if with_icon:
        ib, ia = Image.open(before / "icon.png").convert("RGBA"), Image.open(ROOT / "icon.png").convert("RGBA")
        ih = ia.height * 2 + 30
    W = max(cellw * cols, len(TINTS) * (sum(c.width * Z + 10 for c in crys) + 16) + 20)
    H = rh * rows + th + 20 + ih
    s = Image.new("RGBA", (W, H), BG); d = ImageDraw.Draw(s)
    for k, (n, b, a) in enumerate(pairs):
        x0, y0 = (k % cols) * cellw, (k // cols) * rh
        for j, im in enumerate((b, a)):
            big = im.resize((im.width * Z, im.height * Z), Image.NEAREST)
            s.alpha_composite(big, (x0 + 10 + j * (cw + 10), y0 + 18))
        d.text((x0 + 10, y0 + 4), f"{n}   before | after", fill=(230, 230, 230, 255))
    y = rows * rh + 10
    if crys:
        d.text((10, y), "tinted in game by code (" + ", ".join(Path(t).stem for t in tinted) + "):", fill=(230, 230, 230, 255))
    x = 10
    for c in TINTS:
        for im in crys:
            t = tint(im, c)
            s.alpha_composite(t.resize((t.width * Z, t.height * Z), Image.NEAREST), (x, y + 16))
            x += im.width * Z + 10
        x += 16
    if with_icon:
        y += th + 6
        d.text((10, y), "icon.png   before | after (2x)", fill=(230, 230, 230, 255))
        s.alpha_composite(ib.resize((160, 160), Image.NEAREST), (10, y + 14))
        s.alpha_composite(ia.resize((160, 160), Image.NEAREST), (190, y + 14))
    out = ROOT / "docs/art/preview" / outname
    out.parent.mkdir(parents=True, exist_ok=True)
    s.save(out)
    print("wrote", out.relative_to(ROOT), s.size)


if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else "1")
