"""Side-by-side zoomed comparison: our textures next to vanilla references, on day / cave / night backgrounds.

Run from the repo root:  python tools/art/compare.py OUT.png ours1.png [ours2.png ...] -- ref1.png [ref2.png ...]
Also shows each sprite at 1x so it can be judged at game size.
"""
import sys
from pathlib import Path
from PIL import Image, ImageDraw

BGS = [(118, 160, 222), (40, 34, 30), (14, 16, 32)]  # sky, cave, night


def make(out, ours, refs, zoom=5):
    ims = [(Path(f).stem, Image.open(f).convert("RGBA")) for f in ours + refs]
    cw = max(i.width for _, i in ims) * zoom + 16
    ch = max(i.height for _, i in ims) * zoom + 16
    one = max(i.height for _, i in ims) + 8
    W = cw * len(ims); H = (ch + one) * len(BGS) + 14
    s = Image.new("RGBA", (W, H), (0, 0, 0, 255))
    d = ImageDraw.Draw(s)
    for r, bg in enumerate(BGS):
        y0 = r * (ch + one)
        d.rectangle([0, y0, W, y0 + ch + one], fill=bg + (255,))
        for k, (_, i) in enumerate(ims):
            x0 = k * cw
            big = i.resize((i.width * zoom, i.height * zoom), Image.NEAREST)
            s.alpha_composite(big, (x0 + (cw - big.width) // 2, y0 + ch - 8 - big.height))
            s.alpha_composite(i, (x0 + (cw - i.width) // 2, y0 + ch + 2))
    for k, (n, _) in enumerate(ims):
        d.text((k * cw + 4, H - 13), ("* " if k < len(ours) else "") + n[:18], fill=(255, 255, 255, 255))
    s.save(out)
    print("wrote", out, s.size)


if __name__ == "__main__":
    a = sys.argv[2:]
    cut = a.index("--") if "--" in a else len(a)
    make(sys.argv[1], a[:cut], a[cut + 1:])
