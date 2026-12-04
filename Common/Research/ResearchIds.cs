using System;
using System.Collections.Generic;

namespace ArcaneResonance.Common.Research
{
	/// <summary>
	/// Every research unlock id of M1 (chosen-design 11.1, plan-review 1.3 / 4.4). A writes them, B and C only read
	/// through <c>player.Arcane().IsUnlocked(id)</c>. Format "group.Kind.Name"; never rename a shipped id (saves keep them).
	/// Ids marked [slice] are used by the M1-1 vertical slice; the rest are reserved for the full M1.
	/// </summary>
	public static class ResearchIds
	{
		// ---- A: notes (research table) ----
		/// <summary>[slice] Mirror note: unlocks Emberbloom, crystal seeds, the mirror diagram and Mirror Veil.</summary>
		public const string NoteMirror = "A.Note.Mirror";
		public const string NoteMountain = "A.Note.Mountain";
		/// <summary>Glyph branch, layer 1: Bolt, Ignite, Push.</summary>
		public const string NoteGlyphsFirst = "A.Note.GlyphsFirst";
		/// <summary>Glyph branch: the forms Touch, Self, Strike, and the glyph book.</summary>
		public const string NoteGlyphsForms = "A.Note.GlyphsForms";
		/// <summary>Glyph branch: the world effects Freeze, Dig.</summary>
		public const string NoteGlyphsWorld = "A.Note.GlyphsWorld";
		/// <summary>Alchemy branch: Mossbell, Rainlily, clay crucible.</summary>
		public const string NoteHerbs = "A.Note.Herbs";
		/// <summary>Alchemy branch: crystal seeds and book cores.</summary>
		public const string NoteCrystals = "A.Note.Crystals";
		/// <summary>Rite branch: chalk and the rain-calling rite.</summary>
		public const string NoteRain = "A.Note.Rain";

		// ---- A: tools ----
		/// <summary>Glyph book (3 slots in M1, made by group A2).</summary>
		public const string ToolGlyphBook = "A.Tool.GlyphBook";

		// ---- A: glyphs (8 in M1) ----
		public const string GlyphBolt = "A.Glyph.Bolt";
		public const string GlyphTouch = "A.Glyph.Touch";
		public const string GlyphSelf = "A.Glyph.Self";
		public const string GlyphStrike = "A.Glyph.Strike";
		public const string GlyphIgnite = "A.Glyph.Ignite";
		public const string GlyphFreeze = "A.Glyph.Freeze";
		public const string GlyphDig = "A.Glyph.Dig";
		public const string GlyphPush = "A.Glyph.Push";

		// ---- B: herbs (3), crystals, crucible ----
		/// <summary>[slice]</summary>
		public const string HerbEmberbloom = "B.Herb.Emberbloom";
		public const string HerbMossbell = "B.Herb.Mossbell";
		public const string HerbRainlily = "B.Herb.Rainlily";
		/// <summary>[slice] Crystal seeds.</summary>
		public const string CrystalSeed = "B.Crystal.Seed";
		public const string CrystalBookCore = "B.Crystal.BookCore";
		public const string CrucibleClay = "B.Crucible.Clay";

		// ---- C: diagrams, arcana, small rites ----
		/// <summary>[slice] Mirror form diagram (left-right symmetric pedestals).</summary>
		public const string DiagramMirror = "C.Diagram.Mirror";
		public const string DiagramDomain = "C.Diagram.Domain";
		/// <summary>[slice]</summary>
		public const string ArcanumMirrorVeil = "C.Arcanum.MirrorVeil";
		public const string ArcanumMountainSeal = "C.Arcanum.MountainSeal";
		public const string RiteRain = "C.Rite.Rain";
		/// <summary>Chalk for drawing rite diagrams (chosen-design 11.1 M1 C).</summary>
		public const string ToolChalk = "C.Tool.Chalk";

		/// <summary>All M1 ids, for the debugger's "unlock all" and for validation.</summary>
		public static readonly string[] M1 = {
			NoteMirror, NoteMountain, NoteGlyphsFirst, NoteGlyphsForms, NoteGlyphsWorld, NoteHerbs, NoteCrystals, NoteRain,
			ToolGlyphBook,
			GlyphBolt, GlyphTouch, GlyphSelf, GlyphStrike, GlyphIgnite, GlyphFreeze, GlyphDig, GlyphPush,
			HerbEmberbloom, HerbMossbell, HerbRainlily, CrystalSeed, CrystalBookCore, CrucibleClay,
			DiagramMirror, DiagramDomain, ArcanumMirrorVeil, ArcanumMountainSeal, RiteRain, ToolChalk,
		};

		// ---- M2 gate (R1, 镇渊钉): fixed ids, written here once in M2-2 ----
		/// <summary>Note "锚": anchor diagram, abyss piles and the 镇渊钉 arcanum.</summary>
		public const string NoteAnchor = "A.Note.Anchor";
		public const string DiagramAnchor = "C.Diagram.Anchor";
		public const string ArcanumAbyssNail = "C.Arcanum.AbyssNail";

		/// <summary>
		/// Id prefix of each M2 group (plan.md 2.3). A group defines its ids as constants in its own folder
		/// (for example Content/Research/A1ResearchIds.cs) and registers them from OnModLoad with <see cref="RegisterM2"/>,
		/// so this file is not edited again in M2.
		/// </summary>
		public static readonly string[] M2Prefixes = {
			"A.M2a.", // A1 research
			"A.M2g.", // A2 glyphs
			"A.M2u.", // A3 assembly UI and circle form
			"B.M2a.", // B1 cultivation
			"B.M2b.", // B2 inlay, mana, potions
			"C.M2a.", // C1 discord, purify
			"C.M2b.", // C2 ley lines, weather
			"C.M2r.", // R4 / R5 arcana and wards
			"A.M3s4.", // M3 S4: aspect synthesis tree (design m3-systems.md 7 节 S4)
			"A.M3c.", // M3 R3: real rebinding-tier research notes (design m3-systems.md 5.7.4, M3cResearchIds.cs)
			// M3 round 3 (round3-plan 0-6), reserved once so no group edits this file again. Each group defines its ids as
			// constants in its own folder and registers them with RegisterM2.
			"A.M3d.", // Dualism notes (T1, T2-D)
			"A.M3s.", // seal slot and new glyphs (T2-G)
			"B.M3h.", // herbs (T1, T2-D)
			"B.M3x.", // crystals and infusion rites (T2-E)
			"B.M3i.", // inlay effects, rune shards (T2-F)
			"B.M3e.", // mana pool: tuning, deep pool (T2-A)
			"C.M3t.", // tuning towers (T2-A)
			"C.M3g.", // arcane grove (T2-B)
			"C.M3d.", // discord spread and tide (T2-C)
			"C.M3r.", // M3 arcana and wards (T1, T4, T5)
			// M4 (plan 2.2 0-13), reserved once in T0. Ids shared by several groups are constants in M4Ids.cs.
			"A.M4i.", // insight and forbidden notes / glyphs (T2-A, T2-B)
			"A.M4u.", // ultimate glyphs and pool swallow (T2-B)
			"A.M4b.", // gold and quintessence binding notes (T2-F)
			"B.M4p.", // philosopher's cauldron, celestial and clarity potions (T2-C)
			"B.M4x.", // star core, aether crystal (T1, T2-F)
			"B.M4e.", // accessories (T2-E)
			"C.M4n.", // node transplant and creation (T2-D)
			"C.M4s.", // sky rites (T2-D)
			"C.M4r.", // M4 arcana and wards (T1, T4, T5)
		};

		private static readonly List<string> m2 = new() { NoteAnchor, DiagramAnchor, ArcanumAbyssNail };

		/// <summary>All M2 ids: the gate ids above plus everything groups registered. For "unlock all M2" and validation.</summary>
		public static IReadOnlyList<string> M2 => m2;

		/// <summary>Call from ModSystem.OnModLoad. Throws when an id is outside every M2 group prefix or registered twice.</summary>
		public static void RegisterM2(params string[] ids)
		{
			foreach (string id in ids) {
				bool ok = false;
				foreach (string prefix in M2Prefixes)
					ok |= id.StartsWith(prefix, StringComparison.Ordinal);
				if (!ok)
					throw new ArgumentException($"Research id '{id}' is outside the M2 group prefixes.");
				if (m2.Contains(id))
					throw new InvalidOperationException($"Research id '{id}' registered twice.");
				m2.Add(id);
			}
		}

		internal static void UnloadM2() => m2.RemoveRange(3, m2.Count - 3);
	}
}
