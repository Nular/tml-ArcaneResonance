using System;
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
		/// <summary>The colour of a piece, whitened a little when the 明辉 trait is on the weapon (look only, no number).</summary>
		public static Color Tint(Color c, bool bright) => bright ? Color.Lerp(c, Color.White, 0.35f) : c;

		/// <summary>U6 雷引: a jagged line of sparks from 12 tiles above onto the target, then a flash. Particles only, a few ticks, behind NPCs.</summary>
		public static void Lightning(Vector2 target, int owner, bool bright)
		{
			if (Main.dedServ)
				return;
			float k = FxSafety.Intensity(owner, target, InlayBoltProj.Radius);
			Color core = Tint(new Color(170, 200, 255), bright);
			Vector2 top = target + new Vector2(Main.rand.NextFloat(-30f, 30f), -192f);
			int steps = FxQuality.Particles(16);
			Vector2 prev = top;
			for (int i = 1; i <= steps; i++) {
				float u = i / (float)steps;
				Vector2 at = Vector2.Lerp(top, target, u) + (i == steps ? Vector2.Zero : new Vector2(Main.rand.NextFloat(-14f, 14f), 0f));
				int seg = Math.Max(1, (int)(prev.Distance(at) / 8f));
				for (int j = 0; j < seg; j++) {
					FxParticles.Spawn(new FxParticle {
						Position = Vector2.Lerp(prev, at, j / (float)seg),
						Velocity = Vector2.Zero,
						Scale = 0.35f,
						ScaleEnd = 0.05f,
						Color = j % 3 == 0 ? Color.White : core,
						Glow = true,
						MaxLife = 12,
						Motion = FxMotion.Drift,
						Sprite = FxSprite.Spark,
						Intensity = k,
					});
				}
				prev = at;
			}
			FxParticles.Burst(target, 14, 3.5f, core, 0.5f, 20, intensity: k);
		}

		/// <summary>G1 余烬: a small burst of embers on an enemy that caught fire from a kill.</summary>
		public static void Flare(Vector2 at, int owner, bool bright) =>
			FxParticles.Burst(at, 6, 2f, Tint(new Color(255, 140, 50), bright), 0.35f, 22, intensity: FxSafety.Intensity(owner, at, 12f));

		/// <summary>R2 双瞳: two sparks, one each side of the target.</summary>
		public static void Echo(Vector2 at, int owner, bool bright) =>
			FxParticles.Burst(at, 8, 2.6f, Tint(new Color(130, 235, 165), bright), 0.4f, 20, intensity: FxSafety.Intensity(owner, at, 12f));

		/// <summary>R5 荆刺: a green ring of thorns around the player. Follows the player.</summary>
		public static void Thorns(Player p, bool bright)
		{
			if (Main.dedServ)
				return;
			float k = FxSafety.Intensity(p.whoAmI, p.Center, 40f);
			int n = FxQuality.Particles(14);
			for (int i = 0; i < n; i++) {
				FxParticles.Spawn(new FxParticle {
					Anchor = p.Center,
					Angle = MathHelper.TwoPi * i / n,
					Radius = 20f,
					RadiusSpeed = 2.2f,
					Scale = 0.35f,
					ScaleEnd = 0.05f,
					Color = Tint(new Color(115, 205, 95), bright),
					Glow = true,
					MaxLife = 18,
					Motion = FxMotion.Orbit,
					Sprite = FxSprite.Spark,
					Follow = FxParticles.FollowPlayer(p.whoAmI),
					Intensity = k,
				});
			}
		}

		/// <summary>U10 魂归: a soul fire gathers (ring closing on the player).</summary>
		public static void SoulKindle(Player p, bool bright)
		{
			if (Main.dedServ)
				return;
			float k = FxSafety.Intensity(p.whoAmI, p.Center, 40f);
			int n = FxQuality.Particles(18);
			for (int i = 0; i < n; i++) {
				FxParticles.Spawn(new FxParticle {
					Anchor = p.Center,
					Angle = MathHelper.TwoPi * i / n,
					AngularSpeed = 0.1f,
					Radius = 50f,
					RadiusSpeed = -1.4f,
					Scale = 0.4f,
					ScaleEnd = 0.1f,
					Color = Tint(new Color(190, 170, 220), bright),
					Glow = true,
					MaxLife = 34,
					Motion = FxMotion.Orbit,
					Sprite = FxSprite.Spark,
					Follow = FxParticles.FollowPlayer(p.whoAmI),
					Intensity = k,
				});
			}
		}

		/// <summary>U10 魂归: the stored fire goes into the cast (a short burst).</summary>
		public static void SoulSpend(Player p, bool bright) =>
			FxParticles.Burst(p.Center, 14, 3f, Tint(new Color(190, 170, 220), bright), 0.45f, 24, intensity: FxSafety.Intensity(p.whoAmI, p.Center, 24f));

		/// <summary>U3 盛放 (green sparks rise) and U7 吞谐 (violet sparks sink) at the kill tile. Client only.</summary>
		public static void WorldFx(InlayEffect effect, int tileX, int tileY, int owner)
		{
			if (Main.dedServ)
				return;
			Vector2 at = new(tileX * 16f + 8f, tileY * 16f + 8f);
			float k = FxSafety.Intensity(owner, at, 24f);
			bool bloom = effect == InlayEffect.Bloom;
			int n = FxQuality.Particles(bloom ? 14 : 10);
			for (int i = 0; i < n; i++) {
				FxParticles.Spawn(new FxParticle {
					Position = at + new Vector2(Main.rand.NextFloat(-24f, 24f), Main.rand.NextFloat(-10f, 10f)),
					Velocity = new Vector2(Main.rand.NextFloat(-0.3f, 0.3f), bloom ? Main.rand.NextFloat(-1.8f, -0.6f) : Main.rand.NextFloat(0.4f, 1.2f)),
					Drag = 0.97f,
					Scale = 0.35f,
					ScaleEnd = 0f,
					Color = bloom ? new Color(110, 220, 120) : new Color(150, 90, 255),
					Glow = true,
					MaxLife = 40,
					Motion = FxMotion.Drift,
					Sprite = FxSprite.Spark,
					Intensity = k,
				});
			}
		}
	}
}
