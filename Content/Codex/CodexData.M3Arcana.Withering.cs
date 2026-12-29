using ArcaneResonance.Content.Ritual;
using ArcaneResonance.Content.Research;
using ArcaneResonance.Content.Research.Dualism;
using ArcaneResonance.Content.Ritual.Arcana.Withering;
using Terraria;
using Terraria.ID;

namespace ArcaneResonance.Content.Codex
{
	public static partial class CodexData
	{
		/// <summary>
		/// M3 arcanum Withering (Plantera, T1): its pages, text in Localization/*_Mods.ArcaneResonance.Codex.M3ArcanaWithering.hjson (TextPrefix).
		/// Where each page is led out of (round3-plan 2.1, three states): arcana.plantera by arcana.overview, herbs.withering and research.n_dawndusk;
		/// herbs.withering by herbs.biome, arcana.plantera and the note page; research.n_dawndusk by research.notes and the other two.
		/// The See links of the three older pages are added here with CodexEntry.See, because CodexData.Rites / Craft / Research are shared files
		/// (this runs after them in <see cref="Register"/>); the integrator may move them into those files.
		/// </summary>
		private static void M3ArcanaWithering()
		{
			E("arcana.plantera", "arcana").TextPrefix("M3ArcanaWithering")
				.Locked(Any(R(DualismResearch.ArcanumWithering), Owned<WitheringSigil>()))
				.Item<WitheringSigil>().Npc(NPCID.Plantera).Npc(NPCID.PlanterasHook).Npc(NPCID.PlanterasTentacle)
				.Diagram(RiteKind.Withering).See("research.n_dawndusk", "herbs.withering", "arcana.signature", "alchemy.crystal_aspects");
			E("herbs.withering", "herbs").TextPrefix("M3ArcanaWithering")
				.Locked(Any(R(DualismResearch.HerbWitherbloom), FoundCrop("Witherbloom")))
				.Item(ItemNamed("Witherbloom")).Item(ItemNamed("WitherbloomSeeds")).Item(ItemNamed("Gloommoss")).Item(ItemNamed("GloommossSeeds"))
				.Tile(TileNamed("WitherbloomTile")).Tile(TileNamed("GloommossTile"))
				.See("herbs.biome", "arcana.plantera", "research.n_dawndusk");
			E("research.n_dawndusk", "research").TextPrefix("M3ArcanaWithering")
				.Locked(All(Owned<ResearchTableItem>(), CodexCond.World(DualismResearch.MechBossDown)))
				.See("herbs.withering", "arcana.plantera", "arcana.overview");

			// Leads in from the older pages (the three-state codex shows a locked page only when an open page mentions it).
			CodexRegistry.Get("arcana.overview")?.See("arcana.plantera");
			CodexRegistry.Get("herbs.biome")?.See("herbs.withering");
			CodexRegistry.Get("research.notes")?.See("research.n_dawndusk");
			// M3 T3 (T2-D 需集成): this page leads on to the next dualism note; the other pages are in CodexData.M3D.
			CodexRegistry.Get("research.n_dawndusk")?.See("research.n_lightlaw");
		}
	}
}
