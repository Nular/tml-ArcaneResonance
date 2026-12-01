using System;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace ArcaneResonance.Content.Glyphs
{
	/// <summary>
	/// Form "触碰": a short sweep in front of the caster. Hits everything in a 100-degree cone from the caster's
	/// centre out to <see cref="Reach"/>, point blank included. Drawn as a thin tapered arc sweeping the outer
	/// edge with runes riding it, no filled area. ai[1] = aim angle.
	/// </summary>
	public sealed class GlyphTouchProj : GlyphSpellProj
	{
		private const int Life = 14;
		private const float HalfCone = 0.87f; // ~50 degrees

		private static readonly MagicCircle HandCircle = new MagicCircle()
			.Ring(14f, 1.5f)
			.Polygon(4, 12f, 1.2f, spin: 3f)
			.Runes(4, 9f, 0.5f, spin: -2f);

		protected override void Defaults()
		{
			Projectile.width = 16;
			Projectile.height = 16;
			Projectile.penetrate = -1;
			Projectile.timeLeft = Life;
			Projectile.tileCollide = false;
			Projectile.localNPCHitCooldown = -1; // once per NPC
			Projectile.ownerHitCheck = true;       // no hits through walls
		}

		/// <summary>Reach in pixels: 4 / 5.5 / 7 tiles.</summary>
		private float Reach => Scaled(Code, 16f * (2.5f + 1.5f * Code.Stage));

		protected override Vector2 LandPosition => Projectile.Center + Projectile.ai[1].ToRotationVector2() * Reach * 0.6f;

		protected override Vector2 ShardDirection => Projectile.ai[1].ToRotationVector2();

		private float Age => Life - Projectile.timeLeft;

		public override void AI()
		{
			CastFlashOnce();
			Player owner = Owner;
			if (!owner.active || owner.dead) {
				Projectile.Kill();
				return;
			}
			Projectile.Center = owner.MountedCenter;
			float aim = Projectile.ai[1];
			var look = new SpellLook(Code);
			look.AddLight(Projectile.Center + aim.ToRotationVector2() * Reach * 0.6f, 0.6f);

			if (Projectile.localAI[0] == 0f) {
				Projectile.localAI[0] = 1f;
				SoundEngine.PlaySound(SoundID.Item71 with { Volume = 0.6f, Pitch = 0.2f }, Projectile.Center);
				Vector2 dir = aim.ToRotationVector2();
				ApplyWorld(Projectile.Center + dir * Reach * 0.6f, (int)(Reach / 16f / 2f), FirstSolidTile(Projectile.Center, dir, Reach));
			}

			if (Main.dedServ)
				return;
			// Sparks thrown off the leading edge of the sweep.
			float budget = FxSafety.ParticleScale(Projectile.owner);
			float sweep = SweepAngle(Age / Life);
			int n = (int)(FxQuality.Particles(5) * budget + Main.rand.NextFloat());
			for (int i = 0; i < n; i++) {
				float a = sweep + Main.rand.NextFloat(-0.12f, 0.12f);
				Vector2 at = Projectile.Center + a.ToRotationVector2() * Reach * Main.rand.NextFloat(0.75f, 1.02f);
				FxParticles.Spawn(new FxParticle {
					Position = at,
					Velocity = a.ToRotationVector2() * Main.rand.NextFloat(1f, 3f),
					Drag = 0.9f,
					Scale = Main.rand.NextFloat(0.2f, 0.35f),
					ScaleEnd = 0f,
					Spin = 0.2f,
					Color = Main.rand.NextBool() ? look.Main : look.Accent,
					Glow = true,
					MaxLife = 18,
					Motion = FxMotion.Drift,
					Sprite = FxSprite.Spark,
					Layer = FxLayer.BehindProjectiles,
				});
			}
		}

		/// <summary>The sweep runs across the cone over the projectile's life, ending a little past it.</summary>
		private float SweepAngle(float t)
		{
			float side = Owner.direction >= 0 ? 1f : -1f;
			return Projectile.ai[1] + side * MathHelper.Lerp(-HalfCone, HalfCone * 1.1f, MathF.Min(1f, t * 1.4f));
		}

		private static Point? FirstSolidTile(Vector2 from, Vector2 dir, float reach)
		{
			for (float d = 8f; d <= reach; d += 8f) {
				Point p = (from + dir * d).ToTileCoordinates();
				if (!WorldGen.InWorld(p.X, p.Y, 10))
					return null;
				Tile t = Main.tile[p.X, p.Y];
				if (t.HasTile && Main.tileSolid[t.TileType])
					return p;
			}
			return null;
		}

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			Vector2 c = Projectile.Center;
			// Nearest point of the target box: point-blank and large enemies both count.
			Vector2 near = new(Math.Clamp(c.X, targetHitbox.Left, targetHitbox.Right), Math.Clamp(c.Y, targetHitbox.Top, targetHitbox.Bottom));
			Vector2 to = near - c;
			if (to.LengthSquared() > Reach * Reach)
				return false;
			if (to.LengthSquared() < 24f * 24f)
				return true;
			float diff = MathHelper.WrapAngle(to.ToRotation() - Projectile.ai[1]);
			return MathF.Abs(diff) <= HalfCone;
		}

		protected override Vector2 PushOrigin => Owner.Center;

		protected override float HitMarkSize => 1.1f;

		public override bool PreDraw(ref Color lightColor)
		{
			if (!FxPrim.Ready)
				return false;
			SpellCode code = Code;
			var look = new SpellLook(code);
			Vector2 c = Projectile.Center;
			float t = Age / Life;
			float fade = 1f - t * t;
			float k = FxSafety.Intensity(Projectile.owner, c, Reach) * fade;
			float sweep = SweepAngle(t);
			float side = Owner.direction >= 0 ? 1f : -1f;
			float tail = sweep - side * 1.1f;
			float time = (float)Main.timeForVisualEffects / 60f;
			float reach = Reach;
			Vector2 hand = c + Projectile.ai[1].ToRotationVector2() * 16f;

			FxDraw.PrimsInsideProjectileDraw(() => {
				float a0 = MathF.Min(tail, sweep), a1 = MathF.Max(tail, sweep);
				// Thin, sharp, tapered arcs at the outer edge (melee rule: no filled area).
				FxShapes.Arc(c, reach, a0, a1, 5f, look.Glows ? look.Body(c, k) : look.AccentGlow(k * 0.7f));
				FxShapes.Arc(c, reach - 6f, a0, a1, 2f, look.Core(k * 0.8f));
				FxShapes.Arc(c, reach * 0.7f, a0 + 0.2f, a1, 1.5f, look.AccentGlow(k * 0.5f));
				HandCircle.DrawLines(hand, time, 0.8f + 0.1f * code.Stage, 1f, look.AccentGlow(k * 0.7f), new Vector2(0.45f, 1f));
			});

			SpriteBatch sb = Main.spriteBatch;
			HandCircle.DrawRunes(sb, hand, time, 0.8f + 0.1f * code.Stage, 1f, look.Core(k), new Vector2(0.45f, 1f));
			// Glyph runes riding the sweep's head; impact glint at the tip.
			Span<GlyphId> g = stackalloc GlyphId[SpellChain.MaxLength];
			int n = code.Chain.Glyphs(g);
			for (int i = 0; i < n; i++) {
				float a = sweep - side * 0.18f * i;
				Vector2 p = c + a.ToRotationVector2() * (reach - 14f) - Main.screenPosition;
				GlyphRunes.Draw(sb, g[i], p, look.Core(k * (1f - 0.25f * i)), a + MathHelper.PiOver2, 0.9f);
			}
			Vector2 tip = c + sweep.ToRotationVector2() * reach - Main.screenPosition;
			sb.Draw(FxTextures.Spark, tip, null, look.Core(k), sweep, FxTextures.Spark.Size() / 2f, 0.9f, SpriteEffects.None, 0f);
			return false;
		}
	}
}
