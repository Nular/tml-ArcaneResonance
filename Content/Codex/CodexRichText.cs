using System;
using System.Collections.Generic;
using ArcaneResonance.Common;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.UI;

namespace ArcaneResonance.Content.Codex
{
	/// <summary>Small drawing helpers shared by the codex elements: category colours and icons, item pictures, hover cards.</summary>
	public static class CodexUi
	{
		/// <summary>Colour of each category (tab and icon tint), in the order of CodexData.CategoryOrder.</summary>
		private static readonly Color[] CategoryColors = {
			new(222, 190, 120), new(170, 235, 210), new(150, 90, 255), new(255, 214, 120), new(255, 128, 48), new(110, 220, 90),
			new(255, 70, 170), new(235, 190, 90), new(64, 150, 255), new(205, 150, 120), new(160, 170, 190), new(200, 120, 120),
		};

		public static int CategoryIndex(string category) => Math.Max(0, CodexRegistry.Categories.IndexOf(category));

		public static Color CategoryColor(string category) => CategoryColors[CategoryIndex(category) % CategoryColors.Length];

		/// <summary>Draws the category icon (16x16 texture pixels, scaled to fit) tinted with the category colour.</summary>
		public static void CategoryIcon(SpriteBatch sb, Rectangle box, string category, Color? tint = null)
		{
			int i = CategoryIndex(category);
			Texture2D t = UiTex.Get("CategoryIcons.png");
			var src = new Rectangle(i * 18, 0, 16, 16);
			var dest = new Rectangle(box.X + (box.Width - 16) / 2, box.Y + (box.Height - 16) / 2, 16, 16);
			sb.Draw(t, dest, src, tint ?? CategoryColor(category));
		}

		public static void Marker(SpriteBatch sb, Vector2 pos, CodexKeyKind kind, Color color)
		{
			int i = kind == CodexKeyKind.Item ? 0 : kind == CodexKeyKind.Aspect ? 1 : 2;
			sb.Draw(UiTex.Get("Markers.png"), new Rectangle((int)pos.X, (int)pos.Y, 16, 16), new Rectangle(i * 18, 0, 16, 16), color);
		}

		public static Color KindColor(CodexKeyKind kind) => kind switch {
			CodexKeyKind.Item => Ink.LinkItem,
			CodexKeyKind.Aspect => Ink.LinkAspect,
			_ => Ink.LinkPage,
		};

		/// <summary>An item picture centred in <paramref name="box"/>, fitted to 30 pixels.</summary>
		public static void DrawItem(SpriteBatch sb, Rectangle box, int type)
		{
			Main.instance.LoadItem(type);
			Texture2D tex = TextureAssets.Item[type].Value;
			Rectangle frame = Main.itemAnimations[type] != null ? Main.itemAnimations[type].GetFrame(tex) : tex.Frame();
			float scale = Math.Min(1f, 30f / Math.Max(frame.Width, frame.Height));
			sb.Draw(tex, box.Center.ToVector2(), frame, Color.White, 0f, frame.Size() / 2f, scale, SpriteEffects.None, 0f);
		}

		/// <summary>The hover card of a page: its item (or category icon), category name and one-line brief.</summary>
		public static void ShowCard(string id)
		{
			CodexEntry e = CodexRegistry.Get(id);
			if (e == null)
				return;
			int item = CodexIndex.IconItem(e);
			Action<SpriteBatch, Rectangle> icon = (sb, r) => {
				UiDraw.Nine(sb, UiTex.Get("Slot.png"), r, 10, Color.White);
				if (item > 0)
					DrawItem(sb, r, item);
				else
					CategoryIcon(sb, r, e.Category);
			};
			// a page that is not open yet keeps its brief to itself
			bool open = Main.LocalPlayer.GetModPlayer<CodexPlayer>().IsOpen(id);
			UiCard.Show(Main.MouseScreen, CodexText.Title(id), CodexText.CategoryName(e.Category),
				open ? CodexIndex.Brief(id) : CodexText.Get("UI.PendingCard"), icon, crisp: true);
		}
	}

	/// <summary>
	/// Wrapped ink text of a page. Keywords (<see cref="CodexHit"/>) are coloured by kind with a marker and a dotted underline;
	/// hovering one shows its card, clicking opens its page. With <paramref name="wholeLink"/> the whole text is one link.
	/// </summary>
	public sealed class CodexRichText : UIElement
	{
		private struct Seg
		{
			public string Text;
			public float X;
			public int Line;
			public int Hit;
			public bool Marker;
		}

		private const float MarkerW = 15f;

		private readonly string text;
		private readonly float scale;
		private readonly Color color;
		private readonly bool bold;
		private readonly List<CodexHit> hits;
		private readonly Action<string> go;
		private readonly string wholeLink;
		private readonly float bottom;
		private readonly CodexKeyKind[] kinds;

		private readonly List<Seg> segs = new();
		private readonly List<(Rectangle rect, int hit)> hitRects = new();
		private float laidWidth = -1f;
		private readonly float lineH;
		private readonly Func<string, bool> isOpen;

		public Color? LinkColor;

		public CodexRichText(string text, float scale, Color color, float bottom, List<CodexHit> hits = null, Action<string> go = null,
			string wholeLink = null, bool bold = false, Func<string, bool> isOpen = null)
		{
			this.isOpen = isOpen;
			this.text = text ?? "";
			this.scale = scale;
			this.color = color;
			this.bottom = bottom;
			this.hits = hits ?? new List<CodexHit>();
			this.go = go;
			this.wholeLink = wholeLink;
			this.bold = bold;
			kinds = new CodexKeyKind[this.hits.Count];
			for (int i = 0; i < kinds.Length; i++)
				kinds[i] = CodexIndex.KindOf(CodexRegistry.Get(this.hits[i].EntryId));
			lineH = MathF.Ceiling(UiDraw.LineHeight(scale)) + 4f; // whole pixels, so every line sits on the same pixel grid
			Width.Set(0f, 1f);
			Height.Set(lineH + bottom, 0f);
		}

		public override void Recalculate()
		{
			base.Recalculate();
			float w = GetInnerDimensions().Width;
			if (w <= 0f || Math.Abs(w - laidWidth) < 0.5f)
				return;
			laidWidth = w;
			Layout(w);
			base.Recalculate();
		}

		private int[] HitOf()
		{
			var of = new int[text.Length];
			Array.Fill(of, -1);
			for (int h = 0; h < hits.Count; h++)
				for (int i = hits[h].Start; i < hits[h].Start + hits[h].Length && i < text.Length; i++)
					of[i] = h;
			return of;
		}

		private void Layout(float width)
		{
			segs.Clear();
			hitRects.Clear();
			int[] hitOf = HitOf();
			// pass 1: where each line starts
			var starts = new List<int> { 0 };
			float x = 0f;
			int lineStart = 0;
			for (int i = 0; i < text.Length; i++) {
				bool opens = hitOf[i] >= 0 && hits[hitOf[i]].Start == i;
				float cw = UiDraw.CharW(text[i], scale) + (opens ? MarkerW : 0f);
				if (x + cw > width && i > lineStart) {
					int br = i;
					if (UiDraw.IsWordChar(text[i]) && UiDraw.IsWordChar(text[i - 1])) {
						int j = i;
						while (j > lineStart && UiDraw.IsWordChar(text[j - 1]))
							j--;
						if (j > lineStart)
							br = j;
					}
					starts.Add(br);
					lineStart = br;
					x = 0f;
					i = br - 1;
					continue;
				}
				x += cw;
			}
			// pass 2: segments per line, split where the keyword changes
			for (int l = 0; l < starts.Count; l++) {
				int a = starts[l], b = l + 1 < starts.Count ? starts[l + 1] : text.Length;
				float px = 0f;
				int s = a;
				while (s < b) {
					int h = hitOf[s];
					int e = s;
					while (e < b && hitOf[e] == h)
						e++;
					bool marker = h >= 0 && hits[h].Start == s;
					if (marker)
						px += MarkerW;
					string piece = text[s..e];
					float w = UiDraw.Width(piece, scale);
					segs.Add(new Seg { Text = piece, X = px, Line = l, Hit = h, Marker = marker });
					if (h >= 0) {
						float left = marker ? px - MarkerW : px;
						hitRects.Add((new Rectangle((int)left, (int)(l * lineH), (int)(w + (marker ? MarkerW : 0f)) + 1, (int)lineH), h));
					}
					px += w;
					s = e;
				}
			}
			Height.Set(starts.Count * lineH + bottom, 0f);
		}

		private int HoveredHit()
		{
			if (!IsMouseHovering || hitRects.Count == 0)
				return -1;
			Vector2 m = Main.MouseScreen - GetDimensions().Position();
			foreach ((Rectangle rect, int hit) in hitRects)
				if (rect.Contains(m.ToPoint()))
					return hit;
			return -1;
		}

		public override void LeftClick(UIMouseEvent evt)
		{
			base.LeftClick(evt);
			int h = HoveredHit();
			if (h >= 0)
				go?.Invoke(hits[h].EntryId);
			else if (wholeLink != null)
				go?.Invoke(wholeLink);
		}

		protected override void DrawSelf(SpriteBatch sb)
		{
			if (laidWidth < 0f)
				Recalculate();
			Vector2 origin = GetDimensions().Position();
			int hot = HoveredHit();
			bool wholeHot = wholeLink != null && IsMouseHovering;
			if (hot >= 0) {
				foreach ((Rectangle rect, int hit) in hitRects)
					if (hit == hot)
						UiDraw.Rect(sb, new Rectangle((int)origin.X + rect.X - 1, (int)origin.Y + rect.Y + 1, rect.Width + 2, rect.Height - 2), Ink.Hover);
				CodexUi.ShowCard(hits[hot].EntryId);
			}
			else if (wholeHot) {
				UiDraw.Rect(sb, GetDimensions().ToRectangle(), Ink.Hover * 0.8f);
				if (CodexRegistry.Get(wholeLink) is { } linked && Main.LocalPlayer.GetModPlayer<CodexPlayer>().IsVisible(wholeLink))
					CodexUi.ShowCard(linked.Id);
			}
			foreach (Seg s in segs) {
				var p = new Vector2(MathF.Round(origin.X + s.X), MathF.Round(origin.Y + s.Line * lineH));
				if (s.Hit < 0) {
					Color c = wholeLink != null && LinkColor.HasValue ? LinkColor.Value : color;
					UiDraw.Text(sb, s.Text, p, c, scale);
					if (bold)
						UiDraw.Text(sb, s.Text, p + new Vector2(1f, 0f), c, scale);
					continue;
				}
				CodexKeyKind kind = kinds[s.Hit];
				// a keyword of a page that is visible but not open yet: grey, still a link
				Color kc = isOpen != null && !isOpen(hits[s.Hit].EntryId) ? Ink.Faint : CodexUi.KindColor(kind);
				if (s.Marker)
					CodexUi.Marker(sb, p + new Vector2(-MarkerW + 1f, 2f), kind, kc);
				UiDraw.Text(sb, s.Text, p, kc, scale);
				float w = UiDraw.Width(s.Text, scale);
				float uy = p.Y + lineH - 3f;
				for (float ux = p.X; ux < p.X + w; ux += 4f)
					UiDraw.Rect(sb, new Rectangle((int)ux, (int)uy, 2, 1), kc);
			}
		}
	}

	/// <summary>A section heading: a small diamond, the text in gold-brown and a thin rule to the right.</summary>
	public sealed class CodexHeading : UIElement
	{
		private readonly string text;

		public CodexHeading(string text)
		{
			this.text = text;
			Width.Set(0f, 1f);
			Height.Set(UiDraw.LineHeight(1f) + 12f, 0f);
		}

		protected override void DrawSelf(SpriteBatch sb)
		{
			CalculatedStyle d = GetDimensions();
			float y = d.Y + 8f;
			var diamond = new Rectangle((int)d.X + 2, (int)y + 9, 6, 6);
			UiDraw.Rect(sb, diamond, Ink.Gold);
			UiDraw.Rect(sb, new Rectangle(diamond.X + 1, diamond.Y + 1, 4, 4), new Color(224, 170, 72));
			var p = new Vector2(d.X + 14f, y);
			UiDraw.Text(sb, text, p, Ink.Gold, 1f);
			UiDraw.Text(sb, text, p + new Vector2(1f, 0f), Ink.Gold, 1f);
			float w = UiDraw.Width(text, 1f);
			int rx = (int)(p.X + w + 8f);
			if (rx < d.X + d.Width)
				UiDraw.Rect(sb, new Rectangle(rx, (int)y + 12, (int)(d.X + d.Width) - rx, 1), new Color(168, 148, 106));
		}
	}
}
