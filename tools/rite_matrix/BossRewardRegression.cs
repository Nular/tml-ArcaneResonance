using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.BossRewards;
using ArcaneResonance.Content.Visitors.Curator;
using ArcaneResonance.Content.Visitors.Moth;
using ArcaneResonance.Content.Visitors.Ray;
using ArcaneResonance.Content.World.DiscordTide;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent.Events;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.Utilities;

internal static class BossRewardRegression
{
	internal static DropPerPlayerOnThePlayer ClassicMaterial(NPCLoot loot) =>
		loot.Get(false).OfType<LeadingConditionRule>().Single().ChainedRules
			.Select(link => link.RuleToChain).OfType<DropPerPlayerOnThePlayer>().Single();

	// Keep the game methods that build the real DropAttemptInfo and roll the loose coins.
	private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
	private static readonly MethodInfo DropItems = typeof(NPC).GetMethod("NPCLoot_DropItems", Hidden);
	private static readonly MethodInfo DropMoney = typeof(NPC).GetMethod("NPCLoot_DropMoney", Hidden);

	private static int Count(int id) => Main.item.Where(i => i.active && i.type == id).Sum(i => i.stack);
	private static int Money => Count(ItemID.CopperCoin) + Count(ItemID.SilverCoin) * 100 +
		Count(ItemID.GoldCoin) * 10000 + Count(ItemID.PlatinumCoin) * 1000000;

	private static void ClearDrops()
	{
		foreach (var item in Main.item)
			item.active = false;
	}

	private record Fight(string Name, ModNPC Boss, int NpcId, ModItem Bag, int BagId, BossRelic Relic, int RelicId, int Material, int Potion);

	internal static void Run(Action<string, bool> check)
	{
		var old = (Main.player, Main.npc, Main.projectile, Main.item, Main.myPlayer, Main.dedServ, Main.netMode,
			Main.rand, Main.GameMode, Main.ItemDropSolver, LanternNight.NextNightIsLanternNight);
		var previous = new TagCompound();
		var victories = new BossVictories();
		victories.SaveWorldData(previous);
		var slots = new Dictionary<PropertyInfo, object>();
		var bags = new List<(int id, bool boss, bool early, int research)>();
		void Register(object mod)
		{
			var slot = typeof(ModContent).Assembly.GetType("Terraria.ModLoader.ContentInstance`1")
				.MakeGenericType(mod.GetType()).GetProperty("Instance", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			slots.Add(slot, slot.GetValue(null));
			slot.SetValue(null, mod);
		}
		void Bind(ModItem mod, int id)
		{
			Register(mod);
			typeof(ModType<Item>).GetProperty("Entity").SetValue(mod, new Item { type = id, stack = 1 });
		}

		// In the external harness vanilla slots stand in for registered mod IDs. As in tML,
		// the NPC and bag databases are built once and reused while the world difficulty changes.
		Fight[] fights = {
			new("灯蛾", new TwinbloomMoth(), NPCID.KingSlime, new TwinbloomBag(), ItemID.RedBrick, new TwinbloomRelic(), ItemID.DirtBlock, ItemID.Moonglow, ItemID.LesserHealingPotion),
			new("汲星鳐", new StarwellRay(), NPCID.EyeofCthulhu, new StarwellBag(), ItemID.BlueBrick, new StarwellRelic(), ItemID.StoneBlock, ItemID.SharkFin, ItemID.HealingPotion),
			new("馆长", new MisboundCurator(), NPCID.QueenBee, new CuratorBag(), ItemID.GreenBrick, new CuratorRelic(), ItemID.ClayBlock, ItemID.Book, ItemID.GreaterHealingPotion),
			new("走调者", new OffKeyOne(), NPCID.Nymph, new OffKeyBag(), ItemID.PinkBrick, new OffKeyRelic(), ItemID.SiltBlock, ItemID.Amethyst, ItemID.GreaterHealingPotion),
		};
		try {
			Main.myPlayer = 0;
			Main.dedServ = true;
			Main.netMode = NetmodeID.SinglePlayer;
			Main.GameMode = 0;
			Main.rand = new UnifiedRandom(12829);
			Main.player = Enumerable.Repeat(new Player(), Main.maxPlayers + 1).ToArray();
			Main.item = Enumerable.Range(0, Main.maxItems + 1).Select(i => new Item { whoAmI = i }).ToArray();
			Main.npc = Enumerable.Range(0, Main.maxNPCs + 1).Select(i => new NPC { whoAmI = i }).ToArray();
			Main.projectile = Enumerable.Range(0, Main.maxProjectiles + 1).Select(i => new Projectile { whoAmI = i }).ToArray();
			var player = Main.player[0] = new Player { active = true, whoAmI = 0, Center = new Vector2(1584, 960) };
			var db = new ItemDropDatabase();
			Main.ItemDropSolver = new ItemDropResolver(db);
			Bind(new TwinBud(), ItemID.Moonglow);
			Bind(new TideBladder(), ItemID.SharkFin);
			Bind(new CarbonLeaf(), ItemID.Book);
			Bind(new OffKeyShard(), ItemID.Amethyst);
			Bind(new EmberbloomSeeds(), ItemID.FireblossomSeeds);
			Bind(new RainlilySeeds(), ItemID.WaterleafSeeds);
			Bind(new CrystalSeed(), ItemID.Acorn);
			var statue = new BossRelicTile();
			typeof(ModBlockType).GetProperty("Type").SetValue(statue, (ushort)TileID.Statues);
			Register(statue);

			for (int i = 0; i < fights.Length; i++) {
				var f = fights[i];
				Register(f.Boss);
				var body = Main.npc[i];
				body.type = body.netID = f.NpcId;
				typeof(ModType<NPC>).GetProperty("Entity").SetValue(f.Boss, body);
				typeof(NPC).GetProperty("ModNPC").SetValue(body, f.Boss);
				f.Boss.SetDefaults();
				body.Center = player.Center;
				body.active = body.playerInteraction[0] = true;
				Bind(f.Bag, f.BagId);
				Bind(f.Relic, f.RelicId);
				bags.Add((f.BagId, ItemID.Sets.BossBag[f.BagId], ItemID.Sets.PreHardmodeLikeBossBag[f.BagId], f.Bag.Item.ResearchUnlockCount));
				f.Bag.SetStaticDefaults();
				f.Bag.SetDefaults();
				f.Relic.SetDefaults();
				f.Boss.ModifyNPCLoot(new NPCLoot(f.NpcId, db));
				f.Bag.ModifyItemLoot(new ItemLoot(f.BagId, db));
				int potion = -1;
				f.Boss.BossLoot(ref potion);
				check(f.Name + "使用首领头像、通用血条和对应阶段的治疗药水", body.boss && potion == f.Potion &&
					f.Boss.GetType().IsDefined(typeof(AutoloadBossHead)) && body.BossBar == null);
				check(f.Name + "宝藏袋可开启，遗物按独立样式放置", ItemID.Sets.BossBag[f.BagId] &&
					ItemID.Sets.PreHardmodeLikeBossBag[f.BagId] == (i < 2) && f.Bag.CanRightClick() &&
					f.Bag.Item.expert && f.Bag.Item.consumable && f.Relic.Item.master &&
					f.Relic.Item.createTile == statue.Type && f.Relic.Item.placeStyle == i);
			}
			foreach (Fight f in fights)
				Drops(f, db, player, check);
			FirstStepsRegression.BossBagPackets(fights[0].Boss.NPC, fights[0].BagId, check);
			World(fights, victories, check);
		}
		finally {
			foreach (var b in bags) {
				ItemID.Sets.BossBag[b.id] = b.boss;
				ItemID.Sets.PreHardmodeLikeBossBag[b.id] = b.early;
				new Item { type = b.id, ResearchUnlockCount = b.research };
			}
			foreach (var pair in slots)
				pair.Key.SetValue(null, pair.Value);
			victories.LoadWorldData(previous);
			(Main.player, Main.npc, Main.projectile, Main.item, Main.myPlayer, Main.dedServ, Main.netMode,
				Main.rand, Main.GameMode, Main.ItemDropSolver, LanternNight.NextNightIsLanternNight) = old;
		}
	}

	private static void Drops(Fight f, ItemDropDatabase db, Player player, Action<string, bool> check)
	{
		NPC npc = f.Boss.NPC;
		float purse = npc.value;
		var coins = db.GetRulesForItemID(f.BagId).OfType<CoinsRule>().Single();
		bool KeyDrop() => f.Boss is OffKeyOne ? Count(f.Material) is >= 14 and <= 20 : Count(f.Material) == 1;
		bool Seeds() => Count(ItemID.FireblossomSeeds) is >= 2 and <= 4 && Count(ItemID.WaterleafSeeds) is >= 2 and <= 4;
		bool Kit() => f.Boss switch {
			TwinbloomMoth => Seeds() && Count(ItemID.BottledWater) == 1 && Count(ItemID.Chain) == 1,
			StarwellRay => Count(ItemID.Bottle) == 1 && Count(ItemID.FallenStar) == 1,
			MisboundCurator => Count(ItemID.Silk) == 3 && Count(ItemID.Chain) == 1,
			_ => Count(ItemID.Acorn) == 1
		};
		foreach (int mode in new[] { 0, 1, 2 }) {
			Main.GameMode = mode;
			ClearDrops();
			npc.value = purse;
			DropItems.Invoke(npc, new object[] { player });
			DropMoney.Invoke(npc, new object[] { player });
			if (mode == 0) {
				check(f.Name + "普通直接掉材料和钱，不出袋或遗物", KeyDrop() && (f.Boss is not TwinbloomMoth || Seeds()) &&
					npc.value == purse && Money > 0 && Count(f.BagId) == 0 && Count(f.RelicId) == 0);
				continue;
			}
			string label = f.Name + (mode == 1 ? "专家" : "大师");
			check(label + "掉一个宝藏袋，不另掉材料或钱，遗物只在大师掉一件", Count(f.BagId) == 1 && Count(f.Material) == 0 &&
				Count(ItemID.FireblossomSeeds) + Count(ItemID.WaterleafSeeds) == 0 && npc.value == 0 && Money == 0 &&
				Count(f.RelicId) == (mode == 2 ? 1 : 0));
			ClearDrops();
			player.OpenBossBag(f.BagId);
			check(label + "开袋给一份原材料、配套辅材和一次金币，不重复遗物", KeyDrop() && Kit() &&
				Count(f.RelicId) == 0 && Money > 0 && coins.value > 0 && coins.withRandomBonus);
		}
	}

	private static void World(Fight[] fights, BossVictories victories, Action<string, bool> check)
	{
		int Flags() => (BossVictories.DownedTwinbloomMoth ? 1 : 0) | (BossVictories.DownedStarwellRay ? 2 : 0) |
			(BossVictories.DownedMisboundCurator ? 4 : 0) | (BossVictories.DownedOffKeyOne ? 8 : 0);
		victories.ClearWorld();
		victories.LoadWorldData(new TagCompound());
		check("旧世界尚未记下任何首胜", Flags() == 0);
		for (int i = 0; i < fights.Length; i++) {
			LanternNight.NextNightIsLanternNight = false;
			fights[i].Boss.OnKill();
			bool first = LanternNight.NextNightIsLanternNight;
			LanternNight.NextNightIsLanternNight = false;
			fights[i].Boss.OnKill();
			check(fights[i].Name + "首胜触发灯笼夜，重复击败不触发", Flags() == (1 << (i + 1)) - 1 &&
				first && !LanternNight.NextNightIsLanternNight);
		}
		var saved = new TagCompound();
		victories.SaveWorldData(saved);
		victories.ClearWorld();
		victories.LoadWorldData(saved);
		check("四位首领的击败记录可在世界重载后读回", Flags() == 15);
		using var stream = new MemoryStream();
		using var writer = new BinaryWriter(stream);
		victories.NetSend(writer);
		stream.Position = 0;
		victories.ClearWorld();
		victories.NetReceive(new BinaryReader(stream));
		check("后加入的玩家从世界数据收到首胜记录", Flags() == 15 && stream.Position == stream.Length);
	}
}

internal static partial class FirstStepsRegression
{
	internal static void BossBagPackets(NPC moth, int bag, Action<string, bool> check)
	{
		var clients = (RemoteClient[])Netplay.Clients.Clone();
		var buffers = (MessageBuffer[])NetMessage.buffer.Clone();
		var timers = (int[])Main.timeItemSlotCannotBeReusedFor.Clone();
		try {
			Main.netMode = NetmodeID.Server;
			Main.GameMode = 2;
			Array.Fill(Netplay.Clients, new RemoteClient());
			Array.Fill(NetMessage.buffer, new MessageBuffer());
			var wires = new[] { new Wire(), new Wire(), new Wire() };
			for (int i = 0; i < wires.Length; i++) {
				NetMessage.buffer[i] = new MessageBuffer { broadcast = true };
				Netplay.Clients[i] = new RemoteClient { Socket = wires[i], State = 10 };
				Main.player[i] = new Player { active = true, whoAmI = i, Center = moth.Center };
				moth.playerInteraction[i] = i < 2;
			}
			var info = new DropAttemptInfo { npc = moth, player = Main.LocalPlayer, rng = Main.rand, IsExpertMode = true, IsMasterMode = true };
			Main.ItemDropSolver.TryDropping(info);
			int Bags(Wire wire) => wire.Sent.Count(p => p[2] == MessageID.InstancedItem &&
				Main.item[BitConverter.ToInt16(p, 3)].type == bag);
			check("大师灯蛾的专属袋子只发给参战者，每人一包，旁观者没有", Bags(wires[0]) == 1 && Bags(wires[1]) == 1 && Bags(wires[2]) == 0);
		}
		finally {
			Main.netMode = NetmodeID.SinglePlayer;
			clients.CopyTo(Netplay.Clients, 0);
			buffers.CopyTo(NetMessage.buffer, 0);
			timers.CopyTo(Main.timeItemSlotCannotBeReusedFor, 0);
		}
	}
}
