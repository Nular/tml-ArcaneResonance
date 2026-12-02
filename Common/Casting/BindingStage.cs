using System;
using Terraria;

namespace ArcaneResonance.Common.Casting
{
	/// <summary>
	/// M3 S3c (design 5.7.2, 5.7.4 step 2): the world flag each rebinding tier needs, shared by the rite's
	/// <c>ExtraBlock</c> (Content/Ritual/RebindRiteTiers.cs) and the book's "下一阶" tooltip hint (GlyphBook.cs),
	/// so both read the same gate instead of two copies drifting apart.
	/// Index 0 = the gate to reach tier 2 (锡), ... index 6 = the gate to reach tier 8 (精粹).
	/// 精粹 (index 6) has no rite at all this round (design says "只登记数据"): its gate is Fail so the tooltip
	/// always shows "？" for it, matching "no way to get there yet".
	/// </summary>
	public static class BindingStage
	{
		public static readonly Func<bool>[] Gate = {
			() => NPC.downedSlimeKing,                                                           // -> 2 锡阶
			() => NPC.downedBoss3,                                                                // -> 3 铁阶 (骷髅王)
			() => Main.hardMode,                                                                  // -> 4 铜阶
			() => NPC.downedMechBoss1 && NPC.downedMechBoss2 && NPC.downedMechBoss3,               // -> 5 汞阶
			() => NPC.downedPlantBoss,                                                            // -> 6 银阶
			() => NPC.downedAncientCultist && NPC.downedTowerSolar,                               // -> 7 金阶 (M4)
			() => false,                                                                          // -> 8 精粹阶：无仪式，只登记数据
		};

		/// <summary>True when the book can be rebound from <paramref name="tier"/> to tier+1 right now.</summary>
		public static bool NextOpen(int tier) => tier >= 1 && tier <= Gate.Length && Gate[tier - 1]();
	}
}
