using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Glyphs;
using ArcaneResonance.Content.Glyphs.UI;
using ArcaneResonance.Content.Mana;
using ArcaneResonance.Content.Research;
using ArcaneResonance.Content.Ritual.Arcana.SleepCloud;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using static ArcaneResonance.Common.Casting.GlyphId;

internal static partial class FirstStepsRegression
{
	private static void FieldStudies(Player p, Action<string, bool> check)
	{
		const int x = 151, y = 66;
		var old = (p.Center, Main.npc, Main.item, Main.dayTime, Main.bloodMoon, Main.eclipse, Main.raining);
		var ap = p.Arcane();
		var rp = p.Research();
		Tile tile = Main.tile[x, y];
		ScanTarget Target() => ScanTargets.Find(p, p.Center, out var t) ? t : default;
		ScanTarget Block(ushort id, short frame = 0)
		{
			tile.HasTile = true;
			tile.TileType = id;
			tile.TileFrameX = frame;
			return Target();
		}
		FieldStudy Read(ScanTarget target)
		{
			rp.RecordScan(target, out _, out FieldStudy learned);
			return learned;
		}
		// Give non-solid mod flowers real tile ids so Find takes its normal ModTile path.
		const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
		var tiles = (IList<ModTile>)typeof(TileLoader).GetField("tiles", flags).GetValue(null);
		var next = typeof(TileLoader).GetField("nextTile", flags);
		int first = (int)next.GetValue(null);
		ushort Register(ModTile plant)
		{
			ushort id = (ushort)(TileID.Count + tiles.Count);
			typeof(ModType).GetProperty("Mod").SetValue(plant, ModContent.GetInstance<global::ArcaneResonance.ArcaneResonance>());
			typeof(ModBlockType).GetProperty("Type").SetValue(plant, id);
			tiles.Add(plant);
			next.SetValue(null, id + 1);
			return id;
		}
		try {
			ap.Initialize();
			rp.Initialize();
			Main.npc = Enumerable.Repeat(new NPC(), Main.maxNPCs + 1).ToArray();
			Main.item = Enumerable.Repeat(new Item(), Main.maxItems + 1).ToArray();
			Main.dayTime = true;
			Main.bloodMoon = Main.eclipse = Main.raining = false;
			p.Center = new Point(x, y).ToWorldCoordinates();
			tile.ClearEverything();
			tile.WallType = WallID.Dirt;
			check("背景墙挡住天空，挪到空处才能学浮空", !Target().Study.Any);
			tile.WallType = WallID.None;
			var sky = Target();
			check("悬停不记扫描，晴空照一次就能学浮空", sky.Study.NewTo(ap).Glyph?.Id == Gust && ap.Scanned.Count == 0
				&& !ap.IsUnlocked(GlyphResearchIds.Gust) && Read(sky).Glyph?.Id == Gust && ap.IsUnlocked(GlyphResearchIds.Gust));
			Main.raining = true;
			check("雨空另教浸润，不要先学祈雨", Read(Target()).Glyph?.Id == Soak && !ap.IsUnlocked(ResearchIds.NoteRain));
			Main.raining = false;
			check("云和雨云也能学浮空，已学不再提示或重发", Block(TileID.Cloud).Study.Glyph?.Id == Gust &&
				!Target().Study.NewTo(ap).Any && !Read(Block(TileID.RainCloud)).Any);
			check("无论照几次，幼苗或未开花的原版草药都不教治疗", !Read(Block(TileID.ImmatureHerbs)).Any
				&& !Read(Block(TileID.MatureHerbs)).Any && !ap.IsUnlocked(GlyphResearchIds.Heal));
			check("向日葵和开花草药教治疗，老角色耗尽后重照也能学", Block(TileID.Sunflower).Study.Glyph?.Id == Heal
				&& Block(TileID.BloomingHerbs).Study.Glyph?.Id == Heal && Revisit(Target()));
			foreach (var g in GlyphTable.Starter)
				ap.Unlock(GlyphTable.Get(g).ResearchId);
			var book = new GlyphBook();
			check("未读字形深层就能在第三页拼投射、治疗、浮空", !ap.IsUnlocked(A1ResearchIds.NoteGlyphsDeep)
				&& book.SetPage(2, new[] { Bolt, Heal, Gust }, p)
				&& book.ParsedOf(2).Sentences.Single().Equals(new SpellChain(Bolt, Heal, Gust)));
			Main.raining = false;
			bool dry = !Block(TileID.Pumpkins).Study.Any;
			Main.raining = true;
			check("晴天读过的南瓜，淋雨后可再观察学湿木咒", dry && Read(Block(TileID.Pumpkins)).Rite == ArcaneResonance.Content.Ritual.Arcana.Pumpkin.WetWoodRite.ArcanumId);
			Main.raining = false;
			bool bare = !Block(TileID.Meteorite).Study.Any;
			tile.YellowWire = true;
			check("给陨石接上电线再观察，学磁乱结界", bare && Read(Target()).Rite == ArcaneResonance.Content.Ritual.Arcana.Martian.MagnetChaosRite.ArcanumId);
			tile.YellowWire = false;
			bool snow = p.ZoneSnow;
			p.ZoneSnow = false;
			bool warm = !Block(TileID.Campfire).Study.Any;
			p.ZoneSnow = true;
			check("雪原营火教炉心，平地营火仍只给魔素", warm && Read(Target()).Rite == ArcaneResonance.Content.Ritual.Arcana.Frost.FrostHearthRite.ArcanumId);
			p.ZoneSnow = snow;
			check("发光蘑菇草地教辉光", Read(Block(TileID.MushroomGrass)).Glyph?.Id == Light);
			var npc = Main.npc[0] = new NPC { active = true, width = 24, height = 16, Center = p.Center };
			ScanTarget Creature(int id)
			{
				npc.type = npc.netID = id;
				return Target();
			}
			check("萤火虫也能学辉光，向导挡住草地时不读身后的字", Creature(NPCID.Firefly).Study.Glyph?.Id == Light
				&& !Creature(NPCID.Guide).Study.Any);
			check("洞穴蝙蝠、不同外观的恶魔眼都能学追踪，其他眼球不教", Creature(NPCID.CaveBat).Study.Glyph?.Id == Seek
				&& Creature(NPCID.DemonEye).Study.Glyph?.Id == Seek && !Creature(NPCID.WanderingEye).Study.Any
				&& Read(Creature(NPCID.CataractEye)).Glyph?.Id == Seek);
			npc.active = false;
			Main.item[0] = new Item(ItemID.Lens) { Center = p.Center, active = true };
			check("掉落的晶状体挡住草地时只照到晶状体", Target().Type == ItemID.Lens && !Target().Study.Any);
			Main.item[0].active = false;
			ushort lily = Register(new RainlilyTile());
			var seedling = Block(lily);
			check("幼苗可照，魔素取自雨百合，收成扫描仍给两倍", !seedling.Study.Any && seedling.Type == -1
				&& seedling.Points.Contains((AspectRegistry.Water, 2)) && seedling.Points.Contains((AspectRegistry.Life, 1))
				&& ScanTargets.ItemPoints(new Item(ModContent.ItemType<RainlilyHerb>())).Contains((AspectRegistry.Water, 4)));
			const short flower = HerbTileBase.MatureStage * HerbTileBase.StageWidth;
			check("成熟雨百合教治疗，种类和点数池不因生长而变", Block(lily, flower).Key == seedling.Key && Target().Study.Glyph?.Id == Heal);
			ushort mana = Register(new ManaBloomTile());
			check("产能花也等开花后才教治疗", !Block(mana).Study.Any && Block(mana, flower).Study.Glyph?.Id == Heal);
			var smoke = BiomeHerbs.Get("Smokedew");
			var def = new BiomeHerbDef { Name = smoke.Name, Species = smoke.Species };
			def.Herb = new BiomeHerbItem(def);
			typeof(ModType<Item>).GetProperty("Entity").SetValue(def.Herb, new Item { type = ItemID.SmokeBomb });
			ushort dew = Register(new BiomeHerbTile(def));
			check("烟露草未成熟时没有秘仪，成熟才学会安眠香云，仍要自己学领域法阵图",
				!Read(Block(dew, HerbTileBase.StageWidth)).Any && Read(Block(dew, flower)) is { Rite: SleepCloudRite.ArcanumId, Glyph: null }
				&& ap.IsUnlocked(SleepCloudRite.ArcanumId) && !ap.IsUnlocked(ResearchIds.DiagramDomain));
			var save = new TagCompound();
			ap.SaveData(save);
			ap.Initialize();
			ap.LoadData(save);
			check("重进保留学到的五个字和秘仪，重扫不会重复获得",
				new[] { Heal, Gust, Soak, Light, Seek }.All(g => ap.IsUnlocked(GlyphTable.Get(g).ResearchId)) && !Read(Target()).Any);
			ap.Initialize();
			check("先看到成熟烟露草也能同时学会治疗和秘仪", Read(Target()) is { Rite: SleepCloudRite.ArcanumId, Glyph.Id: Heal });
			var note = ResearchData.Notes[ResearchData.NoteIndex(A1ResearchIds.NoteGlyphsDeep)];
			var cost = HexBoard.Cost(note, HexBoard.NewBoard(), true);
			foreach (var pair in cost.Entries)
				ap.AspectPoints.Add(pair.Key, pair.Value);
			check("先野外学字再读字形深层可补齐全部字形，读过再照也不重发", ResearchTableNet.TryLearn(ap, note, cost, out _)
				&& GlyphResearchIds.All.All(ap.IsUnlocked) && !Read(sky).Any);
			foreach (var lang in new[] { "zh-Hans", "en-US" })
				FieldStudyText(ap, note, lang, check);
		}
		finally {
			tile.ClearEverything();
			(p.Center, Main.npc, Main.item, Main.dayTime, Main.bloodMoon, Main.eclipse, Main.raining) = old;
			while (TileID.Count + tiles.Count > first)
				tiles.RemoveAt(tiles.Count - 1);
			next.SetValue(null, first);
		}

		bool Revisit(ScanTarget target)
		{
			rp.PoolScans[target.Pool] = ResearchData.MaxScansPerPool;
			return rp.RecordScan(target, out _, out var learned).Length == 0 && learned.Glyph?.Id == Heal && !Read(target).Any;
		}
	}

	private static void FieldStudyText(ArcanePlayer ap, ResearchNote note, string lang, Action<string, bool> check)
	{
		string path = Path.Combine(AppContext.BaseDirectory, "../../../../../Localization", lang + "_Mods.ArcaneResonance.FieldStudy.hjson");
		var text = (Hjson.JsonObject)Hjson.HjsonValue.Load(path);
		var table = (Dictionary<string, LocalizedText>)typeof(LanguageManager)
			.GetField("_localizedTexts", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(LanguageManager.Instance);
		void Add(Hjson.JsonObject obj, string prefix)
		{
			foreach (var kv in obj) {
				string key = prefix + kv.Key;
				if (kv.Value is Hjson.JsonObject group)
					Add(group, key + ".");
				else
					table[key] = (LocalizedText)Activator.CreateInstance(typeof(LocalizedText),
						BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public, null, new object[] { key, (string)kv.Value }, null);
			}
		}
		Add(text, "Mods.ArcaneResonance.FieldStudy.");
		ap.Initialize();
		var glyphs = new[] { Heal, Gust, Soak, Light, Seek, Chain, Drain, Trigger };
		string Origin(GlyphId g) => (string)text["Source"][g.ToString()];
		string Card(GlyphId g) => GlyphUIText.Learn(GlyphTable.Get(g), ap);
		check(lang + " 字形卡在拿残页前保留野外线索，不暴露笔记名", glyphs.All(g => !string.IsNullOrEmpty(Origin(g))
			&& Card(g) == string.Format((string)text["Study"], Origin(g)) && !Card(g).Contains(note.Name)));
		ap.Unlock(GlyphTable.Get(Strike).ResearchId);
		check(lang + " 战锤字形与字形书共享野外和来客线索", new[] { Trigger, Seek, Soak }.All(id =>
			ArcaneResonance.Content.Hammers.VigilUI.Lesson(Main.LocalPlayer, id) == Card(id)));
		ap.Unlock(note.Fragment);
		check(lang + " 读过残页后同时显示笔记和野外线索，其余字形仍走原路", glyphs.All(g =>
			Card(g) == string.Format((string)text["Desk"], Origin(g), note.Name) && Card(g).Contains(note.Name))
			&& Card(Etch) == GlyphUIText.Format("LearnDesk", note.Name));
		check(lang + " 观察提示和学会后的用法有译文", glyphs.All(g => !string.IsNullOrEmpty((string)text["Learned"][g.ToString()]))
			&& FieldStudy.Learned("Slumber").Contains("2") && ((string)text["HoverGlyph"]).Length > 0 && ((string)text["HoverRite"]).Length > 0);
	}
}
