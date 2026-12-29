using ArcaneResonance.Content.Ritual;
using ArcaneResonance.Content.Ritual.Arcana.Golem;
using Terraria.ID;

namespace ArcaneResonance.Content.Codex
{
	public static partial class CodexData
	{
		/// <summary>
		/// M4 arcanum Golem ancient brick writ (T4-a) (M4 plan 2.2 0-12): its page. Text in Localization/*_Mods.ArcaneResonance.Codex.M4ArcanaGolem.hjson (TextPrefix "M4ArcanaGolem").
		/// arcana.golem is led out of arcana.overview and arcana.plantera (added below, the pages are in older files). It opens with the arcanum's research (set when the player
		/// has scanned a Lihzahrd altar or brick, see GolemScanGate) or with the sigil in the bag. P on the Golem, its head, its fists or the sigil opens it.
		/// </summary>
		private static void M4ArcanaGolem()
		{
			E("arcana.golem", "arcana").TextPrefix("M4ArcanaGolem")
				.Locked(Any(R(GolemEdictRite.ArcanumId), Owned<LihzahrdEdictSigil>()))
				.Item<LihzahrdEdictSigil>()
				.Npc(NPCID.Golem).Npc(NPCID.GolemHead).Npc(NPCID.GolemFistLeft).Npc(NPCID.GolemFistRight).Npc(NPCID.GolemHeadFree)
				.Diagram(RiteKind.GolemBrickWrit).See("arcana.plantera", "arcana.prime", "arcana.signature", "alchemy.crystal_aspects", "rite.pedestal");

			// Names the text may use as links: the page opens from a click on these words.
			CodexIndex.RegisterAlias("arcana.golem", "古砖密令", "古砖密令秘印", "石巨人");

			// Leads in from the older pages (the three-state codex shows a locked page only when an open page mentions it).
			CodexRegistry.Get("arcana.overview")?.See("arcana.golem");
			CodexRegistry.Get("arcana.plantera")?.See("arcana.golem");
		}
	}
}
