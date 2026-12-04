using Terraria.Localization;
using Terraria.ModLoader;
using ArcaneResonance.Common.Research;

namespace ArcaneResonance.Common.Casting
{
	/// <summary>
	/// Ids that only M4 T2-B (the glyph group) needs: the pool swallow's own note and the aether aspect id. The ids the other groups also read
	/// (the five forbidden notes, the glyph research ids) are frozen in <see cref="M4Ids"/>; this group registers them from
	/// <see cref="Content.Glyphs.M4BResearch"/>. Never rename a shipped id (saves keep them).
	/// </summary>
	public static class M4BIds
	{
		/// <summary>Aether, the layer-4 aspect (AspectRegistry.EnsureBase registers it as id 17, M4 T0 0-5). A constant here so GlyphTable does not read the registry at class load.</summary>
		public const int AspectAether = 17;

		/// <summary>Note 「第二座池」: opens the pool swallow seal (Lunatic Cultist is down, m4-systems 13 #4).</summary>
		public const string NoteSwallow = "A.M4u.Note.Swallow";

		/// <summary>The eleven glyph research ids, in GlyphId order 49-59.</summary>
		public static readonly string[] Glyphs = {
			M4Ids.GlyphSunfall, M4Ids.GlyphStarshatter, M4Ids.GlyphNebulaFall, M4Ids.GlyphStarfall, M4Ids.GlyphPoolSwallow,
			M4Ids.GlyphRewind, M4Ids.GlyphVoidStep, M4Ids.GlyphBlindcrowd, M4Ids.GlyphSoulEat, M4Ids.GlyphEclipse, M4Ids.GlyphNameSeal,
		};

		/// <summary>The notes this group registers: the five forbidden ones (ids frozen in T0) and the pool swallow's.</summary>
		public static readonly string[] Notes = {
			M4Ids.NoteVeil, M4Ids.NoteBlind, M4Ids.NoteSoulEat, M4Ids.NoteEclipse, M4Ids.NoteNameSeal, NoteSwallow,
		};
	}

	/// <summary>
	/// M4 T2-B's own texts: Mods.ArcaneResonance.M4B.* from Localization/*_Mods.ArcaneResonance.M4B.hjson (tModLoader takes the prefix from the
	/// file name, same as <see cref="M3GText"/>). The English default is used when a key is missing.
	/// </summary>
	public static class M4BText
	{
		public static LocalizedText Get(string key, string fallback) =>
			ModContent.GetInstance<ArcaneResonance>().GetLocalization("M4B." + key, () => fallback);

		/// <summary>Research ids of the eleven M4 T2-B glyphs: <see cref="GlyphDef.DisplayName"/> reads their names from M4B.Glyph.*.</summary>
		public static bool IsOwnGlyph(string researchId) =>
			researchId.StartsWith("A.M4i.Glyph.", System.StringComparison.Ordinal) || researchId.StartsWith("A.M4u.Glyph.", System.StringComparison.Ordinal);
	}
}
