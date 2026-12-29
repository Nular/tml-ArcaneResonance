using ArcaneResonance.Content.Ritual;
using ArcaneResonance.Content.Ritual.Arcana.GearLock;
using Terraria.ID;

namespace ArcaneResonance.Content.Codex
{
	public static partial class CodexData
	{
		/// <summary>
		/// M3 arcanum GearLock (Skeletron Prime, T4-a): its page, text in Localization/*_Mods.ArcaneResonance.Codex.M3ArcanaGearLock.hjson (TextPrefix).
		/// Where it is led out of (round3-plan 2.1, three states): arcana.prime by arcana.overview (added below, the page is in a shared file).
		/// Opens with the arcanum's research or with the sigil in the bag; Prime and its four arms jump here with P.
		/// </summary>
		private static void M3ArcanaGearLock()
		{
			E("arcana.prime", "arcana").TextPrefix("M3ArcanaGearLock")
				.Locked(Any(R(GearLockRite.ArcanumId), Owned<GearLockSigil>()))
				.Item<GearLockSigil>().Npc(NPCID.SkeletronPrime).Npc(NPCID.PrimeCannon).Npc(NPCID.PrimeSaw).Npc(NPCID.PrimeVice).Npc(NPCID.PrimeLaser)
				.Diagram(RiteKind.GearLock).See("arcana.signature", "alchemy.crystal_aspects");

			// Lead-in from the older page (the three-state codex shows a locked page only when an open page mentions it).
			CodexRegistry.Get("arcana.overview")?.See("arcana.prime");
		}
	}
}
