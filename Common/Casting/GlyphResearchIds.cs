using ArcaneResonance.Common.Research;
using Terraria.ModLoader;

namespace ArcaneResonance.Common.Casting
{
	/// <summary>
	/// Research ids of the 17 M2 glyphs (plan.md 2.3: A2 prefix "A.M2g."). Registered with <see cref="ResearchIds.RegisterM2"/>.
	/// Who unlocks them in normal play (notes, scholar) is left to A1 / integration; the debugger "unlock all M2" covers them.
	/// </summary>
	public static class GlyphResearchIds
	{
		public const string Foot = "A.M2g.Foot";
		public const string Heal = "A.M2g.Heal";
		public const string Disrupt = "A.M2g.Disrupt";
		public const string Soak = "A.M2g.Soak";
		public const string Drain = "A.M2g.Drain";
		public const string Pull = "A.M2g.Pull";
		public const string Light = "A.M2g.Light";
		public const string Corrode = "A.M2g.Corrode";
		public const string Root = "A.M2g.Root";
		public const string Gust = "A.M2g.Gust";
		public const string Shatter = "A.M2g.Shatter";
		public const string Purify = "A.M2g.Purify";
		public const string Area = "A.M2g.Area";
		public const string Split = "A.M2g.Split";
		public const string Seek = "A.M2g.Seek";
		public const string Delay = "A.M2g.Delay";
		public const string Chain = "A.M2g.Chain";

		/// <summary>A3's three circle forms. Not registered here: CircleGlyphs registers them.</summary>
		public const string CircleTrap = "A.M2u.CircleTrap";
		public const string CircleAmp = "A.M2u.CircleAmp";
		public const string CircleZone = "A.M2u.CircleZone";

		public static readonly string[] All = {
			Foot, Heal, Disrupt, Soak, Drain, Pull, Light, Corrode, Root, Gust, Shatter, Purify,
			Area, Split, Seek, Delay, Chain,
		};
	}

	internal sealed class GlyphResearchRegistry : ModSystem
	{
		public override void OnModLoad() => ResearchIds.RegisterM2(GlyphResearchIds.All);

		public override void Unload() => SpellCasterHooks.Unload();
	}
}
