using System;
using ArcaneResonance.Content.Hammers;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Common;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Content.Codex;
using ArcaneResonance.Content.Debug;
using ArcaneResonance.Content.Glyphs;
using ArcaneResonance.Content.Glyphs.UI;
using ArcaneResonance.Content.Research.Insight;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameInput;
using Terraria.ModLoader;

internal static class UiRegression
{
	internal static void Run(Action<string, bool> check)
	{
		int[] lanes = Enum.GetValues<GlyphKind>().Select(kind => GlyphTable.All.Count(g => g.Kind == kind)).ToArray();
		check($"六类字形均有入口，共 {lanes.Sum()} 个字形", lanes.Length == AssemblyLayout.Lanes && lanes.All(n => n > 0));
		var sizes = new (int w, int h, float scale)[] {
			(1366, 768, 1), (1366, 768, 1.45f), (1920, 1080, 1), (1920, 1080, 1.45f),
			(1280, 720, 1.5f), (800, 600, 1), (1366, 768, 1.8f), (2560, 1440, 1.25f)
		};
		bool hardmode = Main.hardMode, boss1 = NPC.downedBoss1, boss2 = NPC.downedBoss2, boss3 = NPC.downedBoss3;
		try {
			NPC.downedBoss1 = NPC.downedBoss2 = NPC.downedBoss3 = false;
			foreach (var (width, height, scale) in sizes) {
				int w = (int)(width / scale), h = (int)(height / scale);
				Rectangle box = VigilUI.Bounds(new Point(w, h));
				int span = box.Width - 60;
				Rectangle save = VigilUI.Cell(box, span - 158, 369, 158);
				Rectangle lastChoice = VigilUI.Cell(box, 3 * (span / 4), 225, span / 4 - 5, 43);
				check($"{width}×{height} / {scale} 战锤末格和确认键均在屏内",
					new Rectangle(0, 0, w, h).Contains(box) && box.Contains(save) && box.Contains(lastChoice)
					&& lastChoice.Bottom < save.Top && save.Height >= 36);
				Rectangle menu = DebugSearch.Bounds(new Point(w, h));
				check($"{width}×{height} / {scale} 调试菜单在屏内，宽屏时让出角色",
					new Rectangle(0, 0, w, h).Contains(menu) && menu.Width >= 340 && menu.Height >= 300
					&& (w < 784 || menu.Left > w / 2 + 20));
				foreach (int font in new[] { 24, 30 }) {
					string tag = $"{width}×{height} / {scale} 行高 {font}";
					CodexLayout book = CodexLayout.Fit(w, h, font);
					check(tag + " 图录四行分类、图标换行、正文和书签", BookFits(book, w, h));
					int count = 0;
					string failure = null;
					// Two tier-one progression states, then each binding tier with a short and long page label.
					for (int state = 0; state <= 8; state++) {
						Main.hardMode = state > 0;
						int tier = Math.Max(state, 1);
						int open = SpellBalance.SlotsNow(tier);
						int rows = Math.Min(open + 1, SpellBalance.Slots);
						int cells = SpellBalance.PageCapacityNow(tier);
						foreach (int label in new[] { 48, 84 }) {
							AssemblyLayout board = AssemblyLayout.Fit(w, h, font, rows, cells,
								SpellBalance.PageHeadSlotsFor(tier), SpellBalance.SealSlotsFor(tier), label, lanes.Max());
							string problem = BoardProblem(board, w, h, rows, open, cells, lanes);
							if (problem != null)
								failure ??= $"阶 {tier}，{rows} 行，页码宽 {label}，{problem}";
							count++;
						}
					}
					check($"{tag} 拼装面板 {count} 种，{failure ?? "所有页、字形、印位和预览可达"}", failure == null);
				}
			}
		}
		finally {
			Main.hardMode = hardmode;
			NPC.downedBoss1 = boss1;
			NPC.downedBoss2 = boss2;
			NPC.downedBoss3 = boss3;
		}

		var small = AssemblyLayout.Fit(942, 529, 30, 6, 12, 2, 2, 84, lanes.Max());
		var large = AssemblyLayout.Fit(1920, 1080, 30, 6, 12, 2, 2, 84, lanes.Max());
		check("短屏侧栏保留六行，大屏六栏展开", small.Compact && !large.Compact && small.Label(5).Bottom < small.PreviewY);
		check("相邻格的交界只命中后一个格", AssemblyLayout.Hit(small.Cell(0, 3), new Point(small.Cell(0, 3).Left - 2, small.Cell(0, 3).Center.Y))
			&& !AssemblyLayout.Hit(small.Cell(0, 2), new Point(small.Cell(0, 3).Left - 2, small.Cell(0, 3).Center.Y)));
		check("书宽 640 时每行摆放四件物品", CodexLayout.Fit(942, 529, 30).ItemColumns == 4);
		check("第四、五、六页分别在装订 2、4、6 阶保证开放", GlyphLayout.UnlockTier(3) == 2 &&
			GlyphLayout.UnlockTier(4) == 4 && GlyphLayout.UnlockTier(5) == 6);
		Scaling(check);
		DebugMenuSearch(check);

		// Register the player accumulator a real client would use when pricing each release.
		var content = typeof(ModContent).Assembly.GetType("Terraria.ModLoader.ContentInstance`1")
			.MakeGenericType(typeof(LimitAccumulator)).GetProperty("Instance", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		object previous = content.GetValue(null);
		Player player = Main.LocalPlayer;
		FieldInfo mods = typeof(Player).GetField("modPlayers", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
		object original = mods.GetValue(player);
		try {
			var limits = new LimitAccumulator();
			content.SetValue(null, limits);
			mods.SetValue(player, new ModPlayer[] { limits });
			Inspection(check);
		}
		finally {
			mods.SetValue(player, original);
			content.SetValue(null, previous);
		}
	}

	private static void DebugMenuSearch(Action<string, bool> check)
	{
		var search = new DebugSearch(new (string, string)[] {
			("切换白天 / 夜晚", "ToggleTime"), ("开关装订 3–6 阶", "RebindStagesAll"),
			("唤陨：给暮帘材料", null), ("暮帘：全套（材料）", null), ("暮帘：召唤 Boss", null)
		}, 1);
		bool Finds(string query, params int[] expected)
		{
			search.Filter(query);
			return search.Matches.SequenceEqual(expected);
		}
		check("调试菜单空搜索列出全部，高亮停在当前动作", Finds("  ", 0, 1, 2, 3, 4) && search.Cursor == 1);
		check("调试菜单多个词都要命中，名字开头命中的排前", Finds("暮帘", 3, 4, 2) && search.Cursor == 3 && Finds("材料 暮帘", 2, 3));
		check("调试菜单忽略标点、全角半角和大小写", Finds("暮帘:全套(材料)", 3) && Finds("暮帘全套", 3) && Finds("ｂｏｓｓ", 4));
		check("调试菜单能用内置模式的英文名找到", Finds("rebindstages", 1));
		check("调试菜单没有匹配时不留可执行项", Finds("不存在") && search.Cursor == -1);
		search.Move(1);
		bool none = search.Cursor == -1;
		search.Filter("暮帘");
		search.Move(-1);
		bool top = search.Cursor == 3;
		search.Move(9);
		check("调试菜单方向键停在首尾", none && top && search.Cursor == 2 && search.Current == 1);
	}

	private static bool BookFits(CodexLayout book, int w, int h) =>
		book.Top >= 0 && book.Top + book.Height <= h - 20 && (w - book.Width) / 2 >= CodexBook.Overhang
		&& book.TreeHeight >= 4 * (book.Line + 10) && book.SearchY + book.SearchHeight < book.WellY
		&& book.WellY + book.WellHeight < book.RibbonY && book.RibbonY + book.RibbonHeight <= book.Height - CodexLayout.Bottom
		&& book.ArticleHeight >= 120 && book.RuleY >= 14 + 2 * book.Line
		&& book.ItemColumns * CodexLayout.ItemPitch <= book.ArticleWidth;

	private static string BoardProblem(AssemblyLayout b, int w, int h, int rows, int open, int capacity, int[] lanes)
	{
		if (b.PanelWidth > w - 16 || b.PanelTop < 0 || b.PanelTop + b.PanelHeight > h - 10)
			return "外框出屏";
		if (b.PreviewLines < 1 || b.PreviewY + (b.PreviewLines + 1) * b.Line > b.Height ||
			b.Pager(-1).Intersects(b.Pager(1)) || b.Pager(1).Right > b.Width ||
			b.PauseButton.Left < b.LabelWidth || b.PauseButton.Right > b.Width || b.PauseButton.Top < b.PreviewY ||
			b.PauseButton.Bottom > b.PreviewY + b.Line)
			return "预览或翻页按钮越界";
		if (b.CellSize < 18 || b.PaletteStride < 22 || b.RowHeight < b.Line)
			return "格子或页码过小";

		var area = new Rectangle(0, 0, b.Width, b.PreviewY - 4);
		var targets = new List<Rectangle>();
		bool Add(Rectangle rect)
		{
			if (!area.Contains(rect) || targets.Any(r => r.Intersects(rect)))
				return false;
			targets.Add(rect);
			return true;
		}
		for (int s = 0; s < rows; s++) {
			if (!Add(b.Label(s)))
				return "页码重叠";
			if (s >= open)
				continue;
			for (int c = -b.Seals; c < capacity; c++) {
				Rectangle cell = c < 0 ? b.Seal(s, c + b.Seals) : b.Cell(s, c);
				if (!AssemblyLayout.Hit(cell, cell.Center) || cell.Bottom + 9 >= b.Label(s).Bottom)
					return "格子或触发线越过本行";
				cell.Inflate(2, 2);
				if (!Add(cell))
					return "格子点击区域重叠";
			}
		}
		for (int lane = 0; lane < lanes.Length; lane++)
			if (!Add(b.Tab(lane)))
				return "分类和页格重叠";
		int fixedTargets = targets.Count;
		for (int lane = 0; lane < lanes.Length; lane++) {
			if (b.Compact)
				targets.RemoveRange(fixedTargets, targets.Count - fixedTargets);
			for (int i = 0; i < lanes[lane]; i++)
				if (!Add(b.Glyph(lane, i)))
					return $"第 {lane + 1} 栏第 {i + 1} 格不可达";
		}
		return null;
	}

	// Use the actual tML coordinate transform without creating a game window or initializing a graphics device.
	private static void Scaling(Action<string, bool> check)
	{
		var scale = typeof(Main).GetField("_uiScaleUsed", BindingFlags.NonPublic | BindingFlags.Static);
		float original = Main.UIScale;
		var before = (Main.screenWidth, Main.screenHeight, Main.mouseX, Main.mouseY);
		try {
			foreach (float zoom in new[] { 1f, 1.45f, 1.8f }) {
				scale.SetValue(null, zoom);
				Main.screenWidth = 1366;
				Main.screenHeight = 768;
				Main.mouseX = 683;
				Main.mouseY = (int)(55 * zoom);
				PlayerInput.CacheOriginalScreenDimensions();
				PlayerInput.CacheMousePositionForZoom();
				PlayerInput.SetZoom_UI();
				Point expected = new((int)(1366 / zoom), (int)(768 / zoom));
				bool centered = InsightHud.Over();
				Main.mouseX += 30;
				check($"UI 缩放 {zoom}，洞见中心可悬停，外侧不拦点击", centered && !InsightHud.Over() &&
					new Point(Main.screenWidth, Main.screenHeight) == expected && UiDraw.ScreenSize.ToPoint() == expected);
				PlayerInput.SetZoom_Unscaled();
				check($"UI 缩放 {zoom}，在世界坐标阶段打开面板也只换算一次", UiDraw.ScreenSize.ToPoint() == expected);
			}
		}
		finally {
			scale.SetValue(null, original);
			(Main.screenWidth, Main.screenHeight, Main.mouseX, Main.mouseY) = before;
			PlayerInput.CacheOriginalScreenDimensions();
			PlayerInput.CacheMousePositionForZoom();
		}
	}

	private static void Inspection(Action<string, bool> check)
	{
		var book = new GlyphBook();
		book.DebugFill(1, new[] {
			new[] { GlyphId.Bolt, GlyphId.Ignite },
			new[] { GlyphId.Bolt, GlyphId.Touch, GlyphId.Strike }
		}, Array.Empty<GlyphId[]>());
		var focus = new PreviewSelection();
		focus.Select(1);
		var releases = PageRules.Preview(book.PageOf(focus.Slot), book.Core, out float dps, out float mana);
		check("查看第二页使用其实际施法数据，第一页仍装备", book.ActiveSlot == 0 && releases.Count == 3 && dps > 0 && mana > 0);
		var first = releases[0];
		Main.LocalPlayer.Limits().AddManaCut(0.35f);
		float discounted = PageRules.RefreshMana(releases, book.Core);
		check("减耗变化时复用施法顺序，逐发耗魔与一轮耗魔同步降低", discounted < mana && releases[0].Mana < first.Mana &&
			ReferenceEquals(first.Plan.Sentences, releases[0].Plan.Sentences));
		Main.LocalPlayer.Limits().ResetEffects();
		check("减耗消退后不需要重开界面", PageRules.RefreshMana(releases, book.Core) == mana && releases[0].Mana == first.Mana);
		focus.Paginate(releases.Count, 1);
		focus.Turn(-1);
		check("单行预览能回看最后一发", focus.Page == 2 && releases[focus.Page].Final);
		focus.Turn(1);
		check("末页向后回到第一发", focus.Page == 0);
		focus.Turn(-1);
		focus.Paginate(releases.Count, 2);
		check("调宽面板后页码仍然有效", focus.PageCount == 2 && focus.Page == 1);
		focus.Select(0);
		check("点击其他书页会回到首发", focus.Page == 0 && focus.Slot == 0);
		focus.Turn(1);
		focus.Paginate(0, 1);
		check("清空草稿不残留旧页码", focus.Page == 0 && focus.PageCount == 1);
	}
}
