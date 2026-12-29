using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Aura;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Debug;
using ArcaneResonance.Content.Mana;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.World.Tuning
{
	/// <summary>
	/// Debugger actions of T2-A (round3-plan 2.1), registered through <see cref="ArcaneDebugger.RegisterAction"/>. They run on the server or single player,
	/// only with DebugTools on.
	///   调律：全套          world to "Plantera down" (stage H3), a composite node (Life + Void) next to you, towers, pools, the deep ring, crystals;
	///                       in single player also unlocks the three research ids. It then runs the node save self-check.
	///   调律：立即跑一步    runs one beam aura step and one ore step now (the budget of 20 a day per tower still holds).
	///   调律：节点存读档自检 writes every node the way the world save does, reads it back, and says how many came back different.
	/// </summary>
	public sealed class TuningDebug : ModSystem
	{
		public override void OnModLoad()
		{
			ArcaneDebugger.RegisterAction("调律：全套（世纪花后进度、复合节点、调律塔、魔力池、深池环、晶体）", Kit);
			ArcaneDebugger.RegisterAction("调律：立即跑一步（塔光线灵气 + 矿石再生）", StepNow);
			ArcaneDebugger.RegisterAction("调律：节点存读档自检（复合倾向）", NodeCheck);
		}

		private static void Kit(Player player)
		{
			var src = player.GetSource_Misc("ArcaneDebugger");
			Main.hardMode = true;
			NPC.downedMechBoss1 = NPC.downedMechBoss2 = NPC.downedMechBoss3 = NPC.downedMechBossAny = true;
			NPC.downedPlantBoss = true;
			NPC.downedSlimeKing = NPC.downedBoss1 = NPC.downedBoss2 = NPC.downedBoss3 = true;
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.WorldData);

			// A composite node (Life + Void = Decay) 6 tiles above you: the tower tendency and the save check use it. Stand near it to put towers within 8 tiles.
			string nodeText = "没放节点（太近或已满）。";
			AspectDef decay = AspectRegistry.Combine(AspectRegistry.Life, AspectRegistry.Void);
			if (decay != null) {
				int nx = (int)(player.Center.X / 16f), ny = (int)(player.Center.Y / 16f) - 6;
				nodeText = AuraNodeSystem.AddNode(nx, ny, (byte)decay.Id, 200) ? $"已在你头顶 6 格（{nx},{ny}）放了复合节点“{decay.DisplayName.Value}”。" : nodeText;
			}

			player.QuickSpawnItem(src, ModContent.ItemType<TuningTowerItem>(), 4);
			player.QuickSpawnItem(src, ModContent.ItemType<ManaPoolItem>(), 2);
			player.QuickSpawnItem(src, ModContent.ItemType<DeepPoolUpgrade>(), 1);
			player.QuickSpawnItem(src, ModContent.ItemType<ManaBloomSeeds>(), 6);
			player.QuickSpawnItem(src, ItemID.ClayPot, 6);
			player.QuickSpawnItem(src, ItemID.DirtBlock, 30);
			player.QuickSpawnItem(src, ItemID.StoneBlock, 100);
			player.QuickSpawnItem(src, ItemID.SoulofNight, 3);
			player.QuickSpawnItem(src, ModContent.ItemType<DiviningRod>());
			// Crystals: Life + Void (a pair that makes a composite), Fire alone, both tier 3.
			player.QuickSpawnItem(src, ArcaneCrystal.Make(new CrystalData(AspectRegistry.Life, AspectRegistry.Void, 80, 3), 2));
			player.QuickSpawnItem(src, ArcaneCrystal.Make(new CrystalData(AspectRegistry.Fire, AspectRegistry.None, 80, 3), 2));
			player.QuickSpawnItem(src, ArcaneCrystal.Make(new CrystalData(AspectRegistry.Order, AspectRegistry.None, 80, 2), 1));

			string tail = "研究需自己做（多人时研究在你自己的客户端，服务器改不了）。";
			if (player.whoAmI == Main.myPlayer && Main.netMode == NetmodeID.SinglePlayer) {
				ArcanePlayer ap = player.GetModPlayer<ArcanePlayer>();
				foreach (string id in TuningResearch.All)
					ap.Unlock(id);
				tail = "三条研究（塔、调谐池、深池）已解锁。";
			}
			int bad = AuraNodeSystem.RoundTripMismatches(out int composite);
			ArcaneDebugger.Reply(player, "调律全套：已设世纪花后进度并发放物品。" + nodeText + tail + $"节点存读档自检：{AuraNodeSystem.Nodes.Count} 个节点，其中复合 {composite} 个，读回不一致 {bad} 个。"
				+ "把两座塔立在同一节点 8 格内，拿暗影之魂右键其中一座引来不谐潮。右键塔或魔力池能放入晶体。");
		}

		private static void StepNow(Player player)
		{
			TuningNetwork.DebugStep();
			ArcaneDebugger.Reply(player, "已跑一步：塔光线下的格灵气上限抬高 2，每条光线试转 1 格矿石（每塔每日 ≤ 20）。");
		}

		private static void NodeCheck(Player player)
		{
			int bad = AuraNodeSystem.RoundTripMismatches(out int composite);
			ArcaneDebugger.Reply(player, $"节点存读档自检：{AuraNodeSystem.Nodes.Count} 个节点，复合 {composite} 个，读回不一致 {bad} 个。");
		}
	}
}
