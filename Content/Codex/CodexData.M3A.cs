using ArcaneResonance.Content.Mana;
using ArcaneResonance.Content.World.Tuning;
using Terraria;

namespace ArcaneResonance.Content.Codex
{
	public static partial class CodexData
	{
		/// <summary>
		/// M3 group A (T2-A tuning towers and the mana pool), text in Localization/*_Mods.ArcaneResonance.Codex.M3A.hjson (TextPrefix "M3A").
		/// New pages and the page whose See leads out to each (round3-plan 4.2, three states):
		///   world.tuning_tower   led out of world.ley (older page) and world.node;
		///   world.tuning_net     led out of world.tuning_tower;
		///   alchemy.pool_tuning  led out of alchemy.mana_pool (older page) and world.tuning_tower;
		///   alchemy.deep_pool    led out of alchemy.pool_tuning.
		/// The See links of the older pages are added here with CodexEntry.See, because CodexData.World / Craft are shared files (this runs after them in
		/// <see cref="Register"/>); the integrator may move them into those files.
		/// </summary>
		private static void M3A()
		{
			E("world.tuning_tower", "world").TextPrefix("M3A")
				.Locked(Any(R(TuningResearch.Tower), Owned<TuningTowerItem>(), CodexCond.World(() => Main.hardMode)))
				.Item<TuningTowerItem>().Tile<TuningTowerTile>()
				.See("world.tuning_net", "world.discord_tide", "world.ley", "world.rod", "alchemy.crystal_aspects");
			E("world.tuning_net", "world").TextPrefix("M3A")
				.Locked(Any(R(TuningResearch.Tower), Owned<TuningTowerItem>()))
				.See("world.tuning_tower", "world.discord_tide", "aspects.aura", "alchemy.pool_tuning", "settings.server");
			E("alchemy.pool_tuning", "alchemy").TextPrefix("M3A")
				.Locked(R(TuningResearch.PoolTune))
				.See("alchemy.mana_pool", "alchemy.deep_pool", "world.tuning_tower", "alchemy.crystal_use");
			E("alchemy.deep_pool", "alchemy").TextPrefix("M3A")
				.Locked(Any(R(TuningResearch.DeepPool), Owned<DeepPoolUpgrade>()))
				.Item<DeepPoolUpgrade>().Tile<DeepPoolTile>()
				.See("alchemy.pool_tuning", "alchemy.mana_pool");

			// Leads in from the older pages.
			CodexRegistry.Get("world.ley")?.See("world.tuning_tower");
			CodexRegistry.Get("world.node")?.See("world.tuning_tower");
			CodexRegistry.Get("alchemy.mana_pool")?.See("alchemy.pool_tuning");
		}
	}
}
