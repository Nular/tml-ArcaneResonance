using ArcaneResonance.Content.Ritual;
using ArcaneResonance.Content.Ritual.Arcana.Frost;
using Terraria.ID;

namespace ArcaneResonance.Content.Codex
{
	public static partial class CodexData
	{
		/// <summary>
		/// M4 arcanum Frost Moon hearth core (T5-a) (M4 plan 2.2 0-12): its page. Text in Localization/*_Mods.ArcaneResonance.Codex.M4ArcanaFrost.hjson (TextPrefix "M4ArcanaFrost").
		/// arcana.frost is led out of arcana.overview, arcana.ward and arcana.deerclops (added below, the pages are in older files; the Deerclops page is the design's "炉心篝火用过后给出提示").
		/// It opens with the arcanum's research (set when the player has scanned the Ice Queen, see EventScanGate). A ward has no item. P on the Ice Queen opens it.
		/// </summary>
		private static void M4ArcanaFrost()
		{
			E("arcana.frost", "arcana").TextPrefix("M4ArcanaFrost")
				.Locked(R(FrostHearthRite.ArcanumId))
				.Npc(NPCID.IceQueen)
				.Diagram(RiteKind.FrostHearth).See("arcana.deerclops", "arcana.ward", "arcana.signature", "alchemy.crystal_aspects", "rite.pedestal");

			// Names the text may use as links: the page opens from a click on these words.
			CodexIndex.RegisterAlias("arcana.frost", "炉心", "炉心镇印", "冰雪女王", "霜月");

			// Leads in from the older pages (the three-state codex shows a locked page only when an open page mentions it).
			CodexRegistry.Get("arcana.overview")?.See("arcana.frost");
			CodexRegistry.Get("arcana.ward")?.See("arcana.frost");
			CodexRegistry.Get("arcana.deerclops")?.See("arcana.frost");
		}
	}
}
