using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.TrueSight
{
	/// <summary>
	/// 真视之眼 base effect: a 20 s eye sigil around the caster (follows them) and, in the first 0.75 s, a sight wave that
	/// rolls out to 30 tiles and hits every enemy inside once. Bosses take at most 6% of their max life (chosen-design 4.7).
	/// Looks: an almond eye that opens, an iris with turning runes, an outer ring with an 8-point star, ticks and runes;
	/// orbiting void sparks and motes drawn into the pupil (all follow the caster, FxParticle.Follow). Lines only, no fill,
	/// drawn behind NPCs and every projectile, brightness through FxSafety.Intensity, counts through FxQuality.
	/// </summary>
	public sealed class TrueSightProj : ModProjectile
	{
		public const int Duration = 20 * 60;
		public const float WaveRadius = 30 * 16f;
		public const int WaveTicks = 45;
		private const int FadeTicks = 30;
		private const int OpenTicks = 30;
		private const float OuterRadius = 150f;
		private const float EyeHalfWidth = 96f;
		private const float EyeLid = 40f;
		private const float BossDamageCap = 0.06f;

		private readonly Dictionary<int, int> bossDamage = new();

		// Built at real pixel radii, drawn at scale 1 (MagicCircle note, M1-4).
		private static readonly MagicCircle Outer = new MagicCircle()
			.Ring(OuterRadius, 2f)
			.Ticks(60, OuterRadius - 12f, OuterRadius - 3f, 1.2f, spin: 0.05f)
			.Runes(12, OuterRadius - 26f, 1f, spin: -0.08f)
			.Star(8, 3, OuterRadius - 40f, 1.3f, spin: 0.1f, alpha: 0.8f)
			.Ring(OuterRadius - 46f, 1.5f, alpha: 0.7f)
			.Polygon(4, OuterRadius - 46f, 1.2f, spin: -0.12f, alpha: 0.6f);

		private static readonly MagicCircle Iris = new MagicCircle()
			.Ring(30f, 2f)
			.Ticks(24, 22f, 28f, 1f, spin: 0.4f)
			.Polygon(6, 18f, 1.2f, spin: -0.6f, alpha: 0.8f);

		public override string Texture => $"Terraria/Images/Projectile_{ProjectileID.MagicMissile}";

		public override void SetDefaults()
		{
			Projectile.width = 16;
			Projectile.height = 16;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = -1;
			Projectile.timeLeft = Duration;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = -1; // the wave hits each enemy once
			Projectile.hide = true;
		}

		private float Age => Duration - Projectile.timeLeft;

		private float Fade => Math.Clamp(MathF.Min(Age / FadeTicks, Projectile.timeLeft / (float)FadeTicks), 0f, 1f);

		private float Wave => WaveRadius * EaseOut(Math.Clamp(Age / WaveTicks, 0f, 1f));

		private static float EaseOut(float t) => 1f - (1f - t) * (1f - t);

		private static Color VoidC => AspectRegistry.Get(AspectRegistry.Void).Color;
		private static Color ChaosC => AspectRegistry.Get(AspectRegistry.Chaos).Color;
		private static Color Gold => AspectRegistry.Get(AspectRegistry.Order).Color;

		public override void AI()
		{
			Player owner = Main.player[Projectile.owner];
			if (!owner.active || owner.dead) {
				Projectile.Kill();
				return;
			}
			Projectile.Center = owner.Center;
			Projectile.velocity = Vector2.Zero;
			// Void / mind sight: a glowing effect (chosen-design 6.3), a soft light at the eye.
			Lighting.AddLight(owner.Center, Color.Lerp(VoidC, Gold, 0.4f).ToVector3() * 0.6f * Fade);
			if (Main.dedServ)
				return;
			if (Age == 1)
				CastFx(owner);
			AmbientFx(owner);
		}

		private void CastFx(Player owner)
		{
			float k = FxSafety.Intensity(Projectile.owner, owner.Center, WaveRadius);
			FxParticles.Burst(owner.Center, 90, 12f, Color.Lerp(VoidC, Color.White, 0.3f), 0.35f, 36, glow: true, FxLayer.BehindNPCs, k);
			FxParticles.Burst(owner.Center, 40, 7f, Gold, 0.3f, 30, glow: true, FxLayer.BehindNPCs, k);
			Terraria.Audio.SoundEngine.PlaySound(SoundID.Item8 with { Pitch = -0.4f, Volume = 0.8f }, owner.Center);
		}

		private void AmbientFx(Player owner)
		{
			float budget = FxSafety.ParticleScale(Projectile.owner) * Fade;
			float k = FxSafety.Intensity(Projectile.owner, owner.Center, OuterRadius);
			byte follow = FxParticles.FollowPlayer(Projectile.owner);
			// Sparks orbiting the outer ring (about 3 per tick at High).
			float want = FxQuality.Particles(3) * budget;
			for (int i = 0; i < (int)want + (Main.rand.NextFloat() < want % 1f ? 1 : 0); i++) {
				FxParticles.Spawn(new FxParticle {
					Anchor = owner.Center,
					Position = owner.Center,
					Angle = Main.rand.NextFloat(MathHelper.TwoPi),
					AngularSpeed = Main.rand.NextBool() ? 0.035f : -0.025f,
					Radius = OuterRadius - Main.rand.NextFloat(4f, 30f),
					RadiusSpeed = 0.15f,
					Scale = 0.28f,
					ScaleEnd = 0f,
					Color = Main.rand.NextBool(3) ? Gold : Color.Lerp(VoidC, ChaosC, Main.rand.NextFloat()),
					Glow = true,
					MaxLife = 40 + Main.rand.Next(20),
					Motion = FxMotion.Orbit,
					Sprite = Main.rand.NextBool(3) ? FxSprite.Spark : FxSprite.Glow,
					Follow = follow,
					Intensity = k,
				});
			}
			// Motes drawn from the eye's corners into the pupil.
			if (Main.rand.NextFloat() < FxQuality.Particles(2) / 2f * budget) {
				float side = Main.rand.NextBool() ? 1f : -1f;
				FxParticles.Spawn(new FxParticle {
					Anchor = owner.Center,
					Position = owner.Center + new Vector2(side * EyeHalfWidth, Main.rand.NextFloat(-8f, 8f)),
					Velocity = new Vector2(-side * 1.5f, 0f),
					Scale = 0.22f,
					ScaleEnd = 0.05f,
					Color = Color.Lerp(Gold, Color.White, 0.3f),
					Glow = true,
					MaxLife = 50,
					Motion = FxMotion.Converge,
					Sprite = FxSprite.Glow,
					Follow = follow,
					Intensity = k,
				});
			}
		}

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			if (Age > WaveTicks)
				return false;
			Vector2 nearest = Vector2.Clamp(Projectile.Center, targetHitbox.TopLeft(), targetHitbox.BottomRight());
			return Vector2.DistanceSquared(nearest, Projectile.Center) <= Wave * Wave;
		}

		public override bool? CanHitNPC(NPC target)
		{
			if (Age > WaveTicks)
				return false;
			if (target.boss && bossDamage.TryGetValue(target.whoAmI, out int dealt) && dealt >= (int)(target.lifeMax * BossDamageCap))
				return false;
			return null;
		}

		public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
		{
			modifiers.HitDirectionOverride = Math.Sign(target.Center.X - Projectile.Center.X);
			if (target.boss) {
				bossDamage.TryGetValue(target.whoAmI, out int dealt);
				modifiers.SetMaxDamage(Math.Max(1, (int)(target.lifeMax * BossDamageCap) - dealt));
			}
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			if (target.boss) {
				bossDamage.TryGetValue(target.whoAmI, out int dealt);
				bossDamage[target.whoAmI] = dealt + damageDone;
			}
			if (!Main.dedServ)
				FxParticles.Burst(target.Center, 10, 3f, Gold, 0.25f, 16, glow: true, FxLayer.BehindProjectiles, FxSafety.MaxGlowOnEnemy);
		}

		public override void DrawBehind(int index, List<int> behindNPCsAndTiles, List<int> behindNPCs, List<int> behindProjectiles, List<int> overPlayers, List<int> overWiresUI)
		{
			behindNPCs.Add(index);
		}

		public override bool PreDraw(ref Color lightColor)
		{
			if (!FxPrim.Ready)
				return false;
			float time = Age / 60f;
			Vector2 c = Projectile.Center;
			float k = FxSafety.Intensity(Projectile.owner, c, OuterRadius) * Fade;
			float progress = Math.Clamp(Age / 40f, 0f, 1f);
			float open = EaseOut(Math.Clamp(Age / OpenTicks, 0f, 1f));
			// Layers add up to <= 1.0 of k: outer 0.3 + lids 0.3 + iris 0.2 + wave 0.2.
			Color outer = FxColor.Glow(Color.Lerp(VoidC, ChaosC, 0.3f), k * 0.3f);
			Color lid = FxColor.Glow(Color.Lerp(Gold, Color.White, 0.2f), k * 0.3f);
			Color iris = FxColor.Glow(Color.Lerp(VoidC, Color.White, 0.25f), k * 0.2f);
			float waveT = Math.Clamp(Age / WaveTicks, 0f, 1f);
			Color wave = FxColor.Glow(Color.Lerp(VoidC, Gold, 0.5f), k * 0.2f * (1f - waveT) / Math.Max(Fade, 0.01f));

			FxDraw.BeginPrimsInProjectileDraw();
			{
				Outer.DrawLines(c, time, 1f, progress, outer, Vector2.One);
				// Almond eye: each lid is an arc of a circle through both corners (half width W, lid height H).
				float h = MathF.Max(3f, EyeLid * open);
				float r = (EyeHalfWidth * EyeHalfWidth + h * h) / (2f * h);
				float half = MathF.Asin(Math.Clamp(EyeHalfWidth / r, 0f, 1f));
				FxShapes.Arc(c + new Vector2(0f, r - h), r, -MathHelper.PiOver2 - half, -MathHelper.PiOver2 + half, 3f, lid);
				FxShapes.Arc(c - new Vector2(0f, r - h), r, MathHelper.PiOver2 - half, MathHelper.PiOver2 + half, 3f, lid);
				if (open > 0.5f) {
					float irisScale = (open - 0.5f) * 2f;
					Iris.DrawLines(c, time, irisScale, 1f, iris, Vector2.One);
					// Slit pupil, breathing.
					FxShapes.Ellipse(c, 13f * irisScale, new Vector2(0.3f + 0.1f * MathF.Sin(time * 2f), 1f), 2f, lid);
				}
				if (waveT < 1f) {
					FxShapes.Ellipse(c, Wave, Vector2.One, 5f * (1f - waveT) + 1f, wave);
					FxShapes.Ellipse(c, Wave * 0.9f, Vector2.One, 1.5f, wave * 0.6f);
				}
			}
			FxDraw.EndPrimsInProjectileDraw();

			SpriteBatch sb = Main.spriteBatch;
			Color rune = FxColor.Glow(Color.Lerp(VoidC, Gold, 0.3f), k * 0.15f);
			Outer.DrawRunes(sb, c, time, 1f, progress, rune, Vector2.One);
			// Runes riding the wave front.
			if (waveT < 1f && FxTextures.Runes != null) {
				int n = Math.Max(6, FxQuality.Segments(Wave) / 6);
				for (int s = 0; s < n; s++) {
					float a = MathHelper.TwoPi * s / n + time * 0.5f;
					sb.Draw(FxTextures.Runes, c + a.ToRotationVector2() * Wave - Main.screenPosition, FxTextures.RuneFrame(s), wave, a + MathHelper.PiOver2,
						new Vector2(FxTextures.RuneSize / 2f), 0.9f, SpriteEffects.None, 0f);
				}
			}
			return false;
		}
	}
}
