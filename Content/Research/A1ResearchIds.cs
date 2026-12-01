using ArcaneResonance.Common.Research;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Research
{
	/// <summary>
	/// M2 A1 research ids (prefix A.M2a., plan.md 2.3). Registered into ResearchIds.M2 from OnModLoad, so the
	/// debugger's "unlock all M2" includes them. Never rename a shipped id (saves keep them).
	/// </summary>
	public sealed class A1ResearchIds : ModSystem
	{
		// ---- notes (random boards, plan.md 6.2 #3) ----
		/// <summary>Tier 1: unlocks the True Name Book.</summary>
		public const string NoteTrueName = "A.M2a.Note.TrueName";
		/// <summary>Tier 1: unlocks the research desk (table level 2).</summary>
		public const string NoteDesk = "A.M2a.Note.Desk";
		/// <summary>Tier 2 (desk, aura, fragment): branch layer 2 notes. Their unlocks are added by the owning groups in R3.</summary>
		public const string NoteGlyphsDeep = "A.M2a.Note.GlyphsDeep";
		public const string NoteBrewing = "A.M2a.Note.Brewing";
		public const string NoteCircles = "A.M2a.Note.Circles";
		public const string NotePurity = "A.M2a.Note.Purity";
		public const string NoteLey = "A.M2a.Note.Ley";

		// ---- things ----
		public const string TrueNameBook = "A.M2a.TrueNameBook";
		public const string Desk = "A.M2a.Desk";

		// ---- fragments: a tier 2 note is hidden until its fragment is read ----
		public const string FragGlyphsDeep = "A.M2a.Frag.GlyphsDeep";
		public const string FragBrewing = "A.M2a.Frag.Brewing";
		public const string FragCircles = "A.M2a.Frag.Circles";
		public const string FragPurity = "A.M2a.Frag.Purity";
		public const string FragLey = "A.M2a.Frag.Ley";

		public static readonly string[] All = {
			NoteTrueName, NoteDesk, NoteGlyphsDeep, NoteBrewing, NoteCircles, NotePurity, NoteLey,
			TrueNameBook, Desk,
			FragGlyphsDeep, FragBrewing, FragCircles, FragPurity, FragLey,
		};

		public override void OnModLoad() => ResearchIds.RegisterM2(All);

		/// <summary>English defaults of Research.Names.{id} (recipe condition and "Unlocks:" lines) until R3 fills the hjson.</summary>
		private static readonly (string id, string name)[] Names = {
			(NoteTrueName, "True Names"), (NoteDesk, "The Study"), (NoteGlyphsDeep, "Deep Glyphs"), (NoteBrewing, "Second Brewing"),
			(NoteCircles, "Second Circles"), (NotePurity, "Purity"), (NoteLey, "Ley Lines"),
			(TrueNameBook, "Book of True Names"), (Desk, "Research Desk"),
			(FragGlyphsDeep, "Fragment: Deep Glyphs"), (FragBrewing, "Fragment: Second Brewing"), (FragCircles, "Fragment: Second Circles"),
			(FragPurity, "Fragment: Purity"), (FragLey, "Fragment: Ley Lines"),
		};

		public override void SetStaticDefaults()
		{
			foreach ((string id, string name) in Names)
				Mod.GetLocalization($"Research.Names.{id.Replace('.', '_')}", () => name);
		}
	}
}
