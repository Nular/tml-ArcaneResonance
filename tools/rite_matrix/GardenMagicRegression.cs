using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using ArcaneResonance.Common.Aura;
using ArcaneResonance.Common.Casting;
using ArcaneResonance.Common.Configs;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Glyphs;
using ArcaneResonance.Content.Mana;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.Utilities;
using static ArcaneResonance.Common.Casting.GlyphId;
using G = ArcaneResonance.Content.Alchemy.HerbGardenSystem;
using H = ArcaneResonance.Content.Alchemy.HerbSpecies;

internal static partial class FirstStepsRegression
{
	private static void GardenMagic(Player p, Action<string, bool> check)
	{
		// The offline loader doesn't register mod tiles. Give the real plants consecutive slots above vanilla.
		const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
		var tiles = (IList<ModTile>)typeof(TileLoader).GetField("tiles", flags).GetValue(null);
		var next = typeof(TileLoader).GetField("nextTile", flags);
		int first = tiles.Count;
		ushort RegisterPlant(ModTile plant)
		{
			ushort id = (ushort)(TileID.Count + tiles.Count);
			typeof(ModBlockType).GetProperty("Type").SetValue(plant, id);
			tiles.Add(plant);
			next.SetValue(null, TileID.Count + tiles.Count);
			return id;
		}

		const int x = 144, y = 75;
		const int smokeSeed = ItemID.DaybloomSeeds; // stand-in for the dynamically registered seed item
		var seedTypes = (Dictionary<byte, int>)typeof(H).GetField("seedOf", flags).GetValue(null);
		var garden = new G();
		var config = ArcaneServerConfig.Instance;
		var cell = AuraGrid.CellOfTile(x, y);
		int index = AuraSystem.Grid.Index(cell.X, cell.Y);
		var old = (Main.dedServ, Main.netMode, Main.rand, Main.raining, Main.dayTime, AuraSystem.Grid.Aura[index],
			config.AllowWorldChanges, p.Center, p.statLife, p.team, p.cursorItemIconID, p.cursorItemIconText);
		var before = new TagCompound();
		garden.SaveWorldData(before);
		var point = new Point(x, y).ToWorldCoordinates();
		void Plant(int dx, int dy, ushort id, int stage = 0)
		{
			Tile t = Main.tile[x + dx, y + dy];
			t.HasTile = true;
			t.TileType = id;
			t.TileFrameX = (short)(stage * HerbTileBase.StageWidth);
		}
		void Clear()
		{
			garden.ClearWorld();
			for (int i = x - 4; i <= x + 4; i++)
				for (int j = y - 2; j <= y + 2; j++)
					Main.tile[i, j].ClearEverything();
		}
		int Stage(int dx) => HerbTileBase.Stage(Main.tile[x + dx, y]);
		PlantData Data(int dx, int dy = 0) => G.TryGet(x + dx, y + dy, out PlantData data) ? data : default;
		void Land(GlyphId a, GlyphId b = None, int dx = 0)
		{
			p.ClearBuff(BuffID.Featherfall); // The offline world has no global buff refresh hooks.
			var code = new SpellCode(new SpellChain(Bolt, a, b), 1, 0, true);
			var shot = new GlyphBoltProj();
			var projectile = new Projectile { owner = p.whoAmI, active = true };
			typeof(ModType<Projectile>).GetProperty("Entity").SetValue(shot, projectile);
			shot.SetDefaults();
			projectile.Center = point + new Vector2(dx * 16, 1);
			projectile.ai[0] = code.PackChain();
			projectile.ai[2] = code.PackMeta();
			shot.OnTileCollide(Vector2.UnitY * GlyphBoltProj.Speed);
		}

		try {
			Main.netMode = NetmodeID.SinglePlayer;
			Main.dedServ = true;
			Main.rand = new UnifiedRandom(181);
			p.Center = point;
			p.team = 0;
			p.statLife = p.statLifeMax2;
			Main.raining = true;
			Main.dayTime = false;
			var lily = new RainlilyTile();
			ushort rain = RegisterPlant(lily), fire = RegisterPlant(new EmberbloomTile());
			ushort mana = RegisterPlant(new ManaBloomTile()), fern = RegisterPlant(new FrostfernTile());
			seedTypes[H.Smokedew] = smokeSeed;
			Clear();
			Plant(0, 0, fire);
			Plant(2, 0, rain);
			Plant(-1, 0, mana);
			Plant(-2, 0, fern);
			config.AllowWorldChanges = false;
			AuraSystem.Grid.Aura[index] = 400;
			Land(Heal, Gust);
			check("关闭世界改动时花园不长，浮空仍给羽落", Stage(0) == 0 && Stage(2) == 0 && p.HasBuff(BuffID.Featherfall));
			config.AllowWorldChanges = true;
			AuraSystem.Grid.Aura[index] = 49;
			Land(Heal, Gust);
			check("灵气 49，雨夜也不能用治疗催花", Stage(0) == 0 && Stage(2) == 0 && Stage(-1) == 0 && Stage(-2) == 0);
			AuraSystem.Grid.Aura[index] = 50;
			Land(Heal, Gust);
			check("第一发让两种药草、余韵植物和产能花各长一阶，未开花不授粉",
				Enumerable.Range(-2, 5).Where(i => i != 1).All(i => Stage(i) == 1) && !Data(2).Pollinated);
			Land(Gust, Heal);
			PlantData child = Data(2);
			check("第二发逆序也先开花再授粉，花粉从落点到雨百合，只有雨百合结出烟露草种子",
				Stage(0) == 2 && Stage(2) == 2 && !Data(0).Pollinated && child.Seed.Species == H.Rainlily
				&& child.Pollen.Species == H.Smokedew && child.Pollen.Generation == 1 && !Data(-1).Pollinated && !Data(-2).Pollinated);
			Land(Heal, Gust);
			check("重复施放不重抽性状，成熟植株不再长", Data(2) == child && Stage(0) == 2 && Stage(2) == 2 && Stage(-1) == 2 && Stage(-2) == 2);
			GardenHover(p, lily, x + 2, y, smokeSeed, check);

			var save = new TagCompound();
			garden.SaveWorldData(save);
			garden.ClearWorld();
			garden.LoadWorldData(save);
			check("花粉和亲本跟世界一起保存", Data(2) == child);
			using var packet = new MemoryStream();
			var writer = new BinaryWriter(packet);
			var reader = new BinaryReader(packet);
			garden.NetSend(writer);
			G.WriteChange(writer, new Point16(x + 2, y), null, default);
			G.WriteChange(writer, new Point16(x + 2, y), child, new Point16(x, y));
			garden.ClearWorld();
			packet.Position = 0;
			garden.NetReceive(reader);
			bool joined = Data(2) == child;
			G.ReadChange(reader);
			bool removed = !Data(2).Pollinated;
			G.ReadChange(reader);
			check("进服、采收和结种三种包连读，收齐花粉来向且不串包", joined && removed && Data(2) == child && packet.Position == packet.Length);
			WithDrops(() => {
				var harvest = lily.GetItemDrops(x + 2, y).ToArray();
				check("收雨百合得到原草、原种和一颗烟露草种子，同时移除授粉记录", Drops(smokeSeed) == 1 && !Data(2).Pollinated
					&& harvest.Any(i => i.type == ModContent.ItemType<RainlilyHerb>()) && harvest.Any(i => i.type == ModContent.ItemType<RainlilySeeds>()));
			});

			Clear();
			Plant(-2, 1, rain, 2);
			Plant(-1, 0, fire, 2);
			Plant(0, 0, rain, 2);
			Plant(1, 0, rain, 2);
			Plant(2, 0, rain, 2);
			Plant(-1, 2, rain, 2);
			Plant(-2, 0, rain, 1);
			Plant(-2, -1, rain, 2);
			G.NaturalPollination(x, y, H.Rainlily);
			bool ordinary = Data(0).Pollen.Species == H.Rainlily;
			Land(Gust, dx: -1);
			check("浮空单独指定夜焰花，多株接粉，替换普通杂交，横 3 格或高 2 格够不到，未成熟的不长",
				ordinary && Data(0).Pollen.Species == H.Smokedew && Data(1).Pollen.Species == H.Smokedew && Data(-2, 1).Pollen.Species == H.Smokedew
				&& !Data(2).Pollinated && !Data(-1, 2).Pollinated && !Data(-2).Pollinated && Stage(-2) == 1);

			Clear();
			Plant(0, 0, rain);
			Plant(1, 0, fire);
			var mom = new SeedData(H.Rainlily, 1 << HerbTraits.Bountiful, 3);
			var dad = new SeedData(H.Emberbloom, 1 << HerbTraits.Bountiful, 5);
			G.RequestPlant(x, y, mom);
			G.RequestPlant(x + 1, y, dad);
			void Receive(GlyphWorldUse action)
			{
				using var data = new MemoryStream();
				var w = new BinaryWriter(data);
				w.Write((byte)action);
				w.Write((short)(x + 1));
				w.Write((short)y);
				w.Write((byte)2);
				w.Write((byte)1);
				data.Position = 0;
				GlyphWorldNet.Handle(new BinaryReader(data), p.whoAmI);
			}
			Receive(GlyphWorldUse.Grow);
			Receive(GlyphWorldUse.GrowAndPollinate);
			PlantData bred = Data(0);
			check("同刻收到两发都结算，特殊种子沿用双亲性状和最大代数", bred.Seed.Equals(mom) && Data(1).Seed.Equals(dad)
				&& bred.Pollen.Species == H.Smokedew && bred.Pollen.HasTrait(HerbTraits.Bountiful) && bred.Pollen.Generation == 6);
			G.NaturalPollination(x + 1, y, H.Emberbloom);
			check("自然授粉仍可让供粉株自己结种，特殊配方不分方向", Data(1).Pollen.Species == H.Smokedew &&
				H.Cross(H.Vineheart, H.Gloommoss) == H.Witherbloom && H.Cross(H.Redvein, H.Vineheart) == H.Witherbloom &&
				H.Cross(H.Haloorchid, H.Windbell) == H.Dawnstar && H.Cross(H.Windbell, H.Haloorchid) == H.Dawnstar);
			Clear();
			var smoke = BiomeHerbs.Get("Smokedew");
			var seeds = new BiomeHerbSeeds(smoke) { Data = bred.Pollen };
			var packed = new TagCompound();
			seeds.SaveData(packed);
			var replanted = new BiomeHerbSeeds(smoke);
			replanted.LoadData(packed);
			var item = new Item(smokeSeed);
			typeof(Item).GetProperty("ModItem").SetValue(item, replanted);
			var herb = new BiomeHerbTile(smoke);
			Plant(0, 0, RegisterPlant(herb));
			herb.PlaceInWorld(x, y, item);
			Land(Heal);
			Land(Heal);
			check("烟露草种子读档后能种回花园，治疗催开不丢性状和代数", Stage(0) == 2 && Data(0).Seed.Equals(bred.Pollen) && !Data(0).Pollinated);
			var red = Enumerable.Range(0, 64).Select(_ => WildHerbGlobalTile.WildParent(TileID.CrimsonGrass, y).Species).Distinct().Order().ToArray();
			check("猩红草两种野生亲本都能出，腐化草和猩红丛林草保持各自种类", red.SequenceEqual(new[] { H.Gloommoss, H.Redvein })
				&& WildHerbGlobalTile.WildParent(TileID.CorruptGrass, y).Species == H.Gloommoss
				&& WildHerbGlobalTile.WildParent(TileID.CrimsonJungleGrass, y).Species == H.Redvein);
		}
		finally {
			Clear();
			garden.LoadWorldData(before);
			seedTypes.Remove(H.Smokedew);
			while (tiles.Count > first)
				tiles.RemoveAt(tiles.Count - 1);
			next.SetValue(null, TileID.Count + first);
			p.ClearBuff(BuffID.Featherfall);
			(Main.dedServ, Main.netMode, Main.rand, Main.raining, Main.dayTime, AuraSystem.Grid.Aura[index],
				config.AllowWorldChanges, p.Center, p.statLife, p.team, p.cursorItemIconID, p.cursorItemIconText) = old;
		}
	}

	private static void GardenHover(Player p, RainlilyTile lily, int x, int y, int seed, Action<string, bool> check)
	{
		const string key = "Mods.ArcaneResonance.Garden.HarvestSeed";
		const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
		var texts = (Dictionary<string, LocalizedText>)typeof(LanguageManager).GetField("_localizedTexts", flags).GetValue(LanguageManager.Instance);
		var names = typeof(Lang).GetField("_itemNameCache", BindingFlags.Static | BindingFlags.NonPublic);
		var cache = (LocalizedText[])names.GetValue(null);
		LocalizedText Text(string k, string value) =>
			(LocalizedText)Activator.CreateInstance(typeof(LocalizedText), flags, null, new object[] { k, value }, null);
		try {
			var local = new LocalizedText[ItemID.Count];
			names.SetValue(null, local);
			foreach (string lang in new[] { "zh-Hans", "en-US" }) {
				CrystalRegression.LoadLanguage(lang);
				string root = Path.Combine(AppContext.BaseDirectory, "../../../../../Localization");
				var garden = Hjson.HjsonValue.Load(Path.Combine(root, lang + "_Mods.ArcaneResonance.Garden.hjson"));
				var file = Hjson.HjsonValue.Load(Path.Combine(root, lang, "Mods.ArcaneResonance.hjson"));
				local[seed] = Text("SmokedewSeeds", (string)file["Items"]["SmokedewSeeds"]["DisplayName"]);
				texts[key] = Text(key, (string)garden["HarvestSeed"]);
				lily.MouseOverFar(x, y);
				check(lang + " 采收前看见多出的种子名称和图标", p.cursorItemIconID == seed
					&& p.cursorItemIconText.Contains(local[seed].Value) && !p.cursorItemIconText.Contains("Mods."));
			}
		}
		finally {
			names.SetValue(null, cache);
			texts.Remove(key);
		}
	}
}
