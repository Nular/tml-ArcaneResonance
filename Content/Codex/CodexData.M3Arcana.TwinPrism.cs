using ArcaneResonance.Content.Ritual;
using ArcaneResonance.Content.Ritual.Arcana.TwinPrism;
using Terraria.ID;

namespace ArcaneResonance.Content.Codex
{
	public static partial class CodexData
	{
		/// <summary>
		/// M3 arcanum TwinPrism (the Twins, T5-a): its page, text in Localization/*_Mods.ArcaneResonance.Codex.M3ArcanaTwinPrism.hjson (TextPrefix).
		/// Where it is led out of (round3-plan 2.1, three states): arcana.twins by arcana.overview and arcana.eye (both added below, the pages are in a shared file).
		/// Opens with the arcanum's research or with the sigil in the bag; both eyes jump here with P (the fire eye has no counter, its page is this one).
		/// </summary>
		private static void M3ArcanaTwinPrism()
		{
			E("arcana.twins", "arcana").TextPrefix("M3ArcanaTwinPrism")
				.Locked(Any(R(TwinPrismRite.ArcanumId), Owned<TwinPrismSigil>()))
				.Item<TwinPrismSigil>().Npc(NPCID.Retinazer).Npc(NPCID.Spazmatism)
				.Diagram(RiteKind.TwinPrism).See("arcana.signature", "arcana.eye", "research.n_truename", "records.arcana");

			// Lead-in from the older pages (the three-state codex shows a locked page only when an open page mentions it).
			CodexRegistry.Get("arcana.overview")?.See("arcana.twins");
			CodexRegistry.Get("arcana.eye")?.See("arcana.twins");
		}
	}
}