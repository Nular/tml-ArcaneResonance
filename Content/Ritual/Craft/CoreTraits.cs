using System;
using ArcaneResonance.Common.Data;

namespace ArcaneResonance.Content.Ritual.Craft
{
	/// <summary>
	/// The rite-core column of the crystal traits (m3-systems 5.6.7, numbers in the frozen <see cref="CrystalTraits"/>): what a crystal with a trait
	/// does when it sits in the rite core (阵心). Pure functions of the core crystal; 明辉 and 厚重 have no rite-core effect.
	/// The call sites are in files that are the integrator's (RiteDiagram, RiteCore, RitualNet, SigilSystem / CounterKit), so they are listed in
	/// docs/dev/m3/t2-e.md under "需集成" with the exact line each one replaces; this class is the one place the numbers are read.
	/// </summary>
	public static class CoreTraits
	{
		/// <summary>共鸣: the duration of the counter a sigil from this core makes is multiplied by this (1.10), else 1.</summary>
		public static float CounterDurationMult(in CrystalData core) =>
			Is(core, CrystalTrait.Resonance) ? CrystalTraits.ResonanceCoreCounterMult : 1f;

		/// <summary>固灵: the instability of the diagram is lowered by 1, not below 0 (<see cref="RiteCheck.Instability"/> after the mirror count).</summary>
		public static int InstabilityAfter(int instability, in CrystalData core) =>
			Is(core, CrystalTrait.Fixation) ? Math.Max(0, instability - CrystalTraits.FixationCoreInstabilityCut) : instability;

		/// <summary>回环: the share of the offerings a failed rite gives back, 0.5 normally, 0.75 with the trait (design: +25% of the full offerings).</summary>
		public static float FailRefundFraction(in CrystalData core, float baseFraction = 0.5f) =>
			Is(core, CrystalTrait.Loop) ? Math.Min(1f, baseFraction + CrystalTraits.LoopCoreFailRefundExtra) : baseFraction;

		/// <summary>汲池: building (the 20 mana of steadying a pedestal, RiteCoreTE.TendMana) is paid from a mana pool at the caster first.</summary>
		public static bool DrawsFromPoolFirst(in CrystalData core) => CrystalTraits.PoolDrawCoreFromPool && Is(core, CrystalTrait.PoolDraw);

		private static bool Is(in CrystalData core, CrystalTrait trait) => !core.IsEmpty && core.TraitValue == trait;
	}
}
