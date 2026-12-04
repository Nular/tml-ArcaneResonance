using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Content.Ritual.Arcana.VeinChain;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Graphics.CameraModifiers;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.PillarResonance
{
	/// <summary>
	/// 四柱共振 base effect (chosen-design 5.1: "对应魔素的大爆发"): a square circle in the colours of the pillar's two aspects stands up at the cursor, charges for 0.5 s,
	/// and bursts once, radius 12 tiles. One hit on every enemy inside; damage to a boss at most 6% of its max life (<see cref="ArcanaBossCap"/>). ai[0] = the row of
	/// <see cref="PillarResonanceRite.Rows"/> (picks the colours). It does not move, so its world particles stay where they are born. Timers run in AI; PreDraw only reads.
	/// </summary>
	public sealed class PillarBurstProj : ModProjectile
	{
		public const float Radius = 12 * 16f;
		public const int ChargeTicks = 30;
		public const int AfterTicks = 36;
		private const int HitWindow = 3;

		private readonly ArcanaBossCap bossCap = new();

		private static readonly MagicCircle Circle = new MagicCircle()
			.Ring(Radius, 3f)
			.Ticks(40, Radius - 14f, Radius - 3f, 1.5f, spin: 0.25f)
			.Runes(8, Radius - 30f, 1.2f, spin: -0.4f)
			.Polygon(4, Radius - 42f, 2.5f, spin: 0.3f)
			.Polygon(4, Radius - 42f, 2.5f, spin: 0.3f, phase: MathHelper.PiOver4, alpha: 0.75f)
			.Ring(56f, 2f, alpha: 0.85f);

		public override string LocalizationCategory => "M4ArcanaPillarResonance.Projectiles";

		public override string Texture => $"Terraria/Images/Projectile_{ProjectileID.MagicMissile}";

		public override void SetDefaults()
		{
			Projectile.width = 16;
			Projectile.height = 16;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = -1;
			Projectile.timeLeft = ChargeTicks + AfterTicks;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = ChargeTicks + AfterTicks; // one hit
			Projectile.hide = true;
		}

		private int Age => ChargeTicks + AfterTicks - Projectile.timeLeft;

		private PillarRow Row => PillarResonanceRite.Rows[Math.Clamp((int)Projectile.ai[0], 0, PillarResonanceRite.Rows.Length - 1)];

		private Color ColorA => AspectRegistry.Get(Row.AspectA).Color;

		private Color ColorB => AspectRegistry.Get(Row.AspectB).Color;

		private bool InHitWindow => Age >= ChargeTicks && Age < ChargeTicks + HitWindow;

		public override void AI()
		{
			Projectile.velocity = Vector2.Zero;
			int age = Age;
			float charge = Math.Clamp(age / (float)ChargeTicks, 0f, 1f);
			int since = age - ChargeTicks;
			float flash = since >= 0 && since < 12 ? 1f - since / 12f : 0f;
			Lighting.AddLight(Projectile.Center, Color.Lerp(ColorA, ColorB, 0.5f).ToVector3() * (0.35f * charge + 1.2f * flash));
			if (Main.dedServ)
				return;
			if (age < ChargeTicks)
				ChargeFx(charge);
			if (since == 0)
				BurstFx();
		}

		private void ChargeFx(float charge)
		{
			// Motes pulled in from the four corners of the square, faster as the charge builds (about 3 per tick at High).
			float k = FxSafety.Intensity(Projectile.owner, Projectile.Center, Radius);
			float n = FxQuality.Particles(3) * FxSafety.ParticleScale(Projectile.owner) * (0.4f + 0.6f * charge);
			int count = (int)n + (Main.rand.NextFloat() < n % 1f ? 1 : 0);
			for (int i = 0; i < count; i++) {
				float a = MathHelper.PiOver4 + MathHelper.PiOver2 * Main.rand.Next(4) + Main.rand.NextFloat(-0.3f, 0.3f);
				FxParticles.Spawn(new FxParticle {
					Position = Projectile.Center + a.ToRotationVector2() * Radius * Main.rand.NextFloat(0.8f, 1.05f),
					Anchor = Projectile.Center,
					Velocity = Vector2.Zero,
					Scale = Main.rand.NextFloat(0.2f, 0.32f),
					ScaleEnd = 0.05f,
					Color = Color.Lerp(ColorA, ColorB, Main.rand.NextFloat()),
					Glow = true,
					MaxLife = 45,
					Motion = FxMotion.Converge,
					Sprite = Main.rand.NextBool(3) ? FxSprite.Spark : FxSprite.Glow,
					Layer = FxLayer.BehindNPCs,
					Intensity = k,
				});
			}
		}

		private void BurstFx()
		{
			float k = FxSafety.Intensity(Projectile.owner, Projectile.Center, Radius);
			FxParticles.Burst(Projectile.Center, 60, 9f, Color.Lerp(ColorA, Color.White, 0.3f), 0.45f, 32, glow: true, FxLayer.BehindNPCs, k);
			FxParticles.Burst(Projectile.Center, 30, 5f, ColorB, 0.35f, 28, glow: true, FxLayer.BehindNPCs, k);
			Terraria.Audio.SoundEngine.PlaySound(SoundID.Item14 with { Volume = 0.8f, Pitch = 0.2f }, Projectile.Center);
			if (Projectile.owner == Main.myPlayer && FxSafety.ShakeScale > 0f) {
				var shake = new PunchCameraModifier(Projectile.Center, Main.rand.NextVector2Unit(), 5f * FxSafety.ShakeScale, 8f, Math.Min(10, FxSafety.MaxShakeTicks), 1200f, "ArcanePillarBurst");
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

		public override bool? CanHitNPC(NPC target) => bossCap.Spent(target) ? false : null;

		public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
		{
			modifiers.HitDirectionOverride = target.Center.X >= Projectile.Center.X ? 1 : -1;
			int allow = bossCap.Allow(target, int.MaxValue);
			if (allow < int.MaxValue)
				modifiers.SetMaxDamage(Math.Max(1, allow));
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone) => bossCap.Add(target, damageDone);

		public override void DrawBehind(int index, List<int> behindNPCsAndTiles, List<int> behindNPCs, List<int> behindProjectiles, List<int> overPlayers, List<int> overWiresUI) =>
			behindNPCs.Add(index);

		public override bool PreDraw(ref Color lightColor)
		{
			if (!FxPrim.Ready)
				return false;
			int age = Age;
			Vector2 c = Projectile.Center;
			float charge = Math.Clamp(age / (float)ChargeTicks, 0f, 1f);
			float fadeOut = Math.Clamp(Projectile.timeLeft / (float)AfterTicks, 0f, 1f);
			float k = FxSafety.Intensity(Projectile.owner, c, Radius) * fadeOut;
			float spinTime = age < ChargeTicks ? age / 60f * (0.5f + 2f * charge) : ChargeTicks / 60f * 1.5f;
			Color line = FxColor.Glow(Color.Lerp(ColorA, ColorB, 0.4f + 0.4f * charge), k * 0.45f);
			int since = age - ChargeTicks;

			FxDraw.BeginPrimsInProjectileDraw();
			{
				Circle.DrawLines(c, spinTime, 1f, charge, line, Vector2.One);
				if (since >= 0) {
					float t = Math.Clamp(since / 18f, 0f, 1f);
					Color ring = FxColor.Glow(Color.Lerp(ColorA, Color.White, 0.3f), k * 0.35f * (1f - t));
					FxShapes.Ellipse(c, Radius * (0.2f + 0.85f * t), Vector2.One, 7f * (1f - t) + 1f, ring);
					FxShapes.Ellipse(c, Radius * (0.1f + 0.6f * t), Vector2.One, 3f * (1f - t) + 1f, ring * 0.6f, phase: 0.3f);
					// Beams out of the square's four corners.
					Color beam = FxColor.Glow(ColorB, k * 0.2f * (1f - t));
					for (int corner = 0; corner < 4; corner++) {
						Vector2 dir = (MathHelper.PiOver4 + MathHelper.PiOver2 * corner).ToRotationVector2();
						FxPrim.Beam(c + dir * 18f, c + dir * Radius * (0.5f + 0.6f * t), 9f * (1f - t) + 2f, beam);
					}
				}
			}
			FxDraw.EndPrimsInProjectileDraw();

			Circle.DrawRunes(Main.spriteBatch, c, spinTime, 1f, charge, FxColor.Glow(Color.Lerp(ColorA, ColorB, 0.5f), k * 0.1f), Vector2.One);
			if (FxTextures.Glow != null && age < ChargeTicks) {
				Main.spriteBatch.Draw(FxTextures.Glow, c - Main.screenPosition, null, FxColor.Glow(Color.Lerp(ColorA, ColorB, charge), k * 0.3f * charge), 0f,
					FxTextures.Glow.Size() / 2f, 0.4f + 0.8f * charge, SpriteEffects.None, 0f);
			}
			return false;
		}
	}
}
