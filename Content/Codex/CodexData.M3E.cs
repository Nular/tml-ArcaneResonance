using System.Linq;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Alchemy.Fragments;
using ArcaneResonance.Content.Ritual.Craft;

namespace ArcaneResonance.Content.Codex
{
	public static partial class CodexData
	{
		/// <summary>
		/// M3 group E (T2-E crystals and infusion rites): its pages go here, built with E(id, category)...TextPrefix("M3E"); text in Localization/*_Mods.ArcaneResonance.Codex.M3E.hjson.
		/// Every new page needs a See(...) from an open page (round3-plan 4.2); the leads below are added to older pages at the end of this method:
		///   alchemy.infuse        led by alchemy.crystal_use (and, below, by alchemy.mithril);
		///   alchemy.fuse          led by alchemy.infuse;
		///   alchemy.quench        led by alchemy.infuse and alchemy.fuse;
		///   alchemy.runecast      led by alchemy.infuse and alchemy.quench;
		///   alchemy.crystal_rules led by alchemy.crystal and alchemy.crystal_aspects.
		/// The integrator may move the See additions on older pages into CodexData.Craft.cs.
		/// </summary>
		private static void M3E()
		{
			E("alchemy.infuse", "alchemy").TextPrefix("M3E")
				.Locked(R(CraftResearch.Fuse))
				.Item<ArcaneCrystal>()
				.See("alchemy.fuse", "alchemy.quench", "alchemy.runecast", "alchemy.crystal_use");
			E("alchemy.fuse", "alchemy").TextPrefix("M3E")
				.Locked(R(CraftResearch.Fuse))
				.Item<EnchantedMercury>().Item<ArcaneCrystal>()
				.See("alchemy.infuse", "alchemy.quench", "alchemy.mithril", "alchemy.crystal_rules");
			E("alchemy.quench", "alchemy").TextPrefix("M3E")
				.Locked(Any(R(CraftResearch.Quench), p => p.inventory.Any(i => i?.ModItem is ArcaneCrystal c && c.Data.TraitValue != CrystalTrait.None)))
				.Item<QuenchAgentResonance>().Item<QuenchAgentFixation>().Item<QuenchAgentPoolDraw>()
				.Item<QuenchAgentLoop>().Item<QuenchAgentRadiance>().Item<QuenchAgentHeft>()
				.See("alchemy.infuse", "alchemy.runecast", "glyph.core", "alchemy.inlay");
			E("alchemy.runecast", "alchemy").TextPrefix("M3E")
				.Locked(Any(R(CraftResearch.Forge), Owned<QueenSlimeShard>(), Owned<TwinsShard>(), Owned<DestroyerShard>(), Owned<PrimeShard>(), Owned<PlanteraShard>(), Owned<GolemShard>()))
				.Item<QueenSlimeShard>().Item<TwinsShard>().Item<DestroyerShard>()
				.Item<PrimeShard>().Item<PlanteraShard>().Item<GolemShard>()
				.See("alchemy.infuse", "alchemy.quench", "inlay.runes");
			E("alchemy.crystal_rules", "alchemy").TextPrefix("M3E")
				.Locked(R(ResearchIds.CrystalSeed))
				.Item<CrystalSeed>().Tile<CrystalClusterTile>()
				.See("alchemy.crystal", "alchemy.crystal_aspects", "alchemy.infuse", "world.tuning_tower", "world.node");

			// Leads in from the older pages (this runs after Alchemy() and M3A in Register).
			CodexRegistry.Get("alchemy.crystal_use")?.See("alchemy.infuse");
			CodexRegistry.Get("alchemy.crystal")?.See("alchemy.crystal_rules");
			CodexRegistry.Get("alchemy.crystal_aspects")?.See("alchemy.crystal_rules");
			CodexRegistry.Get("alchemy.mithril")?.See("alchemy.fuse");
			// "inlay.runes" is registered by M3F, which runs after this method: the lead from there to alchemy.runecast is in the report ("需集成").
		}
	}
}
