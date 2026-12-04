using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Debug;
using ArcaneResonance.Content.Potions2;
using ArcaneResonance.Content.Ritual;
using ArcaneResonance.Content.Ritual.Anchor;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.World.NodeMove
{
	/// <summary>
	/// Debugger actions of the node line (M4 T2-D). Server / single player, DebugTools on only:
	///   节点：全套       sets the Lunatic Cultist and the Moon Lord as defeated, gives the ley pliers, the raising rite's items (anchor piles, rite core, chalk, offerings, a tier 3 crystal,
	///                    a Magma crystal that is refused) and puts a test node 3 tiles above you; in single player it also opens the notes' unlocks;
	///   节点：在头顶种一个测试节点   adds a test node (Earth, strength 200) 3 tiles above you, spacing ignored (to try the pliers anywhere);
	///   节点：令牌全部过期           makes every waiting orb run out now (the nodes fly home, the old orbs turn to empty glass);
	///   节点：补满当日移植次数       gives the 2 daily transplants back;
	///   节点：报告                   says the node count, the waiting tokens with their time left, today's count and the nodes the rite made.
	/// </summary>
	public sealed class NodeDebug : ModSystem
	{
		public override void OnModLoad()
		{
			ArcaneDebugger.RegisterAction("节点：全套（移脉钳、立枢材料、测试节点）", Kit);
			ArcaneDebugger.RegisterAction("节点：在头顶种一个测试节点", PlantTest);
			ArcaneDebugger.RegisterAction("节点：令牌全部过期（节点回原位）", ExpireAll);
			ArcaneDebugger.RegisterAction("节点：补满当日移植次数", ResetDay);
			ArcaneDebugger.RegisterAction("节点：报告（节点数、待放回表、次数）", Report);
		}

		private static void Kit(Player player)
		{
			var src = player.GetSource_Misc("ArcaneDebugger");
			NPC.downedAncientCultist = true;
			NPC.downedMoonlord = true;
			Main.hardMode = true;
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.WorldData);

			player.QuickSpawnItem(src, ModContent.ItemType<LeyPliersItem>());
			player.QuickSpawnItem(src, ModContent.ItemType<AnchorPileItem>(), 6);
			player.QuickSpawnItem(src, ModContent.ItemType<RiteCoreItem>());
			player.QuickSpawnItem(src, ModContent.ItemType<ChalkItem>(), 12);
			player.QuickSpawnItem(src, ItemID.LunarBar, 5);
			player.QuickSpawnItem(src, ModContent.ItemType<LeyStakeItem>(), 2);
			player.QuickSpawnItem(src, ModContent.ItemType<OrderDraught>());
			player.QuickSpawnItem(src, ArcaneCrystal.Make(new CrystalData(AspectRegistry.Earth, AspectRegistry.Order, 80, CrystalData.MaxGrowTier))); // fine core: the node gets Earth
			if (AspectRegistry.TryGet("Magma", out AspectDef magma))
				player.QuickSpawnItem(src, ArcaneCrystal.Make(new CrystalData(magma.Id, AspectRegistry.Order, 80, CrystalData.MaxGrowTier))); // refused: Magma is the abyss nail's core
			AddTest(player);

			string tail = "研究需自己做（多人时研究在你自己的客户端，服务器改不了）。";
			if (player.whoAmI == Main.myPlayer && Main.netMode == NetmodeID.SinglePlayer) {
				var ap = player.GetModPlayer<Common.Players.ArcanePlayer>();
				foreach (string id in NodeIds.All)
					ap.Unlock(id);
				ap.Unlock(Common.Research.ResearchIds.DiagramAnchor);
				tail = "移脉、立枢的笔记与锚定阵图已解锁。";
			}
			ArcaneDebugger.Reply(player, "节点全套：已设教徒与月总已败，发放移脉钳、立枢材料，并在头顶 3 格放了一个测试节点。" + tail
				+ "移植：站到测试节点 4 格内，拿移脉钳右键按住 3 秒，背包出现节点晶球；右键空地放下，地面要空旷、离别的节点 60 格以上、不在地狱；放不下会红字说明。"
				+ "超时：用“令牌全部过期”，节点回原位，旧晶球变空球。立枢：锚定阵图，铁桩每边 2 座、粉笔 4 枚，阵核放地球·律晶（放熔晶会被拒），仪式 90 秒；阵心离别的节点要 60 格以上。");
		}

		private static void AddTest(Player player)
		{
			int x = (int)(player.Center.X / 16f), y = (int)(player.Center.Y / 16f) - 3;
			bool ok = AuraNodeSystem.AddNode(x, y, (byte)AspectRegistry.Earth, 200, 0);
			if (!ok)
				ArcaneDebugger.Reply(player, "测试节点没放成：节点已满 120，或位置在世界边缘。");
		}

		private static void PlantTest(Player player)
		{
			AddTest(player);
			ArcaneDebugger.Reply(player, "已在头顶 3 格放一个测试节点（土，强度 200，不看间距）。");
		}

		private static void ExpireAll(Player player)
		{
			int n = NodeTokenSystem.PendingCount;
			NodeTokenSystem.ExpireAll();
			ArcaneDebugger.Reply(player, $"{n} 个待放回的节点下一刻回原位；对应的旧晶球再放会提示“灵脉已归位”。");
		}

		private static void ResetDay(Player player)
		{
			NodeTokenSystem.ResetDay();
			ArcaneDebugger.Reply(player, "当日移植次数已清零（共 2 次）。");
		}

		private static void Report(Player player)
		{
			string tokens = "";
			foreach (NodeToken t in NodeTokenSystem.Pending)
				tokens += $" [令牌 {t.Id}：原位 {t.X},{t.Y}，强度 {t.Strength}→{t.NewStrength}，剩 {t.TicksLeft / 60} 秒]";
			ArcaneDebugger.Reply(player, $"节点 {AuraNodeSystem.Nodes.Count} 个（上限 {AuraNodeSystem.MaxNodes}），待放回 {NodeTokenSystem.PendingCount} 个{tokens}；"
				+ $"今日已移植 {NodeTokenSystem.MovesToday}/{NodeTokenSystem.MovesPerDay}；立枢已造 {NodeTokenSystem.Created}/{NodeTokenSystem.MaxCreated}。");
		}
	}
}
