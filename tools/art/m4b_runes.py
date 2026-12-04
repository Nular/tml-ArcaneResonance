"""M4 T2-B: appends the 11 rune frames of GlyphId 49-59 to Content/Glyphs/GlyphRunes.png (frame = id - 8, so frames 41-51).

49 Sunfall (焚日), 50 Starshatter (碎星), 51 NebulaFall (星云坠), 52 Starfall (星陨), 53 PoolSwallow (吞池), 54 Rewind (逆时),
55 VoidStep (虚步), 56 Blindcrowd (群盲), 57 SoulEat (噬灵), 58 Eclipse (星蚀), 59 NameSeal (名之缄).
Same style as the sheet already has: pure white (255,255,255,255) 1 px strokes on a transparent background, alpha only 0 or 255 (pixel-guide.md rule 3).
Placeholders by script (plan 4.1): the art session may redraw them; keep the frame order. Run once from the repository root: python tools/art/m4b_runes.py
It keeps the first 41 frames as they are, so running it twice gives the same file.
"""
from PIL import Image, ImageDraw

SRC = "Content/Glyphs/GlyphRunes.png"
FRAME = 16
KEEP = 41  # ids 8-48
WHITE = (255, 255, 255, 255)


def sunfall(d):  # a small sun over a column of light
	d.ellipse([4, 1, 11, 7], outline=WHITE)
	d.line([(7, 9), (7, 15)], fill=WHITE)
	d.line([(8, 9), (8, 15)], fill=WHITE)
	d.point([(2, 4), (13, 4), (3, 1), (12, 1)], fill=WHITE)
	d.line([(5, 10), (5, 13)], fill=WHITE)
	d.line([(10, 10), (10, 13)], fill=WHITE)


def starshatter(d):  # a four-point star with shards flying off
	d.line([(7, 3), (7, 12)], fill=WHITE)
	d.line([(3, 7), (12, 7)], fill=WHITE)
	d.point([(4, 4), (11, 4), (4, 11), (11, 11), (1, 1), (14, 1), (1, 14), (14, 14)], fill=WHITE)


def nebulafall(d):  # a cloud drawn inward: two arcs and a core
	d.arc([2, 2, 13, 13], 200, 90, fill=WHITE)
	d.arc([5, 5, 10, 10], 20, 290, fill=WHITE)
	d.point([(7, 7), (8, 8), (2, 12), (3, 13), (13, 3), (12, 2)], fill=WHITE)


def starfall(d):  # a falling star: head up right, trail down left
	d.line([(11, 4), (3, 12)], fill=WHITE)
	d.line([(12, 4), (4, 12)], fill=WHITE)
	d.line([(9, 1), (9, 7)], fill=WHITE)
	d.line([(6, 4), (13, 4)], fill=WHITE)
	d.point([(2, 9), (5, 14)], fill=WHITE)


def poolswallow(d):  # a bowl taking in a drop
	d.arc([2, 5, 13, 15], 0, 180, fill=WHITE)
	d.line([(2, 10), (13, 10)], fill=WHITE)
	d.line([(7, 1), (7, 6)], fill=WHITE)
	d.line([(5, 4), (7, 6)], fill=WHITE)
	d.line([(9, 4), (7, 6)], fill=WHITE)
	d.line([(5, 13), (10, 13)], fill=WHITE)


def rewind(d):  # a circle that turns back on itself, arrow head at the left
	d.arc([3, 3, 13, 13], 300, 240, fill=WHITE)
	d.line([(2, 6), (4, 3)], fill=WHITE)
	d.line([(2, 6), (6, 6)], fill=WHITE)
	d.point([(8, 8)], fill=WHITE)
	d.line([(8, 6), (8, 8)], fill=WHITE)
	d.line([(8, 8), (10, 9)], fill=WHITE)


def voidstep(d):  # two squares, the dashes between them: here, then there
	d.rectangle([1, 9, 4, 12], outline=WHITE)
	d.rectangle([11, 3, 14, 6], outline=WHITE)
	d.point([(6, 10), (8, 8), (9, 7)], fill=WHITE)
	d.line([(6, 11), (7, 10)], fill=WHITE)


def blindcrowd(d):  # an eye with a slash through it
	d.arc([1, 4, 14, 12], 180, 360, fill=WHITE)
	d.arc([1, 3, 14, 11], 0, 180, fill=WHITE)
	d.ellipse([6, 6, 9, 9], outline=WHITE)
	d.line([(2, 14), (13, 1)], fill=WHITE)


def souleat(d):  # a wisp with a mouth
	d.line([(7, 1), (4, 6)], fill=WHITE)
	d.line([(7, 1), (10, 6)], fill=WHITE)
	d.arc([3, 5, 11, 13], 0, 180, fill=WHITE)
	d.line([(3, 9), (3, 13)], fill=WHITE)
	d.line([(11, 9), (11, 13)], fill=WHITE)
	d.line([(3, 13), (5, 11), (7, 14), (9, 11), (11, 13)], fill=WHITE)
	d.point([(5, 8), (9, 8)], fill=WHITE)


def eclipse(d):  # a dark disc inside a ring of light
	d.ellipse([2, 2, 13, 13], outline=WHITE)
	d.ellipse([5, 5, 10, 10], fill=WHITE)
	d.point([(7, 0), (7, 15), (0, 7), (15, 7)], fill=WHITE)


def nameseal(d):  # a sealed fold: a band, a drop of wax with a dot
	d.rectangle([2, 3, 13, 12], outline=WHITE)
	d.line([(2, 6), (13, 6)], fill=WHITE)
	d.ellipse([5, 7, 10, 12], outline=WHITE)
	d.point([(7, 9), (8, 9)], fill=WHITE)


DRAWERS = [sunfall, starshatter, nebulafall, starfall, poolswallow, rewind, voidstep, blindcrowd, souleat, eclipse, nameseal]


def hard_alpha(im):
	px = im.load()
	for y in range(im.height):
		for x in range(im.width):
			px[x, y] = WHITE if px[x, y][3] >= 128 else (0, 0, 0, 0)
	return im


def main():
	current = Image.open(SRC).convert("RGBA")
	assert current.size[0] >= FRAME * KEEP, current.size
	sheet = Image.new("RGBA", (FRAME * (KEEP + len(DRAWERS)), FRAME), (0, 0, 0, 0))
	sheet.paste(current.crop((0, 0, FRAME * KEEP, FRAME)), (0, 0))
	for i, drawer in enumerate(DRAWERS):
		frame = Image.new("RGBA", (FRAME, FRAME), (0, 0, 0, 0))
		drawer(ImageDraw.Draw(frame))
		sheet.paste(hard_alpha(frame), (FRAME * (KEEP + i), 0))
	sheet.save(SRC)
	print("saved", sheet.size)


if __name__ == "__main__":
	main()
