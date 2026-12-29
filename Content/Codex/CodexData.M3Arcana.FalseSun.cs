using ArcaneResonance.Content.Ritual;
using ArcaneResonance.Content.Ritual.Arcana.FalseSun;
using Terraria.ID;

namespace ArcaneResonance.Content.Codex
{
	public static partial class CodexData
	{
		/// <summary>
		/// M3 arcanum FalseSun (the solar eclipse, T5-a): its page, text in Localization/*_Mods.ArcaneResonance.Codex.M3ArcanaFalseSun.hjson (TextPrefix).
		/// Where it is led out of (round3-plan 2.1, three states): arcana.eclipse by arcana.overview and arcana.twins (the shared-pedestal sister page).
		/// Opens with the arcanum's research or with the sigil in the bag; Mothron and its egg jump here with P.
		/// </summary>
		private static void M3ArcanaFalseSun()
		{
			E("arcana.eclipse", "arcana").TextPrefix("M3ArcanaFalseSun")
				.Locked(Any(R(FalseSunRite.ArcanumId), Owned<FalseSunSigil>()))
				.Item<FalseSunSigil>().Npc(NPCID.Mothron).Npc(NPCID.MothronEgg).Npc(NPCID.MothronSpawn)
				.Diagram(RiteKind.FalseSun).See("arcana.signature", "arcana.twins");

			// Lead-in from the older pages (the three-state codex shows a locked page only when an open page mentions it).
			CodexRegistry.Get("arcana.overview")?.See("arcana.eclipse");
			CodexRegistry.Get("arcana.twins")?.See("arcana.eclipse");
		}
	}
}