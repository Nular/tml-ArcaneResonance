using System;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Content.Ritual.Arcana.GenericArcana;
using ArcaneResonance.Content.Ritual.Arcana.VeinChain;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.BasicBind
{
	/// <summary>
	/// 通用封锁 base effect: a seal mark (two turning hexagons and four runes, a few chain links behind it) flung at the cursor, 45 tiles at most, through up to 3 enemies.
	/// Each enemy it hits takes the sigil's damage once and gets <see cref="BindDebuff"/>: held still for 1.5 s, or, for a boss, slowed by a tenth for 8 s. Damage to a boss is at most 6%
	/// of its max life (<see cref="ArcanaBossCap"/>). The two colours are the core's two aspects (ai[1], ai[2] = aspect + 1, see <see cref="GenericTint"/>).
	/// Who counts: the owner's client (hits are client-authoritative; the buff is synced by vanilla). Timers run on the tick (AI); PreDraw only reads, so 60 and 240 Hz look the same.
	/// </summary>
	public sealed class BindProj : ModProjectile
	{
		public const float Speed = 16f;
		public const int Life = 45;

		private readonly ArcanaBossCap bossCap = new();

		private static readonly MagicCircle Mark = new MagicCircle()
			.Polygon(6, 14f, 1.5f, spin: 2.2f)
			.Polygon(6, 14f, 1.5f, spin: 2.2f, phase: MathHelper.Pi / 6f, alpha: 0.7f)
			.Ring(19f, 1.2f, alpha: 0.8f)
			.Runes(4, 26f, 0.8f, spin: -1.6f);

		public override string LocalizationCategory => "M4ArcanaBasicBind.Projectiles";

		public override string Texture => $"Terraria/Images/Projectile_{ProjectileID.MagicMissile}";

		public override void SetDefaults()
		{
			Projectile.width = 22;
			Projectile.height = 22;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = 3;
			Projectile.timeLeft = Life;
			Projectile.tileCollide = true;
			Projectile.ignoreWater = true;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = -1; // one hit per enemy
		}

		private int Age => Life - Projectile.timeLeft;

		public override void AI()
		{
			Projectile.rotation = Projectile.velocity.ToRotation();
			Color a = GenericTint.A(Projectile);
			Lighting.AddLight(Projectile.Center, a.ToVector3() * 0.5f);
			if (Main.dedServ)
				return;
			float n = FxQuality.Particles(2) * FxSafety.ParticleScale(Projectile.owner);
			int count = (int)n + (Main.rand.NextFloat() < n % 1f ? 1 : 0);
			for (int i = 0; i < count; i++) {
				FxParticles.Spawn(new FxParticle {
					Position = Projectile.Center - Projectile.velocity * Main.rand.NextFloat(),
					Velocity = Main.rand.NextVector2Circular(0.5f, 0.5f),
					Drag = 0.95f,
					Scale = Main.rand.NextFloat(0.16f, 0.26f),
					ScaleEnd = 0.02f,
					Color = Color.Lerp(a, GenericTint.B(Projectile), Main.rand.NextFloat()),
					Glow = true,
					MaxLife = 20,
					Motion = FxMotion.Drift,
					Sprite = Main.rand.NextBool(3) ? FxSprite.Spark : FxSprite.Glow,
					Layer = FxLayer.BehindNPCs,
					Intensity = FxSafety.Intensity(Projectile.owner, Projectile.Center, 40f),
				});
			}
		}

		public override bool? CanHitNPC(NPC target) => bossCap.Spent(target) ? false : null;

		public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
		{
			int allow = bossCap.Allow(target, int.MaxValue);
			if (allow < int.MaxValue)
				modifiers.SetMaxDamage(Math.Max(1, allow));
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			target.AddBuff(ModContent.BuffType<BindDebuff>(), BindDebuff.IsBoss(target) ? BindDebuff.BossTicks : BindDebuff.EnemyTicks);
			bossCap.Add(target, damageDone);
			if (Main.dedServ)
				return;
			// The lock closes: a ring of sparks flies out of the enemy and a short burst of the two colours.
			float k = FxSafety.Intensity(Projectile.owner, target.Center, 60f);
			FxParticles.Burst(target.Center, 24, 4f, GenericTint.A(Projectile), 0.35f, 24, glow: true, FxLayer.BehindProjectiles, k);
			int ring = FxQuality.Particles(14);
			for (int i = 0; i < ring; i++) {
				float ang = MathHelper.TwoPi * i / ring;
				FxParticles.Spawn(new FxParticle {
					Position = target.Center,
					Velocity = ang.ToRotationVector2() * 5f,
					Drag = 0.9f,
					Scale = 0.3f,
					ScaleEnd = 0.04f,
					Color = GenericTint.B(Projectile),
					Glow = true,
					MaxLife = 22,
					Motion = FxMotion.Drift,
					Sprite = FxSprite.Spark,
					Layer = FxLayer.BehindProjectiles,
					Intensity = k,
				});
			}
			Terraria.Audio.SoundEngine.PlaySound(SoundID.Item149 with { Volume = 0.6f, Pitch = -0.2f }, target.Center);
		}

		public override void OnKill(int timeLeft)
		{
			if (Main.dedServ)
				return;
			FxParticles.Burst(Projectile.Center, 16, 3f, GenericTint.B(Projectile), 0.28f, 20, glow: true, FxLayer.BehindNPCs, FxSafety.Intensity(Projectile.owner, Projectile.Center, 40f));
		}

		public override bool PreDraw(ref Color lightColor)
		{
			if (!FxPrim.Ready)
				return false;
			float time = Age / 60f;
			float grow = Math.Clamp(Age / 5f, 0f, 1f);
			Vector2 c = Projectile.Center;
			float k = FxSafety.Intensity(Projectile.owner, c, 40f);
			Color a = GenericTint.A(Projectile), b = GenericTint.B(Projectile);
			Vector2 back = -Projectile.velocity.SafeNormalize(Vector2.UnitX);

			// Glow layers sum to <= 1.0 of k: mark 0.5 + chain 0.3 + runes 0.1.
			FxDraw.BeginPrimsInProjectileDraw();
			{
				Mark.DrawLines(c, time, 1f, grow, FxColor.Glow(Color.Lerp(a, b, 0.5f), k * 0.5f), Vector2.One);
				for (int i = 0; i < 5; i++) {
					float fade = 1f - i / 5f;
					FxShapes.Ellipse(c + back * (26f + i * 11f), 5.5f - i * 0.6f, Vector2.One, 1.4f, FxColor.Glow(Color.Lerp(a, b, i / 4f), k * 0.3f * fade), phase: i * 0.7f);
				}
			}
			FxDraw.EndPrimsInProjectileDraw();

			Mark.DrawRunes(Main.spriteBatch, c, time, 1f, grow, FxColor.Glow(b, k * 0.1f), Vector2.One);
			return false;
		}
	}
}
