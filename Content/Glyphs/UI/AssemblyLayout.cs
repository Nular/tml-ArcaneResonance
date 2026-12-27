using System;
using Microsoft.Xna.Framework;

namespace ArcaneResonance.Content.Glyphs.UI
{
	/// <summary>All positions are in UI pixels. Hit tests and drawing share the same board-relative rectangles.</summary>
	internal readonly record struct AssemblyLayout
	{
		public const int Lanes = 6, Pad = 28, Inset = Pad + 6, HeadGap = 12;
		private const int Gutter = 16;
		public int Width { get; private init; }
		public int Line { get; private init; }
		public int RowX { get; private init; }
		public int RowY { get; private init; }
		public int RowHeight { get; private init; }
		public int LabelWidth { get; private init; }
		public int CellStride { get; private init; }
		public int PaletteStride { get; private init; }
		public int PreviewY { get; private init; }
		public int PreviewLines { get; private init; }
		public int HelpLines { get; private init; }
		public int PanelTop { get; private init; }
		public int Heads { get; private init; }
		public int Seals { get; private init; }

		public int HeadHeight => Math.Max(40, Line + 14);
		public int Height => PreviewY + (1 + PreviewLines + HelpLines) * Line;
		public int PanelHeight => Height + 2 * Pad + HeadHeight + 14;
		public int PanelWidth => Width + 2 * Inset;
		public bool Compact => RowX > 0;
		public int CellSize => CellStride - 4;
		public int RowStart => RowX + LabelWidth + (Seals == 0 ? 0 : Seals * CellStride + HeadGap);
		public int BodyX => RowStart + (Heads == 0 ? 0 : Heads * CellStride + HeadGap);
		private int LaneWidth => Compact ? RowX - Gutter : Width / Lanes;
		private int TabHeight => Line + 4;

		public static AssemblyLayout Fit(int screenWidth, int screenHeight, int fontHeight, int rows, int capacity,
			int heads, int seals, int labelWidth, int longestLane)
		{
			int line = fontHeight + 2;
			int width = Math.Min(860, screenWidth - 24) - 2 * Inset;
			int frame = 2 * Pad + Math.Max(40, line + 14) + 14;
			// Leave 56 above the book for the hotbar where possible. Always keep the summary and a release.
			int available = screenHeight - 80 - frame;
			int footer = 8 + 2 * line;
			int tab = line + 4;
			int x = 0, y = 0, rowHeight = 50, gridBottom = 0;
			int pitch = 38;
			for (; pitch >= 30; pitch--) {
				int cols = Math.Max(1, width / Lanes / pitch);
				gridBottom = tab + ((longestLane + cols - 1) / cols) * pitch;
				y = gridBottom + 6;
				if (y + rows * rowHeight + footer <= available)
					break;
			}
			if (pitch < 30) {
				// A short screen puts one category beside the pages. Reserve the largest category's grid
				// even for an almost empty tab, so switching tabs never moves the drop targets.
				int laneWidth = Math.Min(240, width / 3);
				x = laneWidth + Gutter;
				y = 0;
				int tabs = Lanes / 2 * tab + 4;
				int ideal = Math.Max(rows * rowHeight, tabs + 4 * 38) + footer;
				available = Math.Min(screenHeight - 20 - frame, Math.Max(available, ideal));
				int room = available - footer;
				rowHeight = Math.Max(Math.Max(line + 3, 30), Math.Min(rowHeight, room / rows));
				for (pitch = 38; ; pitch--) {
					int cols = Math.Max(1, laneWidth / pitch);
					gridBottom = tabs + ((longestLane + cols - 1) / cols) * pitch;
					if (gridBottom <= room || pitch == 18)
						break;
				}
			}

			int gaps = (heads > 0 ? HeadGap : 0) + (seals > 0 ? HeadGap : 0);
			int horizontal = (width - x - labelWidth - gaps) / (capacity + seals);
			int stride = Math.Clamp(horizontal, 16, Math.Min(34, rowHeight - 14));
			int previewY = Math.Max(gridBottom, y + rows * rowHeight) + 8;
			int lines = (available - previewY) / line - 1;
			int releases = Math.Clamp(lines, 1, 5);
			int help = Math.Clamp(lines - releases, 0, 4);
			int space = screenHeight - frame - previewY - (releases + help + 1) * line;
			return new AssemblyLayout {
				Width = width, Line = line, RowX = x, RowY = y, RowHeight = rowHeight,
				LabelWidth = labelWidth, CellStride = stride, PaletteStride = pitch,
				PreviewY = previewY, PreviewLines = releases, HelpLines = help,
				PanelTop = Math.Max(0, Math.Min(space - 10, Math.Max(56, (int)(space * 0.38f)))),
				Heads = heads, Seals = seals,
			};
		}

		public Rectangle Tab(int lane) => Compact
			? new Rectangle(lane % 2 * (LaneWidth / 2), lane / 2 * TabHeight, LaneWidth / 2 - 3, TabHeight - 3)
			: new Rectangle(lane * LaneWidth, 0, LaneWidth, TabHeight);

		public Rectangle Glyph(int lane, int index)
		{
			int cols = Math.Max(1, LaneWidth / PaletteStride);
			int x = (Compact ? 0 : lane * LaneWidth) + (LaneWidth - cols * PaletteStride) / 2;
			int y = Compact ? Lanes / 2 * TabHeight + 4 : TabHeight;
			return new Rectangle(x + index % cols * PaletteStride + 2, y + index / cols * PaletteStride + 2,
				PaletteStride - 4, PaletteStride - 4);
		}

		public Rectangle Label(int row) => new(RowX, RowY + row * RowHeight, LabelWidth - 2, RowHeight);
		public Rectangle Seal(int row, int cell) => new(RowX + LabelWidth + cell * CellStride, RowY + row * RowHeight + 4, CellSize, CellSize);
		public Rectangle Cell(int row, int cell)
		{
			int x = cell < Heads ? RowStart + cell * CellStride : BodyX + (cell - Heads) * CellStride;
			return new Rectangle(x, RowY + row * RowHeight + 4, CellSize, CellSize);
		}

		// Only shown on a blocked page, in the space normally used for the rotation summary.
		public Rectangle PauseButton => new(Width - 294, PreviewY, 294, Line);

		public Rectangle Pager(int direction) => new(direction < 0 ? Width - 124 : Width - 32, PreviewY, 32, Line);

		// Half a gutter on each side keeps adjacent cells' click targets disjoint.
		public static bool Hit(Rectangle cell, Point mouse)
		{
			cell.Inflate(2, 2);
			return cell.Contains(mouse);
		}
	}

	/// <summary>Inspection is local to the editor. Changing it must never equip a page or reset its cast cursor.</summary>
	internal struct PreviewSelection
	{
		public int Slot { get; private set; }
		public int Page { get; private set; }
		public int PageCount { get; private set; }

		public void Select(int slot)
		{
			Slot = slot;
			Page = 0;
		}

		public void Paginate(int releases, int perPage)
		{
			PageCount = Math.Max(1, (releases + perPage - 1) / perPage);
			Page = Math.Min(Page, PageCount - 1);
		}

		public void Turn(int direction) => Page = (Page + PageCount + direction) % PageCount;
	}
}
