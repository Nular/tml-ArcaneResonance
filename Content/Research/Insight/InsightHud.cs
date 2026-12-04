using System;
using System.Collections.Generic;
using ArcaneResonance.Common;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Common.Research;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;
using Terraria.UI;

namespace ArcaneResonance.Content.Research.Insight
{
	/// <summary>
	/// The insight icon (m4-systems 1.2, "显示"): a small eye, its iris coloured by the tier; hover shows the number and the tier. Client only, drawn from state,
	/// nothing is made in Draw. It shows once the first forbidden note is done or insight is above 0, and hides while one of this mod's big panels is open.
	/// The eye is the art session's 3-frame sheet InsightEye.png (M4 T4).
	/// shortcut: the aura has no bar in this mod, so the icon sits at the top of the screen centre (below the Aura HUD line's row is free) instead of "beside the aura bar";
	/// if the integrator adds a bar, change <see cref="Anchor"/>.
	/// </summary>
	public sealed class InsightHud : ModSystem
	{
		// M4 T4: the art session's InsightEye.png (112x22): three 36x22 frames 2 px apart, hearing / seeing / overflow. The still tier draws the first frame dimmed.
		private const int IconW = 36, IconH = 22, FrameStride = 38;

		/// <summary>Top-left of the icon in UI pixels.</summary>
		private static Point Anchor => new((int)(Main.screenWidth / Main.UIScale / 2f) - IconW / 2, 44); // M5 T2: UI units (the layer is InterfaceScaleType.UI), so the centre is half of screenWidth / UIScale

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
			int frame = Math.Max(0, tier - InsightApi.TierHearing);
			Color tint = tier == InsightApi.TierStill ? new Color(150, 150, 165) : Color.White * pulse;
			sb.Draw(EyeSheet, new Vector2(a.X, a.Y), new Rectangle(frame * FrameStride, 0, IconW, IconH), tint);
		}

		private static Texture2D eyeSheet;

		private static Texture2D EyeSheet => eyeSheet ??= ModContent.Request<Texture2D>("ArcaneResonance/Content/Research/Insight/InsightEye").Value;
	}
}
