using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Mana;
using ArcaneResonance.Content.Glyphs;
using ArcaneResonance.Content.Research;
using ArcaneResonance.Content.Ritual;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Codex
{
	public static partial class CodexData
	{
		// A placed table can belong to a teammate. Reading a note there should also open its manual.
		private static readonly System.Func<Player, bool> TableKnown = Any(Owned<ResearchTableItem>(), Owned<ResearchDeskItem>(),
			p => p.GetModPlayer<CodexPlayer>().UsedTable || AnyNote(p));

		private static void Aspects()
		{
			E("aspects.aspect", "aspects").See("aspects.points", "aspects.ring", "aspects.aura");

			E("aspects.points", "aspects").Item<ObservationPrism>().See("aspects.aspect", "research.table", "records.scans");

			E("aspects.ring", "aspects").Locked(TableKnown).See("research.table", "research.notes", "aspects.tree");

			// M3 S4 (design 3.3, 7 节 S4): layer 1 of the synthesis tree. Opens with the table itself; the page gates
			// each node on the "初音" note and on DiscoveredAspects (CodexSynthesisTreeView), not on this Locked().
			E("aspects.tree", "aspects").Locked(TableKnown).SynthesisTree().See("aspects.ring", "research.table");

			E("aspects.aura", "aspects").Locked(Any(AnyNote, Owned<ChalkItem>()))
				.IconItem(ModContent.ItemType<ChalkItem>).See("world.node", "world.dissonance", "alchemy.crystal");

			E("aspects.zones", "aspects").Locked(Any(Owned<GlyphBook>(), R(B2ResearchIds.Inlay), R(B2ResearchIds.Potions)))
				.IconItem(ModContent.ItemType<GlyphBook>).See("glyph.book", "glyph.limits", "alchemy.inlay", "alchemy.potions");
		}

		private static void ResearchPages()
		{
			E("research.table", "research").Item<ResearchTableItem>().Tile<ResearchTableTile>()
				.See("aspects.ring", "research.notes", "research.desk");

			E("research.notes", "research").Locked(TableKnown)
				.See("research.n_mirror", "research.n_mountain", "research.n_glyph1", "research.n_herbs", "research.n_crystals", "research.n_rain",
					"research.n_anchor", "research.n_truename", "research.n_desk", "records.notes");

			// ---- first layer notes (research table) ----
			E("research.n_mirror", "research").Locked(TableKnown).See("arcana.eye", "alchemy.crystal", "herbs.emberbloom");
			E("research.n_mountain", "research").Locked(TableKnown).See("arcana.slime", "research.n_crystals", "research.n_herbs", "rite.rain");
			E("research.n_glyph1", "research").Locked(TableKnown).See("glyph.book", "research.n_glyph2", "research.n_glyph3");
			E("research.n_glyph2", "research").Locked(R(ResearchIds.NoteGlyphsFirst)).See("glyph.forms", "glyph.book");
			E("research.n_glyph3", "research").Locked(R(ResearchIds.NoteGlyphsFirst)).See("glyph.effects");
			E("research.n_herbs", "research").Locked(TableKnown).See("herbs.mossbell", "herbs.rainlily", "alchemy.crucible");
			E("research.n_crystals", "research").Locked(TableKnown).See("alchemy.crystal", "glyph.core");
			E("research.n_rain", "research").Locked(TableKnown).See("rite.rain", "rite.core", "rite.chalk");
			E("research.n_anchor", "research").Locked(All(TableKnown, CodexCond.World(EyeOrEvilDown))).See("arcana.wall", "world.node");
			E("research.n_truename", "research").Locked(All(TableKnown, CodexCond.World(() => NPC.downedSlimeKing || NPC.downedBoss1)))
				.See("research.truename", "research.signature");
			E("research.n_desk", "research").Locked(All(TableKnown, CodexCond.World(EyeOrEvilDown))).See("research.desk", "research.fragment");

			// ---- second layer notes (research desk) ----
			E("research.n_deep", "research").Locked(R(A1ResearchIds.NoteDesk)).See("glyph.foot", "glyph.effects2", "glyph.enhance", "research.fragment");
			E("research.n_brewing", "research").Locked(R(A1ResearchIds.NoteDesk)).See("alchemy.brass", "alchemy.mana_pool", "alchemy.inlay", "arcana.deerclops");
			E("research.n_circles", "research").Locked(R(A1ResearchIds.NoteDesk)).See("glyph.circles", "arcana.burst", "arcana.goblin");
			E("research.n_purity", "research").Locked(R(A1ResearchIds.NoteDesk)).See("rite.purify", "arcana.skeletron", "arcana.bee", "arcana.bloodmoon");
			E("research.n_ley", "research").Locked(R(A1ResearchIds.NoteDesk)).See("world.ley", "rite.weather_wind", "arcana.eow");

			E("research.desk", "research").Locked(R(A1ResearchIds.NoteDesk)).Item<ResearchDeskItem>().Tile<ResearchDeskTile>()
				.See("research.table", "research.fragment", "world.stake");

			E("research.fragment", "research").Locked(Any(Owned<NoteFragment>(), R(A1ResearchIds.NoteDesk))).Item<NoteFragment>()
				.See("npc.scholar", "research.desk");

			E("research.truename", "research").Locked(R(A1ResearchIds.TrueNameBook)).Item<TrueNameBook>()
				.See("research.signature", "arcana.signature");

			E("research.signature", "research").Locked(Any(AnyClue, R(A1ResearchIds.TrueNameBook)))
				.See("research.truename", "arcana.signature", "npc.scholar", "records.arcana");
		}
	}
}
