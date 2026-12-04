using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Debug;
using ArcaneResonance.Content.Research;
using ArcaneResonance.Content.Ritual;
using ArcaneResonance.Content.Ritual.Purify;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.World.Grove
{
	/// <summary>
	/// 林地 debugger actions (round3-plan 2.1), registered through <see cref="ArcaneDebugger.RegisterAction"/>. They run on the server or single
	/// player, only with DebugTools on.
	///   林地：全套        sets hardmode, gives a life crystal, the diagram (purification pedestals, rite core, chalk), the offerings, two
	///                      ready-made altars; single player only: finishes the note and the purity note so the rite is open;
	///   林地：快进 60 秒  the altars convert every tick, 6 times as many tiles, for 60 seconds, and the reached radius jumps to 20;
	///   林地：召唤生物    one hare and two wisps next to the player;
	///   林地：状态        says how many altars stand, their radius, how many aura cells were raised and how many reverts are queued.
	/// </summary>
	public sealed class GroveDebug : ModSystem
	{
		public override void OnModLoad()
		{
			ArcaneDebugger.RegisterAction("林地：全套（肉后、生晶、祭品、阵、两座祭坛、解锁）", Kit);
			ArcaneDebugger.RegisterAction("林地：快进 60 秒（祭坛每刻转化，半径先到 20）", FastForward);
			ArcaneDebugger.RegisterAction("林地：召唤生物（灵兔 + 两只灵光）", Spawn);
			ArcaneDebugger.RegisterAction("林地：状态（祭坛、半径、灵气格、待还原）", Status);
		}

		private static void Kit(Player player)
		{
			var src = player.GetSource_Misc("ArcaneDebugger");
			Main.hardMode = true;
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.WorldData);

			// The core: a tier 3 life crystal. The rite uses it up.
			var core = new Item(ModContent.ItemType<ArcaneCrystal>());
			((ArcaneCrystal)core.ModItem).SetData(new CrystalData(AspectRegistry.Life, AspectRegistry.None, 80, 3));
			player.QuickSpawnItem(src, core);

			// The diagram: the purification pedestal (shared with the purification rite), the core block, chalk.
			player.QuickSpawnItem(src, ModContent.ItemType<PurifyPedestalItem>(), 4);
			player.QuickSpawnItem(src, ModContent.ItemType<RiteCoreItem>());
			player.QuickSpawnItem(src, ModContent.ItemType<ChalkItem>(), 10);
			// The offerings of the rite, and the finished altars (to try the growth without the 30 s rite).
			player.QuickSpawnItem(src, ItemID.Acorn, 10);
			player.QuickSpawnItem(src, ItemID.GrassSeeds, 10);
			player.QuickSpawnItem(src, ItemID.Daybloom, 3);
			player.QuickSpawnItem(src, ItemID.FallenStar, 5);
			player.QuickSpawnItem(src, ModContent.ItemType<GroveAltarItem>(), 2);

			string tail = "研究需自己做（多人时研究在你自己的客户端，服务器改不了）。";
			if (player.whoAmI == Main.myPlayer && Main.netMode == NetmodeID.SinglePlayer) {
				ArcanePlayer ap = player.GetModPlayer<ArcanePlayer>();
				ap.Unlock(A1ResearchIds.NotePurity);
				ap.Unlock(PurifyResearchIds.RitePurify);
				foreach (string id in GroveResearch.All)
					ap.Unlock(id);
				tail = "笔记“林地之种”和 林地 仪式已解锁。";
			}
			ArcaneDebugger.Reply(player, "林地全套：已设肉后并发放物品。" + tail
				+ "布阵：净化基座每边至少 1 座，粉笔至少 4 枚，生晶放进阵心；或直接放祭坛，再用“快进”看它长。");
		}

		private static void FastForward(Player player)
		{
			GroveWorld.FastTicks = 60 * 60;
			int bumped = 0;
			foreach (GroveAltarTE te in GroveAltarTE.All) {
				if (te.Radius < 20) {
					te.Radius = 20;
					te.Sync();
				}
				bumped++;
			}
			ArcaneDebugger.Reply(player, $"林地快进：60 秒内祭坛每刻转化一批（6 倍）；现有 {bumped} 座祭坛，半径至少到 20。");
		}

		private static void Spawn(Player player)
		{
			var src = player.GetSource_Misc("ArcaneDebugger");
			int x = (int)player.Center.X, y = (int)player.Center.Y;
			NPC.NewNPC(src, x + 48, y, ModContent.NPCType<GroveHare>());
			NPC.NewNPC(src, x - 48, y - 32, ModContent.NPCType<GroveWisp>());
			NPC.NewNPC(src, x, y - 64, ModContent.NPCType<GroveWisp>());
			ArcaneDebugger.Reply(player, "已在你身边放出一只灵兔和两只灵光。灵光会绕最近的祭坛转，没有祭坛就绕出生点。");
		}

		private static void Status(Player player)
		{
			var lines = new List<string>();
			int n = 0;
			foreach (GroveAltarTE te in GroveAltarTE.All)
				lines.Add($"#{++n} ({te.Position.X},{te.Position.Y}) 半径 {te.Radius}/{GroveAltarTE.MaxRadius}{(GroveAltarTE.IsActive(te) ? "" : " 休眠")}");
			string altars = n == 0 ? "没有祭坛" : string.Join("；", lines);
			ArcaneDebugger.Reply(player, $"林地状态：{altars}。灵气格已抬高 {GroveWorld.BoostedCells} 格，待还原 {GroveWorld.PendingReverts} 项。");
		}
	}
}
