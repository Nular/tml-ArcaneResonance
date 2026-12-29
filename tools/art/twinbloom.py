"""Twinbloom's art is authored in 2x2 pixels. Run from anywhere with Python + Pillow."""
from math import cos, sin, tau
from pathlib import Path
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
ART = ROOT / "Content/Visitors/Moth"
INK = "#21162f"
LEAF = "#17353c #226060 #489274 #9bd678 #f4ed91".split()
BRASS = "#462031 #914137 #de793b #f9b640 #ffe890 #fffadc".split()
SCARLET = "#32162e #6b2043 #b2354b #e95449 #ff8a50 #ffbf6a #ffefb0".split()
AZURE = "#181b3d #35306a #35519f #2989c1 #42bfd8 #86f3e5 #e4ffdc".split()
FUR = "#26182e #4a2d4d #83435a #cc714f #ffba67 #ffe99e".split()


def save(image, name, size):
    assert image.size == size
    assert {alpha for _, alpha in image.getchannel('A').getcolors()} <= {0, 255}
    ART.mkdir(parents=True, exist_ok=True)
    image.resize((size[0] * 2, size[1] * 2), Image.Resampling.NEAREST).save(ART / (name + ".png"))


def canvas(w, h):
    image = Image.new("RGBA", (w, h))
    return image, ImageDraw.Draw(image)


def wing(draw, sign, t):
    pal = SCARLET if sign < 0 else AZURE
    # Forewing and trailing swallowtail pivot at different phases.
    def transform(c, span, sweep, lift):
        def point(x, y):
            return round(c + sign * (x * span + (y - 31) * sweep)), round(y + lift * x / 43)
        return point

    def fill(tip, coords, colour, border=None):
        draw.polygon([tip(*p) for p in coords], fill=colour, outline=border)

    def branch(tip, coords, colour):
        draw.line([tip(*p) for p in coords], fill=colour)

    v = (1 + cos(t - 0.6)) / 2
    tail = transform(50, .60 + .40 * v, -.14 + sin(t) * .10, -5 * sin(t))
    fill(tail, [(5, 28), (30, 26), (35, 40), (32, 45), (29, 46), (26, 51), (21, 53),
                (21, 57), (26, 61), (25, 65), (23, 68), (19, 62), (15, 58), (13, 52),
                (10, 52), (4, 45)], pal[1], pal[0])
    fill(tail, [(7, 33), (28, 29), (34, 39), (31, 44), (27, 45), (25, 50), (20, 52),
                (18, 54), (20, 59), (15, 53), (12, 49), (7, 49)], pal[2])
    fill(tail, [(9, 33), (24, 34), (31, 32), (33, 39), (27, 43), (23, 47), (15, 50)], pal[3])
    fill(tail, [(17, 40), (24, 36), (32, 36), (27, 41), (24, 45), (16, 49), (11, 45)], pal[4])
    for edge in [[(8, 33), (22, 38), (31, 41)], [(9, 36), (15, 45), (23, 50)],
                 [(11, 37), (15, 50), (20, 61)]]:
        branch(tail, edge, pal[1])
    fill(tail, [(15, 39), (19, 37), (24, 39), (24, 43), (21, 46), (17, 47), (15, 44)], pal[0])
    fill(tail, [(17, 40), (22, 39), (23, 41), (19, 45), (16, 44)], pal[5])
    fill(tail, [(18, 41), (21, 40), (19, 43)], pal[1])
    branch(tail, [(14, 53), (16, 56), (23, 63), (24, 65)], pal[4])
    branch(tail, [(20, 57), (24, 61), (25, 63)], pal[5])
    # Opening and closing the leading edge changes both span and angle.
    v = (1 + cos(t)) / 2
    front = transform(50, .43 + .57 * v, .12 * sin(t), -4 * sin(t) + 10 * (1 - v))
    fill(front, [(3, 29), (11, 18), (20, 11), (30, 7), (40, 6), (47, 2), (46, 11),
                 (43, 16), (46, 15), (43, 23), (38, 27), (42, 26), (38, 32), (33, 35),
                 (28, 34), (24, 37), (18, 35), (15, 37), (9, 35), (4, 40)], pal[1], pal[0])
    fill(front, [(6, 29), (13, 19), (23, 11), (31, 8), (40, 7), (46, 4), (42, 14), (39, 19),
                 (44, 17), (41, 22), (35, 26), (38, 27), (36, 31), (33, 32), (29, 31),
                 (24, 34), (20, 33), (16, 35), (10, 32), (5, 36)], pal[2])
    fill(front, [(6, 29), (13, 19), (23, 12), (31, 8), (40, 7), (44, 5), (37, 16), (38, 22),
                 (31, 27), (27, 31), (20, 32), (14, 31), (5, 35)], pal[3])
    fill(front, [(7, 28), (19, 16), (28, 11), (41, 7), (34, 17), (36, 21), (30, 23),
                 (27, 29), (20, 31), (15, 30), (8, 34)], pal[4])
    fill(front, [(11, 24), (21, 15), (31, 10), (40, 8), (33, 14), (29, 15), (19, 20)], pal[5])
    fill(front, [(11, 31), (22, 23), (31, 22), (26, 28), (23, 30)], pal[5])
    # The roots of the veins are dark. Bright tips read against the night sky.
    veins = [[(6, 31), (21, 20), (35, 15), (43, 10)], [(12, 27), (24, 27), (37, 23), (41, 20)],
             [(8, 32), (18, 31), (29, 31), (34, 33)], [(13, 27), (19, 19), (25, 12), (32, 9)],
             [(24, 26), (24, 30), (27, 33)], [(35, 15), (37, 19), (34, 24)]]
    for vein in veins:
        branch(front, vein, pal[2])
    for edge in [[(9, 21), (20, 12), (30, 8), (36, 7)], [(39, 7), (45, 4), (45, 7)],
                 [(33, 28), (38, 27)], [(39, 19), (43, 17)]]:
        branch(front, edge, pal[6])
    # A petaled eye on the wing, shaped like the buds of the encounter.
    fill(front, [(20, 20), (24, 19), (26, 15), (29, 13), (31, 16), (34, 16), (33, 21),
                 (30, 22), (27, 26), (22, 26), (23, 23)], pal[0])
    fill(front, [(22, 20), (25, 20), (28, 15), (30, 17), (33, 17), (31, 21), (28, 22),
                 (25, 25), (23, 25), (24, 22)], pal[3])
    fill(front, [(23, 21), (27, 19), (29, 16), (30, 19), (32, 18), (30, 21), (27, 22),
                 (25, 24), (25, 22)], pal[5])
    fill(front, [(25, 21), (28, 18), (30, 19), (27, 22)], pal[0])
    branch(front, [(26, 21), (28, 19)], pal[6])
    for x, y in [(38, 12), (36, 18), (32, 28), (27, 31), (12, 25), (15, 21), (17, 28)]:
        branch(front, [(x, y), (x + 1, y - 1)], pal[6])


def lantern(draw, x, y, full):
    def polygon(coords, color, border=None):
        draw.polygon([(x + dx, y + dy) for dx, dy in coords], fill=color, outline=border)

    polygon([(-6, -6), (-8, 0), (-6, 5), (-3, 7), (0, 12), (3, 7), (6, 5), (8, 0), (6, -6)], BRASS[1], INK)
    polygon([(-5, -6), (-6, 0), (-4, 4), (0, 8), (5, 3), (6, -1), (4, -6)], BRASS[2])
    polygon([(-3, -6), (-5, -2), (-4, 3), (0, 6), (4, 2), (4, -5)], BRASS[3])
    polygon([(-2, -6), (-4, -2), (-2, 2), (0, 5), (3, 1), (3, -5)], BRASS[4])
    polygon([(0, -6), (-2, -2), (0, full + 1), (2, -2)], BRASS[5])
    for dx in [-1, 1]:
        draw.line([(x + 7 * dx, y), (x + 3 * dx, y + 4), (x + 2 * dx, y + 7), (x, y + 10)], fill=BRASS[4])
        draw.line([(x + 4 * dx, y - 4), (x + 6 * dx, y + 1), (x + 5 * dx, y + 4)], fill=BRASS[0])
    draw.rectangle((x - 1, y + 9, x + 1, y + 10), BRASS[3])


def body(draw, t):
    x = 50
    angle = round(sin(t) * 2)
    draw.ellipse((41, 23, 59, 49), INK)
    for side in (-1, 1):
        wing_colour = SCARLET if side < 0 else AZURE
        def p(*coords): return [(x + side * dx, y) for dx, y in coords]
        for j in [0, 1]:
            draw.line(p((6, 36+j*3), (10, 41+j), (11+j*2, 47+j+angle), (8+j, 51+angle)), INK, 3)
            draw.line(p((6, 36+j*3), (10, 41+j), (11+j*2, 47+j+angle), (8+j, 51+angle)), BRASS[j+2])
        draw.polygon(p((4, 24), (12, 23), (10, 31), (14, 32), (10, 39), (9, 44), (1, 39)), LEAF[1], INK)
        draw.polygon(p((4, 26), (11, 24), (8, 30), (12, 33), (8, 38), (6, 41), (3, 35)), LEAF[2])
        draw.line(p((10, 25), (7, 31), (11, 33), (7, 36)), LEAF[3])
        # Fern-like antennae tipped with warm pollen.
        draw.line(p((4, 23), (7, 15), (12+angle, 10), (13+angle, 6), (12+angle, 4)), INK, 3)
        draw.line(p((4, 23), (7, 15), (12+angle, 10), (13+angle, 6), (12+angle, 4)), BRASS[3])
        for j in range(3):
            draw.line(p((7+2*j, 15-2*j), (6+2*j, 11-2*j)), BRASS[2])
        ax=x+side*(12+angle)
        draw.ellipse((ax-2, 2, ax+2, 7), BRASS[2], INK)
        draw.rectangle((ax-1, 3, ax, 5), BRASS[4])
        draw.point((ax-1, 3), BRASS[5])
    lantern(draw, x, 45, 2 if angle > 0 else 0)
    # Fluffy ruff, bronze mask and jewel.
    for side in (-1, 1):
        def p(*coords): return [(x + side * dx, y) for dx, y in coords]
        draw.polygon(p((0, 23), (9, 19), (8, 24), (13, 24), (10, 29), (13, 29), (9, 33), (11, 34),
                       (6, 38), (6, 41), (0, 38)), FUR[2], INK)
        draw.polygon(p((0, 25), (8, 21), (6, 25), (11, 25), (8, 28), (11, 30), (7, 34), (5, 37), (0, 36)), FUR[3])
        draw.line(p((10, 26), (7, 29), (8, 31), (4, 34), (3, 37)),FUR[4],2)
        draw.line(p((5, 32), (9, 28), (8, 30), (3, 35)),FUR[5])
        draw.line(p((0, 34), (3, 36), (7, 39)),FUR[1])
    draw.polygon([(50, 16), (57, 19), (60, 25), (56, 32), (50, 37), (44, 32), (40, 25), (43, 19)], FUR[1], INK)
    for side,pal in [(-1,SCARLET),(1,AZURE)]:
        def p(*coords): return [(x+side*dx,y) for dx,y in coords]
        draw.polygon(p((1, 22), (8, 16), (7, 22), (9, 23), (6, 30), (1, 32)), pal[2], INK)
        draw.line(p((7, 18), (5, 21), (1, 23)), BRASS[4])
        draw.polygon(p((8, 25), (7, 22), (3, 24), (2, 28), (4, 31), (6, 30)), pal[4], pal[0])
        draw.line(p((5, 24), (4, 26), (4,28)), pal[6],2)
        draw.point(p((6,24))[0], '#ffffff')
        draw.line(p((7,31), (4,32), (1,34)), FUR[3])
    draw.polygon([(50, 15),(54, 19),(50, 26),(46, 19)], BRASS[3], INK)
    draw.polygon([(50, 17),(52, 19),(50, 22),(48, 19)], BRASS[5])
    draw.polygon([(48,30),(52,30),(50,35)], BRASS[3], INK)
    draw.point((50,31), BRASS[5])
    draw.polygon([(50, 36),(53, 38),(50, 42),(47, 38)], LEAF[2],INK)
    draw.point((50,38), LEAF[4])


def moth(t):
    im,d=canvas(100,72)
    for side in [-1,1]:
        wing(d,side,t)
    body(d,t)
    return im


def bud(pal, open_):
    im,d=canvas(20,22)
    for s in [-1,1]:
        def p(*coords): return [(10+s*dx,y) for dx,y in coords]
        d.polygon(p((0,17),(5,13),(9,14),(6,18),(1,19),(0,21)),LEAF[1],INK)
        d.line(p((0,17),(6,16),(7,15)),LEAF[3])
        d.line(p((1,18),(4,19)),LEAF[2])
    if open_:
        for i in range(5):
            phi=tau*(i/5-.25)
            x,y=round(9.5+5*cos(phi)),round(9+5*sin(phi))
            d.ellipse((x-4,y-4,x+4,y+4),pal[3],pal[0])
            d.ellipse((x-3,y-3,x+3,y+1),pal[4])
            d.arc((x-3,y-3,x+3,y+3),190,290,pal[6])
        d.ellipse((5,5,14,14),pal[1],pal[2])
        d.ellipse((7,7,12,12),BRASS[3])
        d.rectangle((8,8,10,10),BRASS[5])
    else:
        d.polygon([(10,0),(14,6),(15,12),(12,16),(7,16),(4,11),(5,6)],pal[2],pal[0])
        d.polygon([(9,3),(13,8),(13,13),(10,15),(6,12),(6,8)],pal[4])
        d.line([(10,3),(8,7),(9,11)],pal[6],2)
        for s in [-1,1]:
            d.polygon([(10,15),(10+7*s,6),(10+6*s,13),(10+3*s,16)],pal[3],pal[0])
    return im


def seed():
    im,d=canvas(8,10)
    d.polygon([(3,0),(4,0),(7,5),(6,8),(4,9),(2,9),(0,6),(1,4)],SCARLET[3],INK)
    d.polygon([(3,2),(4,2),(5,5),(5,7),(2,7),(2,5)],BRASS[3])
    d.line([(3,4),(3,6)],BRASS[5])
    return im


def reward(item):
    size=16 if item else 13
    im,d=canvas(size,size)
    if item:
        d.line([(2,1),(4,4),(8,7),(11,4),(13,1)],INK,3)
        for x,y in [(2,1),(4,4),(11,4),(13,1)]:
            d.rectangle((x-1,y-1,x+1,y+1),BRASS[2])
            d.point((x-1,y-1),BRASS[4])
        d.polygon([(7,5),(10,8),(10,12),(7,15),(5,12),(5,8)],BRASS[3],INK)
        d.line([(7,7),(7,12)],BRASS[5])
    else:
        d.line([(3,11),(6,9),(10,2)],LEAF[0],3)
        d.line([(3,11),(6,9),(10,2)],LEAF[3])
    for s,pal in [(-1,SCARLET),(1,AZURE)]:
        x=(7 if s<0 else 8) if item else 6
        y=6 if item else 4
        def p(*coords): return [(x+s*dx,y+dy) for dx,dy in coords]
        d.polygon(p((0,2),(2,0),(5,-2),(6,1),(5,4),(2,5),(0,4)),pal[2],INK)
        d.polygon(p((1,2),(3,0),(5,-1),(5,2),(3,4),(2,4)),pal[4])
        d.line(p((2,2),(4,0)),pal[6])
        d.line(p((1,3),(3,3),(5,2)),pal[3])
        d.polygon(p((0,5),(3,4),(6,5),(3,6),(1,7)),LEAF[2],LEAF[0])
        d.line(p((1,5),(3,5)),LEAF[3])
    if item:
        d.polygon([(7,6),(10,9),(8,13),(5,10)],BRASS[3],INK)
        d.rectangle((7,8,8,10),BRASS[5])
    else:
        d.rectangle((5,6,6,7),BRASS[4])
    return im


if __name__ == "__main__":
    frames = [moth(i*tau/8) for i in range(8)]
    sheet,_ = canvas(100,72*8)
    for n,image in enumerate(frames):
        sheet.paste(image,(0,n*72))
    save(sheet,'TwinbloomMoth',(100,576))
    # A standalone portrait instead of shrinking the wings onto a map icon.
    head,draw=canvas(22,22)
    draw.polygon([(11,1),(18,4),(21,10),(19,16),(11,21),(2,16),(0,10),(3,4)],BRASS[2],INK)
    for side,pal in [(-1,SCARLET),(1,AZURE)]:
        x=10 if side<0 else 11
        def p(*points): return [(x+side*dx,y) for dx,y in points]
        draw.polygon(p((0,4),(8,0),(7,4),(9,8),(8,13),(4,17),(0,19)),pal[2],INK)
        draw.line(p((7,2),(6,5),(8,8),(7,12),(3,15)),pal[4],2)
        draw.polygon(p((6,7),(3,8),(1,11),(3,15),(5,14),(6,12)),pal[4],INK)
        draw.line(p((5,8),(3,11),(3,13)),pal[6],2)
    draw.polygon([(10,0),(14,4),(10,10),(7,4)],BRASS[3],INK)
    draw.rectangle((10,2,11,5),BRASS[5])
    draw.line([(10,14),(11,16),(10,18)],BRASS[4],2)
    save(head,'TwinbloomMoth_Head_Boss',(22,22))
    buds,_=canvas(20,88)
    for n,x in enumerate((SCARLET,AZURE)):
        for f in (0,1):
            buds.paste(bud(x,f),(0,(2*n+f)*22))
    save(buds,'FlowerPod',(20,88))
    save(seed(),'CinderSeed',(8,10))
    save(reward(False),'TwinBud',(13,13))
    save(reward(True),'PollenPendant',(16,16))
