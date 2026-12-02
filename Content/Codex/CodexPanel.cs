using System;
using System.Collections.Generic;
using System.Linq;
using ArcaneResonance.Common;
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
		private enum Kind { Heading, Para, Lore, Warn, Link, Icons, Step, Tree }

		private sealed record Block(Kind Kind, string Text = null, Color? Color = null, string Link = null, int[] Items = null, bool Done = false);

		private const int PageInset = 18, PageBottom = 26;

		private CodexBook root;
		private UIList tree, article;
		private InkScrollbar treeBar, articleBar;
		private CodexNextLine nextLine;
		private CodexSearchBox search;
		private BrassButton backBtn, homeBtn;
		private CodexSeal seal;
		private CodexTabs tabs;
		private CodexHeaderIcon headIcon;
		private InkLabel headTitle, headCrumb;

		private readonly List<string> history = new();
		private readonly HashSet<string> folded = new();
		private string current;
		private int treeSig = int.MinValue, articleSig = int.MinValue;
		private bool layoutDone;

		public string Current => current;

		public override void OnInitialize()
		{
			root = new CodexBook();
			root.HAlign = 0.5f;
			root.SetPadding(0f);
			Append(root);

			root.Title = new InkLabel(CodexText.Get("UI.Title"), 1.2f, Ink.Text, bold: true);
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
				if (CodexNext.Find(Main.LocalPlayer, out CodexEntry e, out _))
					Go(e.Id, true);
			};
			root.Append(nextLine);

			headIcon = new CodexHeaderIcon();
			root.Append(headIcon);
			headTitle = new InkLabel("", 1.25f, Ink.Text, bold: true) { Fit = true };
			root.Append(headTitle);
			headCrumb = new InkLabel("", 0.75f, Ink.Soft);
			headCrumb.Fit = true;
			root.Append(headCrumb);

			article = new UIList { ListPadding = 0f };
			article.ManualSortMethod = _ => { };
			root.Append(article);
			articleBar = new InkScrollbar(article);
			article.SetScrollbar(articleBar);
			root.Append(articleBar);

			tabs = new CodexTabs(cat => {
				CodexEntry first = CodexRegistry.Entries.FirstOrDefault(e => e.Category == cat);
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
			var b = new BrassButton(text);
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
			float w = Main.screenWidth / Main.UIScale, h = Main.screenHeight / Main.UIScale;
			float width = MathHelper.Clamp(w - 560f, 640f, 940f);
			width = Math.Min(width, w - 70f); // the bookmarks stick out of the right edge
			float height = MathHelper.Clamp(h - 190f, 380f, 640f);
			height = Math.Min(height, h - 100f);
			root.Width.Set(width, 0f);
			root.Height.Set(height, 0f);
			root.Top.Set(Math.Max(70f, Math.Min((h - height) * 0.42f, h - height - 24f)), 0f);

			int W = (int)width, H = (int)height;
			int pw = W / 2 - 6 - PageInset, ph = H - PageInset - PageBottom;
			var pageL = new Rectangle(PageInset, PageInset, pw, ph);
			var pageR = new Rectangle(W - PageInset - pw, PageInset, pw, ph);
			root.PageL = pageL;
			root.PageR = pageR;
			root.Spine = new Rectangle(W / 2 - 8, PageInset, 16, ph);

			// left page: title row, search, list well, next-step ribbon
			int lx = pageL.X + 20, lw = pageL.Width - 20 - 28;
			Place(root.Title, lx, pageL.Y + 14, UiDraw.Width(root.Title.Text, 1.2f), 26f);
			Place(backBtn, lx + lw - 58, pageL.Y + 12, 58f, 28f);
			Place(homeBtn, lx + lw - 58 - 6 - 58, pageL.Y + 12, 58f, 28f);
			Place(search, lx, pageL.Y + 48, lw, 28f);
			int wellTop = pageL.Y + 84, wellBottom = pageL.Bottom - 50;
			root.Well = new Rectangle(lx, wellTop, lw, wellBottom - wellTop);
			Place(tree, lx + 4, wellTop + 4, lw - 8 - 16, wellBottom - wellTop - 8);
			Place(treeBar, lx + lw - 4 - 14, wellTop + 4, 14f, wellBottom - wellTop - 8);
			Place(nextLine, lx, pageL.Bottom - 40, lw, 28f);

			// right page: header (icon, title, category), rule, scrolling text
			int rx = pageR.X + 28, rw = pageR.Width - 28 - 22;
			Place(headIcon, rx, pageR.Y + 14, 44f, 44f);
			Place(headTitle, rx + 54, pageR.Y + 14, rw - 54, 26f);
			Place(headCrumb, rx + 54, pageR.Y + 42, rw - 54, 18f);
			root.Rule = new Rectangle(rx, pageR.Y + 66, rw, 2);
			int ty = pageR.Y + 76, th = ph - 76 - 16;
			Place(article, rx, ty, rw - 18, th);
			Place(articleBar, rx + rw - 14, ty, 14f, th);

			Place(tabs, W - 7, 44f, 24f, H - 88f);
			Place(seal, W - 36, 2f, 28f, 28f);

			Recalculate();
			layoutDone = true;
			treeSig = articleSig = int.MinValue;
		}

		public void OnOpen(string entryId)
		{
			Relayout();
			CodexPlayer cp = Main.LocalPlayer.GetModPlayer<CodexPlayer>();
			cp.Refresh();
			search.Clear();
			current = null;
			history.Clear();
			string id = entryId ?? cp.LastPage;
			if (CodexRegistry.Get(id) == null)
				id = "guide.home";
			if (CodexRegistry.Get(id) == null)
				id = CodexRegistry.Entries.FirstOrDefault()?.Id;
			Go(id, false);
		}

		// ---------- navigation ----------

		public void Go(string id, bool pushCurrent)
		{
			CodexEntry e = CodexRegistry.Get(id);
			if (e == null)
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
			CodexPlayer cp = Main.LocalPlayer.GetModPlayer<CodexPlayer>();
			cp.LastPage = id;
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
			base.Update(gameTime);
			Player player = Main.LocalPlayer;
			CodexPlayer cp = player.GetModPlayer<CodexPlayer>();

			if (Main.GameUpdateCount % 10 == 0 || nextLine.Text.Length == 0)
				UpdateNext(player);

			int sig = HashCode.Combine(cp.OpenCount, cp.UnreadCount, current, search.Text, folded.Count, string.Join(",", folded.OrderBy(f => f)));
			if (sig != treeSig) {
				treeSig = sig;
				RebuildTree(cp);
			}
			ShowArticle(player, cp);
			tabs.Active = CodexRegistry.Get(current)?.Category;

			var hit = new Rectangle((int)root.GetDimensions().X, (int)root.GetDimensions().Y, (int)root.GetDimensions().Width + 24, (int)root.GetDimensions().Height);
			if (hit.Contains(Main.MouseScreen.ToPoint())) {
				player.mouseInterface = true;
				PlayerInput.LockVanillaMouseScroll("ArcaneResonance/Codex");
			}
			backBtn.Enabled = history.Count > 0;
		}

		/// <summary>Draws the cards last, outside every list, so nothing clips them and they stay on the screen.</summary>
		public override void Draw(SpriteBatch spriteBatch)
		{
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
				var hits = CodexRegistry.Entries.Where(e => Matches(e, q, cp)).ToList();
				tree.Add(new CodexTreeRow(CodexText.Format("UI.Found", hits.Count), CodexTreeRow.RowKind.Note));
				foreach (CodexEntry e in hits)
					TreeEntry(e, cp, 0f);
			}
			else {
				foreach (string cat in CodexRegistry.Categories) {
					List<CodexEntry> list = CodexRegistry.Entries.Where(e => e.Category == cat).ToList();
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

		private static bool Matches(CodexEntry e, string q, CodexPlayer cp)
		{
			if (CodexText.Title(e.Id).Contains(q, StringComparison.OrdinalIgnoreCase))
				return true;
			if (!cp.IsOpen(e.Id))
				return false;
			foreach (string block in new[] { "Lore", "What", "How", "Obtain" })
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
			if (cp.IsOpen(e.Id))
				cp.MarkRead(e.Id);
			List<Block> blocks = BuildBlocks(e, player, cp);
			int sig = HashCode.Combine(17, e.Id, cp.OpenCount, CodexText.Title(e.Id));
			foreach (Block b in blocks)
				sig = HashCode.Combine(sig, b.Kind, b.Text, b.Link, b.Color, b.Done);
			if (sig == articleSig)
				return;
			articleSig = sig;
			float keep = articleBar.ViewPosition;
			article.Clear();
			headTitle.SetText(CodexText.Title(e.Id));
			headCrumb.SetText(CodexText.CategoryName(e.Category));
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

		private List<Block> BuildBlocks(CodexEntry e, Player player, CodexPlayer cp)
		{
			var list = new List<Block>();
			bool open = cp.IsOpen(e.Id);
			int[] items = e.ItemTypes.Select(f => f()).Where(t => t > 0).Distinct().ToArray();

			if (!open) {
				list.Add(new Block(Kind.Warn, CodexText.Get("UI.LockedHead")));
				list.Add(new Block(Kind.Para, CodexText.Opt($"Entries.{e.Id}.Hint") ?? CodexText.Get("UI.LockedNoHint"), Ink.Red));
				return list;
			}
			AddText(list, e, "Lore", Kind.Lore);
			if (e.IsSynthesisTree) {
				AddSection(list, e, "What", "UI.What");
				AddSection(list, e, "How", "UI.How");
				list.Add(new Block(Kind.Tree));
				return list;
			}
			AddSection(list, e, "What", "UI.What");
			AddSection(list, e, "How", "UI.How");
			AddSection(list, e, "Obtain", "UI.Obtain");
			if (e.Steps.Count > 0) {
				AddHead(list, "UI.Steps");
				foreach (CodexStep s in e.Steps) {
					bool done = s.Done != null && s.Done(player);
					string txt = CodexText.Get($"Entries.{e.Id}.Step.{s.Id}");
					list.Add(new Block(Kind.Step, txt, done ? Ink.Good : Ink.Text, s.Link, Done: done));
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
			if (e.Related.Count > 0) {
				AddHead(list, "UI.Related");
				foreach (string r in e.Related) {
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
			Action<string> go = id => {
				if (cp.IsOpen(id))
					Go(id, true);
			};
			switch (b.Kind) {
				case Kind.Heading:
					return new CodexHeading(b.Text);
				case Kind.Warn:
					return new CodexRichText(b.Text, 1f, Ink.Red, 6f, bold: true);
				case Kind.Lore:
					return new CodexRichText(b.Text, 0.86f, b.Color ?? Ink.Soft, 10f, CodexIndex.Find(b.Text, page.Id, cp.IsOpen), go);
				case Kind.Step: {
					string text = (b.Done ? "(x) " : "( ) ") + b.Text;
					return new CodexRichText(text, 0.9f, b.Color ?? Ink.Text, 5f, null, id => Go(id, true), b.Link) { LinkColor = b.Color };
				}
				case Kind.Link:
					return new CodexRichText(b.Text, 0.9f, b.Color ?? Ink.LinkPage, 3f, null, go, b.Link) { LinkColor = b.Color };
				case Kind.Tree:
					return new CodexSynthesisTreeView();
				case Kind.Icons: {
					var row = new UIElement();
					row.Width.Set(0f, 1f);
					row.Height.Set(50f * (1 + (b.Items.Length - 1) / 7) + 4f, 0f);
					for (int i = 0; i < b.Items.Length; i++) {
						var icon = new CodexItemIcon(b.Items[i]);
						icon.Left.Set((i % 7) * 50f, 0f);
						icon.Top.Set((i / 7) * 50f, 0f);
						row.Append(icon);
					}
					return row;
				}
				default:
					return new CodexRichText(b.Text ?? "", 0.9f, b.Color ?? Ink.Text, 8f, CodexIndex.Find(b.Text ?? "", page.Id, cp.IsOpen), go);
			}
		}
	}

	/// <summary>The book itself: shadow, leather cover, page block, spine and the two pages. Children are placed by <see cref="CodexPanel"/>.</summary>
	internal sealed class CodexBook : UIElement
	{
		public Rectangle PageL, PageR, Spine, Well, Rule;
		public InkLabel Title;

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
			Height.Set(kind == RowKind.Category ? 28f : 22f, 0f);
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
				// fold mark: a small plus or minus
				var m = new Rectangle(r.X + 4, r.Y + 13, 7, 2);
				UiDraw.Rect(sb, m, Ink.Soft);
				if (Folded)
					UiDraw.Rect(sb, new Rectangle(m.X + 2, m.Y - 2, 2, 6), Ink.Soft);
				CodexUi.CategoryIcon(sb, new Rectangle(r.X + 14, r.Y + 4, 20, 20), Category, Color.Lerp(CodexUi.CategoryColor(Category), Ink.Dark, 0.35f));
				float x = r.X + 40f;
				float tw = UiDraw.Width(text, 0.92f);
				float cw = UiDraw.Width(Count, 0.78f);
				float scale = 0.92f;
				if (x + tw + cw + 12f > right)
					scale *= Math.Max(0.6f, (right - x - cw - 12f) / tw);
				tw = UiDraw.Width(text, scale);
				var p = new Vector2(x, r.Y + 5f);
				UiDraw.Text(sb, text, p, Ink.Gold, scale);
				UiDraw.Text(sb, text, p + new Vector2(1f, 0f), Ink.Gold, scale);
				UiDraw.Text(sb, Count, new Vector2(x + tw + 6f, r.Y + 7f), Ink.Soft, 0.78f);
				if (Unread)
					UiDraw.Rect(sb, new Rectangle((int)(x + tw + cw + 12f), r.Y + 11, 6, 6), Ink.Red);
				return;
			}
			if (kind == RowKind.Note) {
				UiDraw.Text(sb, text, new Vector2(r.X + 6f, r.Y + 3f), Ink.Gold, 0.85f);
				return;
			}
			float ex = r.X + 18f + Indent;
			UiDraw.Rect(sb, new Rectangle((int)ex - 8, r.Y + 10, 3, 3), Selected ? Ink.Gold : Ink.Faint);
			string shown = Locked ? $"{LockMark} {text}" : text;
			Color c = Locked ? Ink.Faint : Selected ? Ink.Text : Ink.Soft;
			float s = 0.85f;
			float w = UiDraw.Width(shown, s);
			float room = right - ex - (Unread ? 12f : 0f);
			if (w > room && w > 0f)
				s *= room / w;
			w = UiDraw.Width(shown, s);
			UiDraw.Text(sb, shown, new Vector2(ex, r.Y + 3f), c, s);
			if (Selected)
				UiDraw.Text(sb, shown, new Vector2(ex + 1f, r.Y + 3f), c, s);
			if (Unread)
				UiDraw.Rect(sb, new Rectangle((int)(ex + w + 6f), r.Y + 8, 6, 6), Ink.Red);
			if (IsMouseHovering && CardId != null)
				CodexUi.ShowCard(CardId);
		}
	}

	/// <summary>Category bookmarks on the right edge of the book. Click jumps to the first page of the category.</summary>
	internal sealed class CodexTabs : UIElement
	{
		private readonly Action<string> jump;

		public string Active;

		public CodexTabs(Action<string> jump) => this.jump = jump;

		private Rectangle TabRect(int i, bool active)
		{
			CalculatedStyle d = GetDimensions();
			float pitch = Math.Min(36f, d.Height / Math.Max(1, CodexRegistry.Categories.Count));
			return new Rectangle((int)d.X, (int)(d.Y + i * pitch), active ? 24 : 18, (int)pitch - 3);
		}

		private int HoverTab()
		{
			Point m = Main.MouseScreen.ToPoint();
			for (int i = 0; i < CodexRegistry.Categories.Count; i++)
				if (TabRect(i, CodexRegistry.Categories[i] == Active).Contains(m))
					return i;
			return -1;
		}

		public override bool ContainsPoint(Vector2 point)
		{
			CalculatedStyle d = GetDimensions();
			return point.X >= d.X && point.X <= d.X + 26f && point.Y >= d.Y && point.Y <= d.Y + d.Height;
		}

		public override void LeftClick(UIMouseEvent evt)
		{
			base.LeftClick(evt);
			int i = HoverTab();
			if (i >= 0) {
				SoundEngine.PlaySound(SoundID.MenuTick);
				jump(CodexRegistry.Categories[i]);
			}
		}

		protected override void DrawSelf(SpriteBatch sb)
		{
			int hover = HoverTab();
			for (int i = 0; i < CodexRegistry.Categories.Count; i++) {
				string cat = CodexRegistry.Categories[i];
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
			float scale = 0.8f;
			float room = r.Width - 18f;
			float w = UiDraw.Width(Text, scale);
			if (w > room && w > 0f)
				scale *= room / w;
			UiDraw.Text(sb, Text, new Vector2(r.X + 12f, r.Y + (r.Height - UiDraw.LineHeight(scale)) / 2f + 1f), done ? Ink.Good : Ink.Dark, scale);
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
		private int blink;

		public string Text { get; private set; } = "";
		public bool Focused { get; private set; }

		public CodexSearchBox(string hint) => this.hint = hint;

		public void Clear()
		{
			Text = "";
			Focused = false;
		}

		public override void LeftClick(UIMouseEvent evt)
		{
			Main.clrInput();
			Focused = true;
			SoundEngine.PlaySound(SoundID.MenuTick);
		}

		public override void RightClick(UIMouseEvent evt) => Text = "";

		public override void Update(GameTime gameTime)
		{
			base.Update(gameTime);
			if (Focused && Main.mouseLeft && !IsMouseHovering)
				Focused = false;
		}

		protected override void DrawSelf(SpriteBatch spriteBatch)
		{
			Rectangle r = GetDimensions().ToRectangle();
			UiDraw.Rect(spriteBatch, r, Focused ? Ink.Gold : new Color(122, 100, 72));
			UiDraw.Rect(spriteBatch, new Rectangle(r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2), new Color(238, 226, 190));
			UiDraw.Rect(spriteBatch, new Rectangle(r.X + 1, r.Y + 1, r.Width - 2, 2), new Color(200, 180, 138));
			if (Focused) {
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
				blink++;
			}
			string shown = Text;
			if (Focused && blink / 20 % 2 == 1)
				shown += "|";
			bool empty = Text.Length == 0 && !Focused;
			// magnifier: a ring and a handle
			var m = new Rectangle(r.X + 8, r.Y + 8, 9, 9);
			UiDraw.Rect(spriteBatch, m, Ink.Faint);
			UiDraw.Rect(spriteBatch, new Rectangle(m.X + 2, m.Y + 2, 5, 5), new Color(238, 226, 190));
			UiDraw.Rect(spriteBatch, new Rectangle(m.Right - 1, m.Bottom - 1, 4, 4), Ink.Faint);
			UiDraw.Text(spriteBatch, empty ? hint : shown, new Vector2(r.X + 26f, r.Y + (r.Height - UiDraw.LineHeight(0.85f)) / 2f + 1f), empty ? Ink.Faint : Ink.Text, 0.85f);
		}
	}

	/// <summary>The "next step" line: the first undone step of the first route page that has one.</summary>
	public static class CodexNext
	{
		public static bool Find(Player player, out CodexEntry route, out CodexStep step)
		{
			CodexPlayer cp = player.GetModPlayer<CodexPlayer>();
			foreach (CodexEntry e in CodexRegistry.Entries) {
				if (e.Steps.Count == 0 || !cp.IsOpen(e.Id))
					continue;
				foreach (CodexStep s in e.Steps) {
					if (s.Done != null && !s.Done(player)) {
						route = e;
						step = s;
						return true;
					}
				}
			}
			route = null;
			step = null;
			return false;
		}
	}
}
