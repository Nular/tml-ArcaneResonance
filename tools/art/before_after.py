"""Before/after collage of every mod texture, plus the code-tinted crystal sprites in sample aspect colours.

Run from the repo root after tools/art/sprites.py:  python tools/art/before_after.py
Before images come from tools/art/before/ (copies of the placeholder textures). Output: docs/art/preview/before-after.png
"""
from pathlib import Path
from PIL import Image, ImageDraw

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
Z = 4
BG = (40, 34, 30, 255)
TINTS = [(255, 120, 50), (120, 200, 255), (150, 230, 110), (200, 120, 255)]


def tint(im, c):
    out = im.copy(); px = out.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]
            px[x, y] = (r * c[0] // 255, g * c[1] // 255, b * c[2] // 255, a)
    return out


def main():
    after = sorted(ROOT.glob("Content/**/*.png"))
    pairs = [(p.stem, Image.open(HERE / "before" / p.name).convert("RGBA"), Image.open(p).convert("RGBA")) for p in after]
    cw = max(max(b.width, a.width) for _, b, a in pairs) * Z
    rh = max(max(b.height, a.height) for _, b, a in pairs) * Z + 26
    cols = 3
    rows = (len(pairs) + cols - 1) // cols
    cellw = cw * 2 + 30
    crys = [Image.open(ROOT / "Content/Alchemy/ArcaneCrystal.png").convert("RGBA"),
            Image.open(ROOT / "Content/Alchemy/CrystalClusterTile.png").convert("RGBA")]
    th = max(c.height for c in crys) * Z + 24
    ib, ia = Image.open(HERE / "before/icon.png").convert("RGBA"), Image.open(ROOT / "icon.png").convert("RGBA")
    W, H = cellw * cols, rh * rows + th + 20 + ia.height * 2 + 30
    s = Image.new("RGBA", (W, H), BG); d = ImageDraw.Draw(s)
    for k, (n, b, a) in enumerate(pairs):
        x0, y0 = (k % cols) * cellw, (k // cols) * rh
        for j, im in enumerate((b, a)):
            big = im.resize((im.width * Z, im.height * Z), Image.NEAREST)
            s.alpha_composite(big, (x0 + 10 + j * (cw + 10), y0 + 18))
        d.text((x0 + 10, y0 + 4), f"{n}   before | after", fill=(230, 230, 230, 255))
    y = rows * rh + 10
    d.text((10, y), "tinted in game by aspect colour (Item.color / tile tint):", fill=(230, 230, 230, 255))
    x = 10
    for c in TINTS:
        for im in crys:
            t = tint(im, c)
            s.alpha_composite(t.resize((t.width * Z, t.height * Z), Image.NEAREST), (x, y + 16))
            x += im.width * Z + 10
        x += 16
    y += th + 6
    d.text((10, y), "icon.png   before | after (2x)", fill=(230, 230, 230, 255))
    s.alpha_composite(ib.resize((160, 160), Image.NEAREST), (10, y + 14))
    s.alpha_composite(ia.resize((160, 160), Image.NEAREST), (190, y + 14))
    out = ROOT / "docs/art/preview/before-after.png"
    out.parent.mkdir(parents=True, exist_ok=True)
    s.save(out)
    print("wrote", out.relative_to(ROOT), s.size)


if __name__ == "__main__":
    main()
