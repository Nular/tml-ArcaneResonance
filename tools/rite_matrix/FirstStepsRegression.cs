using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Configs;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Codex;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Glyphs;
using ArcaneResonance.Content.Hammers;
using ArcaneResonance.Content.Research;
using ArcaneResonance.Content.Ritual;
using ArcaneResonance.Content.Ritual.Anchor;
using ArcaneResonance.Content.Ritual.Arcana.PillarResonance;
using ArcaneResonance.Content.Ritual.Arcana.SkySeal;
using ArcaneResonance.Content.Ritual.Arcana.VeinChain;
using ArcaneResonance.Content.Potions2;
using Microsoft.Xna.Framework;
using ArcaneResonance.Content.Mana;
using ArcaneResonance.Content.Visitors;
using ArcaneResonance.Content.Visitors.Moth;
using ArcaneResonance.Content.Visitors.Ray;
using ArcaneResonance.Content.Visitors.Curator;
using ArcaneResonance.Content.World.DiscordTide;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using static ArcaneResonance.Common.Casting.GlyphId;

internal static partial class FirstStepsRegression
{
	internal static void Run(Action<string, bool> check)
	{
		// Give the real mod players their loader indices and the opening items distinct, stable IDs.
		var originals = new Dictionary<PropertyInfo, object>();
		void Register(object content, Type asType = null)
		{
			var property = typeof(ModContent).Assembly.GetType("Terraria.ModLoader.ContentInstance`1")
				.MakeGenericType(asType ?? content.GetType()).GetProperty("Instance", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			originals.Add(property, property.GetValue(null));
			property.SetValue(null, content);
		}
		void ItemType(ModItem item, int type)
		{
			typeof(ModType<Item>).GetProperty("Entity").SetValue(item, new Item { type = type, stack = 1 });
			Register(item);
		}

		void TileType(ModTile tile, ushort type)
		{
			typeof(ModBlockType).GetProperty("Type").SetValue(tile, type);
			Register(tile);
		}

		var old = (Main.dayTime, Main.hardMode, NPC.downedBoss1, NPC.downedBoss2, NPC.downedBoss3, Main.gameMenu);
		Player was = Main.LocalPlayer;
		var culture = typeof(LanguageManager).GetProperty("ActiveCulture");
		GameCulture originalCulture = Language.ActiveCulture;
		try {
			culture.SetValue(LanguageManager.Instance, GameCulture.FromName("en-US"));
			Main.gameMenu = true;
			Main.hardMode = NPC.downedBoss1 = NPC.downedBoss2 = NPC.downedBoss3 = false;
			Player player = Main.player[Main.myPlayer] = new Player { active = true, whoAmI = Main.myPlayer, statMana = 20, statLife = 100, statLifeMax2 = 100 };
			ModPlayer[] parts = { new ArcanePlayer(), new ResearchPlayer(), new CodexPlayer(), new CastingPlayer(),
				new LimitAccumulator(), new PoolSwallowPlayer(), new VigilPlayer(), new ArcaneResonance.Content.Research.Insight.InsightPlayer(), new GlyphPlayer(), new TrueNamePlayer() };
			typeof(Player).GetField("modPlayers", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).SetValue(player, parts);
			for (ushort i = 0; i < parts.Length; i++) {
				typeof(ModType<Player>).GetProperty("Entity").SetValue(parts[i], player);
				typeof(ModPlayer).GetProperty("Index").SetValue(parts[i], i);
				Register(parts[i]);
			}
			ItemType(new GlyphBook(), ItemID.Book);
			ItemType(new VigilHammer(), ItemID.PaladinsHammer);
			ItemType(new ResearchTableItem(), ItemID.WorkBench);
			ItemType(new ResearchDeskItem(), ItemID.Piano);
			ItemType(new NoteFragment(), ItemID.PaperAirplaneA);
			ItemType(new ObservationPrism(), ItemID.Lens);
			ItemType(new CrystalSeed(), ItemID.Acorn);
			ItemType(new ArcaneCrystal(), ItemID.CrystalShard);
			ItemType(new MirrorVeilSigil(), ItemID.MagicMirror);
			ItemType(new MountainSealSigil(), ItemID.IceMirror);
			ItemType(new ArcaneResonance.Content.Ritual.Arcana.Burst.BurstSigil(), ItemID.Bomb);
			ItemType(new ArcaneResonance.Content.Ritual.Arcana.SleepCloud.SleepCloudSigil(), ItemID.BeeGun);
			ItemType(new QiyaoAltarItem(), ItemID.Furnace);
			ItemType(new AnchorPileItem(), ItemID.Obsidian);
			TileType(new AnchorPileTile(), TileID.Banners);
			ItemType(new EnchantedMercury(), ItemID.ShinePotion);
			ItemType(new SoulSealUndead(), ItemID.BoneGlove);
			ItemType(new SoulSealCommon(), ItemID.Bone);
			ItemType(new ChainStakeItem(), ItemID.Chain);
			TileType(new ChainStakeTile(), TileID.Statues);
			TileType(new QiyaoAltarTile(), TileID.Bookcases);
			ItemType(new MithrilCrucibleItem(), ItemID.MythrilAnvil);
			ItemType(new PhilosopherCauldronItem(), ItemID.AlchemyTable);
			ItemType(new CelestialDraught(), ItemID.MagicPowerPotion);
			ItemType(new EmberSolar(), ItemID.Ruby);
			ItemType(new EmberVortex(), ItemID.Emerald);
			ItemType(new EmberNebula(), ItemID.Diamond);
			ItemType(new EmberStardust(), ItemID.Sapphire);
			ItemType(new SkySealSigil(), ItemID.CelestialSigil);
			ItemType(new ChalkItem(), ItemID.WhiteTorch);
			ItemType(new RiteCoreItem(), ItemID.Campfire);
			ItemType(new RainBasinItem(), ItemID.WaterCandle);
			ItemType(new MirrorPedestalItem(), ItemID.BlueTorch);
			ItemType(new StonePedestalItem(), ItemID.Candle);
			ItemType(new ClayCrucibleItem(), ItemID.CookingPot);
			ItemType(new AspectJarItem(), ItemID.Bottle);
			TileType(new AspectJarTile(), TileID.Bottles);
			ItemType(new HeartyBroth(), ItemID.Bowl);
			ItemType(new EmberbloomHerb(), ItemID.Pumpkin);
			ItemType(new RainlilyHerb(), ItemID.Apple);
			ItemType(new RainlilySeeds(), ItemID.GrassSeeds);
			ItemType(new MossbellHerb(), ItemID.Lemon);
			ItemType(new RainDraught(), ItemID.HealingPotion);
			TileType(new RainlilyTile(), TileID.BloomingHerbs);
			TileType(new ClayCrucibleTile(), TileID.CookingPots);
			ItemType(new MossTonic(), ItemID.IronskinPotion);
			ItemType(new FireOrderDraught(), ItemID.GillsPotion);
			TileType(new ChalkTile(), TileID.Torches);
			TileType(new RiteCoreTile(), TileID.Campfire);
			TileType(new RainBasinTile(), TileID.WaterCandle);
			TileType(new MirrorPedestalTile(), TileID.Chairs);
			TileType(new StonePedestalTile(), TileID.Candles);
			TileType(new RiteCandleTile(), TileID.Lamps);
			ItemType(new RiteCandleItem(), ItemID.TikiTorch);
			ItemType(new CallingLampItem(), ItemID.ChineseLantern);
			// Use a mod-range id to exercise the codex's ownership rule, which excludes vanilla links.
			ItemType(new ArcaneResonance.Content.World.LeySightCharm(), ItemID.Count);
			ItemType(new ArcaneResonance.Content.Debug.FxSampleWand(), ItemID.AmethystStaff);
			ItemType(new ArcaneResonance.Content.Ritual.Arcana.Shared.SummonBellItem(), ItemID.Bell);
			TileType(new ArcaneResonance.Content.Ritual.Arcana.Shared.SummonBellTile(), TileID.Chandeliers);
			ItemType(new TwinBud(), ItemID.Moonglow);
			ItemType(new TideBladder(), ItemID.SharkFin);
			ItemType(new CarbonLeaf(), ItemID.Bookcase);
			ItemType(new ManaBloomSeeds(), ItemID.DaybloomSeeds);
			ItemType(new OffKeyShard(), ItemID.ShadowScale);
			TileType(new CallingLampTile(), TileID.Pianos);
			void Visitor(ModNPC mod, int type)
			{
				typeof(ModType<NPC>).GetProperty("Entity").SetValue(mod, new NPC { type = type });
				Register(mod);
			}
			Visitor(new TwinbloomMoth(), NPCID.BlueSlime);
			Visitor(new StarwellRay(), NPCID.DemonEye);
			Visitor(new MisboundCurator(), NPCID.Zombie);
			Register(new TestMod(), typeof(global::ArcaneResonance.ArcaneResonance));
			Signatures.RegisterM1(ModContent.GetInstance<global::ArcaneResonance.ArcaneResonance>());
			CodexRegistry.Clear();
			CodexData.Register();
			CodexRegistry.Finish();
			// Keep the opening pages. Other chapters require unrelated world systems to run their unlock rules.
			CodexRegistry.Entries.RemoveAll(e => e.Category != "guide" && e.Id is not ("glyph.book" or "glyph.hammer" or "glyph.vigil" or "glyph.reactions" or "glyph.cast"
				or "glyph.assembly" or "glyph.effects2" or "glyph.enhance" or "herbs.light" or "herbs.redvein" or "herbs.withering"
				or "herbs.biome" or "research.table" or "research.notes" or "research.n_mirror" or "research.n_glyph1"
				or "research.n_glyph2" or "research.n_glyph3" or "alchemy.crystal" or "alchemy.crystal_aspects" or "herbs.basics" or "rite.chalk"
				or "herbs.rainlily" or "research.n_herbs" or "alchemy.crucible" or "alchemy.recipes"
				or "research.n_mountain" or "research.n_crystals" or "arcana.overview" or "rite.flow"
				or "arcana.bee" or "arcana.burst" or "herbs.hybrid" or "rite.rebind" or "rite.core" or "rite.rain" or "rite.pedestal" or "research.n_rain" or "arcana.slime" or "arcana.eye"
				or "research.n_desk" or "research.desk" or "research.fragment" or "research.n_deep" or "research.n_ley"
				or "research.n_brewing" or "research.n_circles" or "research.n_purity"));
			Guide(player, check);
			Book(player, check);
			Research(player, check);
			FirstIce(player, check);
			Branches(player, check);
			FirstRite(player, check);
			FirstBrew(player, check);
			WithDrops(() => Brewing(player, check));
			GardenMagic(player, check);
			Tide(player, check);
			FirstSigil(player, check);
			Purpose(player, check);
			Rebind(player, check);
			HandStudy(player, check);
			AfterBoss(player, check);
			DeskSite(check);
			Vigil(player, check);
			// Only this group needs real status ids. The loader hands them out above the vanilla range.
			int buff = BuffID.Count;
			foreach (ModBuff status in new ModBuff[] { new GlyphChill(), new GlyphReactionSlow(), new GlyphReactionCorrode(),
				new GlyphShattered(), new GlyphCharged() }) {
				typeof(ModBuff).GetProperty("Type").SetValue(status, --buff);
				Register(status);
			}
			ComboNet(player, check);
			CounterPacket(check);
			Etching(player, check);
			FieldStudies(player, check);
			GardenRoute(player, check);
			FirstSky(player, check);
			PillarRun(player, check);
			DailySigils(player, check);
			TimedWards(check);
			RequiemDiagram(player, check);
			Calling(player, check);
			RiteOfferings(player, check);
			OreRoute(player, check);
			ItemCopy(player, check);
			Texts(check);
		}
		finally {
			CodexRegistry.Clear();
			RiteParts.Unload();
			foreach (var pair in originals)
				pair.Key.SetValue(null, pair.Value);
			Main.player[Main.myPlayer] = was;
			culture.SetValue(LanguageManager.Instance, originalCulture);
			(Main.dayTime, Main.hardMode, NPC.downedBoss1, NPC.downedBoss2, NPC.downedBoss3, Main.gameMenu) = old;
		}
	}

	// Run the normal single-player transactions against a fresh drop list, without audio, chat or particles.
	private static void WithDrops(Action run)
	{
		var old = (Main.dedServ, Main.item);
		try {
			Main.dedServ = true;
			Main.item = Enumerable.Range(0, Main.maxItems + 1).Select(i => new Item { whoAmI = i }).ToArray();
			run();
		}
		finally {
			(Main.dedServ, Main.item) = old;
		}
	}

	private static int Drops(int type) => Main.item.Where(i => i.active && i.type == type).Sum(i => i.stack);

	private static void RecordScans(Player p, string key, (int, int)[] gains, int times)
	{
		var t = new ScanTarget(key, key, gains, p.Center, 0, -1, -1);
		for (int i = 0; i < times; i++)
			p.Research().RecordScan(t, out _);
	}

	private static bool Next(Player p, string route, string step) =>
		CodexNext.Find(p, out CodexEntry e, out CodexStep s) && e.Id == route && s.Id == step;

	private static void Guide(Player p, Action<string, bool> check)
	{
		Main.dayTime = true;
		var cp = p.GetModPlayer<CodexPlayer>();
		cp.Initialize();
		cp.Refresh();
		check("新角色能查字形书配方，鼠标查书直接翻到字形书", cp.IsOpen("glyph.book")
			&& CodexRegistry.ForItem(ModContent.ItemType<GlyphBook>())?.Id == "glyph.book");
		check("入门可读，拼装待解锁", cp.IsOpen("guide.route_glyph") && cp.IsVisible("glyph.assembly") && !cp.IsOpen("glyph.assembly"));
		check("进世界只提示一次", cp.TakeIntroduction() && !cp.TakeIntroduction());
		var save = new TagCompound();
		cp.SaveData(save);
		cp.Initialize();
		cp.LoadData(save);
		check("跨世界读档不重复提示", !cp.TakeIntroduction());
		check("白天还没星星，先找棱镜", Next(p, "guide.route_research", "s1"));
		Main.dayTime = false;
		check("入夜能发现第一发", Next(p, "guide.route_glyph", "s1"));
		Main.dayTime = true;
		p.inventory[0] = new Item { type = ItemID.FallenStar, stack = 1 };
		check("一颗星还不够", Next(p, "guide.route_research", "s1"));
		p.inventory[1] = new Item { type = ItemID.FallenStar, stack = 1 };
		check("白天凑齐两颗星也能试", Next(p, "guide.route_glyph", "s1"));
		cp.LastPage = "guide.route_research";
		check("主动看研究清单时不被试射抢走", Next(p, "guide.route_research", "s1"));
		cp.LastPage = "guide.home";
		p.inventory[0] = new Item { type = ModContent.ItemType<GlyphBook>(), stack = 1 };
		p.inventory[1] = new Item();
		cp.Refresh();
		check("有书而未放，解锁拼装与施法说明", cp.IsOpen("glyph.assembly") && cp.IsOpen("glyph.cast")
			&& Next(p, "guide.route_glyph", "s2"));
	}

	private static void Book(Player p, Action<string, bool> check)
	{
		var cp = p.GetModPlayer<CodexPlayer>();
		var book = ModContent.GetInstance<GlyphBook>();
		foreach (GlyphId g in GlyphTable.Starter)
			p.Arcane().Unlock(GlyphTable.Get(g).ResearchId);
		bool StarterPages() => Enumerable.Range(0, SpellBalance.SlotsNow(1)).All(i =>
			book.CheckPage(i, p) == PageProblem.None &&
			SpellCaster.ManaCost(GlyphPage.PlanRelease(book.ParsedOf(i), 1, 0), 1, 1, default) is > 0 and <= 20);
		check("仅有随书三字形，起手三页在初始魔力内可用", SpellBalance.SlotsNow(1) == 3 && StarterPages() && book.CanUseItem(p));
		check("第三页留两格，第四页仍锁定", book.PageOf(2)[0] == Bolt && GlyphPage.LengthOf(book.PageOf(2)) == 1
			&& !book.SetPage(3, new[] { Bolt }, p));
		NPC.downedBoss1 = true;
		GlyphPage.Parsed fourth = book.ParsedOf(3);
		var a = GlyphPage.PlanRelease(fourth, 1, 0);
		var b = GlyphPage.PlanRelease(fourth, 1, a.NextCursor);
		check("首领后第四页可用，连续两发分别点燃、推开", StarterPages() && !a.Final && b.Final &&
			a.Sentences.Single().Has(Ignite) && b.Sentences.Single().Has(Push));
		NPC.downedBoss1 = false;
		check("背包右键能换出双效果，再换回第一页，封闭页不占预设", book.TryCyclePreset(p, out SpellChain combo)
			&& combo.Has(Ignite) && combo.Has(Push) && book.TryCyclePreset(p, out SpellChain restored)
			&& restored.Equals(SpellChain.Presets[0]));
		check("未学触碰时拒写，原页不变", !book.SetPage(2, new[] { Touch, Ignite }, p) && GlyphPage.LengthOf(book.PageOf(2)) == 1);
		check("在第三页拼成一发，保存本身不算施放", book.SetPage(2, new[] { Bolt, Push, Ignite }, p)
			&& Next(p, "guide.route_glyph", "s2"));
		p.statMana = 0;
		check("魔力不足不推进试射", !book.CanUseItem(p) && cp.Trial == BoltTrial.None);
		p.statMana = 20;
		check("弹幕槽已满或不是投射，试射不记账", CodexPlayer.ObserveBolt(BoltTrial.None, combo, Main.maxProjectiles) == BoltTrial.None
			&& CodexPlayer.ObserveBolt(BoltTrial.None, new SpellChain(Touch, Push, Ignite), 0) == BoltTrial.None);
		var single = CodexPlayer.ObserveBolt(BoltTrial.None, a.Sentences[0], 0);
		cp.RecordTrial(CodexPlayer.ObserveBolt(single, b.Sentences[0], 1));
		check("两次施放各带一种效果，不合并记账", cp.Trial == BoltTrial.Fired && Next(p, "guide.route_glyph", "s3"));
		var both = GlyphPage.PlanRelease(book.ParsedOf(2), 1, 0).Sentences.Single();
		cp.RecordTrial(CodexPlayer.ObserveBolt(BoltTrial.None, both, 0));
		cp.RecordTrial(single);
		check("同一枚投射两个效果不分顺序，完成后回研究", cp.Trial == BoltTrial.Combined && Next(p, "guide.route_research", "s1"));

		var other = new GlyphBook();
		other.DebugFill(1, new[] { new[] { Touch, Ignite } }, Array.Empty<GlyphId[]>());
		var save = new TagCompound();
		other.SaveData(save);
		book.LoadData(save);
		check("借书和旧书保留原页，未研究不能绕过施法检查", book.ActivePage[0] == Touch
			&& book.CheckPage(0, p, out var unknown) == PageProblem.NotResearched && unknown?.Id == Touch
			&& !SpellCaster.CastGroup(p, book.Item, book, 1, default, Vector2.UnitX)
			&& p.statMana == 20);
		p.Arcane().Unlock(GlyphTable.Get(Touch).ResearchId);
		check("补足研究即可用原页", book.CheckPage(0, p) == PageProblem.None && book.CanUseItem(p));
		book.DebugFill(4, Array.Empty<GlyphId[]>(), new[] { new[] { Echo } });
		check("未研究的印也阻止放出，取下后恢复", book.CheckPage(0, p, out var seal) == PageProblem.NotResearched
			&& seal?.Id == Echo && book.SetSeal(0, 0, GlyphId.None, p) && book.CheckPage(0, p) == PageProblem.None);
	}

	private static void Research(Player p, Action<string, bool> check)
	{
		var cp = p.GetModPlayer<CodexPlayer>();
		p.inventory[0] = new Item { type = ModContent.ItemType<ObservationPrism>(), stack = 1 };
		cp.Refresh();
		check("拿到棱镜后指向首次扫描", Next(p, "guide.route_research", "s2"));
		string key = ScanTargets.TileKey(TileID.Torches);
		var torch = new ScanTarget(key, key, ResearchData.Tiles[TileID.Torches], Vector2.Zero, 0, -1, -1);
		var cost = HexBoard.Cost(ResearchData.MirrorNote, HexBoard.NewBoard(), assisted: true);
		bool Enough() => cost.Entries.All(x => p.Arcane().AspectPoints[x.Key] >= x.Value);
		p.Research().RecordScan(torch, out _);
		check("扫一次就能往下走，但点数尚不够辅助完成镜", Next(p, "guide.route_research", "s3") && !Enough());
		var ap = p.Arcane();
		var board = HexBoard.NewBoard();
		board[Enumerable.Range(0, board.Length).First(i => HexBoard.IsOpen(ResearchData.MirrorNote, i))] = AspectRegistry.Water;
		check("手解与辅助都不收棋子，书斋辅助单项向上取整",
			HexBoard.Cost(ResearchData.MirrorNote, board, false)[AspectRegistry.Water] == 0 &&
			HexBoard.Cost(ResearchData.MirrorNote, board, true)[AspectRegistry.Water] == 0 &&
			HexBoard.Cost(ResearchData.MirrorNote, board, true, 2)[AspectRegistry.Fire] == 5);
		check("第一扫后辅助还差火2律2，不扣点也不学会",
			!ResearchTableNet.TryLearn(ap, ResearchData.MirrorNote, cost, out AspectList missing)
			&& missing[AspectRegistry.Fire] == 2 && missing[AspectRegistry.Order] == 2
			&& ap.AspectPoints[AspectRegistry.Fire] == 4 && !ap.IsUnlocked(ResearchIds.NoteMirror));
		var advice = ResearchAdvice.Suggest(p.Research(), missing);
		check("提示按第二扫收益推荐火把，只看提示不会记作扫描", advice.key == key
			&& advice.gains.Length == 2 && advice.gains.All(g => g.amount == 2) && p.Research().TimesForKey(key) == 1);
		var received = p.Research().RecordScan(torch, out int before);
		check("实际到账和推荐数量相同", received.SequenceEqual(advice.gains));
		check("火把两次共火6律6，恰够辅助完成镜", before == 1 && Enough() && cost[AspectRegistry.Fire] == 6
			&& cost[AspectRegistry.Order] == 6 && p.Arcane().AspectPoints.Entries.All(x => cost[x.Key] == x.Value));
		cp.RecordTableUse(1);
		cp.Refresh();
		check("借用队友的桌子也能读基础笔记", !cp.HasOwned(ModContent.ItemType<ResearchTableItem>())
			&& cp.IsOpen("research.notes") && cp.IsOpen("research.n_mirror") && Next(p, "guide.route_glyph", "s4"));
		cp.LastPage = "guide.route_research";
		check("选研究路线仍可自由选第一张笔记", Next(p, "guide.route_research", "s4"));
		var save = new TagCompound();
		cp.SaveData(save);
		cp.Initialize();
		cp.LoadData(save);
		check("试射与共用桌进度随角色保存", cp.Trial == BoltTrial.Combined && cp.UsedTable && Next(p, "guide.route_research", "s4"));
		save.GetCompound(CodexPlayer.SaveKey).Remove("usedDesk");
		cp.Initialize();
		cp.LoadData(save);
		check("缺书斋标记的旧图录保留普通桌进度，不替玩家勾选书斋", cp.UsedTable && !cp.UsedDesk);
		ap.AspectPoints.TrySpend(AspectRegistry.Order, 1);
		check("只有律少一点时，火不会先被扣走", !ResearchTableNet.TryLearn(ap, ResearchData.MirrorNote, cost, out missing)
			&& missing.Count == 1 && missing[AspectRegistry.Order] == 1 && ap.AspectPoints[AspectRegistry.Fire] == 6);
		ap.AspectPoints.Add(AspectRegistry.Order, 1);
		check("学镜结清费用并开放陶坩埚", ResearchTableNet.TryLearn(ap, ResearchData.MirrorNote, cost, out _)
			&& ap.AspectPoints.Count == 0 && ap.IsUnlocked(ResearchIds.CrucibleClay));
		ap.AspectPoints.Add(AspectRegistry.Fire, 6).Add(AspectRegistry.Order, 6);
		check("再次攒够点数，重复回执也不再付费", !ResearchTableNet.TryLearn(ap, ResearchData.MirrorNote, cost, out missing)
			&& missing.Count == 0 && Enough());
		ap.AspectPoints.Clear();
		cp.Refresh();
		check("六张笔记只做收集记录，不挡研究主线", Next(p, "guide.route_research", "s6"));
		cp.LastPage = "guide.home";
		check("学镜后推荐刚解开的晶种", cp.IsOpen("alchemy.crystal") && Next(p, "guide.route_alchemy", "s5"));
		cp.LastPage = "guide.route_alchemy";
		check("翻到炼金清单依然能查晶种", Next(p, "guide.route_alchemy", "s5"));
		p.inventory[1] = new Item { type = ModContent.ItemType<CrystalSeed>(), stack = 1 };
		cp.Refresh();
		check("拿过晶种就不重复提醒", Next(p, "guide.route_alchemy", "s1"));
		cp.Initialize();
		cp.LoadData(new TagCompound { [CodexPlayer.SaveKey] = new TagCompound { ["ver"] = 1, ["last"] = "guide.home" } });
		cp.Refresh();
		check("旧角色不补发入门提示，不虚构试射或祈雨履历", !cp.TakeIntroduction() && cp.Trial == BoltTrial.None && !cp.WitnessedRain && !cp.UsedCrucible && !Next(p, "guide.route_glyph", "s1"));
	}

	private static void FirstIce(Player p, Action<string, bool> check)
	{
		// Continue after Mirror on the real tile grid, including the dwindling yield of a repeated sky scan.
		int x = 148, y = 65;
		var world = (Main.mapEnabled, Main.bloodMoon, Main.eclipse, Main.raining, Main.dayTime, ArcaneServerConfig.Instance.AllowWorldChanges);
		// WorldGen.PlaceTile expects the loader's global tile hook arrays, empty in this standalone world.
		var hooks = typeof(TileLoader).GetFields(BindingFlags.NonPublic | BindingFlags.Static)
			.Where(f => f.Name.StartsWith("Hook") && f.FieldType.IsArray && f.GetValue(null) == null).ToArray();
		var npcs = Main.npc;
		var items = Main.item;
		var ap = p.Arcane();
		var rp = p.Research();
		var cp = p.GetModPlayer<CodexPlayer>();
		ResearchNote first = ResearchData.Notes[ResearchData.NoteIndex(ResearchIds.NoteGlyphsFirst)];
		ResearchNote next = ResearchData.Notes[ResearchData.NoteIndex(ResearchIds.NoteGlyphsWorld)];
		var book = new GlyphBook();
		typeof(ModType<Item>).GetProperty("Entity").SetValue(book, new Item { type = ModContent.ItemType<GlyphBook>(), stack = 1 });
		var ice = new[] { Bolt, Freeze };
		Vector2 PointAt(int dx) => new Point(x + dx, y).ToWorldCoordinates();
		bool Scan(int dx, string key, int times)
		{
			if (!ScanTargets.Find(p, PointAt(dx), out var t) || t.Key != key)
				return false;
			for (int i = 0; i < times; i++)
				rp.RecordScan(t, out _);
			return true;
		}
		bool Study(ResearchNote note) => note.RequirementsMet(ap) &&
			ResearchTableNet.TryLearn(ap, note, HexBoard.Cost(note, HexBoard.NewBoard(), true), out _);
		try {
			foreach (FieldInfo f in hooks)
				f.SetValue(null, Array.CreateInstance(f.FieldType.GetElementType(), 0));
			Main.npc = Enumerable.Repeat(new NPC { active = false }, Main.maxNPCs + 1).ToArray();
			Main.item = Enumerable.Repeat(new Item(), Main.maxItems + 1).ToArray();
			Main.dayTime = true;
			Main.mapEnabled = false; // no client minimap in the fixture
			Main.bloodMoon = Main.eclipse = Main.raining = false;
			p.Center = PointAt(0);
			Tile sand = Main.tile[x + 1, y], stone = Main.tile[x + 2, y], water = Main.tile[x + 4, y];
			sand.HasTile = stone.HasTile = true;
			sand.TileType = TileID.Sand;
			stone.TileType = TileID.Stone;
			water.LiquidAmount = 255;
			water.LiquidType = LiquidID.Water;
			check("拿书和学镜不冒充初阶字形", !next.RequirementsMet(ap) && !book.SetPage(2, ice, p));
			Main.raining = true;
			var rain = ResearchAdvice.Suggest(rp, new AspectList().Add(AspectRegistry.Air, 4));
			check("雨天按雨空实际收益提示", rain.key == "Sky/Rain" && rain.gains.Contains((AspectRegistry.Air, 2)));
			Main.raining = false;
			check("从零点数照晴空三次、沙块一次，火4风4土1", Scan(0, "Sky/Day", 3) &&
				Scan(1, ScanTargets.TileKey(TileID.Sand), 1) && ap.AspectPoints[AspectRegistry.Fire] == 4
				&& ap.AspectPoints[AspectRegistry.Air] == 4 && ap.AspectPoints[AspectRegistry.Earth] == 1);
			check("不再推荐耗尽的晴空，找不到来源不会捏造提示",
				ResearchAdvice.Suggest(rp, new AspectList().Add(AspectRegistry.Air, 1)).key == ScanTargets.TileKey(TileID.Sand)
				&& ResearchAdvice.Suggest(rp, new AspectList().Add(AspectRegistry.Void, 1)).key == null);
			check("结清初阶字形，留下土1并开放后续两张笔记", Study(first) && ap.AspectPoints.Count == 1
				&& ap.AspectPoints[AspectRegistry.Earth] == 1 && next.RequirementsMet(ap));
			cp.Refresh();
			check("初阶字形后两张笔记都能查做法，指向任选一张", cp.IsOpen("research.n_glyph2") && cp.IsOpen("research.n_glyph3")
				&& Next(p, "guide.route_glyph", "s5"));
			cp.LastPage = "guide.route_glyph";
			var links = CodexRegistry.Get("research.n_glyph1").Related;
			check("跟随进阶提示打开第一发，不回头要求补试射，两张后续笔记都能点到", Next(p, "guide.route_glyph", "s5")
				&& links.Contains("research.n_glyph2") && links.Contains("research.n_glyph3"));
			cp.LastPage = "guide.home";
			check("石块三次、水两次补齐土6水4，能学会世界字形", Scan(2, ScanTargets.TileKey(TileID.Stone), 3)
				&& Scan(4, "Liquid/Water", 2) && Study(next) && ap.AspectPoints.Count == 0);
			check("只走世界字形也完成选修，无需再补字形之形", !ap.IsUnlocked(ResearchIds.NoteGlyphsForms) && !Next(p, "guide.route_glyph", "s5"));
			check("学完能在原装铅阶书上写入投射·冰冻", book.SetPage(0, ice, p)
				&& book.CanUseItem(p) && book.ActiveParsed.Sentences.Single().Has(Freeze));
			ArcaneServerConfig.Instance.AllowWorldChanges = false;
			check("禁用世界修改时有水也不结冰", GlyphWorld.FreezeWater(p, PointAt(4), 1, 1) == 0 && water.LiquidAmount == 255);
			ArcaneServerConfig.Instance.AllowWorldChanges = true;
			check("实际水面可结冰，冰块替换水", GlyphWorld.FreezeWater(p, PointAt(4), 1, 1) == 1 &&
				water.HasTile && water.TileType == TileID.MagicalIceBlock && water.LiquidAmount == 0);
		}
		finally {
			foreach (FieldInfo f in hooks)
				f.SetValue(null, null);
			Main.npc = npcs;
			Main.item = items;
			(Main.mapEnabled, Main.bloodMoon, Main.eclipse, Main.raining, Main.dayTime, ArcaneServerConfig.Instance.AllowWorldChanges) = world;
			for (int dx = 0; dx <= 4; dx++)
				Main.tile[x + dx, y].ClearEverything();
		}
	}

	private static void Branches(Player p, Action<string, bool> check)
	{
		var ap = p.Arcane();
		var cp = p.GetModPlayer<CodexPlayer>();
		p.inventory[1] = new Item(); // no crystal seed from the previous experiment
		foreach (var (id, route, step, page) in new[] {
			(ResearchIds.NoteHerbs, "guide.route_alchemy", "s2", "herbs.basics"),
			(ResearchIds.NoteCrystals, "guide.route_alchemy", "s5", "alchemy.crystal"),
			(ResearchIds.NoteMountain, "guide.route_rite", "s1", "rite.chalk"),
			(ResearchIds.NoteRain, "guide.route_rite", "s1", "rite.chalk"),
		}) {
			ap.Initialize();
			p.Research().Initialize();
			cp.Initialize();
			ResearchNote note = ResearchData.Notes[ResearchData.NoteIndex(id)];
			var cost = HexBoard.Cost(note, HexBoard.NewBoard(), true);
			foreach (var point in cost.Entries)
				ap.AspectPoints.Add(point.Key, point.Value);
			bool learned = note.RequirementsMet(ap) && ResearchTableNet.TryLearn(ap, note, cost, out _);
			cp.Refresh();
			check($"首张笔记 {id} 指向能翻开的 {page}", learned && cp.IsOpen(page)
				&& CodexNext.Find(p, out var e, out var s) && e.Id == route && s.Id == step && s.Link == page);
		}
		NPC.downedBoss1 = true;
		check("克苏鲁之眼后首页不再优先推粉笔", !Next(p, "guide.route_rite", "s1"));
		cp.LastPage = "guide.route_rite";
		check("主动阅读仪式清单仍从粉笔开始", Next(p, "guide.route_rite", "s1"));
	}

	private static void HandStudy(Player p, Action<string, bool> check)
	{
		var ap = p.Arcane();
		ap.Initialize();
		var note = ResearchData.Notes[ResearchData.NoteIndex(ResearchIds.NoteGlyphsFirst)];
		var board = HexBoard.NewBoard();
		board[HexBoard.Index(-1, -2)] = board[HexBoard.Index(1, -2)] = AspectRegistry.Air;
		board[HexBoard.Index(1, -3)] = board[HexBoard.Index(1, -1)] = AspectRegistry.Order;
		board[HexBoard.Index(1, 0)] = board[HexBoard.Index(1, 1)] = AspectRegistry.Fire;
		check("初阶字形的六枚棋子按合成树连通三个锚点", HexBoard.Solved(note, board));
		var cost = HexBoard.Cost(note, board, false);
		var pieces = HexBoard.Pieces(note, board);
		check("锚点不占棋子，盘上风火律各借两点", pieces.Count == 3 && pieces.Entries.All(e => e.Value == 2)
			&& pieces[AspectRegistry.Air] == 2 && pieces[AspectRegistry.Fire] == 2 && pieces[AspectRegistry.Order] == 2);
		ap.AspectPoints.Add(AspectRegistry.Air, 1).Add(AspectRegistry.Fire, 2).Add(AspectRegistry.Order, 1);
		var missing = ResearchAdvice.Missing(cost, ap.AspectPoints, pieces);
		check("重复使用风点只缺一风，盘上另缺一律，结算不扣点",
			missing.Count == 2 && missing[AspectRegistry.Air] == 1 && missing[AspectRegistry.Order] == 1
			&& !ResearchTableNet.TryLearn(ap, note, cost, out var confirm, board)
			&& confirm.Count == 2 && !ap.IsUnlocked(note.Id) && ap.AspectPoints[AspectRegistry.Fire] == 2);
		ap.AspectPoints.Add(AspectRegistry.Air, 1);
		check("只够基础费时不能借用别人的棋子完成", !ResearchTableNet.TryLearn(ap, note, cost, out confirm, board)
			&& confirm.Count == 1 && confirm[AspectRegistry.Order] == 1);
		ap.AspectPoints.Add(AspectRegistry.Order, 1);
		check("手解初阶只扣风火各二，保留搭桥的律", ResearchTableNet.TryLearn(ap, note, cost, out _, board)
			&& ap.AspectPoints.Count == 1 && ap.AspectPoints[AspectRegistry.Order] == 2);
		var book = new GlyphBook();
		check("初阶能试触碰点燃，自身和落雷留在下一张", book.SetPage(0, new[] { Touch, Ignite }, p)
			&& !book.SetPage(0, new[] { Self, Ignite }, p) && !book.SetPage(0, new[] { Strike, Ignite }, p));
		ap.Initialize();
		ap.AspectPoints.Add(AspectRegistry.Air, 4).Add(AspectRegistry.Fire, 4);
		check("辅助仍按双倍，只收风火，不要求盘上的律",
			ResearchTableNet.TryLearn(ap, note, HexBoard.Cost(note, board, true), out _) && ap.AspectPoints.Count == 0);
		ap.Initialize();
		p.Research().Initialize();
		RecordScans(p, ScanTargets.TileKey(TileID.Torches), ResearchData.Tiles[TileID.Torches], 1);
		RecordScans(p, "Sky/Day", ResearchData.Sky.Single(s => s.name == "Day").points, 1);
		RecordScans(p, ScanTargets.TileKey(TileID.Sand), ResearchData.Tiles[TileID.Sand], 1);
		check("新角色照火把、晴空、沙块各一次，手解初阶并试触碰", ResearchTableNet.TryLearn(ap, note, cost, out _, board)
			&& ap.AspectPoints[AspectRegistry.Air] == 0 && ap.AspectPoints[AspectRegistry.Fire] == 4
			&& ap.AspectPoints[AspectRegistry.Order] == 4 && ap.AspectPoints[AspectRegistry.Earth] == 1
			&& book.SetPage(0, new[] { Touch, Ignite }, p));
		var legacy = new TagCompound();
		ap.Initialize();
		ap.Unlock(ResearchIds.NoteGlyphsFirst);
		ap.SaveData(legacy);
		ap.Initialize();
		ap.LoadData(legacy);
		check("老角色有初阶笔记即补发触碰，不提前给自身和落雷", ap.IsUnlocked(ResearchIds.GlyphTouch)
			&& !ap.IsUnlocked(ResearchIds.GlyphSelf) && !ap.IsUnlocked(ResearchIds.GlyphStrike));
	}

	private static void Texts(Action<string, bool> check)
	{
		foreach (string lang in new[] { "zh-Hans", "en-US" }) {
			string root = Path.Combine(AppContext.BaseDirectory, "../../../../../Localization");
			var codex = Hjson.HjsonValue.Load(Path.Combine(root, lang + "_Mods.ArcaneResonance.Codex.hjson"));
			var mod = Hjson.HjsonValue.Load(Path.Combine(root, lang, "Mods.ArcaneResonance.hjson"));
			check(lang + " 改键和未绑键均有提示", string.Format((string)codex["UI"]["Intro"], "F10").Contains("F10")
				&& !string.IsNullOrWhiteSpace((string)codex["UI"]["IntroUnbound"])
				&& !string.IsNullOrWhiteSpace((string)mod["Glyphs"]["Assembly"]["BookUnbound"]));
			var scan = mod["Research"]["Scan"];
			var table = mod["Research"]["Table"];
			check(lang + " 书斋选址同时写清门槛、差额和等待同步", string.Format((string)table["SiteReady"], 402, 400).Contains("402/400")
				&& string.Format((string)table["SiteLow"], 397, 400, 3).Contains("397/400") && ((string)table["SiteLow"]).Contains("{2}")
				&& !string.IsNullOrWhiteSpace((string)table["WaitAura"]));
			string touch = lang == "zh-Hans" ? "触碰" : "Touch";
			check(lang + " 借子说明与初阶试射两处一致", string.Format((string)table["Pieces"], "X2").Contains("X2")
				&& ((string)table["AfterFirstGlyphs"]).Contains(touch)
				&& ((string)codex["Entries"]["research"]["n_glyph1"]["What"]).Contains(touch)
				&& !((string)codex["Entries"]["research"]["n_glyph2"]["What"]).Contains(touch));
			check(lang + " 天色、液体、缺口和收益有译文", ResearchData.Sky.All(v => !string.IsNullOrEmpty((string)scan["Sky" + v.name]))
				&& ResearchData.LiquidNames.All(v => !string.IsNullOrEmpty((string)scan["Liquid" + v]))
				&& string.Format((string)table["Missing"], 47).Contains("47")
				&& string.Format((string)table["TryScan"], "ABC", 29).Contains("ABC"));
			var rain = codex["Entries"]["rite"]["rain"];
			var rite = mod["Ritual"]["Rite"];
			check(lang + " 装订前显示耗魔，右键快装提示显示当前页码",
				string.Format((string)rite["RebindRead"], 3, 2).Contains("3")
				&& string.Format((string)rite["RebindCost"], 4, 16, 42).Contains("42")
				&& string.Format((string)mod["Glyphs"]["Assembly"]["Palette"], 3).Contains("3")
				&& string.Format((string)mod["Glyphs"]["Assembly"]["PageFull"], 6).Contains("6"));
			string herb = lang == "zh-Hans" ? "幌菊" : "Waterleaf";
			check(lang + " 祈雨材料、摆法和路线有译文", ((string)rain["Obtain"]).Contains(herb)
				&& ((string)rain["Brief"]).Contains(herb) && !((string)rain["Obtain"]).Contains("Blinkroot")
				&& ((string)rain["Obtain"]).Contains("31") && ((string)rain["Obtain"]).Contains("7")
				&& !string.IsNullOrEmpty((string)codex["UI"]["RiteExample"]) && !string.IsNullOrEmpty((string)codex["UI"]["RiteBag"])
				&& CodexRegistry.Get("guide.route_rite").Steps.All(s => !string.IsNullOrEmpty((string)codex["Entries"]["guide"]["route_rite"]["Step"][s.Id])));
			check(lang + " 祈雨缺口与限制条件有译文", string.Format((string)rite["Block"]["NoOfferingsList"], "X ×1").Contains("X ×1")
				&& new[] { "RainLayout", "RainRest", "Unneeded" }.All(key => !string.IsNullOrEmpty((string)rite[key]))
				&& new[] { "AlreadyRaining", "RainSurface" }.All(key => !string.IsNullOrEmpty((string)rite["Block"][key])));
			check(lang + " 第一发步骤与代码一一对应", codex["Entries"]["guide"]["route_glyph"]["Step"].Count ==
				CodexRegistry.Get("guide.route_glyph").Steps.Count);
		}
	}
}
