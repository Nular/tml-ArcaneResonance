using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Debug;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.RustRain
{
	/// <summary>
	/// 锈蚀雨 debugger action (round3-plan 2.1 "调试器全套"), registered through <see cref="ArcaneDebugger.RegisterAction"/>. It runs on the server
	/// or single player, only with DebugTools on:
	///   锈蚀雨：全套   sets the world to hard mode, night and rain, and gives the core (a crystal matching this world's Destroyer signature), the diagram,
	///                  the offerings and a ready sigil; in single player it also unlocks the domain diagram and the arcanum.
	/// The Destroyer itself comes from the T0 debugger modes ("召唤：毁灭者").
	/// </summary>
	public sealed class RustRainDebug : ModSystem
	{
		public override void OnModLoad() =>
			ArcaneDebugger.RegisterAction("锈蚀雨：全套（雨夜、阵核、重岩基座、祭品、现成秘印）", Kit);

		private static void Kit(Player player)
		{
			var src = player.GetSource_Misc("ArcaneDebugger");
			Main.hardMode = true;
			Main.dayTime = false;
			Main.time = 0;
			Main.StartRain();
			Main.rainTime = 60 * 60 * 10;
			Main.SyncRain();
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.WorldData);

			var core = new Item(ModContent.ItemType<ArcaneCrystal>());
			((ArcaneCrystal)core.ModItem).SetData(RustRainSigil.Perfect.Core);
			player.QuickSpawnItem(src, core);

			player.QuickSpawnItem(src, ModContent.ItemType<StonePedestalItem>(), 6);
			player.QuickSpawnItem(src, ModContent.ItemType<RiteCoreItem>());
			player.QuickSpawnItem(src, ModContent.ItemType<ChalkItem>(), 10);
			player.QuickSpawnItem(src, RustRainRite.Bar, 20);
			player.QuickSpawnItem(src, ModContent.ItemType<Potions2.RustTonic>());
			player.QuickSpawnItem(src, ItemID.SoulofMight, 5);

			var sigil = new Item(ModContent.ItemType<RustRainSigil>());
			((RustRainSigil)sigil.ModItem).SetData(RustRainSigil.Perfect);
			player.QuickSpawnItem(src, sigil);

			string tail = "研究需自己做（多人时研究在你自己的客户端，服务器改不了）。";
			if (player.whoAmI == Main.myPlayer && Main.netMode == NetmodeID.SinglePlayer) {
				var ap = player.GetModPlayer<Common.Players.ArcanePlayer>();
				ap.Unlock(ResearchIds.DiagramDomain);
				ap.Unlock(RustRainRite.ArcanumId);
				tail = "领域阵图和秘仪“锈蚀雨”已解锁。";
			}
			ArcaneDebugger.Reply(player, "锈蚀雨全套：已设肉后、夜晚、下雨并发放物品。" + tail
				+ "去地下（低于地表层）布阵：重岩基座每边 2 座，粉笔 6 枚。仪式 45 秒。现成秘印可直接对毁灭者试放（“召唤：毁灭者”）。");
		}
	}
}
