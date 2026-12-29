using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana
{
	internal static class ArcanaHit
	{
		/// <summary>Hostile NPCs that a sigil may select for a scripted effect.</summary>
		internal static bool Target(NPC npc) =>
			npc.active && !npc.friendly && !npc.townNPC && npc.lifeMax > 5 && !npc.dontTakeDamage && !npc.CountsAsACritter
			&& npc.type != NPCID.TargetDummy;

		/// <summary>Hits from the owner's client use vanilla's multiplayer strike sync.</summary>
		internal static void Strike(NPC npc, int damage, int hitDirection, DamageClass damageType)
		{
			if (damage > 0 && npc.active && !npc.dontTakeDamage && !npc.immortal)
				npc.SimpleStrikeNPC(damage, hitDirection, false, 0f, damageType);
		}
	}
}
