using System;
using ArcaneResonance.Common;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Content.Ritual.Arcana.PillarResonance;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;

namespace ArcaneResonance.Content.Codex
{
	/// <summary>
	/// M5 B (plan 3.3): the four-pillar spread, a 560x400 page opened over the codex book. Background Content/UI/PillarSpreadPage.png
	/// (paper, border and four coloured corner gems, no text, circles or lines); the 5 circles (one per pillar, one for the sky seal) and the
	/// 4 lines are drawn here. Each pillar circle holds the pillar's sigil and answers a hover with a card: sigil name, aspect pair,
	/// "ember taken this event" and the counter in one line. The status is a CLIENT-LOCAL flag (<see cref="PillarSpreadState"/>), not saved,
	/// not read from the bag (the sky seal rite eats the embers; a chest or piggy bank is not read either).
	/// For the codex page that wants this spread (arcana.pillar, wired by group C): call <see cref="CodexEntry.PillarSpread"/> on the entry
	/// (the page then ends with a button), or open it from code with <see cref="CodexUISystem.OpenPillarSpread"/>.
	/// </summary>
	internal sealed class PillarSpreadView : UIElement
	{
		public const int PageW = 560, PageH = 400;
		private const int Radius = 26, CloseW = 120;

		// Circle centres on the 560x400 page: the four pillars beside their corner gems (orange, teal, pink, blue = rows 0..3), the seal in the middle.
		private static readonly Point[] PillarAt = { new(118, 96), new(442, 96), new(118, 304), new(442, 304) };
		private static readonly Point SealAt = new(280, 200);
		private static readonly Color[] PillarColor = { new(236, 150, 64), new(78, 200, 188), new(214, 112, 196), new(112, 164, 238) };

		private readonly Action close;

		public PillarSpreadView(Action close)
		{
			this.close = close;
			Width.Set(PageW, 0f);
			Height.Set(PageH, 0f);
		}

		/// <summary>The page, kept inside the screen: centred on <paramref name="centre"/> (the book), pushed back in when the book is smaller or off-centre.</summary>
		public void PlaceAround(Point centre, Vector2 screen, Vector2 parentOrigin)
		{
			float x = Math.Clamp(centre.X - PageW / 2f, 8f, Math.Max(8f, screen.X - PageW - 8f));
			float y = Math.Clamp(centre.Y - PageH / 2f, 8f, Math.Max(8f, screen.Y - PageH - 8f));
			Left.Set(MathF.Round(x - parentOrigin.X), 0f);
			Top.Set(MathF.Round(y - parentOrigin.Y), 0f);
			Recalculate();
		}

		private static Rectangle CloseRect(Rectangle page)
		{
			int h = Math.Max(28, (int)MathF.Ceiling(UiDraw.LineHeight(1f)) + 8);
			return new Rectangle(page.X + (PageW - CloseW) / 2, page.Bottom - h - 14, CloseW, h);
		}

		public override void LeftClick(UIMouseEvent evt)
		{
			base.LeftClick(evt);
			if (CloseRect(GetDimensions().ToRectangle()).Contains(Main.MouseScreen.ToPoint())) {
				SoundEngine.PlaySound(SoundID.MenuTick);
				close();
			}
		}

		protected override void DrawSelf(SpriteBatch sb)
		{
			Rectangle page = GetDimensions().ToRectangle();
			Point mouse = Main.MouseScreen.ToPoint();
			UiDraw.Shadow(sb, page, 6, 0.5f);
			sb.Draw(UiTex.Get("PillarSpreadPage.png"), page, Color.White);

			// lines first, circles over them
			int granted = 0;
			for (int i = 0; i < 4; i++) {
				bool got = PillarSpreadState.Granted(i);
				if (got)
					granted++;
				DrawLine(sb, page, PillarAt[i], SealAt, got ? Ink.Gold : Ink.Faint, got ? 3 : 2);
			}
			bool sealReady = granted == 4;

			for (int i = 0; i < 4; i++) {
				PillarRow row = PillarResonanceRite.Rows[i];
				Point c = new(page.X + PillarAt[i].X, page.Y + PillarAt[i].Y);
				bool got = PillarSpreadState.Granted(i);
				DrawDisc(sb, c, got ? PillarColor[i] : new Color(132, 118, 104), got);
				CodexUi.DrawItem(sb, new Rectangle(c.X - 16, c.Y - 16, 32, 32), row.Sigil());
				if (!got) // grey veil: not taken yet
					UiDraw.Rect(sb, new Rectangle(c.X - 16, c.Y - 16, 32, 32), new Color(150, 140, 120) * 0.35f);
				if (Near(mouse, c))
					ShowPillarCard(i, row, got, c);
			}

			Point s = new(page.X + SealAt.X, page.Y + SealAt.Y);
			DrawDisc(sb, s, sealReady ? Ink.Gold : new Color(132, 118, 104), sealReady);
			string seal = CodexText.Title("arcana.skyseal");
			CodexEntry sealPage = CodexRegistry.Get("arcana.skyseal");
			int sealItem = sealPage == null ? -1 : CodexIndex.IconItem(sealPage);
			if (sealItem > 0)
				CodexUi.DrawItem(sb, new Rectangle(s.X - 16, s.Y - 16, 32, 32), sealItem);
			else
				CodexUi.CategoryIcon(sb, new Rectangle(s.X - 16, s.Y - 16, 32, 32), "arcana");
			if (!sealReady)
				UiDraw.Rect(sb, new Rectangle(s.X - 16, s.Y - 16, 32, 32), new Color(150, 140, 120) * 0.35f);
			if (Near(mouse, s))
				UiCard.Show(new Vector2(s.X, s.Y), seal, CodexText.Get(sealReady ? "UI.Spread.SealReadyTag" : "UI.Spread.SealPendingTag"),
					CodexText.Format(sealReady ? "UI.Spread.SealReady" : "UI.Spread.SealPending", granted), null, crisp: true);

			// close button
			Rectangle cr = CloseRect(page);
			bool hot = cr.Contains(mouse);
			UiDraw.Nine(sb, UiTex.Get("Plaque.png"), cr, 12, hot ? Color.White : new Color(222, 222, 222));
			string label = UiDraw.Ellipsize(CodexText.Get("UI.Spread.Close"), cr.Width - 18, 1f);
			UiDraw.Text(sb, label, new Vector2(cr.X + (cr.Width - UiDraw.Width(label, 1f)) / 2f, cr.Y + (cr.Height - UiDraw.LineHeight(1f)) / 2f + 1f), Ink.Cream, 1f, Ink.Dark);
		}

		private static bool Near(Point mouse, Point c) => (mouse.X - c.X) * (mouse.X - c.X) + (mouse.Y - c.Y) * (mouse.Y - c.Y) <= Radius * Radius;

		private static void ShowPillarCard(int i, PillarRow row, bool got, Point c)
		{
			string pair = CodexText.Format("UI.Spread.Pair", AspectRegistry.Get(row.AspectA).DisplayName.Value, AspectRegistry.Get(row.AspectB).DisplayName.Value);
			string body = CodexText.Get(got ? "UI.Spread.Granted" : "UI.Spread.NotGranted") + "\n"
				+ CodexText.Format("UI.Spread.Counter", (int)MathF.Round(PillarShield.Fraction * 100f));
			int type = row.Sigil();
			UiCard.Show(new Vector2(c.X, c.Y), Lang.GetItemNameValue(type), pair, body, (sb, r) => {
				UiDraw.Nine(sb, UiTex.Get("Slot.png"), r, 10, Color.White);
				CodexUi.DrawItem(sb, r, type);
			}, crisp: true);
		}

		/// <summary>A filled circle drawn as horizontal spans (whole pixels), with a dark rim. Lit = a lighter inner ring.</summary>
		private static void DrawDisc(SpriteBatch sb, Point c, Color fill, bool lit)
		{
			Color rim = new(61, 33, 20), paper = new(236, 222, 184);
			for (int dy = -Radius; dy <= Radius; dy++) {
				int half = (int)MathF.Round(MathF.Sqrt(Radius * Radius - dy * dy));
				UiDraw.Rect(sb, new Rectangle(c.X - half, c.Y + dy, half * 2 + 1, 1), rim);
			}
			DiscFill(sb, c, Radius - 2, fill);
			DiscFill(sb, c, Radius - 5, lit ? Color.Lerp(fill, Color.White, 0.55f) : paper);
		}

		private static void DiscFill(SpriteBatch sb, Point c, int r, Color color)
		{
			for (int dy = -r; dy <= r; dy++) {
				int half = (int)MathF.Round(MathF.Sqrt(r * r - dy * dy));
				UiDraw.Rect(sb, new Rectangle(c.X - half, c.Y + dy, half * 2 + 1, 1), color);
			}
		}

		private static void DrawLine(SpriteBatch sb, Rectangle page, Point a, Point b, Color color, int width)
		{
			Vector2 pa = new(page.X + a.X, page.Y + a.Y), pb = new(page.X + b.X, page.Y + b.Y);
			Vector2 d = pb - pa;
			float len = d.Length();
			if (len < 1f)
				return;
			sb.Draw(Terraria.GameContent.TextureAssets.MagicPixel.Value, pa, new Rectangle(0, 0, 1, 1), color, d.ToRotation(), new Vector2(0f, 0.5f), new Vector2(len, width), SpriteEffects.None, 0f);
		}
	}

	/// <summary>
	/// Which resonance embers this player took in the running moon event (client only, not saved: a rejoin shows "not taken", a known limit).
	/// Group C's ember grant (single player: the direct spawn; multiplayer: the client side of the grant message) calls <see cref="Mark"/> with the
	/// row of <see cref="PillarResonanceRite.Rows"/> (0 solar, 1 vortex, 2 nebula, 3 stardust). The flags clear as soon as the moon event is down.
	/// </summary>
	public sealed class PillarSpreadState : ModSystem
	{
		private static readonly bool[] granted = new bool[4];

		public static bool Granted(int row) => row >= 0 && row < granted.Length && granted[row];

		public static void Mark(int row)
		{
			if (row >= 0 && row < granted.Length)
				granted[row] = true;
		}

		public static void Clear() => Array.Clear(granted);

		/// <summary>Debugger only (<see cref="CodexDebug"/>): keeps the flags while no moon event runs.</summary>
		public static bool Forced;

		public override void PostUpdateEverything()
		{
			if (!Main.dedServ && !Forced && !NPC.LunarApocalypseIsUp)
				Clear();
		}

		public override void OnWorldUnload()
		{
			Clear();
			Forced = false;
		}
	}
}
