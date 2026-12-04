using ArcaneResonance.Content.Accessories;
using ArcaneResonance.Content.Mana;
using ArcaneResonance.Content.Ritual;
using Terraria;

namespace ArcaneResonance.Content.Codex
{
	public static partial class CodexData
	{
		/// <summary>
		/// M4 group E, inlay and accessories (M4 plan 2.2 0-12, 4.2): three pages. Text in Localization/*_Mods.ArcaneResonance.Codex.M4E.hjson (TextPrefix "M4E").
		/// The codex has no "inlay" or "gear" category, so all three sit under "alchemy" next to inlay.effects (M3 did the same). The plan's ids inlay.gate2 and
		/// inlay.overview do not exist; the leads below use the real pages.
		///   inlay.gate3       第三道门   led by rite.open (the opening rite page) and inlay.effects; the first rumor and the riddle point at it. Open after the Lunatic Cultist.
		///   inlay.aether      以太之镶   led by inlay.gate3 and inlay.effects; open after the Moon Lord. The lead from aspects.aether (T2-F's page) is the integrator's.
		///   gear.accessories  器饰       led by inlay.effects; open after Plantera or with one of the three items in the bag.
		/// </summary>
		private static void M4E()
		{
			E("inlay.gate3", "alchemy").TextPrefix("M4E")
				.Locked(All(R(B2ResearchIds.Inlay), CodexCond.World(() => NPC.downedAncientCultist)))
				.Item<QiyaoAltarItem>()
				.See("rite.open", "inlay.effects", "inlay.aether", "rite.core");

			E("inlay.aether", "alchemy").TextPrefix("M4E")
				.Locked(All(R(B2ResearchIds.Inlay), CodexCond.World(() => NPC.downedMoonlord)))
				.See("inlay.gate3", "inlay.effects", "aspects.tree", "alchemy.crystal_use");

			E("gear.accessories", "alchemy").TextPrefix("M4E")
				.Locked(Any(CodexCond.World(() => NPC.downedPlantBoss), Owned<OrderRing>(), Owned<PoolHeartPendant>(), Owned<StillnessAmulet>()))
				.Item<OrderRing>().Item<PoolHeartPendant>().Item<StillnessAmulet>()
				.See("inlay.effects", "glyph.limits", "research.insight", "alchemy.mana_pool");

			CodexIndex.RegisterAlias("inlay.gate3", "第三道门", "开孔·叁");
			CodexIndex.RegisterAlias("inlay.aether", "以太之镶", "以太镶嵌");
			CodexIndex.RegisterAlias("gear.accessories", "器饰", "律环", "池心坠", "静谧护符");

			// Leads in from the older pages (the three-state codex shows a locked page only when an open page mentions it).
			CodexRegistry.Get("rite.open")?.See("inlay.gate3");
			CodexRegistry.Get("inlay.effects")?.See("inlay.gate3", "inlay.aether", "gear.accessories");
		}
	}
}
