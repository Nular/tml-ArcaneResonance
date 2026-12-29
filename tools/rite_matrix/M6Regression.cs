using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using ArcaneResonance.Common.Aura;
using ArcaneResonance.Common.Configs;
using ArcaneResonance.Content.Codex;
using ArcaneResonance.Content.Mana;
using ArcaneResonance.Content.Research;
using ArcaneResonance.Content.Ritual;
using ArcaneResonance.Content.Ritual.Sky;
using ArcaneResonance.Content.World.Tuning;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader.IO;

internal static class M6Regression
{
	internal static void Run(Action<string, bool> check)
	{
		// Supply the same config singleton that tML registers at load. All checks run in a separate process.
		var cfg = new ArcaneServerConfig();
		var slot = typeof(Terraria.ModLoader.ModContent).Assembly.GetType("Terraria.ModLoader.ContentInstance`1")
			.MakeGenericType(typeof(ArcaneServerConfig)).GetProperty("Instance", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		slot.SetValue(null, cfg);
		// Normally loaded by tML with the built-in content. Aura world saves contain a boolean.
		var tags = typeof(TagSerializer);
		var boolSerializer = Activator.CreateInstance(tags.Assembly.GetType("Terraria.ModLoader.IO.BoolTagSerializer"), nonPublic: true);
		tags.GetMethod("AddSerializer", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static)
			.Invoke(null, new[] { boolSerializer });
		Preview(check);
		SkyTransaction(check, cfg);
		Settlement(check);
		Resources(check);
		Journal(check);
	}

	private static void Preview(Action<string, bool> check)
	{
		var te = new RiteCoreTE { ID = 15 };
		var shower = new RiteRecipe { Kind = RiteKind.StarShower, Part = RitePartKind.SkyDial };
		var meteor = new RiteRecipe { Kind = RiteKind.CallMeteor, Part = RitePartKind.SkyDial };
		var mirror = new RiteRecipe { Kind = RiteKind.MirrorVeil, Part = RitePartKind.MirrorPedestal };
		var variant = new RiteRecipe { Kind = RiteKind.Dusk, Part = RitePartKind.SkyDial, VariantOnly = true };
		var parts = new Dictionary<RitePartKind, List<Point>> {
			[RitePartKind.SkyDial] = new() { new Point(-2, 0), new Point(3, 0) },
			[RitePartKind.MirrorPedestal] = new() { Point.Zero }
		};
		var tied = RiteDiagram.Candidates(parts, new[] { meteor, shower, mirror, variant });
		var next = RiteDiagram.Choose(tied, meteor, meteor.Kind, true);
		RiteRecipe Requested(RiteKind kind) => RiteDiagram.Select(tied, kind, () => throw new Exception("Paid inventory reranked"));
		check("混带两套可以切到星雨，普通确认仍选星雨", next == shower && RiteDiagram.Choose(tied, meteor, next.Kind, false) == shower);
		check("复核只认主基座，不接受次要基座、内部变体或未知编号",
			Requested(shower.Kind) == shower && Requested(mirror.Kind) == null &&
			Requested(variant.Kind) == null && Requested((RiteKind)255) == null);

		var ready = new RiteCheck { Parts = parts, Recipe = shower, EffectiveKind = shower.Kind, TimeOk = true, SiteOk = true, CoreOk = true };
		var bill = new RiteBill(new (int, int)[] { (ItemID.FallenStar, 5), (ItemID.ManaFlower, 1) });
		var quote = new RitePlan(te, ready, bill);
		var input = new RiteConfirmation();
		input.RememberBlocked(quote, 0);
		check("条件未通过的预览可继续切换，但不能授权付款", input.Selected(te.ID, 1) == quote.Kind && !input.Confirm(quote, 1, false));
		input.Clear();
		check("首次预览不付费，确认一次，第三击重新预览",
			!input.Confirm(quote, 1, false) && input.Confirm(new RitePlan(te, ready, bill), 2, false) && !input.Confirm(quote, 3, false));
		check("超时、切换和离开世界都不能直接确认", !input.Confirm(quote, 1000, false) && !input.Confirm(quote, 1001, true));
		input.Clear();
		check("世界重置清掉待确认项", !input.Confirm(quote, 1002, false));
		ready.TimeOk = false;
		check("正印变残印先重新预览", !input.Confirm(new RitePlan(te, ready, bill), 1003, false));
		ready.TimeOk = true;
		ready.EffectiveKind = RiteKind.FinalMoon;
		check("实际变体变化需再次确认", !quote.Matches(new RitePlan(te, ready, bill).Stamp));
		ready.EffectiveKind = shower.Kind;
		parts[shower.Part][0] = new Point(-3, 0);
		check("同数量移动基座刷新预览", !quote.Matches(new RitePlan(te, ready, bill).Stamp));
		parts[shower.Part][0] = new Point(-2, 0);
		te.SlotRevision++;
		check("工件或阵核被换成相同类型也须重审", !quote.Matches(new RitePlan(te, ready, bill).Stamp));
		using (var wire = new System.IO.MemoryStream()) {
			te.NetSend(new System.IO.BinaryWriter(wire));
			wire.Position = 0;
			var received = new RiteCoreTE { ID = te.ID, Position = te.Position };
			received.NetReceive(new System.IO.BinaryReader(wire));
			check("阵心网络读写保留槽位版本，两端摘要一致", wire.Length == wire.Position && received.SlotRevision == te.SlotRevision &&
				new RitePlan(received, ready, bill).Matches(new RitePlan(te, ready, bill).Stamp));
		}
		te.SlotRevision--;
		check("供品或请求摘要不同不能开阵", !quote.Matches(new RitePlan(te, ready, new RiteBill(new[] { (1, 3) })).Stamp) &&
			!quote.Matches(Array.Empty<byte>()));

		foreach (int sets in new[] { 1, 2 }) {
			int stars = sets * 5, flowers = sets;
			bool paid = bill.Take(t => t == ItemID.FallenStar ? stars-- > 0 : flowers-- > 0, (_, _) => throw new Exception());
			check($"星雨备 {sets} 套只扣五颗星和一朵花", paid && stars == (sets - 1) * 5 && flowers == sets - 1);
		}
		var combined = new RiteBill(new[] { (1, 1), (2, 3), (1, 4) });
		int taken = 0, restored = 0;
		bool accepted = combined.Take(_ => ++taken < 7, (_, count) => restored += count);
		check("合并重复类型，扣到一半被拒时只返已扣部分", !accepted && combined.Items[0] == (1, 5) && restored == 6);
		check("结束当刻不再创建失衡事件", !RiteCoreTE.CanRollEvent(1800, 1800) && RiteCoreTE.CanRollEvent(900, 1800));
	}

	// Real sky recipes, Player inventory, TE, aura grid and save tags. Only the tile scan and research are fixtures.
	private static void SkyTransaction(Action<string, bool> check, ArcaneServerConfig config)
	{
		new SkyRites().OnModLoad();
		Main.dayTime = false;
		Main.worldSurface = 100;
		NPC.downedAncientCultist = true;
		var grid = new AuraGrid(1, 1);
		typeof(AuraSystem).GetProperty("Grid").SetValue(null, grid);
		var player = new Player { active = true };
		player.inventory[0] = new Item(ItemID.FallenStar, 5);
		player.inventory[1] = new Item(ItemID.ManaFlower, 1);
		var te = new RiteCoreTE { ID = 77, Position = new Point16(10, 10) };
		var parts = Enum.GetValues<RitePartKind>().ToDictionary(k => k, _ => new List<Point>());
		parts[RitePartKind.SkyDial].AddRange(new[] { new Point(7, 10), new Point(14, 10) });
		parts[RitePartKind.Chalk].AddRange(new[] { new Point(5, 10), new Point(6, 10), new Point(15, 10), new Point(16, 10) });
		RiteCheck Inspect(RiteKind? paid = null, bool known = true, bool nearby = false) =>
			RiteDiagram.CheckParts(te, player, parts, _ => known, nearby, paid);

		var preview = Inspect();
		var bill = new RiteBill(preview.Recipe.Offerings());
		var plan = new RitePlan(te, preview, bill);
		check("真实星雨配方可以用恰好一套供品付款", preview.Block == RiteBlock.None && plan.Kind == RiteKind.StarShower &&
			bill.TryPay(player) && player.inventory[0].IsAir && player.inventory[1].IsAir && !bill.TryPay(player));
		var paid = Inspect(plan.Kind);
		check("空背包重新推荐唤陨，已付星雨仍通过开阵复核", Inspect().Recipe.Kind == RiteKind.CallMeteor &&
			paid.Recipe.Kind == plan.Kind && paid.Block == RiteBlock.None && new RitePlan(te, paid, new RiteBill(paid.Recipe.Offerings())).Matches(plan.Stamp));
		player.inventory[0] = new Item(ItemID.FallenStar, 10);
		player.inventory[1] = new Item(ItemID.ManaFlower, 1);
		player.inventory[2] = new Item(ItemID.ManaFlower, 1);
		player.inventory[3] = new Item(ItemID.MeteoriteBar, 10);
		player.inventory[4] = new Item(ItemID.FragmentStardust, 3);
		var mixed = RiteDiagram.CheckParts(te, player, parts, _ => true, false, selected: RiteKind.CallMeteor, cycle: true);
		check("混带唤陨与两套星雨，切换后实际扣一套星雨", mixed.Choices == 2 && mixed.Recipe.Kind == RiteKind.StarShower &&
			new RiteBill(mixed.Recipe.Offerings()).TryPay(player) && player.CountItem(ItemID.ManaFlower) == 1 &&
			player.CountItem(ItemID.FallenStar) == 5 && player.CountItem(ItemID.MeteoriteBar) == 10 && player.CountItem(ItemID.FragmentStardust) == 3);
		check("已付配方仍复核研究和首领", Inspect(plan.Kind, false).Block == RiteBlock.NotResearched &&
			Inspect(plan.Kind, nearby: true).Block == RiteBlock.BossNearby);
		Main.dayTime = true;
		check("天亮后拒绝已付星雨", Inspect(plan.Kind).Block == RiteBlock.WrongConditions);
		Main.dayTime = false;
		config.AllowWorldChanges = false;
		check("总开关关闭后服务端拒绝星雨", Inspect(plan.Kind).Block == RiteBlock.Disabled);
		config.AllowWorldChanges = true;
		parts[RitePartKind.Chalk].RemoveAt(3);
		check("确认期间少了粉笔仍会拒绝", Inspect(plan.Kind).Block == RiteBlock.NoChalk);
		parts[RitePartKind.Chalk].Add(new Point(16, 10));
		config.AuraDrain = false;
		grid.Aura[0] = 400;
		te.Begin(0, paid, bill);
		check("关闭灵气消耗时起阵和污染均不扣灵气", grid.Aura[0] == 400 && grid.Dissonance[0] == 20 && te.Recipe == plan.Kind);
		SkyRiteSystem.StartCooldown(plan.Kind);
		var late = te.Settle(te.RecipeDef, player, RiteResult.Success).Value;
		check("另一座天穹盘先完成，真实回调只退原账单", late.Result == RiteResult.Cooldown &&
			late.Refund == bill && late.Pollution == 0 && !SkyRiteSystem.ShowerActive && Inspect(plan.Kind).Block == RiteBlock.Cooldown);
		SkyRiteSystem.ClearCooldowns();
		config.AuraDrain = true;
		te.Begin(0, paid, bill);
		check("起阵 100 与新增不谐 20 的消耗分开计费", grid.Aura[0] == 290 && grid.Dissonance[0] == 40);
		grid.Aura[0] = 100;
		AuraSystem.AddDissonance(0, 0, 400);
		grid.Aura[0] = 400;
		AuraSystem.AddDissonance(0, 0, 2);
		check("污染被拒不累计欠费", grid.Aura[0] == 399);
		grid.Dissonance[0] = AuraGrid.MaxValue;
		AuraSystem.AddDissonance(0, 0, 100);
		check("达到污染上限不再为空增量扣费", grid.Aura[0] == 399);
	}

	private static void Settlement(Action<string, bool> check)
	{
		Main.snowMoon = true;
		var snow = new RiteBill(SkyRites.MoonOfferings());
		Main.snowMoon = false;
		var moon = new RiteCoreTE();
		moon.Begin(0, new RiteCheck { Recipe = RiteRecipes.Get(RiteKind.FinalMoon), EffectiveKind = RiteKind.FinalMoon }, snow);
		var denied = moon.Settle(moon.RecipeDef, null, RiteResult.Success).Value;
		check("霜月已结束时真实终月回调拒绝且不进入冷却", denied.Result == RiteResult.Refused && denied.Refund == snow &&
			denied.Pollution == 0 && SkyRiteSystem.CooldownOf(RiteKind.FinalMoon) == 0);
		var pending = new TagCompound { ["pending"] = (byte)RiteKind.FinalMoon, ["paid"] = snow.Save(), ["ver"] = 4 };
		var te = new RiteCoreTE();
		te.LoadBill(pending);
		var save = new TagCompound();
		te.SaveData(save);
		te = new RiteCoreTE();
		te.LoadData(save);
		check("跨事件和再存档仍保留霜月原账单", te.PendingRefund && !te.BillMatches(SkyRites.MoonOfferings()));
		var returned = new List<(int, int)>();
		te.TakeBill().Refund(1, (t, n) => returned.Add((t, n)));
		check("100 雪块和三种魂原数返还，重复结算无效", returned.SequenceEqual(snow.Items) && returned[0] == (ItemID.SnowBlock, 100)
			&& te.TakeBill() == null && !te.PendingRefund);
		save = new TagCompound();
		te.SaveData(save);
		te.LoadData(save);
		check("已结清后重进不再发放", !te.PendingRefund);
		te.LoadBill(new TagCompound { ["pending"] = (byte)RiteKind.Rain, ["ver"] = 3 });
		check("旧版只存编号时可恢复祈雨供品", te.BillMatches(RiteRecipes.Get(RiteKind.Rain).Offerings()));
		te.LoadBill(new TagCompound { ["pending"] = (byte)255, ["ver"] = 3 });
		check("未知配方不补发第一套供品", !te.PendingRefund);

		for (int i = 0; i < WardSystem.MaxWards; i++)
			WardSystem.Add(default);
		te.Core = new(0, 1, 80, 3);
		check("镇印满额拒绝且保留阵核", WardSystem.TryPlace(te, default) == RiteResult.WardFull && !te.Core.IsEmpty);
		foreach (var reason in new[] { RiteResult.WardFull, RiteResult.NoMeteor, RiteResult.Cooldown, RiteResult.NodeBlocked, RiteResult.Refused }) {
			int calls = 0;
			var recipe = new RiteRecipe { TryComplete = (_, _, _) => { calls++; return reason; } };
			te.LoadBill(pending);
			te.Running = true;
			var outcome = te.Settle(recipe, null, RiteResult.Residual).Value;
			check($"拒绝 {reason} 不广播残印、不加完成污染且只退一次", outcome.Result == reason &&
				outcome.Pollution == 0 && outcome.Fraction == 1f && outcome.Refund.Items.SequenceEqual(snow.Items) &&
				te.Settle(recipe, null, RiteResult.Success) == null && calls == 1);
		}
		RiteCoreTE.Settlement Run(RiteRecipe recipe, RiteResult result)
		{
			te.LoadBill(pending);
			te.Running = true;
			return te.Settle(recipe, null, result).Value;
		}
		var success = new RiteRecipe { Kind = RiteKind.CallMeteor, Complete = (_, _, _) => { } };
		check("成功不退款，追加完成污染", Run(success, RiteResult.Success) is { Pollution: 40, Refund: null });
		check("正常残印不退款", Run(success, RiteResult.Residual) is { Result: RiteResult.Residual, Pollution: 40, Refund: null });
		success.Standalone = true;
		check("日常制印不给花园添不谐", Run(success, RiteResult.Success).Pollution == 0);
		success.Standalone = false;
		success.Kind = RiteKind.Purify;
		check("净化不追加完成污染", Run(success, RiteResult.Success).Pollution == 0);
		check("失败半退并追加失败污染，离线取消全退", Run(success, RiteResult.Failed) is { Fraction: 0.5f, Pollution: 150 } &&
			Run(success, RiteResult.Cancelled) is { Fraction: 1f, Pollution: 0 });
		var craft = new RiteRecipe { Output = RiteOutput.Craft, Produce = (_, _, _) => Array.Empty<Item>() };
		check("制作无产物时拒绝并全退", Run(craft, RiteResult.Success) is { Result: RiteResult.Refused, Fraction: 1f, Pollution: 0 });
	}

	private static void Resources(Action<string, bool> check)
	{
		var grid = new AuraGrid(1, 1);
		typeof(AuraSystem).GetProperty("Grid").SetValue(null, grid);
		foreach (var (cycles, refill) in new[] { (0, 400), (99, 400), (100, 400), (300, 1000) }) {
			var pool = new ManaPoolTE();
			grid.Aura[0] = AuraSystem.DrainedBelow;
			bool denied = Enumerable.Range(0, cycles).All(_ => !pool.TryPayBlooms(Point.Zero, 12));
			grid.Aura[0] = (ushort)refill;
			check($"灵气不足 {cycles} 轮后只扣本轮 3 点", denied && pool.TryPayBlooms(Point.Zero, 12) && grid.Aura[0] == refill - 3);
		}
		foreach (int count in new[] { 6, 7, 8, 12 }) {
			var pool = new ManaPoolTE();
			grid.Aura[0] = 400;
			bool produced = true;
			for (int i = 0; i < 4; i++) {
				produced &= pool.TryPayBlooms(Point.Zero, count);
				var saved = new TagCompound();
				pool.SaveData(saved);
				pool = new ManaPoolTE();
				pool.LoadData(saved);
			}
			check($"{count} 朵连续四轮每轮重载，产出与扣费对应", produced && grid.Aura[0] == 400 - (count - 6) * 2);
		}
		grid.Aura[0] = 101;
		var credit = new HashSet<int>();
		check("半点预付不会因大额拒绝丢失，底线不可透支", AuraSystem.TryDrainHalfPoints(0, 1, credit) &&
			!AuraSystem.TryDrainHalfPoints(0, 10, credit) && AuraSystem.TryDrainHalfPoints(0, 1, credit) &&
			!AuraSystem.TryDrainHalfPoints(0, 1, credit) && grid.Aura[0] == 100 && credit.Count == 0);
		var aura = new AuraSystem();
		Main.maxTilesX = Main.maxTilesY = AuraGrid.CellSize;
		grid.Aura[0] = 400;
		AuraSystem.AddDissonance(0, 0, 1);
		var worldSave = new TagCompound();
		aura.SaveWorldData(worldSave);
		aura.ClearWorld();
		aura.LoadWorldData(worldSave);
		AuraSystem.AddDissonance(0, 0, 1);
		check("两次污染跨存档只扣一点灵气", AuraSystem.Grid.Aura[0] == 399 && AuraSystem.Grid.Dissonance[0] == 2);

		var near = new ManaPoolTE { ID = 10, Stored = 1, Position = new Point16(0, 0) };
		var far = new ManaPoolTE { ID = 11, Stored = 10, Position = new Point16(1, 0) };
		TileEntity.ByID[near.ID] = near;
		TileEntity.ByID[far.ID] = far;
		new ManaPoolSystem().PostUpdateEverything();
		var a = new ManaPoolPlayer();
		var b = new ManaPoolPlayer();
		int first = a.Draw(near.Center, 5, 4, 60);
		int second = b.Draw(near.Center, 2, 4, 60);
		check("双人重叠池，限余额、限缺口，同一周期不重复扣款", first == 1 && second == 2 && near.Stored == 0 &&
			far.Stored == 8 && a.Draw(near.Center, 5, 4, 61) == 0 && first + second == 11 - near.Stored - far.Stored);
		var owner = new Player { active = true, statMana = 19, statManaMax2 = 20 };
		typeof(Terraria.ModLoader.ModType<Player>).GetProperty("Entity").SetValue(b, owner);
		b.Receive(1, second); // one point recovered naturally while the grant was in flight
		b.ReturnUnused(1, 1); // duplicate receipt
		check("网络往返期间自然回蓝，未使用部分只能退回原池一次", far.Stored == 9 && near.Stored == 0 && owner.statMana == 20);
		check("满蓝、超出范围不扣费，回复按阶段封顶", a.Draw(far.Center, 0, 4, 120) == 0 &&
			a.Draw(new Vector2(400, 0), 8, 4, 120) == 0 && a.Draw(far.Center, 8, 4, 120) == 4 && far.Stored == 5);
		TileEntity.ByID.Remove(far.ID);
		check("缓存刷新前拆池也不能继续取蓝", b.Draw(far.Center, 8, 4, 120) == 0);
		TileEntity.ByID.Remove(near.ID);
		var cfg = new ArcaneServerConfig();
		foreach (bool master in new[] { false, true })
			foreach (bool sub in new[] { false, true }) {
				cfg.AllowWorldChanges = master;
				cfg.OreRegrowth = sub;
				check($"世界改造 {master}、矿物再生 {sub}", OreRegrowth.Enabled(cfg) == (master && sub));
			}
	}

	private static void Journal(Action<string, bool> check)
	{
		const int fire = 0, water = 1, earth = 2;
		const string boss = "NPC/TheDestroyer";
		var a = new Signature(new[] { earth, water }, RiteForm.Domain, 0, 0, null, new[] { water, fire });
		var b = a with { Aspects = new[] { earth, fire } };
		var rp = new ResearchPlayer();
		var clues = rp.Clues;
		clues.Add("A", boss, a, earth, 1);
		clues.Add("A", boss, a, water, 2);
		check("固定线索共享，跨世界即使同一随机结果也仍需发现",
			clues.Known("B", boss, b).SequenceEqual(new[] { earth }) && clues.Known("B", boss, a).SequenceEqual(new[] { earth }));
		check("B 可重新发现且不接收不符签名的线索", clues.Add("B", boss, b, fire, 3) && !clues.Add("B", boss, b, water, 2));
		check("配置切换时按当前签名筛选", clues.Known("A", boss, b).SequenceEqual(new[] { earth }));
		var save = new TagCompound();
		rp.SaveData(save);
		rp = new ResearchPlayer();
		rp.LoadData(save);
		clues = rp.Clues;
		check("角色存读后 A → B → A 保留各自研究", clues.Known("B", boss, b).SequenceEqual(b.Aspects) &&
			clues.Known("A", boss, a).SequenceEqual(a.Aspects) && !clues.Add("A", boss, a, water, 1));
		var old = new TagCompound {
			["clues"] = new List<TagCompound> { new() { ["boss"] = boss, ["aspects"] = new List<string> { "Earth", "Water" } } },
			["cluesrc"] = new List<TagCompound> { new() { ["boss"] = boss, ["a"] = "Water", ["s"] = (byte)2 } },
			["ver"] = 2
		};
		rp = new ResearchPlayer();
		rp.LoadData(new TagCompound { [ResearchPlayer.SaveKey] = old });
		clues = rp.Clues;
		check("旧档保留固定知识，未知归属的随机部分只作历史", clues.Known("A", boss, a).SequenceEqual(new[] { earth }) &&
			clues.Known("A", boss, a with { RandomPool = null }).SequenceEqual(a.Aspects));
		save = new TagCompound();
		clues.Save(save);
		check("旧来源不丢失，允许本世界再发现", save.GetList<TagCompound>("journal").Any(t => t.GetString("a") == "Water" &&
			t.GetByte("s") == 2 && t.GetString("world") == "") && clues.Add("A", boss, a, water, 1));
		rp.Attempts[(boss, "test")] = 0;
		check("零匹配不推进生效引导", !rp.HasSeenCounter && CodexRecords.AttemptKey(0) == "Codex.AttemptNone");
		rp.Attempts[(boss, "test")] = 2;
		rp.Attempts[("other", "test")] = 3;
		check("同时匹配两只首领或队伍次数用尽不算生效", !rp.HasSeenCounter && CodexRecords.AttemptKey(2) == "Codex.AttemptMatched");
		var key = (boss, "debuff");
		rp.Observe(key, false, true);
		check("目击队友成功算见过，不能署为自己的秘印", rp.HasSeenCounter && rp.OwnCounters.Count == 0 && rp.Counters.Count == 1);
		rp.Observe(key, false, true);
		rp.Observe(key, true, false);
		save = new TagCompound();
		rp.SaveData(save);
		rp = new ResearchPlayer();
		rp.LoadData(save);
		check("先看到减益再收到本人确认，去重后存读保留归属", rp.Counters[key] == 2 && rp.OwnCounters[key] == 1);
	}
}
