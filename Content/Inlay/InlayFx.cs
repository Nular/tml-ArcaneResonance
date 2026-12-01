using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
using Terraria;

namespace ArcaneResonance.Content.Inlay
{
	/// <summary>
	/// Client-only inlay effects (plan.md 8). All particles follow their player (FxParticle.Follow), sit behind NPCs,
	/// scale with FxQuality and dim for teammates.
	///   set / take out  a ring of sparks that closes on the player and a short burst;
	///   held            now and then a glint circles the player at the weapon's height;
	///   shot            a few sparks of the crystal's colour at the muzzle.
	/// </summary>
	public static class InlayFx
	{
		public static void SetBurst(Player p, Color color)
		{
			if (Main.dedServ)
				return;
			float k = FxSafety.Intensity(p.whoAmI, p.Center, 40f);
			int n = FxQuality.Particles(24);
			for (int i = 0; i < n; i++) {
				FxParticles.Spawn(new FxParticle {
					Anchor = p.Center,
					Angle = MathHelper.TwoPi * i / n,
					AngularSpeed = 0.12f,
					Radius = 46f,
					RadiusSpeed = 1.2f,
					Scale = 0.4f,
					ScaleEnd = 0.1f,
					Color = i % 2 == 0 ? color : Color.White,
					Glow = true,
					MaxLife = 36,
					Motion = FxMotion.Orbit,
					Sprite = FxSprite.Spark,
					Follow = FxParticles.FollowPlayer(p.whoAmI),
					Intensity = k,
				});
			}
			FxParticles.Burst(p.Center, 12, 2.5f, color, 0.45f, 24, intensity: k);
		}

		public static void HeldGlint(Player p, Color color)
		{
			if (p.dead || Main.rand.NextFloat() >= FxQuality.Particles(3) / 60f * FxSafety.ParticleScale(p.whoAmI))
				return;
			FxParticles.Spawn(new FxParticle {
				Anchor = p.Center,
				Squash = new Vector2(1f, 0.35f),
				Angle = Main.rand.NextFloat(MathHelper.TwoPi),
				AngularSpeed = 0.08f * p.direction,
				Radius = 22f,
				Scale = 0.3f,
				ScaleEnd = 0f,
				Color = color,
				Glow = true,
				MaxLife = 50,
				Motion = FxMotion.Orbit,
				Sprite = FxSprite.Spark,
				Follow = FxParticles.FollowPlayer(p.whoAmI),
				Intensity = FxSafety.Intensity(p.whoAmI, p.Center, 24f),
			});
		}

		public static void Muzzle(Player p, Vector2 at, Vector2 velocity, Color color)
		{
			float k = FxSafety.Intensity(p.whoAmI, at, 16f);
			Vector2 dir = velocity.SafeNormalize(Vector2.UnitX * p.direction);
			int n = FxQuality.Particles(6);
			for (int i = 0; i < n; i++) {
				FxParticles.Spawn(new FxParticle {
					Position = at,
					Velocity = dir.RotatedByRandom(0.6f) * Main.rand.NextFloat(1.5f, 4f),
					Drag = 0.88f,
					Scale = 0.35f,
					ScaleEnd = 0f,
					Color = i % 3 == 0 ? Color.White : color,
					Glow = true,
					MaxLife = 18,
					Motion = FxMotion.Drift,
					Sprite = FxSprite.Spark,
					Intensity = k,
				});
			}
		}
	}
}
