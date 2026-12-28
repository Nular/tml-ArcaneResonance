"""Appends the rune frames of GlyphId 60 (铭痕 Etch) and 61 (引爆 Detonate) to Content/Glyphs/GlyphRunes.png (frame = id - 8).

Same rules as m4b_runes.py: pure white 1 px strokes, alpha only 0 or 255. Run from the repository root: python tools/art/etch_runes.py
The first 52 frames stay as they are, so running it twice gives the same file.
"""
from PIL import Image, ImageDraw

SRC = "Content/Glyphs/GlyphRunes.png"
FRAME = 16
KEEP = 52  # ids 8-59
WHITE = (255, 255, 255, 255)


def etch(d):  # three slanted cuts over an open ring that is not yet full
	d.arc([1, 1, 14, 14], 120, 60, fill=WHITE)
	d.line([(4, 10), (7, 4)], fill=WHITE)
	d.line([(6, 12), (10, 4)], fill=WHITE)
	d.line([(9, 12), (12, 6)], fill=WHITE)


def detonate(d):  # a full core breaking its ring in four directions
	d.ellipse([6, 6, 9, 9], outline=WHITE)
	for box in ([3, 3, 12, 12],):
		for start in (20, 110, 200, 290):
			d.arc(box, start, start + 50, fill=WHITE)
	d.line([(7, 0), (7, 3)], fill=WHITE)
	d.line([(8, 12), (8, 15)], fill=WHITE)
	d.line([(0, 8), (3, 8)], fill=WHITE)
	d.line([(12, 7), (15, 7)], fill=WHITE)
	d.point([(2, 2), (13, 2), (2, 13), (13, 13)], fill=WHITE)


DRAWERS = [etch, detonate]


def main():
	current = Image.open(SRC).convert("RGBA")
	assert current.size[0] >= FRAME * KEEP, current.size
	sheet = Image.new("RGBA", (FRAME * (KEEP + len(DRAWERS)), FRAME), (0, 0, 0, 0))
	sheet.paste(current.crop((0, 0, FRAME * KEEP, FRAME)), (0, 0))
	for i, drawer in enumerate(DRAWERS):
		frame = Image.new("RGBA", (FRAME, FRAME), (0, 0, 0, 0))
		drawer(ImageDraw.Draw(frame))
		sheet.paste(frame, (FRAME * (KEEP + i), 0))
	sheet.save(SRC)
	print("saved", sheet.size)


if __name__ == "__main__":
	main()
