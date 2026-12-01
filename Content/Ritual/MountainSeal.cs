using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Common.Research;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual
{
	/// <summary>重山印 counter on King Slime (chosen-design 5.3). Applied by the server only (SigilSystem); vanilla syncs NPC buffs.</summary>
	public sealed class MountainPressDebuff : ModBuff
	{
		public override void SetStaticDefaults()
		{
			Main.debuff[Type] = true;
			Main.buffNoSave[Type] = true;
		}
	}

	/// <summary>
	/// What the counter does, checked against the 1.4.4.9 King Slime AI (aiStyle 15, decompiled NPC.AI):
	///   jumps: on the ground, when ai[0] reaches 0 the AI sets velocity.Y to -8 / -6 / -13 once, on every side
	///   (not netMode-gated). Jump height goes with v^2, so -40% height = velocity.Y x sqrt(0.6) = x0.775, applied once
	///   on the tick it leaves the ground (never per tick).
	///   teleport: ai[1] == 5 is the 60-tick shrink before the server moves it (ai[0] counts 0..60). From ai[0] 30 on,
	///   PreAI returns false for 60 extra ticks, so the windup is 1 s longer; vanilla AI and its ai[] are untouched, it only runs later.
	/// Visual: three earth runes pressing down on its head, drawn with the NPC (no world particles, no trail; M1-2).
	/// </summary>
	public sealed class KingSlimeCounterGlobalNPC : GlobalNPC
	{
		public const float JumpScale = 0.775f;
		public const int ExtraWindupTicks = 60;
		private const float HoldFromTick = 30f;

		public override bool InstancePerEntity => true;

		public override bool AppliesToEntity(NPC npc, bool lateInstantiation) => npc.type == NPCID.KingSlime;

		private bool wasGrounded;
		private int holdTicks;

		private static int Buff => ModContent.BuffType<MountainPressDebuff>();

		public override bool PreAI(NPC npc)
		{
			wasGrounded = npc.velocity.Y == 0f;
			if (npc.ai[1] != 5f) {
				holdTicks = 0;
				return true;
			}
			if (npc.HasBuff(Buff) && npc.ai[0] >= HoldFromTick && holdTicks < ExtraWindupTicks) {
				holdTicks++;
				npc.velocity.X *= 0.8f; // the ground friction the skipped AI would have applied
				return false;
			}
			return true;
		}

		public override void PostAI(NPC npc)
		{
			if (wasGrounded && npc.velocity.Y < -3f && npc.HasBuff(Buff))
				npc.velocity.Y *= JumpScale;
		}

		public override bool PreDraw(NPC npc, SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
		{
			if (!npc.HasBuff(Buff) || FxTextures.Runes == null)
				return true;
			float time = Main.GlobalTimeWrappedHourly;
			float k = FxSafety.MaxGlowOnEnemy * 0.5f;
			Color earth = AspectRegistry.Get(AspectRegistry.Earth).Color;
			Color water = AspectRegistry.Get(AspectRegistry.Water).Color;
			bool held = holdTicks > 0 && holdTicks < ExtraWindupTicks;
			for (int s = 0; s < 3; s++) {
				// Runes bob down onto the crown; while the teleport is held they press flat and flash water-blue.
				float bob = held ? 0f : 6f * MathF.Sin(time * 4f + s * 2.1f);
				Vector2 p = new Vector2(npc.Center.X + (s - 1) * npc.width * 0.3f, npc.Top.Y - 14f + bob) - screenPos;
				Color c = FxColor.Glow(held ? water : Color.Lerp(earth, Color.White, 0.25f), k * (held ? 1f : 0.8f));
				spriteBatch.Draw(FxTextures.Runes, p, FxTextures.RuneFrame(5 + s), c, 0f, new Vector2(FxTextures.RuneSize / 2f), 1.1f, SpriteEffects.None, 0f);
			}
			return true;
		}
	}

	/// <summary>
	/// 重山印 sigil. Base effect = a 10 s "heavy mountain" domain at the caster's feet (<see cref="MountainSealProj"/>).
	/// Use rules, codex record and save live in <see cref="SigilItemBase"/>.
	/// </summary>
	public sealed class MountainSealSigil : SigilItemBase
	{
		/// <summary>The sigil the debugger hands out: Water·Earth core, domain form.</summary>
		public static SigilData Perfect => new(new CrystalData(AspectRegistry.Water, AspectRegistry.Earth, 80, 3), RiteForm.Domain, false);

		protected override string ArcanumId => ResearchIds.ArcanumMountainSeal;

		public override void SetDefaults()
		{
			base.SetDefaults();
			Item.damage = 36;
			Item.knockBack = 2f;
			Item.shoot = ModContent.ProjectileType<MountainSealProj>();
			Item.UseSound = SoundID.Item70;
		}

		protected override void SpawnBase(Player player, EntitySource_ItemUse_WithAmmo source, int type, int damage, float knockback) =>
			Projectile.NewProjectile(source, player.Bottom - new Vector2(0f, 4f), Vector2.Zero, type, damage, knockback, player.whoAmI);
	}

	/// <summary>
	/// 重山印 base effect (chosen-design 5.3): a 25-tile domain that stays where it was cast for 10 s.
	///   enemies inside (not bosses, not flying) fall with double gravity (<see cref="DomainGlobalNPC"/>, every side the same);
	///   the cast slams everything inside once; then an enemy that lands hard inside takes the hit again (30-tick local immunity);
	///   damage to a boss is capped at 6% of its max life (chosen-design 4.7).
	/// Drawn behind NPCs and every projectile; lines only, no filled area, so enemies and shots stay readable (chosen-design 6.3).
	/// </summary>
	public sealed class MountainSealProj : ModProjectile
	{
		public const int Duration = 10 * 60;
		public const float Radius = 25 * 16f;
		private const int FadeTicks = 30;
		private const int SlamTicks = 6;
		private const int LandWindow = 8;
		private const float BossDamageCap = 0.06f;
		private static readonly Vector2 Squash = new(1f, 0.22f);

		private readonly Dictionary<int, int> bossDamage = new();

		// Built at its real pixel radius and drawn at scale 1 (MagicCircle note, M1-4).
		private static readonly MagicCircle Circle = new MagicCircle()
			.Ring(Radius, 3f)
			.Ticks(72, Radius - 18f, Radius - 4f, 1.5f, spin: 0.05f)
			.Runes(20, Radius - 40f, 1.3f, spin: -0.08f)
			.Ring(Radius - 62f, 2f, alpha: 0.8f)
			.Polygon(4, Radius - 66f, 2f, spin: 0.06f, alpha: 0.85f)
			.Polygon(4, Radius - 66f, 2f, spin: 0.06f, phase: MathHelper.PiOver4, alpha: 0.6f)
			.Polygon(3, 210f, 2.5f, spin: -0.1f)
			.Star(6, 2, 150f, 1.5f, spin: 0.15f, alpha: 0.8f)
			.Ring(90f, 2.5f)
			.Polygon(3, 60f, 2f, spin: 0.3f, phase: MathHelper.Pi, alpha: 0.9f);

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
			Projectile.localNPCHitCooldown = 30;
			Projectile.hide = true; // drawn through DrawBehind
		}

		private float Age => Duration - Projectile.timeLeft;

		private float Fade => Math.Clamp(MathF.Min(Age / FadeTicks, Projectile.timeLeft / (float)FadeTicks), 0f, 1f);

		private static Color Earth => AspectRegistry.Get(AspectRegistry.Earth).Color;

		private static Color Water => AspectRegistry.Get(AspectRegistry.Water).Color;

		public static bool Inside(Projectile p, Vector2 worldPos) => Vector2.DistanceSquared(p.Center, worldPos) <= Radius * Radius;

		public override void AI()
		{
			Projectile.velocity = Vector2.Zero;
			// Earth is a lit aspect: only a faint light from the centre rune (chosen-design 6.3).
			Lighting.AddLight(Projectile.Center, Color.Lerp(Earth, Water, 0.3f).ToVector3() * 0.25f * Fade);
			if (Main.dedServ)
				return;
			if (Age == 1)
				SlamFx();
			AmbientFx();
		}

		private void SlamFx()
		{
			FxParticles.Burst(Projectile.Center, 50, 7f, Color.Lerp(Earth, Color.White, 0.2f), 0.4f, 35, glow: false, FxLayer.BehindNPCs);
			FxParticles.Burst(Projectile.Center, 24, 4f, Water, 0.3f, 30, glow: true, FxLayer.BehindNPCs);
			Terraria.Audio.SoundEngine.PlaySound(SoundID.Item14 with { Pitch = -0.5f, Volume = 0.7f }, Projectile.Center);
		}

		private void AmbientFx()
		{
			// Pebbles dropping onto the circle: fixed spawn points, short life, lit (not glowing), so no streaks over enemies.
			float budget = FxSafety.ParticleScale(Projectile.owner) * Fade;
			if (Main.rand.NextFloat() >= FxQuality.Particles(4) / 4f * budget)
				return;
			float x = Main.rand.NextFloat(-Radius, Radius) * 0.9f;
			FxParticles.Spawn(new FxParticle {
				Position = Projectile.Center + new Vector2(x, -140f - Main.rand.NextFloat(60f)),
				Velocity = new Vector2(0f, 5f),
				Drag = 1f,
				Scale = 0.2f,
				ScaleEnd = 0.12f,
				Color = Color.Lerp(Earth, Color.Gray, 0.3f),
				Glow = false,
				MaxLife = 28,
				Motion = FxMotion.Drift,
				Layer = FxLayer.BehindNPCs,
			});
		}

		public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
		{
			Vector2 nearest = Vector2.Clamp(Projectile.Center, targetHitbox.TopLeft(), targetHitbox.BottomRight());
			return Inside(Projectile, nearest);
		}

		public override bool? CanHitNPC(NPC target)
		{
			if (target.boss && bossDamage.TryGetValue(target.whoAmI, out int dealt) && dealt >= (int)(target.lifeMax * BossDamageCap))
				return false;
			if (Age <= SlamTicks)
				return null; // the cast slam hits everything inside once
			if (target.TryGetGlobalNPC(out DomainGlobalNPC g) && Main.GameUpdateCount - g.LandedTick <= LandWindow)
				return null;
			return false;
		}

		public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
		{
			modifiers.HitDirectionOverride = 0;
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
			float time = Age / 60f;
			Vector2 c = Projectile.Center;
			float k = FxSafety.Intensity(Projectile.owner, c, Radius) * Fade;
			float progress = Math.Clamp(Age / 40f, 0f, 1f);
			// Mixed look (earth body lit by the world + thin glowing edge). Layers sum to <= 1.0 of k:
			// circle 0.4 + pressure lines 0.25 + shock 0.2 + runes 0.15.
			Color edge = FxColor.Glow(Color.Lerp(Earth, Color.White, 0.35f), k * 0.4f);
			Color body = FxColor.Lit(Earth, c, 0.6f * Fade);
			Color press = FxColor.Glow(Color.Lerp(Earth, Water, 0.4f), k * 0.25f);
			float shockT = Math.Clamp(Age / 30f, 0f, 1f);

			// Begin / End instead of a lambda: the old callback captured these locals and allocated a closure every frame (M1 review 5.4).
			FxDraw.BeginPrimsInProjectileDraw();
			{
				Circle.DrawLines(c, time, 1f, progress, edge, Squash);
				FxShapes.Ellipse(c, Radius * 0.985f, Squash, 4f, body);
				// Cast shock: a ring racing out to the rim.
				if (shockT < 1f)
					FxShapes.Ellipse(c, Radius * (0.15f + 0.85f * shockT), Squash, 6f * (1f - shockT) + 1f, FxColor.Glow(Color.White, k * 0.2f * (1f - shockT)));
				// Pressure lines: thin columns around the rim, each with a bright band sliding down onto the ground.
				const int columns = 14;
				for (int s = 0; s < columns; s++) {
					float a = MathHelper.TwoPi * s / columns + time * 0.05f;
					Vector2 foot = c + new Vector2(MathF.Cos(a) * Radius * 0.92f, MathF.Sin(a) * Radius * 0.92f * Squash.Y);
					Vector2 top = foot - new Vector2(0f, 150f);
					float band = (time * 0.9f + s * 0.37f) % 1f;
					FxPrim.Line(top, foot, 1f, Color.Transparent, press * 0.5f);
					Vector2 b0 = Vector2.Lerp(top, foot, band), b1 = Vector2.Lerp(top, foot, MathF.Min(1f, band + 0.18f));
					FxPrim.Line(b0, b1, 2.5f, Color.Transparent, press);
				}
			}
			FxDraw.EndPrimsInProjectileDraw();

			SpriteBatch sb = Main.spriteBatch;
			Color rune = FxColor.Glow(Color.Lerp(Earth, Water, 0.25f), k * 0.15f);
			Circle.DrawRunes(sb, c, time, 1f, progress, rune, Squash);
			// The centre mark: a large earth rune standing on the ground, lit.
			sb.Draw(FxTextures.Runes, c - new Vector2(0f, 22f) - Main.screenPosition, FxTextures.RuneFrame(5), FxColor.Lit(Earth, c, 0.8f * Fade), 0f,
				new Vector2(FxTextures.RuneSize / 2f), 2.2f, SpriteEffects.None, 0f);
			return false;
		}
	}

	/// <summary>
	/// Domain physics for <see cref="MountainSealProj"/>. Runs on every side (the projectile is synced by vanilla, so every
	/// side sees the same domains and applies the same extra gravity; the server's NPC sync stays the truth).
	/// Affects grounded-type enemies only: not bosses (so it never stacks with a counter), not noGravity flyers, not town NPCs or critters.
	/// Records hard landings inside a domain for the projectile's landing hit.
	/// </summary>
	public sealed class DomainGlobalNPC : GlobalNPC
	{
		public const float ExtraGravity = 0.3f; // vanilla NPC gravity is 0.3 per tick: this doubles it
		public const float MaxFall = 16f;
		private const float HardLanding = 4f;

		public override bool InstancePerEntity => true;

		public uint LandedTick = uint.MaxValue / 2;
		private float lastVelY;

		private static readonly List<Projectile> domains = new();
		private static uint domainsTick = uint.MaxValue;

		private static List<Projectile> Domains()
		{
			if (domainsTick != Main.GameUpdateCount) {
				domainsTick = Main.GameUpdateCount;
				domains.Clear();
				int type = ModContent.ProjectileType<MountainSealProj>();
				foreach (Projectile p in Main.ActiveProjectiles)
					if (p.type == type)
						domains.Add(p);
			}
			return domains;
		}

		private static bool Affected(NPC npc) =>
			!npc.boss && !npc.friendly && !npc.townNPC && !npc.noGravity && npc.lifeMax > 5 && !npc.CountsAsACritter;

		private static bool InAny(NPC npc)
		{
			foreach (Projectile p in Domains())
				if (MountainSealProj.Inside(p, npc.Center))
					return true;
			return false;
		}

		public override bool PreAI(NPC npc)
		{
			if (Domains().Count > 0 && !npc.friendly && lastVelY >= HardLanding && npc.velocity.Y == 0f && InAny(npc)) {
				LandedTick = Main.GameUpdateCount;
				if (!Main.dedServ)
					FxParticles.Burst(npc.Bottom, 10, 2.5f, Color.Lerp(AspectRegistry.Get(AspectRegistry.Earth).Color, Color.Gray, 0.3f), 0.25f, 20, glow: false, FxLayer.BehindNPCs);
			}
			lastVelY = npc.velocity.Y;
			return true;
		}

		public override void PostAI(NPC npc)
		{
			if (Domains().Count == 0 || npc.velocity.Y == 0f || !Affected(npc) || !InAny(npc))
				return;
			npc.velocity.Y = MathF.Min(npc.velocity.Y + ExtraGravity, MaxFall);
		}
	}
}
