using Terraria.Localization;

namespace ArcaneResonance.Content.Codex
{
	/// <summary>
	/// Text of the manual. Keys sit under Mods.ArcaneResonance.Codex.* and come from
	/// Localization/{culture}_Mods.ArcaneResonance.Codex.hjson (separate files, so the big hjson files stay untouched).
	/// Lookups never register keys, so tML does not rewrite these files.
	/// </summary>
	public static class CodexText
	{
		private const string Root = "Mods.ArcaneResonance.Codex.";

		public static bool Has(string key) => Language.Exists(Root + key);

		/// <summary>The text, or the key itself when missing (so a hole shows up in the page instead of hiding).</summary>
		public static string Get(string key) => Language.GetTextValue(Root + key);

		/// <summary>The text, or null when the key does not exist (optional blocks).</summary>
		public static string Opt(string key) => Has(key) ? Get(key) : null;

		public static string Format(string key, params object[] args) => Language.GetTextValue(Root + key, args);

		public static string Title(string id) => Get($"Entries.{id}.Title");

		public static string CategoryName(string id) => Get($"Categories.{id}.Name");
	}
}
