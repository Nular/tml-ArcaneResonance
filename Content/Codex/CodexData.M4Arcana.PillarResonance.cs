using System.Linq;
using ArcaneResonance.Content.Research;
using ArcaneResonance.Content.Ritual;
using ArcaneResonance.Content.Ritual.Arcana.PillarResonance;
using ArcaneResonance.Content.Ritual.Arcana.Shared;
using Terraria.ID;

namespace ArcaneResonance.Content.Codex
{
	public static partial class CodexData
	{
		/// <summary>The player has scanned one of the four celestial pillars (m4 plan 4.2: "首次扫描任一柱").</summary>
		private static readonly System.Func<Terraria.Player, bool> ScannedAnyPillar =
			p => SigilSystem.PillarTypes.Any(t => p.Research().CodexKeys.Contains(ScanTargets.NpcKey(t)));

		/// <summary>
		/// M4 arcana of the four pillars (T1 built the family, T5-b added the other three rows) (M4 plan 2.2 0-12): its page. Text in Localization/*_Mods.ArcaneResonance.Codex.M4ArcanaPillarResonance.hjson (TextPrefix "M4ArcanaPillarResonance").
		/// A borrowed sigil or ember can lead straight to the spread. Learning the rite itself still requires the note.
		/// P on a pillar, the sigils, the embers or the summon bell opens it.
		/// </summary>
		private static void M4ArcanaPillarResonance()
		{
			E("arcana.pillar", "arcana").TextPrefix("M4ArcanaPillarResonance")
				.Locked(Any(R(PillarResonanceRite.ArcanumId), ScannedAnyPillar, CodexCond.World(() => Terraria.NPC.downedAncientCultist),
					Owned<EmberSolar>(), Owned<EmberVortex>(), Owned<EmberNebula>(), Owned<EmberStardust>(),
					Owned<PillarSolarSigil>(), Owned<PillarVortexSigil>(), Owned<PillarNebulaSigil>(), Owned<PillarStardustSigil>()))
				.Item<PillarSolarSigil>().Item<PillarVortexSigil>().Item<PillarNebulaSigil>().Item<PillarStardustSigil>()
				.Item<EmberSolar>().Item<EmberVortex>().Item<EmberNebula>().Item<EmberStardust>()
				.Item<SummonBellItem>().Tile<SummonBellTile>()
				.Npc(NPCID.LunarTowerSolar).Npc(NPCID.LunarTowerVortex).Npc(NPCID.LunarTowerNebula).Npc(NPCID.LunarTowerStardust)
				.See("arcana.skyseal", "alchemy.starcore", "alchemy.crystal_aspects", "world.discord_tide", "arcana.signature", "rite.pedestal")
				.PillarSpread();

			CodexIndex.RegisterAlias("arcana.pillar", "四柱共振", "共振余烬", "共振秘印", "唤引铃座");

			CodexRegistry.Get("arcana.overview")?.See("arcana.pillar");
		}
	}
}
