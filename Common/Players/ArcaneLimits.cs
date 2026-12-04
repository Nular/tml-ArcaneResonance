using System;
using Terraria;

namespace ArcaneResonance.Common.Players
{
	/// <summary>
	/// Non-damage caps of chosen-design 7.4, by stage (plan.md 2.2 #2). Every bonus from this mod goes through these.
	/// Sigil and ward short effects are not counted (7.4 "不含秘印的短时效果").
	/// </summary>
	public static class ArcaneLimits
	{
		/// <summary>Mana cost reduction from this mod, all sources together.</summary>
		public const float MaxManaCut = 0.35f;
		public const float MaxMoveSpeed = 0.20f;
		/// <summary>Life per second.</summary>
		public const float MaxLifeRegen = 4f;
		/// <summary>
		/// Mana per second a mana pool gives a nearby player, by stage (M3 T0, m3-systems 5.3.3): P0-P2 2, H1 4, H3 6.
		/// Pool-side regen only: <see cref="CastBudgetRegen"/> is the fixed rate of the spell mana-return budget.
		/// </summary>
		public static float MaxManaRegen => ArcaneZones.PoolRegenNow();
		/// <summary>Refill rate of the glyph Drain mana budget (GlyphPlayer). Does not follow the stage (round3-plan 5.2 #19).</summary>
		public const float CastBudgetRegen = 2f;
		/// <summary>Non-magic classes: gear and potion zones together.</summary>
		public const float NonMagicDamageCap = ArcaneZones.NonMagicCap;

		/// <summary>Damage reduction from this mod: before Wall of Flesh 8%, hardmode 12%, after the Lunatic Cultist 15%.</summary>
		public static float MaxDamageReduction()
		{
			if (NPC.downedAncientCultist || NPC.downedMoonlord)
				return 0.15f;
			if (Main.hardMode)
				return 0.12f;
			return 0.08f;
		}

		public static float ClampDamageReduction(float fraction) => Math.Clamp(fraction, 0f, MaxDamageReduction());

		public static float ClampManaCut(float fraction) => Math.Clamp(fraction, 0f, MaxManaCut);

		public static float ClampMoveSpeed(float fraction) => Math.Clamp(fraction, 0f, MaxMoveSpeed);

		public static float ClampLifeRegen(float perSecond) => Math.Clamp(perSecond, 0f, MaxLifeRegen);

		public static float ClampManaRegen(float perSecond) => Math.Clamp(perSecond, 0f, MaxManaRegen);
	}
}
