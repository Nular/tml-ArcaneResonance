using System;
using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.Localization;
using static ArcaneResonance.Content.Visitors.Moth.TwinbloomMoth;

namespace ArcaneResonance.Content.Visitors.Moth
{
	internal static class MothArt
	{
		internal static void Halo(SpriteBatch sb, Vector2 p, Color colour, float scale, float intensity)
		{
			if (FxTextures.Glow != null)
				sb.Draw(FxTextures.Glow, p, null, FxColor.Glow(colour, Math.Min(FxSafety.MaxGlowOnEnemy, intensity)),
					0f, FxTextures.Glow.Size() * 0.5f, scale, SpriteEffects.None, 0f);
		}

		private static void Spark(SpriteBatch sb, Vector2 p, Color c, float turn, float scale, float alpha)
		{
			if (FxTextures.Spark != null)
				sb.Draw(FxTextures.Spark, p, null, FxColor.Glow(c, alpha), turn,
					FxTextures.Spark.Size() * 0.5f, scale, SpriteEffects.None, 0f);
		}

		private static void Stroke(SpriteBatch sb, Vector2 a, Vector2 b, Color c, float width)
		{
			Vector2 d = b - a;
			sb.Draw(TextureAssets.MagicPixel.Value, a, new Rectangle(0, 0, 1, 1), c, d.ToRotation(),
				new Vector2(0, 0.5f), new Vector2(d.Length(), width), SpriteEffects.None, 0f);
		}

		internal static Vector2 Arc(Vector2 from, Vector2 to, float t, float height) =>
			Vector2.Lerp(from, to, t) - Vector2.UnitY * (height * 4 * t * (1f - t));

		internal static void PollenPath(SpriteBatch sb, Vector2 a, Vector2 b, Vector2 screen, int remaining)
		{
			float f = MathHelper.Clamp((78 - remaining) / 46f, 0f, 1f);
			a -= screen;
			b -= screen;
			for (int i = 0; i < 16; i++) {
				float t = i / 16f;
				Color c = FxColor.Glow(Gold, t <= f ? 0.32f : 0.54f);
				Stroke(sb, Arc(a, b, t, 62), Arc(a, b, t + 0.034f, 62), c, 2f);
			}
			for (int i = 0; i < 6; i++) {
				Vector2 p = Arc(a, b, Math.Max(0, f - i * 0.038f), 62);
				Spark(sb, p, Gold, i * 0.12f, 0.9f - 0.1f * i, 0.85f - i * 0.09f);
			}
			Halo(sb, Arc(a, b, f, 62), Gold, 0.72f, 0.42f);
		}

		internal static void FanWarning(SpriteBatch sb, Vector2 site, int remaining, bool reversed)
		{
			Color c = FxColor.Glow(new Color(255, 158, 95), 0.38f + (36 - Math.Max(0, remaining)) * 0.01f);
			for (int i = 0; i < FlowerPod.VolleySize(reversed); i++) {
				Vector2 d = FlowerPod.LaunchVector(i, reversed);
				for (int j = 0; j < 5; j++) {
					float start = 6 + 4 * j;
					Stroke(sb, site + d * start, site + d * (start + 2.5f), c, 2f);
				}
			}
		}

		internal static void Notice(NPC moth, string key, Color color)
		{
			if (moth.Distance(Main.LocalPlayer.Center) < TwinbloomMoth.Leash)
				CombatText.NewText(moth.Hitbox, color, Language.GetTextValue("Mods.ArcaneResonance.Twinbloom." + key));
		}

		internal static void Idle(TwinbloomMoth moth)
		{
			NPC n = moth.NPC;
			Lighting.AddLight(n.Center, Gold.ToVector3() * 0.65f);
			if (moth.Age == 1) {
				switch (moth.State) {
					case Move.Open:
						Notice(n, "Open", Gold);
						SoundEngine.PlaySound(SoundID.Item4 with { Volume = 0.65f, Pitch = -0.22f }, n.Center);
						FxParticles.Burst(n.Center, 24, 4f, Gold, 0.32f, 34);
						break;
					case Move.Aim:
						SoundEngine.PlaySound(SoundID.Item42 with { Volume = 0.56f }, n.Center);
						break;
					case Move.Dive:
						SoundEngine.PlaySound(SoundID.Item1, n.Center);
						break;
				}
			}
			if (moth.State == Move.Open || Main.GameUpdateCount % 4 == 0) {
				Vector2 vel = Main.rand.NextVector2Circular(0.7f, 0.48f) + Vector2.UnitY;
				FxParticles.Spawn(new FxParticle {
					Position = n.Center + new Vector2(Main.rand.NextFloat(-22, 22), 21f),
					Velocity = vel, Scale = 0.21f, ScaleEnd = 0, Color = Gold, Glow = true,
					Motion = FxMotion.Drift, MaxLife = 24, Sprite = FxSprite.Spark, Intensity = 0.48f
				});
			}
		}

		internal static void Draw(SpriteBatch sb, TwinbloomMoth moth, Vector2 screen, Color colour, Texture2D texture)
		{
			NPC n = moth.NPC;
			Vector2 c = n.Center - screen;
			float k = n.Opacity, phase = moth.Age / 10f;
			var frame = new Rectangle(0, n.frame.Y, 200, 144);
			Vector2 origin = new(100, 72);
			float span = 28f + 36f * (1f + MathF.Cos(frame.Y / 144 * MathHelper.PiOver4)) * 0.5f;
			if (!n.IsABestiaryIconDummy) {
				Halo(sb, c + new Vector2(-span, -15), Fire, 2.4f, 0.22f * k);
				Halo(sb, c + new Vector2(span, -15), Dew, 2.4f, 0.22f * k);
				if (moth.State == Move.Aim) {
					Vector2 d = moth.DiveVelocity;
					float t = moth.Age / (float)AimTime;
					// The chevrons span exactly as far as the charging hitbox will travel.
					for (int i = 4; i <= DiveTime; i += 2)
						Stroke(sb, c + d * (i - 1), c + d * i, FxColor.Glow(Fire, 0.35f + t * 0.55f), 3f);
					for (int i = 1; i <= 3; i++) {
						Vector2 p = c + d * (DiveTime * i / 3);
						for (int side = -1; side <= 1; side += 2)
							Stroke(sb, p, p - d.RotatedBy(side * 0.55f), FxColor.Glow(Gold, t), 2f);
					}
				}
				if (moth.State == Move.Dive) {
					for (int i = n.oldPos.Length - 1; i > 0; i--)
						if (n.oldPos[i] != Vector2.Zero)
							sb.Draw(texture, n.oldPos[i] + n.Size / 2f - screen, frame, Color.White * ((5 - i) * 0.037f), n.rotation, origin, n.scale, SpriteEffects.None, 0f);
				}
			}
			sb.Draw(texture, c, frame, Color.Lerp(colour, Color.White, 0.66f) * k, n.rotation, origin, n.scale, SpriteEffects.None, 0);
			if (n.IsABestiaryIconDummy)
				return;
			Vector2 lamp = c + new Vector2(0, 18).RotatedBy(n.rotation);
			bool open = moth.State == Move.Open;
			Halo(sb, lamp, Gold, open ? 1.65f : 0.7f, (0.25f + 0.12f * MathF.Sin(phase)) * k);
			if (moth.Late || open) {
				for (int i = 0; i < 8; i++) {
					float a = phase * 0.25f + i * MathHelper.PiOver4;
					float r = open ? 35 + 5 * MathF.Sin(phase) : 26;
					Spark(sb, lamp + a.ToRotationVector2() * r, open ? Gold : (i % 2 == 0 ? Fire : Dew),
						a, open ? 0.68f : 0.42f, k * (open ? 0.79f : 0.53f));
				}
			}
		}
	}
}
