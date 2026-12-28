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

		// ---- M3-g3 (m3-glyph-combo 2.3, 5): 2 enhancements, 3 diviners (诵), 2 triggers (引). Research threshold
		// (design 5: who sells/grants the note) is left to A1/integration same as every other M2g id above; the
		// debugger's "unlock all M2" (ResearchIds.M2) covers them meanwhile. Intended stage gate, not yet wired to
		// any note: Haste(疾)/Pause(顿)/Trigger(触发) at P1 (锡-铁阶), Heavy(重)/DoubleCast(双诵)/TripleCast(三诵)/
		// Timer(定时) at P2 (铜阶+). DoubleCast at P1 would read oddly given its name mirrors TripleCast's P2, but
		// design 5's own table groups 双诵 with P1 and 三诵 with P2, so DoubleCast is P1 here, not P2.
		public const string Haste = "A.M2g.Haste";
		public const string Heavy = "A.M2g.Heavy";
		public const string DoubleCast = "A.M2g.DoubleCast";
		public const string TripleCast = "A.M2g.TripleCast";
		public const string Pause = "A.M2g.Pause";
		public const string Trigger = "A.M2g.Trigger";
		public const string Timer = "A.M2g.Timer";

		/// <summary>Marks and their release. ArcanePlayer.LoadData grants both to players who took the deep note before they existed.</summary>
		public const string Etch = "A.M2g.Etch";
		public const string Detonate = "A.M2g.Detonate";

		public static readonly string[] All = {
			Foot, Heal, Disrupt, Soak, Drain, Pull, Light, Corrode, Root, Gust, Shatter, Purify,
			Area, Split, Seek, Delay, Chain,
			Haste, Heavy, DoubleCast, TripleCast, Pause, Trigger, Timer,
			Etch, Detonate,
		};
	}

	internal sealed class GlyphResearchRegistry : ModSystem
	{
		public override void OnModLoad() => ResearchIds.RegisterM2(GlyphResearchIds.All);

		public override void Unload()
		{
			SpellCasterHooks.Unload();
			Content.Glyphs.GlyphPayloads.Unload();
		}
	}
}
