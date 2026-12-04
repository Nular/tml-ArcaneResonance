using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Debug;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Sky
{
	/// <summary>
	/// Debugger actions of the sky rites (M4 T2-D). Server / single player, DebugTools on only:
	///   天穹仪式：全套     sets the Lunatic Cultist as defeated and a night, clears the cooldowns, gives 4 sky discs, a rite core, chalk and the offerings of all three rites
	///                      (the final moon's for a Pumpkin Moon; a Frost Moon takes 100 snow blocks instead of the pumpkins); in single player it also opens the note and its unlocks;
	///   天穹仪式：清冷却   makes the three rites ready;
	///   天穹仪式：报告     says the cooldowns (game minutes) and whether a star shower runs.
	/// Space is reached with the T1 action "天穹：传送到太空层"; a moon event is started with the T0 actions.
	/// </summary>
	public sealed class SkyDebug : ModSystem
	{
		public override void OnModLoad()
		{
			ArcaneDebugger.RegisterAction("天穹仪式：全套（天穹盘、祭品、夜晚、清冷却）", Kit);
			ArcaneDebugger.RegisterAction("天穹仪式：清冷却", Clear);
			ArcaneDebugger.RegisterAction("天穹仪式：报告（冷却、星雨是否在落）", Report);
		}

		private static void Kit(Player player)
		{
			var src = player.GetSource_Misc("ArcaneDebugger");
			NPC.downedAncientCultist = true;
			Main.hardMode = true;
			Main.dayTime = false;
			Main.time = 0;
			SkyRiteSystem.ClearCooldowns();
			SkyRiteSystem.Sync();
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.WorldData);

			player.QuickSpawnItem(src, ModContent.ItemType<SkyDiscItem>(), 4);
			player.QuickSpawnItem(src, ModContent.ItemType<RiteCoreItem>());
			player.QuickSpawnItem(src, ModContent.ItemType<ChalkItem>(), 8);
			player.QuickSpawnItem(src, ItemID.MeteoriteBar, 10);
			player.QuickSpawnItem(src, ItemID.FragmentStardust, 3);
			player.QuickSpawnItem(src, ItemID.FallenStar, 5);
			player.QuickSpawnItem(src, ItemID.ManaFlower);
			player.QuickSpawnItem(src, ItemID.Pumpkin, 30);
			player.QuickSpawnItem(src, ItemID.SnowBlock, 100);
			player.QuickSpawnItem(src, ItemID.SoulofFright, 3);
			player.QuickSpawnItem(src, ItemID.SoulofMight, 3);
			player.QuickSpawnItem(src, ItemID.SoulofSight, 3);

			string tail = "研究需自己做（多人时研究在你自己的客户端，服务器改不了）。";
			if (player.whoAmI == Main.myPlayer && Main.netMode == NetmodeID.SinglePlayer) {
				var ap = player.GetModPlayer<Common.Players.ArcanePlayer>();
				foreach (string id in SkyIds.All)
					ap.Unlock(id);
				tail = "天穹盘的笔记与三条仪式已解锁。";
			}
			ArcaneDebugger.Reply(player, "天穹仪式全套：已设教徒已败、夜晚，清了冷却，发放天穹盘和祭品。" + tail
				+ "布阵：必须在太空层（先用“天穹：传送到太空层”），天穹盘每边 1 座，粉笔 4 枚，仪式 30 秒。"
				+ "祭品只带哪一组就走哪一条：陨石锭 10＋星尘碎片 3 是唤陨；落星 5＋魔力花是星雨；南瓜 30（或雪块 100）＋三种魂各 3 是终月，且必须先用事件动作开南瓜月或霜月。");
		}

		private static void Clear(Player player)
		{
			SkyRiteSystem.ClearCooldowns();
			SkyRiteSystem.Sync();
			ArcaneDebugger.Reply(player, "三条天穹仪式的冷却已清零。");
		}

		private static void Report(Player player)
		{
			ArcaneDebugger.Reply(player, $"冷却（游戏分钟）：唤陨 {SkyRiteSystem.CooldownOf(RiteKind.CallMeteor) / 3600}，星雨 {SkyRiteSystem.CooldownOf(RiteKind.StarShower) / 3600}，终月 {SkyRiteSystem.CooldownOf(RiteKind.FinalMoon) / 3600}；"
				+ $"星雨{(SkyRiteSystem.ShowerActive ? "正在落" : "没有在落")}；天上陨石块数 {SkyRiteSystem.CountMeteorite()}（上限 {SkyRiteSystem.MeteoriteCap}）。");
		}
	}
}
