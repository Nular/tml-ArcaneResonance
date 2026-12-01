using System.Collections.Generic;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Glyphs.UI
{
	/// <summary>
	/// Assembly UI texts under Mods.ArcaneResonance.Glyphs.Assembly.*. The English defaults are used until integration
	/// writes the keys into both hjson files (docs/dev/m2/m2-a3.md, section "文本").
	/// </summary>
	public sealed class GlyphUIText : ModSystem
	{
		private static readonly Dictionary<string, string> defaults = new() {
			["Title"] = "Glyph Assembly",
			["Palette"] = "Researched glyphs",
			["Slot"] = "Slot {0}",
			["SlotActive"] = "Slot {0} (active)",
			["SlotLocked"] = "Slot {0}: opens after the Eye of Cthulhu, the Eater of Worlds / Brain of Cthulhu or Skeletron",
			["Stats"] = "Mana {0} / {1} / {2}, up to {3} projectiles",
			["Help"] = "Drag a glyph from the top into a slot. The first glyph is the form, the rest change it. Drag a glyph out of a slot or right-click it to take it out. Red rows are not saved: the book keeps its last working chain.",
			["Saved"] = "Slot {0}: {1}",
			["Cleared"] = "Slot {0} is empty: the book keeps its last chain",
			["KindForm"] = "Form",
			["KindEffect"] = "Effect",
			["KindOther"] = "Modifier",
			["Hover"] = "{0} ({1}), mana +{2}",
			["HoverLocked"] = "{0}: not researched",
			["CircleCount"] = "Circles placed: {0} / {1}",
			["NoBook"] = "Carry a glyph book to assemble glyphs.",
			["NeedTable"] = "Stand next to a research table to assemble glyphs.",
			["Danger"] = "Too dangerous here: a boss or an event is near.",
			["Problem.Empty"] = "Empty",
			["Problem.NoForm"] = "The first glyph must be a form",
			["Problem.FormNotFirst"] = "Only the first glyph can be a form",
			["Problem.Duplicate"] = "Each glyph once per chain",
			["Problem.TooLong"] = "Too long: at most {0} glyphs",
			["Problem.Unknown"] = "Unknown glyph",
			["Problem.NotResearched"] = "Not researched: {0}",
			["Problem.TooManyProjectiles"] = "Too many projectiles: {0} (at most 12)",
			["BookHint"] = "Press {0} next to a research table to assemble chains",
			["Problem.Rule"] = "Not allowed: Split and Chain together; Seek only with Bolt / Touch / Strike; Delay only with Bolt / Strike / Foot",
		};

		private static readonly Dictionary<string, LocalizedText> cache = new();

		public static LocalizedText Get(string key)
		{
			if (cache.TryGetValue(key, out LocalizedText t))
				return t;
			string def = defaults.TryGetValue(key, out string d) ? d : key;
			t = ModContent.GetInstance<ArcaneResonance>().GetLocalization("Glyphs.Assembly." + key, () => def);
			cache[key] = t;
			return t;
		}

		public static string Format(string key, params object[] args) => Get(key).Format(args);

		public override void SetStaticDefaults()
		{
			foreach (string key in defaults.Keys)
				Get(key);
		}

		public override void Unload() => cache.Clear();
	}
}
