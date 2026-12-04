"""M4 T0 0-5: append a PLACEHOLDER 18th frame (Aether, id 17) to Content/UI/Aspects.png.

Frame = id, 40x44 each (ResearchPanel.DrawGem). The placeholder is the Light frame (id 14) pulled toward the Aether colour,
so the tray shows a gem instead of a letter hex. The art session replaces it later (docs/dev/m4/plan.md 4.1: "以太魔素图标").
Run once from the repo root: python tools/art/m4_t0_aether_frame.py (does nothing when the sheet already has 18 frames).
"""
from PIL import Image

SHEET = "Content/UI/Aspects.png"
FW, FH = 40, 44
LIGHT = 14
AETHER = (236, 238, 255)

sheet = Image.open(SHEET).convert("RGBA")
if sheet.size[0] >= 18 * FW:
    print(f"{SHEET} already has {sheet.size[0] // FW} frames, nothing to do")
    raise SystemExit(0)
assert sheet.size == (17 * FW, FH), f"unexpected sheet size {sheet.size}"

frame = sheet.crop((LIGHT * FW, 0, (LIGHT + 1) * FW, FH)).copy()
px = frame.load()
for y in range(FH):
    for x in range(FW):
        r, g, b, a = px[x, y]
        if a == 0:
            continue
        # alpha stays 0 / 255 as in the other frames; colour moves 55% toward the Aether tint
        px[x, y] = tuple(int(c + (t - c) * 0.55) for c, t in zip((r, g, b), AETHER)) + (a,)

out = Image.new("RGBA", (18 * FW, FH), (0, 0, 0, 0))
out.paste(sheet, (0, 0))
out.paste(frame, (17 * FW, 0))
out.save(SHEET)
print(f"wrote {SHEET}: {out.size}, 18 frames")
