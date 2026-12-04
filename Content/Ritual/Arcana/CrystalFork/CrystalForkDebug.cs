using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Debug;
using ArcaneResonance.Content.Ritual.Arcana.Burst;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.CrystalFork
{
	/// <summary>
	/// 碎晶音叉 debugger actions (round3-plan 2.1), registered through <see cref="ArcaneDebugger.RegisterAction"/>. They run on the server or single player,
	/// only with DebugTools on (the debugger's own DebugAction message checks that on the server).
	///   碎晶：全套              the rite kit (core, diagram, offerings, the Gelatin Crystal) and two finished sigils; single player also unlocks the research;
	///   碎晶：挡 100% 水晶史莱姆  toggles <see cref="CrystalShatter.DebugAlways"/>: every crystal slime the Queen Slime spawns is shattered, with or without the counter;
	///   碎晶：清点水晶史莱姆      counts the crystal slimes on the server and on the pressing client; they must be equal, and 0 while the switch is on.
	/// </summary>
	public sealed class CrystalForkDebug : ModSystem
	{
		public override void OnModLoad()
		{
			ArcaneDebugger.RegisterAction("碎晶：全套（乱·律晶阶 3、三角基座、阵心、粉笔、祭品、明胶晶、2 枚秘印）", Kit);
			ArcaneDebugger.RegisterAction("碎晶：挡 100% 水晶史莱姆（开关，不看克制）", ToggleShatter);
			ArcaneDebugger.RegisterAction("碎晶：清点水晶史莱姆（服务器与本机各报一次）", Count);
		}

		public override void Unload() => CrystalShatter.DebugAlways = false;

		private static void Kit(Player player)
		{
			var src = player.GetSource_Misc("ArcaneDebugger");
			var core = new Item(ModContent.ItemType<ArcaneCrystal>());
			((ArcaneCrystal)core.ModItem).SetData(QueenSlimeSigil.Perfect.Core);
			player.QuickSpawnItem(src, core);
			player.QuickSpawnItem(src, ModContent.ItemType<BurstPedestalItem>(), 6);
			player.QuickSpawnItem(src, ModContent.ItemType<RiteCoreItem>());
			player.QuickSpawnItem(src, ModContent.ItemType<ChalkItem>(), 10);
			player.QuickSpawnItem(src, ItemID.PinkGel, 20);
			player.QuickSpawnItem(src, ItemID.CrystalShard, 10);
			player.QuickSpawnItem(src, ItemID.QueenSlimeCrystal);
			for (int i = 0; i < 2; i++) {
				var sigil = new Item(ModContent.ItemType<QueenSlimeSigil>());
				((QueenSlimeSigil)sigil.ModItem).SetData(QueenSlimeSigil.Perfect);
				player.QuickSpawnItem(src, sigil);
			}

			string tail = "研究需自己做（多人时研究在你自己的客户端，服务器改不了）。";
			if (player.whoAmI == Main.myPlayer && Main.netMode == NetmodeID.SinglePlayer) {
				var ap = player.GetModPlayer<Common.Players.ArcanePlayer>();
				ap.Unlock(BurstResearchIds.DiagramBurst);
				ap.Unlock(CrystalForkRite.ArcanumId);
				tail = "爆发阵图和秘仪“碎晶音叉”已解锁。";
			}
			ArcaneDebugger.Reply(player, "碎晶全套：已发放物品。" + tail + "到神圣之地的白天布阵（三角基座每边 2 座，粉笔 4 枚）；或直接用给的 2 枚秘印，召唤史莱姆皇后后在她 150 格内放。");
		}

		private static void ToggleShatter(Player player)
		{
			CrystalShatter.DebugAlways = !CrystalShatter.DebugAlways;
			ArcaneDebugger.Reply(player, CrystalShatter.DebugAlways
				? "碎晶：已开。皇后放出的每只水晶史莱姆都会在出生那一刻碎掉（不看克制）。打她，再用“清点”看有没有残留。"
				: "碎晶：已关。水晶史莱姆只在克制期间碎。");
		}

		private static void Count(Player player)
		{
			int here = CrystalShatter.CountAlive();
			if (Main.netMode == NetmodeID.Server) {
				Terraria.ModLoader.ModPacket p = ArcanaNet.StartEvent(RiteKind.CrystalFork, CrystalShatter.EventCount);
				p.Write((byte)System.Math.Min(here, 255));
				p.Send(toClient: player.whoAmI);
			}
			ArcaneDebugger.Reply(player, $"碎晶：{(Main.netMode == NetmodeID.Server ? "服务器" : "本机")}上有 {here} 只水晶史莱姆。" + (CrystalShatter.DebugAlways ? "（挡 100% 开着，应为 0）" : ""));
		}
	}
}
