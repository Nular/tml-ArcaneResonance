using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Research.Insight;
using Terraria;

namespace ArcaneResonance.Content.Codex
{
	public static partial class CodexData
	{
		/// <summary>
		/// M4 group A, insight (M4 plan 2.2 0-12, 4.2): three pages in the research category. Text in Localization/*_Mods.ArcaneResonance.Codex.M4A.hjson (TextPrefix "M4A").
		///   research.insight   open once the first forbidden note is done; led out of research.notes and glyph.seal.
		///   research.whisper   open once insight has reached 30 (InsightPlayer.EverHearing, saved); led out of research.insight.
		///   research.forbidden open once the Lunatic Cultist is down; led out of research.insight.
		/// The lead-ins on the two older pages are added here (same as M3 did), so no older file changes.
		/// </summary>
		private static void M4A()
		{
			E("research.insight", "research").TextPrefix("M4A")
				.Locked(R(M4Ids.NoteVeil))
				.See("research.whisper", "research.forbidden", "research.notes", "research.truename");

			E("research.whisper", "research").TextPrefix("M4A")
				.Locked(p => p.GetModPlayer<InsightPlayer>().EverHearing)
				.See("research.insight", "research.truename", "research.signature");

			E("research.forbidden", "research").TextPrefix("M4A")
				.Locked(CodexCond.World(() => NPC.downedAncientCultist))
				.See("research.insight", "research.notes", "glyph.seal");

			CodexIndex.RegisterAlias("research.insight", "洞见", "洞见值");
			CodexIndex.RegisterAlias("research.whisper", "低语", "幻觉", "签名谜语");
			CodexIndex.RegisterAlias("research.forbidden", "禁忌研究", "禁忌笔记", "禁·一");

			// Leads in from the older pages (the three-state codex shows a locked page only when an open page mentions it).
			CodexRegistry.Get("research.notes")?.See("research.forbidden");
			CodexRegistry.Get("glyph.seal")?.See("research.insight");
		}
	}
}
