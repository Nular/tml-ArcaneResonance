"""M3-g3: rebuilds Content/Glyphs/GlyphRunes.png as the first 20 original frames (ids 8-27) plus 4 blank reserved
frames (ids 28-31: ray/orbit/summon/phase, m3-systems 5.2, not implemented yet) plus 7 new control/trigger glyph
runes (ids 32-38, m3-glyph-combo 2.3). GlyphRunes.Draw indexes this sheet by frame = id - FxTextures.RuneCount (8)
with NO gap tolerance, so the ids-28-31 gap must be real blank frames, not skipped — fixed after the first version
of this script wrongly appended the 7 new icons straight after frame 19, landing them under ids 28-34 instead of
32-38. Same style as the sheet already has: pure white (255,255,255,255) 1px strokes on a transparent background,
alpha only 0 or 255 (pixel-guide.md rule 3).
Run once from the repo root: python tools/art/g3_control_runes.py
"""
from PIL import Image, ImageDraw

SRC = "Content/Glyphs/GlyphRunes.png"
FRAME = 16
ORIGINAL_FRAMES = 20  # ids 8-27, untouched
RESERVED_GAP = 4  # ids 28-31: not implemented yet, blank
NEW_FRAMES = 7  # ids 32-38
WHITE = (255, 255, 255, 255)


def hard_alpha(im):
	px = im.load()
	for y in range(im.height):
		for x in range(im.width):
			r, g, b, a = px[x, y]
			px[x, y] = (255, 255, 255, 255) if a >= 128 else (0, 0, 0, 0)
	return im


def haste(d):  # 32 疾: one chevron (speed arrow) plus two trailing motion lines
	d.line([(5, 4), (10, 8)], fill=WHITE)
	d.line([(10, 8), (5, 12)], fill=WHITE)
	d.line([(2, 6), (4, 6)], fill=WHITE)
	d.line([(2, 10), (4, 10)], fill=WHITE)


def heavy(d):  # 33 重: a weight/anvil - top bar, stem, flat base
	d.line([(4, 4), (12, 4)], fill=WHITE)
	d.line([(8, 4), (8, 9)], fill=WHITE)
	d.rectangle([4, 9, 12, 12], outline=WHITE)


def double_cast(d):  # 34 双诵: two overlapping squares (copy/duplicate motif)
	d.rectangle([3, 5, 7, 9], outline=WHITE)
	d.rectangle([7, 7, 11, 11], outline=WHITE)


def triple_cast(d):  # 35 三诵: three overlapping squares, same family as 34
	d.rectangle([2, 4, 6, 8], outline=WHITE)
	d.rectangle([5, 6, 9, 10], outline=WHITE)
	d.rectangle([8, 8, 12, 12], outline=WHITE)


def pause(d):  # 36 顿: the "||" pause glyph
	d.rectangle([5, 4, 6, 12], fill=WHITE)
	d.rectangle([9, 4, 10, 12], fill=WHITE)


def trigger(d):  # 37 触发: a target / crosshair reticle
	d.ellipse([3, 3, 12, 12], outline=WHITE)
	d.point([(7, 7), (8, 7), (7, 8), (8, 8)], fill=WHITE)
	d.line([(7, 0), (7, 2)], fill=WHITE)
	d.line([(7, 13), (7, 15)], fill=WHITE)
	d.line([(0, 7), (2, 7)], fill=WHITE)
	d.line([(13, 7), (15, 7)], fill=WHITE)


def timer(d):  # 38 定时: a clock face with hour and minute hands
	d.ellipse([3, 3, 12, 12], outline=WHITE)
	d.line([(7, 7), (7, 4)], fill=WHITE)
	d.line([(7, 7), (10, 8)], fill=WHITE)


DRAWERS = [haste, heavy, double_cast, triple_cast, pause, trigger, timer]


def main():
	current = Image.open(SRC).convert("RGBA")
	original_width = FRAME * ORIGINAL_FRAMES
	base = current.crop((0, 0, original_width, FRAME))  # the known-good first 20 frames, whatever ran before
	total_frames = ORIGINAL_FRAMES + RESERVED_GAP + NEW_FRAMES
	sheet = Image.new("RGBA", (FRAME * total_frames, FRAME), (0, 0, 0, 0))
	sheet.paste(base, (0, 0))
	# ids 28-31: left blank (transparent), reserved for the content group's ray/orbit/summon/phase forms.
	start = original_width + FRAME * RESERVED_GAP
	for i, drawer in enumerate(DRAWERS):
		frame = Image.new("RGBA", (FRAME, FRAME), (0, 0, 0, 0))
		d = ImageDraw.Draw(frame)
		drawer(d)
		frame = hard_alpha(frame)
		sheet.paste(frame, (start + i * FRAME, 0))
	sheet.save(SRC)
	print("saved", sheet.size)


if __name__ == "__main__":
	main()
