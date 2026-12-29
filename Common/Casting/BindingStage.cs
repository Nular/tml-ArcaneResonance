using System;
using Terraria;

namespace ArcaneResonance.Common.Casting
{
	/// <summary>
	/// M3 S3c (design 5.7.2, 5.7.4 step 2): the world flag each rebinding tier needs, shared by the rite's
	/// <c>ExtraBlock</c> (Content/Ritual/RebindRiteTiers.cs) and the book's "下一阶" tooltip hint (GlyphBook.cs),
	/// so both read the same gate instead of two copies drifting apart.
	/// Index 0 = the gate to reach tier 2 (锡), ... index 6 = the gate to reach tier 8 (精粹).
	/// M4 T2-F: 金 (index 5) reads <c>NPC.downedTowerSolar</c>: checked in the decompiled tML 1.4.4.9 <c>NPC.cs</c> (field at line 943, set to true
	/// in the death handling of NPC type 517, the Solar Pillar, line 85348). Not checked: whether the world-data packet carries it to clients.
	/// 精粹 (index 6) reads <c>NPC.downedMoonlord</c> (set by <c>SetEventFlagCleared</c> for NPC 398); its rite (RiteKind.Rebind8) is in RebindRiteTiers.
	/// </summary>
	public static class BindingStage
	{
		public static readonly Func<bool>[] Gate = {
			() => NPC.downedSlimeKing || SpellBalance.PreHardmodeTier,                            // -> 2 锡阶
			() => NPC.downedBoss3,                                                                // -> 3 铁阶 (骷髅王)
			() => Main.hardMode,                                                                  // -> 4 铜阶
			() => NPC.downedMechBoss1 && NPC.downedMechBoss2 && NPC.downedMechBoss3,               // -> 5 汞阶
			() => NPC.downedPlantBoss,                                                            // -> 6 银阶
			() => NPC.downedAncientCultist && NPC.downedTowerSolar,                               // -> 7 金阶 (M4)
			() => NPC.downedMoonlord,                                                             // -> 8 精粹阶 (M4 T2-F)
		};

		/// <summary>True when the book can be rebound from <paramref name="tier"/> to tier+1 right now.</summary>
		public static bool NextOpen(int tier) => tier >= 1 && tier <= Gate.Length && Gate[tier - 1]();
	}
}
