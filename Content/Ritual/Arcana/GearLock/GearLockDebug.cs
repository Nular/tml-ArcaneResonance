using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Debug;
using ArcaneResonance.Content.Ritual.Arcana.VeinChain;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.GearLock
{
	/// <summary>
	/// 齿轮卡锁 debugger action (round3-plan 2.1 "调试器全套"), registered through <see cref="ArcaneDebugger.RegisterAction"/>. It runs on the server
	/// or single player, only with DebugTools on:
	///   齿轮卡锁：全套   sets the world to hard mode and night, and gives the core (a crystal matching this world's Skeletron Prime signature), the
	///                    stakes, the offerings, wire and a wrench and cutter, and a ready sigil; in single player it also unlocks the seal diagram and the arcanum.
	/// Skeletron Prime itself comes from the T0 debugger modes ("召唤：机械骷髅王").
	/// </summary>
	public sealed class GearLockDebug : ModSystem
	{
		public override void OnModLoad() =>
			ArcaneDebugger.RegisterAction("齿轮卡锁：全套（夜晚、阵核、锁链桩、祭品、电线与扳手、现成秘印）", Kit);

		private static void Kit(Player player)
		{
			var src = player.GetSource_Misc("ArcaneDebugger");
			Main.hardMode = true;
			Main.dayTime = false;
			Main.time = 0;
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.WorldData);

			var core = new Item(ModContent.ItemType<ArcaneCrystal>());
			((ArcaneCrystal)core.ModItem).SetData(GearLockSigil.Perfect.Core);
			player.QuickSpawnItem(src, core);

			player.QuickSpawnItem(src, ModContent.ItemType<ChainStakeItem>(), 6);
			player.QuickSpawnItem(src, ModContent.ItemType<RiteCoreItem>());
			player.QuickSpawnItem(src, ModContent.ItemType<ChalkItem>(), 12);
			player.QuickSpawnItem(src, ItemID.Cog, 10);
			player.QuickSpawnItem(src, ItemID.SoulofFright, 5);
			player.QuickSpawnItem(src, ItemID.Wire, 100); // 30 are the offering, the rest runs between the stakes
			player.QuickSpawnItem(src, ItemID.Wrench);
			player.QuickSpawnItem(src, ItemID.WireCutter);

			var sigil = new Item(ModContent.ItemType<GearLockSigil>());
			((GearLockSigil)sigil.ModItem).SetData(GearLockSigil.Perfect);
			player.QuickSpawnItem(src, sigil);

			string tail = "研究需自己做（多人时研究在你自己的客户端，服务器改不了）。";
			if (player.whoAmI == Main.myPlayer && Main.netMode == NetmodeID.SinglePlayer) {
				var ap = player.GetModPlayer<Common.Players.ArcanePlayer>();
				ap.Unlock(R4aResearchIds.DiagramSeal);
				ap.Unlock(GearLockRite.ArcanumId);
				tail = "封锁阵图和秘仪“齿轮卡锁”已解锁。";
			}
			ArcaneDebugger.Reply(player, "齿轮卡锁全套：已设肉后、夜晚并发放物品。" + tail
				+ "布阵：锁链桩每边 2 座，粉笔 8 枚，再用扳手拉一条同色电线把左边一座桩和右边一座桩连起来。仪式 50 秒；中途用剪线钳剪断电线，仪式会失败。"
				+ "现成秘印对机械骷髅王试放时，鼠标指向哪只手臂就卡哪只。");
		}
	}
}
