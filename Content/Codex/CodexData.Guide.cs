using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Glyphs;
using ArcaneResonance.Content.Mana;
using ArcaneResonance.Content.Research;
using ArcaneResonance.Content.Ritual;
using ArcaneResonance.Content.Ritual.Purify;
using ArcaneResonance.Content.Ritual.Weather;
using ArcaneResonance.Content.World;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Common.Casting;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Codex
{
	public static partial class CodexData
	{
		// Offer a first-night experiment while it is useful. Readers can always choose another route.
		private static bool SuggestTrial(Player player)
		{
			CodexPlayer cp = player.GetModPlayer<CodexPlayer>();
			if (cp.LastPage == "guide.route_glyph") {
				// Opening a recommended follow-up must not reset the pointer to a skipped starter exercise.
				var ap = player.Arcane();
				return SpellBalance.PreHardmodeTier || !ap.IsUnlocked(ResearchIds.NoteGlyphsFirst)
					|| ap.IsUnlocked(ResearchIds.NoteGlyphsForms) || ap.IsUnlocked(ResearchIds.NoteGlyphsWorld);
			}
			if (cp.Trial == BoltTrial.Combined || AnyNote(player))
				return false;
			return cp.Trial == BoltTrial.Fired || cp.HasOwned(ModContent.ItemType<GlyphBook>())
				|| player.CountItem(ItemID.FallenStar, 2) >= 2
				|| (!Main.dayTime && !cp.HasOwned(ModContent.ItemType<ObservationPrism>()));
		}

		private static void Guide()
		{
			// Once research has started, offer something this player can use before the first boss.
			// These suggestions never unlock the item or bypass the recipe and world conditions.
			var early = CodexCond.World(() => !SpellBalance.PreHardmodeTier);
			E("guide.home", "guide").Item<ArcaneCodex>()
				.See("guide.route_glyph", "guide.route_research", "guide.glossary");

			E("guide.route_glyph", "guide")
				.Step("s1", Any(Owned<GlyphBook>(), p => p.GetModPlayer<CodexPlayer>().Trial != BoltTrial.None), "glyph.book", SuggestTrial, optional: true)
				.Step("s2", p => p.GetModPlayer<CodexPlayer>().Trial != BoltTrial.None, "glyph.cast", SuggestTrial, optional: true)
				.Step("s3", p => p.GetModPlayer<CodexPlayer>().Trial == BoltTrial.Combined, "glyph.assembly", SuggestTrial, optional: true)
				.Step("s4", R(ResearchIds.NoteGlyphsFirst), "research.n_glyph1", All(early, TableKnown, CodexCond.Scans(1),
					p => p.GetModPlayer<CodexPlayer>().Trial == BoltTrial.Combined && !AnyNote(p)), optional: true)
				.Step("s5", Any(R(ResearchIds.NoteGlyphsForms), R(ResearchIds.NoteGlyphsWorld)), "research.n_glyph1",
					All(early, R(ResearchIds.NoteGlyphsFirst)), optional: true)
				.See("research.table", "guide.prism", "research.n_glyph2", "research.n_glyph3", "guide.route_research");

			E("guide.prism", "guide").Item<ObservationPrism>().See("aspects.points", "research.table");

			E("guide.glossary", "guide").See("aspects.aspect", "aspects.aura", "arcana.signature", "world.dissonance");

			// ---- routes: checklists that point at the next thing to do ----
			E("guide.route_research", "guide")
				.Step("s1", Owned<ObservationPrism>(), "guide.prism")
				.Step("s2", CodexCond.Scans(1), "guide.prism")
				.Step("s3", TableKnown, "research.table")
				.Step("s4", AnyNote, "research.notes")
				.Step("s5", All(R(ResearchIds.NoteMirror), R(ResearchIds.NoteMountain), R(ResearchIds.NoteGlyphsFirst), R(ResearchIds.NoteHerbs), R(ResearchIds.NoteCrystals), R(ResearchIds.NoteRain)), "research.notes", optional: true)
				.Step("s6", CodexCond.World(EyeOrEvilDown), "research.n_desk")
				.Step("s7", Owned<ResearchDeskItem>(), "research.desk")
				.Step("s8", Owned<NoteFragment>(), "research.fragment")
				.Step("s9", Any(R(A1ResearchIds.NoteGlyphsDeep), R(A1ResearchIds.NoteBrewing), R(A1ResearchIds.NoteCircles), R(A1ResearchIds.NotePurity), R(A1ResearchIds.NoteLey)), "research.n_deep")
				.See("research.table", "research.notes", "npc.scholar");

			var herb = Any(Owned<EmberbloomHerb>(), Owned<MossbellHerb>(), Owned<RainlilyHerb>());
			var firstBottle = Any(Owned<FireOrderDraught>(), Owned<MossTonic>(), Owned<RainDraught>());
			var brew = All(early, p => !firstBottle(p));
			// After calling rain, a fresh sky scan can replace the water scans just spent on that rite.
			var rainGarden = All(brew, R(ResearchIds.NoteRain), p => p.GetModPlayer<CodexPlayer>().WitnessedRain
				&& !p.Arcane().IsUnlocked(ResearchIds.CrucibleClay) && !FoundCrucible(p) && ScanTargets.SkyState() == "Rain");
			E("guide.route_alchemy", "guide").Locked(AnyNote)
				.Step("s1", R(ResearchIds.HerbMossbell), "research.n_herbs", rainGarden)
				.Step("s2", herb, "herbs.basics", All(brew, R(ResearchIds.HerbMossbell), p => !FoundCrucible(p)))
				.Step("s3", FoundCrucible, "alchemy.crucible", All(brew, R(ResearchIds.CrucibleClay), herb))
				.Step("s4", firstBottle, "alchemy.recipes", All(brew, FoundCrucible))
				.Step("s5", Owned<CrystalSeed>(), "alchemy.crystal", All(early, R(ResearchIds.CrystalSeed),
					p => !p.GetModPlayer<CodexPlayer>().HasOwned(ModContent.ItemType<ArcaneCrystal>())))
				.Step("s6", Owned<ArcaneCrystal>(), "alchemy.crystal_aspects")
				.Step("s7", R(B1ResearchIds.BrassCrucible), "research.n_brewing")
				.Step("s8", Owned<BrassCrucibleItem>(), "alchemy.brass")
				.Step("s9", Owned<ManaPoolItem>(), "alchemy.mana_pool")
				.See("alchemy.crucible", "alchemy.crystal", "herbs.basics");

			var rain = All(R(ResearchIds.RiteRain), CodexCond.World(() => RainRiteSystem.Enabled));
			var firstCircle = All(early, Any(R(ResearchIds.NoteMountain), rain), p => !p.GetModPlayer<CodexPlayer>().WitnessedRain);
			E("guide.route_rite", "guide").Locked(Any(R(ResearchIds.NoteMirror), R(ResearchIds.NoteMountain), R(ResearchIds.NoteRain)))
				.Step("s1", Owned<ChalkItem>(), "rite.chalk", firstCircle)
				.Step("s2", Owned<RiteCoreItem>(), "rite.core", firstCircle)
				.Step("s3", Any(Owned<MirrorPedestalItem>(), Owned<StonePedestalItem>(), Owned<RainBasinItem>()), "rite.pedestal",
					All(firstCircle, p => !rain(p)))
				.Step("rain", p => p.GetModPlayer<CodexPlayer>().WitnessedRain, "rite.rain", All(rain,
					Any(early, p => p.GetModPlayer<CodexPlayer>().LastPage == "guide.route_rite"),
					Owned<ChalkItem>(), Owned<RiteCoreItem>()), optional: true)
				.Step("seal", Any(R(ResearchIds.NoteMountain), R(ResearchIds.NoteMirror)), "research.notes",
					All(early, p => p.GetModPlayer<CodexPlayer>().WitnessedRain))
				.Step("s4", Any(Owned<MirrorVeilSigil>(), Owned<MountainSealSigil>()), "rite.flow")
				.Step("s5", AnyCounter, "arcana.overview")
				.Step("s6", Owned<DiviningRod>(), "world.rod")
				.Step("s7", Owned<LeyStakeItem>(), "world.stake")
				.Step("s8", Any(Owned<WindPedestalItem>(), Owned<DuskPedestalItem>()), "rite.weather_wind")
				.Step("s9", Owned<PurifyPedestalItem>(), "rite.purify")
				.See("rite.overview", "rite.rain", "arcana.slime", "arcana.eye", "rite.flow", "world.node");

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
