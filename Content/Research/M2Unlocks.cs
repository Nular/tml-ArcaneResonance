using ArcaneResonance.Common.Casting;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Mana;
using ArcaneResonance.Content.Ritual.Purify;
using ArcaneResonance.Content.World;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Research
{
	/// <summary>
	/// M2-5 integration: hangs the M2 groups' research ids on A1's five tier 2 branch notes, so normal play can reach them
	/// (before this only the debugger's "unlock all M2" did).
	/// shortcut: one note per branch unlocks the whole branch at once (Deep Glyphs gives all 17 A2 glyphs); split them over
	/// more notes or boss gates when the progression is tuned.
	/// </summary>
	public sealed class M2Unlocks : ModSystem
	{
		public override void PostSetupContent()
		{
			ResearchData.AddUnlocks(A1ResearchIds.NoteGlyphsDeep, GlyphResearchIds.All);
			ResearchData.AddUnlocks(A1ResearchIds.NoteCircles, GlyphResearchIds.CircleTrap, GlyphResearchIds.CircleAmp, GlyphResearchIds.CircleZone);
			ResearchData.AddUnlocks(A1ResearchIds.NoteBrewing, B1ResearchIds.BrassCrucible, B1ResearchIds.SoulJar,
				B2ResearchIds.Inlay, B2ResearchIds.ManaPool, B2ResearchIds.Potions);
			ResearchData.AddUnlocks(A1ResearchIds.NotePurity, PurifyResearchIds.RitePurify);
			ResearchData.AddUnlocks(A1ResearchIds.NoteLey, LeyResearchIds.Divining, LeyResearchIds.LeyStake, LeyResearchIds.Wind,
				LeyResearchIds.Twilight, LeyResearchIds.MoonLock);
		}
	}
}
