"""T2-G: merge docs/art/m3r3/Glyphs/GlyphRunes_M3.png (14 frames) into Content/Glyphs/GlyphRunes.png.

Frame of glyph id N is N - 8 (see Content/Glyphs/GlyphRunes.cs). The M3 sheet's frames are, in order,
ids 28 29 30 31 39 40 41 42 43 44 45 46 47 48. Run from the repository root.
"""
from PIL import Image

old = Image.open('Content/Glyphs/GlyphRunes.png').convert('RGBA')
m3 = Image.open('docs/art/m3r3/Glyphs/GlyphRunes_M3.png').convert('RGBA')
assert m3.size == (224, 16), m3.size
assert old.size[0] in (496, 656), old.size
ids = [28, 29, 30, 31, 39, 40, 41, 42, 43, 44, 45, 46, 47, 48]
frames = 48 - 8 + 1
out = Image.new('RGBA', (frames * 16, 16), (0, 0, 0, 0))
out.paste(old.crop((0, 0, min(old.size[0], 496), 16)), (0, 0))
for k, i in enumerate(ids):
    out.paste(m3.crop((k * 16, 0, k * 16 + 16, 16)), ((i - 8) * 16, 0))
out.save('Content/Glyphs/GlyphRunes.png')
print(out.size, frames)
