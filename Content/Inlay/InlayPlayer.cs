using System;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Common.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Inlay
{
	/// <summary>
	/// Feeds the gear zone from the held weapon's inlay, applies the gear and potion zones to weapons that are not this mod's, and runs the
	/// inlay effects of M3 T2-F (m3-systems 4.4, 4.5). This mod's own spells (glyph book) get the four zones from A2, not here.
	///
	/// Who counts: every trigger below runs on the client of the player who owns the weapon (the vanilla hit hooks only run there), and on
	/// single player. Debuffs go out through <see cref="NPC.AddBuff"/> (vanilla syncs them), extra damage through <see cref="NPC.SimpleStrikeNPC"/>
	/// (vanilla sends it to the server), spawned shots as owned projectiles (vanilla syncs them). Only the world effects U3 and U7 are decided
	/// by the server (<see cref="InlayWorld"/>). Every trigger obeys its own cooldown and the shared 6 a second (<see cref="TriggerLimiter"/>).
	/// Time is <see cref="Main.GameUpdateCount"/>: it only moves in a world tick, never in a draw frame.
	/// Numbers: each effect's "strength" s is the tier / quality / trait factor of <see cref="InlayLoadout"/>; the base values are the constants below.
	/// shortcut: the 4 / second life cap, 20% move speed cap and 12% damage cap are applied to this inlay's own numbers (ArcaneLimits.Clamp*),
	/// not to the sum with the circle zone and other sources; the circle glyphs clamp on their own as well. Add one shared accumulator if both
	/// ever sum past the cap in play.
	/// </summary>
	public sealed class InlayPlayer : ModPlayer
	{
		// ---- base numbers of the effect table (tier 3, quality 100) ----
		private const float EmberRadius = 96f; // 6 tiles
		private const int EmberMaxTargets = 8;
		private const int SoakTicks = 180, TurbulenceTicks = 180, EmberTicks = 180;
		private const float BulwarkCut = 0.03f, FleetSpeed = 0.06f;
		private const float GnawPen = 8f, GnawBossFactor = 0.5f;
		private const uint GnawCooldown = 480;
		private const float SteadyTicks = 90f;
		private const float TurbulenceChance = 0.03f, TurbulenceBossChance = 0.015f;
		private const int MoltenEvery = 12, PrismEvery = 6, SoulEvery = 6;
		private const float MoltenRatio = 0.20f, PrismRatio = 0.18f /* M3 T7 (T6 M3): 0.18 / every 6th hit = 3% of the output, a class B effect must not add more than a class A one (0.70 was 11.7%) */, ThunderRatio = 0.80f, ThunderChance = 0.15f;
		private const float VeilAggro = 400f, VeilStreakTicks = 180f, VeilTicks = 300f;
		private const int ThunderRangeTiles = 12;
		private const float NightrimeSpeed = 0.06f, NightrimeLight = 0.35f;
		private const float RadiantBonus = 0.03f;
		private const int MarkTicks = 480;
		private const float TearGel = 0.10f, TearCrystal = 0.20f;
		private const float TwinChance = 0.08f, TwinRatio = 0.50f;
		private const float RustPerStack = 3f;
		private const int RustMaxStacks = 4, RustTicks = 300;
		private const float ThornDamage = 15f, ThornRadius = 64f, ThornLifeBelow = 0.40f, ThornRegen = 2f;
		private const int ThornMaxTargets = 6;
		private const int BloomRangeTiles = 30;

		public InlayLoadout Loadout { get; private set; } = InlayLoadout.None;

		private readonly uint[] nextAt = new uint[InlayEffects.Count];
		private readonly TriggerLimiter limiter = new();
		private readonly uint[] gnawNext = new uint[Main.maxNPCs];
		private readonly byte[] rustStacks = new byte[Main.maxNPCs];
		private readonly uint[] rustUntil = new uint[Main.maxNPCs];
		private int markNpc = -1;
		private uint markUntil;
		private int primaryHits, prismImpacts, kills;
		private float healAcc;
		private bool soulFire;
		private uint lastHit, streakStart, veilUntil, steadyUntil;
		private bool dimLight;
		// R4: the hurt code stops a channelled item and the swing; the values before the hurt are put back after it.
		private bool restoreAnim;
		private bool savedChannel;
		private int savedAnimation, savedAnimationMax;

		/// <summary>R6: which trap damage is shrugged off while the rune is held: 0 lava, 1 spikes, 2 spear trap, 3 dart trap. Rolled when the held weapon changes.</summary>
		public int TrapKind { get; private set; }

		public bool SoulFireStored => soulFire;

		// ---------- zones and held effects ----------

		public override void ResetEffects() { }

		public override void OnEnterWorld()
		{
			soulFire = false;
			kills = primaryHits = prismImpacts = 0;
			markNpc = -1;
			limiter.Clear();
			Array.Clear(nextAt);
			Array.Clear(gnawNext);
			Array.Clear(rustStacks);
			Array.Clear(rustUntil);
		}

		public override void PostUpdateEquips()
		{
			Item held = Player.HeldItem;
			InlayLoadout previous = Loadout;
			Loadout = InlayData.TryGet(held, out InlayData inlay) ? InlayLoadout.For(inlay) : InlayLoadout.None;
			if (!ReferenceEquals(previous, Loadout) && Loadout.RawStrength(InlayEffect.Brick) > 0f)
				TrapKind = Main.rand.Next(4);
			if (Loadout.Any)
				Player.Zones().AddGear(InlayGlobalItem.TotalBonus(inlay));
			uint now = Main.GameUpdateCount;
			float s;
			if (Loadout.Any) {
				s = Loadout.Strength(InlayEffect.Bulwark);
				if (s > 0f)
					Player.Limits().AddDamageReduction(BulwarkCut * s); // M4 T0 0-8: shared cap
				s = Loadout.Strength(InlayEffect.Fleet);
				if (s > 0f)
					Player.Limits().AddMoveSpeed(FleetSpeed * s);
				if (Loadout.Has(InlayEffect.Tenon))
					Player.noKnockback = true;
				if (Loadout.Has(InlayEffect.Radiant) && Main.myPlayer == Player.whoAmI)
					Lighting.AddLight(Player.Center, 0.55f, 0.5f, 0.28f);
			}
			// Effects that keep running after the weapon goes back in the bag are limited to the clock below.
			if (now < steadyUntil)
				Player.noKnockback = true;
			s = Loadout.Strength(InlayEffect.Veil);
			if (now < veilUntil && s > 0f && !BossAlive())
				Player.aggro -= (int)(VeilAggro * s);
			if (Main.myPlayer == Player.whoAmI && !Main.dedServ) {
				Point p = Player.Center.ToTileCoordinates();
				dimLight = Loadout.Has(InlayEffect.Nightrime) && Lighting.Brightness(p.X, p.Y) < NightrimeLight;
			}
			if (soulFire && Main.myPlayer == Player.whoAmI)
				Player.AddBuff(ModContent.BuffType<InlaySoulFireBuff>(), 6, quiet: true);
		}

		/// <summary>Strength of a class A effect after the gear zone total (flat bonus + class A shares) is held to 20% (M4 T3, m4-systems 11.2).</summary>
		private float ClassAStrength(InlayLoadout lo, InlayEffect e)
		{
			float s = lo.Strength(e);
			return s > 0f ? s * Player.Zones().ClassAScale(lo.ClassAShare()) : 0f;
		}

		private static bool BossAlive()
		{
			foreach (NPC n in Main.ActiveNPCs)
				if (n.boss)
					return true;
			return false;
		}

		public override void ModifyWeaponDamage(Item item, ref StatModifier damage)
		{
			if (item.ModItem != null && item.ModItem.Mod == Mod)
				return;
			ArcaneZones z = Player.Zones();
			// Magic: gear x potion cut by the stage cap, no body or environment zone (body 0 / env 0 in Compose). Others: x1.2 cap.
			float f = item.CountsAsClass(DamageClass.Magic) ? ArcaneZones.Compose(0f, z.Gear, z.Potion, 0f, true) : z.Final(false);
			if (f != 1f)
				damage *= f;
		}

		public override float UseSpeedMultiplier(Item item)
		{
			float s = dimLight ? ClassAStrength(Loadout, InlayEffect.Nightrime) : 0f;
			return s > 0f ? 1f + NightrimeSpeed * s : 1f;
		}

		public override void UpdateLifeRegen()
		{
			float s = Loadout.Strength(InlayEffect.Thorn);
			if (s > 0f && Player.statLife < Player.statLifeMax2 * ThornLifeBelow)
				Player.Limits().AddLifeRegen(ThornRegen * s);
		}

		public override void PostUpdate()
		{
			int slot = InlayData.TryGet(Player.HeldItem, out InlayData inlay) ? inlay.LastFilledSlot() : -1;
			if (!Main.dedServ && slot >= 0)
				InlayFx.HeldGlint(Player, InlayFx.Tint(inlay.PieceAt(slot).Color, Loadout.Bright));
		}

		// ---------- gates ----------

		/// <summary>Cooldown of the effect and the shared 6 a second; true consumes both. <paramref name="lo"/> carries the cooldown factor.</summary>
		public bool Gate(InlayEffect e, InlayLoadout lo)
		{
			uint now = Main.GameUpdateCount;
			if (now < nextAt[(int)e] || !limiter.TryTake(now))
				return false;
			nextAt[(int)e] = now + (uint)(InlayEffects.CooldownTicks(e) * lo.Cooldown(e));
			return true;
		}

		private static InlayLoadout LoadoutOf(Projectile proj) =>
			proj.TryGetGlobalProjectile(out InlayProjectile g) && g.Loadout != null ? g.Loadout : InlayLoadout.None;

		private static int Ticks(int baseTicks, float s) => Math.Max(1, (int)(baseTicks * s));

		// ---------- hit side: before the damage ----------

		public override void ModifyHitNPCWithProj(Projectile proj, NPC target, ref NPC.HitModifiers modifiers) => BeforeHit(target, LoadoutOf(proj), ref modifiers);

		public override void ModifyHitNPCWithItem(Item item, NPC target, ref NPC.HitModifiers modifiers) => BeforeHit(target, InlayLoadout.For(item), ref modifiers);

		private void BeforeHit(NPC target, InlayLoadout lo, ref NPC.HitModifiers modifiers)
		{
			if (!lo.Any || Player.whoAmI != Main.myPlayer)
				return;
			uint now = Main.GameUpdateCount;
			int w = target.whoAmI;
			// G6 蚀骨: the first strike on each enemy every 8 s ignores some defense (half as much on a boss).
			float s = ClassAStrength(lo, InlayEffect.Gnaw);
			if (s > 0f && now >= gnawNext[w]) {
				gnawNext[w] = now + GnawCooldown;
				modifiers.ArmorPenetration += GnawPen * s * (target.boss ? GnawBossFactor : 1f);
			}
			// R3 锈蚀: -3 defense per stack on the target, 4 stacks, 5 s (this client's own hits only; see the report).
			s = ClassAStrength(lo, InlayEffect.Rust);
			if (s > 0f && now < rustUntil[w] && rustStacks[w] > 0)
				Common.ArmorBreak.Cut(ref modifiers, RustPerStack * s * rustStacks[w]);
			// R1 晶泪: gel and crystal enemies take more.
			s = ClassAStrength(lo, InlayEffect.CrystalTear);
			if (s > 0f) {
				if (IsCrystalType(target))
					modifiers.FinalDamage *= 1f + TearCrystal * s;
				else if (IsGelType(target))
					modifiers.FinalDamage *= 1f + TearGel * s;
			}
			// U9 圣辉: the marked enemy takes +3%.
			s = ClassAStrength(lo, InlayEffect.Radiant);
			if (s > 0f && w == markNpc && now < markUntil && target.active)
				modifiers.FinalDamage *= 1f + RadiantBonus * s;
		}

		/// <summary>Slimes and the Slime King / Queen (aiStyle 1, 15, 121).</summary>
		private static bool IsGelType(NPC n) => n.aiStyle is NPCAIStyleID.Slime or NPCAIStyleID.KingSlime or NPCAIStyleID.QueenSlime;

		/// <summary>Queen Slime and her crystal, bouncy and heavenly slimes.</summary>
		private static bool IsCrystalType(NPC n) =>
			n.type is NPCID.QueenSlimeBoss or NPCID.QueenSlimeMinionBlue or NPCID.QueenSlimeMinionPink or NPCID.QueenSlimeMinionPurple;

		// ---------- hit side: after the damage ----------

		public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone)
		{
			if (!proj.TryGetGlobalProjectile(out InlayProjectile g) || g.Loadout == null)
				return;
			AfterHit(target, hit, damageDone, g.Loadout, !g.Child);
			if (!g.Child && Player.whoAmI == Main.myPlayer)
				PrismImpact(proj, g.Loadout, target);
		}

		public override void OnHitNPCWithItem(Item item, NPC target, NPC.HitInfo hit, int damageDone) =>
			AfterHit(target, hit, damageDone, InlayLoadout.For(item), true);

		private void AfterHit(NPC target, NPC.HitInfo hit, int damageDone, InlayLoadout lo, bool primary)
		{
			if (!lo.Any || Player.whoAmI != Main.myPlayer || target.friendly || target.townNPC)
				return;
			uint now = Main.GameUpdateCount;
			bool dead = !target.active || target.life <= 0;
			float s;

			// G2 潮润
			s = lo.Strength(InlayEffect.Soak);
			if (s > 0f && !dead)
				target.AddBuff(BuffID.Wet, Ticks(SoakTicks, s));

			// G8 紊流: a 3% chance (1.5% on a boss) of one random debuff, 3 s.
			s = lo.Strength(InlayEffect.Turbulence);
			if (s > 0f && !dead && Main.rand.NextFloat() < (target.boss ? TurbulenceBossChance : TurbulenceChance) && Gate(InlayEffect.Turbulence, lo)) {
				// Fifth debuff: the design says 脆弱; vanilla has no fragile debuff on enemies, so Ichor (defense -15) stands in (shortcut, see report).
				int[] pool = { BuffID.OnFire, BuffID.Poisoned, BuffID.Slow, BuffID.Confused, BuffID.Ichor };
				target.AddBuff(pool[Main.rand.Next(pool.Length)], Ticks(TurbulenceTicks, s));
			}

			// G5 汲命: 1 life a hit, at most every 0.5 s. A fraction builds up so a weak crystal heals every few hits.
			s = lo.Strength(InlayEffect.Leech);
			if (s > 0f && Player.statLife < Player.statLifeMax2 && Gate(InlayEffect.Leech, lo)) {
				healAcc += s;
				int h = (int)healAcc;
				if (h > 0) {
					healAcc -= h;
					Player.Heal(h);
				}
			}

			// R3 锈蚀: stack counter.
			s = ClassAStrength(lo, InlayEffect.Rust);
			if (s > 0f && !dead) {
				int w = target.whoAmI;
				rustStacks[w] = (byte)(now < rustUntil[w] ? Math.Min(RustMaxStacks, rustStacks[w] + 1) : 1);
				rustUntil[w] = now + RustTicks;
			}

			// R2 双瞳: a critical strike sometimes lands again at half the damage.
			s = ClassAStrength(lo, InlayEffect.TwinEye);
			if (s > 0f && hit.Crit && !dead && Main.rand.NextFloat() < TwinChance && Gate(InlayEffect.TwinEye, lo)) {
				InlayTriggers.Strike(target, (int)(damageDone * TwinRatio * s), hit.HitDirection);
				InlayFx.Echo(target.Center, Player.whoAmI, lo.Bright);
			}

			// U9 圣辉: mark one enemy at a time.
			s = ClassAStrength(lo, InlayEffect.Radiant);
			if (s > 0f && !dead && (markNpc < 0 || now >= markUntil || !Main.npc[markNpc].active)) {
				markNpc = target.whoAmI;
				markUntil = now + MarkTicks;
				target.AddBuff(ModContent.BuffType<InlayMarkDebuff>(), MarkTicks);
			}

			// U6 雷引: a critical strike sometimes calls a bolt.
			s = ClassAStrength(lo, InlayEffect.Thunder);
			if (s > 0f && hit.Crit && !dead && Main.rand.NextFloat() < ThunderChance && Gate(InlayEffect.Thunder, lo))
				SpawnBolt(target, WeaponDamage() * ThunderRatio * s, lo.Bright);

			// U1 熔心: every 12th hit of a main shot leaves a pool.
			s = ClassAStrength(lo, InlayEffect.MoltenHeart);
			if (s > 0f && primary && !dead && ++primaryHits >= MoltenEvery) {
				primaryHits = 0;
				if (Gate(InlayEffect.MoltenHeart, lo))
					SpawnPool(target, WeaponDamage() * MoltenRatio * s);
			}

			// U5 隐雾: three seconds of unbroken attacking hide the player for five.
			s = lo.Strength(InlayEffect.Veil);
			if (s > 0f) {
				if (now - lastHit > 60)
					streakStart = now;
				if (now - streakStart >= VeilStreakTicks && now >= veilUntil && Gate(InlayEffect.Veil, lo))
					veilUntil = now + (uint)VeilTicks;
			}
			lastHit = now;

			if (dead)
				OnKill(target, lo);
		}

		private int WeaponDamage()
		{
			Item held = Player.HeldItem;
			return held.IsAir ? 0 : Player.GetWeaponDamage(held);
		}

		private void OnKill(NPC target, InlayLoadout lo)
		{
			float s;
			// G1 余烬
			s = lo.Strength(InlayEffect.Ember);
			if (s > 0f && Gate(InlayEffect.Ember, lo)) {
				int n = 0;
				foreach (NPC o in Main.ActiveNPCs) {
					if (o.whoAmI == target.whoAmI || !InlayTriggers.IsEnemy(o) || o.Center.DistanceSQ(target.Center) > EmberRadius * EmberRadius)
						continue;
					o.AddBuff(BuffID.OnFire, Ticks(EmberTicks, s));
					InlayFx.Flare(o.Center, Player.whoAmI, lo.Bright);
					if (++n >= EmberMaxTargets)
						break;
				}
			}
			// 汲池 trait: mana back on a kill.
			if (lo.KillMana > 0 && Player.statMana < Player.statManaMax2) {
				Player.statMana = Math.Min(Player.statManaMax2, Player.statMana + lo.KillMana);
				Player.ManaEffect(lo.KillMana);
			}
			// U3 盛放 and U7 吞谐: the server does the world part.
			Point tile = target.Center.ToTileCoordinates();
			s = lo.Strength(InlayEffect.Bloom);
			if (s > 0f && InlayWorld.HasGrowingPlantNear(tile) && Gate(InlayEffect.Bloom, lo))
				InlayWorld.Request(Player, InlayEffect.Bloom, tile.X, tile.Y);
			s = lo.Strength(InlayEffect.Devour);
			if (s > 0f && InlayWorld.DissonanceHere(tile) && Gate(InlayEffect.Devour, lo))
				InlayWorld.Request(Player, InlayEffect.Devour, tile.X, tile.Y);
			// U10 魂归
			s = lo.Strength(InlayEffect.Soulbound);
			if (s > 0f && !soulFire && ++kills >= SoulEvery && Gate(InlayEffect.Soulbound, lo)) {
				kills = 0;
				soulFire = true;
				InlayFx.SoulKindle(Player, lo.Bright);
			}
		}

		// ---------- spawned things ----------

		private void SpawnPool(NPC target, float damage)
		{
			if (damage < 1f)
				return;
			Vector2 at = GroundBelow(target);
			Projectile.NewProjectile(new EntitySource_Parent(Player), at, Vector2.Zero, ModContent.ProjectileType<InlayMoltenPoolProj>(), (int)damage, 0f, Player.whoAmI);
		}

		/// <summary>The top of the first solid tile within 8 tiles below the enemy's feet, else its feet.</summary>
		private static Vector2 GroundBelow(NPC n)
		{
			Point t = new((int)(n.Center.X / 16f), (int)((n.Bottom.Y - 1f) / 16f));
			for (int dy = 0; dy < 8; dy++) {
				if (!WorldGen.InWorld(t.X, t.Y + dy, 2))
					break;
				Tile tile = Main.tile[t.X, t.Y + dy];
				if (tile.HasUnactuatedTile && Main.tileSolid[tile.TileType])
					return new Vector2(n.Center.X, (t.Y + dy) * 16f - 6f);
			}
			return new Vector2(n.Center.X, n.Bottom.Y - 6f);
		}

		private void SpawnBolt(NPC target, float damage, bool bright)
		{
			if (damage < 1f)
				return;
			Projectile.NewProjectile(new EntitySource_Parent(Player), target.Center, Vector2.Zero, ModContent.ProjectileType<InlayBoltProj>(), (int)damage, 0f,
				Player.whoAmI, bright ? 1f : 0f);
		}

		/// <summary>U2 棱镜: every 6th time a main shot ends against a block or an enemy, one refracted shot (18% of its damage, about +3% output).</summary>
		public void PrismImpact(Projectile proj, InlayLoadout lo, NPC hitNpc)
		{
			float s = lo.Strength(InlayEffect.Prism);
			if (s <= 0f || Player.whoAmI != Main.myPlayer || ++prismImpacts < PrismEvery)
				return;
			prismImpacts = 0;
			if (!Gate(InlayEffect.Prism, lo))
				return;
			float speed = Math.Max(8f, proj.velocity.Length());
			Vector2 dir = proj.velocity.SafeNormalize(Vector2.UnitX).RotatedBy((Main.rand.NextBool() ? 1f : -1f) * Main.rand.NextFloat(0.6f, 1.2f));
			// Toward the nearest other enemy within 20 tiles if there is one.
			float best = 320f * 320f;
			foreach (NPC o in Main.ActiveNPCs) {
				if (!InlayTriggers.IsEnemy(o) || (hitNpc != null && o.whoAmI == hitNpc.whoAmI))
					continue;
				float d = o.Center.DistanceSQ(proj.Center);
				if (d < best) {
					best = d;
					dir = (o.Center - proj.Center).SafeNormalize(dir);
				}
			}
			int damage = (int)(proj.damage * PrismRatio * s);
			if (damage < 1)
				return;
			Projectile.NewProjectile(new EntitySource_Parent(Player), proj.Center, dir * speed, ModContent.ProjectileType<InlayPrismProj>(), damage, proj.knockBack * 0.5f,
				Player.whoAmI, lo.Bright ? 1f : 0f);
		}

		// ---------- being hurt ----------

		public override void ModifyHurt(ref Player.HurtModifiers modifiers)
		{
			// R4 卡榫: remember the swing and the channel; the hurt code ends both, PostHurt puts them back.
			if (Loadout.Has(InlayEffect.Tenon)) {
				restoreAnim = true;
				savedChannel = Player.channel;
				savedAnimation = Player.itemAnimation;
				savedAnimationMax = Player.itemAnimationMax;
			}
		}

		public override void PostHurt(Player.HurtInfo info)
		{
			if (restoreAnim) {
				restoreAnim = false;
				Player.channel = savedChannel;
				Player.itemAnimation = savedAnimation;
				Player.itemAnimationMax = savedAnimationMax;
			}
			if (Player.whoAmI != Main.myPlayer || !Loadout.Any)
				return;
			uint now = Main.GameUpdateCount;
			// G7 稳固: no knockback for 1.5 s.
			float s = Loadout.Strength(InlayEffect.Steady);
			if (s > 0f && Gate(InlayEffect.Steady, Loadout))
				steadyUntil = now + (uint)Ticks((int)SteadyTicks, s);
			// R5 荆刺: 15 damage back at what stands close.
			s = Loadout.Strength(InlayEffect.Thorn);
			if (s > 0f && Gate(InlayEffect.Thorn, Loadout)) {
				int n = 0;
				foreach (NPC o in Main.ActiveNPCs) {
					if (!InlayTriggers.IsEnemy(o) || o.Center.DistanceSQ(Player.Center) > ThornRadius * ThornRadius)
						continue;
					InlayTriggers.Strike(o, (int)(ThornDamage * s), o.Center.X >= Player.Center.X ? 1 : -1);
					if (++n >= ThornMaxTargets)
						break;
				}
				if (n > 0)
					InlayFx.Thorns(Player, Loadout.Bright);
			}
		}

		/// <summary>R6 古砖: one kind of trap damage does nothing while the rune is held. Lava still sets you on fire (that is a separate buff).</summary>
		public override bool ImmuneTo(PlayerDeathReason damageSource, int cooldownCounter, bool dodgeable)
		{
			if (!Loadout.Has(InlayEffect.Brick))
				return false;
			int other = damageSource.SourceOtherIndex, proj = damageSource.SourceProjectileType;
			return TrapKind switch {
				0 => other == 2,
				1 => other == 3,
				2 => proj == ProjectileID.SpearTrap,
				_ => proj == ProjectileID.PoisonDartTrap || proj == ProjectileID.VenomDartTrap,
			};
		}

		// ---------- mana and ammo (U10 魂归) ----------

		public override void ModifyManaCost(Item item, ref float reduce, ref float mult)
		{
			if (soulFire && InlayLoadout.For(item).Has(InlayEffect.Soulbound))
				mult *= 0f;
		}

		public override void OnConsumeMana(Item item, int manaConsumed)
		{
			if (soulFire && InlayLoadout.For(item).Has(InlayEffect.Soulbound))
				SpendSoulFire();
		}

		public override bool CanConsumeAmmo(Item weapon, Item ammo)
		{
			if (soulFire && InlayLoadout.For(weapon).Has(InlayEffect.Soulbound)) {
				SpendSoulFire();
				return false;
			}
			return true;
		}

		private void SpendSoulFire()
		{
			soulFire = false;
			int buff = ModContent.BuffType<InlaySoulFireBuff>();
			for (int i = 0; i < Player.MaxBuffs; i++) {
				if (Player.buffType[i] == buff) {
					Player.DelBuff(i);
					break;
				}
			}
			InlayFx.SoulSpend(Player, Loadout.Bright);
		}

		public override void Kill(double damage, int hitDirection, bool pvp, PlayerDeathReason damageSource)
		{
			soulFire = false;
			markNpc = -1;
		}
	}
}
