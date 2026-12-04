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

namespace ArcaneResonance.Content.Ritual.Arcana.CrystalFork
{
	/// <summary>Enemies the chime hits twice as hard: crystal-type ones (chosen-design 5.4 "对晶体类敌人加倍"). Vanilla ids; other mods' crystals are not listed.</summary>
	public static class CrystalKind
	{
		private static readonly HashSet<int> list = new() {
			NPCID.QueenSlimeBoss, NPCID.QueenSlimeMinionBlue, NPCID.QueenSlimeMinionPink, NPCID.QueenSlimeMinionPurple,
			NPCID.GraniteGolem, NPCID.GraniteFlyer,
		};

		public static bool Is(NPC npc) => list.Contains(npc.type);
	}

	/// <summary>
	/// 碎晶音叉 base effect (chosen-design 5.4): a tuning fork stands up over the caster, rings for 0.5 s, and one struck chime goes out over a radius of 30 tiles.
	/// Every enemy inside is hit once, crystal-type ones for double (<see cref="CrystalKind"/>); damage to a boss is capped at 6% of its max life
	/// (chosen-design 4.7, <see cref="ArcanaBossCap"/>). It does not move, so its world particles stay where they are born.
	/// Drawn behind NPCs and every projectile: lines, sprites and particles only, no filled area (chosen-design 6.3). Timers run on the tick
	/// (<see cref="Age"/> from timeLeft), so the speed is the same at 60 and 240 Hz.
	/// Who counts: the owner's client (hits are client-authoritative); the other clients get the projectile through the normal spawn packet and only draw it.
	/// </summary>
	public sealed class ForkChimeProj : ModProjectile
	{
		public const float Radius = 30 * 16f;
		public const int ChargeTicks = 30;
		private const int HitWindow = 3;
		private const int AfterTicks = 54;
		private const int TotalTicks = ChargeTicks + AfterTicks;
		private static readonly Vector2 Squash = new(1f, 0.32f);

		private readonly ArcanaBossCap bossCap = new();

		// A small ground circle the fork stands in: two triangles (burst form), a ring and a few runes. Built at its real pixel radius, drawn at scale 1.
		private static readonly MagicCircle Ground = new MagicCircle()
			.Ring(110f, 3f)
			.Ticks(48, 94f, 106f, 1.5f, spin: 0.2f)
			.Runes(8, 78f, 1.2f, spin: -0.3f)
			.Polygon(3, 90f, 2.5f, spin: 0.25f)
			.Polygon(3, 90f, 2.5f, spin: 0.25f, phase: MathHelper.Pi, alpha: 0.8f)
			.Ring(40f, 2f, alpha: 0.85f);

		public override string LocalizationCategory => "M3ArcanaCrystalFork.Projectiles";

		public override string Texture => $"Terraria/Images/Projectile_{ProjectileID.MagicMissile}";

		public override void SetDefaults()
		{
			Projectile.width = 16;
			Projectile.height = 16;
			Projectile.friendly = true;
			Projectile.DamageType = DamageClass.Magic;
			Projectile.penetrate = -1;
			Projectile.timeLeft = TotalTicks;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.usesLocalNPCImmunity = true;
			Projectile.localNPCHitCooldown = TotalTicks; // one hit per enemy
			Projectile.hide = true;
		}

		private int Age => TotalTicks - Projectile.timeLeft;

		private static Color Chaos => AspectRegistry.Get(AspectRegistry.Chaos).Color;

		private static Color Order => AspectRegistry.Get(AspectRegistry.Order).Color;

		private bool InHitWindow => Age >= ChargeTicks && Age < ChargeTicks + HitWindow;

		public override void AI()
		{
			Projectile.velocity = Vector2.Zero;
			int age = Age;
			float charge = Math.Clamp(age / (float)ChargeTicks, 0f, 1f);
			int since = age - ChargeTicks;
			float flash = since >= 0 && since < 14 ? 1f - since / 14f : 0f;
			Lighting.AddLight(Projectile.Center - new Vector2(0f, 60f), Color.Lerp(Chaos, Order, 0.5f).ToVector3() * (0.35f * charge + 1.3f * flash));
			if (Main.dedServ)
				return;
			if (age < ChargeTicks)
				ChargeFx(charge);
			else if (age == ChargeTicks)
				PulseFx();
		}

		private void ChargeFx(float charge)
		{
			// Motes pulled in from the circle's rim to the fork's tines, faster as the charge builds.
			float k = FxSafety.Intensity(Projectile.owner, Projectile.Center, 140f);
			float n = FxQuality.Particles(3) * FxSafety.ParticleScale(Projectile.owner) * (0.4f + 0.6f * charge);
			int count = (int)n + (Main.rand.NextFloat() < n % 1f ? 1 : 0);
			Vector2 tines = Projectile.Center - new Vector2(0f, 98f);
			for (int i = 0; i < count; i++) {
				float a = Main.rand.NextFloat(MathHelper.TwoPi);
				FxParticles.Spawn(new FxParticle {
					Position = Projectile.Center + new Vector2(MathF.Cos(a) * 100f, MathF.Sin(a) * 100f * Squash.Y),
					Anchor = tines,
					Velocity = Vector2.Zero,
					Scale = Main.rand.NextFloat(0.2f, 0.3f),
					ScaleEnd = 0.05f,
					Color = Color.Lerp(Chaos, Order, Main.rand.NextFloat()),
					Glow = true,
					MaxLife = 40,
					Motion = FxMotion.Converge,
					Sprite = Main.rand.NextBool(3) ? FxSprite.Spark : FxSprite.Glow,
					Layer = FxLayer.BehindNPCs,
					Intensity = k,
				});
			}
		}

		private void PulseFx()
		{
			float k = FxSafety.Intensity(Projectile.owner, Projectile.Center, Radius);
			Vector2 c = Projectile.Center - new Vector2(0f, 40f);
			FxParticles.Burst(c, 70, 10f, Color.Lerp(Chaos, Color.White, 0.3f), 0.45f, 34, glow: true, FxLayer.BehindNPCs, k);
			FxParticles.Burst(c, 40, 6f, Order, 0.35f, 30, glow: true, FxLayer.BehindNPCs, k);
			// Shards thrown out along the ground, as a ring.
			int n = FxQuality.Particles(36);
			for (int i = 0; i < n; i++) {
				float a = MathHelper.TwoPi * i / Math.Max(1, n);
				bool gold = (i & 1) == 0;
				FxParticles.Spawn(new FxParticle {
					Position = Projectile.Center,
					Velocity = new Vector2(MathF.Cos(a) * 20f, MathF.Sin(a) * 20f * Squash.Y),
					Drag = 0.94f,
					Scale = 0.45f,
					ScaleEnd = 0f,
					Rotation = a,
					Color = gold ? Order : Chaos,
					Glow = true,
					MaxLife = 30,
					Motion = FxMotion.Drift,
					Sprite = FxSprite.Spark,
					Layer = FxLayer.BehindNPCs,
					Intensity = k,
				});
			}
			Terraria.Audio.SoundEngine.PlaySound(SoundID.Item27 with { Volume = 0.9f, Pitch = -0.2f }, Projectile.Center);
			Terraria.Audio.SoundEngine.PlaySound(SoundID.Item29 with { Volume = 0.8f, Pitch = 0.5f }, Projectile.Center);
			if (Projectile.owner == Main.myPlayer && FxSafety.ShakeScale > 0f) {
				var shake = new PunchCameraModifier(Projectile.Center, Main.rand.NextVector2Unit(), 7f * FxSafety.ShakeScale, 9f, Math.Min(14, FxSafety.MaxShakeTicks), 1400f, "ArcaneFork");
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
			if (bossCap.Spent(target))
				return false;
			return null;
		}

		public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
		{
			modifiers.HitDirectionOverride = target.Center.X >= Projectile.Center.X ? 1 : -1;
			if (CrystalKind.Is(target))
				modifiers.FinalDamage *= 2f;
			int allow = bossCap.Allow(target, int.MaxValue);
			if (allow < int.MaxValue)
				modifiers.SetMaxDamage(Math.Max(1, allow));
		}

		public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
		{
			bossCap.Add(target, damageDone);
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
			int since = age - ChargeTicks;
			// Glow layers sum to <= 1.0 of k: ground circle 0.3 + fork 0.3 + rings 0.3 + runes 0.1.
			Color circle = FxColor.Glow(Color.Lerp(Chaos, Order, 0.3f + 0.5f * charge), k * 0.3f);

			FxDraw.BeginPrimsInProjectileDraw();
			{
				Ground.DrawLines(c, time * (0.5f + 2f * charge), 1f, charge, circle, Squash);

				// The fork: handle, a small U, two tines. After the strike the tines tremble, then settle.
				float tremble = since < 0 ? 0.6f * charge : 3.5f * MathF.Exp(-since / 12f) * MathF.Sin(age * 1.9f);
				Vector2 h0 = c - new Vector2(0f, 24f), h1 = c - new Vector2(0f, 70f);
				Vector2 l0 = h1 + new Vector2(-9f, 0f), r0 = h1 + new Vector2(9f, 0f);
				Vector2 lTip = l0 + new Vector2(-tremble, -54f), rTip = r0 + new Vector2(tremble, -54f);
				float rise = since < 0 ? charge : 1f;
				Color forkA = FxColor.Glow(Color.Lerp(Chaos, Color.White, 0.35f), k * 0.3f * rise);
				Color forkB = FxColor.Glow(Order, k * 0.3f * rise);
				FxPrim.Line(h0, h1, 3.5f, forkA * 0.6f, forkA);
				FxPrim.Line(l0, h1, 3f, forkA, forkA);
				FxPrim.Line(h1, r0, 3f, forkA, forkA);
				FxPrim.Line(l0, lTip, 3f, forkB, forkB * 0.6f);
				FxPrim.Line(r0, rTip, 3f, forkB, forkB * 0.6f);

				if (since >= 0) {
					// Three rings go out of the strike, one after the other, flat on the ground.
					for (int ring = 0; ring < 3; ring++) {
						float t = Math.Clamp((since - ring * 5) / 26f, 0f, 1f);
						if (t <= 0f || t >= 1f)
							continue;
						Color rc = FxColor.Glow(Color.Lerp(ring == 1 ? Order : Chaos, Color.White, 0.3f), k * 0.1f * (1f - t));
						FxShapes.Ellipse(c, Radius * t, Squash, 8f * (1f - t) + 1f, rc);
					}
				}
			}
			FxDraw.EndPrimsInProjectileDraw();

			SpriteBatch sb = Main.spriteBatch;
			Ground.DrawRunes(sb, c, time, 1f, charge, FxColor.Glow(Color.Lerp(Chaos, Order, 0.5f), k * 0.1f), Squash);
			if (FxTextures.Glow != null && since < 12) {
				// Tine tips: two small suns that swell with the charge and flash at the strike.
				float s = 0.25f + 0.35f * charge + (since >= 0 ? 0.5f * (1f - since / 12f) : 0f);
				Color tip = FxColor.Glow(Color.Lerp(Chaos, Color.White, 0.5f), k * 0.3f);
				foreach (float side in new[] { -1f, 1f })
					sb.Draw(FxTextures.Glow, c - new Vector2(-side * 9f, 124f) - Main.screenPosition, null, tip, 0f, FxTextures.Glow.Size() / 2f, s, SpriteEffects.None, 0f);
			}
			return false;
		}
	}
}
