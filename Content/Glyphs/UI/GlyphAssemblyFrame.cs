using System;
using ArcaneResonance.Common;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.UI;

namespace ArcaneResonance.Content.Glyphs.UI
{
	/// <summary>Keep every book page visible and place the palette above or beside it.</summary>
	public sealed class GlyphAssemblyPanel : UIState
	{
		private const int Pad = AssemblyLayout.Pad;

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
			root.Board = board;
		}

		public void Reload()
		{
			board.Reload();
			Relayout();
		}

		private static void Place(UIElement e, float x, float y, float w, float h)
		{
			e.Left.Set(x, 0f);
			e.Top.Set(y, 0f);
			e.Width.Set(w, 0f);
			e.Height.Set(h, 0f);
		}

		private void Relayout()
		{
			Vector2 screen = UiDraw.ScreenSize;
			int lh = (int)MathF.Ceiling(UiDraw.LineHeight(1f));
			AssemblyLayout layout = board.Fit(screen.ToPoint(), lh);
			int w = layout.PanelWidth, h = layout.PanelHeight;
			int plaqueH = layout.HeadHeight - 10;
			root.Width.Set(w, 0f);
			root.Height.Set(h, 0f);
			root.Top.Set(layout.PanelTop, 0f);
			Place(board, AssemblyLayout.Inset, AssemblyLayout.Inset + layout.HeadHeight, layout.Width, layout.Height);
			root.Tray = new Rectangle(Pad, Pad + layout.HeadHeight, w - 2 * Pad, h - 2 * Pad - layout.HeadHeight);
			root.Plaque = new Rectangle(Pad, Pad, (int)(UiDraw.Width(title.Text, 1f) + 40f), plaqueH);
			Place(title, Pad + 20f, Pad + (plaqueH - lh) / 2f + 1f, UiDraw.Width(title.Text, 1f), lh);
			Recalculate();
		}

		public override void Update(GameTime gameTime)
		{
			// Update the hit targets before a press or drop, including on the first tick after a resize.
			if (board.NeedsLayout(UiDraw.ScreenSize.ToPoint(), (int)MathF.Ceiling(UiDraw.LineHeight(1f))))
				Relayout();
			base.Update(gameTime);
			FrameClock.HoldMouse(root.ContainsPoint(Main.MouseScreen) || board.Dragging); // clicks on the panel do not use the held item
		}

		public override void Draw(SpriteBatch spriteBatch)
		{
			FrameClock.HoldMouse(root.ContainsPoint(Main.MouseScreen) || board.Dragging); // M3 R4: vanilla clears it every draw frame
			base.Draw(spriteBatch);
			UiCard.Flush(spriteBatch, GetDimensions().ToRectangle());
		}
	}

	/// <summary>Wooden frame, title plaque and dark tray of the glyph assembly panel.</summary>
	internal sealed class AssemblyFrame : UIElement
	{
		public Rectangle Tray, Plaque;
		public AssemblyBoard Board;

		protected override void DrawSelf(SpriteBatch sb)
		{
			CalculatedStyle d = GetDimensions();
			var o = new Point((int)d.X, (int)d.Y);
			Rectangle At(Rectangle r) => new(r.X + o.X, r.Y + o.Y, r.Width, r.Height);
			UiDraw.Shadow(sb, d.ToRectangle(), 7, 0.5f);
			UiDraw.Nine(sb, UiTex.Get("DeskFrame.png"), d.ToRectangle(), 24, Color.White);
			UiDraw.Nine(sb, UiTex.Get("Plaque.png"), At(Plaque), 12, Color.White);
			UiDraw.Nine(sb, UiTex.Get("Tray.png"), At(Tray), 8, new Color(150, 130, 190));
			Rectangle plaque = At(Plaque);
			Board.DrawHeading(sb, new Rectangle(plaque.Right + 10, plaque.Y, Tray.Width - plaque.Width - 10, plaque.Height));
		}
	}
}
