using ArcaneResonance.Content.Ritual;
using ArcaneResonance.Content.Ritual.Arcana.Pumpkin;
using Terraria.ID;

namespace ArcaneResonance.Content.Codex
{
	public static partial class CodexData
	{
		/// <summary>
		/// M4 arcanum Pumpkin Moon wet-wood curse (T5-a) (M4 plan 2.2 0-12): its page. Text in Localization/*_Mods.ArcaneResonance.Codex.M4ArcanaPumpkin.hjson (TextPrefix "M4ArcanaPumpkin").
		/// arcana.pumpkin is led out of arcana.overview and arcana.burst (added below, the pages are in older files). It opens with the arcanum's research (set when the player has
		/// scanned a Mourning Wood, see EventScanGate) or with the sigil in the bag. P on a Mourning Wood or the sigil opens it.
		/// </summary>
		private static void M4ArcanaPumpkin()
		{
			E("arcana.pumpkin", "arcana").TextPrefix("M4ArcanaPumpkin")
				.Locked(Any(R(WetWoodRite.ArcanumId), Owned<WetWoodSigil>()))
				.Item<WetWoodSigil>()
				.Npc(NPCID.MourningWood)
				.Diagram(RiteKind.WetWoodCurse).See("arcana.burst", "arcana.signature", "alchemy.crystal_aspects", "rite.pedestal");

			// Names the text may use as links: the page opens from a click on these words.
			CodexIndex.RegisterAlias("arcana.pumpkin", "湿木咒", "湿木咒秘印", "哀木", "南瓜月");

			// Leads in from the older pages (the three-state codex shows a locked page only when an open page mentions it).
			CodexRegistry.Get("arcana.overview")?.See("arcana.pumpkin");
			CodexRegistry.Get("arcana.burst")?.See("arcana.pumpkin");
		}
	}
}
