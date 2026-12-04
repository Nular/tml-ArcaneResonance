using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
using Terraria;

namespace ArcaneResonance.Content.World.NodeMove
{
	/// <summary>
	/// Client-only effects of the node transplant: motes flowing into the node while the pliers work, the burst when a node folds into an orb or
	/// takes root, the ghost ring at the cursor while an orb is held. Everything runs from game ticks (the callers are update hooks), counts go
	/// through <see cref="FxQuality.Particles"/>, and bursts are short and sit under the projectiles, so nothing hides an enemy or a shot.
	/// </summary>
	public static class NodeFx
	{
		/// <summary>One mote falling into <paramref name="node"/> from a random side of a ring around it; call a few times a second while the pliers work.</summary>
		public static void Channel(Vector2 node, Color color, float progress)
		{
			if (Main.dedServ)
				return;
			int n = FxQuality.Particles(2);
			for (int i = 0; i < n; i++) {
				float a = Main.rand.NextFloat(MathHelper.TwoPi);
				float radius = Main.rand.NextFloat(50f, 90f);
				FxParticles.Spawn(new FxParticle {
					Position = node + a.ToRotationVector2() * radius,
					Anchor = node,
					Velocity = Vector2.Zero,
					Scale = 0.12f + 0.18f * progress,
					ScaleEnd = 0f,
					Color = color,
					Glow = true,
					MaxLife = 50,
					Motion = FxMotion.Converge,
					Sprite = FxSprite.Glow,
				});
			}
		}

		/// <summary>The node folded into an orb: a short burst outwards and a ring that closes.</summary>
		public static void Taken(Vector2 at, Color color)
		{
			if (Main.dedServ)
				return;
			FxParticles.Burst(at, 26, 5f, color, 0.3f, 36, true, FxLayer.BehindProjectiles, FxSafety.Intensity(Main.myPlayer, at, 60f));
			Ring(at, color, 70f, 2f);
		}

		/// <summary>A node took root (or flew home): a ring that opens, then a burst.</summary>
		public static void Placed(Vector2 at, Color color)
		{
			if (Main.dedServ)
				return;
			Ring(at, color, 10f, -2.4f);
			FxParticles.Burst(at, 34, 4f, color, 0.34f, 44, true, FxLayer.BehindProjectiles, FxSafety.Intensity(Main.myPlayer, at, 60f));
			Lighting.AddLight(at, color.ToVector3() * 0.8f);
		}

		/// <summary>The ghost at the cursor while an orb is held; call every few ticks. Green-white when the tile will do, red when it will not.</summary>
		public static void Preview(Vector2 at, Color aspect, bool ok)
		{
			if (Main.dedServ)
				return;
			Color c = ok ? Color.Lerp(aspect, Color.White, 0.35f) : new Color(255, 80, 80);
			int n = FxQuality.Particles(3);
			for (int i = 0; i < n; i++) {
				FxParticles.Spawn(new FxParticle {
					Anchor = at,
					Angle = Main.rand.NextFloat(MathHelper.TwoPi),
					AngularSpeed = 0.06f,
					Radius = 26f,
					Scale = 0.14f,
					ScaleEnd = 0f,
					Color = c,
					Glow = true,
					MaxLife = 18,
					Motion = FxMotion.Orbit,
					Sprite = FxSprite.Glow,
				});
			}
		}

		private static void Ring(Vector2 at, Color color, float startRadius, float radiusSpeed)
		{
			int n = FxQuality.Particles(16);
			for (int i = 0; i < n; i++) {
				FxParticles.Spawn(new FxParticle {
					Anchor = at,
					Angle = MathHelper.TwoPi * i / n,
					AngularSpeed = 0.05f,
					Radius = startRadius,
					RadiusSpeed = radiusSpeed,
					Scale = 0.2f,
					ScaleEnd = 0f,
					Color = color,
					Glow = true,
					MaxLife = 30,
					Motion = FxMotion.Orbit,
					Sprite = FxSprite.Spark,
					Layer = FxLayer.BehindProjectiles,
				});
			}
		}
	}
}
