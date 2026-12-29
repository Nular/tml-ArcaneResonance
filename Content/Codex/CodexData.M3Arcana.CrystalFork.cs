using ArcaneResonance.Content.Ritual;
using ArcaneResonance.Content.Ritual.Arcana.CrystalFork;
using Terraria.ID;

namespace ArcaneResonance.Content.Codex
{
	public static partial class CodexData
	{
		/// <summary>
		/// M3 arcanum CrystalFork (Queen Slime, T4-b): its page, text in Localization/*_Mods.ArcaneResonance.Codex.M3ArcanaCrystalFork.hjson (TextPrefix).
		/// Where it is led out of (round3-plan 2.1, three states): arcana.queenslime by arcana.overview and arcana.burst (added below with CodexEntry.See, because
		/// CodexData.Rites is a shared file and this runs after it in <see cref="Register"/>; the integrator may move them there).
		/// P on the Queen Slime, her three crystal slimes or the sigil opens the page.
		/// </summary>
		private static void M3ArcanaCrystalFork()
		{
			E("arcana.queenslime", "arcana").TextPrefix("M3ArcanaCrystalFork")
				.Locked(Any(R(CrystalForkRite.ArcanumId), Owned<QueenSlimeSigil>()))
				.Item<QueenSlimeSigil>().Item(ItemID.QueenSlimeCrystal)
				.Npc(NPCID.QueenSlimeBoss).Npc(NPCID.QueenSlimeMinionBlue).Npc(NPCID.QueenSlimeMinionPink).Npc(NPCID.QueenSlimeMinionPurple)
				.Diagram(RiteKind.CrystalFork).See("arcana.burst", "arcana.signature", "alchemy.crystal_aspects", "rite.pedestal");

			// Leads in from the older pages (the three-state codex shows a locked page only when an open page mentions it).
			CodexRegistry.Get("arcana.overview")?.See("arcana.queenslime");
			CodexRegistry.Get("arcana.burst")?.See("arcana.queenslime");
		}
	}
}
