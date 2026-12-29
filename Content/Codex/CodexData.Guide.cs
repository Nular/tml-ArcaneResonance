using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Glyphs;
using ArcaneResonance.Content.Mana;
using ArcaneResonance.Content.Research;
using ArcaneResonance.Content.Ritual;
using ArcaneResonance.Content.Ritual.Purify;
using ArcaneResonance.Content.Ritual.Arcana.SleepCloud;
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

		// A held offering wins. If the player has just scanned a flower they may not have picked it yet.
		private static string PlannedSigil(Player p)
		{
			int fire = ModContent.ItemType<FireOrderDraught>(), moss = ModContent.ItemType<MossTonic>();
			if (p.HeldItem.type == fire)
				return "arcana.eye";
			if (p.HeldItem.type == moss)
				return "arcana.slime";
			bool cloud = p.Arcane().IsUnlocked(SleepCloudRite.ArcanumId);
			if (cloud && p.HasItem(BiomeHerbs.Get("Smokedew").Herb.Type))
				return "arcana.bee";
			if (p.HasItem(moss))
				return "arcana.slime";
			if (p.HasItem(fire))
				return "arcana.eye";
			return cloud ? "arcana.bee" : null;
		}

		private static string SigilNote(Player p) => PlannedSigil(p) switch {
			"arcana.eye" => "research.n_mirror",
			"arcana.slime" or "arcana.bee" => "research.n_mountain",
			_ => null
		};

		private static string CarriedSigil(Player p)
		{
			int mirror = ModContent.ItemType<MirrorVeilSigil>(), mountain = ModContent.ItemType<MountainSealSigil>(), cloud = ModContent.ItemType<SleepCloudSigil>();
			if (p.HeldItem.type == cloud)
				return "arcana.bee";
			if (p.HeldItem.type == mountain)
				return "arcana.slime";
			if (p.HasItem(mirror))
				return "arcana.eye";
			if (p.HasItem(mountain))
				return "arcana.slime";
			return p.HasItem(cloud) ? "arcana.bee" : null;
		}

		private static string SigilPage(Player p)
		{
			if (CarriedSigil(p) is string carried)
				return carried;
			var cp = p.GetModPlayer<CodexPlayer>();
			if (PlannedSigil(p) is string plan && cp.IsOpen(plan))
				return plan;
			if (cp.IsOpen("arcana.slime") && (!cp.IsOpen("arcana.eye") ||
				cp.HasOwned(ModContent.ItemType<MountainSealSigil>()) && !cp.HasOwned(ModContent.ItemType<MirrorVeilSigil>())))
				return "arcana.slime";
			return cp.IsOpen("arcana.eye") ? "arcana.eye" : cp.IsOpen("arcana.bee") ? "arcana.bee" : null;
		}

		private static bool StudiedTier2(Player p)
		{
			var ap = p.Arcane();
			foreach (var note in ResearchData.Notes)
				if (note.Tier == 2 && ap.IsUnlocked(note.Id))
					return true;
			return false;
		}

		// NoteFragment reveals the first hidden topic in registration order. When several are read
		// before a trip to the desk, the last revealed topic is the one the reader just saw in chat.
		private static string LatestTopic(Player p)
		{
			var ap = p.Arcane();
			for (int i = ResearchData.Notes.Length - 1; i >= 0; i--) {
				var note = ResearchData.Notes[i];
				if (note.Fragment == null || !note.IsDiscovered(ap))
					continue;
				return note.Id switch {
					A1ResearchIds.NoteGlyphsDeep => "research.n_deep",
					A1ResearchIds.NoteBrewing => "research.n_brewing",
					A1ResearchIds.NoteCircles => "research.n_circles",
					A1ResearchIds.NotePurity => "research.n_purity",
					A1ResearchIds.NoteLey => "research.n_ley",
					_ => null
				};
			}
			return null;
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

			E("guide.prism", "guide").Item<ObservationPrism>().See("aspects.points", "research.table", "glyph.effects2", "glyph.enhance", "herbs.hybrid");

			E("guide.glossary", "guide").See("aspects.aspect", "aspects.aura", "arcana.signature", "world.dissonance");

			// ---- routes: checklists that point at the next thing to do ----
			var studiedDesk = R(A1ResearchIds.NoteDesk);
			var foundDesk = Any(Owned<ResearchDeskItem>(), p => p.GetModPlayer<CodexPlayer>().UsedDesk);
			E("guide.route_research", "guide")
				.Step("s1", Owned<ObservationPrism>(), "guide.prism")
				.Step("s2", CodexCond.Scans(1), "guide.prism")
				.Step("s3", TableKnown, "research.table")
				.Step("s4", AnyNote, "research.notes")
				.Step("s5", All(R(ResearchIds.NoteMirror), R(ResearchIds.NoteMountain), R(ResearchIds.NoteGlyphsFirst), R(ResearchIds.NoteHerbs), R(ResearchIds.NoteCrystals), R(ResearchIds.NoteRain)), "research.notes", optional: true)
				.Step("s6", Any(CodexCond.World(EyeOrEvilDown), studiedDesk, StudiedTier2), "research.notes")
				.Step("s7", Any(StudiedTier2, All(studiedDesk, foundDesk)), "research.notes",
					detail: p => studiedDesk(p) ? "research.desk" : EyeOrEvilDown() ? "research.n_desk" : null)
				.Step("s8", Any(StudiedTier2, p => LatestTopic(p) != null), "research.fragment")
				.Step("s9", StudiedTier2, "research.fragment", detail: LatestTopic)
				.See("research.table", "research.notes", "research.n_desk", "research.desk", "npc.scholar");

			var herb = Any(Owned<EmberbloomHerb>(), Owned<MossbellHerb>(), Owned<RainlilyHerb>());
			var firstBottle = Any(Owned<FireOrderDraught>(), Owned<MossTonic>(), Owned<RainDraught>());
			var hasSigil = Any(Owned<MirrorVeilSigil>(), Owned<MountainSealSigil>(), Owned<SleepCloudSigil>());
			var brew = All(early, p => !firstBottle(p) && !hasSigil(p));
			// After calling rain, a fresh sky scan can replace the water scans just spent on that rite.
			var rainGarden = All(brew, R(ResearchIds.NoteRain), p => p.GetModPlayer<CodexPlayer>().WitnessedRain
				&& !p.Arcane().IsUnlocked(ResearchIds.CrucibleClay) && !FoundCrucible(p) && ScanTargets.SkyState() == "Rain");
			E("guide.route_alchemy", "guide").Locked(AnyNote)
				.Step("s1", R(ResearchIds.HerbMossbell), "research.n_herbs", rainGarden)
				.Step("s2", herb, "herbs.basics", All(brew, R(ResearchIds.HerbMossbell), p => !FoundCrucible(p)))
				.Step("s3", FoundCrucible, "alchemy.crucible", All(brew, R(ResearchIds.CrucibleClay), herb))
				.Step("s4", firstBottle, "alchemy.recipes", All(brew, FoundCrucible))
				.Step("s5", Owned<CrystalSeed>(), "alchemy.crystal", All(early, R(ResearchIds.CrystalSeed),
					p => !hasSigil(p) && !p.GetModPlayer<CodexPlayer>().HasOwned(ModContent.ItemType<ArcaneCrystal>())))
				.Step("s6", Owned<ArcaneCrystal>(), "alchemy.crystal_aspects")
				.Step("s7", R(B1ResearchIds.BrassCrucible), "research.n_brewing")
				.Step("s8", Owned<BrassCrucibleItem>(), "alchemy.brass")
				.Step("s9", Owned<ManaPoolItem>(), "alchemy.mana_pool")
				.See("alchemy.crucible", "alchemy.crystal", "herbs.basics", "guide.route_rite");

			var rain = All(R(ResearchIds.RiteRain), CodexCond.World(() => RainRiteSystem.Enabled));
			var knowsSigil = Any(R(ResearchIds.NoteMountain), R(ResearchIds.NoteMirror));
			// After a boss, let a potion or seal in the current inventory carry the experiment forward.
			// Remembering an old bottle is enough for the checklist, but should not take priority forever.
			var hasReagent = Any(early, p => SigilNote(p) != null);
			var carryingSigil = Any(early, p => CarriedSigil(p) != null);
			var firstCircle = All(early, Any(R(ResearchIds.NoteMountain), rain),
				p => !hasSigil(p) && !p.GetModPlayer<CodexPlayer>().WitnessedRain);
			E("guide.route_rite", "guide").Locked(Any(knowsSigil, R(ResearchIds.NoteRain), firstBottle, hasSigil, R(SleepCloudRite.ArcanumId)))
				.Step("s1", Owned<ChalkItem>(), "rite.chalk", firstCircle)
				.Step("s2", Owned<RiteCoreItem>(), "rite.core", firstCircle)
				.Step("s3", Any(Owned<MirrorPedestalItem>(), Owned<StonePedestalItem>(), Owned<RainBasinItem>()), "rite.pedestal",
					All(firstCircle, p => !rain(p)))
				.Step("rain", p => p.GetModPlayer<CodexPlayer>().WitnessedRain, "rite.rain", All(rain,
					Any(early, p => p.GetModPlayer<CodexPlayer>().LastPage == "guide.route_rite"),
					Owned<ChalkItem>(), Owned<RiteCoreItem>(), p => !hasSigil(p) && !(knowsSigil(p) && firstBottle(p))), optional: true)
				.Step("seal", knowsSigil, "research.notes", All(hasReagent, p => !hasSigil(p),
					Any(firstBottle, R(SleepCloudRite.ArcanumId), p => p.GetModPlayer<CodexPlayer>().WitnessedRain)),
					detail: p => TableKnown(p) ? SigilNote(p) : "research.table")
				.Step("s4", hasSigil, "rite.flow", All(hasReagent, knowsSigil),
					detail: p => SigilNote(p) switch {
						"research.n_mountain" when !p.Arcane().IsUnlocked(ResearchIds.NoteMountain) => "research.n_mountain",
						"research.n_mirror" when !p.Arcane().IsUnlocked(ResearchIds.NoteMirror) => "research.n_mirror",
						_ => SigilPage(p)
					})
				.Step("s5", OwnCounter, "arcana.overview", All(carryingSigil, hasSigil), optional: true, detail: SigilPage)
				.Step("s6", Owned<DiviningRod>(), "world.rod")
				.Step("s7", Owned<LeyStakeItem>(), "world.stake")
				.Step("s8", Any(Owned<WindPedestalItem>(), Owned<DuskPedestalItem>()), "rite.weather_wind")
				.Step("s9", Owned<PurifyPedestalItem>(), "rite.purify")
				.See("rite.overview", "rite.rain", "arcana.slime", "arcana.eye", "arcana.bee", "rite.flow", "world.node");

			E("guide.route_arcana", "guide").Locked(ArcanumOpen)
				.Step("s1", CounterOn(NPCID.KingSlime), "arcana.slime")
				.Step("s2", CounterOn(NPCID.EyeofCthulhu), "arcana.eye",
					p => p.GetModPlayer<CodexPlayer>().LastPage == "guide.route_arcana" && SigilPage(p) == "arcana.eye")
				.Step("s3", CounterOn(NPCID.EaterofWorldsHead), "arcana.eow")
				.Step("s4", CounterOn(NPCID.BrainofCthulhu), "arcana.brain")
				.Step("s5", CounterOn(NPCID.QueenBee), "arcana.bee",
					p => p.GetModPlayer<CodexPlayer>().LastPage == "guide.route_arcana" && SigilPage(p) == "arcana.bee")
				.Step("s6", CounterOn(NPCID.SkeletronHead), "arcana.skeletron")
				.Step("s7", CounterOn(NPCID.Deerclops), "arcana.deerclops")
				.Step("s8", CounterOn(NPCID.WallofFlesh), "arcana.wall")
				.Step("s9", Any(CounterOn(NPCID.BloodZombie), CounterOn(NPCID.GoblinSorcerer)), "arcana.ward")
				.See("arcana.overview", "arcana.signature", "guide.route_rite");
		}
	}
}
