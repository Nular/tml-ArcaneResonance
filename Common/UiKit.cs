using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using ReLogic.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.GameContent.UI.Elements;
using Terraria.ModLoader;
using Terraria.UI;

namespace ArcaneResonance.Common
{
	/// <summary>
	/// M3-UI: the shared look of the codex book and the research desk. Textures live in Content/UI (made by tools/art/m3_ui_tex.py),
	/// ink text is drawn without the game's black outline so it reads on parchment, and hover cards are drawn last so no list clips them.
	/// </summary>
	public static class UiTex
	{
		private static readonly Dictionary<string, Asset<Texture2D>> cache = new();

		public static Texture2D Get(string name)
		{
			if (!cache.TryGetValue(name, out Asset<Texture2D> asset)) {
				// asset paths have no extension: "Plaque.png" -> ArcaneResonance/Content/UI/Plaque
				string path = name.EndsWith(".png", StringComparison.Ordinal) ? name[..^4] : name;
				asset = ModContent.Request<Texture2D>("ArcaneResonance/Content/UI/" + path, AssetRequestMode.ImmediateLoad);
				cache[name] = asset;
			}
			return asset.Value;
		}

		internal static void Clear() => cache.Clear();
	}

	public sealed class UiKitSystem : ModSystem
	{
		public override void Unload()
		{
			UiTex.Clear();
			UiDraw.ClearCache();
		}
	}

	/// <summary>Colours of the parchment look.</summary>
	public static class Ink
	{
		public static readonly Color Text = new(59, 36, 22);
		public static readonly Color Soft = new(90, 64, 40);
		public static readonly Color Faint = new(150, 124, 86);
		public static readonly Color Gold = new(150, 92, 30);
		public static readonly Color LinkItem = new(29, 90, 134);
		public static readonly Color LinkPage = new(106, 42, 156);
		public static readonly Color LinkAspect = new(160, 100, 20);
		public static readonly Color Red = new(192, 40, 56);
		public static readonly Color Good = new(52, 112, 52);
		public static readonly Color Cream = new(255, 246, 220);
		public static readonly Color Dark = new(61, 33, 20);
		public static readonly Color Hover = new(243, 220, 134);
	}

	public static class UiDraw
	{
		private static readonly Dictionary<char, float> charWidth = new();

		internal static void ClearCache() => charWidth.Clear();

		private static DynamicSpriteFont Font => FontAssets.MouseText.Value;

		public static float Width(string s, float scale) => string.IsNullOrEmpty(s) ? 0f : Font.MeasureString(s).X * scale;

		public static float LineHeight(float scale) => Font.LineSpacing * scale;

		public static float CharW(char c, float scale)
		{
			if (!charWidth.TryGetValue(c, out float w)) {
				w = Font.MeasureString(c.ToString()).X;
				charWidth[c] = w;
			}
			return w * scale;
		}

		public static void Text(SpriteBatch sb, string s, Vector2 pos, Color color, float scale, Color? shadow = null)
		{
			if (string.IsNullOrEmpty(s))
				return;
			// R4: a glyph drawn on a half pixel is filtered across two pixels, so strokes of the same text come out thick and thin.
			// Whole-pixel positions (and scale 1, where the glyph advances are whole too) keep every stroke the same weight.
			pos = new Vector2(MathF.Round(pos.X), MathF.Round(pos.Y));
			if (shadow.HasValue)
				sb.DrawString(Font, s, pos + new Vector2(1f, 1f), shadow.Value, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
			sb.DrawString(Font, s, pos, color, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
		}

		/// <summary>
		/// M5 B: the game's outlined text (for text on a dark or busy background) at scale 1 and on whole pixels, so the strokes keep one weight.
		/// anchorX / anchorY: 0 = pos is the left / top, 0.5 = the centre, 1 = the right / bottom (like Utils.DrawBorderString).
		/// </summary>
		public static void Border(SpriteBatch sb, string s, Vector2 pos, Color color, float anchorX = 0f, float anchorY = 0f)
		{
			if (string.IsNullOrEmpty(s))
				return;
			pos -= new Vector2(Width(s, 1f) * anchorX, LineHeight(1f) * anchorY);
			Utils.DrawBorderString(sb, s, new Vector2(MathF.Round(pos.X), MathF.Round(pos.Y)), color, 1f);
		}

		public static void Rect(SpriteBatch sb, Rectangle r, Color c) => sb.Draw(TextureAssets.MagicPixel.Value, r, new Rectangle(0, 0, 1, 1), c);

		public static bool IsWordChar(char c) => c < 128 && (char.IsLetterOrDigit(c) || c is '%' or '.' or '+' or '-');

		/// <summary>The text cut to <paramref name="maxWidth"/> with an ellipsis, at the same scale (a shrunk scale would blur the glyphs).</summary>
		public static string Ellipsize(string text, float maxWidth, float scale)
		{
			if (string.IsNullOrEmpty(text) || Width(text, scale) <= maxWidth)
				return text;
			const string dots = "...";
			float room = maxWidth - Width(dots, scale);
			int n = text.Length;
			while (n > 0 && Width(text[..n], scale) > room)
				n--;
			return text[..n] + dots;
		}

		/// <summary>Matches UserInterface.GetDimensions even before the next UIState recalculation.
		/// Main.screenWidth and Main.mouseX are already scaled during UpdateUI and in UI layers.</summary>
		public static Vector2 ScreenSize => Terraria.GameInput.PlayerInput.OriginalScreenSize / Main.UIScale;

		/// <summary>The current UI state's dimensions, with a fallback before its first layout.</summary>
		public static Vector2 UiScreen(UIState state)
		{
			CalculatedStyle d = state.GetDimensions();
			return d.Width < 200f || d.Height < 200f ? ScreenSize : new Vector2(d.Width, d.Height);
		}

		/// <summary>Breaks a text into lines by measured width. CJK breaks anywhere; a Latin word or a number is never split.</summary>
		public static List<string> Wrap(string text, float maxWidth, float scale)
		{
			var lines = new List<string>();
			foreach (string para in text.Split('\n')) {
				string cur = "";
				float w = 0f;
				foreach (char ch in para) {
					float cw = CharW(ch, scale);
					if (w + cw > maxWidth && cur.Length > 0) {
						int cut = cur.Length;
						// Keep closing punctuation with the preceding word or number (e.g. 30%).
						bool closing = "，。、：！？）」》".Contains(ch);
						if (closing)
							cut--;
						if (IsWordChar(ch) || (closing && IsWordChar(cur[cut])))
							while (cut > 0 && IsWordChar(cur[cut - 1]))
								cut--;
						if (cut > 0 && "（「《".Contains(cur[cut - 1]))
							cut--;
						if (cut == 0)
							cut = cur.Length;
						lines.Add(cur[..cut].TrimEnd());
						cur = cur[cut..].TrimStart();
						w = Width(cur, scale);
					}
					if (cur.Length == 0 && char.IsWhiteSpace(ch))
						continue;
					cur += ch;
					w += cw;
				}
				lines.Add(cur);
			}
			return lines;
		}

		/// <summary>
		/// Draws a 9-slice texture. <paramref name="border"/> is in texture pixels; the edges and the centre repeat
		/// (they are drawn as tiles, not stretched), so the texture's pixel grid stays crisp at any size.
		/// </summary>
		public static void Nine(SpriteBatch sb, Texture2D t, Rectangle d, int border, Color color)
		{
			if (d.Width <= 0 || d.Height <= 0)
				return;
			int b = border;
			int cw = t.Width - 2 * b, ch = t.Height - 2 * b;
			if (d.Width < 2 * b || d.Height < 2 * b) {
				sb.Draw(t, d, color);
				return;
			}
			sb.Draw(t, new Rectangle(d.X, d.Y, b, b), new Rectangle(0, 0, b, b), color);
			sb.Draw(t, new Rectangle(d.Right - b, d.Y, b, b), new Rectangle(t.Width - b, 0, b, b), color);
			sb.Draw(t, new Rectangle(d.X, d.Bottom - b, b, b), new Rectangle(0, t.Height - b, b, b), color);
			sb.Draw(t, new Rectangle(d.Right - b, d.Bottom - b, b, b), new Rectangle(t.Width - b, t.Height - b, b, b), color);
			int iw = d.Width - 2 * b, ih = d.Height - 2 * b;
			Tile(sb, t, new Rectangle(b, 0, cw, b), new Rectangle(d.X + b, d.Y, iw, b), color);
			Tile(sb, t, new Rectangle(b, t.Height - b, cw, b), new Rectangle(d.X + b, d.Bottom - b, iw, b), color);
			Tile(sb, t, new Rectangle(0, b, b, ch), new Rectangle(d.X, d.Y + b, b, ih), color);
			Tile(sb, t, new Rectangle(t.Width - b, b, b, ch), new Rectangle(d.Right - b, d.Y + b, b, ih), color);
			Tile(sb, t, new Rectangle(b, b, cw, ch), new Rectangle(d.X + b, d.Y + b, iw, ih), color);
		}

		/// <summary>Repeats <paramref name="src"/> over <paramref name="dest"/> (the last tile is cut, not scaled).</summary>
		public static void Tile(SpriteBatch sb, Texture2D t, Rectangle src, Rectangle dest, Color color)
		{
			if (src.Width <= 0 || src.Height <= 0)
				return;
			for (int y = 0; y < dest.Height; y += src.Height) {
				int th = Math.Min(src.Height, dest.Height - y);
				for (int x = 0; x < dest.Width; x += src.Width) {
					int tw = Math.Min(src.Width, dest.Width - x);
					sb.Draw(t, new Rectangle(dest.X + x, dest.Y + y, tw, th), new Rectangle(src.X, src.Y, tw, th), color);
				}
			}
		}

		/// <summary>Soft drop shadow: a few nested translucent rectangles.</summary>
		public static void Shadow(SpriteBatch sb, Rectangle r, int size, float strength)
		{
			for (int i = size; i >= 1; i--) {
				Rectangle s = r;
				s.Inflate(i, i);
				s.Offset(i / 2 + 2, i / 2 + 3);
				Rect(sb, s, Color.Black * (strength / size));
			}
		}
	}

	/// <summary>Wooden desk frame with a title plaque and dark trays. Rectangles are relative to the element.</summary>
	public sealed class WoodFrame : UIElement
	{
		public Rectangle Plaque;
		public readonly List<Rectangle> Trays = new();

		protected override void DrawSelf(SpriteBatch sb)
		{
			CalculatedStyle d = GetDimensions();
			var o = new Point((int)d.X, (int)d.Y);
			UiDraw.Shadow(sb, d.ToRectangle(), 7, 0.5f);
			UiDraw.Nine(sb, UiTex.Get("DeskFrame.png"), d.ToRectangle(), 24, Color.White);
			UiDraw.Nine(sb, UiTex.Get("Plaque.png"), new Rectangle(Plaque.X + o.X, Plaque.Y + o.Y, Plaque.Width, Plaque.Height), 12, Color.White);
			foreach (Rectangle t in Trays)
				UiDraw.Nine(sb, UiTex.Get("Tray.png"), new Rectangle(t.X + o.X, t.Y + o.Y, t.Width, t.Height), 8, new Color(150, 130, 190));
		}
	}

	/// <summary>One line of ink text (no outline). With <see cref="Fit"/> the scale shrinks until it fits the element's width.</summary>
	public sealed class InkLabel : UIElement
	{
		public string Text { get; private set; } = "";
		public Color Color;
		public float Scale;
		public bool Bold, Fit;
		public Color? Shadow;

		public InkLabel(string text, float scale, Color color, bool bold = false)
		{
			Scale = scale;
			Color = color;
			Bold = bold;
			SetText(text);
			Height.Set(UiDraw.LineHeight(scale), 0f);
		}

		public void SetText(string text)
		{
			text ??= "";
			if (text == Text)
				return;
			Text = text;
			if (!Fit)
				Width.Set(UiDraw.Width(text, Scale), 0f);
		}

		protected override void DrawSelf(SpriteBatch sb)
		{
			CalculatedStyle d = GetDimensions();
			float scale = Scale;
			if (Fit) {
				float w = UiDraw.Width(Text, scale);
				if (w > d.Width && w > 0f)
					scale *= d.Width / w;
			}
			Vector2 p = d.Position();
			UiDraw.Text(sb, Text, p, Color, scale, Shadow);
			if (Bold)
				UiDraw.Text(sb, Text, p + new Vector2(1f, 0f), Color, scale);
		}
	}

	/// <summary>
	/// Wrapped ink text whose content changes (research table text). Understands only the chat colour tag [c/RRGGBB:text];
	/// tag colours were chosen for a dark panel, so they are darkened to read on parchment. Call <see cref="SetText"/>,
	/// and when it returns true recalculate the list that holds this element.
	/// </summary>
	public sealed class InkParagraph : UIElement
	{
		private struct Piece
		{
			public string Text;
			public float X;
			public int Line;
			public Color Color;
		}

		private readonly float scale, bottom, lineH;
		private readonly Color baseColor;
		private readonly List<Piece> pieces = new();
		private string raw = "";
		private float laidWidth = -1f;

		public string Text => raw;

		public InkParagraph(float scale, Color color, float bottom = 6f)
		{
			this.scale = scale;
			this.bottom = bottom;
			baseColor = color;
			lineH = UiDraw.LineHeight(scale) + 3f;
			Width.Set(0f, 1f);
			Height.Set(bottom, 0f);
		}

		public bool SetText(string text)
		{
			text ??= "";
			if (text == raw)
				return false;
			raw = text;
			laidWidth = -1f;
			Height.Set(bottom, 0f);
			return true;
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

		private void Layout(float width)
		{
			pieces.Clear();
			if (string.IsNullOrEmpty(raw)) {
				Height.Set(bottom, 0f);
				return;
			}
			var chars = new List<char>();
			var cols = new List<Color>();
			Color cur = baseColor;
			for (int i = 0; i < raw.Length; i++) {
				if (raw[i] == '[' && i + 10 < raw.Length && raw[i + 1] == 'c' && raw[i + 2] == '/' && raw[i + 9] == ':' && int.TryParse(raw.AsSpan(i + 3, 6), System.Globalization.NumberStyles.HexNumber, null, out int rgb)) {
					int end = raw.IndexOf(']', i + 10);
					if (end > 0) {
						var tag = new Color((rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255);
						Color dark = Color.Lerp(tag, Ink.Text, 0.5f);
						for (int j = i + 10; j < end; j++) {
							chars.Add(raw[j]);
							cols.Add(dark);
						}
						i = end;
						continue;
					}
				}
				chars.Add(raw[i]);
				cols.Add(cur);
			}
			// line starts
			var starts = new List<int> { 0 };
			float x = 0f;
			int lineStart = 0;
			for (int i = 0; i < chars.Count; i++) {
				if (chars[i] == '\n') {
					starts.Add(i + 1);
					lineStart = i + 1;
					x = 0f;
					continue;
				}
				float cw = UiDraw.CharW(chars[i], scale);
				if (x + cw > width && i > lineStart) {
					int br = i;
					if (UiDraw.IsWordChar(chars[i]) && UiDraw.IsWordChar(chars[i - 1])) {
						int j = i;
						while (j > lineStart && UiDraw.IsWordChar(chars[j - 1]))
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
			for (int l = 0; l < starts.Count; l++) {
				int a = starts[l], b = l + 1 < starts.Count ? starts[l + 1] : chars.Count;
				float px = 0f;
				int s = a;
				while (s < b) {
					int e = s;
					while (e < b && cols[e] == cols[s] && chars[e] != '\n')
						e++;
					if (e == s) {
						s++;
						continue;
					}
					string piece = new string(chars.GetRange(s, e - s).ToArray());
					pieces.Add(new Piece { Text = piece, X = px, Line = l, Color = cols[s] });
					px += UiDraw.Width(piece, scale);
					s = e;
				}
			}
			Height.Set(starts.Count * lineH + bottom, 0f);
		}

		protected override void DrawSelf(SpriteBatch sb)
		{
			if (laidWidth < 0f)
				Recalculate();
			Vector2 o = GetDimensions().Position();
			foreach (Piece p in pieces)
				UiDraw.Text(sb, p.Text, o + new Vector2(p.X, p.Line * lineH), p.Color, scale);
		}
	}

	/// <summary>
	/// Scroll bar for a <see cref="UIList"/>, in the parchment or dark-wood look. The bar draws and drags itself
	/// (the vanilla one cannot be restyled), but still gets its view size from the list, so the wheel keeps working.
	/// </summary>
	public sealed class InkScrollbar : UIScrollbar
	{
		private readonly UIList list;
		private readonly bool dark;
		private bool drag;
		private float grab;

		public InkScrollbar(UIList list, bool dark = false)
		{
			this.list = list;
			this.dark = dark;
			Width.Set(14f, 0f);
		}

		private bool Thumb(out Rectangle thumb, out float travel, out float range)
		{
			CalculatedStyle d = GetDimensions();
			float total = list.GetTotalHeight();
			float view = list.GetInnerDimensions().Height;
			range = total - view;
			travel = 0f;
			thumb = Rectangle.Empty;
			if (range <= 1f || view <= 0f)
				return false;
			float th = Math.Max(26f, d.Height * view / total);
			travel = Math.Max(1f, d.Height - th);
			float y = d.Y + travel * Math.Clamp(ViewPosition / range, 0f, 1f);
			thumb = new Rectangle((int)d.X, (int)y, (int)d.Width, (int)th);
			return true;
		}

		public override void LeftMouseDown(UIMouseEvent evt)
		{
			if (!Thumb(out Rectangle thumb, out _, out _))
				return;
			Point m = Main.MouseScreen.ToPoint();
			if (thumb.Contains(m)) {
				drag = true;
				grab = m.Y - thumb.Y;
			}
			else {
				float view = list.GetInnerDimensions().Height;
				ViewPosition += m.Y < thumb.Y ? -view * 0.9f : view * 0.9f;
			}
		}

		public override void LeftMouseUp(UIMouseEvent evt) => drag = false;

		public override void Update(GameTime gameTime)
		{
			base.Update(gameTime);
			if (!drag)
				return;
			if (!Main.mouseLeft || !Thumb(out _, out float travel, out float range)) {
				drag = false;
				return;
			}
			float t = (Main.MouseScreen.Y - grab - GetDimensions().Y) / travel;
			ViewPosition = Math.Clamp(t, 0f, 1f) * range;
		}

		protected override void DrawSelf(SpriteBatch sb)
		{
			CalculatedStyle d = GetDimensions();
			Rectangle r = d.ToRectangle();
			UiDraw.Rect(sb, r, dark ? new Color(24, 14, 10) : new Color(168, 148, 106));
			Rectangle inner = r;
			inner.Inflate(-2, -1);
			UiDraw.Rect(sb, inner, dark ? new Color(48, 30, 20) : new Color(210, 190, 146));
			if (Thumb(out Rectangle thumb, out _, out _)) {
				bool hot = drag || thumb.Contains(Main.MouseScreen.ToPoint());
				UiDraw.Nine(sb, UiTex.Get("Plaque.png"), thumb, 12, hot ? Color.White : new Color(225, 225, 225));
			}
		}
	}

	/// <summary>Brass plaque button with a centred label. M5 B: scale 1 and a label that does not fit is cut with "...", never shrunk (a shrunk glyph blurs).</summary>
	public sealed class BrassButton : UIElement
	{
		public string Text;
		public float Scale = 1f;
		public bool Enabled = true;

		public BrassButton(string text) => Text = text;

		public override void MouseOver(UIMouseEvent evt)
		{
			base.MouseOver(evt);
			if (Enabled)
				Terraria.Audio.SoundEngine.PlaySound(Terraria.ID.SoundID.MenuTick);
		}

		protected override void DrawSelf(SpriteBatch sb)
		{
			CalculatedStyle d = GetDimensions();
			Rectangle r = d.ToRectangle();
			bool hot = Enabled && IsMouseHovering;
			Color tint = !Enabled ? new Color(140, 130, 120) : hot ? Color.White : new Color(222, 222, 222);
			UiDraw.Nine(sb, UiTex.Get("Plaque.png"), r, 12, tint);
			float scale = Scale;
			string label = UiDraw.Ellipsize(Text, d.Width - 18f, scale);
			float w = UiDraw.Width(label, scale);
			Vector2 p = new(d.X + (d.Width - w) / 2f, d.Y + (d.Height - UiDraw.LineHeight(scale)) / 2f + 1f);
			UiDraw.Text(sb, label, p, Enabled ? Ink.Cream : new Color(200, 190, 170), scale, Ink.Dark);
		}
	}

	/// <summary>
	/// A hover card (title, tag, text, optional icon). Elements call <see cref="Show"/> while the mouse is over something;
	/// the panel calls <see cref="Flush"/> after all its children are drawn, so no list clips the card, and the card is moved
	/// to stay inside the screen and away from the pointer.
	/// </summary>
	public static class UiCard
	{
		private sealed record Pending(Vector2 Anchor, string Title, string Tag, string Body, Action<SpriteBatch, Rectangle> Icon, bool Crisp, string Footer, int Width);

		private static Pending pending;

		/// <summary>With <paramref name="crisp"/> all card text is drawn at scale 1 (the codex), otherwise at the small scales of the research desk.</summary>
		public static void Show(Vector2 anchor, string title, string tag, string body, Action<SpriteBatch, Rectangle> icon = null,
			bool crisp = false, string footer = null, int width = 250) =>
			pending = new Pending(anchor, title, tag, body, icon, crisp, footer, width);

		internal static Rectangle Bounds(Rectangle screen, Point anchor, int width, int height)
		{
			const int edge = 8;
			int x = anchor.X + 18, y = anchor.Y + 22;
			if (x + width > screen.Right - edge)
				x = anchor.X - width - 14;
			if (y + height > screen.Bottom - edge)
				y = anchor.Y - height - 10;
			return new Rectangle(Math.Clamp(x, screen.Left + edge, Math.Max(screen.Left + edge, screen.Right - edge - width)),
				Math.Clamp(y, screen.Top + edge, Math.Max(screen.Top + edge, screen.Bottom - edge - height)), width, height);
		}

		/// <summary>Draws and clears the pending card. <paramref name="screen"/> is the UI-space screen rectangle.</summary>
		public static void Flush(SpriteBatch sb, Rectangle screen)
		{
			Pending p = pending;
			pending = null;
			if (p == null)
				return;
			if (screen.Width < 200 || screen.Height < 200)
				screen = new Rectangle(0, 0, Main.screenWidth, Main.screenHeight);
			const int margin = 14, iconSize = 40, edge = 8;
			int width = Math.Min(p.Width, screen.Width - 2 * edge);
			float bodyScale = p.Crisp ? 1f : 0.78f;
			float titleScale = p.Crisp ? 1f : 0.95f;
			float tagScale = p.Crisp ? 1f : 0.7f;
			int textLeft = margin + (p.Icon != null ? iconSize + 8 : 0);
			float tagH = string.IsNullOrEmpty(p.Tag) ? 0f : UiDraw.LineHeight(tagScale) + 2f;
			float head = Math.Max(p.Icon != null ? iconSize : 0f, UiDraw.LineHeight(titleScale) + tagH);
			int inner, height;
			float lh;
			List<string> lines, notes;
			int sideRoom = Math.Max(screen.Right - (int)p.Anchor.X - 18, (int)p.Anchor.X - screen.Left - 14) - edge;
			// A long list of spells or missing aspects may take more space than a single glyph.
			// Use the free side of the pointer before reducing the font on very short screens.
			while (true) {
				inner = width - 2 * margin;
				lh = UiDraw.LineHeight(bodyScale);
				lines = string.IsNullOrEmpty(p.Body) ? new() : UiDraw.Wrap(p.Body, inner, bodyScale);
				notes = string.IsNullOrEmpty(p.Footer) ? null : UiDraw.Wrap(p.Footer, inner, bodyScale);
				height = (int)MathF.Ceiling(margin + head + 6f + lines.Count * lh + margin - 2f + (notes == null ? 0 : 10 + notes.Count * lh));
				if (height <= screen.Height - 2 * edge)
					break;
				if (width < sideRoom)
					width = sideRoom;
				else if (bodyScale > 0.75f)
					bodyScale = Math.Max(0.75f, bodyScale - 0.05f);
				else
					break;
			}
			var rect = Bounds(screen, p.Anchor.ToPoint(), width, height);

			UiDraw.Shadow(sb, rect, 4, 0.45f);
			UiDraw.Nine(sb, UiTex.Get("Card.png"), rect, 12, Color.White);
			if (p.Icon != null)
				p.Icon(sb, new Rectangle(rect.X + margin - 2, rect.Y + margin - 2, iconSize, iconSize));
			float x = rect.X + textLeft - (p.Icon != null ? 2f : 0f);
			float titleW = width - textLeft - margin + 2f;
			string title = p.Title ?? "";
			float ts = titleScale;
			float tw = UiDraw.Width(title, ts);
			if (tw > titleW && tw > 0f)
				ts *= titleW / tw;
			UiDraw.Text(sb, title, new Vector2(x, rect.Y + margin - 2f), Ink.Text, ts);
			UiDraw.Text(sb, title, new Vector2(x + 1f, rect.Y + margin - 2f), Ink.Text, ts);
			UiDraw.Text(sb, UiDraw.Ellipsize(p.Tag, titleW, tagScale), new Vector2(x, rect.Y + margin - 2f + UiDraw.LineHeight(titleScale) + 1f), Ink.LinkPage, tagScale);
			float y = rect.Y + margin + head + 4f;
			foreach (string line in lines) {
				UiDraw.Text(sb, line, new Vector2(rect.X + margin, y), Ink.Text, bodyScale);
				y += lh;
			}
			if (notes != null) {
				UiDraw.Rect(sb, new Rectangle(rect.X + margin, (int)y + 3, inner, 1), Ink.Faint * 0.6f);
				y += 10;
				foreach (string line in notes) {
					UiDraw.Text(sb, line, new Vector2(rect.X + margin, y), Ink.Soft, bodyScale);
					y += lh;
				}
			}
		}
	}
}
