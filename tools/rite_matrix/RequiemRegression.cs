using System;
using System.IO;
using System.Linq;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Content.Codex;
using ArcaneResonance.Content.Ritual;
using ArcaneResonance.Content.Ritual.Arcana.Cultist;
using ArcaneResonance.Content.Ritual.Arcana.Requiem;
using ArcaneResonance.Content.Ritual.Arcana.VeinChain;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using A = ArcaneResonance.Common.Aspects.AspectRegistry;

internal static partial class FirstStepsRegression
{
	private static void RequiemDiagram(Player p, Action<string, bool> check)
	{
		var state = (Main.time, Main.dayTime, Main.dungeonX, Main.dungeonY, Main.netMode, p.inventory);
		var save = new TagCompound();
		p.Arcane().SaveData(save);
		var colors = new ushort[] { TileID.BlueDungeonBrick, TileID.GreenDungeonBrick, TileID.PinkDungeonBrick,
			TileID.CrackedBlueDungeonBrick, TileID.CrackedGreenDungeonBrick, TileID.CrackedPinkDungeonBrick };
		void Bricks(int count)
		{
			for (int i = 0; i < 60; i++) {
				Tile t = Main.tile[Left - 40 + i, Top - 30];
				t.ClearEverything();
				if (i < count)
					t.ResetToType(colors[i % colors.Length]);
			}
		}
		bool Dusk(bool day, int time)
		{
			(Main.dayTime, Main.time) = (day, time);
			return RequiemRite.IsDusk();
		}
		try {
			var rite = new RequiemRite();
			typeof(ModType).GetProperty("Mod").SetValue(rite, ModContent.GetInstance<global::ArcaneResonance.ArcaneResonance>());
			rite.OnModLoad();
			var recipe = RiteRecipes.Get(RiteKind.Requiem);
			p.Arcane().Initialize();
			p.Arcane().Unlock(R4aResearchIds.DiagramSeal);
			p.Arcane().Unlock(R4aResearchIds.ArcanumRequiem);
			p.inventory = Enumerable.Range(0, p.inventory.Length).Select(i => new Item()).ToArray();
			p.inventory[0] = new Item(ItemID.Bone, 50);
			p.inventory[1] = new Item(ItemID.HealingPotion, 3);

			check("安魂钟从 18:00 到 21:00 前可起阵", !Dusk(true, 48599) && Dusk(true, 48600) &&
				Dusk(true, 53999) && Dusk(false, 0) && Dusk(false, 5399) && !Dusk(false, 5400));
			Dusk(true, 48600);
			var te = LayOut("arcana.skeletron", 16, check);
			te.Core = new CrystalData(A.Life, A.Water, 60, 2);
			var candles = CodexRiteDiagram.Arrange(recipe).Where(piece => piece.Link == "rite.candle").ToArray();
			check("四支烛台都可点回稳定烛台页，物品和实际图块相同", candles.Length == 4 &&
				candles.All(t => t.Tile == ModContent.TileType<RiteCandleTile>() && t.Item == ModContent.ItemType<RiteCandleItem>() &&
					t.Width == 1 && t.Height == 1));
			Bricks(59);
			(Main.dungeonX, Main.dungeonY) = (Left, Top);
			check("入口旁只有 59 块砖也只能做残印", Inspect(te, p) is { SiteOk: false, Residual: true });
			Main.tile[Left + 42, Top + 30].ResetToType(TileID.BlueDungeonBrick);
			Main.tile[Left + 41, Top + 31].ResetToType(TileID.PinkDungeonBrick);
			check("阵心右缘外和最下面再远一格的地牢砖不计入", !TrueNameSongRite.OnDungeon(Left, Top));
			Main.tile[Left + 41, Top + 30].ResetToType(TileID.CrackedGreenDungeonBrick);
			(Main.dungeonX, Main.dungeonY) = (0, 0);
			Main.netMode = NetmodeID.MultiplayerClient;
			var local = Inspect(te, p);
			var bill = new RiteBill(recipe.Offerings());
			var plan = new RitePlan(te, local, bill);
			check("照安魂钟图摆阵，六种地牢砖含右下角共 60 块，客户端可以预览正印",
				local is { Block: RiteBlock.None, Residual: false, Unmirrored: 0, Candles: 4, LeftPedestals: 2, RightPedestals: 2, Chalk: 6 }
				&& local.Recipe.Kind == RiteKind.Requiem && recipe.DurationTicks == 2400 && bill.CanPay(p));
			Main.netMode = NetmodeID.Server;
			(Main.dungeonX, Main.dungeonY) = (Left, Top);
			var server = Inspect(te, p, RiteKind.Requiem);
			check("双方地牢入口坐标不同，安魂钟地利和账单仍一致", server.Block == RiteBlock.None && !server.Residual
				&& new RitePlan(te, server, bill).Matches(plan.Stamp));
			var candle = server.Parts[RitePartKind.Candle].First();
			Main.tile[candle.X, candle.Y].ClearEverything();
			var missing = Inspect(te, p, RiteKind.Requiem);
			check("临起阵取走一支烛台，旧预览失效，不能按正印确认", missing.Candles == 3 && missing.Residual &&
				missing.Block == RiteBlock.None && !new RitePlan(te, missing, bill).Matches(plan.Stamp));
			Main.tile[Left - 9, Top + 1].ResetToType((ushort)ModContent.TileType<RiteCandleTile>());
			var asym = Inspect(te, p, RiteKind.Requiem);
			check("四支烛台只有一对镜像也只能做残印", asym.Candles == 4 && asym.Unmirrored == 2 && !asym.SiteOk && asym.Residual);
			Main.tile[Left + 10, Top + 1].ResetToType((ushort)ModContent.TileType<RiteCandleTile>());
			var repaired = Inspect(te, p, RiteKind.Requiem);
			check("补足第二对，散放的第五支仍计入失衡但不阻止做正印", repaired.Candles == 5 && repaired.Unmirrored == 1 && !repaired.Residual);
			foreach (string lang in new[] { "zh-Hans", "en-US" }) {
				string folder = Path.Combine(AppContext.BaseDirectory, "../../../../../Localization");
				string How(string suffix, string entry) => (string)Hjson.HjsonValue.Load(Path.Combine(folder,
					lang + "_Mods.ArcaneResonance.Codex" + suffix + ".hjson"))["Entries"]["arcana"][entry]["How"];
				string bell = How("", "skeletron");
				string song = How(".M4ArcanaCultist", "cultist");
				check(lang + " 安魂钟和真名点唱都说明同一个地牢范围", new[] { bell, song }.All(t =>
					t.Contains("82×61") && t.Contains(TrueNameSongRite.BricksNeeded.ToString())) && bell.Contains("40") && bell.Contains("2"));
			}
		}
		finally {
			ClearSite();
			Bricks(0);
			Main.tile[Left + 42, Top + 30].ClearEverything();
			Main.tile[Left + 41, Top + 31].ClearEverything();
			Main.tile[Left + 41, Top + 30].ClearEverything();
			(Main.time, Main.dayTime, Main.dungeonX, Main.dungeonY, Main.netMode, p.inventory) = state;
			p.Arcane().Initialize();
			p.Arcane().LoadData(save);
		}
	}
}
