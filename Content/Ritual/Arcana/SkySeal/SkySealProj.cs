using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Content.Ritual.Arcana.VeinChain;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.Graphics.CameraModifiers;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.SkySeal
{
	/// <summary>
	/// 天穹封印 base effect (chosen-design 5.3: "天降封印光柱，大范围伤害，10 秒内敌弹压慢 15%"). A hexagon seal stands up at the cursor (within 40 tiles),
	/// charges for 0.67 s, and a column of light falls into it: one strike on every enemy inside, radius 14 tiles, damage to a boss at most 6% of its max life
	/// (<see cref="ArcanaBossCap"/>). For the next 10 s every hostile projectile an enemy fires within 40 tiles of the seal leaves 15% slower
	/// (<see cref="SealSlowGlobal"/>, decided on the server / single player in OnSpawn, so every side sees the same shot). It does not move; its world
	/// particles stay where they are born. Timers run in AI (ticks); PreDraw only reads.
	/// </summary>
	public sealed class SkySealProj : ModProjectile
	{
		public const float Radius = 14 * 16f;
		public const int ChargeTicks = 40;
		public const int AfterTicks = 50;
		private const int HitWindow = 3;
		public const int SlowSeconds = 10;
		public const float SlowFactor = 0.85f;
		public const float SlowRadius = 40 * 16f;
		public const float ColumnHeight = 46 * 16f;

		private readonly ArcanaBossCap bossCap = new();

		private static readonly MagicCircle Seal = new MagicCircle()
			.Ring(Radius, 3f)
			.Ticks(48, Radius - 14f, Radius - 3f, 1.5f, spin: 0.2f)
			.Runes(12, Radius - 30f, 1.2f, spin: -0.3f)
			.Polygon(6, Radius - 46f, 2.5f, spin: 0.2f)
			.Polygon(6, Radius - 46f, 2.5f, spin: 0.2f, phase: MathHelper.Pi / 6f, alpha: 0.75f)
			.Ring(70f, 2f, alpha: 0.85f)
			.Polygon(6, 52f, 2f, spin: -0.5f);

		public override string LocalizationCategory => "M4ArcanaSkySeal.Projectiles";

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
			Projectile.localNPCHitCooldown = ChargeTicks + AfterTicks; // one strike
			Projectile.hide = true;
		}

		private int Age => ChargeTicks + AfterTicks - Projectile.timeLeft;

		private static Color Void => AspectRegistry.Get(AspectRegistry.Void).Color;

		private static Color Order => AspectRegistry.Get(AspectRegistry.Order).Color;

		private bool InHitWindow => Age >= ChargeTicks && Age < ChargeTicks + HitWindow;

		public override void AI()
		{
			Projectile.velocity = Vector2.Zero;
			int age = Age;
			float charge = Math.Clamp(age / (float)ChargeTicks, 0f, 1f);
			int since = age - ChargeTicks;
			float flash = since >= 0 && since < 14 ? 1f - since / 14f : 0f;
			Lighting.AddLight(Projectile.Center, Color.Lerp(Void, Color.White, 0.5f).ToVector3() * (0.35f * charge + 1.3f * flash));
			// Server / single player, first AI call (a flag in localAI[0], not an age test: the first call may see age 0 or 1): the slow zone (the one decision that changes what an enemy fires).
			if (Projectile.localAI[0] == 0f && Main.netMode != NetmodeID.MultiplayerClient) {
				Projectile.localAI[0] = 1f;
				SealSlowGlobal.Add(Projectile.Center, SlowRadius, (uint)(SlowSeconds * 60));
			}
			if (Main.dedServ)
				return;
			if (age < ChargeTicks)
				ChargeFx(charge);
			if (since == 0)
				StrikeFx();
		}

		private void ChargeFx(float charge)
		{
			// Motes rise out of the hexagon's corners toward the sky, thicker as the charge builds (about 3 per tick at High).
			float k = FxSafety.Intensity(Projectile.owner, Projectile.Center, Radius);
			float n = FxQuality.Particles(3) * FxSafety.ParticleScale(Projectile.owner) * (0.4f + 0.6f * charge);
			int count = (int)n + (Main.rand.NextFloat() < n % 1f ? 1 : 0);
			for (int i = 0; i < count; i++) {
				int corner = Main.rand.Next(6);
				float a = -MathHelper.PiOver2 + MathHelper.TwoPi * corner / 6f + Main.rand.NextFloat(-0.2f, 0.2f);
				FxParticles.Spawn(new FxParticle {
					Position = Projectile.Center + a.ToRotationVector2() * (Radius - 46f) * Main.rand.NextFloat(0.9f, 1.1f),
					Velocity = new Vector2(Main.rand.NextFloat(-0.3f, 0.3f), -Main.rand.NextFloat(1.2f, 2.6f)),
					Scale = Main.rand.NextFloat(0.2f, 0.34f),
					ScaleEnd = 0.04f,
					Color = Color.Lerp(Void, Order, Main.rand.NextFloat()),
					Glow = true,
					MaxLife = 55,
					Motion = FxMotion.Drift,
					Sprite = Main.rand.NextBool(3) ? FxSprite.Spark : FxSprite.Glow,
					Layer = FxLayer.BehindNPCs,
					Intensity = k,
				});
			}
		}

		private void StrikeFx()
		{
			float k = FxSafety.Intensity(Projectile.owner, Projectile.Center, Radius);
			FxParticles.Burst(Projectile.Center, 70, 10f, Color.Lerp(Void, Color.White, 0.4f), 0.5f, 34, glow: true, FxLayer.BehindNPCs, k);
			FxParticles.Burst(Projectile.Center, 36, 5f, Order, 0.38f, 30, glow: true, FxLayer.BehindNPCs, k);
			Terraria.Audio.SoundEngine.PlaySound(SoundID.Item122 with { Volume = 0.9f }, Projectile.Center);
			if (Projectile.owner == Main.myPlayer && FxSafety.ShakeScale > 0f) {
				var shake = new PunchCameraModifier(Projectile.Center, Vector2.UnitY, 7f * FxSafety.ShakeScale, 9f, Math.Min(14, FxSafety.MaxShakeTicks), 1400f, "ArcaneSkySeal");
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
			float spinTime = age < ChargeTicks ? age / 60f * (0.4f + 1.6f * charge) : ChargeTicks / 60f * 1.2f;
			// Glow layers sum to <= 1.0 of k: seal lines 0.4 + the column 0.35 + rings 0.15 + runes 0.1.
			Color line = FxColor.Glow(Color.Lerp(Void, Order, 0.3f + 0.5f * charge), k * 0.4f);
			int since = age - ChargeTicks;

			FxDraw.BeginPrimsInProjectileDraw();
			{
				Seal.DrawLines(c, spinTime, 1f, charge, line, Vector2.One);
				if (since >= 0) {
					// The column: wide at the strike, thinning as it fades; a hot core inside the broad one.
					float t = Math.Clamp(since / 26f, 0f, 1f);
					float width = (1f - t) * 70f + 8f;
					Vector2 top = c + new Vector2(0f, -ColumnHeight);
					FxPrim.Beam(top, c, width, FxColor.Glow(Color.Lerp(Void, Color.White, 0.2f), k * 0.35f));
					FxPrim.Beam(top, c, width * 0.4f, FxColor.Glow(Color.White, k * 0.2f));
					// Expanding rings.
					Color ring = FxColor.Glow(Color.Lerp(Order, Color.White, 0.4f), k * 0.15f * (1f - t));
					FxShapes.Ellipse(c, Radius * (0.2f + 0.85f * t), Vector2.One, 6f * (1f - t) + 1f, ring);
					FxShapes.Ellipse(c, Radius * (0.1f + 0.6f * t), Vector2.One, 3f * (1f - t) + 1f, ring * 0.6f, phase: 0.3f);
				}
				else if (age > ChargeTicks / 2) {
					// A thin line of light already hangs over the seal before it falls.
					float m = (age - ChargeTicks / 2) / (ChargeTicks / 2f);
					FxPrim.Beam(c + new Vector2(0f, -ColumnHeight * m), c, 3f, FxColor.Glow(Color.White, k * 0.2f * m));
				}
			}
			FxDraw.EndPrimsInProjectileDraw();

			Seal.DrawRunes(Main.spriteBatch, c, spinTime, 1f, charge, FxColor.Glow(Color.Lerp(Void, Order, 0.5f), k * 0.1f), Vector2.One);
			if (FxTextures.Glow != null && age < ChargeTicks) {
				Main.spriteBatch.Draw(FxTextures.Glow, c - Main.screenPosition, null, FxColor.Glow(Color.Lerp(Void, Color.White, charge), k * 0.3f * charge), 0f,
					FxTextures.Glow.Size() / 2f, 0.4f + 1.0f * charge, SpriteEffects.None, 0f);
			}
			return false;
		}
	}

	/// <summary>
	/// The seal's second half (server / single player): while a seal zone is on, a hostile projectile fired by an NPC inside it is slowed to <see cref="SkySealProj.SlowFactor"/>.
	/// Decided in OnSpawn before the spawn is sent, like the counter kit's projectile rules, so clients get the slower projectile and no side recomputes it.
	/// The Moon Lord's death ray is left out (its velocity is only a direction; the ray's own counter is the sigil's counter) and so is anything slower than 2 px per tick.
	/// shortcut: zones are a plain list, checked on every hostile spawn; a few at a time (one per sigil, 10 s), so no spatial index. Upgrade if sigils ever number in the dozens.
	/// </summary>
	public sealed class SealSlowGlobal : GlobalProjectile
	{
		private sealed record Zone(Vector2 Center, float Radius, uint End);

		private static readonly List<Zone> zones = new();

		/// <summary>Server / single player. A zone that lasts <paramref name="ticks"/> from now.</summary>
		public static void Add(Vector2 center, float radius, uint ticks)
		{
			zones.RemoveAll(z => Main.GameUpdateCount >= z.End);
			zones.Add(new Zone(center, radius, Main.GameUpdateCount + ticks));
		}

		internal static void Clear() => zones.Clear();

		public override void OnSpawn(Projectile projectile, IEntitySource source)
		{
			if (zones.Count == 0 || Main.netMode == NetmodeID.MultiplayerClient || !projectile.hostile || projectile.damage <= 0
				|| projectile.type == SkySealRite.DeathRay || source is not EntitySource_Parent { Entity: NPC })
				return;
			if (projectile.velocity.LengthSquared() < 4f)
				return;
			foreach (Zone z in zones) {
				if (Main.GameUpdateCount < z.End && Vector2.DistanceSquared(projectile.Center, z.Center) <= z.Radius * z.Radius) {
					projectile.velocity *= SkySealProj.SlowFactor;
					return;
				}
			}
		}
	}

	public sealed class SealSlowSystem : ModSystem
	{
		public override void ClearWorld() => SealSlowGlobal.Clear();

		public override void Unload() => SealSlowGlobal.Clear();
	}
}
