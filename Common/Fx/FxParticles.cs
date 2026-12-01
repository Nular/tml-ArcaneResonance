using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;

namespace ArcaneResonance.Common.Fx
{
	/// <summary>Where a particle is drawn relative to vanilla layers.</summary>
	public enum FxLayer : byte
	{
		/// <summary>Under NPCs (and under projectiles). Default: never hides an enemy.</summary>
		BehindNPCs,
		/// <summary>Over NPCs, under all projectiles and players. Only for short bursts that must be seen (hit, counter); never for ambient particles (M1 review 3.5).</summary>
		BehindProjectiles,
	}

	public enum FxMotion : byte
	{
		/// <summary>Velocity with drag.</summary>
		Drift,
		/// <summary>Circles Anchor at Radius; AngularSpeed rad/tick; Radius shrinks by RadiusSpeed per tick.</summary>
		Orbit,
		/// <summary>Accelerates toward Anchor and dies on arrival.</summary>
		Converge,
		/// <summary>Spirals up around Anchor.X while rising (Velocity.Y should be negative).</summary>
		Spiral,
	}

	public enum FxSprite : byte
	{
		Glow,
		Spark,
	}

	/// <summary>One particle. Plain struct; fill the fields you need and call <see cref="FxParticles.Spawn"/>.</summary>
	public struct FxParticle
	{
		public Vector2 Position;
		public Vector2 Velocity;
		public Vector2 Anchor;
		/// <summary>Flattening of orbits / spirals, (1, 0.4) for ground circles.</summary>
		public Vector2 Squash;
		public float Angle, AngularSpeed, Radius, RadiusSpeed;
		public float Drag;
		public float Scale, ScaleEnd;
		public float Rotation, Spin;
		public Color Color;
		/// <summary>true = additive glow; false = lit by tile light.</summary>
		public bool Glow;
		public int Life, MaxLife;
		public FxMotion Motion;
		public FxSprite Sprite;
		public FxLayer Layer;
		/// <summary>
		/// 0 (default) = stays in the world. Otherwise player whoAmI + 1: every tick the particle (Position and Anchor) moves by
		/// that player's movement, so rings and sparks spawned around a running caster stay with them (no trail; M1 review 3.1).
		/// Use <see cref="FxParticles.FollowPlayer"/>.
		/// </summary>
		public byte Follow;
		/// <summary>
		/// Brightness multiplier, usually FxSafety.Intensity(owner, center, radius) (M1 review 3.5). 0 (default) = 1, so old calls are unchanged.
		/// </summary>
		public float Intensity;
	}

	/// <summary>
	/// Client-only particle pool (chosen-design 6.4): one struct array, one SpriteBatch per layer, no vanilla Dust.
	/// Capacity follows the current tier; Spawn returns false when the pool is full.
	/// </summary>
	public static class FxParticles
	{
		private static readonly FxParticle[] pool = new FxParticle[FxQuality.HardParticleCap];
		private static int count;

		public static int Count => count;

		public static bool Spawn(in FxParticle p)
		{
			if (Main.dedServ || count >= Math.Min(FxQuality.Current.ParticleCap, pool.Length) || p.MaxLife <= 0)
				return false;
			pool[count] = p;
			ref FxParticle q = ref pool[count];
			q.Life = 0;
			if (q.Squash == Vector2.Zero)
				q.Squash = Vector2.One;
			count++;
			return true;
		}

		/// <summary>Radial burst; count is written for the High tier and scaled to the current tier.</summary>
		/// <param name="intensity">Brightness, usually FxSafety.Intensity(owner, center, radius); 1 = unchanged.</param>
		public static void Burst(Vector2 center, int countAtHigh, float speed, Color color, float scale, int life, bool glow = true, FxLayer layer = FxLayer.BehindNPCs, float intensity = 1f)
		{
			int n = FxQuality.Particles(countAtHigh);
			for (int i = 0; i < n; i++) {
				float a = Main.rand.NextFloat(MathHelper.TwoPi);
				Spawn(new FxParticle {
					Position = center,
					Velocity = a.ToRotationVector2() * speed * Main.rand.NextFloat(0.4f, 1f),
					Drag = 0.92f,
					Scale = scale,
					ScaleEnd = 0f,
					Color = color,
					Glow = glow,
					MaxLife = life + Main.rand.Next(life / 2 + 1),
					Motion = FxMotion.Drift,
					Sprite = i % 3 == 0 ? FxSprite.Spark : FxSprite.Glow,
					Layer = layer,
					Intensity = intensity,
				});
			}
		}

		internal static void Update()
		{
			for (int i = 0; i < count; i++) {
				ref FxParticle p = ref pool[i];
				if (++p.Life >= p.MaxLife || !Step(ref p)) {
					pool[i] = pool[--count]; // swap-remove
					i--;
				}
			}
		}

		/// <summary>Value for <see cref="FxParticle.Follow"/>: the particle moves with this player.</summary>
		public static byte FollowPlayer(int whoAmI) => (byte)(whoAmI + 1);

		private static bool Step(ref FxParticle p)
		{
			if (p.Follow != 0) {
				Player owner = Main.player[p.Follow - 1];
				if (!owner.active || owner.dead)
					return false;
				// Runs after the players' update (PostUpdateDusts), so position - oldPosition is this tick's movement.
				Vector2 moved = owner.position - owner.oldPosition;
				p.Position += moved;
				p.Anchor += moved;
			}
			p.Rotation += p.Spin;
			switch (p.Motion) {
				case FxMotion.Drift:
					p.Position += p.Velocity;
					p.Velocity *= p.Drag <= 0f ? 1f : p.Drag;
					break;
				case FxMotion.Orbit:
					p.Angle += p.AngularSpeed;
					p.Radius = MathF.Max(0f, p.Radius - p.RadiusSpeed);
					p.Position = p.Anchor + new Vector2(MathF.Cos(p.Angle) * p.Squash.X, MathF.Sin(p.Angle) * p.Squash.Y) * p.Radius;
					break;
				case FxMotion.Converge: {
					Vector2 to = p.Anchor - p.Position;
					float d = to.Length();
					if (d < 4f)
						return false;
					p.Velocity = (p.Velocity + to / d * 0.6f) * 0.95f;
					p.Position += p.Velocity;
					break;
				}
				case FxMotion.Spiral:
					p.Angle += p.AngularSpeed;
					p.Anchor.Y += p.Velocity.Y;
					p.Position = new Vector2(p.Anchor.X + MathF.Cos(p.Angle) * p.Radius * p.Squash.X, p.Anchor.Y + MathF.Sin(p.Angle) * p.Radius * p.Squash.Y);
					break;
			}
			return true;
		}

		/// <summary>Draws one layer. Main.spriteBatch must be begun (AlphaBlend, Main.Transform).</summary>
		internal static void Draw(SpriteBatch sb, FxLayer layer)
		{
			if (count == 0 || FxTextures.Glow == null)
				return;
			Vector2 screen = Main.screenPosition;
			var view = new Rectangle(-64, -64, Main.screenWidth + 128, Main.screenHeight + 128);
			for (int i = 0; i < count; i++) {
				ref FxParticle p = ref pool[i];
				if (p.Layer != layer)
					continue;
				Vector2 pos = p.Position - screen;
				if (!view.Contains((int)pos.X, (int)pos.Y))
					continue;
				float t = p.Life / (float)p.MaxLife;
				float fade = t < 0.15f ? t / 0.15f : 1f - (t - 0.15f) / 0.85f;
				if (p.Intensity > 0f)
					fade *= MathF.Min(p.Intensity, 1f);
				float scale = MathHelper.Lerp(p.Scale, p.ScaleEnd, t);
				Color c = p.Glow ? FxColor.Glow(p.Color, fade) : FxColor.Lit(p.Color, p.Position, fade);
				Texture2D tex = p.Sprite == FxSprite.Spark ? FxTextures.Spark : FxTextures.Glow;
				sb.Draw(tex, pos, null, c, p.Rotation, tex.Size() / 2f, scale, SpriteEffects.None, 0f);
			}
		}

		internal static void Clear() => count = 0;
	}
}
