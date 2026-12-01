using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.GameContent.UI.Elements;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;

namespace ArcaneResonance.Content.Codex
{
	/// <summary>
	/// The codex window: a tree (categories and pages) on the left, the page on the right. Vanilla blue panels, centred,
	/// sized to leave the hotbar, minimap and life/mana bars free. Text scrolls (mouse wheel or bar), pages have back and home,
	/// and the search box matches page titles and (for open pages) their text.
	/// </summary>
	public sealed class CodexPanel : UIState
	{
		private enum Kind { Title, Crumb, Heading, Para, Lore, Warn, Link, Icons, Step, Gap }

		private sealed record Block(Kind Kind, string Text = null, Color? Color = null, string Link = null, int[] Items = null);

		private static readonly Color Gold = new(255, 225, 130);
		private static readonly Color Lore = new(185, 175, 215);
		private static readonly Color Body = new(235, 235, 235);
		private static readonly Color Dim = new(140, 150, 175);
		private static readonly Color Bad = new(255, 170, 110);

		private UIPanel root, leftBox, rightBox;
		private UIList tree, article;
		private UIScrollbar treeBar, articleBar;
		private UIText nextLine;
		private CodexSearchBox search;
		private UITextPanel<string> backBtn, homeBtn, closeBtn;

		private readonly List<string> history = new();
		private readonly HashSet<string> folded = new();
		private string current;
		private int treeSig = int.MinValue, articleSig = int.MinValue;
		private bool layoutDone;

		public string Current => current;

		public override void OnInitialize()
		{
			root = new UIPanel();
			root.HAlign = 0.5f;
			root.SetPadding(0f);
			Append(root);

			var title = new UIText(CodexText.Get("UI.Title"), 1.15f) { TextOriginX = 0f };
			title.Left.Set(16f, 0f);
			title.Top.Set(12f, 0f);
			root.Append(title);

			homeBtn = Button(CodexText.Get("UI.Home"), 168f, 56f, () => Go(CodexRegistry.Get("guide.home")?.Id, true));
			backBtn = Button(CodexText.Get("UI.Back"), 230f, 56f, Back);
			closeBtn = Button("X", 0f, 34f, CodexUISystem.Close);
			closeBtn.HAlign = 1f;
			closeBtn.Left.Set(-10f, 0f);

			search = new CodexSearchBox(CodexText.Get("UI.Search"));
			search.Top.Set(8f, 0f);
			search.Width.Set(180f, 0f);
			search.Height.Set(30f, 0f);
			search.HAlign = 1f;
			search.Left.Set(-54f, 0f);
			root.Append(search);

			nextLine = new UIText("", 0.85f) { TextOriginX = 0f, IsWrapped = false };
			nextLine.Left.Set(16f, 0f);
			nextLine.Top.Set(46f, 0f);
			nextLine.Width.Set(-32f, 1f);
			nextLine.Height.Set(22f, 0f);
			nextLine.OnLeftClick += (_, _) => {
				if (CodexNext.Find(Main.LocalPlayer, out CodexEntry e, out _))
					Go(e.Id, true);
			};
			root.Append(nextLine);

			leftBox = Box(12f, 0f, 236f);
			tree = new UIList { ListPadding = 1f };
			tree.Width.Set(-20f, 1f);
			tree.Height.Set(0f, 1f);
			tree.ManualSortMethod = _ => { };
			leftBox.Append(tree);
			treeBar = Bar(leftBox, tree);

			rightBox = Box(258f, 0f, 0f);
			rightBox.Width.Set(-270f, 1f);
			article = new UIList { ListPadding = 3f };
			article.Width.Set(-22f, 1f);
			article.Height.Set(0f, 1f);
			article.ManualSortMethod = _ => { };
			rightBox.Append(article);
			articleBar = Bar(rightBox, article);
		}

		private UITextPanel<string> Button(string text, float left, float width, Action click)
		{
			var b = new UITextPanel<string>(text, 0.8f);
			b.Left.Set(left, 0f);
			b.Top.Set(8f, 0f);
			b.Width.Set(width, 0f);
			b.Height.Set(30f, 0f);
			b.PaddingTop = b.PaddingBottom = 5f;
			b.OnLeftClick += (_, _) => {
				SoundEngine.PlaySound(SoundID.MenuTick);
				click();
			};
			b.OnMouseOver += (_, _) => b.BorderColor = Color.Gold;
			b.OnMouseOut += (_, _) => b.BorderColor = Color.Black;
			root.Append(b);
			return b;
		}

		private UIPanel Box(float left, float top, float width)
		{
			var box = new UIPanel();
			box.Left.Set(left, 0f);
			box.Top.Set(74f, 0f);
			box.Width.Set(width, 0f);
			box.Height.Set(-86f, 1f);
			box.BackgroundColor = new Color(28, 36, 72) * 0.92f;
			box.SetPadding(8f);
			root.Append(box);
			return box;
		}

		private static UIScrollbar Bar(UIPanel box, UIList list)
		{
			var bar = new UIScrollbar();
			bar.HAlign = 1f;
			bar.Height.Set(0f, 1f);
			bar.Top.Set(2f, 0f);
			list.SetScrollbar(bar);
			box.Append(bar);
			return bar;
		}

		/// <summary>Size of the window from the current UI size: wide enough to read, narrow enough to keep the HUD clear.</summary>
		public void Relayout()
		{
			float w = Main.screenWidth / Main.UIScale, h = Main.screenHeight / Main.UIScale;
			float width = MathHelper.Clamp(w - 560f, 600f, 900f);
			width = Math.Min(width, w - 24f);
			float height = MathHelper.Clamp(h - 190f, 360f, 600f);
			root.Width.Set(width, 0f);
			root.Height.Set(height, 0f);
			root.Top.Set(Math.Max(70f, (h - height) * 0.42f), 0f);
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

		// ---------- update ----------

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

			if (root.ContainsPoint(Main.MouseScreen)) {
				player.mouseInterface = true;
				PlayerInput.LockVanillaMouseScroll("ArcaneResonance/Codex");
			}
			backBtn.TextColor = history.Count > 0 ? Color.White : Color.Gray;
		}

		private void UpdateNext(Player player)
		{
			if (CodexNext.Find(player, out CodexEntry route, out CodexStep step)) {
				string line = CodexText.Format("UI.Next", CodexText.Title(route.Id), CodexText.Get($"Entries.{route.Id}.Step.{step.Id}"));
				nextLine.SetText(line);
				nextLine.TextColor = Gold;
			}
			else {
				nextLine.SetText(CodexText.Get("UI.NextDone"));
				nextLine.TextColor = new Color(150, 220, 150);
			}
		}

		// ---------- tree ----------

		private void RebuildTree(CodexPlayer cp)
		{
			float keep = treeBar.ViewPosition;
			tree.Clear();
			string q = search.Text.Trim();
			if (q.Length > 0) {
				var hits = CodexRegistry.Entries.Where(e => Matches(e, q, cp)).ToList();
				TreeText(CodexText.Format("UI.Found", hits.Count), Gold, null, 0.85f);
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
					string mark = fold ? "+ " : "- ";
					string text = $"{mark}{CodexText.CategoryName(cat)} ({open}/{list.Count})" + (unread > 0 ? " [c/ff8a8a:*]" : "");
					TreeText(text, Gold, () => {
						if (!folded.Remove(cat))
							folded.Add(cat);
						SoundEngine.PlaySound(SoundID.MenuTick);
					}, 0.92f);
					if (!fold)
						foreach (CodexEntry e in list)
							TreeEntry(e, cp, 10f);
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
			string title = CodexText.Title(e.Id);
			string text = open ? title : $"[c/8a8fa8:{CodexText.Get("UI.LockMark")}] {title}";
			if (open && !cp.IsRead(e.Id))
				text += " [c/ff8a8a:*]";
			Color c = e.Id == current ? Gold : open ? Body : Dim;
			TreeText(text, c, () => Go(e.Id, true), 0.85f, indent);
		}

		private void TreeText(string text, Color color, Action click, float scale, float indent = 0f)
		{
			var t = new UIText(text, scale) { TextOriginX = 0f, TextColor = color };
			t.Width.Set(0f, 1f);
			t.Height.Set(22f, 0f);
			t.PaddingLeft = indent;
			if (click != null) {
				t.OnLeftClick += (_, _) => click();
				Color baseColor = color;
				t.OnMouseOver += (_, _) => t.TextColor = Color.White;
				t.OnMouseOut += (_, _) => t.TextColor = baseColor;
			}
			tree.Add(t);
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
			int sig = 17;
			foreach (Block b in blocks)
				sig = HashCode.Combine(sig, b.Kind, b.Text, b.Link, b.Color);
			if (sig == articleSig)
				return;
			articleSig = sig;
			float keep = articleBar.ViewPosition;
			article.Clear();
			foreach (Block b in blocks)
				article.Add(Render(b));
			article.Recalculate();
			articleBar.ViewPosition = keep;
		}

		private List<Block> BuildBlocks(CodexEntry e, Player player, CodexPlayer cp)
		{
			var list = new List<Block>();
			bool open = cp.IsOpen(e.Id);
			list.Add(new Block(Kind.Title, CodexText.Title(e.Id)));
			list.Add(new Block(Kind.Crumb, CodexText.CategoryName(e.Category), Dim));
			int[] items = e.ItemTypes.Select(f => f()).Where(t => t > 0).Distinct().ToArray();

			if (!open) {
				list.Add(new Block(Kind.Warn, CodexText.Get("UI.LockedHead")));
				list.Add(new Block(Kind.Para, CodexText.Opt($"Entries.{e.Id}.Hint") ?? CodexText.Get("UI.LockedNoHint"), Bad));
				return list;
			}
			AddText(list, e, "Lore", Kind.Lore);
			AddSection(list, e, "What", "UI.What");
			AddSection(list, e, "How", "UI.How");
			AddSection(list, e, "Obtain", "UI.Obtain");
			if (e.Steps.Count > 0) {
				list.Add(new Block(Kind.Heading, CodexText.Get("UI.Steps")));
				foreach (CodexStep s in e.Steps) {
					bool done = s.Done != null && s.Done(player);
					string txt = CodexText.Get($"Entries.{e.Id}.Step.{s.Id}");
					list.Add(new Block(Kind.Step, txt, done ? new Color(150, 225, 150) : Body, s.Link));
				}
			}
			if (e.Dynamic != null) {
				list.Add(new Block(Kind.Heading, CodexText.Get("UI.Records")));
				bool any = false;
				foreach ((string text, Color color) in e.Dynamic(player)) {
					list.Add(new Block(Kind.Para, text, color));
					any = true;
				}
				if (!any)
					list.Add(new Block(Kind.Para, CodexText.Get("UI.RecordsEmpty"), Dim));
			}
			if (items.Length > 0) {
				list.Add(new Block(Kind.Heading, CodexText.Get("UI.Items")));
				list.Add(new Block(Kind.Icons, Items: items));
			}
			if (e.Related.Count > 0) {
				list.Add(new Block(Kind.Heading, CodexText.Get("UI.Related")));
				foreach (string r in e.Related) {
					bool ropen = cp.IsOpen(r);
					list.Add(new Block(Kind.Link, (ropen ? "" : $"[c/8a8fa8:{CodexText.Get("UI.LockMark")}] ") + CodexText.Title(r), ropen ? Gold : Dim, r));
				}
			}
			return list;
		}

		private static void AddText(List<Block> list, CodexEntry e, string key, Kind kind)
		{
			string s = CodexText.Opt($"Entries.{e.Id}.{key}");
			if (s == null)
				return;
			foreach (string para in s.Split('\n'))
				if (para.Length > 0)
					list.Add(new Block(kind, para, kind == Kind.Lore ? Lore : Body));
		}

		private static void AddSection(List<Block> list, CodexEntry e, string key, string headKey)
		{
			if (!CodexText.Has($"Entries.{e.Id}.{key}"))
				return;
			list.Add(new Block(Kind.Heading, CodexText.Get(headKey)));
			AddText(list, e, key, Kind.Para);
		}

		private UIElement Render(Block b)
		{
			switch (b.Kind) {
				case Kind.Title:
					return Wrapped(b.Text, 1.3f, Gold, 4f);
				case Kind.Crumb:
					return Wrapped(b.Text, 0.78f, b.Color ?? Dim, 6f);
				case Kind.Heading:
					return Wrapped(b.Text, 1.02f, new Color(130, 205, 255), 2f, 8f);
				case Kind.Warn:
					return Wrapped(b.Text, 1.0f, Bad, 2f);
				case Kind.Lore:
					return Wrapped(b.Text, 0.88f, b.Color ?? Lore, 6f);
				case Kind.Step: {
					bool done = b.Color is Color col && col.G > 200 && col.R < 200;
					UIText t = Wrapped((done ? "[c/96e196:(x)] " : "( ) ") + b.Text, 0.92f, b.Color ?? Body, 4f);
					if (b.Link != null) {
						string link = b.Link;
						t.OnLeftClick += (_, _) => Go(link, true);
						t.OnMouseOver += (_, _) => t.TextColor = Color.White;
						Color c0 = b.Color ?? Body;
						t.OnMouseOut += (_, _) => t.TextColor = c0;
					}
					return t;
				}
				case Kind.Link: {
					UIText t = Wrapped(b.Text, 0.92f, b.Color ?? Gold, 0f);
					string link = b.Link;
					t.OnLeftClick += (_, _) => Go(link, true);
					Color c0 = b.Color ?? Gold;
					t.OnMouseOver += (_, _) => t.TextColor = Color.White;
					t.OnMouseOut += (_, _) => t.TextColor = c0;
					return t;
				}
				case Kind.Icons: {
					var row = new UIElement();
					row.Width.Set(0f, 1f);
					row.Height.Set(44f * (1 + (b.Items.Length - 1) / 8), 0f);
					for (int i = 0; i < b.Items.Length; i++) {
						var icon = new CodexItemIcon(b.Items[i]);
						icon.Left.Set((i % 8) * 44f, 0f);
						icon.Top.Set((i / 8) * 44f, 0f);
						row.Append(icon);
					}
					return row;
				}
				default:
					return Wrapped(b.Text ?? "", 0.95f, b.Color ?? Body, 6f);
			}
		}

		private static UIText Wrapped(string text, float scale, Color color, float bottom, float top = 0f)
		{
			var t = new UIText(text, scale) { IsWrapped = true, TextOriginX = 0f, TextColor = color, WrappedTextBottomPadding = bottom };
			t.Width.Set(0f, 1f);
			t.PaddingTop = top;
			return t;
		}
	}

	/// <summary>An item picture with its normal tooltip on hover. The hover key works on it too.</summary>
	public sealed class CodexItemIcon : UIElement
	{
		private readonly Item item = new();

		public CodexItemIcon(int type)
		{
			item.SetDefaults(type);
			Width.Set(40f, 0f);
			Height.Set(40f, 0f);
		}

		protected override void DrawSelf(SpriteBatch spriteBatch)
		{
			CalculatedStyle d = GetDimensions();
			Rectangle box = d.ToRectangle();
			Utils.DrawInvBG(spriteBatch, box, new Color(40, 50, 100) * 0.9f);
			Main.instance.LoadItem(item.type);
			Texture2D tex = TextureAssets.Item[item.type].Value;
			Rectangle frame = Main.itemAnimations[item.type] != null ? Main.itemAnimations[item.type].GetFrame(tex) : tex.Frame();
			float scale = Math.Min(1f, 30f / Math.Max(frame.Width, frame.Height));
			spriteBatch.Draw(tex, d.Center(), frame, Color.White, 0f, frame.Size() / 2f, scale, SpriteEffects.None, 0f);
			if (IsMouseHovering) {
				Main.HoverItem = item.Clone();
				Main.hoverItemName = item.Name;
			}
		}
	}

	/// <summary>One-line text box (Terraria's own one is internal). Right-click clears. Typing is blocked from the game while it has focus.</summary>
	public sealed class CodexSearchBox : UIPanel
	{
		private readonly string hint;
		private int blink;

		public string Text { get; private set; } = "";
		public bool Focused { get; private set; }

		public CodexSearchBox(string hint)
		{
			this.hint = hint;
			BackgroundColor = new Color(20, 26, 55) * 0.95f;
			SetPadding(6f);
		}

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
			base.DrawSelf(spriteBatch);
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
			CalculatedStyle d = GetInnerDimensions();
			string shown = Text;
			if (Focused && blink / 20 % 2 == 1)
				shown += "|";
			bool empty = Text.Length == 0 && !Focused;
			Utils.DrawBorderString(spriteBatch, empty ? hint : shown, new Vector2(d.X + 2f, d.Y + 1f), empty ? Color.Gray : Color.White, 0.85f);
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
