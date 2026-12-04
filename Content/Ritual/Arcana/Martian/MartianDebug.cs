using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Debug;
using ArcaneResonance.Content.Ritual.Arcana.VeinChain;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.Martian
{
	/// <summary>
	/// 磁乱结界 debugger actions (M4 plan 2.6; registered through <see cref="ArcaneDebugger.RegisterAction"/>). Server / single player, DebugTools on only:
	///   磁乱：全套              sets hard mode, Golem down; gives the core (a crystal that matches this world's officer signature, and a second that matches one aspect), the chain
	///                           stakes, the rite core, chalk and the offerings; in single player it also opens the seal diagram and the arcanum.
	///   磁乱：送到高空          single player: puts the player in the middle of the world, 20 tiles above half of the surface depth, on a floor of 24 stone slabs, so the site holds
	///                           (the core must be above half of the surface depth); on a server it says how to find a place.
	///   磁乱：开火星暴乱并召军官和飞碟  starts the Martian Madness if none runs and makes an officer and a saucer next to the player, so the ward wakes and the counter lands at once.
	/// </summary>
	public sealed class MartianDebug : ModSystem
	{
		public override void OnModLoad()
		{
			ArcaneDebugger.RegisterAction("磁乱：全套（阵核、锁链桩、祭品）", Kit);
			ArcaneDebugger.RegisterAction("磁乱：送到高空（阵心要高于地表深度的一半）", ToSky);
			ArcaneDebugger.RegisterAction("磁乱：开火星暴乱并召军官和飞碟（镇印在 120 格内醒来）", Summon);
		}

		private static void Kit(Player player)
		{
			var src = player.GetSource_Misc("ArcaneDebugger");
			Main.hardMode = true;
			NPC.downedPlantBoss = true;
			NPC.downedGolemBoss = true;
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.WorldData);

			var core = new Item(ModContent.ItemType<ArcaneCrystal>());
			((ArcaneCrystal)core.ModItem).SetData(ArcanaAspects.PerfectCore(MagnetChaosRite.SignatureNpc, AspectRegistry.Chaos, AspectRegistry.Order));
			player.QuickSpawnItem(src, core);
			player.QuickSpawnItem(src, ArcaneCrystal.Make(new Common.Data.CrystalData(AspectRegistry.Order, AspectRegistry.Water, 80, Common.Data.CrystalData.MaxGrowTier))); // one aspect: a residual ward
			player.QuickSpawnItem(src, ModContent.ItemType<ChainStakeItem>(), 6);
			player.QuickSpawnItem(src, ModContent.ItemType<RiteCoreItem>());
			player.QuickSpawnItem(src, ModContent.ItemType<ChalkItem>(), 12);
			foreach ((int type, int stack) in MagnetChaosRite.Offerings())
				player.QuickSpawnItem(src, type, stack);

			string tail = "研究需自己做（多人时研究在你自己的客户端，服务器改不了）：扫描一次火星探测器，再学封锁阵图。";
			if (player.whoAmI == Main.myPlayer && Main.netMode == NetmodeID.SinglePlayer) {
				var ap = player.GetModPlayer<Common.Players.ArcanePlayer>();
				ap.Unlock(R4aResearchIds.DiagramSeal);
				ap.Unlock(MagnetChaosRite.ArcanumId);
				tail = "封锁阵图和秘仪“磁乱结界”已解锁。";
			}
			ArcaneDebugger.Reply(player, "磁乱全套：已设肉后、世纪之花与石巨人已败，并发放物品。" + tail
				+ "布阵要在高处（阵心高于地表深度的一半，天空岛上可以；先用“送到高空”）：锁链桩每边 2 座，粉笔 8 枚，仪式 60 秒。"
				+ "阵布好后用“开火星暴乱并召军官和飞碟”：镇印醒来，150 秒内火星小怪慢 15%；军官和飞碟核心上克制，军官的护盾被打掉后约一半不再回来，飞碟慢两成。");
		}

		private static void ToSky(Player player)
		{
			if (Main.netMode != NetmodeID.SinglePlayer) {
				ArcaneDebugger.Reply(player, "多人里请自己走到高处：阵心的格子要比地表深度的一半更高（天空岛或很高的塔）。");
				return;
			}
			int x = Main.maxTilesX / 2;
			int y = (int)(Main.worldSurface * 0.5) - 20;
			if (y < 40)
				y = 40;
			player.Teleport(new Vector2(x * 16f, y * 16f), 1);
			// A floor to stand and build on: 24 stone blocks under the player, so the diagram has ground (the debugger's own, not worldgen).
			for (int dx = -12; dx < 12; dx++) {
				int tx = x + dx;
				int ty = y + 4;
				if (!WorldGen.InWorld(tx, ty, 2) || Main.tile[tx, ty].HasTile)
					continue;
				WorldGen.PlaceTile(tx, ty, TileID.StoneSlab, true, true);
			}
			WorldGen.RangeFrame(x - 13, y + 3, x + 13, y + 6);
			ArcaneDebugger.Reply(player, $"已送到高空（X 格 {x}，Y 格 {y}），脚下铺了 24 格石板。阵心要放在这个高度附近。");
		}

		private static void Summon(Player player)
		{
			if (Main.invasionType != InvasionID.MartianMadness) {
				Main.StartInvasion(InvasionID.MartianMadness);
				if (Main.netMode == NetmodeID.Server)
					NetMessage.SendData(MessageID.WorldData);
			}
			var src = new EntitySource_Misc("ArcaneDebugger");
			Vector2 at = player.Center + new Vector2(player.direction * 12 * 16f, -4 * 16f);
			int officer = NPC.NewNPC(src, (int)at.X, (int)at.Y, NPCID.MartianOfficer);
			Vector2 up = player.Center + new Vector2(-player.direction * 10 * 16f, -16 * 16f);
			int saucer = NPC.NewNPC(src, (int)up.X, (int)up.Y, NPCID.MartianSaucer);
			ArcaneDebugger.Reply(player, officer < Main.maxNPCs || saucer < Main.maxNPCs
				? "火星暴乱已开，军官和飞碟出场了。布好的磁乱结界在 120 格内有敌人时醒来；军官或飞碟核心进 80 格就上克制，150 秒。"
				: "没召出来：NPC 槽满了。");
		}
	}
}
