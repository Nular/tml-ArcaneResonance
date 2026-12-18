using System;
using Microsoft.Xna.Framework;

namespace ArcaneResonance.Content.Codex
{
	/// <summary>Open book in UI pixels. The list height excludes its frame on both sides.</summary>
	internal readonly record struct CodexLayout(int Width, int Height, int Top, int Line)
	{
		internal const int Inset = 18, Bottom = 26, ItemPitch = 50;
		public int PageWidth => Width / 2 - 6 - Inset;
		public int PageHeight => Height - Inset - Bottom;
		public int ButtonHeight => Math.Max(28, Line + 8);
		public int Gap { get; private init; } = 8;
		public int SearchY => Inset + 12 + ButtonHeight + Gap;
		public int SearchHeight => Line + 8;
		public int WellY => SearchY + SearchHeight + Gap;
		public int RibbonHeight => 2 * Line + 10;
		public int RibbonY => Height - Bottom - RibbonHeight - 12;
		public int WellHeight => RibbonY - Gap - WellY;
		public int TreeHeight => WellHeight - 8;
		public int RuleY => Math.Max(66, 16 + 2 * Line + 8);
		public int ArticleHeight => PageHeight - RuleY - 10 - 16;
		public int ArticleWidth => PageWidth - 28 - 22 - 18;
		public int ItemColumns => Math.Max(1, ArticleWidth / ItemPitch);

		public static CodexLayout Fit(int w, int h, int line)
		{
			int width = Math.Min(Math.Clamp(w - 560, 640, 940), w - 70);
			int height = Math.Clamp(h - 190, 380, 640);
			var book = new CodexLayout(width, height, 0, line);
			// A folded index can consist entirely of category headers, the tallest rows.
			int shortfall = 4 * (line + 10) - book.TreeHeight;
			height = Math.Min(height + Math.Max(0, shortfall), h - 40);
			int free = h - height;
			int top = Math.Min(free - 20, Math.Max(70, (int)(free * 0.42f)));
			book = book with { Height = height, Top = top };
			int missing = Math.Max(0, 4 * (line + 10) - book.TreeHeight);
			return book with { Gap = Math.Max(1, 8 - (missing + 2) / 3) };
		}
	}
}
