namespace ArcaneResonance.Content.Codex
{
	public static partial class CodexData
	{
		/// <summary>
		/// M5 B (plan 1.2, M3 t6-review 3.6): the pages that no other page led to (found again by parsing every <c>.See(...)</c> and route-step link of
		/// CodexData*.cs: herbs.lingering, guide.home, guide.route_alchemy, research.n_glyph3, settings.client, settings.debug, and arcana.brain, which only a
		/// route step led to). Without a lead-in such a page can never show up as "pending" (the hint state) before its own rule opens it.
		/// The links go into pages that already exist and are opened by the player earlier or at the same time, and are written here so that no other group's
		/// data file is touched. <c>Get(...)?.See</c> skips a page that is not registered.
		/// </summary>
		private static void M5B()
		{
			CodexRegistry.Get("guide.glossary")?.See("guide.home");
			CodexRegistry.Get("guide.home")?.See("guide.route_alchemy");
			CodexRegistry.Get("arcana.overview")?.See("arcana.brain");
			CodexRegistry.Get("research.notes")?.See("research.n_glyph3");
			CodexRegistry.Get("herbs.basics")?.See("herbs.lingering");
			CodexRegistry.Get("settings.server")?.See("settings.client");
			CodexRegistry.Get("settings.client")?.See("settings.debug");
		}
	}
}
