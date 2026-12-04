using System;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Common.Research;
using Microsoft.Xna.Framework;
using Terraria;

namespace ArcaneResonance.Common.Data
{
	/// <summary>
	/// Any item that carries one grown crystal (B's ArcaneCrystal implements it).
	/// A and C read crystals through this, so they never reference Content.Alchemy types (plan-review 1.2).
	/// </summary>
	public interface ICrystalCarrier
	{
		CrystalData Data { get; }
	}

	/// <summary>
	/// 书芯 (chosen-design 9, 7.3): a glyph book holds one crystal. The crystal decides
	///   - mana: glyphs whose aspect is in the crystal cost <see cref="SameAspectManaMultiplier"/> mana;
	///   - body zone: up to <see cref="MaxBodyBonus"/> from tier and quality (the whole body zone is capped at x1.25 by A);
	///   - main colour of the spells.
	/// A calls these; B only grows the crystal. All balance numbers of the book core live here.
	/// </summary>
	public static class BookCore
	{
		public const float SameAspectManaMultiplier = 0.9f;

		/// <summary>Book core share of the body zone (本体区 x1.25 also holds research level, slots and charge).</summary>
		public const float MaxBodyBonus = 0.08f;

		/// <summary>Lowest tier a book core accepts (tier 1 crystals do not exist as items).</summary>
		public const int MinTier = 2;

		/// <summary>True when the player has researched book cores (A unlocks <see cref="ResearchIds.CrystalBookCore"/>).</summary>
		public static bool CanUse(Player player) => player != null && player.Arcane().IsUnlocked(ResearchIds.CrystalBookCore);

		/// <summary>Reads the crystal of an item that may be a book core. False for anything else or a too-low tier.</summary>
		public static bool TryGet(Item item, out CrystalData core)
		{
			core = item?.ModItem is ICrystalCarrier c ? c.Data : default;
			return !core.IsEmpty && core.Tier >= MinTier;
		}

		/// <summary>Mana cost multiplier for a glyph of the given aspect (the trait columns of <see cref="ManaCut"/> included).</summary>
		public static float ManaMultiplier(in CrystalData core, int glyphAspect, bool nearPool = false) =>
			1f - ManaCut(core, core.Has(glyphAspect), nearPool);

		/// <summary>
		/// Mana cut of a book core as a fraction (0.10 = -10%), before the mod-wide 35% cap (ArcaneLimits.ClampManaCut, the caller clamps).
		/// <paramref name="sameAspect"/>: a glyph of the sentence has an aspect the crystal has. 共鸣 makes that cut -15% (it replaces the -10%, it does not add);
		/// 汲池 adds -5% while the caster stands at a mana pool (<paramref name="nearPool"/>), with or without a same-aspect glyph.
		/// Not wired into SpellCaster.CoreCut here (Content/Glyphs is group G's): see docs/dev/m3/t2-e.md, "需集成".
		/// </summary>
		public static float ManaCut(in CrystalData core, bool sameAspect, bool nearPool = false)
		{
			if (core.IsEmpty)
				return 0f;
			float cut = 0f;
			if (sameAspect)
				cut = core.TraitValue == CrystalTrait.Resonance ? CrystalTraits.ResonanceBookManaCut : 1f - SameAspectManaMultiplier;
			if (nearPool && core.TraitValue == CrystalTrait.PoolDraw)
				cut += CrystalTraits.PoolDrawBookManaCut;
			return cut;
		}

		/// <summary>固灵: what a cast adds to the cell's dissonance is multiplied by this (0.60), else 1.</summary>
		public static float DissonanceMult(in CrystalData core) =>
			!core.IsEmpty && core.TraitValue == CrystalTrait.Fixation ? CrystalTraits.FixationBookDissonanceMult : 1f;

		/// <summary>回环: the chance (0.06) that a cast of the last charge stage costs no mana, else 0. The roll is the caller's (client, once per cast).</summary>
		public static float FreeCastChance(in CrystalData core) =>
			!core.IsEmpty && core.TraitValue == CrystalTrait.Loop ? CrystalTraits.LoopBookFreeChance : 0f;

		/// <summary>明辉: the time one charge stage takes is multiplied by this (0.90), else 1. Damage neutral: the caller scales the stage damage by the inverse.</summary>
		public static float StageTimeMult(in CrystalData core) =>
			!core.IsEmpty && core.TraitValue == CrystalTrait.Radiance ? CrystalTraits.RadianceBookStageTimeMult : 1f;

		/// <summary>厚重: the slowdown of the caster while charging (fraction of speed lost): 0.10 with the trait, 0.20 without it.</summary>
		public static float ChargeSlow(in CrystalData core) =>
			!core.IsEmpty && core.TraitValue == CrystalTrait.Heft ? CrystalTraits.HeftBookChargeSlowWith : CrystalTraits.HeftBookChargeSlow;

		/// <summary>
		/// Body-zone bonus as a fraction (0.08 = +8%). Tier 2 gives up to half, tier 3 the full amount, tier 4 +12% (<see cref="CrystalTraits.BookCoreTier4Bonus"/>,
		/// x1.5 of tier 3, plain or complex alike); quality scales from 50% (q 0) to 100% (q 100). Example: T3 Q80 = 0.08 x 1 x 0.9 = +7.2%, T4 Q80 = +10.8%.
		/// </summary>
		public static float BodyBonus(in CrystalData core)
		{
			if (core.IsEmpty || core.Tier < MinTier)
				return 0f;
			float tierPart = core.Tier >= CrystalData.MaxTier ? CrystalTraits.BookCoreTier4Bonus / MaxBodyBonus
				: core.Tier >= CrystalData.MaxGrowTier ? 1f : 0.5f;
			float qualityPart = 0.5f + Math.Clamp((int)core.Quality, 0, CrystalData.MaxQuality) / (2f * CrystalData.MaxQuality);
			return MaxBodyBonus * tierPart * qualityPart;
		}

		/// <summary>Main spell colour.</summary>
		public static Color MainColor(in CrystalData core) => core.Color;
	}
}
