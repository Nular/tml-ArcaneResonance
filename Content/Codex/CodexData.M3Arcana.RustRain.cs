using ArcaneResonance.Content.Ritual;
using ArcaneResonance.Content.Ritual.Arcana.RustRain;
using Terraria.ID;

namespace ArcaneResonance.Content.Codex
{
	public static partial class CodexData
	{
		/// <summary>
		/// M3 arcanum RustRain (the Destroyer, T4-a): its page, text in Localization/*_Mods.ArcaneResonance.Codex.M3ArcanaRustRain.hjson (TextPrefix).
		/// Where it is led out of (round3-plan 2.1, three states): arcana.destroyer by arcana.overview (added below, the page is in a shared file).
		/// Opens with the arcanum's research or with the sigil in the bag; the Destroyer, its segments and probes jump here with P.
		/// </summary>
		private static void M3ArcanaRustRain()
		{
			E("arcana.destroyer", "arcana").TextPrefix("M3ArcanaRustRain")
				.Locked(Any(R(RustRainRite.ArcanumId), Owned<RustRainSigil>()))
				.Item<RustRainSigil>().Npc(NPCID.TheDestroyer).Npc(NPCID.TheDestroyerBody).Npc(NPCID.TheDestroyerTail).Npc(NPCID.Probe)
				.Diagram(RiteKind.RustRain).See("arcana.signature", "alchemy.crystal_aspects");

			// Lead-in from the older page (the three-state codex shows a locked page only when an open page mentions it).
			CodexRegistry.Get("arcana.overview")?.See("arcana.destroyer");
		}
	}
}
