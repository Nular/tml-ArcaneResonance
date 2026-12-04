using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Debug;
using ArcaneResonance.Content.Research.Dualism;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.Withering
{
	/// <summary>
	/// 枯荣轮转 debugger actions (round3-plan 2.3 step 8), registered through <see cref="ArcaneDebugger.RegisterAction"/>. They run on the server
	/// or single player, only with DebugTools on.
	///   枯荣全套          sets the world to "any mechanical boss down", gives the herbs, the crystal, the diagram and the offerings, and
	///                      (single player only: research lives on the player's own client) finishes the note and the diagram research;
	///   枯荣：只给研究点   gives research points for the note, without unlocking anything, to try the note board at the table.
	/// </summary>
	public sealed class WitheringDebug : ModSystem
	{
		public override void OnModLoad()
		{
			ArcaneDebugger.RegisterAction("枯荣：全套（机械 Boss 进度、两亲本、枯荣花、生·虚晶、阵、祭品）", Kit);
			ArcaneDebugger.RegisterAction("枯荣：只给研究点（试晨昏二分，不解锁）", Points);
		}

		private static void Kit(Player player)
		{
			var src = player.GetSource_Misc("ArcaneDebugger");
			Main.hardMode = true;
			NPC.downedMechBoss1 = true;
			NPC.downedMechBossAny = true;
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.WorldData);

			// The two parents as seeds (藤心 x 蚀心苔 makes the withering herb), plus three herbs of the cross itself for the offering.
			player.QuickSpawnItem(src, BiomeHerbs.Get("Vineheart").Seeds.Type, 3);
			player.QuickSpawnItem(src, BiomeHerbs.Get("Gloommoss").Seeds.Type, 3);
			player.QuickSpawnItem(src, BiomeHerbs.Get("Witherbloom").Herb.Type, 3);
			player.QuickSpawnItem(src, ItemID.ClayPot, 2);
			player.QuickSpawnItem(src, ItemID.DirtBlock, 20);

			// The life-void crystal (tier 3) as the core, and a seed to try the growth rule at a jungle edge.
			var core = new Item(ModContent.ItemType<ArcaneCrystal>());
			((ArcaneCrystal)core.ModItem).SetData(WitheringSigil.Perfect.Core);
			player.QuickSpawnItem(src, core);
			player.QuickSpawnItem(src, ModContent.ItemType<CrystalSeed>(), 2);

			// The diagram: rock pedestals (2 per side, a few spare), the core block, chalk, and the other offerings.
			player.QuickSpawnItem(src, ModContent.ItemType<StonePedestalItem>(), 6);
			player.QuickSpawnItem(src, ModContent.ItemType<RiteCoreItem>());
			player.QuickSpawnItem(src, ModContent.ItemType<ChalkItem>(), 10);
			player.QuickSpawnItem(src, ItemID.ChlorophyteBar, 5);
			player.QuickSpawnItem(src, ModContent.ItemType<Potions2.BoneDraught>());

			string tail = "研究需自己做（多人时研究在你自己的客户端，服务器改不了）。";
			if (player.whoAmI == Main.myPlayer && Main.netMode == NetmodeID.SinglePlayer) {
				var ap = player.GetModPlayer<Common.Players.ArcanePlayer>();
				foreach (string id in DualismResearch.All)
					ap.Unlock(id);
				ap.Unlock(ResearchIds.DiagramDomain);
				ap.Unlock(ResearchIds.CrystalSeed);
				tail = "笔记“晨昏二分”和领域阵图已解锁。";
			}
			ArcaneDebugger.Reply(player, "枯荣全套：已设机械 Boss 进度并发放物品。" + tail + "去地下丛林布阵（重岩基座每侧 2 座，粉笔 6 枚），再召唤世纪之花。");
		}

		private static void Points(Player player)
		{
			if (Main.netMode != NetmodeID.SinglePlayer) {
				ArcaneDebugger.Reply(player, "多人时研究点在你自己的客户端，服务器改不了：请用观测棱镜扫描，或用单人档测试。");
				return;
			}
			var ap = player.GetModPlayer<Common.Players.ArcanePlayer>();
			ap.AspectPoints.Add(AspectRegistry.Life, 20);
			ap.AspectPoints.Add(AspectRegistry.Void, 20);
			ap.AspectPoints.Add(AspectRegistry.Order, 20);
			ap.AspectPoints.Add(AspectRegistry.Earth, 20);
			ap.AspectPoints.Add(AspectRegistry.Air, 20);
			Main.hardMode = true;
			NPC.downedMechBoss1 = NPC.downedMechBossAny = true;
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.WorldData);
			ArcaneDebugger.Reply(player, "已给 生/虚/律/土/风 各 20 研究点，并设机械 Boss 进度。去研究桌做“晨昏二分”。");
		}
	}
}
