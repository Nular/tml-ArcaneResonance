using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Ritual;
using ArcaneResonance.Content.Ritual.Arcana.PillarResonance;
using ArcaneResonance.Content.Ritual.Arcana.SkySeal;
using ArcaneResonance.Content.Ritual.Craft.StarCore;
using Terraria;
using Terraria.ID;

namespace ArcaneResonance.Content.Codex
{
	public static partial class CodexData
	{
		/// <summary>
		/// M4 arcanum Moon Lord sky seal (T1) (M4 plan 2.2 0-12): its pages. Text in Localization/*_Mods.ArcaneResonance.Codex.M4ArcanaSkySeal.hjson (TextPrefix "M4ArcanaSkySeal").
		/// Two pages, both with this prefix (the star core rite has no file of its own in the plan: T2-F owns CodexData.M4F, so the slice keeps its pages together):
		///   arcana.skyseal   led out of arcana.overview and arcana.pillar; available with the note, the four embers or the sigil (m4 plan 4.2);
		///   alchemy.starcore led out of alchemy.fuse; open once the Lunatic Cultist is down. Opens the star core rite and what it makes.
		/// Both Moon Lord NPC types of the fight and the sigil jump here with P.
		/// </summary>
		private static void M4ArcanaSkySeal()
		{
			E("arcana.skyseal", "arcana").TextPrefix("M4ArcanaSkySeal")
				.Locked(Any(R(SkySealRite.ArcanumId), Owned<SkySealSigil>(),
					All(Owned<EmberSolar>(), Owned<EmberVortex>(), Owned<EmberNebula>(), Owned<EmberStardust>())))
				.Item<SkySealSigil>()
				.Npc(NPCID.MoonLordCore).Npc(NPCID.MoonLordHead).Npc(NPCID.MoonLordHand).Npc(NPCID.MoonLordFreeEye)
				.Diagram(RiteKind.SkySeal).See("arcana.pillar", "alchemy.starcore", "potions.celestial", "arcana.basics", "research.n_circles", "glyph.ultimate", "rite.pedestal", "arcana.signature")
				.PillarSpread(); // M5 T2: the spread also shows the seal circle (it turns gold when all four embers are taken)

			E("alchemy.starcore", "alchemy").TextPrefix("M4ArcanaSkySeal")
				.Locked(Any(R(M4Ids.NoteStarCore), CodexCond.World(() => NPC.downedAncientCultist)))
				.Diagram(RiteKind.StarCore).See("alchemy.fuse", "arcana.skyseal", "arcana.pillar", "alchemy.crystal_aspects", "alchemy.soul_jar", "world.discord_tide");

			// Names the text may use as links: the page opens from a click on these words.
			CodexIndex.RegisterAlias("arcana.skyseal", "天穹封印", "天穹封印秘印");
			CodexIndex.RegisterAlias("alchemy.starcore", "星核仪式", "星核晶", "星核", "三星同照");

			// Leads in from the older pages (the three-state codex shows a locked page only when an open page mentions it).
			CodexRegistry.Get("arcana.overview")?.See("arcana.skyseal");
			CodexRegistry.Get("alchemy.fuse")?.See("alchemy.starcore");
		}
	}
}
