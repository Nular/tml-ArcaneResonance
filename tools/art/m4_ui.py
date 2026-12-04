"""M4 art, set 'ui': insight icons, hallucination silhouettes, flowing rune strip, aether aspect frame, codex pillar page,
glyph rune sheet (11 frames), ultimate / forbidden glyph FX textures, FX reference sheet. Writes docs/art/m4/."""
import math
import random
from PIL import Image, ImageDraw
import m4_lib as L
from m4_lib import pal, A, I, up, hx, outline, pad, blank, put, rows_of, poly


# =============================================================================================== 洞见眼形图标 (3 states, 12x8 art each)
EYE_PAL = {
    "lo": pal("o=2a1240 W=c8b8dc L=6a5a88 i=8a7aa8 I=a89ac8 P=2a1240 h=ecd2ff"),                    # 闻: heavy lid, dim
    "mid": pal("o=2a1240 W=ecd2ff i=8a4ad0 I=c08af0 P=1a0830 g=ffd27a h=ffffff"),           # 见: open, violet iris
    "hi": pal("o=4a0e0a W=ffe0d8 i=c02838 I=f0607a P=2a0610 g=ffd27a y=ffe08a h=ffffff"),   # 溢: red iris, gold slit
}
EYE_ROWS = {
    "lo": ["............",
           "...oooooo...",
           ".ooLLLLLLoo.",
           "oLLLLLLLLLLo",
           "oWWiiiiiiWWo",
           ".ooWiPPiWoo.",
           "...oooooo...",
           "............"],
    "mid": ["............",
            "...oooooo...",
            ".ooWWWWWWoo.",
            "oWWiIIiiiWWo",
            "oWiiIPPiiiWo",
            ".ooWiPPiWoo.",
            "...oooooo...",
            "............"],
    "hi": ["y....yy....y",
           ".y.oooooo.y.",
           ".ooWWgWWWoo.",
           "oWWiiIIiiWWo",
           "oWiIIgPgIiWo",
           ".ooWiiPiWoo.",
           "...oooooo...",
           "y....yy....y"],
}


EYE2 = {
    "lo": ["..................",
           "....oooooooooo....",
           "..oooLLLLLLLLooo..",
           ".oLLLLLLLLLLLLLLo.",
           "oooooooooooooooooo",
           "oWWWWiiIIIIiiWWWWo",
           ".oWWWWiiIPPIiiWWo.",
           "..oooWWWWWWWWooo..",
           "....oooooooooo....",
           "..................",
           ".................."],
    "mid": ["..................",
            "....oooooooooo....",
            "..oooWWWWWWWWooo..",
            ".oWWWWiIIIIiWWWWo.",
            "oWWWWiiIPPIiiWWWWo",
            "oWWWWiIPPPPIiWWWWo",
            ".oWWWWiiIPIiiWWWo.",
            "..oooWWWWWWWWooo..",
            "....oooooooooo....",
            "..................",
            ".................."],
    "hi": ["y.......yy.......y",
           ".y..oooooooooo..y.",
           "..oooWWgWWWWWooo..",
           ".oWWWWiIIIIiWWWWo.",
           "oWWWWiiIgPIiiWWWWo",
           "oWWWWiIgPPgIiWWWWo",
           ".oWWWWiiIgIiiWWWo.",
           "..oooWWWWWWWWooo..",
           ".y..oooooooooo..y.",
           "y.......yy.......y",
           ".................."],
}


def insight_eye():
    frames = [I(EYE2[k], EYE_PAL[k], "eye-" + k) for k in ("lo", "mid", "hi")]
    sheet = Image.new("RGBA", (36 * 3 + 2 * 2, 22), (0, 0, 0, 0))
    for i, f in enumerate(frames):
        sheet.alpha_composite(f, (i * 38, 0))
    return sheet


# =============================================================================================== 幻觉人影 ×2 (10x22 art; code draws them at ~40% white, never alpha in the file)
SIL_PAL = pal("o=3a3450 Q=8a84a8 q=6e6888 s=1c1830 e=ecd2ff")
SIL_A = ["...oooo...",
         "..oQQQQo..",
         ".oQQQQQQo.",
         ".oQssssQo.",
         ".oQsessQo.",
         ".oQssssQo.",
         "..oQQQQo..",
         ".ooQQQQoo.",
         "oQQQQQQQQo",
         "oQQQQQQQQo",
         "oQQqQQQqQo",
         "oQQqQQQqQo",
         "oQQqQQQqQo",
         "oQQqQQQqQo",
         "oQQQQQQQQo",
         "oQQQQQQQQo",
         "oQQqQQQqQo",
         "oQQqQQQqQo",
         "oQQQQQQQQo",
         ".oQqQQqQQo",
         ".ooQoQooQo",
         "..o.o..o.."]
SIL_B = ["..oooo....",
         ".oQQQQo...",
         ".oQssQo...",
         ".oQseQo...",
         "..oQQo....",
         "..oQQoo...",
         ".oQQQQQoo.",
         "oQQQQQQQQo",
         "oQoQQQQoQo",
         "oQoQQQQoQo",
         "oQoQQQQoQo",
         "oQoQqQQoQo",
         "oQ.oQQo.Qo",
         "oQ.oQQo.Qo",
         ".o.oQQo.o.",
         "...oQQo...",
         "...oQQo...",
         "...oQQo...",
         "...oQoQo..",
         "..oQo.oQo.",
         "..oQo.oQo.",
         "..ooo.ooo."]


def silhouettes():
    return I(SIL_A, SIL_PAL, "silA"), I(SIL_B, SIL_PAL, "silB")


# =============================================================================================== 流动符文 (4 frames 16x16, white 1px strokes like GlyphRunes.png; code tints and fades them)
W = (255, 255, 255, 255)


def _canvas():
    im = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
    return im, ImageDraw.Draw(im)


def _hard(im):
    px = im.load()
    for y in range(im.height):
        for x in range(im.width):
            px[x, y] = W if px[x, y][3] >= 128 else (0, 0, 0, 0)
    return im


def flow_runes():
    out = Image.new("RGBA", (64, 16), (0, 0, 0, 0))
    shapes = []
    im, d = _canvas(); d.line([(8, 2), (8, 13)], W); d.line([(4, 5), (8, 8)], W); d.line([(12, 5), (8, 8)], W); d.line([(5, 12), (11, 12)], W); shapes.append(im)
    im, d = _canvas(); d.rectangle([4, 3, 11, 12], outline=W); d.line([(4, 8), (11, 8)], W); d.point([(7, 5), (8, 10)], W); shapes.append(im)
    im, d = _canvas(); d.line([(3, 3), (12, 3)], W); d.line([(8, 3), (8, 13)], W); d.line([(3, 8), (6, 8)], W); d.line([(10, 8), (13, 8)], W); d.line([(5, 13), (11, 13)], W); shapes.append(im)
    im, d = _canvas(); d.line([(3, 12), (8, 3)], W); d.line([(8, 3), (13, 12)], W); d.line([(5, 9), (11, 9)], W); d.point([(8, 6), (8, 13)], W); shapes.append(im)
    for i, s in enumerate(shapes):
        out.alpha_composite(_hard(s), (i * 16, 0))
    return out


# =============================================================================================== 字形符文 ×11 (ids 49-59, frame = id - 8 in GlyphRunes.png; here a separate 176x16 sheet)
def _spiral(d, cx, cy, turns=2.0, a=0.6, b=0.55):
    pts = []
    t = 0.0
    while t < turns * 2 * math.pi:
        r = a + b * t
        pts.append((round(cx + r * math.cos(t)), round(cy + r * math.sin(t))))
        t += 0.25
    d.point(pts, W)


def rune_frames():
    fr = []

    def new():
        return _canvas()

    # 49 焚日 (sun)
    im, d = new(); d.ellipse([4, 4, 11, 11], outline=W); d.rectangle([7, 7, 8, 8], fill=W)
    d.line([(7, 0), (7, 2)], W); d.line([(8, 0), (8, 2)], W); d.line([(7, 13), (7, 15)], W); d.line([(8, 13), (8, 15)], W)
    d.line([(0, 7), (2, 7)], W); d.line([(0, 8), (2, 8)], W); d.line([(13, 7), (15, 7)], W); d.line([(13, 8), (15, 8)], W)
    d.point([(2, 2), (13, 2), (2, 13), (13, 13)], W); fr.append(im)
    # 50 碎星 (shattering star)
    im, d = new(); d.line([(8, 1), (8, 14)], W); d.line([(1, 8), (14, 8)], W)
    d.line([(4, 4), (11, 11)], W); d.line([(11, 4), (4, 11)], W); d.rectangle([7, 7, 8, 8], fill=(0, 0, 0, 0)); d.point([(2, 2), (13, 3), (13, 13), (2, 13)], W); fr.append(im)
    # 51 星云坠 (nebula fall: spiral + falling dots)
    im, d = new(); _spiral(d, 7.5, 6.5, 1.9, 0.5, 0.5); d.point([(12, 11), (9, 13), (13, 14)], W); fr.append(im)
    # 52 星陨 (meteor: head + diagonal tail + sparks)
    im, d = new(); d.ellipse([3, 9, 7, 13], outline=W); d.line([(7, 9), (13, 2)], W); d.line([(8, 11), (14, 5)], W); d.line([(5, 8), (10, 1)], W); d.point([(11, 12), (14, 9), (2, 5)], W); fr.append(im)
    # 53 吞池 (pool + arrow down into it)
    im, d = new(); d.ellipse([1, 9, 14, 14], outline=W); d.line([(8, 1), (8, 8)], W); d.line([(5, 5), (8, 8)], W); d.line([(11, 5), (8, 8)], W); fr.append(im)
    # 54 逆时 (counter-clockwise arrow)
    im, d = new(); d.arc([2, 2, 13, 13], 20, 320, fill=W); d.line([(2, 5), (5, 5)], W); d.line([(2, 5), (2, 8)], W); d.line([(2, 5), (5, 8)], W); d.point([(7, 7), (8, 8)], W); fr.append(im)
    # 55 虚步 (dashed trail, arrow, a void dot at the end)
    im, d = new(); d.point([(1, 8), (2, 8), (4, 8), (5, 8), (7, 8)], W); d.line([(10, 4), (14, 8)], W); d.line([(10, 12), (14, 8)], W); d.line([(10, 8), (14, 8)], W); d.point([(2, 4), (5, 4), (2, 12), (5, 12)], W); fr.append(im)
    # 56 群盲 (eye with a slash)
    im, d = new(); d.arc([1, 3, 14, 14], 200, 340, fill=W); d.arc([1, -3, 14, 8], 20, 160, fill=W); d.ellipse([6, 5, 9, 8], outline=W); d.line([(2, 14), (13, 1)], W); fr.append(im)
    # 57 噬灵 (open jaw with teeth, a spirit dot above)
    im, d = new(); d.line([(2, 5), (4, 8), (6, 5), (8, 8), (10, 5), (12, 8), (13, 5)], W); d.line([(2, 11), (4, 8)], W); d.line([(4, 11), (6, 8)], W)
    d.line([(2, 11), (13, 11)], W); d.point([(7, 2), (8, 2), (7, 3), (8, 1)], W); fr.append(im)
    # 58 星蚀 (eclipse disc on a column of light)
    im, d = new(); d.ellipse([4, 0, 11, 7], outline=W); d.ellipse([6, 1, 12, 7], fill=W); d.line([(6, 9), (6, 15)], W); d.line([(9, 9), (9, 15)], W); d.line([(2, 12), (4, 14)], W); d.line([(13, 12), (11, 14)], W); fr.append(im)
    # 59 名之缄 (sealed lips: stitched mouth)
    im, d = new(); d.ellipse([1, 4, 14, 12], outline=W); d.line([(2, 8), (13, 8)], W)
    for x in (4, 6, 8, 10, 12):
        d.line([(x, 6), (x, 10)], W)
    fr.append(im)
    return [_hard(f) for f in fr]


def rune_sheet():
    fr = rune_frames()
    out = Image.new("RGBA", (16 * len(fr), 16), (0, 0, 0, 0))
    for i, f in enumerate(fr):
        out.alpha_composite(f, (i * 16, 0))
    return out


# =============================================================================================== 终极 / 禁忌字形特效贴图 (small solid cores, glow and trails are code)
def _ramp_disc(n, ramp, ol, rays=None):
    """n x n art disc, lit top-left, ramp = 4 hex dark..light."""
    c = [hx(v) for v in ramp]
    im = Image.new("RGBA", (n, n), (0, 0, 0, 0)); px = im.load()
    for y in range(n):
        for x in range(n):
            dx, dy = x + 0.5 - n / 2, y + 0.5 - n / 2
            r = math.hypot(dx, dy)
            if r > n / 2:
                continue
            lit = (dx + dy) / (n / 2)
            px[x, y] = c[3] if r < n * 0.16 else c[2] if lit < -0.25 else c[1] if lit < 0.6 else c[0]
    return outline(pad(im, 1, 1, 1, 1), hx(ol))


def ult_sun():
    core = _ramp_disc(9, ("c05a10", "f0a020", "ffd850", "fff4b0"), "5a2008")
    big = Image.new("RGBA", (15, 15), (0, 0, 0, 0))
    big.alpha_composite(core, (2, 2))
    ray, dark = hx("ffd850"), hx("c05a10")
    px = big.load()
    for (x, y) in ((7, 0), (7, 1), (7, 13), (7, 14), (0, 7), (1, 7), (13, 7), (14, 7)):
        px[x, y] = ray
    for (x, y) in ((2, 2), (12, 2), (2, 12), (12, 12), (3, 1), (1, 3), (11, 1), (13, 3), (1, 11), (3, 13), (13, 11), (11, 13)):
        px[x, y] = dark if (x, y) in ((2, 2), (12, 2), (2, 12), (12, 12)) else px[x, y]
    return up(big)


STAR_PAL = pal("o=0c3a40 c=1a8a88 C=58d8c8 w=d8fff4 W=ffffff")
SHARD_ROWS = ["....o....",
              "....o....",
              "...oCo...",
              "...oCo...",
              "ooocCwooo",
              "oCCCwWwCo",   # placeholder row replaced below
              "ooocCwooo",
              "...oCo...",
              "...oCo...",
              "....o...."]


def ult_star():
    rows = ["....o....",
            "...oCo...",
            "...oCo...",
            "..oCwCo..",
            "oocCwWwco",
            "..oCwCo..",
            "...ocCo..",
            "...oCo...",
            "....o...."]
    rows = ["....o....",
            "...oCo...",
            "...oCo...",
            "ooocwcooo",
            "oCCwWwCCo",
            "ooocwcooo",
            "...oCo...",
            "...oCo...",
            "....o...."]
    return I(rows, STAR_PAL, "star")


def ult_nebula():
    """星云团: a big soft-edged cloud of puffs, pink to violet, with three white stars."""
    n = 18
    pal4 = [hx(v) for v in ("5a1a6a", "a03aa0", "e070d0", "ffb0ec")]
    ol = hx("2a0838")
    im = Image.new("RGBA", (n, n), (0, 0, 0, 0)); px = im.load()
    puffs = ((5.0, 10.5, 3.7), (9.5, 9.0, 4.3), (13.0, 10.5, 3.5), (7.5, 5.8, 3.4), (11.5, 5.5, 3.0), (8.5, 13.5, 3.0))
    for y in range(n):
        for x in range(n):
            best = None
            for cx, cy, r in puffs:
                d = math.hypot(x + 0.5 - cx, y + 0.5 - cy) / r
                if d <= 1:
                    best = d if best is None else min(best, d)
            if best is None:
                continue
            lit = (x + y) < 17
            px[x, y] = pal4[3] if (best < 0.35 and lit) else pal4[2] if best < 0.65 or (lit and best < 0.85) else pal4[1] if best < 0.9 else pal4[0]
    for (x, y) in ((5, 8), (11, 6), (9, 12)):
        px[x, y] = hx("ffffff")
    return up(outline(pad(im, 1, 1, 1, 1), ol))


def ult_meteor():
    """星陨: a star-core head at the lower left and a blue-white tail running up and to the right."""
    W_, H_ = 14, 16
    im = Image.new("RGBA", (W_, H_), (0, 0, 0, 0)); px = im.load()
    c = [hx(v) for v in ("1a3a9a", "3c78e8", "98c8ff", "ffffff")]
    hx0, hy0 = 4.5, 11.0
    for y in range(H_):
        for x in range(W_):
            dx, dy = x + 0.5 - hx0, y + 0.5 - hy0
            r = math.hypot(dx, dy)
            if r <= 3.4:
                px[x, y] = c[3] if r < 1.4 else c[2] if dx + dy < 0.6 else c[1]
                continue
            # tail: points along the direction (+1,-1.25) behind the head, narrowing
            t = (dx * 0.62 - dy * 0.78)                 # distance along the tail
            s = abs(dx * 0.78 + dy * 0.62)              # distance from the tail axis
            if 0 < t < 11 and s < 2.6 * (1 - t / 12):
                px[x, y] = c[2] if s < 0.9 else c[1] if s < 1.6 else c[0]
    return up(outline(pad(im, 1, 1, 1, 1), hx("0a1850")))


def void_dot():
    n = 8
    im = Image.new("RGBA", (n, n), (0, 0, 0, 0)); px = im.load()
    c = [hx(v) for v in ("1a0838", "5a1a98", "b050f0", "f0d0ff")]
    for y in range(n):
        for x in range(n):
            r = math.hypot(x + 0.5 - n / 2, y + 0.5 - n / 2)
            if r > n / 2:
                continue
            px[x, y] = c[3] if r > 3.3 and (x + y) < 7 else c[2] if r > 2.9 else c[1] if r > 2.2 else c[0]
    px[1, 2] = c[3]
    return up(im)


def eclipse_pillar():
    """星蚀柱: a vertical column 12 art px wide, dark violet core, bright rim, ragged edge; tile it vertically (period 8 rows)."""
    Wp, Hp = 12, 48
    im = Image.new("RGBA", (Wp, Hp), (0, 0, 0, 0)); px = im.load()
    c = [hx(v) for v in ("1a0838", "4a1a88", "b050f0", "f0d0ff", "ffffff")]
    rnd = random.Random(7)
    for y in range(Hp):
        jag = [0, 1, 0, 0, 1, 1, 0, 1][y % 8]
        l, r = 1 + jag, Wp - 2 - (1 - jag)
        for x in range(l, r + 1):
            d = min(x - l, r - x)
            px[x, y] = c[4] if d == 0 and (y % 8) in (1, 5) else c[3] if d == 0 else c[2] if d == 1 else c[1] if d == 2 else c[0]
    return up(im)


# =============================================================================================== 以太魔素图标 (Aspects.png frame 18, 40x44)
AETHER_SYM = ["..###..",
              ".#...#.",
              "#..#..#",
              "#.###.#",
              "#..#..#",
              ".#...#.",
              "..###..",
              "......."]


def aether_aspect():
    import m3_ui_mock as uim
    uim.ASPECTS["Aether"] = ("Aether", (226, 206, 255))
    uim.SYM["Aether"] = AETHER_SYM
    a = uim.Art(20, 22)
    uim.gem(a, 10, 11, "Aether", r=9)
    img = a.finish()
    del uim.ASPECTS["Aether"]; del uim.SYM["Aether"]
    return img


# =============================================================================================== 图录·四柱合页底图 (560x400: paper + border only; four corner gems in the pillar colours)
def pillar_page():
    Wd, Hd = 280, 200
    paper, border, inner = hx("f2e6c4"), hx("7a6448"), hx("c8b48a")
    im = Image.new("RGBA", (Wd, Hd), paper)
    d = ImageDraw.Draw(im)
    for i in range(0, Wd, 7):
        d.line([(i, 0), (i, Hd)], fill=hx("ecd9ab"), width=1)
    d.rectangle([4, 4, Wd - 5, Hd - 5], outline=border, width=2)
    d.rectangle([9, 9, Wd - 10, Hd - 10], outline=inner, width=1)
    gems = (((16, 16), "e05a1e", "ffd27a"), ((Wd - 17, 16), "1a8a88", "c8fff0"),
            ((16, Hd - 17), "b040a8", "ffb0ec"), ((Wd - 17, Hd - 17), "3c78e8", "c8e4ff"))
    for (cx, cy), dark, lite in gems:
        d.polygon([(cx, cy - 7), (cx + 7, cy), (cx, cy + 7), (cx - 7, cy)], fill=hx(dark), outline=border)
        d.polygon([(cx, cy - 4), (cx + 4, cy), (cx, cy + 4), (cx - 4, cy)], fill=hx(lite))
        d.point([(cx - 1, cy - 1)], fill=(255, 255, 255, 255))
    # hard alpha, no AA from ImageDraw polygons on a RGBA canvas
    return up(im)


# =============================================================================================== FX reference sheet (palettes + strokes for the code-drawn effects)
def fx_reference():
    Wd, Hd = 300, 150
    im = Image.new("RGBA", (Wd, Hd), hx("10101c"))
    d = ImageDraw.Draw(im)
    rows = [
        ("sky pillar", ("0a0e2c", "2a3a78", "5a6ad0", "c8d8ff", "ffffff")),
        ("dusk curtain", ("38104c", "8a3a90", "d070b0", "ffc0e0", "fff0f8")),
        ("brick runes", ("3a1c08", "a05a20", "d08a38", "ffd890", "fff0c0")),
        ("still ring", ("1c3c44", "3a8890", "8ad0d0", "d0fff8", "ffffff")),
        ("wet rain", ("082624", "1a5a50", "3c9cf0", "a8dcff", "ffffff")),
        ("ult sun", ("c05a10", "f0a020", "ffd850", "fff4b0", "ffffff")),
        ("ult star", ("0c3a40", "1a8a88", "58d8c8", "d8fff4", "ffffff")),
        ("ult nebula", ("5a1a6a", "a03aa0", "e070d0", "ffb0ec", "ffffff")),
        ("ult meteor", ("1a3a9a", "3c78e8", "98c8ff", "dff0ff", "ffffff")),
        ("eclipse/void", ("1a0838", "4a1a88", "b050f0", "f0d0ff", "ffffff")),
    ]
    for i, (name, ramp) in enumerate(rows):
        y = 6 + i * 14
        d.text((6, y), name, fill=(220, 220, 230, 255))
        for k, hv in enumerate(ramp):
            d.rectangle([86 + k * 18, y, 86 + k * 18 + 15, y + 10], fill=hx(hv))
    # stroke samples: a thin 1 px line, a 2 px dash, a dot - the code draws every effect from these three marks
    for k in range(5):
        d.line([(190, 10 + k * 3), (290, 10 + k * 3)], fill=hx(rows[0][1][k]))
    for k in range(8):
        d.rectangle([190 + k * 12, 40, 190 + k * 12 + 5, 41], fill=hx(rows[2][1][3]))
    for k in range(10):
        d.point([(192 + k * 10, 60 + (k % 3) * 2)], fill=hx("ffffff"))
    d.text((190, 80), "1px line / 2px dash / dot", fill=(180, 180, 200, 255))
    return up(im)


if __name__ == "__main__":
    out = r"C:\Users\yuanu\.kiro\crew\scratch\m4art"
    eye = insight_eye(); sa, sb = silhouettes(); fr = flow_runes(); rs = rune_sheet()
    items = [eye, sa, sb, fr, rs, ult_sun(), ult_star(), ult_nebula(), ult_meteor(), void_dot(), eclipse_pillar(), aether_aspect()]
    ours = [(f"i{i}", im) for i, im in enumerate(items)]
    L.comparison(out + r"\c5.png", ours, [], rows=((2, 2), (2, 0)), wrap=1500)
    pillar_page().save(out + r"\page.png"); fx_reference().save(out + r"\fx.png")
    gr = L.load(L.ROOT / "Content/Glyphs/GlyphRunes.png")
    both = Image.new("RGBA", (gr.width + rs.width, 16), (0, 0, 0, 255))
    both.alpha_composite(gr, (0, 0)); both.alpha_composite(rs, (gr.width, 0))
    both.crop((gr.width - 400, 0, both.width, 16)).resize(((400 + rs.width) * 3, 48), Image.NEAREST).save(out + r"\runes.png")
