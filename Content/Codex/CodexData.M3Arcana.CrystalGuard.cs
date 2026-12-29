using ArcaneResonance.Content.Ritual;
using ArcaneResonance.Content.Ritual.Arcana.CrystalGuard;
using Terraria.ID;

namespace ArcaneResonance.Content.Codex
{
	public static partial class CodexData
	{
		/// <summary>
		/// M3 arcanum CrystalGuard (Old One's Army, T5-b): its page, text in Localization/*_Mods.ArcaneResonance.Codex.M3ArcanaCrystalGuard.hjson (TextPrefix).
		/// Where it is led out of (round3-plan 2.1, three states): arcana.oldones by arcana.overview and arcana.ward (added below with CodexEntry.See, because
		/// those pages are in a shared file and this runs after it in <see cref="Register"/>; the integrator may move them there).
		/// Opens with the arcanum's research (a ward has no item). P on the Eternia Crystal, its stand, its item or the guard draught opens the page.
		/// </summary>
		private static void M3ArcanaCrystalGuard()
		{
			E("arcana.oldones", "arcana").TextPrefix("M3ArcanaCrystalGuard")
				.Locked(R(CrystalGuardRite.ArcanumId))
				.Item(ItemID.DD2ElderCrystal).Item(ItemID.DD2ElderCrystalStand).Item<Content.Potions2.GuardDraught>()
				.Tile(TileID.ElderCrystalStand).Npc(NPCID.DD2EterniaCrystal)
				.Diagram(RiteKind.CrystalGuard).See("arcana.ward", "arcana.signature", "alchemy.crystal_aspects", "rite.pedestal");

			// Leads in from the older pages (the three-state codex shows a locked page only when an open page mentions it).
			CodexRegistry.Get("arcana.overview")?.See("arcana.oldones");
			CodexRegistry.Get("arcana.ward")?.See("arcana.oldones");
		}
	}
}