using System;
using System.Linq;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Aura;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Codex;
using ArcaneResonance.Content.Research;
using Terraria;
using Terraria.ID;
using Terraria.DataStructures;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using A = ArcaneResonance.Common.Aspects.AspectRegistry;

internal static partial class FirstStepsRegression
{
	private static void FirstBrew(Player p, Action<string, bool> check)
	{
		var ap = p.Arcane();
		var cp = p.GetModPlayer<CodexPlayer>();
		ap.Initialize();
		p.Research().Initialize();
		cp.Initialize();
		for (int slot = 1; slot <= 5; slot++)
			p.inventory[slot] = new Item();
		var recipes = StarterRecipes(ModContent.GetInstance<ClayCrucibleItem>(), ModContent.GetInstance<RainlilySeeds>());
		Recipe pot = recipes.Single(r => r.createItem.type == ModContent.ItemType<ClayCrucibleItem>());
		Recipe seeds = recipes.Single(r => r.createItem.type == ModContent.ItemType<RainlilySeeds>());
		bool Available(Recipe recipe) => recipe.Conditions.All(c => c.IsMet());
		ap.Unlock(ResearchIds.NoteRain);
		ap.Unlock(ResearchIds.RiteRain);
		cp.Refresh();
		check("只学祈雨不能直接做陶锅或雨百合种子", !Available(pot) && !Available(seeds) && !cp.IsOpen("alchemy.crucible"));
		int oldSlot = p.selectedItem;
		p.selectedItem = 1;
		CrucibleNet.ClientInteract(new ClayCrucibleTE(), p);
		p.selectedItem = oldSlot;
		cp.Refresh();
		check("空手右键公用锅可以查药方，不会送研究或合成资格", cp.IsOpen("alchemy.crucible") && cp.IsOpen("alchemy.recipes")
			&& !ap.IsUnlocked(ResearchIds.CrucibleClay) && !Available(pot) && !Available(seeds));
		cp.Initialize();
		var herbs = ResearchData.Notes[ResearchData.NoteIndex(ResearchIds.NoteHerbs)];
		RecordScans(p, "Sky/Rain", ResearchData.Sky.Single(s => s.name == "Rain").points, 3);
		foreach (ushort tile in new[] { TileID.Trees, TileID.Grass })
			RecordScans(p, ScanTargets.TileKey(tile), ResearchData.Tiles[tile], tile == TileID.Trees ? 2 : 1);
		check("不用再照水，照雨空三次、树干两次、草地一次足够辅助草木", ap.AspectPoints[A.Life] == 6 && ap.AspectPoints[A.Water] == 4
			&& ResearchTableNet.TryLearn(ap, herbs, HexBoard.Cost(herbs, HexBoard.NewBoard(), true), out _));
		check("草木解锁陶锅与雨百合，种子不需要合成站", Available(pot) && Available(seeds) && seeds.requiredTile.Count == 0
			&& seeds.createItem.stack == 2 && seeds.requiredItem.Any(i => i.type == ItemID.Acorn && i.stack == 1)
			&& seeds.requiredItem.Any(i => i.type == ItemID.BottledWater && i.stack == 1)
			&& pot.requiredTile.Single() == TileID.Furnaces && pot.requiredItem.Any(i => i.type == ItemID.ClayBlock && i.stack == 20)
			&& pot.requiredItem.Any(i => i.type == ItemID.Torch && i.stack == 2));
		cp.Refresh();
		check("图录键查已摆下的陶锅，雨页与草药页互通", cp.IsOpen("alchemy.crucible") && cp.IsOpen("herbs.rainlily")
			&& CodexRegistry.ForTile(ModContent.TileType<ClayCrucibleTile>())?.Id == "alchemy.crucible"
			&& CodexRegistry.Get("rite.rain").Related.Contains("herbs.rainlily")
			&& CodexRegistry.Get("herbs.rainlily").Related.Contains("alchemy.recipes"));

		new AspectSystem().PostSetupContent();
		new AlchemySystem().PostSetupContent();
		CrystalRegression.LoadLanguage("zh-Hans");
		GrowLilies(p, check);
		BrewChecks(check);
		cp.Refresh();
		check("收获雨百合后，下一步是做陶锅", Next(p, "guide.route_alchemy", "s3"));
		var beforePot = new TagCompound();
		cp.SaveData(beforePot);
		WithDrops(() => Interact(p, check));
		var visited = new TagCompound();
		cp.SaveData(visited);
		cp.Initialize();
		cp.LoadData(visited);
		check("借用同伴的锅，重进后不要求另做一口", cp.UsedCrucible && Next(p, "guide.route_alchemy", "s4"));
		cp.Initialize();
		cp.LoadData(beforePot);
		p.inventory[2] = pot.createItem;
		cp.Refresh();
		check("陶锅备好后指向能查到的药方", Next(p, "guide.route_alchemy", "s4") && cp.IsOpen("alchemy.recipes"));
		var brewed = CodexRegistry.Get("guide.route_alchemy").Steps.Single(s => s.Id == "s4");
		check("未出药前不勾第一瓶", !brewed.Done(p));
		var save = new TagCompound();
		cp.SaveData(save);
		foreach (int result in new[] { ModContent.ItemType<RainDraught>(), ModContent.ItemType<MossTonic>(), ModContent.ItemType<FireOrderDraught>() }) {
			cp.Initialize();
			cp.LoadData(save);
			p.inventory[2] = new Item(result);
			cp.Refresh();
			p.inventory[2] = new Item();
			check($"基础药剂 {result} 用掉后仍记入第一瓶", brewed.Done(p) && !Next(p, "guide.route_alchemy", "s4"));
		}
	}

	// A stale view of the same pot reproduces two clients seeing it empty, without opening a socket.
	private static void Interact(Player p, Action<string, bool> check)
	{
		var at = new Point16(156, 68);
		var pot = new ClayCrucibleTE { Position = at };
		var stale = new ClayCrucibleTE { Position = at };
		var old = (p.Center, p.selectedItem, p.inventory[0], Main.mouseItem);
		void Click(CrucibleTE view) => CrucibleNet.ClientInteract(view, p);
		TileEntity.ByPosition.Add(at, pot);
		try {
			p.Center = pot.Center;
			p.selectedItem = 0;
			p.inventory[0] = new Item(ItemID.WaterBucket);
			Click(pot);
			check("装水成功只给一个空桶", pot.Water && p.HeldItem.IsAir && Drops(ItemID.EmptyBucket) == 1);
			p.inventory[0] = new Item(ItemID.WaterBucket);
			Click(stale);
			check("另一人抢先装水，退原水桶，不多给空桶", p.HeldItem.IsAir && Drops(ItemID.WaterBucket) == 1 && Drops(ItemID.EmptyBucket) == 1);
			p.inventory[0] = new Item(ModContent.ItemType<RainlilyHerb>(), 2);
			Click(pot);
			Click(pot);
			p.inventory[0] = new Item(ItemID.Bottle);
			Click(pot);
			check("缺生 2 时空瓶不被扣走", p.HeldItem.type == ItemID.Bottle && pot.Total == 6);
			p.selectedItem = 58;
			Main.mouseItem = new Item(ItemID.Gel, 3);
			Click(pot);
			Click(pot);
			check("从光标的凝胶堆里扣两份", Main.mouseItem.stack == 1 && pot.Total == 10);
			Main.mouseItem = new Item();
			p.selectedItem = 0;
			Click(pot);
			check("交空瓶实际出药，水和多余魔素留在锅里", p.HeldItem.IsAir && Drops(ModContent.ItemType<RainDraught>()) == 1
				&& pot.Water && pot.Total == 2 && pot.Contents[A.Water] == 2);
		}
		finally {
			TileEntity.ByPosition.Remove(at);
			(p.Center, p.selectedItem, p.inventory[0], Main.mouseItem) = old;
		}
	}

	private static void BrewChecks(Action<string, bool> check)
	{
		var pot = new ClayCrucibleTE();
		int rain = ModContent.ItemType<RainlilyHerb>();
		AspectList gel = AspectSystem.GetItemAspects(ItemID.Gel);
		check("干锅不收料，也不提示已经能熬药", pot.AddIngredient(gel) == IngredientResult.NeedWater
			&& pot.Total == 0 && pot.Shortage() == null && pot.IngredientHint(new Item(ItemID.Gel)) == null);
		check("锅里已有水时不能再次装水", pot.TryFill() && !pot.TryFill() && pot.Water);
		check("无魔素的材料不会入锅", pot.AddIngredient(null) == IngredientResult.NoAspects && pot.Total == 0);
		check("扫描给的点数与每株雨百合入锅的量不同", ScanTargets.ItemPoints(new Item(rain)).Contains((A.Water, 4))
			&& AspectSystem.GetItemAspects(rain)[A.Water] == 2);
		foreach (string lang in new[] { "zh-Hans", "en-US" }) {
			CrystalRegression.LoadLanguage(lang);
			bool zh = lang == "zh-Hans";
			pot.Contents.Clear();
			string perItem = pot.IngredientHint(new Item(rain, 8));
			check(lang + " 整叠草药也只显示一株入锅的量", pot.Total == 0 && perItem.Contains(zh ? "水 2 生 1" : "Water 2 Life 1"));
			pot.AddIngredient(AspectSystem.GetItemAspects(rain));
			pot.AddIngredient(AspectSystem.GetItemAspects(rain));
			string shortage = pot.Shortage();
			check(lang + " 两株雨百合只缺生 2，悬停不改锅", shortage.Contains(zh ? "生 2" : "Life 2")
				&& !shortage.Contains(zh ? "水 4" : "Water 4") && pot.ContentsText().Contains(shortage)
				&& pot.Total == 6 && CrucibleRecipes.Find(pot.Contents) < 0 && pot.IngredientHint(new Item(ItemID.Bottle)) == null);
			check(lang + " 火把超种类上限，凝胶合适，提示与结算一致", pot.IngredientHint(new Item(ItemID.Torch)).Contains(zh ? "种类" : "kinds")
				&& pot.IngredientHint(new Item(ItemID.Gel)).Contains(zh ? "水 1 生 1" : "Water 1 Life 1")
				&& pot.AddIngredient(gel) == IngredientResult.Added && pot.Shortage().Contains(zh ? "生 1" : "Life 1")
				&& pot.AddIngredient(gel) == IngredientResult.Added && pot.Shortage() == null);
			var recipe = CrucibleRecipes.All[CrucibleRecipes.Find(pot.Contents)];
			recipe.Spend(pot.Contents);
			check(lang + " 出一瓶雨露药剂，余水 2，不能再出第二瓶", recipe.Result() == ModContent.ItemType<RainDraught>()
				&& !recipe.Matches(pot.Contents) && pot.Water && pot.Total == 2 && pot.Contents[A.Water] == 2);
			pot.Contents.Add(A.Earth, 1);
			check(lang + " 土水混在陶锅中无方可配，提示存罐", pot.Shortage().Contains(zh ? "罐" : "jar"));
			pot.Contents.Clear();
			pot.Contents.Add(A.Life, 1);
			check(lang + " 只有生时多张方子可用，不猜药名", pot.Shortage() == null);
			pot.Contents.Add(A.Water, 18);
			check(lang + " 剩余容量不够时不再建议添料，也不误报种类超限", pot.Shortage().Contains(zh ? "罐" : "jar")
				&& pot.IngredientHint(new Item(ItemID.Torch)).Contains("20")
				&& pot.AddIngredient(AspectSystem.GetItemAspects(ItemID.Torch)) == IngredientResult.Full && pot.Water && pot.Total == 19);
		}
		pot.Contents.Clear();
		pot.AddIngredient(gel);
		check("第三种魔素留在包中，水与已投原料都在", pot.AddIngredient(AspectSystem.GetItemAspects(ItemID.Torch)) == IngredientResult.TooManyKinds
			&& pot.Water && pot.Total == 2 && pot.Contents[A.Life] == 1);
		pot.TryFill();
		foreach (var (herb, count, extra, amount, result, left, n) in new[] {
			(ModContent.ItemType<MossbellHerb>(), 2, ItemID.Mushroom, 2, ModContent.ItemType<MossTonic>(), A.Earth, 2),
			(ModContent.ItemType<EmberbloomHerb>(), 3, ItemID.Torch, 1, ModContent.ItemType<FireOrderDraught>(), A.Fire, 1)
		}) {
			pot.Contents.Clear();
			foreach (int ingredient in Enumerable.Repeat(herb, count).Concat(Enumerable.Repeat((int)extra, amount)))
				pot.AddIngredient(AspectSystem.GetItemAspects(ingredient));
			var recipe = CrucibleRecipes.All[CrucibleRecipes.Find(pot.Contents)];
			recipe.Spend(pot.Contents);
			check($"按图录熬药 {result}，出药后剩下 {n} 点", recipe.Result() == result && pot.Total == n && pot.Contents[left] == n);
		}
		var brass = new BrassCrucibleTE { Water = true };
		for (int i = 0; i < 4; i++)
			brass.AddIngredient(gel);
		check("黄铜锅容纳第三种魔素，仍先熬热汤", brass.AddIngredient(new AspectList().Add(A.Fire, 4)) == IngredientResult.Added
			&& CrucibleRecipes.All[CrucibleRecipes.Find(brass.Contents, brass.MaxAspects)].Kinds == 3);
	}

	private static void GrowLilies(Player p, Action<string, bool> check)
	{
		const int x = 152, y = 68;
		var cell = AuraGrid.CellOfTile(x, y);
		int index = AuraSystem.Grid.Index(cell.X, cell.Y);
		var old = (Main.raining, Main.dayTime, AuraSystem.Grid.Aura[index]);
		var lily = ModContent.GetInstance<RainlilyTile>();
		try {
			Main.dayTime = Main.raining = true;
			Tile tile = Main.tile[x, y];
			tile.HasTile = true;
			tile.TileType = lily.Type;
			AuraSystem.Grid.Aura[index] = HerbTileBase.DrainedAura - 1;
			lily.RandomUpdate(x, y);
			lily.MouseOverFar(x, y);
			check("灵枯时下雨仍停长，告知缺灵气，提前挖起只得种子", HerbTileBase.Stage(tile) == 0
				&& p.cursorItemIconText.Contains("灵气低于 50")
				&& lily.GetItemDrops(x, y).Single().type == ModContent.ItemType<RainlilySeeds>());
			AuraSystem.Grid.Aura[index] = 400;
			Main.raining = false;
			float dry = lily.GrowthRate(x, y);
			Main.raining = true;
			lily.RandomUpdate(x, y);
			check("灵气 400 时雨中生长翻倍，一次随机更新长满三阶", dry == 1 && lily.GrowthRate(x, y) == 2
				&& HerbTileBase.Stage(tile) == HerbTileBase.MatureStage);
			var drops = lily.GetItemDrops(x, y).ToList();
			p.inventory[1] = drops.Single(i => i.type == ModContent.ItemType<RainlilyHerb>());
			check("成熟后给草和种子", p.inventory[1].stack is 1 or 2 && drops.Single(i => i.type == ModContent.ItemType<RainlilySeeds>()).stack is 1 or 2);
		}
		finally {
			Main.tile[x, y].ClearEverything();
			(Main.raining, Main.dayTime, AuraSystem.Grid.Aura[index]) = old;
		}
	}
}
