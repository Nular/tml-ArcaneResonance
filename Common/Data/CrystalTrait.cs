using System;
using Terraria.Localization;

namespace ArcaneResonance.Common.Data
{
	/// <summary>
	/// The six crystal traits of m3-systems 5.6.7 (淬晶 C3). A trait is one byte on <see cref="CrystalData.Trait"/>; 0 = none.
	/// Values are saved and sent as numbers, never renumber, only add.
	/// </summary>
	public enum CrystalTrait : byte
	{
		None = 0,
		/// <summary>共鸣</summary>
		Resonance = 1,
		/// <summary>固灵</summary>
		Fixation = 2,
		/// <summary>汲池</summary>
		PoolDraw = 3,
		/// <summary>回环</summary>
		Loop = 4,
		/// <summary>明辉</summary>
		Radiance = 5,
		/// <summary>厚重</summary>
		Heft = 6,
	}

	/// <summary>
	/// FROZEN in M3 round 3 T0 (round3-plan 0-5, review M6): the one place that holds the trait table, so T2-E (book core and rite
	/// core columns) and T2-F (inlay column) read the same numbers. Change a number here only through the integrator.
	/// Source: m3-systems 5.6.7, numbers are 【估算】. Stage indices are <c>ArcaneZones.Stage()</c> (3 = H1, 4 = H2, 5 = H3).
	/// Not here: how the quench rite (C3) is built, T2-E decides that; the catalyst item of each trait is listed in its doc line.
	/// </summary>
	public static class CrystalTraits
	{
		public const int Count = 6;

		/// <summary>Internal name: the enum name, also the localization segment.</summary>
		public static string InternalName(CrystalTrait trait) => trait.ToString();

		/// <summary>Texture of the trait mark (14x16, from docs/art/m3/Traits/). None has no icon (null).</summary>
		public static string IconPath(CrystalTrait trait) => trait == CrystalTrait.None ? null : $"ArcaneResonance/Content/UI/TraitMarks/T{(int)trait}";

		/// <summary>Full localization key of the name (zh-Hans / en-US file Localization/*_Mods.ArcaneResonance.Traits.hjson).</summary>
		public static string NameKey(CrystalTrait trait) => $"Mods.ArcaneResonance.Traits.{InternalName(trait)}.Name";

		/// <summary>Full localization key of one column line: column is "Book", "Inlay" or "Core". Empty text = the trait has nothing in that column.</summary>
		public static string LineKey(CrystalTrait trait, string column) => $"Mods.ArcaneResonance.Traits.{InternalName(trait)}.{column}";

		/// <summary>Localized name, or empty for None. Does not register keys, so tML never rewrites the hjson files.</summary>
		public static string Name(CrystalTrait trait) => trait == CrystalTrait.None ? "" : Language.GetTextValue(NameKey(trait));

		/// <summary>Localized text of one column, or empty when the key is missing.</summary>
		public static string Line(CrystalTrait trait, string column)
		{
			if (trait == CrystalTrait.None || !Language.Exists(LineKey(trait, column)))
				return "";
			return Language.GetTextValue(LineKey(trait, column));
		}

		/// <summary>A byte from a save or a packet to a known trait (unknown values become None).</summary>
		public static CrystalTrait Sanitize(int raw) => raw >= 0 && raw <= Count ? (CrystalTrait)raw : CrystalTrait.None;

		/// <summary>First stage index (ArcaneZones.Stage) at which the trait can be quenched: H1, H1, H2, H2, H3, H3.</summary>
		public static int MinStage(CrystalTrait trait) => trait switch {
			CrystalTrait.Resonance or CrystalTrait.Fixation => 3,
			CrystalTrait.PoolDraw or CrystalTrait.Loop => 4,
			CrystalTrait.Radiance or CrystalTrait.Heft => 5,
			_ => 0,
		};

		// ---- tier 4 (m3-systems 5.6.7 "阶 4 的数值") ----
		/// <summary>Book core body bonus of a tier 4 crystal: tier 3 = +8% (plain or complex alike), tier 4 = +12% (x1.5 of tier 3).</summary>
		public const float BookCoreTier4Bonus = 0.12f;
		/// <summary>An inlay crystal of tier 4 gives x1.25 of tier 3.</summary>
		public const float InlayTier4Mult = 1.25f;

		// ---- book core column (T2-E implements) ----
		/// <summary>共鸣: mana cost of a glyph with the core's aspect is -15% instead of -10% (replaces, not adds). Counts inside the 35% cut cap.</summary>
		public const float ResonanceBookManaCut = 0.15f;
		/// <summary>固灵: dissonance a cast adds to the cell x0.60 (-40%).</summary>
		public const float FixationBookDissonanceMult = 0.60f;
		/// <summary>汲池: extra mana cut next to a pool, -5% (inside the 35% cut cap).</summary>
		public const float PoolDrawBookManaCut = 0.05f;
		/// <summary>回环: a full-stage cast costs no mana with this chance.</summary>
		public const float LoopBookFreeChance = 0.06f;
		/// <summary>明辉: time per charge stage x0.90 (damage neutral: the stage damage is scaled so DPS does not change).</summary>
		public const float RadianceBookStageTimeMult = 0.90f;
		/// <summary>厚重: the slowdown while charging is -20% without it, -10% with it.</summary>
		public const float HeftBookChargeSlow = 0.20f, HeftBookChargeSlowWith = 0.10f;

		// ---- inlay column (T2-F implements) ----
		/// <summary>共鸣: effect numbers x1.15.</summary>
		public const float ResonanceInlayMult = 1.15f;
		/// <summary>固灵: cooldown of class C effects x0.70 (-30%).</summary>
		public const float FixationInlayCooldownMult = 0.70f;
		/// <summary>汲池: mana restored on a kill, +2.</summary>
		public const int PoolDrawInlayKillMana = 2;
		/// <summary>回环: cooldowns x0.90 (-10%).</summary>
		public const float LoopInlayCooldownMult = 0.90f;
		/// <summary>明辉: bolts and circles of the weapon are brighter (look only, no number).</summary>
		public const bool RadianceInlayVisualOnly = true;
		/// <summary>厚重: the numbers of the G3 and G7 effects x1.30.</summary>
		public const float HeftInlayG3G7Mult = 1.30f;

		// ---- rite core column (T2-E implements; Radiance and Heft have none) ----
		/// <summary>共鸣: counter duration x1.10.</summary>
		public const float ResonanceCoreCounterMult = 1.10f;
		/// <summary>固灵: instability -1 (at least 0).</summary>
		public const int FixationCoreInstabilityCut = 1;
		/// <summary>汲池: building draws mana from a pool nearby first (a switch, no number).</summary>
		public const bool PoolDrawCoreFromPool = true;
		/// <summary>回环: when a rite fails, give back this much more of the offerings (a share of the full offerings).</summary>
		public const float LoopCoreFailRefundExtra = 0.25f;
	}
}
