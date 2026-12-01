using System;
using System.Collections.Generic;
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
	/// Form "脚下": a glyph circle drawn on the ground under the caster. It stays where it was cast (unlike Self, which follows),
	/// arms for 0.3 s (Delay: +0.67 s) and erupts 3 times, 0.5 s apart: pillars of light rise from the rim and every enemy
	/// standing in the circle (the whole area, up to 0.75 radius above the ground) is hit. World uses run on the first eruption
	/// over the circle; Dig mines the ground under its centre.
	/// localAI[0] = age (every client).
	/// </summary>
	public sealed class GlyphFootProj : GlyphSpellProj
	{
		public const int Pulses = 3;
		private const int PulseGap = 30;
		private const int Arm = 18;
		private const int HitWindow = 3;
		private const float Squash = 0.38f;
		private const float Ref = 100f;

		private static readonly MagicCircle Ground = new MagicCircle()
			.Ring(100f, 2.5f)
			.Ring(92f, 1.2f, alpha: 0.7f)
			.Runes(18, 84f, 0.9f, spin: 0.35f)
			.Star(6, 2, 74f, 1.6f, spin: -0.25f)
			.Polygon(6, 74f, 1.2f, spin: -0.25f, alpha: 0.8f)
			.Ticks(36, 52f, 60f, 1.1f, spin: 0.6f, alpha: 0.7f)
			.Polygon(3, 40f, 1.4f, spin: 0.9f)
			.Polygon(3, 40f, 1.4f, spin: 0.9f, phase: MathHelper.Pi)
			.Ring(18f, 1.4f);

		protected override void Defaults()
		{
			Projectile.width = 16;
			Projectile.height = 16;
			Projectile.penetrate = -1;
			Projectile.timeLeft = 600;
			Projectile.tileCollide = false;
			Projectile.localNPCHitCooldown = PulseGap - 4;
		}

		/// <summary>Radius in pixels: 4 / 5.5 / 7 tiles (Area x1.35).</summary>
		public static float RadiusFor(SpellCode code) => Scaled(code, 16f * (2.5f + 1.5f * code.Stage));

		private float Radius => RadiusFor(Code);

		private int ArmTicks => Arm + (Code.Chain.Has(GlyphId.Delay) ? SpellBalance.DelayTicks : 0);

		private float Age => Projectile.localAI[0];

		private int PulseIndexAt(float age)
		{
			float t = age - ArmTicks;
			if (t < 0f)
				return -1;
			int i = (int)(t / PulseGap);
			return i < Pulses && t - i * PulseGap < HitWindow ? i : -1;
		}

		private int EndTicks => ArmTicks + (Pulses - 1) * PulseGap + 24;

		protected override Vector2 PushOrigin => Projectile.Center;

		protected override Vector2 ShardDirection => -Vector2.UnitY;

		protected override float HitMarkSize => 0.9f;

		public override void AI()
		{
			CastFlashOnce();
			Projectile.localAI[0]++;
			Projectile.velocity = Vector2.Zero;
			SpellCode code = Code;
			var look = new SpellLook(code);
			float age = Age;
			float r = Radius;
			float t = age - ArmTicks;
			look.AddLight(Projectile.Center - new Vector2(0f, 16f), 0.35f + (t >= 0f && t % PulseGap < 8f ? 0.6f : 0f));

			if (t >= 0f && t % PulseGap == 0f && t / PulseGap < Pulses) {
				int pulse = (int)(t / PulseGap);
				if (pulse == 0 && Projectile.owner == Main.myPlayer)
					ApplyWorld(Projectile.Center, Math.Max(1, (int)(r / 16f) - 1), (Projectile.Center + new Vector2(0f, 8f)).ToTileCoordinates());
				if (!Main.dedServ)
					EruptFx(code, look, r, pulse);
			}
			else if (t < 0f && !Main.dedServ)
				ArmParticles(look, r);
			if (age >= EndTicks)
				Projectile.Kill();
		}

		private void EruptFx(SpellCode code, SpellLook look, float r, int pulse)
		{
			SoundEngine.PlaySound((pulse == 0 ? SoundID.Item69 : SoundID.Item70) with { Volume = 0.45f, Pitch = 0.1f * code.Stage - 0.1f * pulse }, Projectile.Center);
			GlyphFx.Ring(Projectile.Center, r * 1.15f, code, Projectile.owner, 20);
			float budget = FxSafety.ParticleScale(Projectile.owner);
			int n = (int)(FxQuality.Particles(26 + 8 * code.Stage) * budget);
			for (int i = 0; i < n; i++) {
				float a = Main.rand.NextFloat(MathHelper.TwoPi);
				float rr = r * Main.rand.NextFloat(0.2f, 1f);
				FxParticles.Spawn(new FxParticle {
					Position = Projectile.Center + new Vector2(MathF.Cos(a) * rr, MathF.Sin(a) * rr * Squash),
					Velocity = new Vector2(Main.rand.NextFloat(-0.4f, 0.4f), -Main.rand.NextFloat(2f, 5.5f)),
					Drag = 0.94f,
					Scale = Main.rand.NextFloat(0.18f, 0.32f),
					ScaleEnd = 0f,
					Spin = 0.1f,
					Color = Main.rand.NextBool(3) ? look.Accent : look.Main,
					Glow = true,
					MaxLife = 30,
					Motion = FxMotion.Drift,
					Sprite = Main.rand.NextBool(2) ? FxSprite.Spark : FxSprite.Glow,
				});
			}
		}

		private void ArmParticles(SpellLook look, float r)
		{
			if (Main.rand.NextFloat() >= FxQuality.Particles(10) / 10f * FxSafety.ParticleScale(Projectile.owner))
				return;
			FxParticles.Spawn(new FxParticle {
				Position = Projectile.Center + Main.rand.NextVector2CircularEdge(r, r * Squash),
				Anchor = Projectile.Center,
				Scale = 0.15f,
				ScaleEnd = 0.04f,
				Color = look.Main,
				Glow = true,
				MaxLife = 30,
				Motion = FxMotion.Converge,
				Sprite = FxSprite.Glow,
			});
		}

		public override bool? CanDamage() => PulseIndexAt(Age) >= 0 ? null : false;

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			// The whole circle and the air above it up to 0.75 radius: point-blank and large enemies both count.
			Vector2 c = Projectile.Center;
			float r = Radius;
			var area = new Rectangle((int)(c.X - r), (int)(c.Y - r * 0.75f), (int)(r * 2f), (int)(r * 0.75f + 14f));
			return area.Intersects(targetHitbox);
		}

		public override void DrawBehind(int index, List<int> behindNPCsAndTiles, List<int> behindNPCs, List<int> behindProjectiles, List<int> overPlayers, List<int> overWiresUI)
		{
			behindNPCs.Add(index);
		}

		public override bool PreDraw(ref Color lightColor)
		{
			if (!FxPrim.Ready)
				return false;
			SpellCode code = Code;
			var look = new SpellLook(code);
			Vector2 c = Projectile.Center;
			float r = Radius;
			float age = Age;
			float t = age - ArmTicks;
			float draw = Math.Clamp(age / ArmTicks, 0f, 1f);
			float fade = Math.Clamp((EndTicks - age) / 20f, 0f, 1f);
			float k = FxSafety.Intensity(Projectile.owner, c, r) * fade;
			float time = (float)Main.timeForVisualEffects / 60f;
			var squash = new Vector2(1f, Squash);
			// 0..1 right after each eruption.
			float burst = t < 0f ? 0f : MathF.Max(0f, 1f - (t % PulseGap) / 14f) * (t / PulseGap < Pulses ? 1f : 0f);
			float scale = r / Ref * (1f + 0.05f * burst);

			FxDraw.PrimsInsideProjectileDraw(() => {
				Ground.DrawLines(c, time, scale, draw, look.Glows ? look.Body(c, k * (0.6f + 0.4f * burst)) : look.AccentGlow(k * (0.5f + 0.4f * burst)), squash);
				if (burst > 0f) {
					// Pillars rising from the rim and from an inner ring.
					int pillars = 12;
					for (int i = 0; i < pillars; i++) {
						float a = MathHelper.TwoPi * i / pillars + time * 0.2f;
						float rr = i % 2 == 0 ? r : r * 0.55f;
						Vector2 p = c + new Vector2(MathF.Cos(a) * rr, MathF.Sin(a) * rr * Squash);
						float h = (40f + 50f * code.Stage) * burst * (i % 2 == 0 ? 1f : 0.6f);
						FxPrim.Beam(p, p - new Vector2(0f, h), 3.5f, look.AccentGlow(k * 0.6f * burst));
						FxPrim.Beam(p, p - new Vector2(0f, h * 0.8f), 1.5f, look.Core(k * 0.7f * burst));
					}
				}
			});

			SpriteBatch sb = Main.spriteBatch;
			Ground.DrawRunes(sb, c, time, scale, draw, look.Core(k * 0.9f), squash);
			sb.Draw(FxTextures.Glow, c - Main.screenPosition, null, look.Core(k * (0.15f + 0.3f * burst)), 0f, FxTextures.Glow.Size() / 2f, new Vector2(r * 2f, r * 2f * Squash) / 64f, SpriteEffects.None, 0f);
			// The chain's runes rise from the centre at every eruption.
			Span<GlyphId> g = stackalloc GlyphId[SpellChain.MaxLength];
			int n = code.Chain.Glyphs(g);
			float rise = t < 0f ? 0f : (t % PulseGap) / PulseGap;
			for (int i = 0; i < n; i++) {
				float a = MathHelper.TwoPi * i / n + time;
				Vector2 p = c + new Vector2(MathF.Cos(a) * r * 0.3f, -10f - 50f * rise - 8f * i);
				GlyphRunes.Draw(sb, g[i], p - Main.screenPosition, look.Core(k * (t < 0f ? draw * 0.6f : 1f - rise)), 0f, 1f);
			}
			return false;
		}
	}
}
