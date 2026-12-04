using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Common.Casting
{
	/// <summary>
	/// Research ids of T2-G's 14 new glyphs and its three stage notes (round3-plan 0-6: prefix "A.M3s."), plus the fixed
	/// aspect ids of the composites the six new effects belong to. Registered with <see cref="Common.Research.ResearchIds.RegisterM2"/>
	/// from <see cref="Content.Glyphs.M3GResearch"/>. Never rename a shipped id (saves keep them).
	/// </summary>
	public static class M3GIds
	{
		// ---- glyphs ----
		public const string Ray = "A.M3s.Ray";
		public const string Orbit = "A.M3s.Orbit";
		public const string Summon = "A.M3s.Summon";
		public const string Phase = "A.M3s.Phase";
		public const string Frost = "A.M3s.Frost";
		public const string Mist = "A.M3s.Mist";
		public const string Thorn = "A.M3s.Thorn";
		public const string Decay = "A.M3s.Decay";
		public const string Thunder = "A.M3s.Thunder";
		public const string Bind = "A.M3s.Bind";
		public const string Echo = "A.M3s.Echo";
		public const string Overload = "A.M3s.Overload";
		public const string Convert = "A.M3s.Convert";
		public const string Pact = "A.M3s.Pact";

		// ---- notes (one per stage, round3-plan 2.4: "研究门槛按阶段") ----
		/// <summary>H1 (Wall of Flesh): Echo seal, Ray, Orbit, Mist and Decay effects.</summary>
		public const string NoteSeal = "A.M3s.Note.Seal";
		/// <summary>H2 (all three mechanical bosses): Overload and Transmute seals, Thorn and Thunder effects.</summary>
		public const string NoteSeal2 = "A.M3s.Note.Seal2";
		/// <summary>H3 (Plantera): Pact seal, Summon, Phase, Frost and Bind effects.</summary>
		public const string NoteSeal3 = "A.M3s.Note.Seal3";

		public static readonly string[] Glyphs = { Ray, Orbit, Summon, Phase, Frost, Mist, Thorn, Decay, Thunder, Bind, Echo, Overload, Convert, Pact };
		public static readonly string[] Notes = { NoteSeal, NoteSeal2, NoteSeal3 };

		/// <summary>Composite aspect ids 10-16, fixed by the registration order in <c>AspectRegistry.EnsureBase</c> (m3-systems 3.1 rule 6).</summary>
		public const int AspectMist = 10, AspectCrystalline = 11, AspectDecay = 12, AspectStorm = 13, AspectLight = 14, AspectSpirit = 15, AspectFrost = 16;
	}

	/// <summary>
	/// T2-G's own texts: Mods.ArcaneResonance.M3G.* from Localization/*_Mods.ArcaneResonance.M3G.hjson (tModLoader takes the
	/// prefix from the file name, same as <see cref="Common.F1Text"/>). The English default is used when a key is missing.
	/// </summary>
	public static class M3GText
	{
		/// <summary>Research ids that start with this belong to a T2-G glyph; <see cref="GlyphDef.DisplayName"/> reads those names from M3G.Glyph.*.</summary>
		public const string GlyphPrefix = "A.M3s.";

		public static LocalizedText Get(string key, string fallback) =>
			ModContent.GetInstance<ArcaneResonance>().GetLocalization("M3G." + key, () => fallback);
	}
}
