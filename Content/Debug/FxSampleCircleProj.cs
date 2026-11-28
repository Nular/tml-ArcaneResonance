using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Debug
{
	/// <summary>
	/// FX minimum sample: a flat, rotating, multi-layer magic circle under the owner's feet
	/// (geometry strips + generated rune sprites), light rays, three orbiting sparks with trails,
	/// and a small particle budget. Drawn behind NPCs. No damage.
	/// </summary>
	public sealed class FxSampleCircleProj : ModProjectile
	{
		private const int Duration = 300;
		private const int FadeTicks = 30;
		private const float Radius = 72f;
		private static readonly Vector2 Squash = new(1f, 0.38f);

		// Outer frame in Order gold.
		private static readonly MagicCircle Gold = new MagicCircle()
			.Ring(Radius, 3f)
			.Ticks(36, Radius - 8f, Radius - 2f, 1.5f, spin: 0.25f)
			.Runes(12, Radius - 15f, 0.9f, spin: -0.35f)
			.Ring(Radius - 22f, 2f, alpha: 0.8f)
			.Ring(14f, 2f);

		// Inner geometry in Void violet, counter-rotating.
		private static readonly MagicCircle Violet = new MagicCircle()
			.Star(6, 2, Radius - 22f, 2f, spin: 0.5f)
			.Polygon(6, 26f, 1.5f, spin: -0.8f, alpha: 0.9f)
			.Star(5, 2, 20f, 1.5f, spin: 1.1f, alpha: 0.8f);

		private FxTrail[] trails;

		public override string Texture => $"Terraria/Images/Projectile_{ProjectileID.MagicMissile}";

		public override void SetDefaults()
		{
			Projectile.width = 16;
			Projectile.height = 16;
			Projectile.friendly = false;
			Projectile.hostile = false;
			Projectile.penetrate = -1;
			Projectile.timeLeft = Duration;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.hide = true; // required for DrawBehind
		}

		private float Age => Duration - Projectile.timeLeft;

		private float Fade => Math.Clamp(MathF.Min(Age / FadeTicks, Projectile.timeLeft / (float)FadeTicks), 0f, 1f);

		/// <summary>0..1 over the first second: layers appear one by one.</summary>
		private float Progress => Math.Clamp(Age / 60f, 0f, 1f);

		public override void AI()
		{
			Player owner = Main.player[Projectile.owner];
			if (!owner.active || owner.dead) {
				Projectile.Kill();
				return;
			}
			Projectile.Center = owner.Bottom;

			Color gold = AspectRegistry.Get(AspectRegistry.Order).Color;
			Lighting.AddLight(Projectile.Center, gold.ToVector3() * 0.6f * Fade);

			if (!Main.dedServ)
				ClientEffects();
		}

		private void ClientEffects()
		{
			Vector2 c = Projectile.Center;
			float time = Age / 60f;
			Color gold = AspectRegistry.Get(AspectRegistry.Order).Color;
			Color violet = AspectRegistry.Get(AspectRegistry.Void).Color;
			float budget = FxSafety.ParticleScale(Projectile.owner) * Fade;

			// Motes riding the outer ring.
			int motes = (int)(FxQuality.Particles(2) * budget + Main.rand.NextFloat());
			for (int i = 0; i < motes; i++) {
				FxParticles.Spawn(new FxParticle {
					Anchor = c,
					Follow = FxParticles.FollowPlayer(Projectile.owner),
					Squash = Squash,
					Angle = Main.rand.NextFloat(MathHelper.TwoPi),
					AngularSpeed = 0.03f,
					Radius = Radius * Main.rand.NextFloat(0.9f, 1.02f),
					RadiusSpeed = 0.15f,
					Scale = Main.rand.NextFloat(0.08f, 0.14f),
					ScaleEnd = 0f,
					Color = gold,
					Glow = true,
					MaxLife = 40,
					Motion = FxMotion.Orbit,
					Sprite = FxSprite.Glow,
				});
			}

			// Sparks spiralling up from the inner ring.
			if (Main.rand.NextFloat() < FxQuality.Particles(10) / 10f * budget) {
				FxParticles.Spawn(new FxParticle {
					Anchor = c,
					Follow = FxParticles.FollowPlayer(Projectile.owner),
					Squash = Squash,
					Velocity = new Vector2(0f, -1.2f),
					Angle = Main.rand.NextFloat(MathHelper.TwoPi),
					AngularSpeed = 0.08f,
					Radius = Radius * 0.65f,
					Scale = 0.35f,
					ScaleEnd = 0.05f,
					Spin = 0.1f,
					Color = violet,
					Glow = true,
					MaxLife = 50,
					Motion = FxMotion.Spiral,
					Sprite = FxSprite.Spark,
				});
			}

			// During cast-in, a few motes gather to the centre.
			if (Progress < 1f && Main.rand.NextBool(2)) {
				Vector2 from = c + Main.rand.NextVector2CircularEdge(Radius * 1.6f, Radius * 1.6f * Squash.Y);
				FxParticles.Spawn(new FxParticle {
					Position = from,
					Anchor = c,
					Follow = FxParticles.FollowPlayer(Projectile.owner),
					Scale = 0.12f,
					ScaleEnd = 0.04f,
					Color = gold,
					Glow = true,
					MaxLife = 60,
					Motion = FxMotion.Converge,
					Sprite = FxSprite.Glow,
				});
			}

			trails ??= new[] { new FxTrail(14), new FxTrail(14), new FxTrail(14) };
			for (int i = 0; i < trails.Length; i++)
				trails[i].Push(SparkPos(c, time, i));
		}

		private static Vector2 SparkPos(Vector2 c, float time, int i)
		{
			float a = time * 2.2f + MathHelper.TwoPi * i / 3f;
			return c + new Vector2(MathF.Cos(a) * Radius * 1.08f * Squash.X, MathF.Sin(a) * Radius * 1.08f * Squash.Y);
		}

		public override void DrawBehind(int index, List<int> behindNPCsAndTiles, List<int> behindNPCs, List<int> behindProjectiles, List<int> overPlayers, List<int> overWiresUI)
		{
			behindNPCs.Add(index);
		}

		public override bool PreDraw(ref Color lightColor)
		{
			if (!FxPrim.Ready)
				return false;

			Vector2 c = Projectile.Center;
			float time = Age / 60f;
			float k = FxSafety.Intensity(Projectile.owner, c, Radius) * Fade;
			Color gold = FxColor.Glow(AspectRegistry.Get(AspectRegistry.Order).Color, k * 0.9f);
			Color violet = FxColor.Glow(AspectRegistry.Get(AspectRegistry.Void).Color, k * 0.8f);
			float progress = Progress;

			FxDraw.PrimsInsideProjectileDraw(() => {
				Gold.DrawLines(c, time, 1f, progress, gold, Squash);
				Violet.DrawLines(c, time, 1f, progress, violet, Squash);

				// Six thin rays rising from the outer ring, flickering in height.
				for (int i = 0; i < 6; i++) {
					float a = time * 0.25f + MathHelper.TwoPi * i / 6f;
					Vector2 foot = c + new Vector2(MathF.Cos(a) * Radius * Squash.X, MathF.Sin(a) * Radius * Squash.Y);
					float h = (40f + 30f * MathF.Sin(time * 3f + i * 1.7f)) * progress;
					FxPrim.Beam(foot, foot - new Vector2(0f, h), 3f, gold * 0.6f);
				}

				if (trails != null) {
					foreach (FxTrail t in trails)
						t.Draw(4f, violet, Color.Transparent);
				}
			});

			// Sprites in the restarted batch: floor bloom, runes, spark heads.
			var sb = Main.spriteBatch;
			Vector2 screen = c - Main.screenPosition;
			sb.Draw(FxTextures.Glow, screen, null, gold * 0.35f, 0f, FxTextures.Glow.Size() / 2f, new Vector2(Radius * 2.2f, Radius * 2.2f * Squash.Y) / 64f, Microsoft.Xna.Framework.Graphics.SpriteEffects.None, 0f);
			Gold.DrawRunes(sb, c, time, 1f, progress, gold, Squash);
			for (int i = 0; i < 3; i++)
				sb.Draw(FxTextures.Spark, SparkPos(c, time, i) - Main.screenPosition, null, violet, time * 4f, FxTextures.Spark.Size() / 2f, 0.6f, Microsoft.Xna.Framework.Graphics.SpriteEffects.None, 0f);

			return false;
		}
	}
}
