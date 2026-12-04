using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Debug;
using ArcaneResonance.Content.Ritual.Arcana.VeinChain;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent.Events;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.CrystalGuard
{
	/// <summary>
	/// 守晶叠阵 debugger actions (round3-plan 2.1 "调试器全套"), registered through <see cref="ArcaneDebugger.RegisterAction"/>. They run on the server or single
	/// player, only with DebugTools on:
	///   守晶叠阵：全套    sets hard mode, and gives the core (a crystal that matches this world's Eternia Crystal signature), the diagram, the offerings, the chain stakes
	///                    and an Eternia Crystal stand with its crystal; in single player it also unlocks the seal diagram and the arcanum.
	///   守晶叠阵：开军团  starts the Old One's Army at the nearest stand within 40 tiles (what using the Eternia Crystal on the stand does), so the ward wakes at once.
	///   守晶叠阵：状态    the stand near the player, the Army's state, the wave, each ward's wall, and whether the crystal carries the counter.
	/// </summary>
	public sealed class CrystalGuardDebug : ModSystem
	{
		public override void OnModLoad()
		{
			ArcaneDebugger.RegisterAction("守晶叠阵：全套（阵核、锁链桩、祭品、水晶座与水晶）", Kit);
			ArcaneDebugger.RegisterAction("守晶叠阵：开军团（水晶座旁，直接开事件）", Start);
			ArcaneDebugger.RegisterAction("守晶叠阵：状态（晶壁、波数、克制）", Status);
		}

		private static void Kit(Player player)
		{
			var src = player.GetSource_Misc("ArcaneDebugger");
			Main.hardMode = true;
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.WorldData);

			var core = new Item(ModContent.ItemType<ArcaneCrystal>());
			((ArcaneCrystal)core.ModItem).SetData(ArcanaAspects.PerfectCore(CrystalGuardRite.SignatureNpc, Common.Aspects.AspectRegistry.Order, Common.Aspects.AspectRegistry.Earth));
			player.QuickSpawnItem(src, core);

			player.QuickSpawnItem(src, ModContent.ItemType<ChainStakeItem>(), 6);
			player.QuickSpawnItem(src, ModContent.ItemType<RiteCoreItem>());
			player.QuickSpawnItem(src, ModContent.ItemType<ChalkItem>(), 12);
			player.QuickSpawnItem(src, ModContent.ItemType<Potions2.GuardDraught>());
			player.QuickSpawnItem(src, ItemID.StoneBlock, 100);
			player.QuickSpawnItem(src, ItemID.DD2ElderCrystalStand);
			player.QuickSpawnItem(src, ItemID.DD2ElderCrystal);

			string tail = "研究需自己做（多人时研究在你自己的客户端，服务器改不了）。";
			if (player.whoAmI == Main.myPlayer && Main.netMode == NetmodeID.SinglePlayer) {
				var ap = player.GetModPlayer<Common.Players.ArcanePlayer>();
				ap.Unlock(R4aResearchIds.DiagramSeal);
				ap.Unlock(CrystalGuardRite.ArcanumId);
				tail = "封锁阵图和秘仪“守晶叠阵”已解锁。";
			}
			ArcaneDebugger.Reply(player, "守晶叠阵全套：已设肉后并发放物品。" + tail
				+ "先在平地放水晶座，30 格内布阵：锁链桩每边 2 座，粉笔 8 枚，仪式 50 秒。布好后用“开军团”（或手持水晶对座右键）。");
		}

		private static void Start(Player player)
		{
			if (DD2Event.Ongoing) {
				ArcaneDebugger.Reply(player, "旧日军团已经在进行。");
				return;
			}
			Point at = player.Center.ToTileCoordinates();
			if (!CrystalGuardRite.StandNear(at.X, at.Y, 40, out Point stand)) {
				ArcaneDebugger.Reply(player, "40 格内没有埃特尼亚水晶座。先放一座（“全套”会发）。");
				return;
			}
			DD2Event.SummonCrystalDirect(stand.X, stand.Y, player.whoAmI);
			ArcaneDebugger.Reply(player, "旧日军团开始了，水晶在座上。布好的守晶叠阵在水晶进入 80 格后醒来，第一波里水晶受伤减半。");
		}

		private static void Status(Player player)
		{
			Point at = player.Center.ToTileCoordinates();
			string stand = CrystalGuardRite.StandNear(at.X, at.Y, 40, out Point p) ? $"最近的水晶座在 ({p.X}, {p.Y})" : "40 格内没有水晶座";
			string text = $"{stand}；旧日军团：{(DD2Event.Ongoing ? "进行中" : "未开")}，波数 {NPC.waveNumber}。";
			int wards = 0;
			foreach (WardData w in WardSystem.All) {
				if (w.Kind != RiteKind.CrystalGuard)
					continue;
				wards++;
				int wall = CrystalGuardRite.WallPercent(w.Core);
				text += $" 镇印 ({w.Core.X}, {w.Core.Y})：{(w.ActiveTicks > 0 ? "已醒" : "等待")}{(w.Residual ? "，残印" : "")}，晶壁 {(wall < 0 ? "无" : wall + "%")}。";
			}
			if (wards == 0)
				text += " 世界里没有守晶叠阵镇印。";
			foreach (NPC npc in Main.ActiveNPCs)
				if (npc.type == CrystalGuardRite.SignatureNpc)
					text += $" 水晶 {npc.life}/{npc.lifeMax}，{(npc.HasBuff(CrystalGuardRite.Buff) ? "带克制" : "无克制")}。";
			ArcaneDebugger.Reply(player, text);
		}
	}
}
