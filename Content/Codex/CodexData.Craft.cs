using System;
using System.Linq;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Glyphs;
using ArcaneResonance.Content.Glyphs.UI;
using ArcaneResonance.Content.Hammers;
using ArcaneResonance.Content.Inlay;
using ArcaneResonance.Content.Mana;
using ArcaneResonance.Content.Potions2;
using ArcaneResonance.Content.Research;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Codex
{
	public static partial class CodexData
	{
		private static readonly Func<Player, bool> GlyphOpen = Any(Owned<GlyphBook>(), R(ResearchIds.NoteGlyphsFirst));

		private static void Glyphs()
		{
			E("glyph.hammer", "glyph").Item<VigilHammer>().See("glyph.book", "glyph.reactions", "research.n_glyph1", "research.n_glyph3", "research.n_deep", "settings.keys", "glyph.vigil");
			E("glyph.vigil", "glyph").Locked(p => p.Arcane().Scanned.Contains(ScanTargets.NpcKey(NPCID.Paladin)))
				.See("glyph.hammer", "research.n_mirror");
			E("glyph.book", "glyph").Item<GlyphBook>()
				.See("glyph.hammer", "guide.route_glyph", "glyph.cast", "glyph.order", "glyph.assembly", "glyph.core", "glyph.binding", "rite.rebind", "settings.keys")
				.Live(_ => {
					var keys = GlyphAssemblySystem.Keybind?.GetAssignedKeys();
					string hint = keys is { Count: > 0 } && !string.IsNullOrEmpty(keys[0])
						? GlyphUIText.Format("BookHint", keys[0]) : GlyphUIText.Get("BookUnbound").Value;
					return new[] { (hint, new Color(166, 207, 240)) };
				});
			E("glyph.cast", "glyph").Locked(GlyphOpen).See("glyph.order", "glyph.limits", "glyph.forms");
			// M3 图录改写 (m3-glyph-combo 3.1-3.3): 读序 and 页首 are how every book reads, so they open with the book.
			E("glyph.order", "glyph").Locked(GlyphOpen).See("glyph.head", "glyph.chant", "glyph.binding", "glyph.limits");
			E("glyph.head", "glyph").Locked(GlyphOpen).See("glyph.order", "glyph.binding", "glyph.enhance");
			E("glyph.forms", "glyph").Locked(GlyphOpen).See("glyph.foot", "glyph.circles", "glyph.effects");
			E("glyph.effects", "glyph").Locked(GlyphOpen).See("glyph.effects2", "glyph.enhance", "glyph.forms");
			E("glyph.foot", "glyph").Locked(R(GlyphResearchIds.Foot)).See("glyph.forms", "research.n_deep");
			E("glyph.effects2", "glyph").Locked(Any(R(GlyphResearchIds.Heal), R(GlyphResearchIds.Gust),
				R(GlyphResearchIds.Light), R(GlyphResearchIds.Soak), R(GlyphResearchIds.Drain))).See("rite.ray", "glyph.effects", "glyph.enhance", "guide.prism", "herbs.hybrid", "research.n_deep");
			E("glyph.enhance", "glyph").Locked(Any(R(GlyphResearchIds.Area), R(GlyphResearchIds.Seek), R(GlyphResearchIds.Chain))).See("rite.moth", "guide.prism", "glyph.etch", "glyph.limits", "glyph.assembly");
			E("glyph.etch", "glyph").Locked(R(GlyphResearchIds.Etch)).See("glyph.reactions", "glyph.hammer", "glyph.limits", "glyph.head");
			// M3 图录改写 (m3-glyph-combo 2.3, 3.2, 3.4): 诵 and 引 open with their own glyphs (both come from 字形深层).
			E("glyph.chant", "glyph").Locked(Any(R(GlyphResearchIds.DoubleCast), R(GlyphResearchIds.TripleCast), R(GlyphResearchIds.Pause)))
				.See("glyph.order", "glyph.trigger", "glyph.limits");
			E("glyph.trigger", "glyph").Locked(Any(R(GlyphResearchIds.Trigger), R(GlyphResearchIds.Timer)))
				.See("rite.curator", "glyph.order", "glyph.chant", "glyph.forms", "glyph.limits");
			E("glyph.circles", "glyph").Locked(R(GlyphResearchIds.CircleTrap)).See("glyph.assembly", "research.n_circles");
			E("glyph.assembly", "glyph").Locked(GlyphOpen).Item<GlyphBook>().See("glyph.enhance", "research.table", "settings.keys");
			E("glyph.core", "glyph").Locked(R(ResearchIds.CrystalBookCore)).Item<GlyphBook>().See("alchemy.crystal_use", "aspects.zones");
			E("glyph.limits", "glyph").Locked(GlyphOpen).See("aspects.zones", "glyph.cast", "settings.server");
			// M3 S1/S3: binding tiers (书的装订阶梯) and the rite that raises them.
			E("glyph.binding", "glyph").Locked(GlyphOpen).Item<GlyphBook>().See("glyph.book", "rite.rebind");
			E("glyph.reactions", "glyph").Locked(Any(R(ResearchIds.GlyphFreeze), R(GlyphResearchIds.Soak)))
				.See("glyph.hammer", "glyph.effects", "glyph.effects2", "glyph.enhance");
		}

		private static readonly Func<Player, bool> FoundCrucible = Any(Owned<ClayCrucibleItem>(), Owned<BrassCrucibleItem>(),
			Owned<MithrilCrucibleItem>(), Owned<PhilosopherCauldronItem>(), p => p.GetModPlayer<CodexPlayer>().UsedCrucible);

		private static void Alchemy()
		{
			// Anyone can use a shared pot. Reading its instructions does not unlock the crafting recipe.
			var knowsPot = Any(R(ResearchIds.CrucibleClay), FoundCrucible);
			var knowsCrystals = Any(R(ResearchIds.CrystalSeed), Owned<CrystalSeed>(), Owned<ArcaneCrystal>());
			E("alchemy.crystal", "alchemy").Locked(knowsCrystals).Item<CrystalSeed>().Tile<CrystalClusterTile>()
				.See("alchemy.crystal_aspects", "alchemy.crystal_use", "aspects.aura");
			E("alchemy.crystal_aspects", "alchemy").Locked(knowsCrystals).IconItem(ModContent.ItemType<ArcaneCrystal>)
				.See("alchemy.crystal", "alchemy.crystal_use", "alchemy.quench", "world.node");
			E("alchemy.crystal_use", "alchemy").Locked(knowsCrystals).Item<ArcaneCrystal>()
				.See("alchemy.crystal_aspects", "alchemy.crystal", "glyph.core", "rite.core", "alchemy.inlay", "alchemy.quench", "alchemy.starcore", "arcana.signature");

			E("alchemy.still", "alchemy").TextPrefix("Still").Locked(Any(knowsPot, Owned<AspectJarItem>()))
				.IconItem(ModContent.ItemType<ClayCrucibleItem>)
				.See("alchemy.recipes", "alchemy.jar", "alchemy.crucible", "alchemy.brass", "alchemy.mithril", "alchemy.cauldron", "alchemy.transmute");
			E("alchemy.jar", "alchemy").TextPrefix("Still").Locked(Any(knowsPot, Owned<AspectJarItem>()))
				.Item<AspectJarItem>().Tile<AspectJarTile>().See("alchemy.still", "alchemy.recipes", "alchemy.crucible", "research.n_herbs", "research.n_mirror");
			E("alchemy.crucible", "alchemy").Locked(knowsPot).Item<ClayCrucibleItem>().Tile<ClayCrucibleTile>()
				.See("alchemy.still", "alchemy.jar", "alchemy.recipes", "alchemy.brass", "alchemy.potions");
			E("alchemy.recipes", "alchemy").Locked(knowsPot)
				.Item<FireOrderDraught>().Item<MossTonic>().Item<RainDraught>().Item<BloodWater>().Item<HeartyBroth>()
				.See("alchemy.still", "alchemy.jar", "alchemy.crucible", "herbs.rainlily", "herbs.mossbell", "herbs.emberbloom", "guide.route_rite", "arcana.slime", "arcana.eye", "alchemy.potions", "alchemy.brass");
			E("alchemy.brass", "alchemy").Locked(R(B1ResearchIds.BrassCrucible)).Item<BrassCrucibleItem>().Tile<BrassCrucibleTile>()
				.See("alchemy.still", "alchemy.jar", "alchemy.transmute", "alchemy.recipes", "world.dissonance");
			// M3 图录改写 (m3-systems 3.3): 秘银坩埚's recipe needs the brass crucible research, so the page opens with it.
			E("alchemy.mithril", "alchemy").Locked(R(B1ResearchIds.BrassCrucible)).Item<MithrilCrucibleItem>().Tile<MithrilCrucibleTile>()
				.See("alchemy.still", "alchemy.jar", "alchemy.brass", "aspects.tree", "alchemy.recipes");
			E("alchemy.transmute", "alchemy").Locked(R(B1ResearchIds.BrassCrucible)).See("alchemy.brass", "aspects.points");
			E("alchemy.potions", "alchemy").Locked(R(ResearchIds.CrucibleClay))
				.Item<BrightEyeDraught>().Item<OrderDraught>().Item<HeartguardDraught>()
				.See("alchemy.recipes", "npc.witch", "aspects.zones", "arcana.overview");
			E("alchemy.soul_jar", "alchemy").Locked(R(B1ResearchIds.SoulJar)).Item<EmptySoulJar>()
				.Item<SoulSealUndead>().Item<SoulSealShatter>().Item<SoulSealBlood>().Item<SoulSealCommon>()
				.See("arcana.eow", "arcana.bloodmoon", "arcana.skeletron", "alchemy.starcore");
			var knowsPool = Any(R(B2ResearchIds.ManaPool), Owned<ManaPoolItem>(), Owned<ManaBloomSeeds>());
			E("alchemy.mana_pool", "alchemy").Locked(knowsPool).Item<ManaPoolItem>().Tile<ManaPoolTile>()
				.See("alchemy.mana_bloom", "alchemy.brass", "world.ley");
			E("alchemy.mana_bloom", "alchemy").Locked(knowsPool).Item<ManaBloomSeeds>().Tile<ManaBloomTile>()
				.See("alchemy.mana_pool", "herbs.basics");
			E("alchemy.inlay", "alchemy").Locked(R(B2ResearchIds.Inlay))
				.See("alchemy.crystal_use", "aspects.zones", "glyph.core", "rite.open");
		}

		// People can learn a cross from their harvest or the recipe that calls for it.
		private static Func<Player, bool> FoundCrop(string name) =>
			Any(R(M4Ids.RecipeCelestial), CodexCond.Owned(ItemNamed(name)), CodexCond.Owned(ItemNamed(name + "Seeds")));

		private static void Herbs()
		{
			E("herbs.basics", "herbs").Locked(Any(R(ResearchIds.HerbEmberbloom), R(ResearchIds.HerbMossbell), R(ResearchIds.HerbRainlily)))
				.See("herbs.emberbloom", "herbs.mossbell", "herbs.rainlily", "herbs.hybrid", "aspects.aura");
			E("herbs.emberbloom", "herbs").Locked(R(ResearchIds.HerbEmberbloom)).Item<EmberbloomHerb>().Item<EmberbloomSeeds>().Tile<EmberbloomTile>()
				.See("herbs.basics", "herbs.hybrid", "alchemy.recipes", "research.n_mirror");
			E("herbs.mossbell", "herbs").Locked(R(ResearchIds.HerbMossbell)).Item<MossbellHerb>().Item<MossbellSeeds>().Tile<MossbellTile>()
				.See("herbs.basics", "alchemy.recipes", "research.n_herbs");
			E("herbs.rainlily", "herbs").Locked(R(ResearchIds.HerbRainlily)).Item<RainlilyHerb>().Item<RainlilySeeds>().Tile<RainlilyTile>()
				.See("herbs.basics", "herbs.hybrid", "alchemy.recipes", "rite.rain", "research.n_herbs");
			E("herbs.hybrid", "herbs").Locked(Any(R(ResearchIds.HerbEmberbloom), R(ResearchIds.HerbRainlily), R(M3cResearchIds.NoteRebindCopper),
				R(Ritual.Arcana.SleepCloud.SleepCloudRite.ArcanumId), FoundCrop("Smokedew"),
				p => p.inventory.Any(i => i?.ModItem is HerbSeedBase seed && HerbTraits.Special(seed.Data))))
				.See("herbs.emberbloom", "herbs.rainlily", "research.n_mirror", "research.n_herbs", "herbs.biome", "arcana.bee", "rite.rebind");
			E("herbs.biome", "herbs").Locked(Any(All(R(ResearchIds.HerbEmberbloom), R(ResearchIds.HerbRainlily)),
				FoundCrop("Smokedew")))
				.Item(ItemNamed("Windbell")).Item(ItemNamed("Snowpuff")).Item(ItemNamed("Sandthorn")).Item(ItemNamed("Vineheart")).Item(ItemNamed("Smokedew"))
				.Item(ItemNamed("WindbellSeeds")).Item(ItemNamed("SnowpuffSeeds")).Item(ItemNamed("SandthornSeeds")).Item(ItemNamed("VineheartSeeds")).Item(ItemNamed("SmokedewSeeds"))
				.Tile(TileNamed("WindbellTile")).Tile(TileNamed("SnowpuffTile")).Tile(TileNamed("SandthornTile")).Tile(TileNamed("VineheartTile")).Tile(TileNamed("SmokedewTile"))
				.See("herbs.hybrid", "arcana.bee");
			E("herbs.lingering", "herbs").Locked(Any(Owned<EmbermossItem>(), Owned<FrostfernItem>(), Owned<BloodmossItem>()))
				.Item<EmbermossItem>().Item<FrostfernItem>().Item<BloodmossItem>().Tile<EmbermossTile>().Tile<FrostfernTile>().Tile<BloodmossTile>()
				.See("alchemy.recipes", "glyph.effects", "arcana.bloodmoon");
		}
	}
}
