using ArcaneResonance.Content.Ritual.Arcana.BasicAnchor;
using ArcaneResonance.Content.Ritual.Arcana.BasicBind;
using ArcaneResonance.Content.Ritual.Arcana.BasicMirror;
using ArcaneResonance.Content.Ritual.Arcana.BasicSummon;
using ArcaneResonance.Content.Ritual.Arcana.GenericArcana;

namespace ArcaneResonance.Content.Codex
{
	public static partial class CodexData
	{
		/// <summary>
		/// M4 generic arcana (T5-b block, T5-c mirror / anchor / summon) (M4 plan 2.2 0-12, 4.2 `arcana.basics`): one page for the four plain versions. Text in
		/// Localization/*_Mods.ArcaneResonance.Codex.M4ArcanaBasicBind.hjson (TextPrefix "M4ArcanaBasicBind"); the other three arcana's files only add their sigils and
		/// their P-key jumps to this page (CodexData.M4Arcana.BasicMirror / BasicAnchor / BasicSummon).
		/// arcana.basics is led out of arcana.overview, arcana.burst and arcana.domain (the other two plain arcana). It opens with the note 「五形之余」, any of the four
		/// arcana's research, or a sigil in the bag.
		/// </summary>
		private static void M4ArcanaBasicBind()
		{
			E("arcana.basics", "arcana").TextPrefix("M4ArcanaBasicBind")
				.Locked(Any(R(BasicsNote.NoteId), R(BindRite.ArcanumId), R(MirrorRite.ArcanumId), R(AnchorRite.ArcanumId), R(SummonRite.ArcanumId),
					Owned<GenericBlockSigil>(), Owned<GenericMirrorSigil>(), Owned<GenericAnchorSigil>(), Owned<GenericSummonSigil>()))
				.Item<GenericBlockSigil>()
				.See("arcana.burst", "arcana.domain", "arcana.signature", "rite.pedestal");

			// Names the text may use as links: the page opens from a click on these words.
			CodexIndex.RegisterAlias("arcana.basics", "五形之余", "通用封锁", "通用封锁秘印", "封锁符", "通用镜像", "通用锚定", "通用唤引");

			// Leads in from the older pages (the three-state codex shows a locked page only when an open page mentions it).
			CodexRegistry.Get("arcana.overview")?.See("arcana.basics");
			CodexRegistry.Get("arcana.burst")?.See("arcana.basics");
			CodexRegistry.Get("arcana.domain")?.See("arcana.basics");
		}
	}
}
