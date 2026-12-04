using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.GameContent;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.UI;

namespace ArcaneResonance.Content.World.DiscordTide
{
	/// <summary>Client visuals of the tide's rifts: the burst when one opens (violet, from the ground up) or closes (acid green, falling in).</summary>
	public static class DiscordTideFx
	{
		private static readonly Color Violet = new(170, 90, 230);
		private static readonly Color Acid = new(200, 235, 70);

		/// <summary>Client / single player; does nothing on a dedicated server. <paramref name="closing"/> = false: opening.</summary>
		public static void RiftBurst(Vector2 where, bool closing)
		{
			if (Main.dedServ)
				return;
			int n = FxQuality.Particles(36);
			for (int i = 0; i < n; i++) {
				float a = Main.rand.NextFloat(MathHelper.TwoPi);
				Vector2 off = new(MathF.Cos(a) * 26f, MathF.Sin(a) * 40f);
				FxParticles.Spawn(new FxParticle {
					Position = where + (closing ? off : Vector2.Zero),
					Velocity = closing ? -off * 0.035f : new Vector2(MathF.Cos(a) * 2.2f, -Main.rand.NextFloat(1f, 4f)),
					Drag = 0.95f,
					Scale = Main.rand.NextFloat(0.22f, 0.38f),
					ScaleEnd = 0f,
					Color = i % 3 == 0 ? Acid : Violet,
					Glow = true,
					MaxLife = 34 + Main.rand.Next(16),
					Sprite = i % 2 == 0 ? FxSprite.Spark : FxSprite.Glow,
					Layer = FxLayer.BehindProjectiles,
					Intensity = 0.7f,
				});
			}
		}
	}

	/// <summary>
	/// The tide's progress bar (round3-plan T2-C): bottom right, a panel with the round seal, the title and a bar that fills as the points do. In the boss phase the title is the
	/// boss's name and the bar stays full. Client only; the shown value eases toward the synced percent once per game tick (PostUpdateEverything), never in Draw.
	/// </summary>
	public sealed class DiscordTideBar : ModSystem
	{
		private const int W = 230, H = 56;
		private static readonly Color Violet = new(170, 90, 230);
		private static readonly Color Acid = new(200, 235, 70);
		private static Asset<Texture2D> icon;
		private static float shown;
		private static float fade;

		public override void Load()
		{
			if (!Main.dedServ)
				icon = Mod.Assets.Request<Texture2D>("Content/World/DiscordTide/DiscordTideIcon");
		}

		public override void Unload() => icon = null;

		public override void PostUpdateEverything()
		{
			if (Main.dedServ)
				return;
			shown = MathHelper.Lerp(shown, DiscordTideSystem.Points / (float)DiscordTideSystem.Goal, 0.08f);
			fade = MathHelper.Clamp(fade + (DiscordTideSystem.Active ? 0.05f : -0.05f), 0f, 1f);
		}

		public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
		{
			int idx = layers.FindIndex(l => l.Name == "Vanilla: Invasion Progress");
			if (idx < 0)
				idx = layers.FindIndex(l => l.Name == "Vanilla: Mouse Text");
			if (idx < 0)
				return;
			layers.Insert(idx, new LegacyGameInterfaceLayer("ArcaneResonance: Discord Tide Bar", () => {
				Draw(Main.spriteBatch);
				return true;
			}, InterfaceScaleType.UI));
		}

		private static void Draw(SpriteBatch sb)
		{
			if (fade <= 0f || Main.gameMenu || Main.LocalPlayer == null)
				return;
			bool boss = DiscordTideSystem.Phase == TidePhase.Boss;
			string title = Language.GetTextValue(boss ? "Mods.ArcaneResonance.M3C.Tide.BarBoss" : "Mods.ArcaneResonance.M3C.Tide.BarTitle");
			var box = new Rectangle(Main.screenWidth - W - 24, Main.screenHeight - H - 96, W, H);
			Texture2D px = TextureAssets.MagicPixel.Value;
			sb.Draw(px, box, new Rectangle(0, 0, 1, 1), new Color(20, 12, 32) * (0.78f * fade));
			sb.Draw(px, new Rectangle(box.X, box.Y, box.Width, 2), new Rectangle(0, 0, 1, 1), Violet * fade);
			sb.Draw(px, new Rectangle(box.X, box.Bottom - 2, box.Width, 2), new Rectangle(0, 0, 1, 1), Violet * fade);
			if (icon != null && icon.IsLoaded)
				sb.Draw(icon.Value, new Vector2(box.X + 8, box.Y + (H - 30) / 2f), Color.White * fade);
			Utils.DrawBorderString(sb, title, new Vector2(box.X + 46, box.Y + 6), Color.White * fade, 0.8f);
			var bar = new Rectangle(box.X + 46, box.Y + 32, W - 46 - 14, 12);
			sb.Draw(px, bar, new Rectangle(0, 0, 1, 1), new Color(50, 40, 70) * fade);
			float v = boss ? 1f : MathHelper.Clamp(shown, 0f, 1f);
			sb.Draw(px, new Rectangle(bar.X, bar.Y, (int)(bar.Width * v), bar.Height), new Rectangle(0, 0, 1, 1), Color.Lerp(Violet, Acid, v) * fade);
		}
	}
}
