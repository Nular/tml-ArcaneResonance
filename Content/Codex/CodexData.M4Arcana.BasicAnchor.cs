using ArcaneResonance.Content.Ritual.Arcana.BasicAnchor;

namespace ArcaneResonance.Content.Codex
{
	public static partial class CodexData
	{
		/// <summary>
		/// M4 generic arcanum, anchor (T5-c) (M4 plan 2.2 0-12): the page "arcana.basics" is written in CodexData.M4Arcana.BasicBind.cs (one page for the four plain arcana, its text in
		/// Localization/*_Mods.ArcaneResonance.Codex.M4ArcanaBasicBind.hjson). This file only hangs the sigil on it, so P on the sigil opens the page.
		/// </summary>
		private static void M4ArcanaBasicAnchor()
		{
			CodexRegistry.Get("arcana.basics")?.Item<GenericAnchorSigil>();
		}
	}
}