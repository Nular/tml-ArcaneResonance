using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Debug;
using ArcaneResonance.Content.Ritual.Arcana.Burst;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.Pumpkin
{
	/// <summary>
	/// 湿木咒 debugger actions (M4 plan 2.6; registered through <see cref="ArcaneDebugger.RegisterAction"/>). Server / single player, DebugTools on only:
	///   湿木咒：全套     sets hard mode, Plantera down and rain at night; gives the cores (水·生: both aspects; 生·火: one, a residual sigil), the burst pedestals, the rite core,
	///                    chalk, the offerings and a ready sigil; in single player it also opens the burst diagram and the arcanum.
	///   湿木咒：召哀木   starts the Pumpkin Moon if none runs and makes a Mourning Wood next to the player, so the rain and the counter can be tried at once.
	/// The Pumpkin Moon itself also comes from the T0 action "事件：南瓜月（开始/停止）".
	/// </summary>
	public sealed class PumpkinDebug : ModSystem
	{
		public override void OnModLoad()
		{
			ArcaneDebugger.RegisterAction("湿木咒：全套（雨夜、阵核、三角基座、祭品、现成秘印）", Kit);
			ArcaneDebugger.RegisterAction("湿木咒：召哀木（没开南瓜月就开，再召一棵）", Summon);
		}

		private static void Kit(Player player)
		{
			var src = player.GetSource_Misc("ArcaneDebugger");
			Main.hardMode = true;
			NPC.downedPlantBoss = true;
			Main.dayTime = false;
			Main.time = 8000;
			Main.StartRain();
			Main.rainTime = 60 * 60 * 10;
			Main.SyncRain();
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.WorldData);

			player.QuickSpawnItem(src, ArcaneCrystal.Make(WetWoodSigil.Perfect.Core)); // 水·生: both
			player.QuickSpawnItem(src, ArcaneCrystal.Make(new CrystalData(AspectRegistry.Life, AspectRegistry.Fire, 80, CrystalData.MaxGrowTier))); // one: a residual sigil
			player.QuickSpawnItem(src, ModContent.ItemType<BurstPedestalItem>(), 4);
			player.QuickSpawnItem(src, ModContent.ItemType<RiteCoreItem>());
			player.QuickSpawnItem(src, ModContent.ItemType<ChalkItem>(), 8);
			foreach ((int type, int stack) in WetWoodRite.Offerings())
				player.QuickSpawnItem(src, type, stack);
			var sigil = new Item(ModContent.ItemType<WetWoodSigil>());
			((WetWoodSigil)sigil.ModItem).SetData(WetWoodSigil.Perfect);
			player.QuickSpawnItem(src, sigil);

			string tail = "研究需自己做（多人时研究在你自己的客户端，服务器改不了）：扫描一次哀木，再学三角阵图。";
			if (player.whoAmI == Main.myPlayer && Main.netMode == NetmodeID.SinglePlayer) {
				var ap = player.GetModPlayer<Common.Players.ArcanePlayer>();
				ap.Unlock(BurstResearchIds.DiagramBurst);
				ap.Unlock(WetWoodRite.ArcanumId);
				tail = "三角阵图和秘仪“湿木咒”已解锁。";
			}
			ArcaneDebugger.Reply(player, "湿木咒全套：已设肉后、世纪之花已败、夜晚下雨，并发放物品。" + tail
				+ "去地表布阵：三角基座每边 1 座，粉笔 3 枚；仪式 45 秒。放秘印：4 秒湿雨，范围内敌人受伤并变湿。"
				+ "试克制：用“召哀木”，在南瓜月里放秘印，哀木头顶出台词，它吐的火约少三成、剩下的弱三成。");
		}

		private static void Summon(Player player)
		{
			if (!Main.pumpkinMoon) {
				Main.dayTime = false;
				Main.time = 8000;
				Main.startPumpkinMoon();
				if (Main.netMode == NetmodeID.Server)
					NetMessage.SendData(MessageID.WorldData);
			}
			Vector2 at = player.Center + new Vector2(player.direction * 14 * 16f, -2 * 16f);
			int i = NPC.NewNPC(new EntitySource_Misc("ArcaneDebugger"), (int)at.X, (int)at.Y, NPCID.MourningWood);
			ArcaneDebugger.Reply(player, i >= 0 && i < Main.maxNPCs
				? "南瓜月已开，哀木出场了。放湿木咒秘印：范围 60 格内的哀木挂上“湿木咒”，20 秒。"
				: "没召出来：NPC 槽满了。");
		}
	}
}
