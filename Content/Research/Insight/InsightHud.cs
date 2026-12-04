using System;
using System.Collections.Generic;
using ArcaneResonance.Common;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Common.Research;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;
using Terraria.UI;

namespace ArcaneResonance.Content.Research.Insight
{
	/// <summary>
	/// The insight icon (m4-systems 1.2, "显示"): a small eye, its iris coloured by the tier; hover shows the number and the tier. Client only, drawn from state,
	/// nothing is made in Draw. It shows once the first forbidden note is done or insight is above 0, and hides while one of this mod's big panels is open.
	/// The eye is a pixel grid drawn with filled rectangles, so there is no texture (placeholder; the art session may replace it with a 3-colour sheet).
	/// shortcut: the aura has no bar in this mod, so the icon sits at the top of the screen centre (below the Aura HUD line's row is free) instead of "beside the aura bar";
	/// if the integrator adds a bar, change <see cref="Anchor"/>.
	/// </summary>
	public sealed class InsightHud : ModSystem
	{
		// ' ' outside, 'X' outline, '.' white of the eye, 'O' iris, 'P' pupil. 15 x 7 cells, drawn at 2 px each.
		private static readonly string[] Eye = {
			"    XXXXXXX    ",
			"  XX.......XX  ",
			" X....OOO....X ",
			"X....OOPOO....X",
			" X....OOO....X ",
			"  XX.......XX  ",
			"    XXXXXXX    ",
		};

		private const int Cell = 2;
		private const int IconW = 15 * Cell, IconH = 7 * Cell;

		/// <summary>Top-left of the icon in UI pixels.</summary>
		private static Point Anchor => new(Main.screenWidth / 2 - IconW / 2, 44);

		private static readonly Color[] Iris = {
			new(120, 120, 145), // still
			new(130, 165, 255), // hearing
			new(190, 120, 255), // seeing
			new(255, 85, 150),  // overflow
		};

		private static bool Visible(Player p) =>
			p != null && p.active && !Main.gameMenu && !ArcaneUi.AnyOpen
			&& (InsightApi.Get(p) > 0 || p.Arcane().IsUnlocked(M4Ids.NoteVeil));

		private static Rectangle Box => new(Anchor.X, Anchor.Y, IconW, IconH);

		private static bool Over()
		{
			Vector2 mouse = Vector2.Transform(Main.MouseScreen, Matrix.Invert(Main.UIScaleMatrix));
			Rectangle box = Box;
			box.Inflate(4, 4);
			return box.Contains(mouse.ToPoint());
		}

		/// <summary>The tick half of the mouse block (the draw half is in the layer): clicks and the held item do not go through the icon.</summary>
		public override void PostUpdateEverything()
		{
			if (!Main.dedServ && Visible(Main.LocalPlayer))
				FrameClock.HoldMouse(Over());
		}

		public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
		{
			int at = layers.FindIndex(l => l.Name == "Vanilla: Resource Bars");
			if (at < 0)
				return;
			layers.Insert(at + 1, new LegacyGameInterfaceLayer("ArcaneResonance: Insight HUD", () => {
				Player p = Main.LocalPlayer;
				if (Visible(p))
					Draw(p);
				return true;
			}, InterfaceScaleType.UI));
		}

		private static void Draw(Player p)
		{
			InsightPlayer ip = p.GetModPlayer<InsightPlayer>();
			int tier = ip.Tier;
			DrawEye(ip, tier);
			if (FrameClock.HoldMouse(Over())) {
				string name = InsightText.Get("Hud.Tier.T" + tier, "tier " + tier).Value;
				string text = InsightText.Get("Hud.Hover", "Insight {0} / 100").Format(ip.Level) + "\n" + name;
				if (ip.ClaritySecondsLeft > 0)
					text += "\n" + InsightText.Get("Hud.Clarity", "Clear-headed: no rise for {0} s").Format(ip.ClaritySecondsLeft);
				Main.instance.MouseText(text);
			}
		}

		private static void DrawEye(InsightPlayer ip, int tier)
		{
			var sb = Main.spriteBatch;
			var px = TextureAssets.MagicPixel.Value;
			var one = new Rectangle(0, 0, 1, 1);
			Point a = Anchor;
			// a dark plate behind it so it reads on any sky, like the aura line's plate
			sb.Draw(px, new Rectangle(a.X - 4, a.Y - 3, IconW + 8, IconH + 6), one, new Color(20, 12, 32) * 0.7f);
			float pulse = tier >= InsightApi.TierSeeing ? 0.85f + 0.15f * MathF.Sin(Main.GlobalTimeWrappedHourly * 3f) : 1f;
			for (int y = 0; y < Eye.Length; y++) {
				for (int x = 0; x < Eye[y].Length; x++) {
					Color c = Eye[y][x] switch {
						'X' => new Color(215, 200, 245),
						'.' => new Color(60, 50, 85),
						'O' => Iris[tier] * pulse,
						'P' => new Color(10, 5, 20),
						_ => Color.Transparent,
					};
					if (c.A > 0)
						sb.Draw(px, new Rectangle(a.X + x * Cell, a.Y + y * Cell, Cell, Cell), one, c);
				}
			}
		}
	}
}
