using System;
using Microsoft.Xna.Framework;

namespace ArcaneResonance.Content.Research
{
	internal readonly struct ResearchDeskLayout
	{
		public Rectangle Panel { get; }
		public Rectangle Tray { get; }
		public Rectangle Sheet { get; }
		public Rectangle Board { get; }
		public Rectangle Controls { get; }
		public Rectangle PaletteTray { get; }
		public Rectangle Scrap { get; }
		public Rectangle Complete { get; }
		public Rectangle Assist { get; }
		public Rectangle Clear { get; }
		public Rectangle Synthesis { get; }
		public int Pad { get; }
		public int ButtonHeight { get; }

		public ResearchDeskLayout(Point screen, int line)
		{
			int width = Math.Min(Math.Clamp(screen.X - 40, 640, 774), screen.X - 16);
			int height = Math.Min(Math.Clamp(screen.Y - 130, 440, 548), screen.Y - 60);
			int top = Math.Max(0, Math.Min(Math.Max(56, (int)((screen.Y - height) * 0.38f)), screen.Y - height - 8));
			Panel = new Rectangle((screen.X - width) / 2, top, width, height);

			Pad = height < 460 || width < 640 ? 16 : 24;
			const int gap = 8;
			ButtonHeight = Math.Max(28, line + 6);
			int content = width - 2 * Pad;
			int left = Math.Min(152, (int)(content * 0.22f));
			int right = Math.Min(226, (int)(content * 0.32f));
			int sheetWidth = content - left - right - 2 * gap;
			int mainTop = Pad + ButtonHeight + gap;
			int paletteHeight = 8 + 2 * Math.Max(26, line + 4);
			int mainBottom = height - Pad - paletteHeight - gap;
			int detailX = width - Pad - right;
			int controlsHeight = Math.Max(ButtonHeight, (int)MathF.Ceiling(line * 0.85f) * 2);
			Tray = new Rectangle(Pad, mainTop, left, mainBottom - mainTop);
			Sheet = new Rectangle(Tray.Right + gap, mainTop, sheetWidth, Tray.Height);
			Board = new Rectangle(Sheet.X, Sheet.Y, Sheet.Width, Sheet.Height - controlsHeight - gap);
			int clearWidth = Math.Clamp(sheetWidth / 2, 68, 116);
			Clear = new Rectangle(Sheet.Right - clearWidth - 8, mainBottom - ButtonHeight - 6, clearWidth, ButtonHeight);
			Controls = new Rectangle(Sheet.X + 8, Board.Bottom, Clear.X - Sheet.X - 14, controlsHeight);
			int assistTop = mainBottom - ButtonHeight;
			int completeTop = assistTop - ButtonHeight - 5;
			Scrap = new Rectangle(detailX, mainTop, right, completeTop - gap - mainTop);
			Complete = new Rectangle(detailX, completeTop, right, ButtonHeight);
			Assist = new Rectangle(detailX, assistTop, right, ButtonHeight);
			Synthesis = new Rectangle(detailX, Pad, right, ButtonHeight);
			PaletteTray = new Rectangle(Pad, mainBottom + gap, content, paletteHeight);
		}

		public static float HexSize(float width, float height)
		{
			float fullWidth = MathF.Sqrt(3f) * (2 * HexBoard.Radius + 1);
			float fullHeight = 3f * HexBoard.Radius + 2f;
			return Math.Clamp(Math.Min((width - 12f) / fullWidth, (height - 12f) / fullHeight), 1f, ResearchPanel.HexSize);
		}
	}

	/// <summary>The icon and number share a cell. Drawing and hit-testing use the same grid.</summary>
	internal readonly struct ResearchPaletteLayout
	{
		private readonly Rectangle area;
		private readonly int columns, count;

		public ResearchPaletteLayout(Rectangle area, int count)
		{
			this.area = area;
			this.count = count;
			columns = Math.Max(1, (count + 1) / 2);
		}

		public Rectangle Cell(int index)
		{
			int column = index % columns, row = index / columns;
			int x = area.X + column * area.Width / columns;
			int y = area.Y + row * area.Height / 2;
			return new Rectangle(x, y, area.X + (column + 1) * area.Width / columns - x,
				area.Y + (row + 1) * area.Height / 2 - y);
		}

		public Rectangle Icon(Rectangle cell)
		{
			// Leave at least 24 pixels for the amount on compact screens.
			int width = Math.Max(1, Math.Min(24, Math.Min(cell.Width / 2 - 4, cell.Width - 32)));
			return new Rectangle(cell.X + 2, cell.Y, width, cell.Height);
		}

		public Rectangle Amount(Rectangle cell)
		{
			Rectangle icon = Icon(cell);
			return new Rectangle(icon.Right + 3, cell.Y, Math.Max(1, cell.Right - icon.Right - 6), cell.Height);
		}

		public int Hit(Point mouse)
		{
			for (int i = 0; i < count; i++)
				if (Cell(i).Contains(mouse))
					return i;
			return -1;
		}
	}
}
