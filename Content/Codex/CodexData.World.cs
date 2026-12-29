using System;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Debug;
using ArcaneResonance.Content.Npcs;
using ArcaneResonance.Content.Research;
using ArcaneResonance.Content.Ritual;
using ArcaneResonance.Content.World;
using Terraria;
using Terraria.ID;

namespace ArcaneResonance.Content.Codex
{
	public static partial class CodexData
	{
		private static void World()
		{
			E("world.dissonance", "world").Locked(RiteOpen).Npc<DiscordWisp>()
				.See("world.discord_land", "rite.instability", "rite.purify", "aspects.aura");
			E("world.discord_land", "world").Locked(RiteOpen)
				.Tile(TileNamed("DiscordStoneTile")).Tile(TileNamed("DiscordDirtTile"))
				.Tile(TileNamed("DiscordSandTile")).Tile(TileNamed("DiscordSnowTile"))
				.See("world.dissonance", "rite.purify", "settings.server");
			E("world.node", "world").Locked(Any(Owned<ChalkItem>(), Owned<DiviningRod>()))
				.See("world.ley", "world.rod", "aspects.aura", "alchemy.crystal_aspects");
			E("world.ley", "world").Locked(R(LeyResearchIds.Divining)).See("world.rod", "world.stake", "alchemy.mana_pool", "research.n_ley");
			E("world.rod", "world").Locked(R(LeyResearchIds.Divining)).Item<DiviningRod>().Item<LeySightCharm>().See("world.node", "world.ley");
			E("world.stake", "world").Locked(R(LeyResearchIds.LeyStake)).Item<LeyStakeItem>().Tile<LeyStakeTile>()
				.See("world.node", "research.desk", "herbs.basics");
		}

		private static void Npcs()
		{
			E("npc.scholar", "npc").Locked(AnyNote).Npc<ScholarNPC>().See("research.fragment", "research.signature", "research.truename");
			E("npc.witch", "npc").Locked(Any(CodexCond.World(() => NPC.downedBoss1), R(ResearchIds.CrucibleClay))).Npc<WitchNpc>()
				.See("alchemy.potions", "alchemy.mana_pool", "herbs.basics");
		}

		private static void Settings()
		{
			E("settings.keys", "settings");
			E("settings.server", "settings");
			E("settings.client", "settings");
			E("settings.debug", "settings").Locked(Any(Owned<ArcaneDebugger>(), Owned<FxSampleWand>()))
				.Item<ArcaneDebugger>().Item<FxSampleWand>().See("settings.server", "settings.client");
		}

		private static void Records()
		{
			E("records.scans", "records").Live(CodexRecords.Scans).See("aspects.points");
			E("records.notes", "records").Live(CodexRecords.Notes).See("research.notes");
			E("records.arcana", "records").Live(CodexRecords.Arcana).See("arcana.overview", "research.signature");
		}
	}
}
