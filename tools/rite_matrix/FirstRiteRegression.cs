using System;
using System.Linq;
using System.Reflection;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Aura;
using ArcaneResonance.Common.Configs;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Codex;
using ArcaneResonance.Content.Research;
using ArcaneResonance.Content.Ritual;
using ArcaneResonance.Content.Ritual.Arcana.FalseSun;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

internal static partial class FirstStepsRegression
{
	private sealed class TestMod : global::ArcaneResonance.ArcaneResonance
	{
		public override string Name => "ArcaneResonance";
	}

	// Open a temporary tML recipe-registration window so this runs the actual AddRecipes and Conditions.
	private static Recipe[] StarterRecipes(params ModItem[] items)
	{
		const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
		var setup = typeof(RecipeLoader).GetField("setupRecipes", flags);
		var owner = typeof(RecipeLoader).GetProperty("CurrentMod", flags);
		var first = typeof(RecipeLoader).GetField("FirstRecipeForItem", flags);
		var old = (setup.GetValue(null), owner.GetValue(null), first.GetValue(null), Main.recipe, Recipe.numRecipes);
		try {
			setup.SetValue(null, true);
			owner.SetValue(null, ModContent.GetInstance<global::ArcaneResonance.ArcaneResonance>());
			first.SetValue(null, new Recipe[ItemID.Count]);
			Main.recipe = new Recipe[Recipe.maxRecipes];
			Recipe.numRecipes = 0;
			foreach (ModItem item in items)
				item.AddRecipes();
			return Main.recipe.Take(Recipe.numRecipes).ToArray();
		}
		finally {
			setup.SetValue(null, old.Item1);
			owner.SetValue(null, old.Item2);
			first.SetValue(null, old.Item3);
			Main.recipe = old.recipe;
			Recipe.numRecipes = old.numRecipes;
		}
	}

	private static void FirstRite(Player p, Action<string, bool> check)
	{
		NPC.downedBoss1 = false;
		var ap = p.Arcane();
		var cp = p.GetModPlayer<CodexPlayer>();
		ap.Initialize();
		p.Research().Initialize();
		cp.Initialize();
		var recipes = StarterRecipes(ModContent.GetInstance<ChalkItem>(), ModContent.GetInstance<RiteCoreItem>(),
			ModContent.GetInstance<RainBasinItem>());
		Recipe Get<T>() where T : ModItem => recipes.Single(r => r.createItem.type == ModContent.ItemType<T>());
		bool Unlocked<T>() where T : ModItem => Get<T>().Conditions.All(c => c.IsMet());
		check("未读笔记只能做粉笔，不能提前做阵心或雨盆", Unlocked<ChalkItem>() && !Unlocked<RiteCoreItem>() && !Unlocked<RainBasinItem>());
		var note = ResearchData.Notes[ResearchData.NoteIndex(ResearchIds.NoteRain)];
		RecordScans(p, "Liquid/Water", ResearchData.Liquids[LiquidID.Water], 2);
		RecordScans(p, "Sky/Day", ResearchData.Sky.Single(s => s.name == "Day").points, 3);
		RecordScans(p, ScanTargets.TileKey(TileID.Sand), ResearchData.Tiles[TileID.Sand], 1);
		check("初次照水两次、晴空三次、沙一次，正好够辅助祈雨", ap.AspectPoints[AspectRegistry.Water] == 4
			&& ap.AspectPoints[AspectRegistry.Air] == 4 && note.RequirementsMet(ap)
			&& ResearchTableNet.TryLearn(ap, note, HexBoard.Cost(note, HexBoard.NewBoard(), true), out _));
		check("只学祈雨即能做阵心、粉笔和雨盆，不获赠其他法阵图", Unlocked<RiteCoreItem>() && Unlocked<ChalkItem>()
			&& Unlocked<RainBasinItem>() && !ap.IsUnlocked(ResearchIds.DiagramMirror) && !ap.IsUnlocked(ResearchIds.DiagramDomain));
		check("合成站和产量与入门摆法一致", Get<RiteCoreItem>().requiredTile.Single() == TileID.Anvils
			&& Get<ChalkItem>().requiredTile.Single() == TileID.WorkBenches && Get<ChalkItem>().createItem.stack == 10
			&& Get<RainBasinItem>().requiredTile.Single() == TileID.WorkBenches && Get<RainBasinItem>().createItem.stack == 1);
		var total = new RiteBill(recipes.SelectMany(r => r.requiredItem.Select(i =>
			(i.type, i.stack * (r == Get<RainBasinItem>() ? 2 : 1)))).Concat(RiteRecipes.Get(RiteKind.Rain).Offerings()));
		check("从零摆一次祈雨，雨盆用两瓶，祭品另留五瓶", total.Items.Count == 5 && total.Items.Contains((ItemID.StoneBlock, 31))
			&& total.Items.Contains((ItemID.FallenStar, 2)) && total.Items.Contains((ItemID.Gel, 1))
			&& total.Items.Contains((ItemID.BottledWater, 7)) && total.Items.Contains((ItemID.Waterleaf, 2)));
		cp.Refresh();
		check("查粉笔、阵心和雨盆能直接找到各自做法", cp.IsOpen("rite.core") && cp.IsOpen("rite.rain")
			&& CodexRegistry.ForItem(ModContent.ItemType<ChalkItem>())?.Id == "rite.chalk"
			&& CodexRegistry.ForTile(ModContent.TileType<RiteCoreTile>())?.Id == "rite.core"
			&& CodexRegistry.ForItem(ModContent.ItemType<RainBasinItem>())?.Id == "rite.rain"
			&& CodexRegistry.ForTile(ModContent.TileType<RainBasinTile>())?.Id == "rite.rain");
		p.inventory[1] = Get<ChalkItem>().createItem;
		cp.Refresh();
		check("拿到粉笔后继续指向阵心", Next(p, "guide.route_rite", "s2"));
		p.inventory[2] = Get<RiteCoreItem>().createItem;
		cp.Refresh();
		check("做好阵心后从首页翻到祈雨摆法", Next(p, "guide.route_rite", "rain")
			&& CodexRegistry.Get("guide.route_rite").Steps.Single(s => s.Id == "rain").Link == "rite.rain");
		p.inventory[1] = new Item();
		p.inventory[2] = new Item();
		var config = ArcaneServerConfig.Instance;
		var world = (Main.dayTime, Main.raining, Main.rainTime, Main.maxRaining, Main.worldSurface, config.AllowWorldChanges, config.WeatherRituals);
		var weather = new RainRiteSystem();
		var savedWeather = new TagCompound();
		weather.SaveWorldData(savedWeather);
		try {
			weather.ClearWorld();
			Main.dayTime = Main.raining = false;
			RainTransaction(p, check);
			// False Sun uses the same pedestals and accepts the very crystal the beginner page suggests.
			var sun = new FalseSunRite();
			typeof(ModType).GetProperty("Mod").SetValue(sun, ModContent.GetInstance<global::ArcaneResonance.ArcaneResonance>());
			sun.OnModLoad();
			foreach (var (id, page, kind, length) in new[] {
				(ResearchIds.NoteMountain, "arcana.slime", RiteKind.MountainSeal, 12),
				(ResearchIds.NoteMirror, "arcana.eye", RiteKind.MirrorVeil, 10)
			}) {
				ap.Initialize();
				foreach (string unlock in ResearchData.Notes[ResearchData.NoteIndex(id)].Unlocks)
					ap.Unlock(unlock);
				check(id + " 仍能单独制作阵心，不解锁雨盆", Unlocked<RiteCoreItem>() && !Unlocked<RainBasinItem>());
				Main.raining = kind == RiteKind.MountainSeal;
				var te = LayOut(page, length, check);
				te.Core = kind == RiteKind.MountainSeal
					? new CrystalData(AspectRegistry.Water, AspectRegistry.Earth, 30, 2)
					: new CrystalData(AspectRegistry.Fire, AspectRegistry.Order, 30, 2);
				var preview = Inspect(te, p);
				if (kind == RiteKind.MirrorVeil) {
					check("空背包查祭品时，火律晶不会把只学镜的人引去未学的伪日轮", FalseSunRite.CoreOk(te.Core)
						&& preview.Recipe?.Kind == kind && preview.Block == RiteBlock.None);
					check("指定未学的伪日轮仍拒绝开阵", Inspect(te, p, RiteKind.FalseSun).Block == RiteBlock.NotResearched);
					p.inventory[1] = new Item(FalseSunRite.Bar, 5);
					p.inventory[2] = new Item(ItemID.Fireblossom, 3);
					p.inventory[3] = new Item(ModContent.ItemType<ArcaneResonance.Content.Alchemy.FireOrderDraught>());
					check("只备齐伪日轮时仍明确告知缺研究", Inspect(te, p).Recipe?.Kind == RiteKind.FalseSun
						&& Inspect(te, p).Block == RiteBlock.NotResearched);
					p.inventory[4] = new Item(ItemID.Glass, 20);
					p.inventory[5] = new Item(ItemID.Amethyst, 3);
					var both = Inspect(te, p);
					var cycle = RiteDiagram.CheckParts(te, p, both.Parts, ap.IsUnlocked, false, selected: both.Recipe.Kind, cycle: true);
					check("混带时先推荐已学的镜光帷幕，手动切换仍可查看未学的伪日轮", both.Choices == 2
						&& both.Recipe.Kind == kind && both.Block == RiteBlock.None
						&& cycle.Recipe?.Kind == RiteKind.FalseSun && cycle.Block == RiteBlock.NotResearched);
					ap.Unlock(FalseSunRite.ArcanumId);
					check("学会伪日轮后恢复阵核优先规则", Inspect(te, p).Recipe?.Kind == RiteKind.FalseSun);
					p.inventory[1] = new Item();
					p.inventory[2] = new Item();
					preview = Inspect(te, p);
				}
				check(id + " 按图摆放可起阵，左右镜像", preview.Recipe?.Kind == kind && preview.Block == RiteBlock.None
					&& !preview.Residual && preview.Unmirrored == 0 && preview.Chalk == preview.Recipe.MinChalk
					&& preview.LeftPedestals == preview.Recipe.MinPerSide && preview.RightPedestals == preview.Recipe.MinPerSide);
				CheckSigilPlan(p, te, kind, preview, check);
			}
		}
		finally {
			ClearSite();
			weather.ClearWorld();
			weather.LoadWorldData(savedWeather);
			(Main.dayTime, Main.raining, Main.rainTime, Main.maxRaining, Main.worldSurface, config.AllowWorldChanges, config.WeatherRituals) = world;
		}
	}

	private const int Left = 160, Top = 60;

	private static void ClearSite()
	{
		for (int x = Left - RiteDiagram.SearchHalfWidth; x <= Left + RiteDiagram.SearchHalfWidth + 1; x++)
			for (int y = Top; y <= Top + 2; y++)
				Main.tile[x, y].ClearEverything();
	}

	// The displayed pieces are the source of the test world's actual tile frames. Scan them with the normal scanner.
	private static RiteCoreTE LayOut(string page, int width, Action<string, bool> check)
	{
		ClearSite();
		var pieces = CodexRiteDiagram.Arrange(RiteRecipes.Get(CodexRegistry.Get(page).ExampleRite.Value));
		int start = Left - pieces.Single(t => t.Link == "rite.core").X;
		bool fits = pieces.Length + 1 == width;
		foreach (int article in new[] { 132, 193, 228, 378 }) {
			var box = new Rectangle(5, 8, article, 84);
			var grid = CodexRiteDiagram.Grid(box, width);
			var bounds = pieces.Select(t => t.Bounds(grid)).ToArray();
			fits &= box.Contains(grid) && bounds.First().X == grid.X && bounds.Last().Right == grid.Right
				&& bounds.All(b => grid.Contains(b) && b.Bottom == grid.Bottom)
				&& bounds.Zip(bounds.Skip(1)).All(pair => pair.First.Right == pair.Second.Left);
		}
		check(page + $" 宽 {width} 格，小屏与大屏各块都在框内且没有重叠", fits);
		foreach (var piece in pieces)
			for (int dx = 0; dx < piece.Width; dx++) {
				int x = start + piece.X + dx;
				Tile floor = Main.tile[x, Top + 2];
				floor.HasTile = true;
				floor.TileType = TileID.Stone;
				for (int dy = 0; dy < piece.Height; dy++) {
					Tile tile = Main.tile[x, Top + 2 - piece.Height + dy];
					tile.HasTile = true;
					tile.TileType = (ushort)piece.Tile;
					tile.TileFrameX = (short)(18 * dx);
					tile.TileFrameY = (short)(18 * dy);
				}
			}
		return new RiteCoreTE { ID = 80, Position = new Point16(Left, Top) };
	}

	private static RiteCheck Inspect(RiteCoreTE te, Player p, RiteKind? paid = null) =>
		RiteDiagram.CheckParts(te, p, RiteDiagram.ScanParts(Left, Top), p.Arcane().IsUnlocked, false, paid);

	private static void RainTransaction(Player p, Action<string, bool> check)
	{
		var config = ArcaneServerConfig.Instance;
		var cp = p.GetModPlayer<CodexPlayer>();
		var te = LayOut("rite.rain", 8, check);
		var ready = Inspect(te, p);
		check("照图放 2 个雨盆和 4 枚粉笔，无阵核且完全对称", ready.Block == RiteBlock.None && ready.Recipe?.Kind == RiteKind.Rain
			&& te.Core.IsEmpty && !ready.Recipe.NeedsCore && ready.Recipe.DurationTicks == 1200
			&& ready.Chalk == 4 && ready.LeftPedestals == 1 && ready.RightPedestals == 1 && ready.Unmirrored == 0);
		Main.tile[Left - 3, Top].ClearEverything();
		check("双格雨盆只认顶格，少一侧会提示缺基座", Inspect(te, p).Block == RiteBlock.NeedPedestals);
		Main.tile[Left + 4, Top].ClearEverything();
		var empty = Inspect(te, p);
		check("只放粉笔时不虚报镜光帷幕，也不接受已付款的旧阵", empty.Block == RiteBlock.NeedPedestals
			&& empty.Recipe == null && RiteDiagram.PickRecipe(empty.Parts) == null && Inspect(te, p, RiteKind.Rain).Block == RiteBlock.RecipeChanged);
		Tile west = Main.tile[Left - 3, Top], east = Main.tile[Left + 4, Top];
		west.HasTile = east.HasTile = true;
		west.TileType = east.TileType = (ushort)ModContent.TileType<RainBasinTile>();
		double surface = Main.worldSurface;
		Main.worldSurface = Top;
		check("阵心在地下时不能祈雨", Inspect(te, p).Block == RiteBlock.WrongConditions);
		Main.worldSurface = surface;
		Main.raining = true;
		check("正在下雨不能再起阵", Inspect(te, p).Block == RiteBlock.WrongConditions && !cp.WitnessedRain);
		Main.raining = false;
		config.WeatherRituals = false;
		check("关天象时不能起阵，首页不催玩家祈雨", Inspect(te, p).Block == RiteBlock.Disabled && !Next(p, "guide.route_rite", "rain"));
		config.WeatherRituals = true;
		config.AllowWorldChanges = false;
		check("世界总开关同样有效", Inspect(te, p).Block == RiteBlock.Disabled && !Next(p, "guide.route_rite", "rain"));
		config.AllowWorldChanges = true;

		var bill = new RiteBill(ready.Recipe.Offerings());
		p.inventory[1] = new Item(ItemID.BottledWater, 2);
		p.inventory[2] = new Item(ItemID.BottledWater, 3);
		p.inventory[3] = new Item(ItemID.Blinkroot, 2);
		p.inventory[4] = new Item(ItemID.Waterleaf, 1);
		check("分堆水瓶合计够用，闪耀根不能代替幌菊，只报差一株且不扣料",
			bill.Missing(p).Single() == (ItemID.Waterleaf, 1) && !bill.TryPay(p) && p.CountItem(ItemID.BottledWater, 5) == 5);
		p.inventory[4].stack++;
		var plan = new RitePlan(te, ready, bill);
		var confirmation = new RiteConfirmation();
		check("两次确认后只扣五瓶水和两株幌菊", !confirmation.Confirm(plan, 0, false) && confirmation.Confirm(plan, 100, false)
			&& bill.TryPay(p) && p.CountItem(ItemID.BottledWater) == 0 && p.CountItem(ItemID.Waterleaf) == 0 && p.CountItem(ItemID.Blinkroot) == 2);
		var paid = Inspect(te, p, RiteKind.Rain);
		check("祭品已扣后复核仍认同一座阵", paid.Block == RiteBlock.None && plan.Matches(new RitePlan(te, paid, bill).Stamp));
		WithDrops(() => {
			te.Begin(p.whoAmI, paid, bill);
			var cell = AuraGrid.CellOfTile(Left, Top);
			int pollution = AuraSystem.GetDissonance(cell.X, cell.Y);
			p.Center = te.Center + Vector2.UnitX * (RiteDiagram.StayRange + 1);
			te.Update();
			p.Center = te.Center;
			p.dead = true;
			te.Update();
			p.dead = false;
			check("离阵 30 格外和死亡时暂停", te.Running && te.Progress == 0);
			p.Center += Vector2.UnitX * RiteDiagram.StayRange;
			for (int i = 0; i < 1199; i++)
				te.Update();
			check("回到 30 格边界能继续，还差一帧不提前结算", te.Running && te.Progress == 1199 && !Main.raining);
			Main.raining = true;
			Main.rainTime = 43210;
			te.Update();
			te.Update();
			check("最后一帧自然下雨，保留雨长，只退一整套，无冷却或额外污染", !te.Running && !te.PendingRefund
				&& Drops(ItemID.BottledWater) == 5 && Drops(ItemID.Waterleaf) == 2 && AuraSystem.GetDissonance(cell.X, cell.Y) == pollution
				&& Main.rainTime == 43210 && RainRiteSystem.Cooldown == 0);
			foreach (Item drop in Main.item.Where(i => i.active && i.type is ItemID.BottledWater or ItemID.Waterleaf)) {
				p.inventory[drop.type == ItemID.BottledWater ? 1 : 4] = drop.Clone();
				drop.TurnToAir();
			}
			Main.raining = false;
			p.Center = te.Center;
			check("拾回祭品后可再付恰好一套", bill.TryPay(p));
			te.Begin(p.whoAmI, Inspect(te, p, RiteKind.Rain), bill);
			for (int i = 0; i < 1200; i++)
				te.Update();
			check("等满 20 秒带来 6～9 个游戏小时的雨，扣单一次并进入一天冷却", !te.Running && !te.PendingRefund
				&& Drops(ItemID.BottledWater) == 0 && Drops(ItemID.Waterleaf) == 0
				&& Main.raining && Main.rainTime is >= 21600 and < 32400 && RainRiteSystem.Cooldown == 86400);
		});
		Main.raining = false;
		check("雨停后仍需等冷却，冻结时间不推进，到期只触发一次同步", Inspect(te, p).Block == RiteBlock.Cooldown
			&& !RainRiteSystem.AdvanceCooldowns(0) && !RainRiteSystem.AdvanceCooldowns(86399) && RainRiteSystem.Cooldown == 1
			&& RainRiteSystem.AdvanceCooldowns(20) && !RainRiteSystem.AdvanceCooldowns(1) && Inspect(te, p).Block == RiteBlock.None);
		p.Center = te.Center;
		cp.ObserveRite(RiteKind.Rain, RiteResult.Refused, te.Center);
		cp.ObserveRite(RiteKind.MountainSeal, RiteResult.Success, te.Center);
		cp.ObserveRite(RiteKind.Rain, RiteResult.Success, te.Center + Vector2.UnitX * (RiteDiagram.StayRange + 1));
		p.dead = true;
		cp.ObserveRite(RiteKind.Rain, RiteResult.Success, te.Center);
		p.dead = false;
		check("失败、其他仪式、死亡和远处的雨不算见证", !cp.WitnessedRain);
		cp.ObserveRite(RiteKind.Rain, RiteResult.Success, te.Center + Vector2.UnitX * RiteDiagram.StayRange);
		var save = new TagCompound();
		cp.SaveData(save);
		cp.Initialize();
		cp.LoadData(save);
		Main.raining = true;
		check("雨中可接着研究草木，用雨空补水", cp.WitnessedRain && cp.IsOpen("research.n_herbs") && Next(p, "guide.route_alchemy", "s1"));
		cp.LastPage = "guide.route_rite";
		check("主动看仪式清单仍能直接研究秘印", Next(p, "guide.route_rite", "seal"));
		cp.LastPage = "guide.home";
		Main.raining = false;
		check("阵旁见证随角色保存，雨停后接到秘印", cp.WitnessedRain && Next(p, "guide.route_rite", "seal"));
	}
}
