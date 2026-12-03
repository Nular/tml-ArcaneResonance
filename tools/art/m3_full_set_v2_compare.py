"""Build docs/art/preview/m3-full-v2.png: old (commit dead9c5) vs new, only for the 5 categories the
user asked to redo this round (晶构, 腐, 合成树底图, 8 档装订书, 阶 4 晶体). Does not touch Content/,
does not build, does not commit. Run after tools/art/m3_full_set.py has already regenerated the new
files under docs/art/m3/.

Run from repo root:  python tools/art/m3_full_set_v2_compare.py
"""
import io
import subprocess
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "docs/art/m3"
OLD_COMMIT = "dead9c5"
BG = (40, 34, 30, 255)


def old(rel):
    data = subprocess.run(["git", "show", f"{OLD_COMMIT}:docs/art/m3/{rel}"], cwd=ROOT,
                           capture_output=True, check=True).stdout
    return Image.open(io.BytesIO(data)).convert("RGBA")


def new(rel):
    return Image.open(OUT / rel).convert("RGBA")


def font(size):
    return ImageFont.truetype(str(Path("C:/Windows/Fonts/NotoSansSC-VF.ttf")), size)


def pair_row(items, z, cw, ch, f_label):
    """items: list of (label, old_img, new_img). Draws old then new side by side per item."""
    im = Image.new("RGBA", (cw * len(items), ch), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    for i, (label, oi, ni) in enumerate(items):
        x0 = i * cw
        d.text((x0 + 4, 2), label, font=f_label, fill=(235, 230, 215, 255))
        for j, im2 in enumerate((oi, ni)):
            big = im2.resize((im2.width * z, im2.height * z), Image.NEAREST)
            x = x0 + 6 + j * (cw // 2)
            y = ch - big.height - 4
            im.alpha_composite(big, (x, y))
        d.text((x0 + 6, ch - 14), "旧", font=f_label, fill=(180, 150, 150, 255))
        d.text((x0 + 6 + cw // 2, ch - 14), "新", font=f_label, fill=(150, 200, 170, 255))
    return im


def main():
    f_label, f_small, f_head = font(12), font(12), font(16)

    aspect_items = [
        ("晶构", old("Aspects/Aspect_Crystalline.png"), new("Aspects/Aspect_Crystalline.png")),
        ("腐", old("Aspects/Aspect_Decay.png"), new("Aspects/Aspect_Decay.png")),
    ]
    book_keys = [
        (1, "Lead", "铅阶"), (2, "Tin", "锡阶"), (3, "Iron", "铁阶"), (4, "Copper", "铜阶"),
        (5, "Mercury", "汞阶"), (6, "Silver", "银阶"), (7, "Gold", "金阶"), (8, "Quintessence", "精粹阶"),
    ]
    book_items = [
        (cn, old(f"Binding/GlyphBook_T{t}_{name}.png"), new(f"Binding/GlyphBook_T{t}_{name}.png"))
        for t, name, cn in book_keys
    ]
    tier4_items = [("阶4晶体", old("Tier4/ArcaneCrystal_Tier4.png"), new("Tier4/ArcaneCrystal_Tier4.png"))]

    tree_old = old("CodexTree/SynthesisTreePage.png")
    tree_new = new("CodexTree/SynthesisTreePage.png")

    rows_spec = [
        ("魔素图标：晶构、腐  (旧 | 新, 1x / 4x)", aspect_items, 110, 80, 280, 220),
        ("装订书 8 档  (旧 | 新, 1x / 4x)", book_items, 90, 60, 220, 180),
        ("阶 4 晶体  (旧 | 新, 1x / 4x)", tier4_items, 160, 70, 280, 220),
    ]
    rows_imgs = [(title, pair_row(items, 1, cw1, ch1, f_label), pair_row(items, 4, cw4, ch4, f_label))
                 for title, items, cw1, ch1, cw4, ch4 in rows_spec]

    tree_w = tree_old.width + tree_new.width + 40
    tree_h = max(tree_old.height, tree_new.height) + 30

    W = max(max(r1.width, r2.width) for _, r1, r2 in rows_imgs)
    W = max(W, tree_w) + 20
    gap = 26
    H = 34
    for _, r1, r2 in rows_imgs:
        H += 18 + r1.height + 10 + r2.height + gap
    H += 18 + tree_h + 20

    sheet = Image.new("RGBA", (W, H), BG)
    d = ImageDraw.Draw(sheet)
    y = 8
    d.text((10, y), "M3 美术返修对比 v2（旧=commit dead9c5，新=本轮）", font=f_head, fill=(245, 240, 225, 255))
    y += 28
    for title, r1, r2 in rows_imgs:
        d.text((10, y), title, font=f_small, fill=(200, 195, 180, 255))
        y += 18
        sheet.alpha_composite(r1, (10, y)); y += r1.height + 10
        sheet.alpha_composite(r2, (10, y)); y += r2.height + gap
    d.text((10, y), "图录合成树页底图  (旧 | 新, 原大)", font=f_small, fill=(200, 195, 180, 255))
    y += 20
    d.text((10, y), "旧", font=f_label, fill=(180, 150, 150, 255))
    d.text((tree_old.width + 30, y), "新", font=f_label, fill=(150, 200, 170, 255))
    y += 14
    sheet.alpha_composite(tree_old, (10, y))
    sheet.alpha_composite(tree_new, (tree_old.width + 30, y))

    out = ROOT / "docs/art/preview/m3-full-v2.png"
    sheet.save(out)
    print("wrote", out.relative_to(ROOT), sheet.size)


if __name__ == "__main__":
    main()
