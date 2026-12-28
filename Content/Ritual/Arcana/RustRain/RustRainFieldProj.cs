using System;
using System.Collections.Generic;
using System.Linq;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Fx;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.RustRain
{
	/// <summary>Enemies the rust rain eats into: metal and machines (round3-plan 3.1 "金属和机械类"). Vanilla ids; other mods' machines are not listed.</summary>
	public static class RustMetal
	{
		private static readonly HashSet<int> list = new() {
			NPCID.TheDestroyer, NPCID.TheDestroyerBody, NPCID.TheDestroyerTail, NPCID.Probe,
			NPCID.Retinazer, NPCID.Spazmatism,
			NPCID.SkeletronPrime, NPCID.PrimeCannon, NPCID.PrimeSaw, NPCID.PrimeVice, NPCID.PrimeLaser,
			NPCID.ArmoredSkeleton, NPCID.ArmoredViking, NPCID.PossessedArmor, NPCID.Mimic,
			NPCID.MartianSaucerCore, NPCID.MartianWalker, NPCID.MartianDrone, NPCID.GigaZapper, NPCID.MartianEngineer,
		};

		public static bool Is(int npcType) => list.Contains(npcType);
	}

	/// <summary>
	/// 锈蚀雨 base effect (chosen-design 5.3): a field that stays where it was cast for 20 s, radius 25 tiles. Metal and machine enemies
	/// (<see cref="RustMetal"/>) inside lose 15 armour (<see cref="RustMetalGlobalNPC"/>, in the hit modifiers of whoever computes the hit).
	/// It deals no damage, so there is nothing for the 6% boss cap (chosen-design 4.7) to cap.
	/// Drawn behind NPCs and projectiles; lines, sprites and particles only (chosen-design 6.3). Timers run on the tick (<see cref="Age"/> from
	/// timeLeft), so the speed is the same at 60 and 240 Hz; the field does not move, so its particles stay where they are born.
	/// Who counts: the projectile is netImportant, so every client and the server see it and read <see cref="RustRainField.Covers"/> alike;
	/// the age is written into ai[0] once a second so a late joiner's visual starts where it is.
	/// </summary>
	public sealed class RustRainFieldProj : ModProjectile
	{
		public const int Duration = 20 * 60;
		public const float Radius = 25 * 16f;
		private const int FadeTicks = 40;
		private static readonly Vector2 Squash = new(1f, 0.24f);

		// Built at its real pixel radius and drawn at scale 1 (MagicCircle note, M1-4). A cog wheel turns inside the rim.
		private static readonly MagicCircle Rim = new MagicCircle()
			.Ring(Radius, 3f)
			.Ticks(96, Radius - 20f, Radius - 6f, 1.5f, spin: 0.02f)
			.Runes(20, Radius - 42f, 1.3f, spin: -0.05f)
			.Ring(Radius - 64f, 2f, alpha: 0.8f);

		private static readonly MagicCircle Hub = new MagicCircle()
			.Ring(190f, 2f, alpha: 0.85f)
			.Ticks(16, 150f, 190f, 2.5f, spin: 0.12f, alpha: 0.9f)
			.Polygon(8, 120f, 2f, spin: -0.1f, alpha: 0.8f)
			.Ring(62f, 2.5f)
			.Polygon(4, 46f, 2f, spin: 0.3f, alpha: 0.9f);

		public override string LocalizationCategory => "M3ArcanaRustRain.Projectiles";

		public override string Texture => $"Terraria/Images/Projectile_{ProjectileID.MagicMissile}";

		public override void SetDefaults()
		{
			Projectile.width = 16;
			Projectile.height = 16;
			Projectile.friendly = false;
			Projectile.penetrate = -1;
			Projectile.timeLeft = Duration;
			Projectile.tileCollide = false;
			Projectile.ignoreWater = true;
			Projectile.hide = true; // drawn through DrawBehind
			// A client that joins mid-fight gets the field only when the projectile is netImportant (MessageBuffer join sync).
			Projectile.netImportant = true;
		}

		private float Age => Duration - Projectile.timeLeft;

		private float Fade => Math.Clamp(MathF.Min(Age / FadeTicks, Projectile.timeLeft / (float)FadeTicks), 0f, 1f);

		private static Color Water => AspectRegistry.Get(AspectRegistry.Water).Color;

		private static Color Earth => AspectRegistry.Get(AspectRegistry.Earth).Color;

		/// <summary>Rust: the earth colour pushed toward orange, for the streaks that turn red as they fall.</summary>
		private static Color Rust => Color.Lerp(Earth, new Color(210, 110, 50), 0.6f);

		public static bool Inside(Projectile p, Vector2 worldPos)
		{
			float dx = (worldPos.X - p.Center.X) / Radius, dy = (worldPos.Y - p.Center.Y) / (Radius * 0.6f); // the rain stands a bit taller than the ground ellipse
			return dx * dx + dy * dy <= 1f;
		}

		public override void AI()
		{
			Projectile.velocity = Vector2.Zero;
			SyncAge();
			Lighting.AddLight(Projectile.Center - new Vector2(0f, 20f), Water.ToVector3() * 0.35f * Fade);
			if (Main.dedServ)
				return;
			if (Age == 1)
				CastFx();
			AmbientFx();
		}

		/// <summary>timeLeft is not in the projectile packet: the owner writes the age into ai[0] once a second, the others catch up when behind (as the withering field).</summary>
		private void SyncAge()
		{
			if (Projectile.owner == Main.myPlayer) {
				if (Age % 60 == 1) {
					Projectile.ai[0] = Age;
					Projectile.netUpdate = true;
				}
			}
			else if (Projectile.ai[0] > Age + 30)
				Projectile.timeLeft = Duration - (int)Projectile.ai[0];
		}

		private void CastFx()
		{
			float k = FxSafety.Intensity(Projectile.owner, Projectile.Center, Radius);
			Vector2 at = Projectile.Center - new Vector2(0f, 20f);
			FxParticles.Burst(at, 60, 6f, Water, 0.4f, 40, glow: true, FxLayer.BehindNPCs, k);
			FxParticles.Burst(at, 40, 4f, Rust, 0.35f, 40, glow: true, FxLayer.BehindNPCs, k);
			Terraria.Audio.SoundEngine.PlaySound(SoundID.Item29 with { Pitch = -0.6f, Volume = 0.8f }, Projectile.Center);
		}

		/// <summary>Streaks of rain fall through the field and turn from water-blue to rust on the way down; rust motes flick up where they land.</summary>
		private void AmbientFx()
		{
			float budget = FxSafety.ParticleScale(Projectile.owner) * Fade;
			float k = FxSafety.Intensity(Projectile.owner, Projectile.Center, Radius);
			float want = FxQuality.Particles(6) * budget;
			int count = (int)want + (Main.rand.NextFloat() < want % 1f ? 1 : 0);
			for (int i = 0; i < count; i++) {
				float a = Main.rand.NextFloat(MathHelper.TwoPi);
				float r = MathF.Sqrt(Main.rand.NextFloat()) * Radius * 0.95f;
				Vector2 land = Projectile.Center + new Vector2(MathF.Cos(a) * r, MathF.Sin(a) * r * Squash.Y);
				bool rusty = Main.rand.NextBool(3);
				FxParticles.Spawn(new FxParticle {
					Position = land - new Vector2(0f, 150f),
					Velocity = new Vector2(0f, Main.rand.NextFloat(5f, 6.5f)),
					Drag = 1f,
					Scale = Main.rand.NextFloat(0.14f, 0.22f),
					ScaleEnd = 0.08f,
					Color = rusty ? Rust : Color.Lerp(Water, Color.White, Main.rand.NextFloat(0.25f)),
					Glow = false,
					MaxLife = 26,
					Motion = FxMotion.Drift,
					Sprite = FxSprite.Spark,
					Layer = FxLayer.BehindNPCs,
					Intensity = k,
				});
			}
			if (Main.rand.NextFloat() < FxQuality.Particles(2) / 2f * budget) {
				float a = Main.rand.NextFloat(MathHelper.TwoPi);
				float r = MathF.Sqrt(Main.rand.NextFloat()) * Radius * 0.9f;
				FxParticles.Spawn(new FxParticle {
					Position = Projectile.Center + new Vector2(MathF.Cos(a) * r, MathF.Sin(a) * r * Squash.Y),
					Velocity = new Vector2(Main.rand.NextFloat(-0.3f, 0.3f), -Main.rand.NextFloat(0.6f, 1.4f)),
					Drag = 0.97f,
					Scale = Main.rand.NextFloat(0.16f, 0.26f),
					ScaleEnd = 0.02f,
					Color = Rust,
					Glow = true,
					MaxLife = 40 + Main.rand.Next(20),
					Motion = FxMotion.Drift,
					Sprite = FxSprite.Glow,
					Layer = FxLayer.BehindNPCs,
					Intensity = k,
				});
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
			float time = Age / 60f;
			Vector2 c = Projectile.Center;
			float k = FxSafety.Intensity(Projectile.owner, c, Radius) * Fade;
			float progress = Math.Clamp(Age / 50f, 0f, 1f);
			// Glow layers sum to <= 1.0 of k: rim 0.4 + hub 0.3 + shock 0.1 + runes 0.2.
			Color rimColor = FxColor.Glow(Color.Lerp(Water, Rust, 0.5f + 0.5f * MathF.Sin(time * 0.3f)), k * 0.4f);
			Color hubColor = FxColor.Glow(Color.Lerp(Rust, Water, 0.5f + 0.5f * MathF.Sin(time * 0.3f)), k * 0.3f);
			float shockT = Math.Clamp(Age / 36f, 0f, 1f);

			FxDraw.BeginPrimsInProjectileDraw();
			{
				Rim.DrawLines(c, time, 1f, progress, rimColor, Squash);
				Hub.DrawLines(c, time, 1f, progress, hubColor, Squash);
				if (shockT < 1f)
					FxShapes.Ellipse(c, Radius * (0.1f + 0.9f * shockT), Squash, 7f * (1f - shockT) + 1f, FxColor.Glow(Color.White, k * 0.1f * (1f - shockT)));
			}
			FxDraw.EndPrimsInProjectileDraw();

			Rim.DrawRunes(Main.spriteBatch, c, time, 1f, progress, FxColor.Glow(Color.Lerp(Water, Rust, 0.5f), k * 0.2f), Squash);
			return false;
		}
	}

	/// <summary>Active rust fields this tick (cached once per tick).</summary>
	public static class RustRainField
	{
		private static readonly List<Projectile> fields = new();
		private static uint cachedTick = uint.MaxValue;

		public static List<Projectile> Active()
		{
			if (cachedTick != Main.GameUpdateCount) {
				cachedTick = Main.GameUpdateCount;
				fields.Clear();
				int type = ModContent.ProjectileType<RustRainFieldProj>();
				foreach (Projectile p in Main.ActiveProjectiles)
					if (p.type == type)
						fields.Add(p);
			}
			return fields;
		}

		public static bool Covers(Vector2 world)
		{
			foreach (Projectile p in Active())
				if (RustRainFieldProj.Inside(p, world))
					return true;
			return false;
		}
	}

	/// <summary>
	/// Counter look on the Destroyer: rust motes circling each segment and drops sliding down it, and a rune over the head. Drawn with the NPC
	/// (no world particles on a moving boss, no trail; M1-2). The turn follows real time (Main.GlobalTimeWrappedHourly), as the withering petals do; nothing is advanced in Draw.
	/// Drawing only: the counter itself is CounterKit's (armour) and CounterKitSummons' (probes).
	/// </summary>
	public sealed class RustRainGlobalNPC : GlobalNPC
	{
		public override bool AppliesToEntity(NPC npc, bool lateInstantiation) => RustRainRite.Segments.Contains(npc.type);

		public override bool PreDraw(NPC npc, SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
		{
			if (!npc.HasBuff(ModContent.BuffType<RustRainDebuff>()) || FxTextures.Spark == null || npc.IsABestiaryIconDummy)
				return true;
			bool head = npc.type == NPCID.TheDestroyer;
			if (!head && (npc.whoAmI & 1) == 1)
				return true; // every other segment is enough
			float time = Main.GlobalTimeWrappedHourly;
			float k = FxSafety.MaxGlowOnEnemy * (head ? 0.5f : 0.3f);
			Color water = AspectRegistry.Get(AspectRegistry.Water).Color;
			Color rust = Color.Lerp(AspectRegistry.Get(AspectRegistry.Earth).Color, new Color(210, 110, 50), 0.6f);
			int flecks = FxQuality.Particles(3); // M5 E: the ring follows the effect tier (High = 3); the Destroyer carries it on about 35 segments
			for (int s = 0; s < flecks; s++) {
				float a = time * 2.2f + MathHelper.TwoPi * s / flecks + npc.whoAmI;
				Vector2 p = npc.Center + new Vector2(MathF.Cos(a) * npc.width * 0.55f, MathF.Sin(a) * npc.height * 0.4f) - screenPos;
				spriteBatch.Draw(FxTextures.Spark, p, null, FxColor.Glow(Color.Lerp(rust, water, s / (float)flecks), k), a, FxTextures.Spark.Size() / 2f, 0.45f, SpriteEffects.None, 0f);
			}
			// A drop slides down the side of the segment and fades, then starts again.
			float fall = (time * 0.9f + npc.whoAmI * 0.37f) % 1f;
			Vector2 drip = npc.Center + new Vector2(npc.width * 0.3f, -npc.height * 0.4f + npc.height * 0.9f * fall) - screenPos;
			spriteBatch.Draw(FxTextures.Spark, drip, null, FxColor.Glow(rust, k * (1f - fall)), 0f, FxTextures.Spark.Size() / 2f, 0.4f, SpriteEffects.None, 0f);
			if (head && FxTextures.Runes != null) {
				Vector2 above = new Vector2(npc.Center.X, npc.Top.Y - 22f + 3f * MathF.Sin(time * 3f)) - screenPos;
				spriteBatch.Draw(FxTextures.Runes, above, FxTextures.RuneFrame(0), FxColor.Glow(rust, k), 0f, new Vector2(FxTextures.RuneSize / 2f), 1.6f, SpriteEffects.None, 0f);
			}
			return true;
		}
	}

	/// <summary>
	/// The field's effect: 15 armour off a metal or machine enemy inside it. Applied in ModifyIncomingHit, so whichever side computes the hit
	/// (the owner's client for a player's projectile, the server otherwise) sees the same field. Several fields do not stack (Covers is a yes / no).
	/// </summary>
	public sealed class RustMetalGlobalNPC : GlobalNPC
	{
		public const int ArmorLoss = 15;

		public override bool AppliesToEntity(NPC npc, bool lateInstantiation) => RustMetal.Is(npc.type);

		public override void ModifyIncomingHit(NPC npc, ref NPC.HitModifiers modifiers)
		{
			// M3 T7 (T6 M2): the counter (CounterKit.Mark, 15 armour off every segment) and this field both cut armour. Together they must not
			// pass the counter's own cap of 15, so a segment that already carries the counter does not take the field's 15 on top.
			if (RustRainField.Covers(npc.Center) && !npc.HasBuff(ModContent.BuffType<RustRainDebuff>()))
				Common.ArmorBreak.Cut(ref modifiers, ArmorLoss);
		}
	}
}
