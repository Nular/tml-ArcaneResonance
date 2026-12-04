namespace ArcaneResonance.Common.Research
{
	/// <summary>
	/// M4 research ids that more than one group needs (M4 plan 2.2 0-13, plan-review M5). Frozen in T0: a group that registers or reads one of these
	/// uses the constant, and never defines the string again. The owning group registers the id with <see cref="ResearchIds.RegisterM2"/> from OnModLoad
	/// (the prefixes are in <see cref="ResearchIds.M2Prefixes"/>). Never rename a shipped id (saves keep them).
	/// Prefixes: A.M4i. insight and forbidden; A.M4u. ultimate and pool swallow; A.M4b. gold and quintessence binding; B.M4p. philosopher's cauldron;
	/// B.M4x. star core and aether crystal; B.M4e. accessories; C.M4n. nodes; C.M4s. sky rites; C.M4r. arcana.
	/// </summary>
	public static class M4Ids
	{
		// ---- The five forbidden notes (禁·一 .. 禁·五, m4-systems 1.6). T2-B registers the notes and what they unlock; T2-A only listens; T2-C uses Veil for the clarity potion. ----
		/// <summary>禁·一「破幕」: insight itself, the clarity potion, forbidden glyphs Rewind and VoidStep.</summary>
		public const string NoteVeil = "A.M4i.Note.Veil";
		/// <summary>禁·二「群盲」: the glyph Blindcrowd.</summary>
		public const string NoteBlind = "A.M4i.Note.Blind";
		/// <summary>禁·三「噬灵」: the glyph SoulEat.</summary>
		public const string NoteSoulEat = "A.M4i.Note.SoulEat";
		/// <summary>禁·四「星蚀」: the glyph Eclipse.</summary>
		public const string NoteEclipse = "A.M4i.Note.Eclipse";
		/// <summary>禁·五「以命代魔」: the glyph NameSeal.</summary>
		public const string NoteNameSeal = "A.M4i.Note.NameSeal";

		/// <summary>The five notes in order, for the insight group's "note completed" listener.</summary>
		public static readonly string[] ForbiddenNotes = { NoteVeil, NoteBlind, NoteSoulEat, NoteEclipse, NoteNameSeal };

		// ---- Forbidden glyph research ids (GlyphDef.ResearchId of GlyphId 54-59) ----
		public const string GlyphRewind = "A.M4i.Glyph.Rewind";
		public const string GlyphVoidStep = "A.M4i.Glyph.VoidStep";
		public const string GlyphBlindcrowd = "A.M4i.Glyph.Blindcrowd";
		public const string GlyphSoulEat = "A.M4i.Glyph.SoulEat";
		public const string GlyphEclipse = "A.M4i.Glyph.Eclipse";
		public const string GlyphNameSeal = "A.M4i.Glyph.NameSeal";

		// ---- Pool swallow and the four ultimate glyphs (GlyphId 53 and 49-52) ----
		public const string GlyphPoolSwallow = "A.M4u.Glyph.PoolSwallow";
		public const string GlyphSunfall = "A.M4u.Glyph.Sunfall";
		public const string GlyphStarshatter = "A.M4u.Glyph.Starshatter";
		public const string GlyphNebulaFall = "A.M4u.Glyph.NebulaFall";
		public const string GlyphStarfall = "A.M4u.Glyph.Starfall";

		// ---- Recipes ----
		/// <summary>清明剂 (lowers insight). Unlocked by <see cref="NoteVeil"/>; registered by T2-C.</summary>
		public const string RecipeClarity = "B.M4p.Recipe.Clarity";
		/// <summary>天穹药剂 (potion zone +10%). Registered by T2-C; read by the sky seal (T1) as an offering.</summary>
		public const string RecipeCelestial = "B.M4p.Recipe.Celestial";

		// ---- Star core ----
		/// <summary>「三星同照」: the star core rite (C7). Appears after the Lunatic Cultist; registered by T1.</summary>
		public const string NoteStarCore = "B.M4x.Note.StarCore";

		/// <summary>Every id above, for validation and the debugger's "unlock all M4".</summary>
		public static readonly string[] All = {
			NoteVeil, NoteBlind, NoteSoulEat, NoteEclipse, NoteNameSeal,
			GlyphRewind, GlyphVoidStep, GlyphBlindcrowd, GlyphSoulEat, GlyphEclipse, GlyphNameSeal,
			GlyphPoolSwallow, GlyphSunfall, GlyphStarshatter, GlyphNebulaFall, GlyphStarfall,
			RecipeClarity, RecipeCelestial, NoteStarCore,
		};
	}
}
