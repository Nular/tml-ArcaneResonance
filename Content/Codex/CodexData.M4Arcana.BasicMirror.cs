using ArcaneResonance.Content.Ritual.Arcana.BasicMirror;

namespace ArcaneResonance.Content.Codex
{
	public static partial class CodexData
	{
		/// <summary>
		/// M4 generic arcanum, mirror (T5-c) (M4 plan 2.2 0-12): the page "arcana.basics" is written in CodexData.M4Arcana.BasicBind.cs (one page for the four plain arcana, its text in
		/// Localization/*_Mods.ArcaneResonance.Codex.M4ArcanaBasicBind.hjson). This file only hangs the sigil on it, so P on the sigil opens the page.
		/// </summary>
		private static void M4ArcanaBasicMirror()
		{
			CodexRegistry.Get("arcana.basics")?.Item<GenericMirrorSigil>();
		}
	}
}