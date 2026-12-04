using System;
using Terraria;
using Terraria.ModLoader;

namespace ArcaneResonance.Common.Players
{
	/// <summary>
	/// The one place every non-damage bonus of this mod goes through (M4 plan 2.2 0-8, chosen-design 7.4, t6-review 3.9 t2-f).
	/// Before it, each source clamped itself to <see cref="ArcaneLimits"/> and then added to the vanilla field, so two sources
	/// could add up to twice the cap. Now every source adds its raw amount here and the sum is clamped once:
	///   damage reduction, move speed, life regen: the sum is clamped to the stage cap; the vanilla field (<c>endurance</c>, <c>moveSpeed</c>,
	///   <c>lifeRegen</c>) receives only the part of the sum that is new, so the result does not depend on which ModPlayer runs first;
	///   mana cost cut: it is NOT a player field, it is worked out when a spell is priced, so the accumulator only keeps the factors and
	///   offers the read-only <see cref="ManaCutNow"/> (the one reader is <c>SpellCaster</c>). Factors multiply (m4-systems 2.4):
	///   paid = price x (1 - cut_1) x (1 - cut_2) ..., total cut = 1 - paid / price, clamped to 35%.
	/// Short sigil and ward effects (<c>AbyssBand</c>, hearth fire and so on) stay outside, as chosen-design 7.4 says.
	/// </summary>
	public sealed class LimitAccumulator : ModPlayer
	{
		// Raw sums of this tick (reset in ResetEffects, which also resets the vanilla fields they write to).
		private float reduction, speed, regen;
		private int appliedRegenHalf;
		// Mana cut as "fraction you still pay": tick sources (pool swallow, pendants) multiply into keep, the cast being priced sets castCut.
		private float keep = 1f, castCut;

		/// <summary>Damage reduction of this mod this tick, after the cap.</summary>
		public float DamageReductionNow => ArcaneLimits.ClampDamageReduction(reduction);

		public float MoveSpeedNow => ArcaneLimits.ClampMoveSpeed(speed);

		/// <summary>Life per second, after the cap.</summary>
		public float LifeRegenNow => ArcaneLimits.ClampLifeRegen(regen);

		/// <summary>
		/// Mana cost cut as a fraction (0.2 = pays 80%), after the 35% cap: tick sources and the cast being priced combined by multiplication.
		/// The only reader is <c>SpellCaster</c> (acceptance 10 of M4 T0). Local player's own cast only.
		/// </summary>
		// With no tick source the cast's own cut passes through untouched, so M1-M3 prices are bit-for-bit the same.
		public float ManaCutNow => ArcaneLimits.ClampManaCut(keep == 1f ? castCut : 1f - keep * (1f - castCut));

		public override void ResetEffects()
		{
			reduction = speed = regen = 0f;
			appliedRegenHalf = 0;
			keep = 1f;
			castCut = 0f;
		}

		/// <summary>A source of damage reduction (a fraction, 0.05 = 5%). Call from PostUpdateEquips.</summary>
		public void AddDamageReduction(float fraction)
		{
			if (fraction <= 0f)
				return;
			float before = ArcaneLimits.ClampDamageReduction(reduction);
			reduction += fraction;
			Player.endurance += ArcaneLimits.ClampDamageReduction(reduction) - before;
		}

		/// <summary>A source of move speed (a fraction, 0.1 = +10%). Call from PostUpdateEquips.</summary>
		public void AddMoveSpeed(float fraction)
		{
			if (fraction <= 0f)
				return;
			float before = ArcaneLimits.ClampMoveSpeed(speed);
			speed += fraction;
			Player.moveSpeed += ArcaneLimits.ClampMoveSpeed(speed) - before;
		}

		/// <summary>A source of life regen in life per second. Call from UpdateLifeRegen (vanilla counts half points, this does the doubling).</summary>
		public void AddLifeRegen(float perSecond)
		{
			if (perSecond <= 0f)
				return;
			regen += perSecond;
			int half = (int)(ArcaneLimits.ClampLifeRegen(regen) * 2f);
			Player.lifeRegen += half - appliedRegenHalf;
			appliedRegenHalf = half;
		}

		/// <summary>
		/// A tick-long source of mana cost cut (0.2 = pays 80% of the price), multiplied into the others. Call from PostUpdateEquips.
		/// Nothing is written to the player; <see cref="ManaCutNow"/> reads it. Pool swallow and the pool pendant use this.
		/// </summary>
		public void AddManaCut(float fraction)
		{
			if (fraction > 0f)
				keep *= 1f - Math.Min(fraction, 1f);
		}

		/// <summary>
		/// Sets the cut of the cast being priced (book core cut or pool tuning cut: the larger of the two, as in M3), replacing the previous one.
		/// Pricing is done on the local player's client only, so a plain field is enough.
		/// </summary>
		public void SetCastManaCut(float fraction) => castCut = Math.Clamp(fraction, 0f, 1f);
	}

	public static class LimitAccumulatorExtensions
	{
		public static LimitAccumulator Limits(this Player player) => player.GetModPlayer<LimitAccumulator>();
	}
}
