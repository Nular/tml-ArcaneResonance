"""Measure vanilla reference sprites: colour count, art-pixel grid (2x2), outline colours, and a zoomed contact sheet.

Run from the repo root:  python tools/art/analyze_refs.py [dir]
"""
import sys
from pathlib import Path
from PIL import Image

HERE = Path(__file__).resolve().parent


def grid2(im):
    """Share of 2x2 blocks (aligned at 0 or 1) that are one colour."""
    px = im.load(); w, h = im.size; best = 0
    for ox in (0, 1):
        for oy in (0, 1):
            tot = ok = 0
            for y in range(oy, h - 1, 2):
                for x in range(ox, w - 1, 2):
                    b = {px[x, y], px[x + 1, y], px[x, y + 1], px[x + 1, y + 1]}
                    if any(c[3] for c in b):
                        tot += 1; ok += len(b) == 1
            if tot:
                best = max(best, ok / tot)
    return best


def outline(im):
    px = im.load(); w, h = im.size; cols = {}
    for y in range(h):
        for x in range(w):
            if px[x, y][3] == 0:
                continue
            edge = any(not (0 <= x + dx < w and 0 <= y + dy < h) or px[x + dx, y + dy][3] == 0
                       for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))
            if edge:
                cols[px[x, y][:3]] = cols.get(px[x, y][:3], 0) + 1
    return sorted(cols.items(), key=lambda kv: -kv[1])[:4]


def sheet(files, out, zoom=6, bg=(60, 70, 90)):
    ims = [Image.open(f).convert("RGBA") for f in files]
    cw = max(i.width for i in ims) * zoom + 12
    ch = max(i.height for i in ims) * zoom + 12
    cols = min(6, len(ims)); rows = (len(ims) + cols - 1) // cols
    s = Image.new("RGBA", (cw * cols, ch * rows), bg + (255,))
    for k, i in enumerate(ims):
        big = i.resize((i.width * zoom, i.height * zoom), Image.NEAREST)
        s.alpha_composite(big, ((k % cols) * cw + 6, (k // cols) * ch + 6))
    s.save(out)


def main():
    d = Path(sys.argv[1]) if len(sys.argv) > 1 else HERE / "refs"
    files = sorted(d.glob("*.png"))
    for f in files:
        im = Image.open(f).convert("RGBA")
        n = len({c for c in im.getdata() if c[3]})
        print(f"{f.stem:22s} {im.size} colours={n:3d} grid2={grid2(im):.2f} outline={outline(im)}")
    sheet(files, HERE / "refs_sheet.png")


if __name__ == "__main__":
    main()
