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
			["Scan.PlacedTorch"] = "a placed torch",
			["Scan.LiquidWater"] = "Water",
			["Scan.LiquidLava"] = "Lava",
			["Scan.LiquidHoney"] = "Honey",
			["Scan.LiquidShimmer"] = "Shimmer",
			["Scan.SkyDay"] = "Clear daytime sky",
			["Scan.SkyNight"] = "Night sky",
			["Scan.SkyRain"] = "Rainy sky",
			["Scan.SkyBloodMoon"] = "Blood moon sky",
			["Scan.SkyEclipse"] = "Eclipsed sky",
			// table
			["Table.Title"] = "Research Table",
			["Table.Notes"] = "Notes",
			["Table.Cost"] = "Cost:",
			["Table.BoardControls"] = "Left: place  Right: lift",
			["Table.BoardHelpTag"] = "How to link",
			["Table.OpeningNote"] = "Opening note…",
			["Table.PickAgain"] = "Click the note again to open its board.",
			["Table.AssistShort"] = "Skip for ×{0}",
			["Table.AssistPay"] = "Pay the amounts below to learn this note without linking the board.",
			["Table.Complete"] = "Complete",
			["Table.Assist"] = "Skip for ×2",
			["Table.Clear"] = "Clear",
			["Table.Help"] = "Choose an aspect below and connect all gold-rimmed cells. Each neighbour must match or be a direct ingredient of the other. Each cell borrows 1 point, returned before you pay.",
			["Table.Pieces"] = "On the board now, {0}. These points return before payment.",
			["Table.Linked"] = "All anchors linked.",
			["Table.NotLinked"] = "Link gold-rimmed cells with matching aspects or their ingredients.",
			["Table.Done"] = "Already researched.",
			["Table.Locked"] = "Requires {0}",
			["Table.Unlocks"] = "Unlocks: {0}",
			["Table.Missing"] = "Short by {0}",
			["Table.TryScan"] = "Scan {0} for {1}",
			["Table.Learned"] = "Research complete: {0}.",
			["Table.AfterFirstGlyphs"] = "Swap Bolt for Touch and see how far the flame reaches. Next, try Glyph Forms or Glyphs of the World.",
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
			["Codex.Attempts"] = "My attempts (best matches across worlds)",
			["Codex.LegacyClue"] = "Old note, world unknown · {0} · {1}",
			["Codex.OwnCounter"] = " (my sigils ×{0})",
			["Codex.AttemptNone"] = "{0}: {1} - no resonance",
			["Codex.AttemptWeak"] = "{0}: {1} - faint resonance",
			["Codex.AttemptMatched"] = "{0}: {1} - aspects matched",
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
			["Notes.GlyphsFirst.Body"] = "Bolt sends a flame into the distance. Touch sweeps it across the space in front of you.",
			["Notes.GlyphsForms.Name"] = "Glyph Forms",
			["Notes.GlyphsForms.Body"] = "The same fire can be thrown, held in the hand, or called from the sky.",
			["Notes.GlyphsWorld.Name"] = "Glyphs of the World",
			["Notes.GlyphsWorld.Body"] = "Every spell also works on the world: cold makes bridges, force digs.",
			["Notes.Herbs.Name"] = "Herbalism",
			["Notes.Herbs.Body"] = "Plants drink the aura. A clay pot cooks what they hold.",
			["Notes.Crystals.Name"] = "Crystals",
			["Notes.Crystals.Body"] = "Stone remembers what flows around it. A seed of glass learns it slowly.",
			["Notes.Rain.Name"] = "Rain Calling",
			["Notes.Rain.Body"] = "Call rain on the surface. Unlocks the Rite Core and Rain Basins. No crystal needed.",
			["Notes.Anchor.Name"] = "Anchor",
			["Notes.Anchor.Body"] = "The wall wants to keep moving. Nail it down in the depths, under a full moon, between iron piles.",
			["Notes.Anchor.Gate"] = "defeat the Eye of Cthulhu, the Eater of Worlds or the Brain of Cthulhu",
			// ---- M2 A1 ----
			["Notes.NeedFragment"] = "read a note fragment (the Scholar sells them)",
			["Notes.Hidden"] = "???",
			["Notes.TrueName.Name"] = "True Names",
			["Notes.TrueName.Body"] = "Every great beast hides a name made of runes. Watch it fight and the runes light up one by one.",
			["Notes.TrueName.Gate"] = "defeat King Slime or the Eye of Cthulhu",
			["Notes.Desk.Name"] = "The Study",
			["Notes.Desk.Body"] = "A table holds a note; a desk holds a library. Deeper notes need a desk where the aura runs strong.",
			["Notes.GlyphsDeep.Name"] = "Deep Glyphs",
			["Notes.GlyphsDeep.Body"] = "Under the first glyphs lie others: wind that splits, chaos that seeks.",
			["Notes.Brewing.Name"] = "Second Brewing",
			["Notes.Brewing.Body"] = "Water and fire, three at a time, in brass.",
			["Notes.Circles.Name"] = "Second Circles",
			["Notes.Circles.Body"] = "Order laid on earth holds what moves across it.",
			["Notes.Purity.Name"] = "Purity",
			["Notes.Purity.Body"] = "What is out of tune can be tuned again. Life and order, drawn in a ring.",
			["Notes.Ley.Name"] = "Ley Lines",
			["Notes.Ley.Body"] = "The nodes are not alone. Earth carries the void between them like a river.",
			["Table.NeedDesk"] = "This note needs a Research Desk.",
			["Table.NeedAura"] = "This note needs aura {0} at the desk (here: {1}).",
			["Table.WaitAura"] = "Waiting for local aura readings…",
			["Table.SiteReady"] = "Desk site  {0}/{1}  ·  Enough aura for tier 2 notes",
			["Table.SiteLow"] = "Desk site  {0}/{1}  ·  Need {2} more. Use chalk to look for a nearby node.",
			["Table.TierTable"] = "Table level 1 - aura {0}",
			["Table.TierDesk"] = "Desk level 2 - aura {0}",
			["Table.AssistDesk"] = "Skip for ×1.5",
			// ---- M3 S4: the "合成" page (design 3.3) ----
			["Table.Synth"] = "Synthesize",
			["Table.SynthBack"] = "Back to board",
			["Table.SynthTitle"] = "Aspect Synthesis",
			["Table.SynthPick"] = "Pick two aspects.",
			["Table.SynthGo"] = "Synthesize",
			["Table.SynthNeedNote"] = "Research the note 'Aspect Synthesis' first.",
			["Table.SynthLocked"] = "Something higher up has no shape yet.",
			["Table.SynthNoRecipe"] = "No reaction.",
			["Table.SynthNotEnough"] = "Each slot needs 2 points.",
			["Table.SynthMade"] = "Made {0}.",
			["Notes.AspectSynthesis.Name"] = "First Note",
			["Notes.AspectSynthesis.Body"] = "All things keep one key. Two notes meet, and make a new one.",
			// ---- M3 R3 (design 5.7.4): a note per rebinding tier, instead of the stage gate alone ----
			["Notes.RebindTin.Name"] = "Rite of the Tin Tier",
			["Notes.RebindTin.Body"] = "Order is fire shaped by wind. Bind it into tin, under the open sky.",
			["Notes.RebindIron.Name"] = "Rite of the Iron Tier",
			["Notes.RebindIron.Body"] = "War tempers fire into iron. What the walking wall left behind remembers that heat.",
			["Notes.RebindCopper.Name"] = "Rite of the Copper Tier",
			["Notes.RebindCopper.Body"] = "Life drinks earth and water both. Copper grows green the same slow way.",
			["Notes.RebindMercury.Name"] = "Rite of the Mercury Tier",
			["Notes.RebindMercury.Body"] = "Wind keeps no shape; the deep keeps none either. Quicksilver is their cousin.",
			["Notes.RebindSilver.Name"] = "Rite of the Silver Tier",
			["Notes.RebindSilver.Body"] = "Water remembers the moon. Silver is water that stopped moving.",
			["Notes.RebindTin.Gate"] = "defeat the Slime King",
			["Notes.RebindIron.Gate"] = "defeat Skeletron",
			["Notes.RebindCopper.Gate"] = "enter hardmode",
			["Notes.RebindMercury.Gate"] = "defeat all 3 mechanical bosses",
			["Notes.RebindSilver.Gate"] = "defeat Plantera",
			["Clue.Scan"] = "Signature clue for {0}: {1}",
			["Clue.TrueName"] = "Half of the true name of {0} is read: {1}",
			["Clue.Attempt"] = "The counter showed the signature of {0}: {1}",
			["Clue.Note"] = "A note hints at {0}: {1}",
			["Clue.Scholar"] = "From the Scholar's rumor, {0}: {1}",
			["Clue.FromTeam"] = "{0} shared a clue for {1}: {2}",
			["TrueName.Title"] = "Book of True Names",
			["TrueName.Empty"] = "No pages yet. Carry this book while you fight a boss.",
			["TrueName.Clues"] = "Signature: {0}",
			["TrueName.NoSig"] = "Runes for True Name Chant: {0}/4",
			["TrueName.Study"] = "Light 4 runes here to learn {0}.",
			["TrueName.Studied"] = "Learned glyph: {0}",
			["TrueName.HalfHint"] = "{0} more runes to read half the name (that shows the second aspect).",
			["TrueName.HalfDone"] = "Half the name is read.",
			["TrueName.Counter"] = "Counter seen: {0} (x{1})",
			["TrueName.HalfNoSig"] = "Half of {0}’s name is lit. These runes count toward your chant.",
			["TrueName.HalfKnown"] = "Half of the true name of {0} is read. You knew that aspect already.",
			["Fragment.Found"] = "The fragment tells of a hidden note: {0}. It is now on your research table.",
			["Fragment.Spare"] = "Nothing new on this page. You learn a little: {0} +{1}.",
			["Scholar.Line.Any1"] = "Scan everything. Even a pebble remembers what flowed past it.",
			["Scholar.Line.Any2"] = "A rite is a sentence. The boss is the one who has to hear it.",
			["Scholar.Line.Early"] = "The big slime and the great eye are good first lessons. Watch them before you strike.",
			["Scholar.Line.Eye"] = "The eye is gone. The worm and the brain below are older and stranger.",
			["Scholar.Line.Evil"] = "There is an old man at the dungeon door. Something wears him like a coat.",
			["Scholar.Line.Skeletron"] = "Below the world a wall walks. It only gets faster. Nail it, if you can.",
			["Scholar.Line.Hardmode"] = "The world has turned. My notes will need a new layer.",
			["Scholar.Line.Book"] = "Carry a Book of True Names when you fight. Every move a beast makes spells its name.",
			["Scholar.Rumor"] = "A rumor about {0}: {1}",
			["Scholar.AspectHint.Fire"] = "it is made of something that burns.",
			["Scholar.AspectHint.Water"] = "it is wet to the core.",
			["Scholar.AspectHint.Earth"] = "it is heavy as stone.",
			["Scholar.AspectHint.Air"] = "it is light as the wind.",
			["Scholar.AspectHint.Life"] = "it grows like a plant.",
			["Scholar.AspectHint.Void"] = "it is hollow, like the dark between stars.",
			["Scholar.AspectHint.Order"] = "it keeps to a strict pattern.",
			["Scholar.AspectHint.Chaos"] = "it never moves the same way twice.",
			["Scholar.ShopAfterBoss"] = "after the first boss",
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
