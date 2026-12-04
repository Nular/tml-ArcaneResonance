"""M5 art: working view and final comparison sheet.

  python tools/art/m5_view.py work Name [Name ...] [--ref Vanilla_Name ...]   -> docs/art/m5/_work.png (8x old/new + 1x/2x on sky and night)
  python tools/art/m5_view.py full                                           -> docs/art/preview/m5-full.png (every replaced and staged image)
Old images are kept in docs/art/m5/old/ (copied from git before the first redraw).
"""
import sys
from pathlib import Path
from PIL import Image, ImageDraw

sys.path.insert(0, str(Path(__file__).resolve().parent))
from pxlib import ROOT  # noqa: E402

OLD = ROOT / "docs/art/m5/old"
NEW = ROOT / "docs/art/m5/new"
REFS = ROOT / "tools/art/refs"
SKY, NIGHT = (118, 160, 222, 255), (14, 16, 32, 255)


def load(p):
    return Image.open(p).convert("RGBA")


def z(im, k):
    return im.resize((im.width * k, im.height * k), Image.NEAREST)


def band(items, k, bg, wrap, label=None):
    """items: list of (label, image) laid out left to right on one background at zoom k."""
    pad = 8
    h = max(i.height for _, i in items) * k + 2 * pad + 12
    w = sum(i.width * k + pad for _, i in items) + pad
    s = Image.new("RGBA", (max(w, wrap), h), bg); d = ImageDraw.Draw(s)
    x = pad
    for n, i in items:
        s.alpha_composite(z(i, k), (x, h - pad - i.height * k))
        if label:
            d.text((x, 1), n[:max(3, (i.width * k + pad) // 6)], fill=(255, 255, 255, 255) if bg == NIGHT else (0, 0, 0, 255))
        x += i.width * k + pad
    return s


def stack(parts):
    W = max(p.width for p in parts); H = sum(p.height for p in parts)
    s = Image.new("RGBA", (W, H), (0, 0, 0, 255)); y = 0
    for p in parts:
        s.alpha_composite(p, (0, y)); y += p.height
    return s


def work(names, refs):
    items = []
    for n in names:
        items.append((n + " old", load(OLD / f"{n}.png")) if (OLD / f"{n}.png").exists() else None)
        items.append((n + " NEW", load(NEW / f"{n}.png")))
    items = [i for i in items if i]
    rs = [(r, load(REFS / f"{r}.png")) for r in refs]
    both = items + rs
    parts = [band(items, 8, SKY, 1000, True), band(both, 2, SKY, 1000, True), band(both, 1, SKY, 1000), band(both, 2, NIGHT, 1000), band(both, 1, NIGHT, 1000)]
    stack(parts).save(ROOT / "docs/art/m5/_work.png")


VANILLA = ["Frozen", "Wire_Cutter", "Magic_Mirror", "Nebula_Blaze", "Nebula_Fragment", "Heartreach"]


def full():
    names = sorted(p.stem for p in NEW.glob("*.png"))
    groups = []   # (label, [images]) : old and new of one name side by side
    for n in names:
        o = OLD / f"{n}.png"
        groups.append((n, ([load(o)] if o.exists() else []) + [load(NEW / f"{n}.png")]))
    groups.append(("vanilla (not ours)", [load(REFS / f"{r}.png") for r in VANILLA if (REFS / f"{r}.png").exists()]))
    rows = []
    for k in (2, 1):
        for bg in (SKY, NIGHT):
            pad = 8
            wrap = 2300
            lines, cur, w = [], [], pad
            for lab, ims in groups:
                gw = sum(i.width * k + pad for i in ims) + pad * 5
                if cur and w + gw > wrap:
                    lines.append(cur); cur, w = [], pad
                cur.append((lab, ims)); w += gw
            lines.append(cur)
            for ln in lines:
                h = max(i.height for _, ims in ln for i in ims) * k + 2 * pad + 14
                s = Image.new("RGBA", (wrap, h), bg); d = ImageDraw.Draw(s)
                x = pad
                for lab, ims in ln:
                    gx = x
                    for i in ims:
                        s.alpha_composite(z(i, k), (x, h - pad - i.height * k)); x += i.width * k + pad
                    if k == 2:
                        d.text((gx, 1), lab, fill=(255, 255, 255, 255) if bg == NIGHT else (0, 0, 0, 255))
                    x += pad
                rows.append(s)
    out = ROOT / "docs/art/preview/m5-full.png"
    stack(rows).save(out)
    print(out)

if __name__ == "__main__":
    a = sys.argv[1:]
    if a[0] == "full":
        full()
    else:
        refs = a[a.index("--ref") + 1:] if "--ref" in a else []
        names = [x for x in a[1:a.index("--ref")] if True] if "--ref" in a else a[1:]
        work(names, refs)
