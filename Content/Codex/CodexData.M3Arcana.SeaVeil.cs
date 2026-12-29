using ArcaneResonance.Content.Ritual;
using ArcaneResonance.Content.Ritual.Arcana.SeaVeil;
using Terraria.ID;

namespace ArcaneResonance.Content.Codex
{
	public static partial class CodexData
	{
		/// <summary>
		/// M3 arcanum SeaVeil (Pirate Invasion, T5-b): its page, text in Localization/*_Mods.ArcaneResonance.Codex.M3ArcanaSeaVeil.hjson (TextPrefix).
		/// Where it is led out of (round3-plan 2.1, three states): arcana.pirate by arcana.overview and arcana.ward (added below with CodexEntry.See, because
		/// those pages are in a shared file and this runs after it in <see cref="Register"/>; the integrator may move them there).
		/// Opens with the arcanum's research (a ward has no item). P on the Flying Dutchman, its cannon, the pirate map or the mist draught opens the page.
		/// </summary>
		private static void M3ArcanaSeaVeil()
		{
			E("arcana.pirate", "arcana").TextPrefix("M3ArcanaSeaVeil")
				.Locked(R(SeaVeilRite.ArcanumId))
				.Item(ItemID.PirateMap).Item<Content.Potions2.MistDraught>()
				.Npc(NPCID.PirateShip).Npc(NPCID.PirateShipCannon)
				.Diagram(RiteKind.SeaVeil).See("arcana.ward", "arcana.signature", "alchemy.crystal_aspects", "rite.pedestal");

			// Leads in from the older pages (the three-state codex shows a locked page only when an open page mentions it).
			CodexRegistry.Get("arcana.overview")?.See("arcana.pirate");
			CodexRegistry.Get("arcana.ward")?.See("arcana.pirate");
		}
	}
}