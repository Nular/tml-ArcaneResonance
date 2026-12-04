using ArcaneResonance.Common.Aura;
using ArcaneResonance.Common.Configs;
using ArcaneResonance.Content.Debug;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.World.DiscordTide
{
	/// <summary>
	/// 不谐 debugger actions (round3-plan 2.1), registered through <see cref="ArcaneDebugger.RegisterAction"/>; they run on the server or single player, only with DebugTools on.
	///   不谐潮：全套          sets hardmode, puts 900 dissonance into the 3x3 cells around the player and starts the tide at once;
	///   不谐潮：开始          starts the tide at once, skipping the world checks (not while one runs);
	///   不谐潮：满进度        fills the bar, the rifts close and the Off-Key One comes;
	///   不谐潮：结束          ends the tide as lost (rifts and monsters removed);
	///   不谐潮：状态          phase, points, rifts alive, the cell census (hot / explored) and the cooldown, and why a natural start would not happen now;
	///   不谐地：标准档扩散    turns hardmode on, sets DiscordLand to Standard in memory (the config file is not touched), turns a patch of stone, dirt, sand and snow around
	///                         the player into discord blocks and runs the spread sped up for 60 s (every rule is the real one, only the pick rate is faster);
	///   不谐地：切换世纪花    flips "Plantera defeated" so the high-tier purification (radius x2) can be tried and undone.
	/// </summary>
	public sealed class DiscordTideDebug : ModSystem
	{
		public override void OnModLoad()
		{
			ArcaneDebugger.RegisterAction("不谐潮：全套（肉后、脚下不谐 900、立刻开始）", Kit);
			ArcaneDebugger.RegisterAction("不谐潮：开始（跳过条件）", Start);
			ArcaneDebugger.RegisterAction("不谐潮：满进度（裂隙关闭，走调者出场）", Full);
			ArcaneDebugger.RegisterAction("不谐潮：结束（算失败）", Stop);
			ArcaneDebugger.RegisterAction("不谐潮：状态", Status);
			ArcaneDebugger.RegisterAction("不谐地：标准档扩散（肉后、铺一块、快进 60 秒）", Spread);
			ArcaneDebugger.RegisterAction("不谐地：切换世纪花已击败（高阶净化）", TogglePlantera);
		}

		private static void Kit(Player player)
		{
			Main.hardMode = true;
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.WorldData);
			Point c = AuraGrid.CellOfWorld(player.Center);
			for (int dx = -1; dx <= 1; dx++)
				for (int dy = -1; dy <= 1; dy++)
					AuraSystem.AddDissonance(c.X + dx, c.Y + dy, 900);
			Start(player);
		}

		private static void Start(Player player)
		{
			Main.hardMode = true;
			ArcaneDebugger.Reply(player, DiscordTideSystem.TryStart(true, out string why)
				? "不谐潮开始了。裂隙在你附近的不谐地上打开（没有不谐地就开在附近的地面上，最长等 10 秒）。打怪、关裂隙填进度条；满了走调者出场。"
				: "没能开始：" + why);
		}

		private static void Full(Player player)
		{
			if (DiscordTideSystem.Phase != TidePhase.Rifts) {
				ArcaneDebugger.Reply(player, "现在不在裂隙阶段（先“开始”）。");
				return;
			}
			DiscordTideSystem.SkipToBoss();
			ArcaneDebugger.Reply(player, "进度条满了，裂隙关闭，走调者出场。打败它，潮才算赢。");
		}

		private static void Stop(Player player)
		{
			DiscordTideSystem.End(false);
			ArcaneDebugger.Reply(player, "不谐潮已结束（失败）：裂隙、怪和走调者都清掉了。");
		}

		private static void Status(Player player)
		{
			(int hot, int seen) = DiscordTideSystem.Census();
			string natural = DiscordTideSystem.Active ? "已在进行" : DiscordTideSystem.CooldownLeft > 0 ? $"冷却还剩 {DiscordTideSystem.CooldownLeft / 3600} 分钟（游戏刻）" : "冷却已过";
			ArcaneDebugger.Reply(player, $"不谐潮：阶段 {DiscordTideSystem.Phase}，进度 {DiscordTideSystem.Points}/{DiscordTideSystem.Goal}，裂隙 {DiscordTideSystem.RiftsAlive()} 个；"
				+ $"不谐 ≥ {DiscordTideSystem.HotDissonance} 的格 {hot} / 已探索 {seen}（要 ≥ {DiscordTideSystem.HotRatio:P0}，且至少 {DiscordTideSystem.MinHot} 格、探索 ≥ {DiscordTideSystem.MinSeen} 格）；{natural}；"
				+ $"设置“不谐潮” {(ArcaneServerConfig.Instance.DiscordTide ? "开" : "关")}，肉后 {(Main.hardMode ? "是" : "否")}。");
		}

		private static void Spread(Player player)
		{
			Main.hardMode = true;
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.WorldData);
			ArcaneServerConfig.Instance.DiscordLand = DiscordLandMode.Standard;
			int px = (int)(player.Center.X / 16f), py = (int)(player.Center.Y / 16f), made = 0;
			for (int x = px - 6; x <= px + 6; x++) {
				for (int y = py - 6; y <= py + 6; y++) {
					if (!WorldGen.InWorld(x, y, 10) || !Main.tile[x, y].HasTile)
						continue;
					Tile tile = Main.tile[x, y];
					int to = DiscordLand.DiscordOf(tile.TileType);
					if (to <= 0 || (x - px) * (x - px) + (y - py) * (y - py) > 36)
						continue;
					tile.TileType = (ushort)to;
					WorldGen.SquareTileFrame(x, y, true);
					made++;
				}
			}
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendTileSquare(-1, px - 7, py - 7, 15, 15);
			DiscordSpreadDebug.FastTicks = 60 * 60;
			ArcaneDebugger.Reply(player, $"已转 {made} 格不谐方块，设置临时切到“标准”档，60 秒内快进扩散。站在床、塔或林地祭坛 25 格内的方块不会被扩散到。净化阵能清回去。");
		}

		private static void TogglePlantera(Player player)
		{
			NPC.downedPlantBoss = !NPC.downedPlantBoss;
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.WorldData);
			ArcaneDebugger.Reply(player, NPC.downedPlantBoss ? "世纪花现在算已击败：净化阵清不谐地的半径翻倍（40 → 80）。" : "世纪花现在算没击败：净化阵半径回到 40。");
		}
	}
}
