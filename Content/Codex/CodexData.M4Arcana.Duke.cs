using ArcaneResonance.Content.Ritual;
using ArcaneResonance.Content.Ritual.Arcana.Duke;
using Terraria.ID;

namespace ArcaneResonance.Content.Codex
{
	public static partial class CodexData
	{
		/// <summary>
		/// M4 arcanum Duke Fishron still-wind curse (T4-a) (M4 plan 2.2 0-12): its page. Text in Localization/*_Mods.ArcaneResonance.Codex.M4ArcanaDuke.hjson (TextPrefix "M4ArcanaDuke").
		/// arcana.duke is led out of arcana.overview, rite.weather_wind (the calming rite is the way to a windless hour) and arcana.pirate (the sea veil shares its pedestal and
		/// its signature, so that page explains how the two are told apart). It opens with the arcanum's research (the "Ley" note, like the wind rites) or with the sigil in the bag.
		/// P on the Duke, a sharkron or the sigil opens it.
		/// </summary>
		private static void M4ArcanaDuke()
		{
			E("arcana.duke", "arcana").TextPrefix("M4ArcanaDuke")
				.Locked(Any(R(StillWindRite.ArcanumId), Owned<StillWindSigil>()))
				.Item<StillWindSigil>()
				.Npc(NPCID.DukeFishron).Npc(NPCID.Sharkron).Npc(NPCID.Sharkron2)
				.Diagram(RiteKind.StillWind).See("rite.weather_wind", "arcana.pirate", "arcana.signature", "alchemy.crystal_aspects", "rite.pedestal");

			// Names the text may use as links: the page opens from a click on these words.
			CodexIndex.RegisterAlias("arcana.duke", "静风咒", "静风咒秘印", "猪龙鱼公爵");

			// Leads in from the older pages (the three-state codex shows a locked page only when an open page mentions it).
			CodexRegistry.Get("arcana.overview")?.See("arcana.duke");
			CodexRegistry.Get("rite.weather_wind")?.See("arcana.duke");
			CodexRegistry.Get("arcana.pirate")?.See("arcana.duke");
		}
	}
}
