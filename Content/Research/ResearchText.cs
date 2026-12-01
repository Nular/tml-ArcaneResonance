using System.Collections.Generic;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Research
{
	/// <summary>
	/// Research-line system texts under Mods.ArcaneResonance.Research.*. The English defaults below are used until the
	/// integration item writes the keys into the two hjson files (group A does not edit shared files).
	/// </summary>
	public sealed class ResearchText : ModSystem
	{
		private static readonly Dictionary<string, string> defaults = new() {
			// scanning
			["Scan.Gain"] = "Scanned {0}: {1}",
			["Scan.Diminished"] = "Scanned {0} again: {1} (less each time)",
			["Scan.Exhausted"] = "You have learned all {0} can teach.",
			["Scan.Nothing"] = "Nothing to read there.",
			["Scan.Clue"] = "Signature clue for {0}: {1}",
			// table
			["Table.Title"] = "Research Table",
			["Table.Notes"] = "Notes",
			["Table.Cost"] = "Cost:",
			["Table.Complete"] = "Complete",
			["Table.Assist"] = "Assist (x2 cost)",
			["Table.Clear"] = "Clear board",
			["Table.Help"] = "Link every anchor. Neighbours link when they are the same aspect, next on the ring, or a composite and its part. Left-click places the chosen aspect, right-click removes it. Each placed hex costs 1 point when you complete.",
			["Table.Linked"] = "All anchors linked.",
			["Table.NotLinked"] = "Anchors not linked yet.",
			["Table.Done"] = "Already researched.",
			["Table.Locked"] = "Needs first: {0}",
			["Table.Unlocks"] = "Unlocks: {0}",
			["Table.NotEnough"] = "Not enough aspect points. Scan more things with the Observation Prism.",
			["Table.Learned"] = "Research complete: {0}. New recipes unlocked.",
			["Table.InUse"] = "{0} is using this table.",
			["Table.Pick"] = "Pick a note on the left.",
			// codex
			["Codex.Title"] = "Codex",
			["Codex.Next"] = "Next: {0}",
			["Codex.TabScans"] = "Scanned",
			["Codex.TabResearch"] = "Research",
			["Codex.TabArcana"] = "Arcana",
			["Codex.ScanCount"] = "{0} kinds scanned",
			["Codex.ScanRow"] = "{0}  ({1}/{2})",
			["Codex.NoteDone"] = "[done] {0}",
			["Codex.NoteOpen"] = "[open] {0}",
			["Codex.NoteLocked"] = "[locked] {0} - needs {1}",
			["Codex.KnownArcana"] = "Known arcana",
			["Codex.None"] = "(none yet)",
			["Codex.Clues"] = "Signature clues",
			["Codex.Counters"] = "Counters seen",
			["Codex.CounterRow"] = "{0}: {1} worked (x{2})",
			["Codex.Attempts"] = "Tries",
			["Codex.AttemptNone"] = "{0}: {1} - no resonance",
			["Codex.AttemptWeak"] = "{0}: {1} - faint resonance",
			["Codex.AttemptWorked"] = "{0}: {1} - it worked",
			["Codex.Hint.Scan"] = "Scan {0} more kinds of things with the Observation Prism (hold left mouse for 1 second).",
			["Codex.Hint.Table"] = "Build a Research Table and link your first note.",
			["Codex.Hint.Mirror"] = "Research the note 'Mirror' at the Research Table.",
			["Codex.Hint.Crystal"] = "Grow a Fire-Order crystal next to lava where the aura is strong.",
			["Codex.Hint.Rite"] = "At night on the surface, set mirror pedestals in pairs around a rite core.",
			["Codex.Hint.Eye"] = "Release the Mirror Veil sigil when the Eye of Cthulhu starts dashing.",
			["Codex.Hint.Mountain"] = "Research the note 'Mountain': the slime king fears mud.",
			["Codex.Hint.Done"] = "Every M1 note is done. Wait for the next layer of the research tree.",
			// note names and bodies
			["Notes.Mirror.Name"] = "Mirror",
			["Notes.Mirror.Body"] = "An eye opened too wide fears mirrors. Bind fire into order, set it between two mirrors at night.",
			["Notes.Mountain.Name"] = "Mountain",
			["Notes.Mountain.Body"] = "What is sticky fears mud. Earth and water, pressed down under rain.",
			["Notes.GlyphsFirst.Name"] = "First Glyphs",
			["Notes.GlyphsFirst.Body"] = "A spell is a shape that flies, burns and pushes.",
			["Notes.GlyphsForms.Name"] = "Glyph Forms",
			["Notes.GlyphsForms.Body"] = "The same fire can be thrown, held in the hand, or called from the sky.",
			["Notes.GlyphsWorld.Name"] = "Glyphs of the World",
			["Notes.GlyphsWorld.Body"] = "Every spell also works on the world: cold makes bridges, force digs.",
			["Notes.Herbs.Name"] = "Herbalism",
			["Notes.Herbs.Body"] = "Plants drink the aura. A clay pot cooks what they hold.",
			["Notes.Crystals.Name"] = "Crystals",
			["Notes.Crystals.Body"] = "Stone remembers what flows around it. A seed of glass learns it slowly.",
			["Notes.Rain.Name"] = "Rain Calling",
			["Notes.Rain.Body"] = "Draw a circle in chalk and ask the sky.",
			["Notes.Anchor.Name"] = "Anchor",
			["Notes.Anchor.Body"] = "The wall wants to keep moving. Nail it down in the depths, under a full moon, between iron piles.",
			["Notes.Anchor.Gate"] = "defeat the Eye of Cthulhu, the Eater of Worlds or the Brain of Cthulhu",
		};

		private static readonly Dictionary<string, LocalizedText> cache = new();

		/// <summary>Text under Mods.ArcaneResonance.Research.{key}.</summary>
		public static LocalizedText Get(string key)
		{
			if (cache.TryGetValue(key, out LocalizedText t))
				return t;
			string def = defaults.TryGetValue(key, out string d) ? d : key;
			t = ModContent.GetInstance<ArcaneResonance>().GetLocalization("Research." + key, () => def);
			cache[key] = t;
			return t;
		}

		public static string Format(string key, params object[] args) => Get(key).Format(args);

		/// <summary>Display name of a research id, from Research.Names.{id with '.' -> '_'} (same key as ResearchConditions).</summary>
		public static string IdName(string id) =>
			ModContent.GetInstance<ArcaneResonance>().GetLocalization($"Research.Names.{id.Replace('.', '_')}", () => id).Value;

		public override void SetStaticDefaults()
		{
			foreach (string key in defaults.Keys)
				Get(key);
		}

		public override void Unload() => cache.Clear();
	}
}
