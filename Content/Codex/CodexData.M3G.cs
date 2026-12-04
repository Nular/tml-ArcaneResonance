using ArcaneResonance.Common.Casting;

namespace ArcaneResonance.Content.Codex
{
	public static partial class CodexData
	{
		/// <summary>
		/// M3 group G (T2-G glyphs and seal slot). Text: Localization/*_Mods.ArcaneResonance.Codex.M3G.hjson (TextPrefix "M3G").
		/// New pages and the page whose <c>See</c> leads to each (round3-plan 4.2, three-state codex):
		///   glyph.seal      the seal slot and the four seals;   led by glyph.order, glyph.binding, glyph.limits;
		///   glyph.forms3    射线, 环绕, 召唤 and 相位;           led by glyph.forms, glyph.enhance;
		///   glyph.effects3  the six new effects;               led by glyph.effects, glyph.effects2, glyph.reactions.
		/// The leads on the older pages are added here with <see cref="CodexEntry.See"/> (this runs after Craft() in <see cref="Register"/>);
		/// the integrator may move them into CodexData.Craft.cs.
		/// </summary>
		private static void M3G()
		{
			E("glyph.seal", "glyph").TextPrefix("M3G")
				.Locked(Any(R(M3GIds.NoteSeal), R(M3GIds.Echo), R(M3GIds.Overload), R(M3GIds.Convert), R(M3GIds.Pact)))
				.Item<Content.Glyphs.GlyphBook>()
				.See("glyph.order", "glyph.binding", "glyph.forms3", "glyph.effects3", "glyph.assembly");
			E("glyph.forms3", "glyph").TextPrefix("M3G")
				.Locked(Any(R(M3GIds.Ray), R(M3GIds.Orbit), R(M3GIds.Summon), R(M3GIds.Phase)))
				.See("glyph.forms", "glyph.enhance", "glyph.seal", "glyph.limits");
			E("glyph.effects3", "glyph").TextPrefix("M3G")
				.Locked(Any(R(M3GIds.Frost), R(M3GIds.Mist), R(M3GIds.Thorn), R(M3GIds.Decay), R(M3GIds.Thunder), R(M3GIds.Bind)))
				.See("glyph.effects", "glyph.effects2", "glyph.reactions", "aspects.tree");

			// Leads in from the older pages.
			CodexRegistry.Get("glyph.order")?.See("glyph.seal");
			CodexRegistry.Get("glyph.binding")?.See("glyph.seal");
			CodexRegistry.Get("glyph.forms")?.See("glyph.forms3");
			CodexRegistry.Get("glyph.effects2")?.See("glyph.effects3");
			CodexRegistry.Get("glyph.reactions")?.See("glyph.effects3");
		}
	}
}
