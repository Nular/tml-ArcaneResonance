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

		/// <summary>Mana cost multiplier for a glyph of the given aspect.</summary>
		public static float ManaMultiplier(in CrystalData core, int glyphAspect) =>
			core.Has(glyphAspect) ? SameAspectManaMultiplier : 1f;

		/// <summary>
		/// Body-zone bonus as a fraction (0.08 = +8%). Tier 2 gives up to half, tier 3 the full amount;
		/// quality scales from 50% (q 0) to 100% (q 100). Example: T3 Q80 = 0.08 x 1 x 0.9 = +7.2%.
		/// </summary>
		public static float BodyBonus(in CrystalData core)
		{
			if (core.IsEmpty || core.Tier < MinTier)
				return 0f;
			float tierPart = core.Tier >= CrystalData.MaxGrowTier ? 1f : 0.5f;
			float qualityPart = 0.5f + Math.Clamp((int)core.Quality, 0, CrystalData.MaxQuality) / (2f * CrystalData.MaxQuality);
			return MaxBodyBonus * tierPart * qualityPart;
		}

		/// <summary>Main spell colour.</summary>
		public static Color MainColor(in CrystalData core) => core.Color;
	}
}
