using System;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.World;
using ArcaneResonance.Content.Alchemy;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Debug
{
	/// <summary>
	/// The general M3 debugger modes of round 3 (round3-plan 0-9): world progress, summoning the M3 bosses, starting the events, planting a
	/// crystal of a chosen aspect and tier. Each group registers its own "全套" action in its own folder with
	/// <see cref="ArcaneDebugger.RegisterAction"/>. All of these run on the server / single player, only when DebugTools is on.
	/// </summary>
	public sealed class M3DebugActions : ModSystem
	{
		public override void OnModLoad()
		{
			ArcaneDebugger.RegisterAction("M3 进度：任一机械 Boss 之后", p => SetProgress(p, 1));
			ArcaneDebugger.RegisterAction("M3 进度：三机械 Boss 之后", p => SetProgress(p, 3));
			ArcaneDebugger.RegisterAction("M3 进度：世纪之花之后", p => SetProgress(p, 4));

			ArcaneDebugger.RegisterAction("召唤：史莱姆皇后", p => Summon(p, NPCID.QueenSlimeBoss));
			ArcaneDebugger.RegisterAction("召唤：双子魔眼", p => Summon(p, NPCID.Retinazer, NPCID.Spazmatism));
			ArcaneDebugger.RegisterAction("召唤：毁灭者", p => Summon(p, NPCID.TheDestroyer));
			ArcaneDebugger.RegisterAction("召唤：机械骷髅王", p => Summon(p, NPCID.SkeletronPrime));
			ArcaneDebugger.RegisterAction("召唤：世纪之花", p => Summon(p, NPCID.Plantera));

			ArcaneDebugger.RegisterAction("事件：海盗入侵（开始/停止）", p => ToggleInvasion(p, InvasionID.PirateInvasion));
			ArcaneDebugger.RegisterAction("事件：日食（开始/停止）", ToggleEclipse);
			ArcaneDebugger.RegisterAction("事件：旧日军团（开始）", StartOldOnes);
			ArcaneDebugger.RegisterAction("事件：不谐潮（开始/停止）", ToggleTide);

			ArcaneDebugger.RegisterAction("晶体：主魔素 +1", p => CycleAspect(p, ref plantMain, "主魔素", false));
			ArcaneDebugger.RegisterAction("晶体：第二魔素 +1（含无）", p => CycleAspect(p, ref plantSecond, "第二魔素", true));
			ArcaneDebugger.RegisterAction("晶体：阶 +1（1-4）", CycleTier);
			ArcaneDebugger.RegisterAction("晶体：在脚下种一颗（用上面的设定）", Plant);
		}

		private static void SendWorld()
		{
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.WorldData);
		}

		/// <summary>level 1 = any mechanical boss, 3 = all three, 4 = all three and Plantera. Only sets flags up, never down.</summary>
		private static void SetProgress(Player player, int level)
		{
			Main.hardMode = true;
			NPC.downedMechBoss1 = true;
			NPC.downedMechBossAny = true;
			if (level >= 3)
				NPC.downedMechBoss2 = NPC.downedMechBoss3 = true;
			if (level >= 4)
				NPC.downedPlantBoss = true;
			SendWorld();
			ArcaneDebugger.Reply(player, level switch { 1 => "进度：肉后，任一机械 Boss 已击败", 3 => "进度：三机械 Boss 已击败", _ => "进度：世纪之花已击败" });
		}

		private static void Summon(Player player, params int[] types)
		{
			foreach (int type in types)
				NPC.SpawnOnPlayer(player.whoAmI, type);
		}

		private static void ToggleInvasion(Player player, int invasion)
		{
			if (Main.invasionType == invasion) {
				Main.invasionType = 0;
				Main.invasionSize = 0;
				Main.invasionProgress = 0;
				SendWorld();
				ArcaneDebugger.Reply(player, "入侵已停止");
			}
			else {
				Main.StartInvasion(invasion);
				ArcaneDebugger.Reply(player, "入侵已开始");
			}
		}

		private static void ToggleEclipse(Player player)
		{
			Main.eclipse = !Main.eclipse;
			if (Main.eclipse)
				Main.dayTime = true; // an eclipse only runs in daylight
			SendWorld();
			ArcaneDebugger.Reply(player, Main.eclipse ? "日食已开始" : "日食已结束");
		}

		private static void StartOldOnes(Player player)
		{
			if (Terraria.GameContent.Events.DD2Event.Ongoing) {
				ArcaneDebugger.Reply(player, "旧日军团已经在进行");
				return;
			}
			Terraria.GameContent.Events.DD2Event.StartInvasion();
			ArcaneDebugger.Reply(player, "旧日军团已开始");
		}

		private static void ToggleTide(Player player)
		{
			// T2-C turns this state into the real event; until then it only flips the flag the other systems read.
			if (DiscordTideState.Active)
				DiscordTideState.End();
			else
				DiscordTideState.Start();
			ArcaneDebugger.Reply(player, DiscordTideState.Active ? "不谐潮已开始" : "不谐潮已结束");
		}

		// ---- crystal planting: settings are kept per run of the server / single player, not per player ----
		private static int plantMain = AspectRegistry.Fire, plantSecond = AspectRegistry.None, plantTier = 3;

		private static void CycleAspect(Player player, ref int aspect, string label, bool allowNone)
		{
			// Order: none (second only), then every aspect id 0..Count-1 (the 8 roots, then the composites).
			int next = aspect + 1;
			if (aspect == AspectRegistry.None)
				next = 0;
			if (next >= AspectRegistry.Count)
				next = allowNone ? AspectRegistry.None : 0;
			aspect = next;
			ArcaneDebugger.Reply(player, $"{label}：{AspectName(aspect)}");
		}

		private static string AspectName(int aspect) => aspect == AspectRegistry.None ? "无" : AspectRegistry.Get(aspect).DisplayName.Value;

		private static void CycleTier(Player player)
		{
			plantTier = plantTier % CrystalData.MaxTier + 1;
			ArcaneDebugger.Reply(player, $"阶：{plantTier}");
		}

		/// <summary>Plants a finished crystal on the block under the player's feet (the tile it stands in must be empty).</summary>
		private static void Plant(Player player)
		{
			int x = (int)(player.Center.X / 16f);
			int y = (int)(player.Bottom.Y / 16f) - 1;
			if (!WorldGen.InWorld(x, y + 1, 5) || Main.tile[x, y].HasTile || !WorldGen.SolidTile(x, y + 1)) {
				ArcaneDebugger.Reply(player, "脚下放不下晶体：这格要是空的，下面要是实心方块");
				return;
			}
			WorldGen.PlaceTile(x, y, ModContent.TileType<CrystalClusterTile>(), mute: true, forced: true);
			if (!Main.tile[x, y].HasTile) {
				ArcaneDebugger.Reply(player, "晶体没放成功");
				return;
			}
			int id = ModContent.GetInstance<CrystalTE>().Place(x, y);
			if (id >= 0 && TileEntityOf(x, y) is CrystalTE te) {
				var data = new CrystalData(plantMain, plantSecond, 80, plantTier);
				te.Data = data;
				te.Tier = Math.Min(plantTier, CrystalData.MaxGrowTier); // growth stops at the last grown tier; data keeps tier 4
				Main.tile[x, y].TileFrameX = (short)((te.Tier - 1) * 18);
				if (Main.netMode == NetmodeID.Server) {
					NetMessage.SendTileSquare(-1, x, y, 1);
					NetMessage.SendData(MessageID.TileEntitySharing, -1, -1, null, te.ID, x, y);
				}
			}
			ArcaneDebugger.Reply(player, $"已种下：{AspectName(plantMain)}·{AspectName(plantSecond)} 阶{plantTier}");
		}

		private static ModTileEntity TileEntityOf(int x, int y) =>
			Terraria.DataStructures.TileEntity.ByPosition.TryGetValue(new Terraria.DataStructures.Point16(x, y), out var te) ? te as ModTileEntity : null;
	}
}
