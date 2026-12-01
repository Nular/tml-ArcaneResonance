using Terraria;
using Terraria.ID;

namespace ArcaneResonance.Common
{
	/// <summary>
	/// The one "is this a boss fight NPC" check (M2-5b). Vanilla leaves boss = false on the Eater of Worlds segments and only
	/// sets NPCID.Sets.ShouldBeCountedAsBoss for its head, so npc.boss alone missed that fight.
	/// Use this for fight state (sigils, wards, codex, true names, rite blocking); balance checks such as "bosses resist
	/// push" keep npc.boss.
	/// </summary>
	public static class BossFight
	{
		public static bool Counts(NPC npc) => npc.boss || NPCID.Sets.ShouldBeCountedAsBoss[npc.type];
	}
}
