using System;
using System.Collections.Generic;
using System.Linq;
using ArcaneResonance.Common;
using ArcaneResonance.Content.Ritual;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent.UI.Elements;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;

namespace ArcaneResonance.Content.Codex
{
	/// <summary>
	/// The codex window, drawn as an open book (M3-UI): the tree of categories and pages on the left page, the page text on the right,
	/// category bookmarks on the right edge. It is centred, sized to leave the hotbar, minimap and life/mana bars free, and every
	/// element has its own pixel slot (no element is placed over another one). Keywords in the text are links with a hover card.
	/// The text structure (which headings exist) comes from the hjson: a blank UI.What / UI.How / ... key means no heading.
	/// </summary>
	public sealed class CodexPanel : UIState
	{
		internal enum Kind { Heading, Para, Lore, Warn, Link, Icons, Step, Tree, Spread, Diagram }

		internal sealed record Block(Kind Kind, string Text = null, Color? Color = null, string Link = null, int[] Items = null, bool Done = false);

		private const int PageInset = CodexLayout.Inset;
		private CodexLayout layout;
		private Point laidFor;

		private CodexBook root;
		private UIList tree, article;
		private InkScrollbar treeBar, articleBar;
		private CodexNextLine nextLine;
		private CodexSearchBox search;
		private BrassButton backBtn, homeBtn;
		private CodexSeal seal;
		private CodexTabs tabs;
		private PillarSpreadView spread;
		private CodexHeaderIcon headIcon;
		private InkLabel headTitle, headCrumb;

		private readonly List<string> history = new();
		private readonly HashSet<string> folded = new();
		private string current;
		private int treeSig = int.MinValue, articleSig = int.MinValue;
		private bool layoutDone;
		private float headRoom;

		public string Current => current;

		public override void OnInitialize()
		{
			root = new CodexBook();
			root.HAlign = 0.5f;
			root.SetPadding(0f);
			Append(root);

			root.Title = new InkLabel(CodexText.Get("UI.Title"), 1f, Ink.Text, bold: true);
			root.Append(root.Title);

			homeBtn = Button(CodexText.Get("UI.Home"), () => Go(CodexRegistry.Get("guide.home")?.Id, true));
			backBtn = Button(CodexText.Get("UI.Back"), Back);

			search = new CodexSearchBox(CodexText.Get("UI.Search"));
			root.Append(search);

			tree = new UIList { ListPadding = 0f };
			tree.ManualSortMethod = _ => { };
			root.Append(tree);
			treeBar = new InkScrollbar(tree);
			tree.SetScrollbar(treeBar);
			root.Append(treeBar);

			nextLine = new CodexNextLine();
			nextLine.OnLeftClick += (_, _) => {
				if (CodexNext.Find(Main.LocalPlayer, out CodexEntry e, out CodexStep next))
					Go(e.Id == current ? next.Target(Main.LocalPlayer) ?? e.Id : e.Id, true);
			};
			root.Append(nextLine);

			headIcon = new CodexHeaderIcon();
			root.Append(headIcon);
			headTitle = new InkLabel("", 1f, Ink.Text, bold: true);
			root.Append(headTitle);
			headCrumb = new InkLabel("", 1f, Ink.Soft);
			root.Append(headCrumb);

			article = new UIList { ListPadding = 0f };
			article.ManualSortMethod = _ => { };
			root.Append(article);
			articleBar = new InkScrollbar(article);
			article.SetScrollbar(articleBar);
			root.Append(articleBar);

			tabs = new CodexTabs(cat => {
				CodexPlayer cp = Main.LocalPlayer.GetModPlayer<CodexPlayer>();
				CodexEntry first = CodexRegistry.Entries.FirstOrDefault(e => e.Category == cat && cp.IsVisible(e.Id));
				if (first != null)
					Go(first.Id, true);
			});
			root.Append(tabs);

			seal = new CodexSeal();
			seal.OnLeftClick += (_, _) => CodexUISystem.Close();
			root.Append(seal);
		}

		private BrassButton Button(string text, Action click)
		{
			var b = new BrassButton(text) { Scale = 1f };
			b.OnLeftClick += (_, _) => {
				SoundEngine.PlaySound(SoundID.MenuTick);
				click();
			};
			root.Append(b);
			return b;
		}

		private static void Place(UIElement e, float x, float y, float w, float h)
		{
			e.Left.Set(x, 0f);
			e.Top.Set(y, 0f);
			e.Width.Set(w, 0f);
			e.Height.Set(h, 0f);
		}

		/// <summary>Size of the window from the current UI size: wide enough to read, narrow enough to keep the HUD clear.</summary>
		public void Relayout()
		{
			laidFor = UiDraw.ScreenSize.ToPoint();
			int lh = (int)MathF.Ceiling(UiDraw.LineHeight(1f));
			layout = CodexLayout.Fit(laidFor.X, laidFor.Y, lh);
			int W = layout.Width, H = layout.Height;
			root.Width.Set(W, 0f);
			root.Height.Set(H, 0f);
			root.Top.Set(layout.Top, 0f);

			int pw = layout.PageWidth, ph = layout.PageHeight;
			var pageL = new Rectangle(PageInset, PageInset, pw, ph);
			var pageR = new Rectangle(W - PageInset - pw, PageInset, pw, ph);
			root.PageL = pageL;
			root.PageR = pageR;
			root.Spine = new Rectangle(W / 2 - 8, PageInset, 16, ph);

			// left page: title row, search, list well, next-step ribbon
			// All text is drawn at scale 1 (whole-pixel glyphs); every height below follows the measured line height.
			int lx = pageL.X + 20, lw = pageL.Width - 20 - 28;
			int bh = layout.ButtonHeight;
			int backW = (int)MathF.Ceiling(UiDraw.Width(backBtn.Text, 1f)) + 22, homeW = (int)MathF.Ceiling(UiDraw.Width(homeBtn.Text, 1f)) + 22;
			root.Title.SetText(UiDraw.Ellipsize(CodexText.Get("UI.Title"), lw - backW - homeW - 18, 1f));
			Place(root.Title, lx, pageL.Y + 12 + (bh - lh) / 2, UiDraw.Width(root.Title.Text, 1f), lh);
			Place(backBtn, lx + lw - backW, pageL.Y + 12, backW, bh);
			Place(homeBtn, lx + lw - backW - 6 - homeW, pageL.Y + 12, homeW, bh);
			Place(search, lx, layout.SearchY, lw, layout.SearchHeight);
			root.Well = new Rectangle(lx, layout.WellY, lw, layout.WellHeight);
			Place(tree, lx + 4, layout.WellY + 4, lw - 8 - 16, layout.TreeHeight);
			Place(treeBar, lx + lw - 4 - 14, layout.WellY + 4, 14f, layout.TreeHeight);
			Place(nextLine, lx, layout.RibbonY, lw, layout.RibbonHeight);

			// right page: header (icon, title, category), rule, scrolling text
			int rx = pageR.X + 28, rw = pageR.Width - 28 - 22;
			headRoom = rw - 54;
			Place(headIcon, rx, pageR.Y + 14, 44f, 44f);
			Place(headTitle, rx + 54, pageR.Y + 12, headRoom, lh);
			Place(headCrumb, rx + 54, pageR.Y + 14 + lh, headRoom, lh);
			int ruleY = layout.RuleY;
			root.Rule = new Rectangle(rx, pageR.Y + ruleY, rw, 2);
			int ty = pageR.Y + ruleY + 10, th = layout.ArticleHeight;
			Place(article, rx, ty, layout.ArticleWidth, th);
			Place(articleBar, rx + rw - 14, ty, 14f, th);

			Place(tabs, W - 7, 44f, 24f, H - 88f);
			Place(seal, W - 36, 2f, 28f, 28f);

			Recalculate();
			PlaceSpread();
			layoutDone = true;
			treeSig = articleSig = int.MinValue;
		}

		/// <summary>M5 B: opens the four-pillar spread over the book (see <see cref="PillarSpreadView"/>). Closed again by its own button or when the book is opened anew.</summary>
		public void OpenSpread()
		{
			if (!layoutDone)
				return;
			spread ??= new PillarSpreadView(CloseSpread);
			root.Spread = spread;
			if (spread.Parent == null)
				root.Append(spread);
			PlaceSpread();
		}

		public void CloseSpread()
		{
			if (spread?.Parent != null)
				root.RemoveChild(spread);
		}

		private void PlaceSpread()
		{
			if (spread?.Parent == null)
				return;
			CalculatedStyle d = root.GetDimensions();
			// the spread is a child of the book, so its position is relative to the book
			Point centre = new((int)(d.Width / 2f), (int)(d.Height / 2f));
			Vector2 screen = UiDraw.UiScreen(this);
			spread.PlaceAround(new Point(centre.X + (int)d.X, centre.Y + (int)d.Y), screen, new Vector2(d.X, d.Y));
		}

		public void OnOpen(string entryId)
		{
			CloseSpread();
			Relayout();
			CodexPlayer cp = Main.LocalPlayer.GetModPlayer<CodexPlayer>();
			cp.Refresh();
			search.Clear();
			current = null;
			history.Clear();
			string id = entryId ?? cp.LastPage;
			if (CodexRegistry.Get(id) == null || !cp.IsVisible(id))
				id = "guide.home";
			if (CodexRegistry.Get(id) == null)
				id = CodexRegistry.Entries.FirstOrDefault()?.Id;
			Go(id, false);
		}

		// ---------- navigation ----------

		public void Go(string id, bool pushCurrent)
		{
			CodexEntry e = CodexRegistry.Get(id);
			CodexPlayer cp = Main.LocalPlayer.GetModPlayer<CodexPlayer>();
			if (e == null || !cp.IsVisible(id)) // a hidden page cannot be opened, not even by a link or the hover key
				return;
			if (pushCurrent && current != null && current != id) {
				history.Add(current);
				if (history.Count > 60)
					history.RemoveAt(0);
			}
			if (!pushCurrent && current == null)
				history.Clear();
			current = id;
			folded.Remove(e.Category);
			cp.LastPage = id;
			UpdateNext(Main.LocalPlayer);
			if (cp.IsOpen(id))
				cp.MarkRead(id);
			treeSig = articleSig = int.MinValue;
			article.Clear();
			articleBar.ViewPosition = 0f;
		}

		private void Back()
		{
			if (history.Count == 0)
				return;
			string id = history[^1];
			history.RemoveAt(history.Count - 1);
			Go(id, false);
		}

		public void ClearHistory() => history.Clear();

		// ---------- update and draw ----------

		public override void Update(GameTime gameTime)
		{
			if (!layoutDone)
				return;
			if (laidFor != UiDraw.ScreenSize.ToPoint() || layout.Line != (int)MathF.Ceiling(UiDraw.LineHeight(1f)))
				Relayout();
			base.Update(gameTime);
			Player player = Main.LocalPlayer;
			CodexPlayer cp = player.GetModPlayer<CodexPlayer>();

			if (FrameClock.UiTick % 10 == 0 || nextLine.Text.Length == 0) // UiTick: GameUpdateCount stops while paused
				UpdateNext(player);

			int sig = HashCode.Combine(cp.OpenCount, cp.SeenCount, cp.UnreadCount, current, search.Text, string.Join(",", folded.OrderBy(f => f)), cp.GateSig);
			if (sig != treeSig) {
				treeSig = sig;
				RebuildTree(cp);
				tabs.Categories = VisibleCategories(cp);
			}
			ShowArticle(player, cp);
			tabs.Active = CodexRegistry.Get(current)?.Category;

			FrameClock.HoldMouse(MouseOnBook(), "ArcaneResonance/Codex");
			backBtn.Enabled = history.Count > 0;
		}

		private bool MouseOnBook()
		{
			CalculatedStyle d = root.GetDimensions();
			Point m = Main.MouseScreen.ToPoint();
			if (spread?.Parent != null && spread.GetDimensions().ToRectangle().Contains(m))
				return true; // the spread may stand partly outside a small book
			return new Rectangle((int)d.X, (int)d.Y, (int)d.Width + CodexBook.Overhang, (int)d.Height).Contains(m);
		}

		/// <summary>Draws the cards last, outside every list, so nothing clips them and they stay on the screen.</summary>
		public override void Draw(SpriteBatch spriteBatch)
		{
			FrameClock.HoldMouse(layoutDone && MouseOnBook()); // M3 R4: vanilla clears it every draw frame
			base.Draw(spriteBatch);
			UiCard.Flush(spriteBatch, GetDimensions().ToRectangle());
		}

		private void UpdateNext(Player player)
		{
			if (CodexNext.Find(player, out CodexEntry route, out CodexStep step)) {
				nextLine.SetText(CodexText.Format("UI.Next", CodexText.Title(route.Id), CodexText.Get($"Entries.{route.Id}.Step.{step.Id}")), false);
			}
			else
				nextLine.SetText(CodexText.Get("UI.NextDone"), true);
		}

		// ---------- tree ----------

		private void RebuildTree(CodexPlayer cp)
		{
			float keep = treeBar.ViewPosition;
			tree.Clear();
			string q = search.Text.Trim();
			if (q.Length > 0) {
				var hits = CodexRegistry.Entries.Where(e => cp.IsVisible(e.Id) && Matches(e, q, cp)).ToList(); // hidden pages are never found
				tree.Add(new CodexTreeRow(CodexText.Format("UI.Found", hits.Count), CodexTreeRow.RowKind.Note));
				foreach (CodexEntry e in hits)
					TreeEntry(e, cp, 0f);
			}
			else {
				foreach (string cat in CodexRegistry.Categories) {
					// the count and the list hold visible pages only; a category with none is not shown
					List<CodexEntry> list = CodexRegistry.Entries.Where(e => e.Category == cat && cp.IsVisible(e.Id)).ToList();
					if (list.Count == 0)
						continue;
					int open = list.Count(e => cp.IsOpen(e.Id));
					int unread = list.Count(e => cp.IsOpen(e.Id) && !cp.IsRead(e.Id));
					bool fold = folded.Contains(cat);
					string category = cat;
					tree.Add(new CodexTreeRow(CodexText.CategoryName(cat), CodexTreeRow.RowKind.Category) {
						Count = $"({open}/{list.Count})",
						Unread = unread > 0,
						Folded = fold,
						Category = cat,
						Click = () => {
							if (!folded.Remove(category))
								folded.Add(category);
							SoundEngine.PlaySound(SoundID.MenuTick);
						},
					});
					if (!fold)
						foreach (CodexEntry e in list)
							TreeEntry(e, cp, 12f);
				}
			}
			tree.Recalculate();
			treeBar.ViewPosition = keep;
		}

		/// <summary>Categories with at least one visible page, in table order: the bookmarks on the right edge.</summary>
		private static List<string> VisibleCategories(CodexPlayer cp) =>
			CodexRegistry.Categories.Where(c => CodexRegistry.Entries.Any(e => e.Category == c && cp.IsVisible(e.Id))).ToList();

		private static bool Matches(CodexEntry e, string q, CodexPlayer cp)
		{
			if (CodexText.Title(e.Id).Contains(q, StringComparison.OrdinalIgnoreCase))
				return true;
			if (!cp.IsOpen(e.Id))
				return false;
			foreach (string block in CodexIndex.TextKeys)
				if (CodexText.Opt($"Entries.{e.Id}.{block}") is string s && s.Contains(q, StringComparison.OrdinalIgnoreCase))
					return true;
			return false;
		}

		private void TreeEntry(CodexEntry e, CodexPlayer cp, float indent)
		{
			bool open = cp.IsOpen(e.Id);
			string id = e.Id;
			tree.Add(new CodexTreeRow(CodexText.Title(id), CodexTreeRow.RowKind.Entry) {
				Indent = indent,
				Locked = !open,
				LockMark = CodexText.Get("UI.LockMark"),
				Unread = open && !cp.IsRead(id),
				Selected = id == current,
				Click = () => Go(id, true),
				CardId = open ? id : null,
			});
		}

		// ---------- article ----------

		private void ShowArticle(Player player, CodexPlayer cp)
		{
			CodexEntry e = CodexRegistry.Get(current);
			if (e == null)
				return;
			if (cp.IsOpen(e.Id)) {
				cp.MarkRead(e.Id);
				cp.RevealFrom(e); // keywords of this page become visible (pending) before the text is laid out
			}
			List<Block> blocks = BuildBlocks(e, player, cp);
			int sig = HashCode.Combine(17, e.Id, cp.OpenCount, cp.SeenCount, CodexText.Title(e.Id), cp.GateSig);
			foreach (Block b in blocks)
				sig = HashCode.Combine(sig, b.Kind, b.Text, b.Link, b.Color, b.Done);
			if (sig == articleSig)
				return;
			articleSig = sig;
			float keep = articleBar.ViewPosition;
			article.Clear();
			headTitle.SetText(UiDraw.Ellipsize(CodexText.Title(e.Id), headRoom, 1f));
			headCrumb.SetText(UiDraw.Ellipsize(CodexText.CategoryName(e.Category), headRoom, 1f));
			headIcon.Entry = e;
			foreach (Block b in blocks)
				article.Add(Render(b, e, cp));
			article.Recalculate();
			articleBar.ViewPosition = keep;
		}

		/// <summary>A heading text from an UI key; null when the hjson has no such key or leaves it blank (the page then has no heading).</summary>
		private static string Head(string key)
		{
			string s = CodexText.Opt(key);
			return string.IsNullOrWhiteSpace(s) ? null : s.Trim();
		}

		// Different copies can carry different crystals. Keep their live effects and discovered
		// matches together on the page even when the recipe is not yet known.
		internal static IEnumerable<Block> SigilDetails(CodexEntry e, Player player)
		{
			var seen = new HashSet<SigilData>();
			for (int i = 0; i < Main.InventorySlotsTotal; i++) {
				Item item = player.inventory[i];
				if (item.ModItem is not SigilItemBase { CanResonate: true } seal ||
					seal.Data.Core.IsEmpty || seal.Data.Residual || CodexRegistry.ForItem(item.type) != e || !seen.Add(seal.Data))
					continue;
				if (seen.Count == 1)
					yield return new Block(Kind.Heading, CodexText.Get("UI.ByUse.Bag"));
				yield return new Block(Kind.Para, seal.Data.Core.AspectText + "  ·  " + SigilWave.Describe(seal.Data.Core), Ink.Good);
				string targets = string.Join(" · ", SigilAdvice.OtherTargets(player, seal));
				if (targets.Length > 0)
					yield return new Block(Kind.Para, RitualNet.Text("Rite.KnownMatches").Format(targets), Ink.Soft);
			}
		}

		internal static List<Block> BuildBlocks(CodexEntry e, Player player, CodexPlayer cp)
		{
			var list = new List<Block>();
			bool open = cp.IsOpen(e.Id);
			int[] items = e.ItemTypes.Select(f => f()).Where(t => t > 0).Distinct().ToArray();

			if (!open) {
				list.Add(new Block(Kind.Warn, CodexText.Get("UI.LockedHead")));
				// the hint is body text in the ink colour: thin red text beside the bold red line read as a different weight
				list.Add(new Block(Kind.Para, CodexText.Opt($"Entries.{e.Id}.Hint") ?? CodexText.Get("UI.LockedNoHint"), Ink.Text));
				return list;
			}
			AddText(list, e, "Lore", Kind.Lore);
			if (e.Category == "arcana")
				list.AddRange(SigilDetails(e, player));
			if (e.Id == "guide.route_arcana")
				list.AddRange(CodexData.SigilChoices(player, cp));
			if (e.IsSynthesisTree) {
				AddSection(list, e, "What", "UI.What");
				AddSection(list, e, "How", "UI.How");
				list.Add(new Block(Kind.Tree));
				return list;
			}
			AddSection(list, e, "What", "UI.What");
			if (e.ExampleRite is RiteKind kind) {
				AddHead(list, "UI.RiteExample");
				list.Add(new Block(Kind.Diagram));
				AddHead(list, "UI.RiteBag");
				var recipe = RiteRecipes.Get(kind);
				string PrepPage(string page, string note) => cp.IsOpen(page) ? page : cp.IsOpen(note) ? note : "research.table";
				foreach (var (type, count) in recipe.Offerings()) {
					int have = RiteBill.Count(player, type);
					string label = $"{Lang.GetItemNameValue(type)}  {have}/{count}";
					string link = null;
					string page = CodexRegistry.ForItem(type)?.Id;
					if (page == "alchemy.recipes") {
						link = PrepPage("alchemy.recipes", "research.n_herbs");
						label += "  ·  " + CodexText.Title(link);
					}
					else if (page == "herbs.biome") {
						link = "herbs.hybrid";
						label += "  ·  " + CodexText.Title(link);
					}
					else if (page != null && page != e.Id && cp.IsVisible(page)) {
						link = page;
						label += "  ·  " + CodexText.Title(link);
					}
					list.Add(new Block(link == null ? Kind.Para : Kind.Link, label, have >= count ? Ink.Good : Ink.Red, link));
				}
				if (recipe.Standalone)
					list.Add(new Block(Kind.Para, RitualNet.Text("Rite.Standalone").Value, Ink.Good));
				else if (recipe.Output == RiteOutput.Sigil && recipe.NeedsCore) {
					AddHead(list, "UI.SigilCheck");
					string link = PrepPage("alchemy.crystal_aspects", "research.n_crystals");
					string label = CodexText.Get("UI.SigilNeed");
					bool found = false;
					for (int i = 0; i < Main.InventorySlotsTotal; i++) {
						if (player.inventory[i] is not { IsAir: false, ModItem: Alchemy.ArcaneCrystal gem } ||
							gem.Data.IsEmpty || recipe.CoreOk?.Invoke(gem.Data) == false)
							continue;
						label = CodexText.Format("UI.SigilHave", gem.Data.AspectText) + " · " + SigilWave.Describe(gem.Data);
						found = true;
						break;
					}
					list.Add(new Block(Kind.Link, label + "  ·  " + CodexText.Title(link), found ? Ink.Good : Ink.LinkPage, link));
					if (kind is RiteKind.MirrorVeil or RiteKind.MountainSeal) {
						var window = RitualNet.Text(kind == RiteKind.MirrorVeil ? "Rite.MirrorWindow" : "Rite.MountainWindow").Value;
						bool now = recipe.Time();
						list.Add(new Block(Kind.Para, CodexText.Format(now ? "UI.SigilNow" : "UI.SigilWait", window), now ? Ink.Good : Ink.Red));
					}
				}
				if (kind == RiteKind.Rain) {
					string warning = !RainRiteSystem.Enabled ? "Rite.Block.Disabled"
						: Main.raining ? "Rite.Block.AlreadyRaining"
						: RainRiteSystem.Cooldown > 0 ? "Rite.RainRest" : null;
					if (warning != null)
						list.Add(new Block(Kind.Para, RitualNet.Text(warning).Value, Ink.Red));
				}
			}
			AddSection(list, e, "How", "UI.How");
			AddSection(list, e, "Obtain", "UI.Obtain");
			if (e.HasPillarSpread && Head("UI.Spread.Open") is string spreadLabel) // no label in the hjson, no button (same rule as the headings)
				list.Add(new Block(Kind.Spread, spreadLabel));
			if (e.Steps.Count > 0) {
				AddHead(list, "UI.Steps");
				foreach (CodexStep s in e.Steps) {
					bool done = s.Done != null && s.Done(player);
					string txt = CodexText.Get($"Entries.{e.Id}.Step.{s.Id}");
					list.Add(new Block(Kind.Step, txt, done ? Ink.Good : Ink.Text, s.Target(player), Done: done));
				}
			}
			if (e.Dynamic != null) {
				AddHead(list, "UI.Records");
				bool any = false;
				foreach ((string text, Color color) in e.Dynamic(player)) {
					list.Add(new Block(Kind.Para, text, Color.Lerp(color, Ink.Text, 0.6f))); // the lines come with colours made for a dark panel
					any = true;
				}
				if (!any)
					list.Add(new Block(Kind.Para, CodexText.Get("UI.RecordsEmpty"), Ink.Faint));
			}
			if (items.Length > 0) {
				AddHead(list, "UI.Items");
				list.Add(new Block(Kind.Icons, Items: items));
			}
			// M5 B: a "see also" line of a hidden page is not shown (it would give the title away); the page shows up once it is visible
			List<string> related = e.Related.Where(cp.IsVisible).ToList();
			if (related.Count > 0) {
				AddHead(list, "UI.Related");
				foreach (string r in related) {
					bool ropen = cp.IsOpen(r);
					list.Add(new Block(Kind.Link, (ropen ? "" : $"{CodexText.Get("UI.LockMark")} ") + CodexText.Title(r), ropen ? Ink.LinkPage : Ink.Faint, r));
				}
			}
			return list;
		}

		private static void AddHead(List<Block> list, string key)
		{
			if (Head(key) is string h)
				list.Add(new Block(Kind.Heading, h));
		}

		private static void AddText(List<Block> list, CodexEntry e, string key, Kind kind)
		{
			string s = CodexText.Opt($"Entries.{e.Id}.{key}");
			if (s == null)
				return;
			foreach (string para in s.Split('\n'))
				if (para.Trim().Length > 0)
					list.Add(new Block(kind, para.Trim(), kind == Kind.Lore ? Ink.Soft : Ink.Text));
		}

		private static void AddSection(List<Block> list, CodexEntry e, string key, string headKey)
		{
			if (!CodexText.Has($"Entries.{e.Id}.{key}"))
				return;
			AddHead(list, headKey);
			AddText(list, e, key, Kind.Para);
		}

		private UIElement Render(Block b, CodexEntry page, CodexPlayer cp)
		{
			Action<string> go = id => Go(id, true); // Go refuses a hidden page; a pending one opens its "not unlocked yet" page
			switch (b.Kind) {
				case Kind.Heading:
					return new CodexHeading(b.Text);
				case Kind.Warn:
					return new CodexRichText(b.Text, 1f, Ink.Red, 6f, bold: true);
				case Kind.Lore:
					return new CodexRichText(b.Text, 1f, b.Color ?? Ink.Soft, 10f, CodexIndex.Find(b.Text, page.Id, cp.IsVisible), go, isOpen: cp.IsOpen);
				case Kind.Step: {
					string text = (b.Done ? "(x) " : "( ) ") + b.Text;
					return new CodexRichText(text, 1f, b.Color ?? Ink.Text, 5f, null, go, b.Link) { LinkColor = b.Color };
				}
				case Kind.Link:
					return new CodexRichText(b.Text, 1f, b.Color ?? Ink.LinkPage, 3f, null, go, b.Link) { LinkColor = b.Color };
				case Kind.Diagram:
					return new CodexRiteDiagram(RiteRecipes.Get(page.ExampleRite.Value), go);
				case Kind.Tree:
					return new CodexSynthesisTreeView();
				case Kind.Spread: {
					int bh = Math.Max(28, (int)MathF.Ceiling(UiDraw.LineHeight(1f)) + 8);
					var row = new UIElement();
					row.Width.Set(0f, 1f);
					row.Height.Set(bh + 12f, 0f);
					var btn = new BrassButton(b.Text) { Scale = 1f };
					btn.Left.Set(0f, 0f);
					btn.Top.Set(4f, 0f);
					btn.Width.Set(Math.Min(layout.ArticleWidth, MathF.Ceiling(UiDraw.Width(b.Text, 1f)) + 28f), 0f);
					btn.Height.Set(bh, 0f);
					btn.OnLeftClick += (_, _) => {
						SoundEngine.PlaySound(SoundID.MenuTick);
						OpenSpread();
					};
					row.Append(btn);
					return row;
				}
				case Kind.Icons: {
					var row = new UIElement();
					row.Width.Set(0f, 1f);
					int cols = layout.ItemColumns;
					row.Height.Set(CodexLayout.ItemPitch * (1 + (b.Items.Length - 1) / cols) + 4f, 0f);
					for (int i = 0; i < b.Items.Length; i++) {
						var icon = new CodexItemIcon(b.Items[i]);
						icon.Left.Set(i % cols * CodexLayout.ItemPitch, 0f);
						icon.Top.Set(i / cols * CodexLayout.ItemPitch, 0f);
						row.Append(icon);
					}
					return row;
				}
				default:
					return new CodexRichText(b.Text ?? "", 1f, b.Color ?? Ink.Text, 8f, CodexIndex.Find(b.Text ?? "", page.Id, cp.IsVisible), go, isOpen: cp.IsOpen);
			}
		}
	}

	/// <summary>The book itself: shadow, leather cover, page block, spine and the two pages. Children are placed by <see cref="CodexPanel"/>.</summary>
	internal sealed class CodexBook : UIElement
	{
		/// <summary>How far the bookmarks stick out of the right edge of the book.</summary>
		public const int Overhang = 26;

		public Rectangle PageL, PageR, Spine, Well, Rule;
		public InkLabel Title;

		/// <summary>
		/// R4 fix (clicks on the right-hand bookmarks were lost): the UI looks for the element under the mouse top-down, and only goes into
		/// a child of the book when the book itself contains the point. The bookmarks stick out of the book, so on their outer half the
		/// book said "no" and the tab never got the click. The book now counts the strip the bookmarks stand in.
		/// </summary>
		public override bool ContainsPoint(Vector2 point)
		{
			CalculatedStyle d = GetDimensions();
			if (point.X >= d.X && point.X <= d.X + d.Width + Overhang && point.Y >= d.Y && point.Y <= d.Y + d.Height)
				return true;
			return Spread?.Parent != null && Spread.GetDimensions().ToRectangle().Contains(point.ToPoint()); // M5 B: the spread may stand partly outside a small book
		}

		/// <summary>The four-pillar spread while it is open (a child of the book that may reach past its edge).</summary>
		public UIElement Spread;

		protected override void DrawSelf(SpriteBatch sb)
		{
			CalculatedStyle d = GetDimensions();
			var o = new Point((int)d.X, (int)d.Y);
			Rectangle At(Rectangle r) => new(r.X + o.X, r.Y + o.Y, r.Width, r.Height);

			Rectangle all = d.ToRectangle();
			UiDraw.Shadow(sb, all, 7, 0.5f);
			UiDraw.Nine(sb, UiTex.Get("BookCover.png"), all, 20, Color.White);
			Rectangle pl = At(PageL), pr = At(PageR);
			// edge of the page block under the pages
			Color[] stack = { new(168, 148, 106), new(224, 208, 164), new(200, 180, 138), new(224, 208, 164), new(122, 100, 72) };
			for (int i = 0; i < stack.Length; i++)
				UiDraw.Rect(sb, new Rectangle(pl.X + 3 + i, pl.Bottom + i, pr.Right - pl.X - 6 - 2 * i, 1), stack[i]);
			Texture2D spine = UiTex.Get("Spine.png");
			UiDraw.Tile(sb, spine, new Rectangle(0, 0, spine.Width, spine.Height), At(Spine), Color.White);
			Texture2D page = UiTex.Get("Page.png");
			UiDraw.Nine(sb, page, pl, 16, Color.White);
			UiDraw.Nine(sb, page, pr, 16, Color.White);
			// gutter shadow: pages curve down into the spine
			for (int k = 0; k < 9; k++) {
				Color c = new Color(90, 60, 30) * (0.30f * (1f - k / 9f));
				UiDraw.Rect(sb, new Rectangle(pl.Right - 2 * (k + 1) - 2, pl.Y + 4, 2, pl.Height - 8), c);
				UiDraw.Rect(sb, new Rectangle(pr.X + 2 * k + 2, pr.Y + 4, 2, pr.Height - 8), c);
			}
			// the list well on the left page
			Rectangle well = At(Well);
			UiDraw.Rect(sb, well, new Color(168, 148, 106));
			UiDraw.Rect(sb, new Rectangle(well.X + 1, well.Y + 1, well.Width - 2, well.Height - 2), new Color(232, 218, 178));
			UiDraw.Rect(sb, new Rectangle(well.X + 1, well.Y + 1, well.Width - 2, 2), new Color(200, 180, 138));
			// rule under the header of the right page
			Rectangle rule = At(Rule);
			UiDraw.Rect(sb, rule, new Color(176, 112, 44));
			UiDraw.Rect(sb, new Rectangle(rule.X, rule.Y + 2, rule.Width, 1), new Color(168, 148, 106));
			UiDraw.Rect(sb, new Rectangle(rule.Right - 6, rule.Y - 2, 6, 6), new Color(176, 112, 44));
		}
	}

	/// <summary>The brass seal in the corner of the cover: closes the book.</summary>
	internal sealed class CodexSeal : UIElement
	{
		protected override void DrawSelf(SpriteBatch sb)
		{
			Rectangle r = GetDimensions().ToRectangle();
			sb.Draw(UiTex.Get("Seal.png"), r, IsMouseHovering ? Color.White : new Color(225, 225, 225));
		}
	}

	/// <summary>The slot beside the page title: the page's item, or its category icon.</summary>
	internal sealed class CodexHeaderIcon : UIElement
	{
		public CodexEntry Entry;

		protected override void DrawSelf(SpriteBatch sb)
		{
			if (Entry == null)
				return;
			Rectangle r = GetDimensions().ToRectangle();
			UiDraw.Nine(sb, UiTex.Get("Slot.png"), r, 10, Color.White);
			int item = CodexIndex.IconItem(Entry);
			if (item > 0)
				CodexUi.DrawItem(sb, r, item);
			else
				CodexUi.CategoryIcon(sb, r, Entry.Category);
		}
	}

	/// <summary>One row of the tree: a category (icon, name, count, fold mark) or a page (bullet, title).</summary>
	internal sealed class CodexTreeRow : UIElement
	{
		public enum RowKind { Category, Entry, Note }

		private readonly string text;
		private readonly RowKind kind;

		public string Count, LockMark, Category, CardId;
		public bool Unread, Locked, Selected, Folded;
		public float Indent;
		public Action Click;

		public CodexTreeRow(string text, RowKind kind)
		{
			this.text = text;
			this.kind = kind;
			Width.Set(0f, 1f);
			Height.Set(MathF.Ceiling(UiDraw.LineHeight(1f)) + (kind == RowKind.Category ? 10f : 6f), 0f);
		}

		public override void LeftClick(UIMouseEvent evt)
		{
			base.LeftClick(evt);
			Click?.Invoke();
		}

		protected override void DrawSelf(SpriteBatch sb)
		{
			CalculatedStyle d = GetDimensions();
			Rectangle r = d.ToRectangle();
			bool hot = IsMouseHovering && Click != null;
			if (Selected) {
				UiDraw.Rect(sb, r, new Color(200, 180, 138));
				UiDraw.Rect(sb, new Rectangle(r.X, r.Y, 3, r.Height), Ink.Gold);
				UiDraw.Rect(sb, new Rectangle(r.X, r.Y, r.Width, 1), new Color(168, 148, 106));
				UiDraw.Rect(sb, new Rectangle(r.X, r.Bottom - 1, r.Width, 1), new Color(168, 148, 106));
			}
			else if (hot)
				UiDraw.Rect(sb, r, new Color(210, 190, 140) * 0.7f);

			float right = r.Right - 18f;
			if (kind == RowKind.Category) {
				UiDraw.Rect(sb, new Rectangle(r.X, r.Y, r.Width, 1), new Color(190, 170, 128));
				int mid = r.Y + r.Height / 2;
				// fold mark: a small plus or minus
				var m = new Rectangle(r.X + 4, mid - 1, 7, 2);
				UiDraw.Rect(sb, m, Ink.Soft);
				if (Folded)
					UiDraw.Rect(sb, new Rectangle(m.X + 2, m.Y - 2, 2, 6), Ink.Soft);
				CodexUi.CategoryIcon(sb, new Rectangle(r.X + 14, mid - 10, 20, 20), Category, Color.Lerp(CodexUi.CategoryColor(Category), Ink.Dark, 0.35f));
				float x = r.X + 40f;
				float cw = UiDraw.Width(Count, 1f);
				string name = UiDraw.Ellipsize(text, right - x - cw - 20f, 1f); // cut, never shrunk: a shrunk glyph blurs
				float tw = UiDraw.Width(name, 1f);
				var p = new Vector2(x, r.Y + (r.Height - UiDraw.LineHeight(1f)) / 2f);
				UiDraw.Text(sb, name, p, Ink.Gold, 1f);
				UiDraw.Text(sb, name, p + new Vector2(1f, 0f), Ink.Gold, 1f);
				UiDraw.Text(sb, Count, new Vector2(x + tw + 8f, p.Y), Ink.Soft, 1f);
				if (Unread)
					UiDraw.Rect(sb, new Rectangle((int)(x + tw + cw + 16f), mid - 3, 6, 6), Ink.Red);
				return;
			}
			float ty = r.Y + 3f;
			if (kind == RowKind.Note) {
				UiDraw.Text(sb, text, new Vector2(r.X + 6f, ty), Ink.Gold, 1f);
				return;
			}
			int cy = r.Y + r.Height / 2;
			float ex = r.X + 18f + Indent;
			UiDraw.Rect(sb, new Rectangle((int)ex - 8, cy - 1, 3, 3), Selected ? Ink.Gold : Ink.Faint);
			string shown = Locked ? $"{LockMark} {text}" : text;
			Color c = Locked ? Ink.Faint : Selected ? Ink.Text : Ink.Soft;
			float room = right - ex - (Unread ? 14f : 0f);
			shown = UiDraw.Ellipsize(shown, room, 1f);
			float w = UiDraw.Width(shown, 1f);
			UiDraw.Text(sb, shown, new Vector2(ex, ty), c, 1f);
			if (Selected)
				UiDraw.Text(sb, shown, new Vector2(ex + 1f, ty), c, 1f);
			if (Unread)
				UiDraw.Rect(sb, new Rectangle((int)(ex + w + 6f), cy - 3, 6, 6), Ink.Red);
			if (IsMouseHovering && CardId != null)
				CodexUi.ShowCard(CardId);
		}
	}

	/// <summary>Category bookmarks on the right edge of the book. Click jumps to the first page of the category.</summary>
	internal sealed class CodexTabs : UIElement
	{
		private readonly Action<string> jump;

		public string Active;

		/// <summary>The categories that have a visible page, in table order. Set by the panel; a category with none has no bookmark.</summary>
		public List<string> Categories = new();

		public CodexTabs(Action<string> jump) => this.jump = jump;

		private Rectangle TabRect(int i, bool active)
		{
			CalculatedStyle d = GetDimensions();
			float pitch = Math.Min(36f, d.Height / Math.Max(1, Categories.Count));
			return new Rectangle((int)d.X, (int)(d.Y + i * pitch), active ? 24 : 18, (int)pitch - 3);
		}

		/// <summary>The tab under a point in UI units (the same space the game gives to <see cref="ContainsPoint"/> and to click events), or -1.</summary>
		private int TabAt(Vector2 point)
		{
			Point m = point.ToPoint();
			for (int i = 0; i < Categories.Count; i++) {
				Rectangle r = TabRect(i, Categories[i] == Active);
				r.Inflate(0, 1); // the 3 pixel gaps between tabs belong to the nearest one, so a click on the edge is not lost
				if (r.Contains(m))
					return i;
			}
			return -1;
		}

		public override bool ContainsPoint(Vector2 point) => TabAt(point) >= 0;

		public override void LeftClick(UIMouseEvent evt)
		{
			base.LeftClick(evt);
			int i = TabAt(evt.MousePosition);
			if (i >= 0) {
				SoundEngine.PlaySound(SoundID.MenuTick);
				jump(Categories[i]);
			}
		}

		protected override void DrawSelf(SpriteBatch sb)
		{
			int hover = TabAt(Main.MouseScreen);
			for (int i = 0; i < Categories.Count; i++) {
				string cat = Categories[i];
				bool active = cat == Active;
				Rectangle r = TabRect(i, active);
				Color baseColor = CodexUi.CategoryColor(cat);
				Color body = Color.Lerp(baseColor, new Color(40, 24, 50), i == hover ? 0.2f : 0.45f);
				UiDraw.Rect(sb, new Rectangle(r.X - 1, r.Y - 1, r.Width + 2, r.Height + 2), new Color(28, 15, 38));
				UiDraw.Rect(sb, r, body);
				UiDraw.Rect(sb, new Rectangle(r.X, r.Y, r.Width, 2), Color.Lerp(baseColor, Color.White, 0.4f));
				CodexUi.CategoryIcon(sb, new Rectangle(r.Right - 20, r.Y + (r.Height - 16) / 2, 16, 16), cat, Color.Lerp(baseColor, Color.White, 0.55f));
				if (i == hover)
					Main.hoverItemName = CodexText.CategoryName(cat);
			}
		}
	}

	/// <summary>The "next step" ribbon at the foot of the left page.</summary>
	internal sealed class CodexNextLine : UIElement
	{
		private bool done;

		public string Text { get; private set; } = "";

		public void SetText(string text, bool isDone)
		{
			Text = text ?? "";
			done = isDone;
		}

		protected override void DrawSelf(SpriteBatch sb)
		{
			Rectangle r = GetDimensions().ToRectangle();
			UiDraw.Rect(sb, r, new Color(168, 148, 106));
			UiDraw.Rect(sb, new Rectangle(r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2), IsMouseHovering && !done ? new Color(226, 208, 160) : new Color(206, 186, 142));
			UiDraw.Rect(sb, new Rectangle(r.X, r.Y, 4, r.Height), done ? Ink.Good : Ink.Red);
			// two lines at scale 1; what does not fit is cut with an ellipsis (a shrunk scale would blur the glyphs)
			float room = r.Width - 20f;
			var lines = UiDraw.Wrap(Text, room, 1f);
			if (lines.Count > 2)
				lines = new List<string> { lines[0], UiDraw.Ellipsize(string.Concat(lines.Skip(1)), room, 1f) };
			float lh = UiDraw.LineHeight(1f);
			float y = r.Y + (r.Height - lines.Count * lh) / 2f + 1f;
			foreach (string line in lines) {
				UiDraw.Text(sb, line, new Vector2(r.X + 12f, y), done ? Ink.Good : Ink.Dark, 1f);
				y += lh;
			}
		}
	}

	/// <summary>An item picture in a slot, with its normal tooltip on hover. The hover key works on it too.</summary>
	public sealed class CodexItemIcon : UIElement
	{
		private readonly Item item = new();

		public CodexItemIcon(int type)
		{
			item.SetDefaults(type);
			Width.Set(46f, 0f);
			Height.Set(46f, 0f);
		}

		protected override void DrawSelf(SpriteBatch spriteBatch)
		{
			Rectangle box = GetDimensions().ToRectangle();
			UiDraw.Nine(spriteBatch, UiTex.Get("Slot.png"), box, 10, IsMouseHovering ? Color.White : new Color(235, 235, 235));
			CodexUi.DrawItem(spriteBatch, box, item.type);
			if (IsMouseHovering) {
				Main.HoverItem = item.Clone();
				Main.hoverItemName = item.Name;
			}
		}
	}

	/// <summary>One-line text box (Terraria's own one is internal). Right-click clears. Typing is blocked from the game while it has focus.</summary>
	public sealed class CodexSearchBox : UIElement
	{
		private readonly string hint;

		public string Text { get; private set; } = "";
		public bool Focused { get; private set; }

		public CodexSearchBox(string hint) => this.hint = hint;

		public void Clear()
		{
			Text = "";
			Focused = false;
		}

		public void Focus()
		{
			Main.clrInput();
			Focused = true;
		}

		public override void LeftClick(UIMouseEvent evt)
		{
			Focus();
			SoundEngine.PlaySound(SoundID.MenuTick);
		}

		public override void RightClick(UIMouseEvent evt) => Text = "";

		/// <summary>
		/// M3 R4: typing is read here, once per tick, like vanilla chat (Main.DoUpdate_HandleChat). In DrawSelf it ran once per drawn
		/// frame, so on a 240 Hz screen a held Backspace deleted up to 4 times as fast (Main.GetInputText counts its repeat per call).
		/// UpdateUI runs before the tick's PlayerInput.UpdateInput, so WritingText set here still blocks the game's hotkeys this tick.
		/// </summary>
		public override void Update(GameTime gameTime)
		{
			base.Update(gameTime);
			if (Focused && Main.mouseLeft && !IsMouseHovering)
				Focused = false;
			if (!Focused)
				return;
			PlayerInput.WritingText = true;
			Main.instance.HandleIME();
			string input = Main.GetInputText(Text);
			if (Main.inputTextEscape) {
				Main.inputTextEscape = false;
				Focused = false;
			}
			if (input.Length > 24)
				input = input.Substring(0, 24);
			Text = input;
		}

		protected override void DrawSelf(SpriteBatch spriteBatch)
		{
			Rectangle r = GetDimensions().ToRectangle();
			UiDraw.Rect(spriteBatch, r, Focused ? Ink.Gold : new Color(122, 100, 72));
			UiDraw.Rect(spriteBatch, new Rectangle(r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2), new Color(238, 226, 190));
			UiDraw.Rect(spriteBatch, new Rectangle(r.X + 1, r.Y + 1, r.Width - 2, 2), new Color(200, 180, 138));
			string shown = Text;
			if (Focused && FrameClock.UiTick / 20 % 2 == 1) // caret blinks by tick (1/3 s), not by drawn frame
				shown += "|";
			float room = r.Width - 34f;
			while (shown.Length > 1 && UiDraw.Width(shown, 1f) > room)
				shown = shown[1..]; // long input: keep the end, where the cursor is
			bool empty = Text.Length == 0 && !Focused;
			// magnifier: a ring and a handle
			var m = new Rectangle(r.X + 8, r.Y + (r.Height - 9) / 2, 9, 9);
			UiDraw.Rect(spriteBatch, m, Ink.Faint);
			UiDraw.Rect(spriteBatch, new Rectangle(m.X + 2, m.Y + 2, 5, 5), new Color(238, 226, 190));
			UiDraw.Rect(spriteBatch, new Rectangle(m.Right - 1, m.Bottom - 1, 4, 4), Ink.Faint);
			UiDraw.Text(spriteBatch, empty ? UiDraw.Ellipsize(hint, room, 1f) : shown, new Vector2(r.X + 26f, r.Y + (r.Height - UiDraw.LineHeight(1f)) / 2f + 1f), empty ? Ink.Faint : Ink.Text, 1f);
		}
	}

	/// <summary>Follow the route being read, then suggest an early experiment or the regular routes.</summary>
	public static class CodexNext
	{
		public static bool Find(Player player, out CodexEntry route, out CodexStep step)
		{
			CodexPlayer cp = player.GetModPlayer<CodexPlayer>();
			CodexEntry current = CodexRegistry.Get(cp.LastPage);
			if (current != null && cp.IsOpen(current.Id) && Pending(current, player, out step, out _)) {
				route = current;
				return true;
			}
			route = null;
			step = null;
			foreach (CodexEntry e in CodexRegistry.Entries) {
				if (e.Steps.Count == 0 || e == current || !cp.IsOpen(e.Id))
					continue;
				if (!Pending(e, player, out CodexStep next, out bool preferred))
					continue;
				if (preferred) {
					route = e;
					step = next;
					return true;
				}
				if (route == null) {
					route = e;
					step = next;
				}
			}
			return step != null;
		}

		private static bool Pending(CodexEntry route, Player player, out CodexStep step, out bool preferred)
		{
			step = null;
			preferred = false;
			foreach (CodexStep s in route.Steps) {
				if ((step != null && s.Prefer == null) || s.Done == null || s.Done(player))
					continue;
				if (s.Prefer?.Invoke(player) == true) {
					step = s;
					preferred = true;
					return true;
				}
				if (!s.Optional)
					step ??= s;
			}
			return step != null;
		}
	}
}
