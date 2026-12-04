using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Debug;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.Empress
{
	/// <summary>
	/// 暮帘 debugger actions (M4 plan 2.6). Server / single player, DebugTools on only:
	///   暮帘：全套     sets Plantera as defeated and the middle of the night, gives the core (a star core 律·火·风), the stone pedestals, the rite core, chalk, the offerings and two ready sigils;
	///                  in single player it also opens the domain diagram and the arcanum;
	///   暮帘：午夜／正午  sets the time (middle of the night, or noon) so the veil can be tried at night and in the sun (she is enraged by day);
	///   暮帘：彩虹慢速不看克制（开关）  slows her rainbow shots without the counter (still not while she is enraged);
	///   暮帘：报告      says whether the counter is working right now.
	/// The Empress herself comes from the T0 action "召唤：光之女皇" (it needs a hallowed surface at night to stay calm).
	/// </summary>
	public sealed class EmpressDebug : ModSystem
	{
		public override void OnModLoad()
		{
			ArcaneDebugger.RegisterAction("暮帘：全套（午夜、阵核、石座、祭品、2 枚秘印）", Kit);
			ArcaneDebugger.RegisterAction("暮帘：切换午夜／正午（白天她狂暴）", ToggleTime);
			ArcaneDebugger.RegisterAction("暮帘：彩虹慢速不看克制（开关）", Toggle);
			ArcaneDebugger.RegisterAction("暮帘：报告克制现在有没有在起作用", Report);
		}

		private static void SetTime(bool day)
		{
			Main.dayTime = day;
			Main.time = day ? 27000 : 16200;
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.WorldData);
		}

		private static void Kit(Player player)
		{
			var src = player.GetSource_Misc("ArcaneDebugger");
			NPC.downedPlantBoss = true;
			Main.hardMode = true;
			SetTime(day: false);
			player.QuickSpawnItem(src, ArcaneCrystal.Make(DuskVeilSigil.Perfect.Core));
			player.QuickSpawnItem(src, ModContent.ItemType<StonePedestalItem>(), 6);
			player.QuickSpawnItem(src, ModContent.ItemType<RiteCoreItem>());
			player.QuickSpawnItem(src, ModContent.ItemType<ChalkItem>(), 10);
			foreach ((int type, int stack) in EmpressRite.Offerings())
				player.QuickSpawnItem(src, type, stack);
			for (int i = 0; i < 2; i++) {
				var sigil = new Item(ModContent.ItemType<DuskVeilSigil>());
				((DuskVeilSigil)sigil.ModItem).SetData(DuskVeilSigil.Perfect);
				player.QuickSpawnItem(src, sigil);
			}

			string tail = "研究需自己做（多人时研究在你自己的客户端，服务器改不了）。";
			if (player.whoAmI == Main.myPlayer && Main.netMode == NetmodeID.SinglePlayer) {
				var ap = player.GetModPlayer<Common.Players.ArcanePlayer>();
				ap.Unlock(Common.Research.ResearchIds.DiagramDomain);
				ap.Unlock(EmpressRite.ArcanumId);
				tail = "领域阵图和秘仪“暮帘”已解锁。";
			}
			ArcaneDebugger.Reply(player, "暮帘全套：已设世纪花已败、午夜，并发放物品。" + tail
				+ "到神圣之地地表布阵（石座每边 2 座，粉笔 6 枚，阵核放星核晶），仪式 60 秒。"
				+ "对女皇：夜里用“召唤：光之女皇”，在她 150 格内放秘印，鼠标朝向她；头顶出两句台词，之后她的彩虹弹（粗彩虹线、长彩虹带）飞得慢 20%。"
				+ "再用“切换午夜／正午”切到白天重来：台词变成“日光太盛，暮帘无用”，弹幕不变慢。");
		}

		private static void ToggleTime(Player player)
		{
			bool toDay = !Main.dayTime;
			SetTime(toDay);
			ArcaneDebugger.Reply(player, toDay ? "暮帘：已切到正午（她狂暴，克制不生效）。" : "暮帘：已切到午夜（克制可生效）。");
		}

		private static void Toggle(Player player)
		{
			RainbowSlowGlobal.DebugAlways = !RainbowSlowGlobal.DebugAlways;
			ArcaneDebugger.Reply(player, RainbowSlowGlobal.DebugAlways
				? "暮帘：已开。场上有女皇且她没狂暴时，她的彩虹弹慢 20%，不看克制。（只在这一端生效；联机时每个客户端自己开）"
				: "暮帘：已关。只有女皇带着克制时彩虹弹才变慢。");
		}

		private static void Report(Player player)
		{
			string who = Main.netMode == NetmodeID.Server ? "服务器" : "本机";
			string state = EmpressSystem.SlowOn ? "现在在起作用：她的彩虹弹慢 20%。" : "现在没有起作用（没有女皇、没带克制，或她狂暴了）。";
			ArcaneDebugger.Reply(player, $"暮帘：{who}上{state}" + (RainbowSlowGlobal.DebugAlways ? "（不看克制的开关开着）" : ""));
		}
	}
}
