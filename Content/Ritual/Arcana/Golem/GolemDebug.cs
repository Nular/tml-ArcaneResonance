using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Debug;
using ArcaneResonance.Content.Ritual.Arcana.VeinChain;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.Golem
{
	/// <summary>
	/// 古砖密令 debugger actions (M4 plan 2.6; registered through <see cref="ArcaneDebugger.RegisterAction"/>). Server / single player, DebugTools on only:
	///   古砖：全套          sets hard mode, Plantera down and daytime; gives the cores (熔·律, which matches all three of the Golem's aspects; 律·土, two; 水·风, none), the chain stakes,
	///                       the rite core, chalk, the offerings, a ready sigil, and a dart trap with a lever, wire and a wrench to try the sigil on; in single player it also
	///                       opens the seal diagram and the arcanum.
	///   古砖：脚下铺神庙墙  paints the Lihzahrd temple back wall on a 14 x 8 tile block around the player, so the rite's site can be tried outside a real temple.
	/// The Golem itself comes from the T0 action "召唤：石巨人".
	/// </summary>
	public sealed class GolemDebug : ModSystem
	{
		public override void OnModLoad()
		{
			ArcaneDebugger.RegisterAction("古砖：全套（白天、三种阵核、锁链桩、祭品、飞镖机关、现成秘印）", Kit);
			ArcaneDebugger.RegisterAction("古砖：脚下铺神庙墙（14×8，试阵心地利）", PaintWall);
		}

		private static CrystalData Core(int a, int b) => new(a, b, 80, CrystalData.MaxGrowTier);

		private static void Kit(Player player)
		{
			var src = player.GetSource_Misc("ArcaneDebugger");
			Main.hardMode = true;
			NPC.downedPlantBoss = true;
			Main.dayTime = true;
			Main.time = 27000;
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.WorldData);

			player.QuickSpawnItem(src, ArcaneCrystal.Make(LihzahrdEdictSigil.Perfect.Core)); // 熔·律: all three
			player.QuickSpawnItem(src, ArcaneCrystal.Make(Core(AspectRegistry.Order, AspectRegistry.Earth))); // two of three: enough, shorter counter
			player.QuickSpawnItem(src, ArcaneCrystal.Make(Core(AspectRegistry.Water, AspectRegistry.Air))); // none: a residual sigil
			player.QuickSpawnItem(src, ModContent.ItemType<ChainStakeItem>(), 6);
			player.QuickSpawnItem(src, ModContent.ItemType<RiteCoreItem>());
			player.QuickSpawnItem(src, ModContent.ItemType<ChalkItem>(), 12);
			foreach ((int type, int stack) in GolemEdictRite.Offerings())
				player.QuickSpawnItem(src, type, stack);
			var sigil = new Item(ModContent.ItemType<LihzahrdEdictSigil>());
			((LihzahrdEdictSigil)sigil.ModItem).SetData(LihzahrdEdictSigil.Perfect);
			player.QuickSpawnItem(src, sigil);
			// To try the sigil on a trap: a dart trap facing you, a lever, wire and the wrench.
			player.QuickSpawnItem(src, ItemID.DartTrap, 2);
			player.QuickSpawnItem(src, ItemID.Lever, 1);
			player.QuickSpawnItem(src, ItemID.Wire, 30);
			player.QuickSpawnItem(src, ItemID.Wrench);

			string tail = "研究需自己做（多人时研究在你自己的客户端，服务器改不了）：扫描一次蜥蜴祭坛或神庙砖，再学封锁阵图。";
			if (player.whoAmI == Main.myPlayer && Main.netMode == NetmodeID.SinglePlayer) {
				var ap = player.GetModPlayer<Common.Players.ArcanePlayer>();
				ap.Unlock(R4aResearchIds.DiagramSeal);
				ap.Unlock(GolemEdictRite.ArcanumId);
				tail = "封锁阵图和秘仪“古砖密令”已解锁。";
			}
			ArcaneDebugger.Reply(player, "古砖全套：已设肉后、世纪之花已败、白天，并发放物品。" + tail
				+ "布阵：阵心后面要有神庙墙（先用“古砖：脚下铺神庙墙”）；锁链桩每边 2 座，粉笔 8 枚；仪式 60 秒。"
				+ "试机关：放一座飞镖机关朝向自己，接线到拉杆，放秘印再拉：20 格内飞镖被截下，你自己 15 秒内不受伤。"
				+ "对石巨人：用“召唤：石巨人”，放秘印，头顶出台词；头射出的火球和激光约少 44%。");
		}

		private static void PaintWall(Player player)
		{
			Point c = player.Center.ToTileCoordinates();
			for (int x = c.X - 7; x < c.X + 7; x++) {
				for (int y = c.Y - 5; y < c.Y + 3; y++) {
					if (!WorldGen.InWorld(x, y, 2))
						continue;
					Main.tile[x, y].WallType = WallID.LihzahrdBrickUnsafe;
				}
			}
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendTileSquare(-1, c.X, c.Y, 16);
			WorldGen.RangeFrame(c.X - 8, c.Y - 6, c.X + 8, c.Y + 4);
			ArcaneDebugger.Reply(player, "已在你周围铺了一片神庙墙（14×8 格）。阵心要放在这片墙前面。");
		}
	}
}
