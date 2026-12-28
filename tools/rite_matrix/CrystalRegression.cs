using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Aura;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Ritual;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using A = ArcaneResonance.Common.Aspects.AspectRegistry;

internal static class CrystalRegression
{
	private const int X = 64, Y = 128;
	private static readonly Point Here = new(X, Y);
	private static readonly Point Cell = AuraGrid.CellOfTile(X, Y);
	private static int Index => AuraSystem.Grid.Index(Cell.X, Cell.Y);

	private static void Block(int x, int y, ushort type)
	{
		Tile tile = Main.tile[x, y];
		tile.HasTile = true;
		tile.TileType = type;
	}

	private static void Ground(ushort type) => Block(X, Y + 1, type);

	private static void Liquid(int kind, int dx = 2)
	{
		Tile tile = Main.tile[X + dx, Y];
		tile.LiquidAmount = (byte)(kind < 0 ? 0 : 255);
		tile.LiquidType = Math.Max(0, kind);
	}

	private static CrystalReading Read(int aura)
	{
		AuraSystem.Grid.Aura[Index] = (ushort)aura;
		return CrystalGrowth.Read(X, Y, aura);
	}

	private static void Seconds(CrystalTE te, int count)
	{
		for (int t = 0; t < count * 60; t++)
			te.Update();
	}

	internal static void Run(Action<string, bool> check)
	{
		// Use the real Tilemap, aura grid, node/tower tables, CrystalTE.Update and network serializer.
		Main.netMode = NetmodeID.SinglePlayer;
		Main.maxTilesX = 256;
		Main.maxTilesY = 512;
		Main.worldSurface = 100;
		Main.tileSolid[TileID.Stone] = Main.tileSolid[TileID.Glass] = true;
		var grid = AuraGrid.ForWorldSize(Main.maxTilesX, Main.maxTilesY);
		typeof(AuraSystem).GetProperty("Grid").SetValue(null, grid);

		Ground(TileID.Stone);
		check("只对实心地面上的空格试种，拒绝越界", CrystalLens.SeedSite(X, Y) && !CrystalLens.SeedSite(X, Y - 1) &&
			!CrystalLens.SeedSite(X, Y + 1) && !CrystalLens.SeedSite(-1, Y));
		Liquid(LiquidID.Water, 0);
		check("不把浸水空格当作干地", !CrystalLens.SeedSite(X, Y));
		Liquid(-1, 0);
		check("同源魔素合并", Read(200) == new CrystalReading(CrystalSource.Soil, A.Earth, A.None));
		grid.Tendency[Index] = A.Air;
		check("当地倾向先于土壤", Read(200) == new CrystalReading(CrystalSource.Tendency, A.Air, A.Earth));

		Liquid(LiquidID.Lava);
		CrystalReading fire = Read(399);
		check("灵气 399 和 400 分别长火土、火律", fire == new CrystalReading(CrystalSource.Lava, A.Fire, A.Earth) &&
			Read(400) == new CrystalReading(CrystalSource.Lava, A.Fire, A.Order));
		Ground(TileID.Glass);
		check("灵气 399，按提示改种玻璃确实得火律，结果已对就不再提示",
			fire.SuggestedBase(399) == TileID.Glass && Read(399).Secondary == A.Order && Read(399).SuggestedBase(399) == null);
		Liquid(LiquidID.Water);
		var water = Read(300);
		Ground(TileID.Stone);
		check("水边改种石块得水土，浓灵气时不会误荐石块", water.SuggestedBase(300) == TileID.Stone &&
			Read(300) == new CrystalReading(CrystalSource.Water, A.Water, A.Earth) && water.SuggestedBase(400) == null);
		Liquid(LiquidID.Honey, -4);
		check("多种液体按原顺序取第一格，含第四格", Read(400).Source == CrystalSource.Honey);
		Liquid(-1, -4);
		Liquid(LiquidID.Shimmer);
		check("微光按水计算但标明实际来源", Read(300) == new CrystalReading(CrystalSource.Shimmer, A.Water, A.Earth));

		Liquid(LiquidID.Lava);
		AuraNodes.Nodes.Add(new AuraNode { X = X + 1, Y = Y, Aspect = A.Air });
		check("节点先于岩浆", Read(400) == new CrystalReading(CrystalSource.Node, A.Air, A.Order));
		TuningTowers.Set(new() { new TowerInfo(Here - TuningTowers.CenterOffset, A.Water) }, new());
		check("塔先于节点", Read(400) == new CrystalReading(CrystalSource.Tower, A.Water, A.Order));
		SpecialGround(check);
		TuningTowers.Clear();
		AuraNodes.Nodes.Clear();
		grid.Tendency[Index] = A.None;
		Ground(TileID.Stone);
		Growth(check);
		Hover(check);
	}

	private static void SpecialGround(Action<string, bool> check)
	{
		Ground(TileID.SnowBlock);
		Main.hardMode = false;
		check("困难模式前冰雪仍按普通地块算", Read(400).Source == CrystalSource.Tower);
		Main.hardMode = true;
		var frost = Read(400);
		check("困难模式霜晶盖过附近的塔，只有一个魔素",
			frost.Source == CrystalSource.Frost && A.Get(frost.Primary).Name == "Frost" && frost.Secondary == A.None);
		Ground(TileID.Ash);
		Main.maxTilesY = Y + 200;
		check("地狱熔晶有节点仍须 600 灵气才带律", Read(599).Source == CrystalSource.Magma &&
			Read(599).Secondary == A.None && Read(600).Secondary == A.Order);
		Main.maxTilesY = 512;
		Dissonance.RegisterDiscordTile(TileID.Obsidian);
		Ground(TileID.Obsidian);
		check("不谐地优先", Read(600) == new CrystalReading(CrystalSource.Discord, A.Chaos, A.Void));
		Ground(TileID.Mud);
		Block(X + 6, Y, TileID.Ebonstone);
		Signatures.Register(NPCID.Plantera, new Signature(new[] { A.Life, A.Fire }, RiteForm.Domain, 0, 0, null, new[] { A.Fire, A.Void }));
		var dark = Read(400);
		check("枯荣晶跟随本世界的签名，未查明时只给生，问号与图标都不泄露第二项",
			dark.Source == CrystalSource.Withering && dark.Secondary == A.Fire && dark.Hidden(false) &&
			dark.Preview(false).AspectA == A.Life && dark.Preview(false).AspectB == A.None && dark.Preview(true).Has(A.Fire));
	}

	private static void Growth(Action<string, bool> check)
	{
		var te = new CrystalTE { Position = new Point16(X, Y) };
		Read(49);
		Seconds(te, 10);
		check("灵气 49 停长且不显示倒计时，50 恢复", te.Progress == 0 &&
			CrystalGrowth.SecondsLeft(0, 49) == null && CrystalGrowth.SecondsLeft(0, 50) == 1200);
		var site = Read(399);
		int seconds = CrystalGrowth.SecondsLeft(0, 399).Value;
		Seconds(te, seconds - 1);
		check("低灵气升阶时间向上取整，最后一秒仍是幼苗", seconds == 154 && te.Tier == 1 &&
			CrystalGrowth.SecondsLeft(te.Progress, 399) == 1);
		Seconds(te, 1);
		check("真实升阶与试种一致，品质取实际灵气", te.Tier == 2 && te.Progress == 0 &&
			te.Data == new CrystalData(site.Primary, site.Secondary, 39, 2));

		Liquid(LiquidID.Water);
		Read(601);
		Seconds(te, 50);
		using var packet = new MemoryStream();
		te.NetSend(new BinaryWriter(packet));
		packet.Position = 0;
		var copy = new CrystalTE();
		copy.NetReceive(new BinaryReader(packet));
		check("同步得到二阶、50% 和可采的火土晶", copy.Tier == 2 && copy.Data == te.Data &&
			copy.LastSync.HasValue && copy.Progress == 3000 && CrystalGrowth.SecondsLeft(copy.Progress, 601) == 50);

		uint received = copy.LastSync.Value;
		check("联机进度同步有宽限，三秒未更新就停止报数", !CrystalLens.Fresh(te, received) &&
			CrystalLens.Fresh(copy, received + 179) && !CrystalLens.Fresh(copy, received + 180));
		foreach (string lang in new[] { "zh-Hans", "en-US" }) {
			LoadLanguage(lang);
			CardText(lang, check);
			var view = CrystalCard.Read(null, Here, copy, true);
			check(lang + " 同屏区分现在采和下一阶，读目标格灵气，文案完整",
				view.Rows[0].gems == copy.Data && view.Rows[1].gems.Has(A.Water) && view.Rows[1].gems.Has(A.Order) &&
				view.Rows.Last().text.Contains("601") && view.Rows.Last().text.Contains("0:50") &&
				view.Rows.Last().text.Contains("50%") && view.Rows.All(r => !r.text.Contains("Mods.") && !r.text.Contains("{")));
			view = CrystalCard.Read(null, Here, copy, false);
			check(lang + " 过期进度不伪装成当前读数", view.Progress == null && !view.Rows.Last().text.Contains("%") &&
				!view.Rows.Last().text.Contains("0:50"));
		}
		Seconds(te, 50);
		Read(200);
		Seconds(te, 350);
		check("三阶按新环境重算，品质取两次均值，成熟后不再预测",
			te.Data == new CrystalData(A.Water, A.Order, 50, 3) && te.Progress == 0 &&
			CrystalCard.Read(null, Here, te, true).Rows.Count == 2);
	}

	private static void CardText(string lang, Action<string, bool> check)
	{
		CrystalCard Preview(int aura)
		{
			Read(aura);
			return CrystalCard.Read(null, Here, null, true);
		}
		Liquid(LiquidID.Lava);
		var card = Preview(399);
		bool zh = lang == "zh-Hans";
		check(lang + " 试种展示时间与改种玻璃的真实结果", card.Rows.Count == 4 &&
			card.Rows[2].text.Contains("2:34") && card.Rows[3].text.Contains(zh ? "玻璃" : "glass") &&
			card.Rows[3].gems.Has(A.Order) && card.Rows[3].gems.Has(A.Fire));
		check(lang + " 灵枯时只解释停长，不显示倒计时或改种建议", Preview(49).Rows.Count == 3 &&
			Preview(49).Rows[2].text.Contains(zh ? "暂停生长" : "stops"));
		Ground(TileID.Mud);
		card = Preview(399);
		check(lang + " 未知的随机项在真实卡片中只有问号", card.Rows[0].text.Contains("·?") &&
			!card.Rows[0].gems.Has(A.Fire) && card.Rows[0].gems.Has(A.Life) && card.Rows.Count == 3);
		Ground(TileID.Stone);
		Liquid(LiquidID.Water);
		Read(601);
	}

	private static void Hover(Action<string, bool> check)
	{
		var player = new Player { active = true, Center = Here.ToWorldCoordinates() };
		check("联机只接受附近活跃玩家，拒绝远端和越界",
			CrystalLens.InRange(player, X, Y) && !CrystalLens.InRange(player, X + 33, Y) && !CrystalLens.InRange(player, -1, Y));
		player.dead = true;
		check("死亡时不发回晶簇", !CrystalLens.InRange(player, X, Y));
		check("高刷、重复悬停和时钟回绕仍限制频率", CrystalLens.CanRequest(0, null) &&
			!CrystalLens.CanRequest(29, 0) && CrystalLens.CanRequest(30, 0) && !CrystalLens.CanRequest(3, uint.MaxValue - 3));

		var lens = new CrystalLens();
		var plant = new CrystalTE { Position = new Point16(X, Y) };
		TileEntity.ByPosition[plant.Position] = plant;
		Main.player[0] = new Player { active = true, Center = Here.ToWorldCoordinates() };
		Main.player[1] = new Player { active = true, Center = Here.ToWorldCoordinates() };
		check("请求只读目标晶簇，过滤未知玩家和空地，各人独立限频",
			lens.Requested(-1, X, Y, 0) == null && lens.Requested(Main.maxPlayers, X, Y, 0) == null &&
			lens.Requested(0, X + 1, Y, 0) == null && lens.Requested(0, X, Y, 0) == plant &&
			lens.Requested(0, X, Y, 29) == null && lens.Requested(1, X, Y, 29) == plant);
		TileEntity.ByPosition.Remove(plant.Position);
		check("采收后不再返回旧晶簇", lens.Requested(0, X, Y, 30) == null);
		var second = new CrystalTE { Position = plant.Position };
		TileEntity.ByPosition[second.Position] = second;
		lens.OnWorldUnload();
		check("换世界不沿用旧限频或同坐标旧实体", lens.Requested(0, X, Y, 1) == second);
		TileEntity.ByPosition.Remove(second.Position);

		int count = 0, bad = 0;
		foreach (int w in new[] { 640, 768, 1024, 1280, 1920 })
			foreach (int h in new[] { 360, 480, 720, 1080 })
				foreach (int x in new[] { 0, w / 2, w - 1 })
					foreach (int y in new[] { 0, h / 2, h - 1 }) {
						Point mouse = new(x, y);
						Rectangle box = CrystalCard.Place(mouse, w, h, 352, 140);
						if (!new Rectangle(0, 0, w, h).Contains(box) || box.Contains(mouse))
							bad++;
						count++;
					}
		check($"{count} 种光标及缩放后尺寸，卡片留在屏内且避让指针", bad == 0);
	}

	internal static void LoadLanguage(string lang, bool sigils = false)
	{
		// Load actual mod strings instead of duplicating them in the fixture.
		string path = Path.Combine(AppContext.BaseDirectory, "../../../../../Localization", lang, "Mods.ArcaneResonance.hjson");
		var file = Hjson.HjsonValue.Load(path);
		LocalizedText Text(string key, string value) => (LocalizedText)Activator.CreateInstance(typeof(LocalizedText),
			BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public, null, new object[] { key, value }, null);
		foreach (AspectDef a in A.All) {
			string key = a.Name + ".DisplayName";
			typeof(AspectDef).GetProperty("DisplayName").SetValue(a, Text(key, (string)file["Aspects"][key]));
		}
		var table = (Dictionary<string, LocalizedText>)typeof(LanguageManager)
			.GetField("_localizedTexts", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(LanguageManager.Instance);
		void Add(Hjson.JsonObject obj, string root)
		{
			foreach (var kv in obj)
				if (kv.Value is Hjson.JsonObject group)
					Add(group, root + kv.Key + ".");
				else
					table[root + kv.Key] = Text(root + kv.Key, (string)kv.Value);
		}
		Add((Hjson.JsonObject)file["Glyphs"]["Assembly"], "Mods.ArcaneResonance.Glyphs.Assembly.");
		if (sigils) {
			Add((Hjson.JsonObject)file["Ritual"]["Rite"], "Mods.ArcaneResonance.Ritual.Rite.");
			var codex = Hjson.HjsonValue.Load(Path.Combine(AppContext.BaseDirectory, "../../../../../Localization", lang + "_Mods.ArcaneResonance.Codex.hjson"));
			Add((Hjson.JsonObject)codex["UI"], "Mods.ArcaneResonance.Codex.UI.");
			// Vanilla's name tables are populated by the game client, absent in the matrix.
			void Names(string key, int count, params int[] ids)
			{
				var field = typeof(Lang).GetField(key, BindingFlags.Static | BindingFlags.NonPublic);
				var names = (LocalizedText[])field.GetValue(null);
				if (names == null)
					field.SetValue(null, names = new LocalizedText[count]);
				foreach (int id in ids)
					names[id] ??= Text(key + id, key + id);
			}
			Names("_npcNameCache", NPCID.Count, NPCID.EyeofCthulhu, NPCID.KingSlime);
			Names("_itemNameCache", ItemID.Count, ItemID.MudBlock, ItemID.Gel, ItemID.IronskinPotion, ItemID.Glass, ItemID.Amethyst, ItemID.GillsPotion);
		}
		foreach (string section in new[] { "Lens", "Crucible", "Herb" })
			Add((Hjson.JsonObject)file["Alchemy"][section], "Mods.ArcaneResonance.Alchemy." + section + ".");
	}
}
