using ArcaneResonance.Content.Ritual;
using ArcaneResonance.Content.Ritual.Arcana.Cultist;
using Terraria.ID;

namespace ArcaneResonance.Content.Codex
{
	public static partial class CodexData
	{
		/// <summary>
		/// M4 arcanum Lunatic Cultist true-name chant (T4-b) (M4 plan 2.2 0-12): its page. Text in Localization/*_Mods.ArcaneResonance.Codex.M4ArcanaCultist.hjson (TextPrefix "M4ArcanaCultist").
		///   arcana.cultist   led out of arcana.overview, the true-name book's page and the Scholar's page; locked until the arcanum is researched or the sigil is in the bag.
		///                    The Lunatic Cultist, its clones, the devotees and the archers (the things that light the book) and the sigil jump here with P.
		/// </summary>
		private static void M4ArcanaCultist()
		{
			E("arcana.cultist", "arcana").TextPrefix("M4ArcanaCultist")
				.Locked(Any(R(TrueNameSongRite.ArcanumId), Owned<TrueNameCarolSigil>()))
				.Item<TrueNameCarolSigil>().Npc(NPCID.CultistBoss).Npc(NPCID.CultistBossClone).Npc(NPCID.CultistDevote).Npc(NPCID.CultistArcherBlue).Npc(NPCID.CultistArcherWhite)
				.Diagram(RiteKind.TrueNameSong).See("research.truename", "arcana.signature", "arcana.pillar", "npc.scholar");

			// Names the text may use as links: the page opens from a click on these words.
			CodexIndex.RegisterAlias("arcana.cultist", "真名点唱", "真名点唱秘印");

			// Leads in from the older pages (the three-state codex shows a locked page only when an open page mentions it).
			CodexRegistry.Get("arcana.overview")?.See("arcana.cultist");
			CodexRegistry.Get("research.truename")?.See("arcana.cultist");
			CodexRegistry.Get("npc.scholar")?.See("arcana.cultist");
		}
	}
}
