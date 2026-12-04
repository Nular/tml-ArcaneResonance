using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Debug;
using ArcaneResonance.Content.Ritual.Arcana.VeinChain;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.Frost
{
	/// <summary>
	/// 炉心 debugger actions (M4 plan 2.6; registered through <see cref="ArcaneDebugger.RegisterAction"/>). Server / single player, DebugTools on only:
	///   炉心：全套          sets hard mode, Plantera down and night; gives the core (a crystal that matches this world's Ice Queen signature, and a second that matches one aspect), the
	///                       stone pedestals, the rite core, chalk and the offerings; in single player it also opens the domain diagram and the arcanum.
	///   炉心：开霜月并召冰雪女王  starts the Frost Moon if none runs and makes the Ice Queen above the player at once (she comes by itself only in the last waves), so the ward wakes,
	///                       the counter can be tried and her ice is slow in a minute.
	///   炉心：把自己打冷    gives you Chilled and Frozen for 5 s, to see the hearth take them off (warmth: Chilled; counter: Frozen).
	/// </summary>
	public sealed class FrostDebug : ModSystem
	{
		public override void OnModLoad()
		{
			ArcaneDebugger.RegisterAction("炉心：全套（夜晚、阵核、重岩基座、祭品）", Kit);
			ArcaneDebugger.RegisterAction("炉心：开霜月并召冰雪女王（镇印在 100 格内醒来）", Summon);
			ArcaneDebugger.RegisterAction("炉心：给自己上 5 秒冻伤与冰冻（看炉心解除）", Chill);
		}

		private static void Kit(Player player)
		{
			var src = player.GetSource_Misc("ArcaneDebugger");
			Main.hardMode = true;
			NPC.downedPlantBoss = true;
			Main.dayTime = false;
			Main.time = 8000;
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.WorldData);

			var core = new Item(ModContent.ItemType<ArcaneCrystal>());
			((ArcaneCrystal)core.ModItem).SetData(ArcanaAspects.PerfectCore(FrostHearthRite.SignatureNpc, AspectRegistry.Fire, AspectRegistry.Earth));
			player.QuickSpawnItem(src, core);
			player.QuickSpawnItem(src, ArcaneCrystal.Make(new CrystalData(AspectRegistry.Fire, AspectRegistry.Water, 80, CrystalData.MaxGrowTier))); // one aspect: a residual ward
			player.QuickSpawnItem(src, ModContent.ItemType<StonePedestalItem>(), 6);
			player.QuickSpawnItem(src, ModContent.ItemType<RiteCoreItem>());
			player.QuickSpawnItem(src, ModContent.ItemType<ChalkItem>(), 10);
			foreach ((int type, int stack) in FrostHearthRite.Offerings())
				player.QuickSpawnItem(src, type, stack);

			string tail = "研究需自己做（多人时研究在你自己的客户端，服务器改不了）：扫描一次冰雪女王，再学领域阵图。";
			if (player.whoAmI == Main.myPlayer && Main.netMode == NetmodeID.SinglePlayer) {
				var ap = player.GetModPlayer<Common.Players.ArcanePlayer>();
				ap.Unlock(ResearchIds.DiagramDomain);
				ap.Unlock(FrostHearthRite.ArcanumId);
				tail = "领域阵图和秘仪“炉心”已解锁。";
			}
			ArcaneDebugger.Reply(player, "炉心全套：已设肉后、世纪之花已败、夜晚，并发放物品。" + tail
				+ "去地表布阵：重岩基座每边 2 座，粉笔 6 枚，仪式 60 秒。阵布好后用“开霜月并召冰雪女王”：镇印醒来，180 秒内 60 格内保暖回血；"
				+ "女王进范围后上克制，她的冰弹慢四分之一，范围内的人不会被冻住。");
		}

		private static void Summon(Player player)
		{
			if (!Main.snowMoon) {
				Main.dayTime = false;
				Main.time = 8000;
				Main.startSnowMoon();
				if (Main.netMode == NetmodeID.Server)
					NetMessage.SendData(MessageID.WorldData);
			}
			if (NPC.AnyNPCs(NPCID.IceQueen)) {
				ArcaneDebugger.Reply(player, "冰雪女王已经在场了。");
				return;
			}
			Vector2 at = player.Center + new Vector2(player.direction * 14 * 16f, -10 * 16f);
			int i = NPC.NewNPC(new EntitySource_Misc("ArcaneDebugger"), (int)at.X, (int)at.Y, NPCID.IceQueen);
			ArcaneDebugger.Reply(player, i >= 0 && i < Main.maxNPCs
				? "霜月已开，冰雪女王出场了。布好的炉心在 100 格内有敌人时醒来；女王在 60 格内就上克制，180 秒。"
				: "没召出来：NPC 槽满了。");
		}

		private static void Chill(Player player)
		{
			player.AddBuff(BuffID.Chilled, 5 * 60);
			player.AddBuff(BuffID.Frozen, 5 * 60);
			ArcaneDebugger.Reply(player, "已给你上冻伤与冰冻各 5 秒。站在醒着的炉心里：保暖期内冻伤会被拿掉，女王被克制时冰冻也不会上身。");
		}
	}
}
