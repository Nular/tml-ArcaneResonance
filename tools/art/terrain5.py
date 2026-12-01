"""Discord terrain sheets (M2-5 C1): DiscordStone/Dirt/Sand/SnowTile.png and their _Glow vein sheets, 288x270.

Run from the repo root:  python tools/art/terrain5.py
Frame layout: the standard 1.4 terrain sheet (16 x 15 frames, 16 px + 2 px padding), taken from tModLoader ExampleMod's
ExampleBlock.png (tools/art/refs/, fetched locally, not committed). Every pixel of that template says what it is:
padding / outside, exposed edge, dirt-merge edge, or inside. We keep that geometry and paint our own materials.
Slopes and half blocks are cut from these frames by the engine, so they need no frames of their own.
"""
import random
from pathlib import Path
from PIL import Image
from pxlib import hx, save, check

HERE = Path(__file__).resolve().parent
TEMPLATE = HERE / "refs" / "ExampleBlock.png"

OUTSIDE = {(247, 119, 249), (18, 18, 46)}
EDGE = {(45, 46, 77), (69, 71, 94)}
MERGE_DARK, MERGE_LIGHT = (114, 81, 56), (151, 107, 75)

# dark -> bright: rim, deep, mid, light, highlight. Discord = the vanilla material pulled toward violet.
MATERIALS = {
    "Stone": (["231c30", "3e3352", "56496c", "706288", "8e80a6"], 0.55, 2),
    "Dirt": (["26161f", "4a2c3c", "653e52", "805469", "9a6c82"], 0.45, 2),
    "Sand": (["4a3446", "7e6274", "9a7e8c", "b499a2", "ccb4b8"], 0.6, 0),
    "Snow": (["4c4670", "8480aa", "a6a2c8", "c6c2e2", "e4e0fa"], 0.2, 1),
}
DIRT_RAMP = ["4a2c20", "6e4630", "8c5c3e"]  # the merge strip shows plain dirt, like vanilla grass-dirt merges
VEIN = (255, 255, 255, 255)


def classify(c):
    rgb = c[:3]
    if rgb in OUTSIDE:
        return "out"
    if rgb in EDGE:
        return "edge"
    if rgb in (MERGE_DARK, MERGE_LIGHT):
        return "merge"
    return "in"


def build(name, ramp, rough, cluster, seed):
    tpl = Image.open(TEMPLATE).convert("RGBA"); tp = tpl.load()
    W, H = tpl.size  # 288 x 270
    aw, ah = W // 2, H // 2
    # art-pixel class map (template is on the 2x2 grid)
    cls = [[classify(tp[x * 2, y * 2]) for x in range(aw)] for y in range(ah)]
    # edge dots inside a frame (template markers) are not edges: an edge cell must touch the frame border through edges
    for fy in range(15):
        for fx in range(16):
            x0, y0 = fx * 9, fy * 9
            keep = set(); stack = []
            for y in range(y0, y0 + 8):
                for x in range(x0, x0 + 8):
                    if cls[y][x] == "edge" and (x in (x0, x0 + 7) or y in (y0, y0 + 7)):
                        stack.append((x, y))
            while stack:
                p = stack.pop()
                if p in keep:
                    continue
                keep.add(p)
                x, y = p
                for dx in (-1, 0, 1):
                    for dy in (-1, 0, 1):
                        q = (x + dx, y + dy)
                        if x0 <= q[0] < x0 + 8 and y0 <= q[1] < y0 + 8 and cls[q[1]][q[0]] == "edge" and q not in keep:
                            stack.append(q)
            for y in range(y0, y0 + 8):
                for x in range(x0, x0 + 8):
                    if cls[y][x] == "edge" and (x, y) not in keep:
                        cls[y][x] = "in"

    col = [hx(v) for v in ramp]
    dirt = [hx(v) for v in DIRT_RAMP]
    rnd = random.Random(seed)
    base = Image.new("RGBA", (aw, ah), (0, 0, 0, 0)); bp = base.load()
    glow = Image.new("RGBA", (aw, ah), (0, 0, 0, 0)); gp = glow.load()

    def at(x, y):
        return cls[y][x] if 0 <= x < aw and 0 <= y < ah else "out"

    for fy in range(15):
        for fx in range(16):
            x0, y0 = fx * 9, fy * 9
            # per-frame clustered noise: a few blobs of the light and the deep tone, like vanilla stone chunks
            tone = {}
            for y in range(8):
                for x in range(8):
                    tone[x, y] = 2
            # chunks: a lit lump with a highlight at its top-left and a shadow line under / right of it
            for _ in range(cluster):
                w, h = rnd.choice((2, 3)), rnd.choice((2, 2, 3))
                cx, cy = rnd.randrange(0, 9 - w), rnd.randrange(0, 9 - h)
                for y in range(cy, cy + h):
                    for x in range(cx, cx + w):
                        tone[x, y] = 3
                tone[cx, cy] = 4
                for x in range(cx, cx + w + 1):
                    if (x, cy + h) in tone and tone[x, cy + h] == 2:
                        tone[x, cy + h] = 1
                for y in range(cy, cy + h):
                    if (cx + w, y) in tone and tone[cx + w, y] == 2:
                        tone[cx + w, y] = 1
            for (x, y) in list(tone):  # a few loose specks, fewer on soft materials
                if tone[x, y] == 2 and rnd.random() < rough * 0.12:
                    tone[x, y] = rnd.choice((1, 3))
            for y in range(8):
                for x in range(8):
                    X, Y = x0 + x, y0 + y
                    k = cls[Y][X]
                    if k == "out":
                        continue
                    if k == "edge":
                        bp[X, Y] = col[0]
                        continue
                    if k == "merge":
                        bp[X, Y] = dirt[1] if (x + y) % 3 else dirt[2]
                        continue
                    t = tone[x, y]
                    # bevel just inside an exposed edge: top/left lit, bottom/right shaded
                    if at(X, Y - 1) == "edge" or at(X - 1, Y) == "edge":
                        t = min(4, t + 1)
                    elif at(X, Y + 1) == "edge" or at(X + 1, Y) == "edge":
                        t = max(1, t - 1)
                    bp[X, Y] = col[t]
            # one short vein per frame, a random walk through inside cells that keeps off the rim
            inside = [(x, y) for y in range(1, 7) for x in range(1, 7) if cls[y0 + y][x0 + x] == "in"
                      and all(at(x0 + x + dx, y0 + y + dy) == "in" for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))]
            if len(inside) < 6:
                continue
            x, y = rnd.choice(inside)
            for _ in range(rnd.randint(3, 5)):
                gp[x0 + x, y0 + y] = VEIN
                bp[x0 + x, y0 + y] = col[1]  # the vein sits in a darker groove of the lit body
                opts = [(x + dx, y + dy) for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (-1, 1))
                        if (x + dx, y + dy) in inside and gp[x0 + x + dx, y0 + y + dy][3] == 0]
                if not opts:
                    break
                x, y = rnd.choice(opts)
    up2 = lambda im: im.resize((W, H), Image.NEAREST)
    return up2(base), up2(glow)


def main():
    for i, (n, (ramp, rough, cluster)) in enumerate(MATERIALS.items()):
        b, g = build(n, ramp, rough, cluster, seed=1000 + i)
        check(b, n); check(g, n + "_Glow")
        save(b, f"Content/World/Discord{n}Tile.png", (288, 270))
        save(g, f"Content/World/Discord{n}Tile_Glow.png", (288, 270))


if __name__ == "__main__":
    main()
