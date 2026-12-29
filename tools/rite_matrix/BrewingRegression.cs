using System;
using System.IO;
using System.Linq;
using System.Reflection;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Net;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Alchemy.Cauldron;
using ArcaneResonance.Content.Codex;
using ArcaneResonance.Content.Potions2;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using A = ArcaneResonance.Common.Aspects.AspectRegistry;

internal static partial class FirstStepsRegression
{
	private static void Brewing(Player p, Action<string, bool> check)
	{
		var old = (p.Center, p.selectedItem, p.inventory, p.statMana, p.statManaMax2, Main.mouseItem,
			Main.netMode, Main.hardMode, NPC.downedBoss1, NPC.downedMoonlord);
		var ap = p.Arcane();
		var progress = new TagCompound();
		ap.SaveData(progress);
		var at = new Point16(125, 85);
		var pot = new ClayCrucibleTE { ID = 361, Position = at };
		var left = new AspectJarTE { ID = 362, Position = new Point16(123, 85) };
		var right = new AspectJarTE { ID = 363, Position = new Point16(137, 85) };
		var far = new AspectJarTE { ID = 364, Position = new Point16(138, 85) };
		void Put(TileEntity te) => TileEntity.ByPosition[te.Position] = TileEntity.ByID[te.ID] = te;
		var rain = new Formula(FormulaKind.Draught, 2);
		var prepare = new StillOrder(StillOp.Make, Recipe: rain);
		try {
			Main.netMode = NetmodeID.SinglePlayer;
			Main.mouseItem = new Item();
			p.Center = pot.Center;
			p.selectedItem = 0;
			p.inventory = Enumerable.Range(0, 59).Select(_ => new Item()).ToArray();
			p.statManaMax2 = 200;
			p.statMana = 100;
			Put(pot);
			Put(left);
			Put(right);
			Put(far);
			var jars = AspectJarTE.Nearby(pot);
			check("魔素罐的范围从锅心计算，恰好 12 格仍接通，再远一格不算", jars.SequenceEqual(new[] { left, right }));
			var recipes = StarterRecipes(ModContent.GetInstance<AspectJarItem>());
			var clay = recipes.Single();
			check("做陶锅时也能在工作台一次做两只罐", clay.Conditions.All(c => c.IsMet()) && clay.createItem.stack == 2 &&
				clay.requiredTile.Single() == TileID.WorkBenches && clay.requiredItem.Any(i => i.type == ItemID.Glass && i.stack == 6) &&
				clay.requiredItem.Any(i => i.type == ItemID.ClayBlock && i.stack == 4));
			check("药锅与魔素罐都能指向炼金界面操作页", CodexRegistry.ForItem(ModContent.ItemType<AspectJarItem>())?.Id == "alchemy.jar" &&
				CodexRegistry.ForTile(ModContent.TileType<AspectJarTile>())?.Id == "alchemy.jar" &&
				CodexRegistry.Get("alchemy.crucible").Related.Contains("alchemy.still"));

			void Click(StillLayout layout, Point target, bool right = false) =>
				BrewingUI.Input(pot, p, layout.Box, target, !right, right, 0);
			StillLayout board = new(StillLayout.Bounds(new Point(960, 540)));
			p.inventory[1] = new Item(ItemID.BottledWater);
			p.inventory[2] = new Item(ModContent.ItemType<RainlilyHerb>(), 2);
			p.inventory[3] = new Item(ItemID.Gel, 8);
			p.inventory[4] = new Item(ItemID.Torch, 5);
			p.inventory[5] = new Item(ItemID.Gel, 13) { favorited = true };
			BrewingUI.Reset(pot, p);
			check("投料架不擅自取用收藏物品", CrucibleNet.Count(p, ItemID.Gel) == 8);
			Click(board, board.MainButton.Center);
			check("面板用瓶装水加水，归还空瓶", pot.Water && p.inventory[1].IsAir && Drops(ItemID.Bottle) == 1);
			p.inventory[1] = new Item(ItemID.Bottle, 4);
			Click(board, StillLayout.Slot(board.Materials, 0).Center, right: true);
			check("雨露药方按缺口一次放两株雨百合", p.inventory[2].IsAir && pot.Contents[A.Water] == 4 && pot.Contents[A.Life] == 2);
			Click(board, StillLayout.Slot(board.Materials, 0).Center, right: true);
			check("再添两份凝胶，背包与配方预览一致", p.inventory[3].stack == 6 && pot.Total == 10 && rain.Ready(pot));
			check("添第三种魔素时锅和火把都保留", !CrucibleNet.Request(pot, p, new(StillOp.Add, ItemID.Torch)) &&
				p.inventory[4].stack == 5 && pot.Water && pot.Total == 10);
			var stash = new StillOrder(StillOp.Stash, Recipe: rain);
			check("按当前药方存余量，收走多出的水 2 而保留一瓶用量",
				CrucibleNet.Request(pot, p, stash) && left.Fill == new JarFill(A.Water, 2) && pot.Total == 8 && rain.Ready(pot));
			Click(board, board.MainButton.Center);
			check("点击装瓶只收一个空瓶，锅里仍然有水", Drops(ModContent.ItemType<RainDraught>()) == 1 &&
				pot.Water && pot.Total == 0 && p.inventory[1].stack == 3);
			right.Fill = new JarFill(A.Life, 100);
			var stock = new StillOrder(StillOp.Supply, Recipe: rain);
			check("取料补缺只拿需要的份数，缺料时仍精确转移已有的", CrucibleNet.Request(pot, p, stock) &&
				left.Fill == default && right.Fill == new JarFill(A.Life, 96) && pot.Total == 6 && pot.Contents[A.Water] == 2);
			check("另一名玩家无法从已空的罐子重复领料", !CrucibleNet.Request(pot, p, stock) && pot.Total == 6);
			pot.Contents.Add(A.Life, 4).Add(A.Water, 6);
			Click(board, board.MainButton.Center, right: true);
			check("右键批量装两瓶，同时保留水位和所有收藏品", pot.Total == 0 && pot.Water &&
				Drops(ModContent.ItemType<RainDraught>()) == 3 && p.inventory[1].stack == 1 && p.inventory[5].stack == 13);

			pot.Contents.Add(A.Life, 9);
			check("先续满同种魔素，再分到空罐，不越过 100 点", new StillOrder(StillOp.Store, A.Life, 9).Move(pot, jars) == 9 &&
				left.Fill == new JarFill(A.Life, 5) && right.Fill == new JarFill(A.Life, 100));
			pot.Contents.Add(A.Fire, 3);
			check("满架没有合适的罐子就不动锅", new StillOrder(StillOp.Store, A.Fire, 3).Move(pot, jars) == 0 && pot.Total == 3 && far.Fill == default);
			pot.Contents.Add(A.Earth, 2);
			check("从罐子取回第三种魔素也不会破坏现有配方", new StillOrder(StillOp.Take, A.Life, 2).Move(pot, jars) == 0 && left.Fill.Amount == 5 && pot.Total == 5);
			Click(board, board.EmptyButton.Center);
			check("倒空第一击只确认", pot.Water && pot.Total == 5);
			Click(board, board.EmptyButton.Center);
			check("再次点击倒空，罐子仍原样", !pot.Water && pot.Total == 0 && left.Fill.Amount == 5);
			Storage(p, left, check);

			var brass = new BrassCrucibleTE { ID = pot.ID, Position = at, Water = true };
			Put(brass);
			brass.Contents.Add(A.Fire, 4).Add(A.Water, 8).Add(A.Life, 8);
			p.inventory[1] = new Item(ItemID.Bottle, 4);
			int mana = p.statMana;
			check("热汤和雨露都能做时，选定的雨露不会被替换", CrucibleNet.Request(brass, p, prepare) &&
				brass.Contents[A.Fire] == 4 && brass.Contents[A.Water] == 4 && brass.Contents[A.Life] == 4 &&
				p.statMana == mana - 20 && Drops(ModContent.ItemType<RainDraught>()) == 4);
			var soup = new Formula(FormulaKind.Draught, 4);
			check("换成热汤只支付热汤配方", CrucibleNet.Request(brass, p, new(StillOp.Make, Recipe: soup)) &&
				brass.Total == 0 && p.statMana == mana - 40 && Drops(ModContent.ItemType<HeartyBroth>()) == 1);
			check("陶锅不能发包越级做热汤，黄铜锅不能混出雾", !soup.Allowed(pot, p) &&
				!new Formula(FormulaKind.Fusion, 10).Allowed(brass, p));
			brass.Contents.Add(A.Order, 2);
			p.inventory[6] = new Item(ItemID.IronBar);
			p.inventory[7] = new Item(ItemID.IronBar, 2);
			check("黄铜嬗变从分散的三块铁锭取料，律与魔力只扣一次",
				CrucibleNet.Request(brass, p, new(StillOp.Make, Recipe: new Formula(FormulaKind.Metal, ItemID.IronBar))) &&
				Drops(ItemID.LeadBar) == 1 && brass.Total == 0 && p.statMana == mana - 60 && p.inventory[6].IsAir && p.inventory[7].IsAir);
			p.statMana = 0;
			brass.Contents.Add(A.Water, 4).Add(A.Life, 4);
			int count = p.inventory[1].stack;
			check("魔力不足不扣瓶也不扣魔素", !CrucibleNet.Request(brass, p, prepare) && p.inventory[1].stack == count && brass.Total == 8);
			p.statMana = 100;
			var ticket = ClientRefunds.RecordPayment(20, new[] { new Item(ItemID.Bottle) });
			int drops = Drops(ItemID.Bottle);
			ClientRefunds.Settle(ticket, 1f);
			ClientRefunds.Settle(ticket, 1f);
			check("退还重复到达只还一次本人的魔力与瓶子", p.statMana == 120 && Drops(ItemID.Bottle) == drops + 1);

			var mithril = new MithrilCrucibleTE { ID = pot.ID, Position = at, Water = true };
			Put(mithril);
			mithril.Contents.Add(A.Fire, 2).Add(A.Water, 2).Add(A.Air, 2);
			var mist = new Formula(FormulaKind.Fusion, 10);
			check("同锅有多组配对时，指定水风只融雾、留下火", CrucibleNet.Request(mithril, p, new(StillOp.Make, Recipe: mist)) &&
				mithril.Contents[mist.Key] == 3 && mithril.Contents[A.Fire] == 2 && mithril.Contents.Count == 2);
			var mercury = new Formula(FormulaKind.Draught, 5);
			check("魔化汞液要有融合能力的锅，配方只扣 3 雾", !mercury.Allowed(brass, p) && mercury.Allowed(mithril, p)
				&& CrucibleNet.Request(mithril, p, new(StillOp.Make, Recipe: mercury)) && mithril.Total == 2);

			var cauldron = new PhilosopherCauldronTE { ID = pot.ID, Position = at, Water = true };
			Put(cauldron);
			var elixir = new Formula(FormulaKind.Elixir, 0, 2);
			var gold = new Formula(FormulaKind.Metal, ItemID.SilverBar);
			ap.Initialize();
			check("借釜仍需学大业配方，非法路径不执行", !elixir.Allowed(cauldron, p) && !gold.Allowed(cauldron, p));
			ap.Unlock(M4Ids.RecipeCelestial);
			ap.Unlock(CauldronResearch.Transmute);
			ap.Unlock(M4Ids.RecipeClarity);
			foreach (var pair in elixir.Needs(cauldron).Entries)
				cauldron.Contents.Add(pair.Key, pair.Value);
			p.inventory[1] = new Item(ItemID.Bottle);
			check("三花路线能选中且一次只付这一份，非法编号不接受", elixir.BestRoute(cauldron).Variant == 2 &&
				!(elixir with { Variant = 3 }).Allowed(cauldron, p) && !new Formula(FormulaKind.Draught, -1).Allowed(cauldron, p)
				&& CrucibleNet.Request(cauldron, p, new(StillOp.Make, Recipe: elixir)) && cauldron.Total == 0 &&
				Drops(ModContent.ItemType<CelestialDraught>()) == 1);
			p.inventory[8] = new Item(ItemID.SilverBar, 10);
			cauldron.Contents.Add(A.Order, 5);
			check("点金只在贤者之釜发生，十块银锭给九块金锭", gold.Allowed(cauldron, p) &&
				CrucibleNet.Request(cauldron, p, new(StillOp.Make, Recipe: gold)) && cauldron.Total == 0 &&
				Drops(ItemID.GoldBar) == 9 && p.inventory[8].IsAir);
			BrewGeometry(check);
		}
		finally {
			foreach (var te in new TileEntity[] { pot, left, right, far }) {
				TileEntity.ByID.Remove(te.ID);
				TileEntity.ByPosition.Remove(te.Position);
			}
			(Main.netMode, Main.hardMode, NPC.downedBoss1, NPC.downedMoonlord) = (old.netMode, old.hardMode, old.downedBoss1, old.downedMoonlord);
			(p.Center, p.selectedItem, p.inventory, p.statMana, p.statManaMax2, Main.mouseItem) =
				(old.Center, old.selectedItem, old.inventory, old.statMana, old.statManaMax2, old.mouseItem);
			ap.Initialize();
			ap.LoadData(progress);
		}
	}

	private static void Storage(Player p, AspectJarTE jar, Action<string, bool> check)
	{
		var full = new JarFill(A.Void, 97);
		jar.Fill = full;
		var save = new TagCompound();
		jar.SaveData(save);
		var loaded = new AspectJarTE();
		loaded.LoadData(save);
		check("魔素罐按稳定名存读，旧空罐不造魔素", save.GetCompound("contents").GetString("aspect") == "Void" &&
			full == loaded.Fill && JarFill.Load(new TagCompound()) == default);
		var item = new AspectJarItem { Fill = full };
		var moved = new AspectJarItem();
		var packed = new TagCompound();
		item.SaveData(packed);
		moved.LoadData(packed);
		var peer = new AspectJarItem();
		using var stream = new MemoryStream();
		var writer = new BinaryWriter(stream);
		item.NetSend(writer);
		loaded.NetSend(writer);
		var command = new StillOrder(StillOp.Make, Units: 3, Recipe: new Formula(FormulaKind.Elixir, 0, 2));
		CrucibleNet.WriteOrder(writer, command);
		stream.Position = 0;
		var reader = new BinaryReader(stream);
		peer.NetReceive(reader);
		jar.Fill = default;
		jar.NetReceive(reader);
		check("搬家后的魔素、后来加入的罐子状态和配方分支都能收发", jar.Fill == full && moved.Fill == full && peer.Fill == full &&
			CrucibleNet.ReadOrder(reader) == command && stream.Position == stream.Length);
		jar.Fill = default;
		CrucibleNet.RestoreJar(p.whoAmI, jar.Position, peer.Fill);
		CrucibleNet.RestoreJar(p.whoAmI, jar.Position, new JarFill(A.Earth, 88));
		check("重新放置恢复整罐余料，迟到的第二条放置消息不能改罐", jar.Fill == full);

		var second = new Item(ItemID.Bottle);
		typeof(Item).GetProperty("ModItem").SetValue(second, moved);
		bool same = item.CanStack(second) && item.CanStackInWorld(second);
		moved.Fill = new JarFill(A.Water, full.Amount);
		check("同种同量的罐可叠放，不同魔素不会混成一堆", same && !item.CanStack(second) && !item.CanStackInWorld(second));
	}

	private static void BrewGeometry(Action<string, bool> check)
	{
		foreach (var view in new[] { new Point(640, 360), new Point(800, 475), new Point(942, 529), new Point(1920, 1080) }) {
			var b = new StillLayout(StillLayout.Bounds(view));
			bool okay = new Rectangle(0, 0, view.X, view.Y).Contains(b.Box);
			void Separate(Rectangle outer, params Rectangle[] pieces)
			{
				okay &= pieces.All(r => r.Width > 0 && r.Height > 0 && outer.Contains(r));
				for (int i = 0; i < pieces.Length; i++)
					for (int j = i + 1; j < pieces.Length; j++) okay &= !pieces[i].Intersects(pieces[j]);
			}
			Separate(b.Box, b.Head, b.Foot, b.Recipes, b.Center, b.Materials, b.Jars);
			Separate(b.Center, b.Art, b.InPot, b.Need, b.EmptyButton, b.MainButton);
			foreach (var panel in new[] { b.Materials, b.Jars })
				Separate(panel, Enumerable.Range(0, StillLayout.Columns(panel) * StillLayout.Rows(panel)).Select(i => StillLayout.Slot(panel, i)).ToArray());
			check($"炼药界面 {view.X}×{view.Y} 窗口、两行魔素、材料、罐与操作各有独立命中区", okay);
		}
	}
}
