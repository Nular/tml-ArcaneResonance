using System;
using ArcaneResonance.Common;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.UI;

namespace ArcaneResonance.Content.Glyphs.UI
{
	/// <summary>
	/// 字形拼装 panel (chosen-design 9 "非战斗慢施"): researched glyphs on top, the book's slots below. Drag a glyph into a
	/// slot cell; drag it out, or right-click it, to take it out. Every change is checked by <see cref="ChainRules"/>;
	/// a passing (or empty) row is written to the book at once, a failing row is shown in red and not written.
	/// Client only. The book item syncs itself (SyncEquipment), like the M1 slot switch.
	/// M3-UI: a wooden frame with a dark tray (the glyph light needs a dark ground); the size follows the screen, and when the
	/// palette would not fit the height, its cells shrink (<see cref="AssemblyBoard.Fit"/>) so the help text never runs off the panel.
	/// </summary>
	public sealed class GlyphAssemblyPanel : UIState
	{
		private const int Pad = 28, HeadH = 40;

		private AssemblyFrame root;
		private AssemblyBoard board;
		private InkLabel title;

		public override void OnInitialize()
		{
			root = new AssemblyFrame();
			root.HAlign = 0.5f;
			root.SetPadding(0f);
			root.Width.Set(640f, 0f);
			root.Height.Set(520f, 0f);
			root.Top.Set(90f, 0f);
			Append(root);

			title = new InkLabel(GlyphUIText.Get("Title").Value, 1f, Ink.Cream, bold: true) { Shadow = Ink.Dark };
			root.Append(title);

			board = new AssemblyBoard();
			root.Append(board);
		}

		public void Reload() => board?.Reload();

		private static void Place(UIElement e, float x, float y, float w, float h)
		{
			e.Left.Set(x, 0f);
			e.Top.Set(y, 0f);
			e.Width.Set(w, 0f);
			e.Height.Set(h, 0f);
		}

		public override void Update(GameTime gameTime)
		{
			base.Update(gameTime);
			Vector2 scr = UiDraw.UiScreen(this);
			int lh = (int)MathF.Ceiling(UiDraw.LineHeight(1f)); // M5 B: scale 1 text, heights follow the measured line height
			int plaqueH = Math.Max(30, lh + 6);
			int headH = Math.Max(HeadH, plaqueH + 10);
			// M3-g2 (m3-glyph-combo 9): capacity > 8 (binding tier 7-8) widens the panel before Fit() starts shrinking
			// cells; the base width (620) already covers capacity <= 8 at the default cell size.
			float capacityWidth = 620f + Math.Max(0, GlyphLayout.Capacity() - 8) * 34f;
			// M5 B: up to 860 wide (was 700): the palette lanes get a column more, so the palette is shorter and the scale 1 texts fit the height
			float w = Math.Clamp(scr.X - 24f, 580f, Math.Max(860f, capacityWidth));
			float maxH = Math.Max(440f, scr.Y - 80f);
			float inner = w - 2 * Pad - 12f;
			// size the board's width first, so the palette and the rows know how much room they have
			board.Width.Set(inner, 0f);
			board.Left.Set(Pad + 6f, 0f);
			board.Top.Set(Pad + headH + 6f, 0f);
			board.Height.Set(400f, 0f);
			board.Recalculate();
			board.Fit(inner, maxH - 2 * Pad - headH - 14f); // 1366x768 / 1920x1080: shrinks cells before the panel would overlap the screen edge or another panel
			float h = Math.Clamp(2 * Pad + headH + board.NeededHeight + 14f, 440f, maxH);
			if (root.Width.Pixels != w || root.Height.Pixels != h) {
				root.Width.Set(w, 0f);
				root.Height.Set(h, 0f);
			}
			root.Top.Set(Math.Max(56f, Math.Min((scr.Y - h) * 0.38f, scr.Y - h - 16f)), 0f);
			board.Height.Set(h - 2 * Pad - headH - 14f, 0f);
			root.Tray = new Rectangle(Pad, Pad + headH, (int)w - 2 * Pad, (int)h - 2 * Pad - headH);
			root.Plaque = new Rectangle(Pad, Pad, (int)(UiDraw.Width(title.Text, 1f) + 40f), plaqueH);
			Place(title, Pad + 20f, Pad + (plaqueH - lh) / 2f + 1f, UiDraw.Width(title.Text, 1f), lh);
			root.Recalculate();
			FrameClock.HoldMouse(root.ContainsPoint(Main.MouseScreen) || board.Dragging); // clicks on the panel do not use the held item
		}

		public override void Draw(SpriteBatch spriteBatch)
		{
			FrameClock.HoldMouse(root.ContainsPoint(Main.MouseScreen) || board.Dragging); // M3 R4: vanilla clears it every draw frame
			base.Draw(spriteBatch);
		}
	}

	/// <summary>Wooden frame, title plaque and dark tray of the glyph assembly panel.</summary>
	internal sealed class AssemblyFrame : UIElement
	{
		public Rectangle Tray, Plaque;

		protected override void DrawSelf(SpriteBatch sb)
		{
			CalculatedStyle d = GetDimensions();
			var o = new Point((int)d.X, (int)d.Y);
			Rectangle At(Rectangle r) => new(r.X + o.X, r.Y + o.Y, r.Width, r.Height);
			UiDraw.Shadow(sb, d.ToRectangle(), 7, 0.5f);
			UiDraw.Nine(sb, UiTex.Get("DeskFrame.png"), d.ToRectangle(), 24, Color.White);
			UiDraw.Nine(sb, UiTex.Get("Plaque.png"), At(Plaque), 12, Color.White);
			UiDraw.Nine(sb, UiTex.Get("Tray.png"), At(Tray), 8, new Color(150, 130, 190));
		}
	}
}
