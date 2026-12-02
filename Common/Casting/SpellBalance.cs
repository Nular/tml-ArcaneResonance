using System;
using Terraria;

namespace ArcaneResonance.Common.Casting
{
	/// <summary>
	/// Every glyph-book number in one table (chosen-design 7.5). Caps follow chosen-design 7.2-7.4 and 9.
	/// Damage at stage s is per cast; charging is DPS-neutral by design (it trades time for area, effect strength
	/// and mana), so it does not eat into the body-zone cap.
	/// M3 S1 (design 5.4): base damage and mana now also scale with the book's binding tier (<see cref="BindingDamage"/>,
	/// <see cref="ManaMultiplier"/>); slots and chain length read the tier instead of only world flags (<see cref="SlotsNow"/>).
	/// </summary>
	public static class SpellBalance
	{
		// ---- projectile caps (chosen-design 9) ----
		public const int MaxProjectilesPerCast = 12;
		public const int MaxLiveProjectilesPerPlayer = 60;

		// ---- book ----
		public const int BaseDamage = 12; // tap ~31 DPS, between Amethyst and Diamond Staff [estimate]
		public const int UseTime = 22;
		/// <summary>Slots a book can ever store (M3 5.2: up to 6, from binding tier 6 "银阶" on). Slots usable now: <see cref="SlotsNow"/>.</summary>
		public const int Slots = 6;

		/// <summary>Candidates A.3: 3 slots / length 3 at the start, 4 / 4 after any of Eye of Cthulhu, EoW / BoC, Skeletron.</summary>
		public static bool PreHardmodeTier => NPC.downedBoss1 || NPC.downedBoss2 || NPC.downedBoss3 || Main.hardMode;

		/// <summary>
		/// M3 5.2/5.4: slots now depend on the book's binding tier (1-8, <see cref="Content.Glyphs.GlyphBook.Tier"/>), not world
		/// flags, except tier 1 which keeps the M2 world-flag rule so an old M2 book never loses a slot it already had.
		/// Tier 1 = 3 or 4, tier 2-3 = 4, tier 4-5 = 5, tier 6-8 = 6.
		/// </summary>
		public static int SlotsNow(int tier) => tier <= 1 ? (PreHardmodeTier ? 4 : 3) : tier <= 3 ? 4 : tier <= 5 ? 5 : 6;

		/// <summary>M3 5.2: chain length stays 4 structurally (<see cref="Common.Casting.SpellChain.MaxLength"/>); only tier 1 can be 3.</summary>
		public static int ChainLengthNow(int tier) => tier <= 1 ? (PreHardmodeTier ? 4 : 3) : 4;

		/// <summary>M3 5.4 binding table (装订 1-8): base <see cref="Terraria.Item.damage"/> at full quality, 铅阶..精粹阶.</summary>
		public static readonly int[] BindingDamage = { 12, 18, 37, 68, 76, 100, 123, 162 };

		/// <summary>M3 5.4: mana multiplier on <see cref="Common.Casting.SpellChain.BaseMana"/> at the same binding tiers, so a stronger book is not free.</summary>
		public static readonly float[] ManaMultiplier = { 1.0f, 1.8f, 2.9f, 4.0f, 4.0f, 4.4f, 4.8f, 5.1f };

		public static int BindingDamageFor(int tier) => BindingDamage[Math.Clamp(tier, 1, BindingDamage.Length) - 1];

		public static float ManaMultiplierFor(int tier) => ManaMultiplier[Math.Clamp(tier, 1, ManaMultiplier.Length) - 1];

		/// <summary>Bolt (the plainest form), stage 1, no core: the number shown as "base DPS" in the book's tooltip.</summary>
		public static float BindingBaseDps(int tier) => BindingDamageFor(tier) * 60f / UseTime;

		// ---- charge: stage 1 on tap, stage 2 / 3 after holding (ticks) ----
		public static readonly int[] StageTicks = { 0, 30, 72 };
		public const float ChargeSlow = 0.8f; // -20% move speed while charging

		/// <summary>Per-cast damage of stage 1..3. (UseTime + StageTicks) / UseTime, so single-target DPS stays flat.</summary>
		public static readonly float[] StageDamage = { 1f, 2.35f, 4.25f };

		/// <summary>Per-cast mana of stage 1..3: charged casts are cheaper per damage.</summary>
		public static readonly float[] StageMana = { 1f, 1.9f, 3.2f };

		public static int StageFor(int chargeTicks) => chargeTicks >= StageTicks[2] ? 3 : chargeTicks >= StageTicks[1] ? 2 : 1;

		// ---- forms ----
		/// <summary>Damage multiplier of the form (whole cast, before splitting into several projectiles).</summary>
		public static float FormDamage(GlyphId form) => form switch {
			GlyphId.Bolt => 1f,
			GlyphId.Touch => 1.35f,  // short range
			GlyphId.Self => 1.2f,    // spread over the pulses of the aura
			GlyphId.Strike => 1.4f,  // delayed, needs aim
			GlyphId.Foot => 1.3f,    // fixed spot, 3 pulses
			_ => 1f,
		};

		/// <summary>Projectiles per cast before split / chain children. Always within <see cref="MaxProjectilesPerCast"/>; never recursive.</summary>
		public static int ProjectileCount(GlyphId form, int stage) => form switch {
			GlyphId.Bolt => stage,                  // 1 / 2 / 3 bolts in a fan
			GlyphId.Strike => stage * 2 - 1,        // 1 / 3 / 5 strikes
			_ => 1,                                 // touch, self, foot
		};

		/// <summary>
		/// Split shards / chain jumps each primary projectile may make, so that primaries + children never pass 12
		/// (candidates A.4). At most 3 (chain: "at most 3 jumps").
		/// </summary>
		public static int ChildrenPerPrimary(SpellChain chain, int primaries)
		{
			if (!chain.Has(GlyphId.Split) && !chain.Has(GlyphId.Chain))
				return 0;
			primaries = Math.Max(1, primaries);
			return Math.Clamp((MaxProjectilesPerCast - primaries) / primaries, 0, 3);
		}

		/// <summary>Most projectiles a chain can make at stage 3 (shown in the book; A.4 "算出本链最大弹幕数").</summary>
		public static int MaxProjectiles(SpellChain chain)
		{
			int p = Math.Min(ProjectileCount(chain.Form, 3), MaxProjectilesPerCast);
			return p + p * ChildrenPerPrimary(chain, p);
		}

		// ---- effects (M1) ----
		public static int IgniteTicks(int stage) => 180 * stage;
		public static int ChillTicks(int stage) => 90 + 60 * stage;
		public static float PushKnockback(int stage) => 5f + 2.5f * stage;
		/// <summary>Tiles mined by one dig: a vein follows ore up to this many, other tiles mine a small patch.</summary>
		public static int DigTiles(int stage) => stage switch { 1 => 6, 2 => 12, _ => 20 };
		public static int FreezeTiles(int stage) => 4 * stage;

		// ---- effects (M2-A2) [all estimates] ----
		/// <summary>Heal: life to the caster per landing, from a budget that refills at the 7.4 regen cap (4 / s, banks 3 s).</summary>
		public static int HealAmount(int stage) => 3 + 2 * stage;
		public const float HealBank = 12f;
		/// <summary>Drain: mana per hit, from a budget that refills at the 7.4 mana-regen cap (2 / s, banks 5 s).</summary>
		public static int DrainMana(int stage) => 2 * stage;
		public const float DrainBank = 10f;
		public static int ConfuseTicks(int stage) => 60 + 30 * stage;
		public static int WetTicks(int stage) => 240 + 120 * stage;
		public static int SoakChillTicks(int stage) => 30 + 20 * stage;
		public static float PullKnockback(int stage) => 4f + 2f * stage;
		public static int MarkTicks(int stage) => 120 + 60 * stage;
		/// <summary>Radiance mark: the enemy takes this much more damage from everything (CounterKit-style mark, ≤ +10%).</summary>
		public const float MarkDamageTaken = 0.08f;
		public static int PoisonTicks(int stage) => 120 * stage;
		public static int ShatterTicks(int stage) => 150 + 60 * stage;
		/// <summary>Defense lost while shattered (≤ 15, plan.md 2.2 #13 scale).</summary>
		public const int ShatterDefense = 8;
		public static int RootTicks(int stage) => 30 + 30 * stage;
		public const float RootSlow = 0.5f, RootBossSlow = 0.1f;
		public const int LoftTicks = 20;
		public static float LoftSpeed(int stage) => 6f + 1.5f * stage;
		/// <summary>Purify: extra damage to discord creatures.</summary>
		public const float PurifyBonus = 0.25f;
		/// <summary>Purify world use: dissonance removed from the landing cell (grid max 1000).</summary>
		public static int PurifyAmount(int stage) => 15 * stage;
		public static int MagnetTicks(int stage) => 180 + 120 * stage;
		public const int MagnetTiles = 12;
		public static int LightOrbTicks(int stage) => 60 * (10 + 5 * stage);
		public static int SpelunkerTicks(int stage) => 180 * stage;
		public static int FeatherfallTicks(int stage) => 120 + 60 * stage;

		// ---- enhancements (M2-A2) [estimates] ----
		/// <summary>Area: radius / reach of every form and world use.</summary>
		public const float AreaScale = 1.35f;
		/// <summary>Bolt + Area: blast radius in pixels when the bolt ends.</summary>
		public const float BoltBlastRadius = 40f;
		/// <summary>Split shard damage, as a share of the primary projectile's damage.</summary>
		public const float SplitDamage = 0.4f;
		/// <summary>Chain arc damage, as a share of the primary projectile's damage (every jump, not compounding).</summary>
		public const float ChainDamage = 0.6f;
		public const float ChainRange = 16f * 18f;
		/// <summary>Seek: search range and turn rate of homing bolts / shards.</summary>
		public const float SeekRange = 16f * 25f;
		public const float SeekTurn = 0.09f;
		/// <summary>Delay: damage for the wait (Bolt mine, Strike, Foot). M3 5.4 (Q2 recommendation B, approved): 1.25 -> 1.15.</summary>
		public const float DelayDamage = 1.15f;
		public const int DelayTicks = 40;

		// ---- body zone (chosen-design 7.3): research level + book core, fed into ArcaneZones.Body ----
		// The book core numbers live in Common/Data/BookCore (M1-4: one source, same value as the crystal tooltip).
		public const float BodyZoneCap = 1f + Common.Players.ArcaneZones.BodyCap;
		public const float PerGlyphResearched = 0.01f;   // M1: 8 glyphs -> +8%
		/// <summary>M2: 25 glyphs would give +25% alone; the research share stops at +15% so the core still matters.</summary>
		public const float MaxResearchBody = 0.15f;
		public const float CoreManaCut = 1f - Common.Data.BookCore.SameAspectManaMultiplier; // design 9: same-aspect glyph -10% mana
		public const float MaxManaCut = Common.Players.ArcaneLimits.MaxManaCut;            // design 7.4

		/// <summary>Body-zone bonus as a fraction (0.08 = +8%), before the zone cap.</summary>
		/// <param name="coreBonus">From <see cref="Common.Data.BookCore.BodyBonus"/> (0 without a core).</param>
		public static float BodyBonus(int glyphsResearched, float coreBonus) =>
			Math.Min(Math.Max(0, glyphsResearched) * PerGlyphResearched, MaxResearchBody) + coreBonus;

		/// <summary>M1 form: 1 + bonus, capped at x1.25.</summary>
		public static float BodyZone(int glyphsResearched, float coreBonus) => Math.Min(1f + BodyBonus(glyphsResearched, coreBonus), BodyZoneCap);

		/// <summary>Stage total cap of chosen-design 7.2. Lives in <see cref="Common.Players.ArcaneZones.StageCap"/> since M2-2.</summary>
		public static float StageCap() => Common.Players.ArcaneZones.StageCap();

		// ---- world cost ----
		/// <summary>
		/// Dissonance one cast adds to the caster's cell (chosen-design 3.3). shortcut: flat share of mana, tune with C1.
		/// M3 S2 (design 2.4 R2): <paramref name="mana"/> must stay the book's unscaled base mana cost (<see cref="Content.Glyphs.SpellCaster.ManaCost"/>
		/// today), never multiplied by <see cref="ManaMultiplier"/>/<see cref="ManaMultiplierFor"/>; otherwise a high-tier book
		/// would push a Boss fight's dissonance (and the aura drain R2 derives from it) well past <see cref="Common.Aura.AuraSystem.HighDissonance"/>.
		/// </summary>
		public static int Pollution(int mana) => Math.Max(1, mana / 4);
	}
}
