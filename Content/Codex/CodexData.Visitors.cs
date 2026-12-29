using System.Collections.Generic;
using ArcaneResonance.Content.BossRewards;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Localization;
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
		private static IEnumerable<(string, Color)> BossNotes(bool defeated)
		{
			const string key = "Mods.ArcaneResonance.BossRewards.";
			if (defeated)
				yield return (Language.GetTextValue(key + "Victory"), new Color(150, 231, 173));
			string mode = Main.masterMode ? "Master" : Main.expertMode ? "Expert" : "Classic";
			yield return (Language.GetTextValue(key + mode), new Color(253, 212, 142));
		}

		private static void Visitors()
		{
			E("rite.calling", "rite").TextPrefix("Visitors")
				.Locked(Any(RiteOpen, Owned<CallingLampItem>(), FoundCrop("Smokedew"), Owned<ManaBloomSeeds>(), Owned<OffKeyShard>()))
				.Item<CallingLampItem>().Tile<CallingLampTile>()
				.See("rite.moth", "rite.ray", "rite.curator", "rite.core", "rite.chalk", "rite.flow", "research.truename");

			E("rite.moth", "rite").TextPrefix("Visitors")
				.Locked(Any(RiteOpen, FoundCrop("Smokedew"), Owned<TwinBud>(), Owned<PollenPendant>(), Owned<CallingLampItem>(), Owned<TwinbloomBag>(), Owned<TwinbloomRelic>(), CodexCond.World(() => BossVictories.DownedTwinbloomMoth)))
				.Item<TwinbloomBag>().Item<TwinbloomRelic>().Item<TwinBud>().Item<PollenPendant>().Npc<TwinbloomMoth>().Npc<FlowerPod>()
				.Live(_ => BossNotes(BossVictories.DownedTwinbloomMoth))
				.Diagram(RiteKind.CallMoth)
				.See("rite.calling", "herbs.hybrid", "herbs.biome", "arcana.bee", "glyph.enhance", "glyph.assembly", "alchemy.recipes");

			E("rite.ray", "rite").TextPrefix("Visitors")
				.Locked(Any(R(B2ResearchIds.ManaPool), Owned<ManaBloomSeeds>(), Owned<ManaPoolItem>(), Owned<TideBladder>(), Owned<TideFlask>(), Owned<StarwellBag>(), Owned<StarwellRelic>(), CodexCond.World(() => BossVictories.DownedStarwellRay)))
				.Item<StarwellBag>().Item<StarwellRelic>().Item<TideBladder>().Item<TideFlask>().Npc<StarwellRay>()
				.Live(_ => BossNotes(BossVictories.DownedStarwellRay))
				.Diagram(RiteKind.CallRay)
				.See("rite.calling", "alchemy.mana_pool", "alchemy.mana_bloom", "glyph.effects2", "glyph.assembly", "alchemy.mithril");

			E("rite.curator", "rite").TextPrefix("Visitors")
				.Locked(Any(CodexCond.World(() => CallingRites.AfterMachine), Owned<OffKeyShard>(), Owned<CarbonLeaf>(), Owned<BackleafBookmark>(), Owned<CuratorBag>(), Owned<CuratorRelic>(), CodexCond.World(() => BossVictories.DownedMisboundCurator)))
				.Item<CuratorBag>().Item<CuratorRelic>().Item<CarbonLeaf>().Item<BackleafBookmark>().Npc<MisboundCurator>()
				.Live(_ => BossNotes(BossVictories.DownedMisboundCurator))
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
