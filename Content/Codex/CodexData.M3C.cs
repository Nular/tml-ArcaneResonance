using ArcaneResonance.Content.World.DiscordTide;
using Terraria;
using ArcaneResonance.Content.BossRewards;
using Terraria.ID;

namespace ArcaneResonance.Content.Codex
{
	public static partial class CodexData
	{
		/// <summary>
		/// M3 group C (T2-C discord spread and tide): its pages, text in Localization/*_Mods.ArcaneResonance.Codex.M3C.hjson (TextPrefix "M3C").
		/// Where each page is led out of (round3-plan 2.1, three states; the older pages' See links are added here with CodexEntry.See, because
		/// CodexData.Rites / World are shared files and this runs after them in <see cref="Register"/>; the integrator may move them there):
		///   world.discord_spread   by world.discord_land and rite.purify (the purification reaches twice as far after Plantera); open after the Wall of Flesh;
		///   world.discord_tide     open in Hardmode, before the first tower challenge;
		///   world.tide_creatures   by world.discord_tide; open once a tide has run or an Off-Key Shard was held.
		/// </summary>
		private static void M3C()
		{
			System.Func<Player, bool> tideSeen = Any(CodexCond.World(() => DiscordTideSystem.EverStarted), Owned<OffKeyShard>(),
				Owned<OffKeyBag>(), Owned<OffKeyRelic>(), CodexCond.World(() => BossVictories.DownedOffKeyOne));
			E("world.discord_spread", "world").TextPrefix("M3C")
				.Locked(CodexCond.World(() => Main.hardMode))
				.See("world.discord_land", "rite.purify", "world.dissonance", "world.tuning_tower", "world.grove", "settings.server");
			E("world.discord_tide", "world").TextPrefix("M3C")
				.Locked(Any(tideSeen, CodexCond.World(() => Main.hardMode)))
				.Npc<DiscordRift>().Item<OffKeyShard>().Item(ItemID.SoulofNight)
				.See("world.tuning_tower", "alchemy.crystal", "glyph.core", "arcana.pillar", "alchemy.starcore",
					"world.tide_creatures", "world.discord_land", "world.discord_spread", "world.dissonance", "rite.purify");
			CodexIndex.RegisterAlias("world.discord_tide", "走调碎片", "裂隙");
			E("world.tide_creatures", "world").TextPrefix("M3C")
				.Locked(tideSeen)
				.Item<OffKeyBag>().Item<OffKeyRelic>().Live(_ => BossNotes(BossVictories.DownedOffKeyOne))
				.Npc<DiscordGhost>().Npc<DiscordGolem>().Npc<DiscordBat>().Npc<DiscordShard>().Npc<OffKeyOne>()
				.See("world.discord_tide", "world.dissonance");

			// Leads in from the older pages.
			CodexRegistry.Get("world.discord_land")?.See("world.discord_spread", "world.discord_tide");
			CodexRegistry.Get("world.dissonance")?.See("world.discord_tide");
			CodexRegistry.Get("rite.purify")?.See("world.discord_spread");
		}
	}
}
