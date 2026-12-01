using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Mana;
using ArcaneResonance.Content.Research;
using ArcaneResonance.Content.Ritual;
using ArcaneResonance.Content.Ritual.Purify;
using ArcaneResonance.Content.Ritual.Weather;
using ArcaneResonance.Content.World;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Common.Casting;
using Terraria;
using Terraria.ID;

namespace ArcaneResonance.Content.Codex
{
	public static partial class CodexData
	{
		private static void Guide()
		{
			E("guide.home", "guide").Item<ArcaneCodex>()
				.See("guide.prism", "guide.route_research", "guide.glossary");

			E("guide.prism", "guide").Item<ObservationPrism>().See("aspects.points", "research.table");

			E("guide.glossary", "guide").See("aspects.aspect", "aspects.aura", "arcana.signature", "world.dissonance");

			// ---- routes: checklists that point at the next thing to do ----
			E("guide.route_research", "guide")
				.Step("s1", Owned<ObservationPrism>(), "guide.prism")
				.Step("s2", CodexCond.Scans(5), "aspects.points")
				.Step("s3", Owned<ResearchTableItem>(), "research.table")
				.Step("s4", AnyNote, "research.notes")
				.Step("s5", All(R(ResearchIds.NoteMirror), R(ResearchIds.NoteMountain), R(ResearchIds.NoteGlyphsFirst), R(ResearchIds.NoteHerbs), R(ResearchIds.NoteCrystals), R(ResearchIds.NoteRain)), "research.notes")
				.Step("s6", CodexCond.World(EyeOrEvilDown), "research.n_desk")
				.Step("s7", Owned<ResearchDeskItem>(), "research.desk")
				.Step("s8", Owned<NoteFragment>(), "research.fragment")
				.Step("s9", Any(R(A1ResearchIds.NoteGlyphsDeep), R(A1ResearchIds.NoteBrewing), R(A1ResearchIds.NoteCircles), R(A1ResearchIds.NotePurity), R(A1ResearchIds.NoteLey)), "research.n_deep")
				.See("research.table", "research.notes", "npc.scholar");

			E("guide.route_alchemy", "guide").Locked(AnyNote)
				.Step("s1", R(ResearchIds.HerbMossbell), "research.n_herbs")
				.Step("s2", Any(Owned<EmberbloomHerb>(), Owned<MossbellHerb>(), Owned<RainlilyHerb>()), "herbs.basics")
				.Step("s3", Owned<ClayCrucibleItem>(), "alchemy.crucible")
				.Step("s4", Owned<FireOrderDraught>(), "alchemy.recipes")
				.Step("s5", Owned<CrystalSeed>(), "alchemy.crystal")
				.Step("s6", Owned<ArcaneCrystal>(), "alchemy.crystal_aspects")
				.Step("s7", R(B1ResearchIds.BrassCrucible), "research.n_brewing")
				.Step("s8", Owned<BrassCrucibleItem>(), "alchemy.brass")
				.Step("s9", Owned<ManaPoolItem>(), "alchemy.mana_pool")
				.See("alchemy.crucible", "alchemy.crystal", "herbs.basics");

			E("guide.route_rite", "guide").Locked(Any(R(ResearchIds.NoteMirror), R(ResearchIds.NoteMountain), R(ResearchIds.NoteRain)))
				.Step("s1", Owned<ChalkItem>(), "rite.chalk")
				.Step("s2", Owned<RiteCoreItem>(), "rite.core")
				.Step("s3", Any(Owned<MirrorPedestalItem>(), Owned<StonePedestalItem>(), Owned<RainBasinItem>()), "rite.pedestal")
				.Step("s4", Any(Owned<MirrorVeilSigil>(), Owned<MountainSealSigil>()), "rite.flow")
				.Step("s5", AnyCounter, "arcana.overview")
				.Step("s6", Owned<DiviningRod>(), "world.rod")
				.Step("s7", Owned<LeyStakeItem>(), "world.stake")
				.Step("s8", Any(Owned<WindPedestalItem>(), Owned<DuskPedestalItem>()), "rite.weather_wind")
				.Step("s9", Owned<PurifyPedestalItem>(), "rite.purify")
				.See("rite.overview", "rite.flow", "world.node");

			E("guide.route_arcana", "guide").Locked(Any(R(ResearchIds.ArcanumMirrorVeil), R(ResearchIds.ArcanumMountainSeal)))
				.Step("s1", CounterOn(NPCID.KingSlime), "arcana.slime")
				.Step("s2", CounterOn(NPCID.EyeofCthulhu), "arcana.eye")
				.Step("s3", CounterOn(NPCID.EaterofWorldsHead), "arcana.eow")
				.Step("s4", CounterOn(NPCID.BrainofCthulhu), "arcana.brain")
				.Step("s5", CounterOn(NPCID.QueenBee), "arcana.bee")
				.Step("s6", CounterOn(NPCID.SkeletronHead), "arcana.skeletron")
				.Step("s7", CounterOn(NPCID.Deerclops), "arcana.deerclops")
				.Step("s8", CounterOn(NPCID.WallofFlesh), "arcana.wall")
				.Step("s9", Any(CounterOn(NPCID.BloodZombie), CounterOn(NPCID.GoblinSorcerer)), "arcana.ward")
				.See("arcana.overview", "arcana.signature", "guide.route_rite");
		}
	}
}
