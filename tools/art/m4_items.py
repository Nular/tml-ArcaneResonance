"""M4 art, set 'items': 星核晶 (+ zone mask), 以太晶配色帧, 贤者之釜 (item/tile), 药剂, 节点, 饰品. Writes docs/art/m4/."""
import math
from PIL import Image
import m4_lib as L
from m4_lib import pal, A, I, record, up, hx, outline, pad, blank, put, rows_of, poly

GREY = "1=34343c 2=6c6c78 3=a0a0ac 4=d0d0da 5=f4f4fa 6=ffffff"


# =============================================================================================== 星核晶 (grey, code tints 3 zones)
def star_core():
    """Double-pointed crystal with three vertical faces: left = zone A, centre = zone B, right = zone C.
    Grey ramp only (pixel-guide rule 11) so code can tint each face with one aspect colour. Returns (item, zone-mask)."""
    W, H = 11, 16
    outer = poly(W, H, [(5.5, 0.1), (10.8, 5.6), (10.8, 10.4), (5.5, 15.9), (0.2, 10.4), (0.2, 5.6)])
    g = blank(W, H); z = blank(W, H)
    for y in range(H):
        for x in range(W):
            if outer[y][x]:
                z[y][x] = "A" if x < 4 else ("B" if x < 7 else "C")
    for y in range(H):
        for x in range(W):
            k = z[y][x]
            if k == "A":
                g[y][x] = "5" if y < 4 else "4" if y < 9 else "3"
            elif k == "B":
                g[y][x] = "6" if y < 4 else "5" if y < 9 else "4" if y < 12 else "3"
            elif k == "C":
                g[y][x] = "3" if y < 4 else "2" if y < 10 else "1"
    for y in range(H):                          # lit seam between A and B, shaded seam between B and C
        for x in range(1, W):
            if z[y][x] == "B" and z[y][x - 1] == "A":
                g[y][x] = "5" if y < 10 else "4"
            if z[y][x] == "C" and z[y][x - 1] == "B":
                g[y][x] = "3" if y < 10 else "2"
    g[6][4] = "6"; g[7][4] = "6"; g[5][4] = "6"      # the one bright glint, upper left of the centre face
    for x in range(W):                          # girdle line where the tip facets meet the column
        if z[5][x] != ".":
            g[5][x] = {"A": "5", "B": "6", "C": "3"}[z[5][x]]
    p = pal(GREY)
    body = outline(pad(A(rows_of(g), p, "starcore"), 1, 1, 1, 1), p["1"])
    spark = A([".6.", "666", ".6."], p, "spark")
    img = Image.new("RGBA", (body.width + 3, body.height + 1), (0, 0, 0, 0))
    img.alpha_composite(body, (0, 1))
    img.alpha_composite(spark, (body.width - 1, 0))
    zp = {"A": (255, 0, 0, 255), "B": (0, 255, 0, 255), "C": (0, 0, 255, 255)}
    zm = Image.new("RGBA", (W, H), (0, 0, 0, 0)); zpx = zm.load()
    for y in range(H):
        for x in range(W):
            if z[y][x] != ".":
                zpx[x, y] = zp[z[y][x]]
    zm = outline(pad(zm, 1, 1, 1, 1), (255, 255, 255, 255))
    zimg = Image.new("RGBA", img.size, (0, 0, 0, 0)); zimg.alpha_composite(zm, (0, 1))
    return up(img), up(zimg)

# =============================================================================================== 贤者之釜 (rubedo pot: deep crimson body, gold rim and belt, glowing gold liquid)
CAULDRON_PAL = pal("K=2c0610 c=5a1020 C=962030 R=c8404a h=ff8890 "
                   "O=3d2114 b=7a4520 B=b0702c g=e0aa48 y=ffe08a "
                   "e=e05a1e E=ff9a3a j=ffd27a L=fff0b0 w=ffffff "
                   "u=3c9cf0 d=b57f4c a=9cd8c0")
HANDLE_L = [".OO", "OgO", "Oy.", "OgO", ".OO"]
HANDLE_R = ["OO.", "OgO", ".bO", "OgO", "OO."]


def _ell(x, y, cx, cy, rx, ry):
    return ((x + 0.5 - cx) / rx) ** 2 + ((y + 0.5 - cy) / ry) ** 2


def cauldron_art(W, H, cx, rim_cy, rx, ry, profile, leg_dx, handle_y, belt, frame=0, gems=True, hl=()):
    """Generic rubedo pot on a W x H art canvas. profile: {row: half-width} for the body rows."""
    g = blank(W, H)
    rows = sorted(profile)
    y0, y1 = rows[0], rows[-1]
    for y in range(y0, y1 + 1):
        hw = profile[y]
        for x in range(W):
            d = (x + 0.5 - cx) / hw
            if abs(d) > 1.0:
                continue
            if abs(d) > 0.84 or y == y1:
                g[y][x] = "K"
            else:
                s = "R" if d < -0.45 else "C" if d < 0.15 else "c"
                if d < -0.62 and y < y0 + 4:
                    s = "h" if d < -0.7 else "R"
                if y >= y1 - 2 and s == "R":
                    s = "C"
                if y >= y1 - 1:
                    s = "c" if s == "C" else s
                g[y][x] = s
    for (x, y) in hl:
        if g[y][x] in "RCh":
            g[y][x] = "h"
    for dx in (-leg_dx, leg_dx):                       # legs
        lx = int(round(cx + dx - 1.5))
        for y in range(y1, H):
            g[y][lx] = "O"; g[y][lx + 1] = "b" if y < H - 1 else "O"; g[y][lx + 2] = "O"
    fx = int(cx - 0.5)
    for y in range(y1 + 1, min(H, y1 + 2)):           # centre foot
        g[y][fx - 1] = "O"; g[y][fx] = "b"; g[y][fx + 1] = "O"
    by0, by1 = belt                                    # gold belt
    for y in range(by0, by1 + 1):
        hw = profile[y]
        for x in range(W):
            d = (x + 0.5 - cx) / hw
            if abs(d) > 1.0:
                continue
            if abs(d) > 0.84:
                g[y][x] = "O"
            elif y == by0:
                g[y][x] = "y" if d < -0.1 else "g"
            elif y == by1:
                g[y][x] = "B"
            else:
                g[y][x] = "b"
    if gems and by1 - by0 >= 2:
        mid = by0 + 1
        step = 3
        for i, k in enumerate(["E", "u", "w", "a", "d"]):   # fire, water, ether(centre), air, earth
            g[mid][int(cx - 0.5) + (i - 2) * step] = k
    hx0 = int(cx - profile[handle_y + 2] - 0.5)         # handles
    put(g, HANDLE_L, hx0 - 1, handle_y)
    hx1 = int(cx + profile[handle_y + 2] - 0.5)
    put(g, HANDLE_R, hx1 - 1, handle_y)
    for y in range(H):                                  # rim ring and liquid
        for x in range(W):
            e = _ell(x, y, cx, rim_cy, rx, ry)
            if e <= 1.0:
                if _ell(x, y, cx, rim_cy + 0.35, rx * 0.8, ry * 0.62) > 1.0:
                    d = x + 0.5 - cx
                    g[y][x] = "O" if e > 0.88 else ("y" if d < -rx * 0.3 else "g" if d < rx * 0.35 else "B")
                else:
                    t = _ell(x, y, cx - 1, rim_cy, rx * 0.7, ry * 0.7)
                    g[y][x] = "L" if t < 0.3 else "j" if t < 0.75 else "E" if t < 1.05 else "e"
    spots = [[(-3, 0), (2, -1)], [(-1, -1), (3, 0)], [(1, 0), (-4, 0)], [(0, -1), (-2, 0)]][frame % 4]
    for dx, dy in spots:
        x, y = int(cx) + dx, int(round(rim_cy - 0.5)) + dy
        if 0 <= y < H and g[y][x] in "LjE":
            g[y][x] = "w"
    return rows_of(g)


TILE_PROFILE = {3: 7.8, 4: 9.0, 5: 9.7, 6: 10.1, 7: 10.2, 8: 10.0, 9: 9.5, 10: 8.5, 11: 7.2, 12: 5.8, 13: 4.2}


def cauldron_tile_frame(frame):
    return A(cauldron_art(24, 16, 12.0, 2.0, 9.4, 1.9, TILE_PROFILE, 5.5, 5, (7, 9), frame, hl=((4, 5), (4, 6), (5, 5))), CAULDRON_PAL, "cauldron")


ITEM_PROFILE = {3: 6.4, 4: 7.4, 5: 7.8, 6: 7.8, 7: 7.2, 8: 6.2, 9: 4.8, 10: 3.4}


def cauldron_item():
    return up(A(cauldron_art(19, 14, 9.5, 1.8, 7.4, 1.8, ITEM_PROFILE, 3.8, 4, (6, 7), 0, gems=False, hl=((3, 4), (3, 5))), CAULDRON_PAL, "cauldron_item"))

if __name__ == "__main__":
    a, b = star_core()
    a.save(r"C:\Users\yuanu\.kiro\crew\scratch\m4art\sc.png"); print(a.size)
