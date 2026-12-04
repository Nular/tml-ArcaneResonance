using System;
using Terraria.Localization;

namespace ArcaneResonance.Content.Codex
{
	/// <summary>
	/// Text of the manual. Keys sit under Mods.ArcaneResonance.Codex.* and come from
	/// Localization/{culture}_Mods.ArcaneResonance.Codex.hjson (separate files, so the big hjson files stay untouched).
	/// Lookups never register keys, so tML does not rewrite these files.
	/// M3 round 3: a page of a group (<see cref="CodexEntry.TextPrefix"/>) keeps its text in its own file
	/// Localization/{culture}_Mods.ArcaneResonance.Codex.M3X.hjson, so its Entries.{id}.* keys resolve under
	/// Mods.ArcaneResonance.Codex.M3X.* (tML takes the key prefix from the file name: LocalizationLoader.TryGetCultureAndPrefixFromPath).
	/// Callers keep writing the same keys ("Entries.{id}.Title"); Full picks the file's root.
	/// </summary>
	public static class CodexText
	{
		private const string Root = "Mods.ArcaneResonance.Codex.";

		/// <summary>The full key. "Entries.{id}.…" of a page with a text prefix goes under that prefix; everything else under the main root.</summary>
		private static string Full(string key)
		{
			if (key.StartsWith("Entries.", StringComparison.Ordinal)) {
				// The id has dots itself ("arcana.plantera"), so cut segments off the end until a page is found.
				string rest = key.Substring(8);
				while (rest.Length > 0) {
					CodexEntry e = CodexRegistry.Get(rest);
					if (e != null)
						return (e.TextRoot ?? Root) + key;
					int dot = rest.LastIndexOf('.');
					if (dot < 0)
						break;
					rest = rest.Substring(0, dot);
				}
			}
			return Root + key;
		}

		public static bool Has(string key) => Language.Exists(Full(key));

		/// <summary>The text, or the key itself when missing (so a hole shows up in the page instead of hiding).</summary>
		public static string Get(string key) => Language.GetTextValue(Full(key));

		/// <summary>The text, or null when the key does not exist (optional blocks).</summary>
		public static string Opt(string key) => Has(key) ? Get(key) : null;

		public static string Format(string key, params object[] args) => Language.GetTextValue(Full(key), args);

		public static string Title(string id) => Get($"Entries.{id}.Title");

		public static string CategoryName(string id) => Get($"Categories.{id}.Name");
	}
}
