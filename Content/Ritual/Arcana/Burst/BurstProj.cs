using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Graphics.CameraModifiers;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.Burst
{
	/// <summary>
	/// 通用爆发 base effect: a triangle circle stands up where it was cast, charges for 0.75 s, then detonates three times
	/// (0.33 s apart), radius 16 tiles. Each detonation hits every enemy inside once; damage to a boss is capped at 6% of its
	/// max life over the whole effect (chosen-design 4.7). It does not move, so its world particles stay where they are born.
	/// Drawn behind NPCs and every projectile: lines, sprites and particles only, no filled area (chosen-design 6.3).
	/// </summary>
	public sealed class BurstProj : ModProjectile
	{
		public const float Radius = 16 * 16f;
		public const int ChargeTicks = 45;
		public const int WaveGap = 20;
		public const int Waves = 3;
		private const int HitWindow = 3;
		private const int AfterTicks = 40;
		private const float BossDamageCap = 0.06f;

		private readonly Dictionary<int, int> bossDamage = new();

		private static readonly MagicCircle Circle = new MagicCircle()
			.Ring(Radius, 3f)
			.Ticks(60, Radius - 16f, Radius - 4f, 1.5f, spin: 0.3f)
			.Runes(12, Radius - 34f, 1.2f, spin: -0.4f)
			.Polygon(3, Radius - 50f, 2.5f, spin: 0.25f)
			.Polygon(3, Radius - 50f, 2.5f, spin: 0.25f, phase: MathHelper.Pi, alpha: 0.75f)
			.Ring(130f, 2f, alpha: 0.85f)
			.Polygon(3, 120f, 2f, spin: -0.6f)
			.Ring(48f, 2.5f)
			.Polygon(3, 40f, 2f, spin: 1.2f, phase: MathHelper.Pi, alpha: 0.9f);

		public override string Texture => $"Terraria/Images/Projectile_{ProjectileID.MagicMissile}";

		public override void SetDefaults()
		{
			Projectile.width = 16;
			Projectile.height = 16;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = -1;
			Projectile.timeLeft = ChargeTicks + WaveGap * (Waves - 1) + AfterTicks;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = WaveGap - 2; // one hit per wave
			Projectile.hide = true;
		}

		private int Age => ChargeTicks + WaveGap * (Waves - 1) + AfterTicks - Projectile.timeLeft;

		private static Color Fire => AspectRegistry.Get(AspectRegistry.Fire).Color;

		private static Color Order => AspectRegistry.Get(AspectRegistry.Order).Color;

		/// <summary>Index of the wave that goes off at this age, or -1.</summary>
		private static int WaveAt(int age)
		{
			int t = age - ChargeTicks;
			return t >= 0 && t % WaveGap == 0 && t / WaveGap < Waves ? t / WaveGap : -1;
		}

		/// <summary>Ticks since the last wave went off, or -1 before the first.</summary>
		private int SinceWave
		{
			get {
				int t = Age - ChargeTicks;
				if (t < 0)
					return -1;
				return t >= WaveGap * Waves ? t - WaveGap * (Waves - 1) : t % WaveGap;
			}
		}

		private bool InHitWindow
		{
			get {
				int t = Age - ChargeTicks;
				return t >= 0 && t < WaveGap * Waves && t % WaveGap < HitWindow;
			}
		}

		public override void AI()
		{
			Projectile.velocity = Vector2.Zero;
			int age = Age;
			float charge = Math.Clamp(age / (float)ChargeTicks, 0f, 1f);
			int wave = WaveAt(age);
			int since = SinceWave;
			float flash = since >= 0 && since < 12 ? 1f - since / 12f : 0f;
			// Fire and arcane glow: a light that builds during the charge and flares on each wave.
			Lighting.AddLight(Projectile.Center, Color.Lerp(Order, Fire, 0.6f).ToVector3() * (0.4f * charge + 1.2f * flash));
			if (Main.dedServ)
				return;
			if (age < ChargeTicks)
				ChargeFx(charge);
			if (wave >= 0)
				WaveFx(wave);
		}

		private void ChargeFx(float charge)
		{
			// Motes pulled in from the rim to the centre, faster as the charge builds (about 4 per tick at High).
			float k = FxSafety.Intensity(Projectile.owner, Projectile.Center, Radius);
			float n = FxQuality.Particles(4) * FxSafety.ParticleScale(Projectile.owner) * (0.4f + 0.6f * charge);
			int count = (int)n + (Main.rand.NextFloat() < n % 1f ? 1 : 0);
			for (int i = 0; i < count; i++) {
				// Spawn on the three triangle corners' arcs, so the inflow draws the triangle.
				int corner = Main.rand.Next(3);
				float a = -MathHelper.PiOver2 + MathHelper.TwoPi * corner / 3f + Main.rand.NextFloat(-0.35f, 0.35f);
				FxParticles.Spawn(new FxParticle {
					Position = Projectile.Center + a.ToRotationVector2() * Radius * Main.rand.NextFloat(0.85f, 1.05f),
					Anchor = Projectile.Center,
					Velocity = Vector2.Zero,
					Scale = Main.rand.NextFloat(0.2f, 0.32f),
					ScaleEnd = 0.05f,
					Color = Color.Lerp(Order, Fire, Main.rand.NextFloat()),
					Glow = true,
					MaxLife = 60,
					Motion = FxMotion.Converge,
					Sprite = Main.rand.NextBool(3) ? FxSprite.Spark : FxSprite.Glow,
					Layer = FxLayer.BehindNPCs,
					Intensity = k,
				});
			}
		}

		private void WaveFx(int wave)
		{
			float k = FxSafety.Intensity(Projectile.owner, Projectile.Center, Radius);
			float scale = 1f + 0.25f * wave; // each wave a little bigger
			FxParticles.Burst(Projectile.Center, 60, 9f * scale, Color.Lerp(Fire, Color.White, 0.25f), 0.45f, 32, glow: true, FxLayer.BehindNPCs, k);
			FxParticles.Burst(Projectile.Center, 30, 5f * scale, Order, 0.35f, 28, glow: true, FxLayer.BehindNPCs, k);
			// Shards flying out of the triangle's three corners.
			for (int corner = 0; corner < 3; corner++) {
				float a = -MathHelper.PiOver2 + MathHelper.TwoPi * corner / 3f + wave * MathHelper.Pi / 3f;
				int n = FxQuality.Particles(8);
				for (int i = 0; i < n; i++) {
					FxParticles.Spawn(new FxParticle {
						Position = Projectile.Center,
						Velocity = (a + Main.rand.NextFloat(-0.12f, 0.12f)).ToRotationVector2() * Main.rand.NextFloat(8f, 14f),
						Drag = 0.9f,
						Scale = 0.4f,
						ScaleEnd = 0f,
						Rotation = a,
						Color = Fire,
						Glow = true,
						MaxLife = 26,
						Motion = FxMotion.Drift,
						Sprite = FxSprite.Spark,
						Layer = FxLayer.BehindNPCs,
						Intensity = k,
					});
				}
			}
			Terraria.Audio.SoundEngine.PlaySound(SoundID.Item14 with { Pitch = 0.1f * wave, Volume = 0.8f }, Projectile.Center);
			if (Projectile.owner == Main.myPlayer && FxSafety.ShakeScale > 0f) {
				var shake = new PunchCameraModifier(Projectile.Center, Main.rand.NextVector2Unit(), 6f * FxSafety.ShakeScale, 8f, Math.Min(12, FxSafety.MaxShakeTicks), 1200f, "ArcaneBurst");
				Main.instance.CameraModifiers.Add(shake);
			}
		}

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			if (!InHitWindow)
				return false;
			Vector2 nearest = Vector2.Clamp(Projectile.Center, targetHitbox.TopLeft(), targetHitbox.BottomRight());
			return Vector2.DistanceSquared(Projectile.Center, nearest) <= Radius * Radius;
		}

		public override bool? CanHitNPC(NPC target)
		{
			if (target.boss && bossDamage.TryGetValue(target.whoAmI, out int dealt) && dealt >= (int)(target.lifeMax * BossDamageCap))
				return false;
			return null;
		}

		public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
		{
			modifiers.HitDirectionOverride = target.Center.X >= Projectile.Center.X ? 1 : -1;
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
		}

		public override void DrawBehind(int index, List<int> behindNPCsAndTiles, List<int> behindNPCs, List<int> behindProjectiles, List<int> overPlayers, List<int> overWiresUI)
		{
			behindNPCs.Add(index);
		}

		public override bool PreDraw(ref Color lightColor)
		{
			if (!FxPrim.Ready)
				return false;
			int age = Age;
			float time = age / 60f;
			Vector2 c = Projectile.Center;
			float charge = Math.Clamp(age / (float)ChargeTicks, 0f, 1f);
			float fadeOut = Math.Clamp(Projectile.timeLeft / (float)AfterTicks, 0f, 1f);
			float k = FxSafety.Intensity(Projectile.owner, c, Radius) * fadeOut;
			// Spin speeds up while charging, then the circle holds still for the waves.
			float spinTime = age < ChargeTicks ? time * (0.5f + 2f * charge) : ChargeTicks / 60f * 2.5f;
			// Glow layers sum to <= 1.0 of k: circle 0.4 + wave rings 0.3 + corner beams 0.2 + runes 0.1.
			Color line = FxColor.Glow(Color.Lerp(Order, Fire, 0.4f + 0.4f * charge), k * 0.4f);
			int since = SinceWave;

			FxDraw.BeginPrimsInProjectileDraw();
			{
				Circle.DrawLines(c, spinTime, 1f, charge, line, Vector2.One);
				if (since >= 0) {
					// Expanding rings of the last wave (and a fainter echo inside it).
					float t = Math.Clamp(since / 18f, 0f, 1f);
					Color ring = FxColor.Glow(Color.Lerp(Fire, Color.White, 0.3f), k * 0.3f * (1f - t));
					FxShapes.Ellipse(c, Radius * (0.2f + 0.85f * t), Vector2.One, 8f * (1f - t) + 1f, ring);
					FxShapes.Ellipse(c, Radius * (0.1f + 0.6f * t), Vector2.One, 4f * (1f - t) + 1f, ring * 0.6f, phase: 0.3f);
					// Beams out of the triangle corners.
					float b = Math.Clamp(since / 12f, 0f, 1f);
					Color beam = FxColor.Glow(Fire, k * 0.2f * (1f - b));
					int wave = Math.Min(Waves - 1, (age - ChargeTicks) / WaveGap);
					for (int corner = 0; corner < 3; corner++) {
						float a = -MathHelper.PiOver2 + MathHelper.TwoPi * corner / 3f + wave * MathHelper.Pi / 3f;
						Vector2 dir = a.ToRotationVector2();
						FxPrim.Beam(c + dir * 20f, c + dir * Radius * (0.6f + 0.6f * b), 10f * (1f - b) + 2f, beam);
					}
				}
			}
			FxDraw.EndPrimsInProjectileDraw();

			SpriteBatch sb = Main.spriteBatch;
			Circle.DrawRunes(sb, c, spinTime, 1f, charge, FxColor.Glow(Color.Lerp(Order, Fire, 0.5f), k * 0.1f), Vector2.One);
			if (FxTextures.Glow != null && age < ChargeTicks) {
				// The gathering core: a small glow sprite that swells with the charge.
				sb.Draw(FxTextures.Glow, c - Main.screenPosition, null, FxColor.Glow(Color.Lerp(Order, Fire, charge), k * 0.3f * charge), 0f,
					FxTextures.Glow.Size() / 2f, 0.4f + 0.9f * charge, SpriteEffects.None, 0f);
			}
			return false;
		}
	}
}
