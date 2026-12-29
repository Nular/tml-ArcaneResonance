using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Alchemy.Cauldron;
using ArcaneResonance.Content.Potions2;

namespace ArcaneResonance.Content.Codex
{
	public static partial class CodexData
	{
		/// <summary>
		/// M4 group C, philosophers cauldron (M4 plan 2.2 0-12, 4.2): four pages. Text in Localization/*_Mods.ArcaneResonance.Codex.M4C.hjson (TextPrefix "M4C").
		///   alchemy.cauldron    贤者之釜   led by alchemy.mithril (added below); open with the note 「大业」 or the item in the bag;
		///   alchemy.goldmaking  点金       led by alchemy.cauldron and alchemy.transmute (the brass crucible's page); the plan called it alchemy.transmute, which M2 already uses;
		///   alchemy.clarity     清明剂     led by alchemy.cauldron; open with the recipe (note 禁·一) or the potion in the bag. The lead from T2-A's research.whisper is the integrator's;
		///   potions.celestial   天穹药剂   led by alchemy.cauldron and alchemy.potions; the lead from arcana.skyseal (T1's page, registered after this method) is the integrator's.
		/// The category is "alchemy" for all four: the codex has no "potions" category.
		/// </summary>
		private static void M4C()
		{
			E("alchemy.cauldron", "alchemy").TextPrefix("M4C")
				.Locked(Any(R(CauldronResearch.NoteCauldron), Owned<PhilosopherCauldronItem>()))
				.Item<PhilosopherCauldronItem>().Tile<PhilosopherCauldronTile>()
				.See("alchemy.mithril", "alchemy.goldmaking", "alchemy.clarity", "potions.celestial", "alchemy.fuse", "aspects.tree");

			E("alchemy.goldmaking", "alchemy").TextPrefix("M4C")
				.Locked(Any(R(CauldronResearch.Transmute), Owned<PhilosopherCauldronItem>()))
				.Item<PhilosopherCauldronItem>()
				.See("alchemy.cauldron", "alchemy.transmute", "rite.rebind");

			E("alchemy.clarity", "alchemy").TextPrefix("M4C")
				.Locked(Any(R(M4Ids.RecipeClarity), Owned<ClarityDraught>()))
				.Item<ClarityDraught>()
				.See("alchemy.cauldron", "alchemy.potions");

			E("potions.celestial", "alchemy").TextPrefix("M4C")
				.Locked(Any(R(M4Ids.RecipeCelestial), Owned<CelestialDraught>()))
				.Item<CelestialDraught>()
				.See("alchemy.cauldron", "herbs.hybrid", "herbs.light", "herbs.withering", "arcana.skyseal", "aspects.zones");

			// Names the text may use as links: the page opens from a click on these words.
			CodexIndex.RegisterAlias("alchemy.cauldron", "贤者之釜", "贤者之釜的融合", "大业");
			CodexIndex.RegisterAlias("alchemy.goldmaking", "点金");
			CodexIndex.RegisterAlias("alchemy.clarity", "清明剂");
			CodexIndex.RegisterAlias("potions.celestial", "天穹药剂");

			// Leads in from the older pages (the three-state codex shows a locked page only when an open page mentions it).
			CodexRegistry.Get("alchemy.mithril")?.See("alchemy.cauldron");
			CodexRegistry.Get("alchemy.cauldron")?.See("alchemy.still", "alchemy.jar");
			CodexRegistry.Get("alchemy.transmute")?.See("alchemy.goldmaking");
			CodexRegistry.Get("alchemy.potions")?.See("potions.celestial", "alchemy.clarity");
		}
	}
}
