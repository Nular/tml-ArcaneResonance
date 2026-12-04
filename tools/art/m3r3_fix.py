"""M3 R3 rework (2 images): grove leaf block without the fish-scale repeat, taller tuning tower item.

Run from the repo root:  python tools/art/m3r3_fix.py
Writes docs/art/m3r3/Grove/GroveLeafTile.png and Tuning/TuningTowerItem.png (sources), copies them over the matching
Content/World files, and draws docs/art/preview/m3r3-fix-before-after.png. Does not build.
"""
import shutil
from pathlib import Path
from PIL import Image
import m3r3_lib as L
import m3r3_tuning as T
from m3r3_lib import ROOT, P3, A, up, load

CONTENT = ROOT / "Content/World"
PREV = ROOT / "docs/art/preview"
SHAPE = ["....##....", "..######..", ".########.", "##########", "##########"]


def tower_item_tall():
    rows = T.TOWER[:18] + T.TOWER[22:32]          # 5 shaft rows instead of 1: +4 art px (8 px) of body, orb and plinth untouched
    return up(A(rows, "tower_item_tall", T.tower_pal(2)))


def from_head(rel):
    import io, subprocess
    data = subprocess.run(["git", "show", "HEAD:" + rel], cwd=ROOT, capture_output=True, check=True).stdout
    return Image.open(io.BytesIO(data)).convert("RGBA")


def main():
    old_leaf = from_head("Content/World/Grove/GroveLeafTile.png")
    old_item = from_head("Content/World/Tuning/TuningTowerItem.png")
    leaf = L.terrain_sheet(T.leaf_painter, 31)
    item = tower_item_tall()
    assert leaf.size == (288, 270) and item.size == (32, 56), (leaf.size, item.size)
    L.check(leaf, "leaf"); L.check(item, "item")
    for im, src, dst in ((leaf, "Grove/GroveLeafTile.png", "Grove/GroveLeafTile.png"), (item, "Tuning/TuningTowerItem.png", "Tuning/TuningTowerItem.png")):
        p = L.OUT / src
        im.save(p)
        im.save(CONTENT / dst)
        print("wrote", p.relative_to(ROOT), "and Content/World/" + dst, im.size)
    # before / after: leaf landscape mock at 1x and 3x, tower item next to the placed tower frame, 1x and 3x
    tower = load(CONTENT / "Tuning/TuningTowerTile.png").crop((0, 144, 36, 216))
    ex = L.terrain_mock
    ours = [("leaf before", ex(old_leaf, SHAPE)), ("leaf after", ex(leaf, SHAPE)), ("item before", old_item), ("item after", item), ("placed tower", tower)]
    L.comparison(PREV / "m3r3-fix-before-after.png", ours, [], rows=((1, 0), (1, 2), (3, 0), (3, 1)), wrap=1500)
    # the full leaf sheet too, so the edge frames can be judged
    sheet = Image.new("RGBA", (leaf.width * 2 + 12, leaf.height), (60, 60, 70, 255))
    sheet.alpha_composite(old_leaf, (0, 0)); sheet.alpha_composite(leaf, (leaf.width + 12, 0))
    sheet.save(L.OUT / "_sheet.png")


if __name__ == "__main__":
    main()
