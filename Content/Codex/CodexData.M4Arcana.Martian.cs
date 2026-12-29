using ArcaneResonance.Content.Ritual;
using ArcaneResonance.Content.Ritual.Arcana.Martian;
using Terraria.ID;

namespace ArcaneResonance.Content.Codex
{
	public static partial class CodexData
	{
		/// <summary>
		/// M4 arcanum Martian Madness magnetic chaos ward (T5-a) (M4 plan 2.2 0-12): its page. Text in Localization/*_Mods.ArcaneResonance.Codex.M4ArcanaMartian.hjson (TextPrefix "M4ArcanaMartian").
		/// arcana.martian is led out of arcana.overview, arcana.ward and arcana.oldones (added below, the pages are in older files). It opens with the arcanum's research (set when the
		/// player has scanned a Martian probe, see EventScanGate). A ward has no item. P on the officer, its bubble, the saucer's core or a probe opens it.
		/// </summary>
		private static void M4ArcanaMartian()
		{
			E("arcana.martian", "arcana").TextPrefix("M4ArcanaMartian")
				.Locked(R(MagnetChaosRite.ArcanumId))
				.Npc(NPCID.MartianOfficer).Npc(NPCID.ForceBubble).Npc(NPCID.MartianSaucerCore).Npc(NPCID.MartianProbe)
				.Diagram(RiteKind.MagnetChaosWard).See("arcana.ward", "arcana.oldones", "arcana.signature", "alchemy.crystal_aspects", "rite.pedestal");

			// Names the text may use as links: the page opens from a click on these words.
			CodexIndex.RegisterAlias("arcana.martian", "磁乱结界", "火星暴乱", "火星军官", "火星探测器");

			// Leads in from the older pages (the three-state codex shows a locked page only when an open page mentions it).
			CodexRegistry.Get("arcana.overview")?.See("arcana.martian");
			CodexRegistry.Get("arcana.ward")?.See("arcana.martian");
			CodexRegistry.Get("arcana.oldones")?.See("arcana.martian");
		}
	}
}
