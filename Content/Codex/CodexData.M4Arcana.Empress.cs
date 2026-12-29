using ArcaneResonance.Content.Ritual;
using ArcaneResonance.Content.Ritual.Arcana.Empress;
using Terraria.ID;

namespace ArcaneResonance.Content.Codex
{
	public static partial class CodexData
	{
		/// <summary>
		/// M4 arcanum Empress of Light twilight veil (T4-b) (M4 plan 2.2 0-12): its page. Text in Localization/*_Mods.ArcaneResonance.Codex.M4ArcanaEmpress.hjson (TextPrefix "M4ArcanaEmpress").
		///   arcana.empress   led out of arcana.overview, arcana.domain and the Light Law note's page (three states: locked until the arcanum is researched or the sigil is in the bag);
		///                    the Empress and her Prismatic Lacewing (the critter) and the sigil jump here with P.
		/// </summary>
		private static void M4ArcanaEmpress()
		{
			E("arcana.empress", "arcana").TextPrefix("M4ArcanaEmpress")
				.Locked(Any(R(EmpressRite.ArcanumId), Owned<DuskVeilSigil>()))
				.Item<DuskVeilSigil>().Npc(NPCID.HallowBoss).Npc(NPCID.EmpressButterfly)
				.Diagram(RiteKind.TwilightVeil).See("arcana.domain", "arcana.signature", "rite.pedestal", "research.n_lightlaw");

			// Names the text may use as links: the page opens from a click on these words.
			CodexIndex.RegisterAlias("arcana.empress", "暮帘", "暮帘秘印");

			// Leads in from the older pages (the three-state codex shows a locked page only when an open page mentions it).
			CodexRegistry.Get("arcana.overview")?.See("arcana.empress");
			CodexRegistry.Get("arcana.domain")?.See("arcana.empress");
			CodexRegistry.Get("research.n_lightlaw")?.See("arcana.empress");
		}
	}
}
