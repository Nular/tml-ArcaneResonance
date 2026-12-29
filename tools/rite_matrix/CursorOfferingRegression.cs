using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using ArcaneResonance.Common;
using ArcaneResonance.Common.Net;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Codex;
using ArcaneResonance.Content.Mana;
using ArcaneResonance.Content.Ritual;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

internal static partial class FirstStepsRegression
{
	// Use the two lamps, live pool and registered offerings from Calling.
	private static void CursorOfferings(RiteCoreTE altar, Player p, Action<string, bool> check)
	{
		var old = (p.inventory, p.selectedItem, p.Center, Main.mouseItem, Main.keyState, Main.invasionType, Main.chatMonitor);
		TileEntity.ByPosition.TryGetValue(altar.Position, out var previous);
		var seed = ModContent.GetInstance<ManaBloomSeeds>();
		var herb = BiomeHerbs.Get("Smokedew").Herb;
		var ray = RiteRecipes.Get(RiteKind.CallRay);
		var bill = new RiteBill(ray.Offerings());
		void Hold(ModItem offering, int count = 1)
		{
			p.selectedItem = 58;
			Main.mouseItem = new Item(offering.Type, count);
			typeof(Item).GetProperty("ModItem").SetValue(Main.mouseItem, offering);
			p.inventory[58] = Main.mouseItem.Clone();
		}
		void Click(bool cycle = false)
		{
			Main.keyState = cycle ? new KeyboardState(Keys.LeftControl) : default;
			RitualNet.ClientInteract(altar, p);
		}

		try {
			p.inventory = Enumerable.Range(0, 59).Select(_ => new Item()).ToArray();
			p.Center = altar.Center;
			TileEntity.ByPosition[altar.Position] = altar;
			Main.chatMonitor = new VisitorChat();
			new RitualNet().ClearWorld();
			Hold(seed, 3);
			var other = new Player { whoAmI = (p.whoAmI + 1) % Main.maxPlayers, selectedItem = 58 };
			other.inventory[58] = Main.mouseItem.Clone();
			check("其他玩家不能支付本地光标上的祭品，也不认自己的第 58 格副本",
				!bill.TryPay(other) && other.inventory[58].stack == 3 && Main.mouseItem.stack == 3);
			var large = new RiteBill(new[] { (seed.Type, 4) });
			check("整叠种子拿上光标只算一次，差一颗不会从第 58 格副本补齐", large.Missing(p).Single() == (seed.Type, 1)
				&& !large.TryPay(p) && Main.mouseItem.stack == 3 && p.inventory[58].stack == 3);
			p.inventory[2] = new Item(seed.Type, 4);
			check("同种祭品先扣真光标，再从背包补足", bill.TryPay(p) && Main.mouseItem.stack == 2 && p.inventory[2].stack == 4 &&
				large.TryPay(p) && Main.mouseItem.IsAir && p.inventory[2].stack == 2 && p.inventory[58].stack == 3 &&
				HeldItems.Real(p).IsAir && RiteBill.Count(p, seed.Type) == 2);
			p.inventory[2] = new Item();
			Hold(seed);
			p.inventory[3] = new Item(herb.Type);
			var pool = TileEntity.ByID.Values.OfType<ManaPoolTE>().Single();
			TileEntity.ByID.Remove(pool.ID);
			try {
				var blocked = Inspect(altar, p);
				Click();
				check("手拿种子但缺魔力池，就提示缺池，不改召灯蛾", blocked.Recipe == ray && blocked.Block == RiteBlock.WrongConditions &&
					!altar.Running && Main.mouseItem.stack == 1 && p.inventory[3].stack == 1);
			}
			finally {
				TileEntity.ByID[pool.ID] = pool;
			}
			var selection = Inspect(altar, p);
			check("背包还带烟露草，手里唯一一颗种子先选汲星鳐，两个选项都能切换",
				selection.Recipe == ray && selection.Block == RiteBlock.None && selection.Choices == 2);
			var cp = new CodexPlayer();
			cp.LoadData(new TagCompound { [CodexPlayer.SaveKey] = new TagCompound {
				["ver"] = 1, ["open"] = new List<string> { "rite.ray" }
			} });
			bool Shows(string count) => CodexPanel.BuildBlocks(CodexRegistry.Get("rite.ray"), p, cp)
				.Any(b => b.Text?.Contains("  " + count + "/1") == true);
			check("图录祭品栏只算光标实物", Shows("1"));

			Click();
			check("首次右键预览不扣手中和背包的祭品", !altar.Running && Main.mouseItem.stack == 1 && p.inventory[3].stack == 1);
			Click();
			check("单机第二次右键起阵只扣种子，保留烟露草和第 58 格副本", altar.Running && altar.Recipe == ray.Kind &&
				altar.BillMatches(ray.Offerings().ToArray()) && Main.mouseItem.IsAir && p.inventory[58].stack == 1 && p.inventory[3].stack == 1 && Shows("0"));
			WithDrops(() => {
				Main.invasionType = 1;
				altar.Progress = ray.DurationTicks - 1;
				altar.Update();
				altar.Update();
				Main.invasionType = 0;
				check("收阵前入侵打断唤灵，只退一颗已付种子，烟露草保持原数", !altar.Running && !altar.PendingRefund &&
					Drops(seed.Type) == 1 && Drops(herb.Type) == 0 && p.inventory[3].stack == 1);
			});

			Hold(herb);
			p.inventory[3] = new Item(seed.Type);
			Click();
			Hold(seed);
			p.inventory[3] = new Item(herb.Type);
			Click();
			check("确认前交换手中祭品，先重看新预览，背包和手上都没扣", !altar.Running && p.inventory[3].stack == 1 && Main.mouseItem.stack == 1);
			Click(true);
			Click();
			check("继续拿着种子按 Ctrl 切到灯蛾，松开确认只扣背包烟露草", altar.Running && altar.Recipe == RiteKind.CallMoth &&
				p.inventory[3].IsAir && Main.mouseItem.stack == 1);
			altar.Settle(altar.RecipeDef, p, RiteResult.Refused);
			WithDrops(() => CursorClient(p, seed.Type, () => Click(), check));
		}
		finally {
			new RitualNet().ClearWorld();
			if (previous == null)
				TileEntity.ByPosition.Remove(altar.Position);
			else
				TileEntity.ByPosition[altar.Position] = previous;
			(p.inventory, p.selectedItem, p.Center, Main.mouseItem, Main.keyState, Main.invasionType, Main.chatMonitor) = old;
		}
	}

	// Capture the real start ticket over the same in-memory socket used by ComboNet.
	private static void CursorClient(Player p, int type, Action click, Action<string, bool> check)
	{
		const BindingFlags nonpublic = BindingFlags.Static | BindingFlags.NonPublic;
		Mod mod = ModContent.GetInstance<global::ArcaneResonance.ArcaneResonance>();
		var id = typeof(Mod).GetField("netID", BindingFlags.Instance | BindingFlags.NonPublic);
		var net = typeof(Mod).Assembly.GetType("Terraria.ModLoader.ModNet");
		var mods = net.GetField("netMods", nonpublic);
		var diagnostics = net.GetProperty("ModNetDiagnosticsUI", nonpublic);
		var old = (Main.netMode, Netplay.Connection.Socket, NetMessage.buffer[256], mod.NetID, mods.GetValue(null), diagnostics.GetValue(null));
		var wire = new Wire();
		try {
			id.SetValue(mod, (short)0);
			mods.SetValue(null, new[] { mod });
			net.GetMethod("SetModNetDiagnosticsUI", nonpublic).Invoke(null, new object[] { new[] { mod } });
			Netplay.Connection.Socket = wire;
			NetMessage.buffer[256] = new MessageBuffer();
			Main.netMode = NetmodeID.MultiplayerClient;
			click();
			click();
			var packet = wire.Sent.SingleOrDefault(q => q[2] == 250 && q[4] == (byte)RitualMsg.StartRequest);
			byte ticket = packet?[9] ?? 0;
			check("联机客户端只扣光标一次，发一张汲星鳐票据", ticket != 0 && packet[10] == (byte)RiteKind.CallRay
				&& Main.mouseItem.IsAir && p.inventory[58].stack == 1 && RiteBill.Count(p, type) == 0);
			ClientRefunds.Settle(ticket, 1f);
			ClientRefunds.Settle(ticket, 1f);
			check("同一张拒绝票据回执两次，只退一颗光标祭品", Drops(type) == 1 && Main.mouseItem.IsAir);
		}
		finally {
			(Main.netMode, Netplay.Connection.Socket, NetMessage.buffer[256]) = (old.netMode, old.Socket, old.Item3);
			id.SetValue(mod, old.NetID);
			mods.SetValue(null, old.Item5);
			diagnostics.SetValue(null, old.Item6);
		}
	}
}