"""M3 S4: append the 7 new composite-aspect icons (ids 10-16) to Content/UI/Aspects.png.

Order must match AspectRegistry.EnsureBase's registration order (Mist, Crystalline, Decay, Storm,
Light, Spirit, Frost), since ResearchPanel.DrawGem indexes frames by aspect id (frame = id, 40x44 each).
Run once from the repo root: python tools/art/m3_s4_aspects_sheet.py
"""
from PIL import Image

SHEET = "Content/UI/Aspects.png"
ORDER = ["Mist", "Crystalline", "Decay", "Storm", "Light", "Spirit", "Frost"]
FRAME_W, FRAME_H = 40, 44

base = Image.open(SHEET).convert("RGBA")
assert base.size == (10 * FRAME_W, FRAME_H), f"unexpected base size {base.size}"

sheet = Image.new("RGBA", ((10 + len(ORDER)) * FRAME_W, FRAME_H), (0, 0, 0, 0))
sheet.paste(base, (0, 0))
for i, name in enumerate(ORDER):
    icon = Image.open(f"docs/art/m3/Aspects/Aspect_{name}.png").convert("RGBA")
    assert icon.size == (FRAME_W, FRAME_H), f"{name}: unexpected size {icon.size}"
    sheet.paste(icon, ((10 + i) * FRAME_W, 0))

sheet.save(SHEET)
print(f"wrote {SHEET}: {sheet.size}, {10 + len(ORDER)} frames")
