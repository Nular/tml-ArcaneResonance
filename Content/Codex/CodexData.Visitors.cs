using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Mana;
using ArcaneResonance.Content.Ritual;
using ArcaneResonance.Content.Visitors;
using ArcaneResonance.Content.Visitors.Curator;
using ArcaneResonance.Content.Visitors.Moth;
using ArcaneResonance.Content.Visitors.Ray;
using ArcaneResonance.Content.World.DiscordTide;

namespace ArcaneResonance.Content.Codex
{
	public static partial class CodexData
	{
		private static void Visitors()
		{
			E("rite.calling", "rite").TextPrefix("Visitors")
				.Locked(Any(RiteOpen, Owned<CallingLampItem>(), FoundCrop("Smokedew"), Owned<ManaBloomSeeds>(), Owned<OffKeyShard>()))
				.Item<CallingLampItem>().Tile<CallingLampTile>()
				.See("rite.moth", "rite.ray", "rite.curator", "rite.core", "rite.chalk", "rite.flow", "research.truename");

			E("rite.moth", "rite").TextPrefix("Visitors")
				.Locked(Any(RiteOpen, FoundCrop("Smokedew"), Owned<TwinBud>(), Owned<PollenPendant>(), Owned<CallingLampItem>()))
				.Item<TwinBud>().Item<PollenPendant>().Npc<TwinbloomMoth>().Npc<FlowerPod>()
				.Diagram(RiteKind.CallMoth)
				.See("rite.calling", "herbs.hybrid", "herbs.biome", "arcana.bee", "glyph.enhance", "glyph.assembly", "alchemy.recipes");

			E("rite.ray", "rite").TextPrefix("Visitors")
				.Locked(Any(R(B2ResearchIds.ManaPool), Owned<ManaBloomSeeds>(), Owned<ManaPoolItem>(), Owned<TideBladder>(), Owned<TideFlask>()))
				.Item<TideBladder>().Item<TideFlask>().Npc<StarwellRay>()
				.Diagram(RiteKind.CallRay)
				.See("rite.calling", "alchemy.mana_pool", "alchemy.mana_bloom", "glyph.effects2", "glyph.assembly", "alchemy.mithril");

			E("rite.curator", "rite").TextPrefix("Visitors")
				.Locked(Any(CodexCond.World(() => CallingRites.AfterMachine), Owned<OffKeyShard>(), Owned<CarbonLeaf>(), Owned<BackleafBookmark>()))
				.Item<CarbonLeaf>().Item<BackleafBookmark>().Npc<MisboundCurator>()
				.Diagram(RiteKind.CallCurator)
				.See("rite.calling", "world.discord_tide", "world.tuning_tower", "research.fragment", "glyph.trigger", "glyph.assembly", "arcana.curtain");

			CodexRegistry.Get("guide.route_rite").See("rite.calling");
			CodexRegistry.Get("rite.pedestal").See("rite.calling");
			CodexRegistry.Get("rite.overview").See("rite.calling");
			CodexRegistry.Get("herbs.hybrid").See("rite.moth");
			CodexRegistry.Get("herbs.biome").See("rite.moth");
			CodexRegistry.Get("alchemy.mana_pool").See("rite.ray");
			CodexRegistry.Get("alchemy.mana_bloom").See("rite.ray");
			CodexRegistry.Get("world.discord_tide").See("rite.curator");
			CodexRegistry.Get("research.truename").See("rite.calling");
		}
	}
}
