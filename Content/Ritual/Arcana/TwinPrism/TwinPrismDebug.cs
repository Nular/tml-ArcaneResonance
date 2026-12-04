using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Debug;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.TwinPrism
{
	/// <summary>
	/// 双镜棱光 debugger actions (round3-plan 2.1), registered through <see cref="ArcaneDebugger.RegisterAction"/>. They run on the server or single player,
	/// only with DebugTools on (the debugger's own DebugAction message checks that on the server).
	///   双镜：全套          sets hard mode and night, and gives the core (a tier 3 crystal matching this world's laser eye signature), the mirror pedestals, the offerings and
	///                       two ready sigils; in single player it also unlocks the mirror diagram and the arcanum;
	///   双镜：折射不看克制  toggles <see cref="PrismLaserGlobal.DebugAlways"/>: the laser eye's lasers that touch a prism are turned with or without the counter;
	///   双镜：报告折射数    says how many lasers were turned since the world loaded (the server's count).
	/// The Twins themselves come from the T0 debugger mode "召唤：双子魔眼".
	/// </summary>
	public sealed class TwinPrismDebug : ModSystem
	{
		public override void OnModLoad()
		{
			ArcaneDebugger.RegisterAction("双镜：全套（夜晚、阵核、镜座、祭品、2 枚秘印）", Kit);
			ArcaneDebugger.RegisterAction("双镜：折射不看克制（开关，棱镜碰到激光眼的激光就折回）", Toggle);
			ArcaneDebugger.RegisterAction("双镜：报告折射数", Report);
		}

		public override void Unload()
		{
			PrismLaserGlobal.DebugAlways = false;
			PrismLaserGlobal.Turned = 0;
		}

		private static void Kit(Player player)
		{
			var src = player.GetSource_Misc("ArcaneDebugger");
			Main.hardMode = true;
			Main.dayTime = false;
			Main.time = 0;
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.WorldData);

			var core = new Item(ModContent.ItemType<ArcaneCrystal>());
			((ArcaneCrystal)core.ModItem).SetData(TwinPrismSigil.Perfect.Core);
			player.QuickSpawnItem(src, core);
			player.QuickSpawnItem(src, ModContent.ItemType<MirrorPedestalItem>(), 6);
			player.QuickSpawnItem(src, ModContent.ItemType<RiteCoreItem>());
			player.QuickSpawnItem(src, ModContent.ItemType<ChalkItem>(), 10);
			player.QuickSpawnItem(src, ItemID.SoulofLight, 5);
			player.QuickSpawnItem(src, ItemID.CrystalShard, 5);
			player.QuickSpawnItem(src, ItemID.Glass, 20);
			player.QuickSpawnItem(src, ItemID.MechanicalEye);
			for (int i = 0; i < 2; i++) {
				var sigil = new Item(ModContent.ItemType<TwinPrismSigil>());
				((TwinPrismSigil)sigil.ModItem).SetData(TwinPrismSigil.Perfect);
				player.QuickSpawnItem(src, sigil);
			}

			string tail = "研究需自己做（多人时研究在你自己的客户端，服务器改不了）。";
			if (player.whoAmI == Main.myPlayer && Main.netMode == NetmodeID.SinglePlayer) {
				var ap = player.GetModPlayer<Common.Players.ArcanePlayer>();
				ap.Unlock(ResearchIds.DiagramMirror);
				ap.Unlock(TwinPrismRite.ArcanumId);
				tail = "镜像阵图和秘仪“双镜棱光”已解锁。";
			}
			ArcaneDebugger.Reply(player, "双镜全套：已设肉后、夜晚并发放物品。" + tail
				+ "到地表布阵（镜座每边 2 座，粉笔 6 枚，阵核是阶 3 的晶体），仪式 45 秒；包里别同时带镜光帷幕的祭品。"
				+ "或直接用给的 2 枚秘印：召唤双子后，在激光眼 150 格内放，鼠标朝向激光眼，让它的激光撞上棱镜。");
		}

		private static void Toggle(Player player)
		{
			PrismLaserGlobal.DebugAlways = !PrismLaserGlobal.DebugAlways;
			ArcaneDebugger.Reply(player, PrismLaserGlobal.DebugAlways
				? "双镜：已开。放出棱镜后，激光眼的激光碰到棱镜就会折回，不看克制。"
				: "双镜：已关。只有激光眼带着克制时，棱镜才折回激光。");
		}

		private static void Report(Player player) =>
			ArcaneDebugger.Reply(player, $"双镜：{(Main.netMode == NetmodeID.Server ? "服务器" : "本机")}上已折回 {PrismLaserGlobal.Turned} 道激光。"
				+ (PrismLaserGlobal.DebugAlways ? "（不看克制的开关开着）" : ""));
	}
}
