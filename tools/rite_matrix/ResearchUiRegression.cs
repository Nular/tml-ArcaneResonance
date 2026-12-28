using System;
using System.Linq;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Research;
using Microsoft.Xna.Framework;

internal static class ResearchUiRegression
{
	internal static void Run(Action<string, bool> check)
	{
		var panel = new ResearchPanel();
		var table = new ResearchTableEntity { Note = ResearchData.NoteIndex(ResearchIds.NoteMirror) };
		var player = new ArcanePlayer();
		table.Board[0] = 2;
		int locked = ResearchData.NoteIndex(ResearchIds.NoteGlyphsForms);
		int learned = ResearchData.NoteIndex(ResearchIds.NoteMountain);
		player.Unlock(ResearchIds.NoteMountain);
		check("研究桌查看未开放的笔记时不请求换盘，也不能误改原盘",
			!panel.Inspect(table, locked, player) && panel.ActiveBoard(table) == null);
		check("回看已学的笔记后可以继续解原来的棋盘",
			!panel.Inspect(table, learned, player) && panel.ActiveBoard(table) == null &&
			!panel.Inspect(table, table.Note, player) && panel.ActiveBoard(table) == table.CurrentNote && table.Board[0] == 2);
		player.Unlock(ResearchIds.NoteGlyphsFirst);
		check("前置满足后可以换盘，只有服务器确认后才能落子",
			panel.Inspect(table, locked, player) && panel.ActiveBoard(table) == null);
		table.Note = locked;
		check("新棋盘与选中笔记匹配后开放操作", panel.ActiveBoard(table)?.Id == ResearchIds.NoteGlyphsForms);

		foreach (Point screen in new[] { new Point(1366, 768), new Point(942, 529), new Point(758, 426), new Point(540, 426) }) {
			foreach (int line in new[] { 24, 30 }) {
				var desk = new ResearchDeskLayout(screen, line);
				var bounds = new Rectangle(0, 0, desk.Panel.Width, desk.Panel.Height);
				var zones = new[] { desk.Tray, desk.Sheet, desk.Scrap, desk.Complete, desk.Assist, desk.Synthesis, desk.PaletteTray };
				bool inside = new Rectangle(0, 0, screen.X, screen.Y).Contains(desk.Panel) && zones.All(zone => bounds.Contains(zone));
				bool separate = zones.SelectMany((zone, i) => zones.Skip(i + 1).Select(other => !zone.Intersects(other))).All(x => x);
				check($"研究桌 {screen.X}×{screen.Y} 行高 {line}，笔记、棋盘和按钮都放得下",
					inside && separate && desk.Scrap.Height >= 2 * line + 23 && desk.Sheet.Contains(desk.Controls)
					&& desk.Sheet.Contains(desk.Clear) && !desk.Clear.Intersects(desk.Controls) && !desk.Clear.Intersects(desk.Board));

				float hex = ResearchDeskLayout.HexSize(desk.Board.Width, desk.Board.Height);
				check($"研究桌 {screen.X}×{screen.Y} 行高 {line}，37 个棋格可点击",
					hex >= 11f && Enumerable.Range(0, HexBoard.Count).All(i => {
						Vector2 offset = HexBoard.ToPixel(i, hex);
						return Math.Abs(offset.X) + hex <= desk.Board.Width / 2f &&
							Math.Abs(offset.Y) + hex <= desk.Board.Height / 2f && HexBoard.FromPixel(offset, hex) == i;
					}));

				Rectangle tray = desk.PaletteTray;
				tray.Inflate(-4, -4);
				const int count = 18;
				var palette = new ResearchPaletteLayout(tray, count);
				check($"研究桌 {screen.X}×{screen.Y} 行高 {line}，魔素和库存各占一格、两排都可点击",
					Enumerable.Range(0, count).All(i => {
						Rectangle cell = palette.Cell(i);
						Rectangle icon = palette.Icon(cell);
						Rectangle amount = palette.Amount(cell);
						return tray.Contains(cell) && cell.Contains(icon) && cell.Contains(amount) && !icon.Intersects(amount)
							&& amount.Width >= 24 && palette.Hit(icon.Center) == i && palette.Hit(amount.Center) == i
							&& palette.Hit(new Point(cell.Right - 1, cell.Bottom - 1)) == i;
					}) && palette.Hit(new Point(tray.Right, tray.Center.Y)) == -1);
			}
		}

		var odd = new ResearchPaletteLayout(new Rectangle(100, 200, 680, 60), 19);
		check("魔素种类是奇数时，第二排最后一个空位不会选中别的魔素",
			odd.Hit(odd.Cell(18).Center) == 18 && odd.Hit(odd.Cell(19).Center) == -1);
	}
}
