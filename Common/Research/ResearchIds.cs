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

		/// <summary>All M1 ids, for the debugger's "unlock all" and for validation.</summary>
		public static readonly string[] M1 = {
			NoteMirror, NoteMountain,
			GlyphBolt, GlyphTouch, GlyphSelf, GlyphStrike, GlyphIgnite, GlyphFreeze, GlyphDig, GlyphPush,
			HerbEmberbloom, HerbMossbell, HerbRainlily, CrystalSeed, CrystalBookCore, CrucibleClay,
			DiagramMirror, DiagramDomain, ArcanumMirrorVeil, ArcanumMountainSeal, RiteRain,
		};
	}
}
