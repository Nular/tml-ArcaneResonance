using ArcaneResonance.Content.Research;
using ArcaneResonance.Content.World.Grove;
using Terraria;

namespace ArcaneResonance.Content.Codex
{
	public static partial class CodexData
	{
		/// <summary>
		/// M3 group B (T2-B arcane grove): its pages, text in Localization/*_Mods.ArcaneResonance.Codex.M3B.hjson (TextPrefix "M3B").
		/// Where each page is led out of (round3-plan 2.1, three states; the older pages' See links are added here with CodexEntry.See, because
		/// CodexData.Rites / World / Research are shared files and this runs after them in <see cref="Register"/>; the integrator may move them there):
		///   rite.grove      by rite.purify (same pedestal) and research.n_purity (the note it needs first); itself leads to world.grove;
		///   world.grove     by rite.grove and world.discord_land (the other land the rites change);
		///   research.n_grove by research.n_purity and rite.grove.
		/// </summary>
		private static void M3B()
		{
			E("rite.grove", "rite").TextPrefix("M3B")
				.Locked(R(GroveResearch.RiteGrove))
				.Item<GroveAltarItem>().Tile<GroveAltarTile>()
				.See("world.grove", "research.n_grove", "rite.purify", "alchemy.crystal_aspects");
			E("world.grove", "world").TextPrefix("M3B")
				.Locked(Any(R(GroveResearch.RiteGrove), Owned<GroveAltarItem>()))
				.Tile<GroveGrassTile>().Tile<GroveStoneTile>().Tile<GroveLeafTile>().Npc<GroveHare>().Npc<GroveWisp>()
				.See("rite.grove", "world.discord_land", "rite.purify", "aspects.aura");
			E("research.n_grove", "research").TextPrefix("M3B")
				.Locked(All(R(A1ResearchIds.NotePurity), CodexCond.World(() => Main.hardMode)))
				.See("rite.grove", "world.grove", "research.n_purity");

			// Leads in from the older pages.
			CodexRegistry.Get("rite.purify")?.See("rite.grove");
			CodexRegistry.Get("research.n_purity")?.See("research.n_grove");
			CodexRegistry.Get("world.discord_land")?.See("world.grove");
		}
	}
}
