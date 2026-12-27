using System.Collections.Generic;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Glyphs.UI
{
	/// <summary>
	/// Assembly UI texts under Mods.ArcaneResonance.Glyphs.Assembly.*. The English defaults below are used until a
	/// hjson key is present; both hjson files carry the same keys (Localization/*.hjson).
	/// M3-g2 (m3-glyph-combo 9, 10 step 2): the editor now works on whole pages, not one chain, so most keys here
	/// talk about "发" (release), "编排" (arrangement) and the <see cref="Common.Casting.PageProblem"/> names.
	/// </summary>
	public sealed class GlyphUIText : ModSystem
	{
		private static readonly Dictionary<string, string> defaults = new() {
			["Title"] = "Glyph Assembly",
			["Palette"] = "Researched glyphs",
			["KindForm"] = "Form",
			["KindEffect"] = "Effect",
			["KindEnhance"] = "Enhance",
			["KindControl"] = "Control",
			["KindTrigger"] = "Trigger",
			["Slot"] = "Page {0}",
			["SlotActive"] = "Page {0} (active)",
			["SlotLocked"] = "Page {0} opens at binding tier 2 or after the Eye of Cthulhu, Eater of Worlds, Brain of Cthulhu or Skeletron",
			["SlotBinding"] = "Page {0} opens at binding tier {1}",
			["Head"] = "Head",
			["Hover"] = "{0} ({1}), delay {2}, mana +{3}, {4}",
			["HoverLocked"] = "{0}: not researched",
			["PlaceForm"] = "starts a sentence",
			["PlaceModifier"] = "inside a sentence or the head",
			["PlaceModifierBody"] = "inside a sentence",
			["Help"] = "Drag a glyph into a cell. Right-click or drag it out to remove it. Click a page number to preview it. Gold marks the equipped page, blue the preview. Use the arrows to see more releases. Each sentence starts with a form and takes up to 3 more glyphs. Head glyphs affect every sentence. Red or empty rows keep the last saved page.",
			["Saved"] = "Page {0}: {1}",
			["InsertPause"] = "Insert Pause at cell {0} and save",
			["Cleared"] = "Page {0} is empty: it keeps its last page",
			["CircleCount"] = "Circles placed: {0} / {1}",
			["NoBook"] = "Carry a glyph book to assemble glyphs.",
			["NeedTable"] = "Stand next to a research table or a research desk to assemble glyphs.",
			["Danger"] = "Too dangerous here: a boss or an event is near.",

			["Problem.Empty"] = "Empty",
			["Problem.TooLong"] = "Too long: at most {0} cells",
			["Problem.NotResearched"] = "Not researched or unknown glyph",
			["Problem.NoForm"] = "A sentence must start with a form",
			["Problem.Rule"] = "Not allowed: Split and Chain together; Seek only with Bolt / Touch / Strike; Delay only with Bolt / Strike / Foot",
			["Problem.HeadBad"] = "The head would push this sentence past 3 modifiers",
			["Problem.GroupBad"] = "Split the release. Limit it to 6 sentences and one each of Self, Foot, Orbit, Summon and Eclipse.",
			["Problem.TooManyProjectiles"] = "Over 12 projectiles in one release. Add Pause or remove Split.",
			["Problem.CastEmpty"] = "Nothing to chant: a Double or Triple Cast needs enough sentences after it, and the page does not wrap around",
			["Problem.TriggerBad"] = "A trigger cannot reach it: Trigger fits Bolt / Touch / Strike, Timer fits Bolt; a sub-clause must be Bolt / Touch / Strike / Foot",
			["Problem.TriggerEmpty"] = "Nothing follows the trigger: Trigger and Timer must be followed by a sentence, not the page end or a chant",
			["Problem.TooDeep"] = "Triggers nested too deep: a trigger inside a sub-clause needs binding tier 4 or higher (tiers 1-3 allow one level)",
			["HeadHint"] = "Head slot: drop an effect or enhancement here, it applies to every sentence on the page",

			["ReleaseLine"] = "Release {0}: {1} sentence(s) | delay {2} | wait {3} | damage {4} | mana {5} | projectiles {6}/12",
			["ArrangeLine"] = "arrangement x{0:0.00} (cap 1.61)",
			["ArrangeCapped"] = " - capped",
			["RotationLine"] = "Rotation: single-target DPS {0:0.0} | mana/s {1:0.0}",

			["BookHint"] = "Press {0} next to a research table or desk to assemble pages",
			["BookUnbound"] = "Bind Glyph Assembly in Controls, then use it beside a research table or desk",
		};

		private static readonly Dictionary<string, LocalizedText> cache = new();

		internal static string ClosedPage(int slot)
		{
			int tier = GlyphLayout.UnlockTier(slot);
			return tier == 2 ? Format("SlotLocked", slot + 1) : Format("SlotBinding", slot + 1, tier);
		}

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
