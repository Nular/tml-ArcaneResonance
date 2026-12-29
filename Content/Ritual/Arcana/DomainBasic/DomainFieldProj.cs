using System;
using System.Collections.Generic;
using System.IO;
using ArcaneResonance.Common;
using ArcaneResonance.Content.Glyphs;
using ArcaneResonance.Content.Ritual.Arcana.GenericArcana;
using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.DomainBasic
{
	/// <summary>
	/// One garden per bed. More sigils add time (ai[0]), while ai[1] and ai[2] hold the dye.
	/// Overlapping beds share the thorn cooldown. The world tends each bed on its own clock.
	/// </summary>
	public sealed class DomainFieldProj : ModProjectile
	{
		public const int Duration = 20 * 60;
		public const float Radius = 22 * 16f;
		public const int HitEvery = 150;
		private const int FadeTicks = 40;
		private const int PressTicks = 2 * HitEvery;
		private static readonly Vector2 Squash = new(1f, 0.26f);

		// Built at its real pixel radius and drawn at scale 1 (MagicCircle note, M1-4). The hub turns against the rim.
		private static readonly MagicCircle Rim = new MagicCircle()
			.Ring(Radius, 3f)
			.Ticks(88, Radius - 18f, Radius - 5f, 1.5f, spin: 0.03f)
			.Runes(20, Radius - 38f, 1.3f, spin: 0.06f)
			.Ring(Radius - 58f, 2f, alpha: 0.8f);

		private static readonly MagicCircle Hub = new MagicCircle()
			.Ring(150f, 2f, alpha: 0.85f)
			.Star(6, 2, 134f, 2f, spin: -0.1f)
			.Polygon(6, 90f, 2f, spin: 0.16f, alpha: 0.8f)
			.Ring(50f, 2.5f)
			.Polygon(4, 36f, 2f, spin: -0.3f, alpha: 0.9f);

		public override string LocalizationCategory => "M3ArcanaDomainBasic.Projectiles";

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
			Projectile.usesIDStaticNPCImmunity = true;
			Projectile.idStaticNPCHitCooldown = HitEvery;
			Projectile.hide = true; // drawn through DrawBehind
			// A client that joins mid-fight gets the field only when the projectile is netImportant (MessageBuffer join sync: pets and netImportant projectiles).
			Projectile.netImportant = true;
		}

		private int age;

		private float Fade => Math.Clamp(MathF.Min(age / (float)FadeTicks, Projectile.timeLeft / (float)FadeTicks), 0f, 1f);

		private Color TintA => GenericTint.A(Projectile);

		private Color TintB => GenericTint.B(Projectile);

		internal const int GrowRadius = 8;
		private const int GrowEvery = 10 * 60;

		public override void AI()
		{
			Projectile.velocity = Vector2.Zero;
			Projectile.timeLeft = Duration * (1 + (int)Projectile.ai[0]) - age;
			if (age % GrowEvery == 0) {
				GlyphWorldNet.TendGarden(Projectile.Center, GrowRadius);
				if (!Main.dedServ)
					FxParticles.Burst(Projectile.Center, 20, 3.5f, new Color(153, 241, 130), 0.3f, 35, glow: true, FxLayer.BehindNPCs,
						FxSafety.Intensity(Projectile.owner, Projectile.Center, GrowRadius * 16));
			}
			age++;
			if (Main.dedServ)
				return;
			float breath = 0.85f + 0.15f * MathF.Sin(age * 0.08f);
			Lighting.AddLight(Projectile.Center - new Vector2(0f, 16f), TintA.ToVector3() * 0.45f * Fade * breath);
			if (age == 1)
				CastFx();
			AmbientFx();
		}

		// The server sends elapsed time to late joiners. Receiving a refresh from the
		// caster must never restart the server's clock or skip a growth pulse.
		public override void SendExtraAI(BinaryWriter writer) => writer.Write(age);

		public override void ReceiveExtraAI(BinaryReader reader)
		{
			int elapsed = reader.ReadInt32();
			if (Main.netMode == NetmodeID.MultiplayerClient)
				age = elapsed;
		}

		private void CastFx()
		{
			float k = FxSafety.Intensity(Projectile.owner, Projectile.Center, Radius);
			Vector2 at = Projectile.Center - new Vector2(0f, 16f);
			FxParticles.Burst(at, 60, 6f, TintA, 0.4f, 40, glow: true, FxLayer.BehindNPCs, k);
			FxParticles.Burst(at, 40, 4f, TintB, 0.35f, 40, glow: true, FxLayer.BehindNPCs, k);
			Terraria.Audio.SoundEngine.PlaySound(SoundID.Item29 with { Pitch = -0.5f, Volume = 0.8f }, Projectile.Center);
		}

		/// <summary>Motes sink slowly onto the ground over the whole disc (the domain presses down); a few circle the hub.</summary>
		private void AmbientFx()
		{
			float budget = FxSafety.ParticleScale(Projectile.owner) * Fade;
			float k = FxSafety.Intensity(Projectile.owner, Projectile.Center, Radius);

			float sink = FxQuality.Particles(3) * budget;
			int sinkCount = (int)sink + (Main.rand.NextFloat() < sink % 1f ? 1 : 0);
			for (int i = 0; i < sinkCount; i++) {
				float a = Main.rand.NextFloat(MathHelper.TwoPi);
				float r = MathF.Sqrt(Main.rand.NextFloat()) * Radius * 0.92f;
				bool first = Main.rand.NextBool();
				Vector2 at = Projectile.Center + new Vector2(MathF.Cos(a) * r, MathF.Sin(a) * r * Squash.Y) - new Vector2(0f, Main.rand.NextFloat(30f, 90f));
				FxParticles.Spawn(new FxParticle {
					Position = at,
					Velocity = new Vector2(Main.rand.NextFloat(-0.2f, 0.2f), Main.rand.NextFloat(0.6f, 1.4f)),
					Drag = 0.99f,
					Scale = Main.rand.NextFloat(0.18f, 0.3f),
					ScaleEnd = 0.02f,
					Color = Color.Lerp(first ? TintA : TintB, Color.White, Main.rand.NextFloat(0.3f)),
					Glow = true,
					MaxLife = 50 + Main.rand.Next(30),
					Motion = FxMotion.Drift,
					Sprite = first ? FxSprite.Glow : FxSprite.Spark,
					Layer = FxLayer.BehindNPCs,
					Intensity = k,
				});
			}

			if (Main.rand.NextFloat() < FxQuality.Particles(2) / 2f * budget) {
				bool first = Main.rand.NextBool();
				FxParticles.Spawn(new FxParticle {
					Anchor = Projectile.Center - new Vector2(0f, 8f),
					Velocity = new Vector2(0f, -Main.rand.NextFloat(0.6f, 1.2f)),
					Radius = Main.rand.NextFloat(8f, 36f),
					Angle = Main.rand.NextFloat(MathHelper.TwoPi),
					AngularSpeed = Main.rand.NextFloat(0.05f, 0.09f) * (first ? 1f : -1f),
					Scale = Main.rand.NextFloat(0.2f, 0.3f),
					ScaleEnd = 0.02f,
					Color = first ? TintA : TintB,
					Glow = true,
					MaxLife = 55 + Main.rand.Next(30),
					Motion = FxMotion.Spiral,
					Sprite = FxSprite.Spark,
					Layer = FxLayer.BehindNPCs,
					Intensity = k,
				});
			}
		}

		public static bool Inside(Projectile p, Vector2 worldPos) => Vector2.DistanceSquared(p.Center, worldPos) <= Radius * Radius;

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			Vector2 nearest = Vector2.Clamp(Projectile.Center, targetHitbox.TopLeft(), targetHitbox.BottomRight());
			return Inside(Projectile, nearest);
		}

		public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
		{
			modifiers.HitDirectionOverride = 0;
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			if (!target.boss && !BossFight.Counts(target))
				target.AddBuff(ModContent.BuffType<DomainDebuff>(), HitEvery + 1);
		}

		public override void DrawBehind(int index, List<int> behindNPCsAndTiles, List<int> behindNPCs, List<int> behindProjectiles, List<int> overPlayers, List<int> overWiresUI)
		{
			behindNPCs.Add(index);
		}

		public override bool PreDraw(ref Color lightColor)
		{
			if (!FxPrim.Ready)
				return false;
			float time = age / 60f;
			Vector2 c = Projectile.Center;
			float k = FxSafety.Intensity(Projectile.owner, c, Radius) * Fade;
			float progress = Math.Clamp(age / 50f, 0f, 1f);
			float mix = 0.5f + 0.5f * MathF.Sin(time * 0.5f);
			// Glow layers sum to <= 1.0 of k: rim 0.35 + hub 0.25 + press rings 0.3 + runes 0.1.
			Color rimColor = FxColor.Glow(Color.Lerp(TintA, TintB, mix), k * 0.35f);
			Color hubColor = FxColor.Glow(Color.Lerp(TintB, TintA, mix), k * 0.25f);

			FxDraw.BeginPrimsInProjectileDraw();
			{
				Rim.DrawLines(c, time, 1f, progress, rimColor, Squash);
				Hub.DrawLines(c, time, 1f, progress, hubColor, Squash);

				// The press: a ring that closes from the rim to the heart, one after the other; each lands as a small flash of the second colour.
				for (int n = 0; n < 2; n++) {
					float t = ((age + n * PressTicks / 2f) % PressTicks) / PressTicks;
					float shrink = 1f - t;
					Color pc = FxColor.Glow(Color.Lerp(TintA, TintB, t), k * 0.15f * MathF.Sin(t * MathF.PI));
					FxShapes.Ellipse(c, Radius * (0.12f + 0.88f * shrink), Squash, 3f + 4f * t, pc);
				}
			}
			FxDraw.EndPrimsInProjectileDraw();

			SpriteBatch sb = Main.spriteBatch;
			Rim.DrawRunes(sb, c, time, 1f, progress, FxColor.Glow(Color.Lerp(TintA, TintB, 0.5f), k * 0.1f), Squash);
			return false;
		}
	}
}
