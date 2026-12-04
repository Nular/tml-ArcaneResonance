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

		// ---- M3-g1 (m3-glyph-combo 5, 7.3): page table. A page replaces "one slot, one chain" with "one slot, one page of
		// up to 12 glyphs, read left to right" (m3-glyph-combo 3.1). Index 0 = binding tier 1. Capacity, head slots and
		// trigger depth are read-only in this step (no control / trigger glyph exists yet to use head slots or a depth > 0),
		// but the table is written in full now so step 3 (control glyphs) only has to use it, not add to it.

		/// <summary>Page capacity by tier, tier 2-8 (tier 1 keeps the pre-hardmode flag rule, see <see cref="PageCapacityNow"/>).</summary>
		public static readonly int[] PageCapacity = { 3, 5, 6, 7, 8, 9, 10, 12 };

		/// <summary>每次施放数 S: sentences (or control items) read per release, before a diviner/诵 reads more (m3-glyph-combo 3.2).</summary>
		public static readonly int[] CastsPerRelease = { 1, 1, 1, 2, 2, 2, 3, 3 };

		/// <summary>施放延迟 B (ticks): a release's own delay, before the glyphs read into it add theirs (m3-glyph-combo 3.6).</summary>
		public static readonly int[] ReleaseBaseDelay = { 12, 12, 11, 10, 9, 8, 7, 6 };

		/// <summary>充能 R (ticks): the shortest a full rotation's last release can wait, same at every tier (m3-glyph-combo 3.6).</summary>
		public const int MinCycle = UseTime;

		/// <summary>页首位: head modifiers that apply to every sentence on the page (m3-glyph-combo 3.3). 0 before tier 3.</summary>
		public static readonly int[] PageHeadSlots = { 0, 0, 1, 1, 1, 2, 2, 2 };

		/// <summary>引深度: how many levels of trigger/timer sub-clause a page may nest (m3-glyph-combo 3.4). Reserved for step 3.</summary>
		public static readonly int[] PageTriggerDepth = { 1, 1, 1, 2, 2, 2, 2, 2 };

		/// <summary>M3-g1 5.2: page capacity now (tier 1 keeps the M2 world-flag rule, same as <see cref="SlotsNow"/>).</summary>
		public static int PageCapacityNow(int tier) => tier <= 1 ? (PreHardmodeTier ? 4 : 3) : PageCapacity[Math.Clamp(tier, 2, 8) - 1];

		public static int CastsPerReleaseFor(int tier) => CastsPerRelease[Math.Clamp(tier, 1, 8) - 1];

		public static int ReleaseBaseDelayFor(int tier) => ReleaseBaseDelay[Math.Clamp(tier, 1, 8) - 1];

		public static int PageHeadSlotsFor(int tier) => PageHeadSlots[Math.Clamp(tier, 1, 8) - 1];

		public static int PageTriggerDepthFor(int tier) => PageTriggerDepth[Math.Clamp(tier, 1, 8) - 1];

		/// <summary>T (m3-glyph-combo 3.7): the single-target arrangement multiplier's ceiling, same at every tier (已定问题 1).</summary>
		public const float ArrangeCap = 1.61f;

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

		/// <summary>
		/// σ(s, D) (m3-glyph-combo 3.6): charging is DPS-neutral per <paramref name="releaseDelay"/> (D, this release's own
		/// tick count), not per the fixed <see cref="UseTime"/> any more. Reuses <see cref="StageTicks"/> (H) and
		/// <see cref="StageDamage"/> (σmax) so a single-sentence release (D always ≤ <see cref="UseTime"/>, m3-glyph-combo
		/// 3.6) lands on exactly the old per-stage multiplier: the σmax cap is what makes that true, not the division itself.
		/// </summary>
		public static float StageFactor(int stage, int releaseDelay)
		{
			float d = Math.Max(1, releaseDelay);
			if (stage >= 4) // M3-g5 超载: the 4th stage, same shape: (D + held ticks) / D, capped at x6.0
				return Math.Min((d + OverloadTicks) / d, OverloadDamage);
			int i = Math.Clamp(stage, 1, 3) - 1;
			return Math.Min((d + StageTicks[i]) / d, StageDamage[i]);
		}

		/// <summary>Per-cast mana factor of stage 1..4 (stage 4 = 超载, x5.0).</summary>
		public static float StageManaOf(int stage) => stage >= 4 ? OverloadMana : StageMana[Math.Clamp(stage, 1, 3) - 1];

		/// <summary>Stage reached after holding <paramref name="chargeTicks"/>; 4 only when the page carries 超载 (<paramref name="overload"/>).</summary>
		public static int StageFor(int chargeTicks, bool overload) => overload && chargeTicks >= OverloadTicks ? 4 : StageFor(chargeTicks);

		// ---- forms ----
		/// <summary>所有现有形的延迟 (m3-glyph-combo 2.2): 10 ticks; every existing effect / enhancement is 0. A new form added
		/// later (m3-systems 5.2: ray, orbit, summon) sets its own value via <see cref="GlyphDef.Delay"/>.</summary>
		public const int FormDelayTicks = 10;

		// ---- M3-g3 (m3-glyph-combo 2.3, 6.1): control / trigger glyphs and their runtime caps ----
		/// <summary>定时 (m3-glyph-combo 2.3): ticks after cast before a bolt carrying it releases its sub-clause.</summary>
		public const int TimerTicks = 30;
		/// <summary>每发触发上限 (m3-glyph-combo 6.1): at most this many sub-clauses may fire from one release.</summary>
		public const int TriggerPerRelease = 6;
		/// <summary>每人每秒触发上限 (m3-glyph-combo 6.1): at most this many sub-clauses may fire per player per second.</summary>
		public const int TriggerPerSecond = 20;
		/// <summary>一发打一个 Boss 的上限 (m3-glyph-combo 6.1, 已定问题 4): a fraction of the target's max life.</summary>
		public const float BossBurstShare = 0.10f;
		/// <summary>Below this max life a target is not "a Boss" for <see cref="BossBurstShare"/>'s purposes (m3-glyph-combo 6.1).</summary>
		public const int BossBurstMinLife = 2000;

		// ---- M3-g5 / T2-G: seal slot, 4 seals, 4 forms / enhancements, 6 effects (m3-glyph-combo 2.3, m3-systems 5.2). All [estimate]. ----

		/// <summary>印位 per page by binding tier 1-8 (m3-glyph-combo 5: 0 / 0 / 0 / 1 / 1 / 1 / 2 / 2; tier 4 is 铜阶 = H1).</summary>
		public static readonly int[] SealSlots = { 0, 0, 0, 1, 1, 1, 2, 2 };

		/// <summary>Most seal slots one page can ever have (the save keeps this many bytes per page, so a raised tier never needs a new save version).</summary>
		public const int MaxSealSlots = 2;

		public static int SealSlotsFor(int tier) => SealSlots[Math.Clamp(tier, 1, 8) - 1];

		/// <summary>回响 (m3-systems 5.2): chance per release to replay the whole release, delay in ticks (0.6 s), damage share. Expected +3% (6% x 50%), counted in the body-zone budget, not added to it.</summary>
		public const float EchoChance = 0.06f;
		public const int EchoDelayTicks = 36;
		public const float EchoDamage = 0.5f;

		/// <summary>超载: the 4th charge stage (m3-systems 5.2): held ticks, damage factor (single hit x6.0, DPS-neutral to within the cap), mana factor.</summary>
		public const int OverloadTicks = 120;
		public const float OverloadDamage = 6f;
		public const float OverloadMana = 5f;

		/// <summary>契约: casting costs this share of max life, is refused below <see cref="PactMinLife"/> of max life, never kills; damage bonus fed into the body zone (m3-systems 5.3.2).</summary>
		public const float PactLifeCost = 0.03f;
		public const float PactMinLife = 0.5f;
		public const float PactBodyBonus = 0.03f;

		// ---- M4 T2-B: ultimates, pool swallow, forbidden glyphs (m4-systems 2, 3). All [estimate], tuned in M5. ----

		/// <summary>终极字形 (m4-systems 3.2): cooldown 30 s; it fires on the next release held to this stage or more (stage 3, or the 4th of 超载).</summary>
		public const int UltimateCooldownTicks = 1800;
		public const int UltimateMinStage = 3;
		/// <summary>Damage of one ultimate = 3 s of the book's output at the arrangement ceiling: W x (3 x 60 / UseTime) x T x zones (m4-systems 3.2). Spread over the hits of its shape.</summary>
		public const float UltimateSeconds = 3f;
		/// <summary>Each ultimate deals at most this share of a Boss's max life ("6%" of chosen-design 4.7), on top of the same release's 10% ledger (the smaller of the two wins, review M10).</summary>
		public const float UltimateBossShare = 0.06f;

		/// <summary>The four shapes (m4-systems 3.2). Hits one target can take from one cast: the damage is divided by it.</summary>
		public const int SunfallHits = 6, SunfallLife = 110, SunfallArm = 24, SunfallHitTicks = 10;
		public const float SunfallHalfWidth = 16f * 3f, SunfallHeight = 16f * 44f, SunfallSkyGap = 16f * 30f;
		public const int ShatterShards = 16, ShatterLife = 60;
		public const float ShatterSpeed = 7.5f, ShatterHomeRange = 16f * 25f;
		public const int NebulaPullTicks = 120, NebulaBlastTicks = 8;
		public const float NebulaPullRadius = 16f * 20f, NebulaBlastRadius = 16f * 8f, NebulaPullSpeed = 9f;
		public const int StarfallStars = 5;
		public const float StarfallSpread = 16f * 12f, StarfallSpeed = 26f, StarfallBlastRadius = 16f * 4f;

		/// <summary>吞池 (m4-systems 2.4): the share of a cast's price the pool pays; the pool must be within <see cref="PoolSwallowRange"/> and the server accepts a payer within <see cref="PoolPayServerRange"/> (4 tiles of slack).</summary>
		public const float PoolSwallowShare = 0.20f;
		public const float PoolSwallowRange = 16f * 8f, PoolPayServerRange = 16f * 12f;
		/// <summary>The client only counts on a pool holding at least this much; a pool the server reported empty is left alone for <see cref="PoolEmptyTicks"/>.</summary>
		public const int PoolSwallowMinStored = 30, PoolEmptyTicks = 300, PoolPayInterval = 60;

		/// <summary>禁忌 (m4-systems 1.2, 2.2): insight a cast of each forbidden glyph adds; the sum of one minute is capped at <see cref="InsightPerMinuteCap"/>.</summary>
		public static float ForbiddenInsight(GlyphId id) => id switch {
			GlyphId.Rewind => 2f,
			GlyphId.VoidStep => 3f,
			GlyphId.Blindcrowd => 1f,
			GlyphId.SoulEat => 1f,
			GlyphId.Eclipse => 3f,
			GlyphId.NameSeal => 1f,
			_ => 0f,
		};
		public const float InsightPerMinuteCap = 6f;
		/// <summary>溢档 (insight tier 3): a cast with a forbidden glyph costs this share of max life, and is refused below <see cref="OverflowMinLife"/> of it (m4-systems 1.3).</summary>
		public const float OverflowLifeCost = 0.03f, OverflowMinLife = 0.30f;

		/// <summary>逆时: replay delay, damage share, and the caster's slow after the replay (m4-systems 2.2).</summary>
		public const int RewindDelayTicks = 180, RewindSlowTicks = 60;
		public const float RewindDamage = 0.5f, RewindSlow = 0.8f;
		/// <summary>虚步: flight length (30 tiles at the shot's speed), speed, chaos state ticks, and the share of max life a second jump during it costs.</summary>
		public const float VoidStepSpeed = 16f, VoidStepRange = 16f * 30f;
		public const int VoidStepChaosTicks = 180;
		public const float VoidStepChaosCost = 0.10f;
		/// <summary>群盲: confusion on a non-Boss, ticks (2 s).</summary>
		public const int BlindTicks = 120;
		/// <summary>噬灵: a wisp lives 8 s, gives this much mana (through the 7.4 mana-regen budget) and at most this many are taken per second.</summary>
		public const int SoulWispTicks = 480, SoulWispMana = 5, SoulWispPerSecond = 2, SoulWispMax = 24;
		/// <summary>星蚀: ticks to rise, ticks of the column, ticks between hits, radius, and the quiet after it (no natural mana regen).</summary>
		public const int EclipseArm = 24, EclipseLife = 180, EclipseHitTicks = 20, EclipseRegenDelay = 180;
		public const int EclipseHits = EclipseLife / EclipseHitTicks;
		public const float EclipseRadius = 16f * 4f, EclipseHeight = 16f * 14f;
		/// <summary>名之缄: each point of mana becomes this much life; never below <see cref="NameSealMinLife"/> of max life, never lethal.</summary>
		public const float NameSealLifePerMana = 0.5f, NameSealMinLife = 0.30f;

		/// <summary>射线: hits per target (the beam hits every <see cref="RayHitTicks"/> ticks while it lives) and how long it lives, by stage.</summary>
		public const int RayHitTicks = 5;
		public static int RayHits(int stage) => 2 + 2 * Math.Clamp(stage, 1, 3);
		public static int RayLife(int stage) => RayHits(stage) * RayHitTicks;
		/// <summary>Beam reach in pixels (20 tiles) and half-width.</summary>
		public const float RayLength = 16f * 20f;
		public const float RayWidth = 14f;

		/// <summary>环绕: life by stage, rune count, orbit radius in pixels, per-target hit interval. Hits per target = life / interval.</summary>
		public static int OrbitLife(int stage) => 120 + 60 * Math.Clamp(stage, 1, 3);
		public static int OrbitRunes(int stage) => 2 + Math.Clamp(stage, 1, 3);
		public const float OrbitRadius = 16f * 3.5f;
		public const int OrbitHitTicks = 15;

		/// <summary>召唤: the familiar's life (6 s), time between its shots and how many shots that is; each shot is 1/<see cref="FamiliarShots"/> of the sentence's damage.</summary>
		public const int FamiliarLife = 360;
		public const int FamiliarInterval = 40;
		public const int FamiliarShots = 9;
		public const float FamiliarRange = 16f * 22f;

		// ---- the six new effects ----
		/// <summary>霜凝: slow share and duration; a second hit while still frosted freezes a normal enemy once per <see cref="FrostCoolTicks"/>.</summary>
		public const float FrostSlow = 0.35f, FrostBossSlow = 0.1f;
		public static int FrostTicks(int stage) => 150 + 60 * stage;
		public const int FrostFreezeTicks = 30, FrostCoolTicks = 360;
		/// <summary>雾隐: contact damage of a misted enemy x0.75 (boss x0.9), duration; the caster's aggro -300 for the same time.</summary>
		public const float MistDamage = 0.75f, MistBossDamage = 0.9f;
		public static int MistTicks(int stage) => 150 + 60 * stage;
		public const int MistAggro = 300;
		/// <summary>晶刺: ticks until the spikes rise, how long they pin a normal enemy (boss: <see cref="ThornBossSlow"/>).</summary>
		public const int ThornFuseTicks = 30, ThornPinTicks = 36;
		public const float ThornBossSlow = 0.15f;
		/// <summary>腐朽: duration, defense lost right away, then +1 every <see cref="DecayStepTicks"/> ticks, at most <see cref="DecayMaxDefense"/>.</summary>
		public static int DecayTicks(int stage) => 240 + 60 * stage;
		public const int DecayStartDefense = 2, DecayMaxDefense = 10, DecayStepTicks = 45;
		/// <summary>雷殛: how long the charge lasts; the next hit arcs to up to <see cref="ThunderTargets"/> other enemies in range for this share of that hit, not on the hit enemy itself.</summary>
		public static int ThunderTicks(int stage) => 180 + 60 * stage;
		public const float ThunderShare = 0.25f, ThunderRadius = 16f * 6f;
		public const int ThunderTargets = 2;
		/// <summary>灵缚: duration and the leash radius around where the enemy was bound (boss: slowed instead).</summary>
		public static int BindTicks(int stage) => 120 + 60 * stage;
		public const float BindRadius = 16f * 5f, BindBossSlow = 0.1f;

		/// <summary>
		/// 转魔 (m3-systems 5.2: "按书芯魔素附加该魔素的状态效果"): the status effect glyph a book core of this aspect adds to every sentence of
		/// the page; <see cref="GlyphId.None"/> for an aspect with none. Status effects only: no heal, dig or purify.
		/// </summary>
		public static GlyphId ConvertGlyph(int aspect) => aspect switch {
			0 or 8 => GlyphId.Ignite,        // fire, 熔
			1 => GlyphId.Freeze,             // water
			2 => GlyphId.Shatter,            // earth
			3 => GlyphId.Gust,               // air
			4 or 9 => GlyphId.Root,          // 生, 育
			5 => GlyphId.Corrode,            // 虚
			6 or 14 => GlyphId.Light,        // 律, 光
			7 => GlyphId.Disrupt,            // 乱
			M3GIds.AspectMist => GlyphId.Mist,
			M3GIds.AspectCrystalline => GlyphId.Thorn,
			M3GIds.AspectDecay => GlyphId.Decay,
			M3GIds.AspectStorm => GlyphId.Thunder,
			M3GIds.AspectSpirit => GlyphId.Bind,
			M3GIds.AspectFrost => GlyphId.Frost,
			_ => GlyphId.None,
		};

		/// <summary>Damage multiplier of the form (whole cast, before splitting into several projectiles).</summary>
		public static float FormDamage(GlyphId form) => form switch {
			GlyphId.Bolt => 1f,
			GlyphId.Touch => 1.35f,  // short range
			GlyphId.Self => 1.2f,    // spread over the pulses of the aura
			GlyphId.Strike => 1.4f,  // delayed, needs aim
			GlyphId.Foot => 1.3f,    // fixed spot, 3 pulses
			GlyphId.Ray => 1.2f,     // M3-g5: spread over RayHits(stage) hits, like the aura's pulses
			GlyphId.Orbit => 1.2f,   // M3-g5: spread over life / OrbitHitTicks hits
			GlyphId.Summon => 1.2f,  // M3-g5: spread over FamiliarShots shots
			GlyphId.VoidStep => 0.6f, // M4 T2-B (m4-systems 2.2): one point of void, the jump is its reward
			GlyphId.Eclipse => 3.6f,  // M4 T2-B: the whole column counted as 3.6 units of 22 ticks (1.2 form x 3 s), spread over EclipseHits hits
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

		/// <summary>
		/// Most projectiles a chain can make at stage 3 (shown in the book; A.4 "算出本链最大弹幕数"; also what
		/// <see cref="Casting.GlyphPage.Check"/> rule 9 sums per release). M3-g4 (引雷): a Chain enhancement's very
		/// first jump may land on a marked enemy and get +1 (<see cref="Content.Glyphs.GlyphArcProj.Jump"/>), once
		/// per primary projectile — counted here too, so this estimate never undershoots what a release can actually produce.
		/// </summary>
		public static int MaxProjectiles(SpellChain chain)
		{
			int p = Math.Min(ProjectileCount(chain.Form, 3), MaxProjectilesPerCast);
			int total = p + p * ChildrenPerPrimary(chain, p);
			if (chain.Has(GlyphId.Chain))
				total += p;
			return Math.Min(total, MaxProjectilesPerCast);
		}

		// ---- M3-g4 (m3-glyph-combo 3.10, 10 step 4): 配伍反应 — numbers only, GlyphReactions.cs applies them ----
		/// <summary>浸湿+冰冻=冻结: 普通敌人定身 (vanilla Frozen debuff) 的 ticks.</summary>
		public const int ReactionFreezeTicks = 60;
		/// <summary>浸湿+冰冻=冻结: Boss 改为减速, ticks.</summary>
		public const int ReactionSlowTicks = 90;
		/// <summary>浸湿+冰冻=冻结: Boss 的减速幅度 (这条反应专属, 比普通冰冻/浸湿自带的 Boss 减速更深一点).</summary>
		public const float ReactionBossSlow = 0.15f;
		/// <summary>浸湿+点燃=蒸腾: 溅射给其他敌人的伤害, 占这一下伤害的比例.</summary>
		public const float VaporShare = 0.3f;
		public const float VaporRadius = 16f * 4f;
		/// <summary>点燃+疾风=燎原: 点燃半径、最多波及的其他敌人数、着火 ticks (design 3.10 写的是固定 180, 不随蓄力段数变化).</summary>
		public const float WildfireRadius = 16f * 6f;
		public const int WildfireMaxTargets = 4;
		public const int WildfireTicks = 180;
		/// <summary>腐蚀+碎裂=溃甲: 普通敌人额外减防 (8 -> 12), ticks; Boss 不变 (design 3.10).</summary>
		public const int CorrodeShatterExtraDefense = 4;
		public const int CorrodeShatterTicks = 150;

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

		/// <summary>M3 评审必改 5 (m3-glyph-combo 2.3/3.7): 疾 = 弹速 x1.5、伤害 x0.9; 重 = 弹速 x0.8、伤害 x1.25.</summary>
		public const float HasteDamage = 0.9f;
		public const float HasteSpeed = 1.5f;
		public const float HeavyDamage = 1.25f;
		public const float HeavySpeed = 0.8f;

		/// <summary>r_i of one sentence: form multiplier times each damage modifier it carries (延时, 疾, 重). The single place every damage / arrangement number reads r from.</summary>
		public static float DamageRatio(SpellChain c)
		{
			float r = FormDamage(c.Form);
			if (c.Has(GlyphId.Delay))
				r *= DelayDamage;
			if (c.Has(GlyphId.Haste))
				r *= HasteDamage;
			if (c.Has(GlyphId.Heavy))
				r *= HeavyDamage;
			return r;
		}

		/// <summary>Projectile speed factor of a sentence (疾/重); 1 when it carries neither.</summary>
		public static float SpeedFactor(SpellChain c) => (c.Has(GlyphId.Haste) ? HasteSpeed : 1f) * (c.Has(GlyphId.Heavy) ? HeavySpeed : 1f);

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
