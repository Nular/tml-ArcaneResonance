using System;
using System.Collections.Generic;
using ArcaneResonance.Common;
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
	/// The tide bar follows the closest living rift, then the Off-Key One. Display progress during the wave,
	/// switch to boss life when it appears. The arrow shows the direction from the local player.
	/// </summary>
	public sealed class DiscordTideBar : ModSystem
	{
		private const int W = 284, H = 76;
		private static readonly Color Violet = new(170, 90, 230);
		private static readonly Color Acid = new(200, 235, 70);
		private static Asset<Texture2D> icon;
		private static float shown;
		private static float fade;
		private static NPC target;

		public override void Load()
		{
			if (!Main.dedServ)
				icon = Mod.Assets.Request<Texture2D>("Content/World/DiscordTide/DiscordTideIcon");
		}

		public override void Unload() => icon = null;

		public override void ClearWorld()
		{
			target = null;
			shown = fade = 0f;
		}

		internal static NPC ClosestObjective(Vector2 position, bool boss)
		{
			NPC closest = null;
			float best = float.MaxValue;
			foreach (NPC n in Main.ActiveNPCs) {
				if (n.life <= 0 || (boss ? n.ModNPC is not OffKeyOne : n.ModNPC is not DiscordRift))
					continue;
				float d = n.DistanceSQ(position);
				if (d < best) {
					best = d;
					closest = n;
				}
			}
			return closest;
		}

		public override void PostUpdateEverything()
		{
			if (Main.dedServ)
				return;
			bool boss = DiscordTideSystem.Phase == TidePhase.Boss;
			target = DiscordTideSystem.Active ? ClosestObjective(Main.LocalPlayer.Center, boss) : null;
			float progress = boss && target != null ? target.life / (float)target.lifeMax : DiscordTideSystem.Points / (float)DiscordTideSystem.Goal;
			shown = MathHelper.Lerp(shown, progress, 0.14f);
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
			if (fade <= 0f || Main.gameMenu || Main.LocalPlayer == null || !DiscordTideSystem.Active)
				return;
			bool boss = DiscordTideSystem.Phase == TidePhase.Boss;
			const string prefix = DiscordTideSystem.TidePrefix;
			string title = Language.GetTextValue(prefix + (boss ? "BarBoss" : "BarTitle"));
			var screen = UiDraw.ScreenSize.ToPoint();
			var box = new Rectangle(screen.X - W - 24, screen.Y - H - 96, W, H);
			Texture2D px = TextureAssets.MagicPixel.Value;
			sb.Draw(px, box, new Rectangle(0, 0, 1, 1), new Color(20, 12, 32) * (0.78f * fade));
			sb.Draw(px, new Rectangle(box.X, box.Y, box.Width, 2), new Rectangle(0, 0, 1, 1), Violet * fade);
			sb.Draw(px, new Rectangle(box.X, box.Bottom - 2, box.Width, 2), new Rectangle(0, 0, 1, 1), Violet * fade);
			if (icon != null && icon.IsLoaded)
				sb.Draw(icon.Value, new Vector2(box.X + 8, box.Y + (H - 30) / 2f), Color.White * fade);
			UiDraw.Border(sb, title, new Vector2(box.X + 46, box.Y + 5), Color.White * fade);
			if (!boss) {
				UiDraw.Border(sb, DiscordTideSystem.Points + "%", new Vector2(box.Right - 14, box.Y + 5), Acid * fade, 1f);
				string closed = Language.GetTextValue(prefix + "Closed", DiscordTideSystem.RiftsClosed, DiscordTideSystem.RiftsWanted);
				UiDraw.Border(sb, closed, new Vector2(box.X + 46, box.Y + 29), Color.White * fade);
			}
			if (target != null) {
				if (boss)
					UiDraw.Border(sb, $"{target.life}/{target.lifeMax}", new Vector2(box.X + 46, box.Y + 29), Color.White * fade);
				Vector2 d = target.Center - Main.LocalPlayer.Center;
				d.Y *= Main.LocalPlayer.gravDir;
				string distance = Language.GetTextValue(prefix + "Distance", (int)MathF.Round(d.Length() / 16f));
				UiDraw.Border(sb, distance, new Vector2(box.Right - 14, box.Y + 29), Acid * fade, 1f);
				Vector2 pivot = new(box.Right - 30 - UiDraw.Width(distance, 1f), box.Y + 39);
				Arrow(sb, px, pivot, d.SafeNormalize(Vector2.UnitY));
			}
			var bar = new Rectangle(box.X + 46, box.Y + 56, W - 46 - 14, 10);
			sb.Draw(px, bar, new Rectangle(0, 0, 1, 1), new Color(50, 40, 70) * fade);
			float v = MathHelper.Clamp(shown, 0f, 1f);
			sb.Draw(px, new Rectangle(bar.X, bar.Y, (int)(bar.Width * v), bar.Height), new Rectangle(0, 0, 1, 1), Color.Lerp(Violet, Acid, v) * fade);
		}

		private static void Arrow(SpriteBatch sb, Texture2D px, Vector2 center, Vector2 dir)
		{
			Vector2 tip = center + dir * 8f;
			void Stroke(float angle, float length) => sb.Draw(px, tip, new Rectangle(0, 0, 1, 1), Acid * fade,
				angle, new Vector2(1f, 0.5f), new Vector2(length, 2.5f), SpriteEffects.None, 0f);
			float rotation = dir.ToRotation();
			Stroke(rotation, 16f);
			Stroke(rotation + MathHelper.PiOver4, 9f);
			Stroke(rotation - MathHelper.PiOver4, 9f);
		}
	}
}
