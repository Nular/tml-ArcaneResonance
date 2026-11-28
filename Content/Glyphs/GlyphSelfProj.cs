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
	/// Form "自身": an aura around the caster for 2 / 3 / 4 s that pulses every 20 ticks on enemies inside.
	/// Ground circle under the feet (behind NPCs), runes orbiting the body, a ring at every pulse.
	/// Freeze turns the water under the caster's feet into an ice path. One aura per player.
	/// ai[2] = water tiles already frozen.
	/// </summary>
	public sealed class GlyphSelfProj : GlyphSpellProj
	{
		public const int PulseTicks = 20;
		private const float Squash = 0.38f;

		/// <summary>Circles are built at radius <see cref="Ref"/> px and drawn at scale Radius / Ref.</summary>
		private const float Ref = 100f;

		private static readonly MagicCircle Ground = new MagicCircle()
			.Ring(100f, 2.5f)
			.Ticks(48, 86f, 95f, 1.2f, spin: 0.3f)
			.Runes(16, 78f, 0.9f, spin: -0.4f)
			.Ring(68f, 1.8f, alpha: 0.8f)
			.Star(8, 3, 66f, 1.4f, spin: 0.6f)
			.Polygon(4, 40f, 1.3f, spin: -0.9f)
			.Ring(20f, 1.3f);

		private static readonly MagicCircle Inner = new MagicCircle()
			.Star(5, 2, 50f, 1.3f, spin: -0.5f, alpha: 0.8f)
			.Ring(55f, 1f, alpha: 0.6f);

		public static int Duration(int stage) => 60 + 60 * stage;

		/// <summary>Radius in pixels: 5 / 6.5 / 8 tiles.</summary>
		public static float RadiusFor(int stage) => 16f * (3.5f + 1.5f * stage);

		protected override void Defaults()
		{
			Projectile.width = 32;
			Projectile.height = 32;
			Projectile.penetrate = -1;
			Projectile.timeLeft = Duration(1);
			Projectile.tileCollide = false;
			Projectile.localNPCHitCooldown = PulseTicks;
		}

		private float Radius => RadiusFor(Code.Stage);

		/// <summary>localAI[1] = timeLeft at start; set on the first tick on every client (timeLeft is not synced).</summary>
		private float Age => Projectile.localAI[1] - Projectile.timeLeft;

		private float Fade => Math.Clamp(MathF.Min(Age / 12f, Projectile.timeLeft / 20f), 0f, 1f);

		public override void AI()
		{
			if (Projectile.localAI[1] == 0f) {
				Projectile.timeLeft = Duration(Code.Stage);
				Projectile.localAI[1] = Projectile.timeLeft + 1;
			}
			CastFlashOnce();
			Player owner = Owner;
			if (!owner.active || owner.dead) {
				Projectile.Kill();
				return;
			}
			Projectile.Center = owner.MountedCenter;
			SpellCode code = Code;
			var look = new SpellLook(code);
			look.AddLight(owner.Center, 0.5f * Fade);

			int age = (int)Age;
			if ((age - 1) % PulseTicks == 0) {
				if (Projectile.owner == Main.myPlayer)
					ApplyWorld(owner.Center, (int)(Radius / 16f) - 1);
				if (!Main.dedServ) {
					GlyphFx.Ring(owner.Bottom, Radius, code, Projectile.owner, 22);
					SoundEngine.PlaySound(SoundID.Item8 with { Volume = 0.35f, Pitch = -0.2f + 0.1f * code.Stage }, owner.Center);
				}
			}

			// Freeze: ice path under the feet while walking on water.
			if (code.Chain.Has(GlyphId.Freeze) && Projectile.owner == Main.myPlayer) {
				int budget = SpellBalance.FreezeTiles(code.Stage) * 3 - (int)Projectile.ai[2];
				if (budget > 0)
					Projectile.ai[2] += GlyphWorld.FreezeWater(owner, owner.Bottom + new Vector2(owner.velocity.X * 4f, 8f), 1, Math.Min(budget, 3));
			}

			if (!Main.dedServ)
				Particles(owner, code, look);
		}

		private void Particles(Player owner, SpellCode code, SpellLook look)
		{
			float budget = FxSafety.ParticleScale(Projectile.owner) * Fade;
			Vector2 foot = owner.Bottom;
			float r = Radius;
			// Motes riding the ground ring.
			int n = (int)(FxQuality.Particles(3 + code.Stage) * budget + Main.rand.NextFloat());
			for (int i = 0; i < n; i++) {
				FxParticles.Spawn(new FxParticle {
					Anchor = foot,
					Follow = FxParticles.FollowPlayer(owner.whoAmI),
					Squash = new Vector2(1f, Squash),
					Angle = Main.rand.NextFloat(MathHelper.TwoPi),
					AngularSpeed = 0.035f,
					Radius = r * Main.rand.NextFloat(0.85f, 1.02f),
					RadiusSpeed = 0.3f,
					Scale = Main.rand.NextFloat(0.1f, 0.18f),
					ScaleEnd = 0f,
					Color = Main.rand.NextBool(3) ? look.Accent : look.Main,
					Glow = true,
					MaxLife = 40,
					Motion = FxMotion.Orbit,
					Sprite = FxSprite.Glow,
				});
			}
			// Sparks spiralling up around the body.
			if (Main.rand.NextFloat() < FxQuality.Particles(10) / 10f * budget * 0.8f) {
				FxParticles.Spawn(new FxParticle {
					Anchor = foot,
					Follow = FxParticles.FollowPlayer(owner.whoAmI),
					Squash = new Vector2(1f, Squash),
					Velocity = new Vector2(0f, -1.4f),
					Angle = Main.rand.NextFloat(MathHelper.TwoPi),
					AngularSpeed = 0.09f,
					Radius = 22f,
					Scale = 0.35f,
					ScaleEnd = 0.05f,
					Spin = 0.1f,
					Color = look.Main,
					Glow = true,
					MaxLife = 45,
					Motion = FxMotion.Spiral,
					Sprite = FxSprite.Spark,
				});
			}
		}

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			Vector2 c = Owner.Center;
			Vector2 near = new(Math.Clamp(c.X, targetHitbox.Left, targetHitbox.Right), Math.Clamp(c.Y, targetHitbox.Top, targetHitbox.Bottom));
			return Vector2.DistanceSquared(near, c) <= Radius * Radius;
		}

		protected override float HitMarkSize => 0.8f;

		public override void DrawBehind(int index, List<int> behindNPCsAndTiles, List<int> behindNPCs, List<int> behindProjectiles, List<int> overPlayers, List<int> overWiresUI)
		{
			behindNPCs.Add(index); // ground aura: enemies always on top
		}

		public override bool PreDraw(ref Color lightColor)
		{
			if (!FxPrim.Ready)
				return false;
			Player owner = Owner;
			SpellCode code = Code;
			var look = new SpellLook(code);
			Vector2 foot = owner.Bottom;
			float r = Radius;
			float fade = Fade;
			float k = FxSafety.Intensity(Projectile.owner, owner.Center, r) * fade;
			float time = (float)Main.timeForVisualEffects / 60f;
			float progress = Math.Clamp(Age / 30f, 0f, 1f);
			var squash = new Vector2(1f, Squash);
			// Pulse: the circle swells a little on every hit tick.
			float pulse = 1f + 0.06f * MathF.Max(0f, 1f - (Age % PulseTicks) / 8f);

			FxDraw.PrimsInsideProjectileDraw(() => {
				Ground.DrawLines(foot, time, r / Ref * pulse, progress, look.Glows ? look.Body(foot, k * 0.7f) : look.AccentGlow(k * 0.55f), squash);
				Inner.DrawLines(foot, time, r / Ref, progress, look.Core(k * 0.45f), squash);
				// Rays rising from the rim.
				int rays = 8;
				for (int i = 0; i < rays; i++) {
					float a = time * 0.4f + MathHelper.TwoPi * i / rays;
					Vector2 p = foot + new Vector2(MathF.Cos(a) * r, MathF.Sin(a) * r * Squash);
					float h = (18f + 14f * MathF.Sin(time * 4f + i)) * progress * (0.7f + 0.15f * code.Stage);
					FxPrim.Beam(p, p - new Vector2(0f, h), 2.5f, look.AccentGlow(k * 0.5f));
				}
			});

			SpriteBatch sb = Main.spriteBatch;
			Ground.DrawRunes(sb, foot, time, r / Ref * pulse, progress, look.Core(k * 0.9f), squash);
			sb.Draw(FxTextures.Glow, foot - Main.screenPosition, null, look.Core(k * 0.25f), 0f, FxTextures.Glow.Size() / 2f, new Vector2(r * 2f, r * 2f * Squash) / 64f, SpriteEffects.None, 0f);
			// The chain's runes orbit the body, standing up.
			Span<GlyphId> g = stackalloc GlyphId[3];
			int n = code.Chain.Glyphs3(g);
			for (int i = 0; i < n * 2; i++) {
				float a = time * 1.6f + MathHelper.TwoPi * i / (n * 2);
				Vector2 p = owner.Center + new Vector2(MathF.Cos(a) * 30f, MathF.Sin(a) * 10f - 4f);
				float depth = MathF.Sin(a) > 0f ? 1f : 0.55f;
				sb.Draw(FxTextures.Runes, p - Main.screenPosition, FxTextures.RuneFrame(GlyphTable.Get(g[i % n]).Rune), look.Core(k * depth), 0f, new Vector2(FxTextures.RuneSize / 2f), 0.8f, SpriteEffects.None, 0f);
			}
			return false;
		}
	}
}
