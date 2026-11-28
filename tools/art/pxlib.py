"""Tiny pixel-art helper for ArcaneResonance textures.

Sprites are hand-placed character grids at ART-pixel resolution; render() scales them by 2 so one art pixel is
2x2 texture pixels, the way vanilla Terraria items and tiles are drawn. Alpha is only 0 or 255.
"""
from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
SCALE = 2


def hx(s):
    s = s.lstrip("#")
    return (int(s[0:2], 16), int(s[2:4], 16), int(s[4:6], 16), 255)


# ---- shared palette (dark -> bright). One outline colour per material, never pure black. ----
PAL = {
    # brass / Order gold
    "O": "3d2114", "b": "7a4520", "B": "b0702c", "g": "e0aa48", "y": "ffe08a",
    # glass / crystal, cool cyan
    "o": "1e2654", "D": "3a4f96", "d": "4a6cb0", "m": "6fa0dc", "l": "a8d8f4", "h": "def4ff", "w": "ffffff",
    # spectrum glints
    "r": "f0607a", "Y": "fad25a", "c": "6ee6c8",
    # wood
    "K": "3b2416", "n": "6b4428", "N": "8f5e36", "t": "b57f4c", "T": "d6a46c",
    # stone, cool violet grey
    "S": "262236", "s": "4a4560", "q": "6e6888", "Q": "9690ae", "u": "c4c0d6",
    # arcane violet
    "V": "2a1240", "v": "5a2a8c", "p": "8a4ad0", "P": "c08af0", "i": "ecd2ff",
    # fire / ember
    "F": "4a0e0a", "f": "a02818", "e": "e05a1e", "E": "ff9a3a", "j": "ffd27a",
    # leaf
    "G": "123a1c", "k": "2a6a2c", "L": "4aa03a", "x": "8ad25a",
    # grey ramp for code-tinted sprites (Item.color / tile tint multiplies these)
    "1": "34343c", "2": "6c6c78", "3": "a0a0ac", "4": "d0d0da", "5": "f4f4fa", "6": "ffffff",
    # paper / parchment
    "a": "7a6448", "A": "c8b48a", "z": "f2e6c4",
    # red (eye, warnings)
    "R": "c02838", "M": "5a0c18",
}
PAL = {k: hx(v) for k, v in PAL.items()}


def grid(rows, w=None, h=None, name="?"):
    rows = [r for r in rows]
    ww = w or max(len(r) for r in rows)
    for i, r in enumerate(rows):
        if len(r) != ww:
            raise ValueError(f"{name}: row {i} has {len(r)} chars, want {ww}: '{r}'")
    if h and len(rows) != h:
        raise ValueError(f"{name}: {len(rows)} rows, want {h}")
    return rows


def art(rows, pal=None, name="?"):
    """Character grid -> RGBA image at art resolution."""
    pal = pal or PAL
    rows = grid(rows, name=name)
    im = Image.new("RGBA", (len(rows[0]), len(rows)), (0, 0, 0, 0))
    px = im.load()
    for y, r in enumerate(rows):
        for x, ch in enumerate(r):
            if ch in ". ":
                continue
            if ch not in pal:
                raise ValueError(f"{name}: unknown colour '{ch}' at {x},{y}")
            px[x, y] = pal[ch]
    return im


def up(im, s=SCALE):
    return im.resize((im.width * s, im.height * s), Image.NEAREST)


def tile_sheet(body, cols, rows, frame=8):
    """Cut an art-res multi-tile drawing into a vanilla tile sheet: 16 px frames with 2 px padding (art 8 + 1)."""
    sheet = Image.new("RGBA", (cols * (frame + 1), rows * (frame + 1)), (0, 0, 0, 0))
    for c in range(cols):
        for r in range(rows):
            sheet.paste(body.crop((c * frame, r * frame, c * frame + frame, r * frame + frame)), (c * (frame + 1), r * (frame + 1)))
    return sheet


def strip(frames):
    """Several art-res 8x8 frames side by side with 1 art px padding."""
    w = sum(f.width + 1 for f in frames)
    h = max(f.height for f in frames) + 1
    s = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    x = 0
    for f in frames:
        s.paste(f, (x, 0)); x += f.width + 1
    return s


def fit(im, w, h):
    """Pad/crop a texture to exactly w x h (texture px), keeping it bottom-centred."""
    if im.size == (w, h):
        return im
    out = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    out.paste(im, ((w - im.width) // 2, h - im.height))
    return out


def save(im, rel, size):
    p = ROOT / rel
    if im.size != tuple(size):
        raise ValueError(f"{rel}: size {im.size} != required {size}")
    p.parent.mkdir(parents=True, exist_ok=True)
    im.save(p)
    print("wrote", rel, im.size)


def check(im, name):
    """Lint: binary alpha, 2x2 grid, colour count, no pure black outline."""
    px = im.load(); w, h = im.size
    alpha = {px[x, y][3] for y in range(h) for x in range(w)}
    cols = {px[x, y] for y in range(h) for x in range(w) if px[x, y][3]}
    bad_grid = sum(1 for y in range(0, h - 1, 2) for x in range(0, w - 1, 2)
                   if len({px[x, y], px[x + 1, y], px[x, y + 1], px[x + 1, y + 1]}) > 1)
    black = sum(1 for c in cols if c[:3] == (0, 0, 0))
    ok = alpha <= {0, 255} and bad_grid == 0
    print(f"  check {name}: colours={len(cols)} alpha={sorted(alpha)} grid_breaks={bad_grid} pure_black={black} {'OK' if ok else 'FAIL'}")
    return ok
