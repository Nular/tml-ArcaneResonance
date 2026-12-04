using ArcaneResonance.Common.Aura;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Common.World;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Debug;
using ArcaneResonance.Content.Ritual.Arcana.VeinChain;
using ArcaneResonance.Content.World.DiscordTide;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.TuneToll
{
	/// <summary>
	/// 调律长鸣 debugger actions (round3-plan 2.1 "调试器全套"), registered through <see cref="ArcaneDebugger.RegisterAction"/>. They run on the server or single
	/// player, only with DebugTools on:
	///   调律长鸣：全套   sets hard mode, and gives the core (a crystal that matches this world's rift signature), the diagram and the offerings; in single player it
	///                    also unlocks the domain diagram and the arcanum. The tuning tower comes from T2-A's "调律：全套", the tide from T2-C's "不谐潮：开始".
	///   调律长鸣：状态   each ward's state, the tide, how many rifts carry the counter, and the nearest tower to the player.
	/// </summary>
	public sealed class TuneTollDebug : ModSystem
	{
		public override void OnModLoad()
		{
			ArcaneDebugger.RegisterAction("调律长鸣：全套（阵核、重岩基座、祭品）", Kit);
			ArcaneDebugger.RegisterAction("调律长鸣：状态（镇印、裂隙克制、最近的塔）", Status);
		}

		private static void Kit(Player player)
		{
			var src = player.GetSource_Misc("ArcaneDebugger");
			Main.hardMode = true;
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.WorldData);

			var core = new Item(ModContent.ItemType<ArcaneCrystal>());
			((ArcaneCrystal)core.ModItem).SetData(ArcanaAspects.PerfectCore(TuneTollRite.SignatureNpc, Common.Aspects.AspectRegistry.Chaos, Common.Aspects.AspectRegistry.Void));
			player.QuickSpawnItem(src, core);

			player.QuickSpawnItem(src, ModContent.ItemType<StonePedestalItem>(), 6);
			player.QuickSpawnItem(src, ModContent.ItemType<RiteCoreItem>());
			player.QuickSpawnItem(src, ModContent.ItemType<ChalkItem>(), 10);
			player.QuickSpawnItem(src, ModContent.ItemType<OffKeyShard>(), 10);
			player.QuickSpawnItem(src, ItemID.PurificationPowder, 20);

			string tail = "研究需自己做（多人时研究在你自己的客户端，服务器改不了）。";
			if (player.whoAmI == Main.myPlayer && Main.netMode == NetmodeID.SinglePlayer) {
				var ap = player.GetModPlayer<Common.Players.ArcanePlayer>();
				ap.Unlock(ResearchIds.DiagramDomain);
				ap.Unlock(TuneTollRite.ArcanumId);
				tail = "领域阵图和秘仪“调律长鸣”已解锁。";
			}
			ArcaneDebugger.Reply(player, "调律长鸣全套：已设肉后并发放物品。" + tail
				+ "先用“调律：全套”立一座调律塔，站在塔 20 格内布阵：重岩基座每边 2 座，粉笔 6 枚，仪式 45 秒。布好后用“不谐潮：开始”：第一道裂隙开在 80 格内时镇印醒来。");
		}

		private static void Status(Player player)
		{
			string text = $"不谐潮：{(DiscordTideState.Active ? "进行中" : "未开")}，阶段 {DiscordTideSystem.Phase}。";
			Point at = player.Center.ToTileCoordinates();
			text += TuningTowers.TryNearest(at, 20, out TowerInfo tower)
				? $" 20 格内有调律塔 ({tower.Tile.X}, {tower.Tile.Y})。"
				: " 20 格内没有调律塔。";
			int wards = 0;
			foreach (WardData w in WardSystem.All) {
				if (w.Kind != RiteKind.TuneToll)
					continue;
				wards++;
				text += $" 镇印 ({w.Core.X}, {w.Core.Y})：{(w.ActiveTicks > 0 ? "已醒" : "等待")}{(w.Residual ? "，残印" : "")}。";
			}
			if (wards == 0)
				text += " 世界里没有调律长鸣镇印。";
			int rifts = 0, marked = 0;
			foreach (NPC npc in Main.ActiveNPCs) {
				if (npc.type != TuneTollRite.SignatureNpc)
					continue;
				rifts++;
				if (npc.HasBuff(TuneTollRite.Buff))
					marked++;
			}
			text += $" 裂隙 {rifts} 道，带克制 {marked} 道。";
			ArcaneDebugger.Reply(player, text);
		}
	}
}
