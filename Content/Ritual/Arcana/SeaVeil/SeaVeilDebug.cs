using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Debug;
using ArcaneResonance.Content.Ritual.Arcana.VeinChain;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.SeaVeil
{
	/// <summary>
	/// 海雾帷 debugger actions (round3-plan 2.1 "调试器全套"), registered through <see cref="ArcaneDebugger.RegisterAction"/>. They run on the server or single
	/// player, only with DebugTools on:
	///   海雾帷：全套     sets hard mode and rain, and gives the core (a crystal that matches this world's Dutchman signature), the diagram and the offerings;
	///                    in single player it also unlocks the domain diagram and the arcanum.
	///   海雾帷：召荷兰人  starts a pirate invasion if none runs and makes the Flying Dutchman above the player at once (it comes by itself only after half
	///                    of the invasion is done, 1 in 20 per spawn pass), so the ward wakes and the cannons can be marked in a minute.
	/// </summary>
	public sealed class SeaVeilDebug : ModSystem
	{
		public override void OnModLoad()
		{
			ArcaneDebugger.RegisterAction("海雾帷：全套（雨天、阵核、重岩基座、祭品）", Kit);
			ArcaneDebugger.RegisterAction("海雾帷：召荷兰人（开海盗入侵并直接召它）", Summon);
		}

		private static void Kit(Player player)
		{
			var src = player.GetSource_Misc("ArcaneDebugger");
			Main.hardMode = true;
			Main.StartRain();
			Main.rainTime = 60 * 60 * 10;
			Main.SyncRain();
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.WorldData);

			var core = new Item(ModContent.ItemType<ArcaneCrystal>());
			((ArcaneCrystal)core.ModItem).SetData(ArcanaAspects.PerfectCore(SeaVeilRite.SignatureNpc, Common.Aspects.AspectRegistry.Water, Common.Aspects.AspectRegistry.Air));
			player.QuickSpawnItem(src, core);

			player.QuickSpawnItem(src, ModContent.ItemType<StonePedestalItem>(), 6);
			player.QuickSpawnItem(src, ModContent.ItemType<RiteCoreItem>());
			player.QuickSpawnItem(src, ModContent.ItemType<ChalkItem>(), 10);
			player.QuickSpawnItem(src, ItemID.WaterBucket, 2);
			player.QuickSpawnItem(src, ModContent.ItemType<Potions2.MistDraught>());
			player.QuickSpawnItem(src, ItemID.SoulofFlight, 5);

			string tail = "研究需自己做（多人时研究在你自己的客户端，服务器改不了）。";
			if (player.whoAmI == Main.myPlayer && Main.netMode == NetmodeID.SinglePlayer) {
				var ap = player.GetModPlayer<Common.Players.ArcanePlayer>();
				ap.Unlock(ResearchIds.DiagramDomain);
				ap.Unlock(SeaVeilRite.ArcanumId);
				tail = "领域阵图和秘仪“海雾帷”已解锁。";
			}
			ArcaneDebugger.Reply(player, "海雾帷全套：已设肉后、下雨并发放物品。" + tail
				+ "去地表布阵：重岩基座每边 2 座，粉笔 6 枚，仪式 40 秒。阵布好后用“召荷兰人”开入侵并召出它：镇印醒来，炮弹偏 3～6 格。");
		}

		private static void Summon(Player player)
		{
			if (Main.invasionType != InvasionID.PirateInvasion) {
				Main.StartInvasion(InvasionID.PirateInvasion);
				if (Main.netMode == NetmodeID.Server)
					NetMessage.SendData(MessageID.WorldData);
			}
			if (NPC.AnyNPCs(NPCID.PirateShip)) {
				ArcaneDebugger.Reply(player, "荷兰人已经在场了。");
				return;
			}
			Vector2 at = player.Center + new Vector2(player.direction * 12 * 16f, -10 * 16f);
			int i = NPC.NewNPC(new EntitySource_Misc("ArcaneDebugger"), (int)at.X, (int)at.Y, NPCID.PirateShip);
			ArcaneDebugger.Reply(player, i >= 0 && i < Main.maxNPCs
				? "飞翔荷兰人出场了（海盗入侵已开）。布好的海雾帷在它进入 80 格后醒来，窗口 120 秒。"
				: "没召出来：NPC 槽满了。");
		}
	}
}
