using System;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Aura;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Alchemy.Fragments;
using ArcaneResonance.Content.Debug;
using ArcaneResonance.Content.World;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Craft
{
	/// <summary>
	/// Debugger actions of group E (M3 T2-E), registered through <see cref="ArcaneDebugger.RegisterAction"/>; they run on the server or single player
	/// and only with DebugTools on.
	///   注魔：全套          progress to "after Plantera", the altar, core, chalk, bars, 魔化汞液, offerings, the crystals every rite needs, the six 淬晶剂 and the six shards;
	///                       (single player) also finishes the two notes;
	///   注魔：脚下灵气 800   raises the aura of the cell you stand in (融晶 asks 500);
	///   晶体：脚下种晶种     a seed that grows by the natural rules (not a finished crystal like the T0 action);
	///   晶体：催熟一阶       the seeds within 8 tiles are one second from their next tier;
	///   晶体：搭试验台       two pads at your feet with a seed on each: jungle grass with an ebonstone block nearby (生·虚) and a discord-land block (乱·虚).
	/// </summary>
	public sealed class CraftDebug : ModSystem
	{
		public override void OnModLoad()
		{
			ArcaneDebugger.RegisterAction("注魔：全套（进度、七曜台与阵材、晶体、祭品、淬晶剂、残片）", Kit);
			ArcaneDebugger.RegisterAction("注魔：脚下灵气设为 800", Aura);
			ArcaneDebugger.RegisterAction("晶体：在脚下种一颗晶种（走自然规则）", p => PlantSeed(p, 0));
			ArcaneDebugger.RegisterAction("晶体：催熟附近的晶种一阶", Ripen);
			ArcaneDebugger.RegisterAction("晶体：搭试验台（生·虚、乱·虚各一颗，要在地下）", Bed);
		}

		private static Item Crystal(int a, int b, int quality = 80, int tier = 3) => ArcaneCrystal.Make(new CrystalData(a, b, quality, tier));

		private static void Give(Player player, Item item, int stack = 1)
		{
			item.stack = stack;
			player.QuickSpawnItem(player.GetSource_Misc("ArcaneDebugger"), item, stack);
		}

		private static void Give(Player player, int type, int stack = 1) => player.QuickSpawnItem(player.GetSource_Misc("ArcaneDebugger"), type, stack);

		private static void Kit(Player player)
		{
			Main.hardMode = true;
			NPC.downedMechBoss1 = NPC.downedMechBoss2 = NPC.downedMechBoss3 = NPC.downedMechBossAny = true;
			NPC.downedPlantBoss = true;
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendData(MessageID.WorldData);

			// The diagram: the altar, the core block, chalk, and bars of both ores (the rites ask for the world's own).
			Give(player, ModContent.ItemType<QiyaoAltarItem>(), 6);
			Give(player, ModContent.ItemType<RiteCoreItem>());
			Give(player, ModContent.ItemType<ChalkItem>(), 30);
			Give(player, ItemID.MythrilBar, 30);
			Give(player, ItemID.OrichalcumBar, 30);
			Give(player, ModContent.ItemType<EnchantedMercury>(), 6);
			Give(player, ItemID.HallowedBar, 16);
			Give(player, ItemID.SoulofLight, 12);
			Give(player, ItemID.SoulofNight, 12);
			Give(player, ItemID.SoulofFright, 8);
			Give(player, ModContent.ItemType<SoulSealUndead>(), 2);

			// Fusing: 火+水 = 乱, 土+风 = 虚. 光: 火·律. 灵: 生·虚 (core) + 水·风 (work, a mist crystal of the two parents).
			Give(player, Crystal(AspectRegistry.Fire, AspectRegistry.None));
			Give(player, Crystal(AspectRegistry.Water, AspectRegistry.None));
			Give(player, Crystal(AspectRegistry.Earth, AspectRegistry.None));
			Give(player, Crystal(AspectRegistry.Air, AspectRegistry.None));
			Give(player, Crystal(AspectRegistry.Fire, AspectRegistry.Order));
			Give(player, Crystal(AspectRegistry.Life, AspectRegistry.Void));
			Give(player, Crystal(AspectRegistry.Water, AspectRegistry.Air));
			// Rune casting: R1 晶构 (土·律), R2 乱, R3 腐 (生·虚, above), R4 律, R5 生, R6 土 (above).
			Give(player, Crystal(AspectRegistry.Earth, AspectRegistry.Order));
			Give(player, Crystal(AspectRegistry.Chaos, AspectRegistry.None));
			Give(player, Crystal(AspectRegistry.Order, AspectRegistry.None));
			Give(player, Crystal(AspectRegistry.Life, AspectRegistry.None));

			Give(player, ModContent.ItemType<QuenchAgentResonance>());
			Give(player, ModContent.ItemType<QuenchAgentFixation>());
			Give(player, ModContent.ItemType<QuenchAgentPoolDraw>());
			Give(player, ModContent.ItemType<QuenchAgentLoop>());
			Give(player, ModContent.ItemType<QuenchAgentRadiance>());
			Give(player, ModContent.ItemType<QuenchAgentHeft>());
			Give(player, ModContent.ItemType<QueenSlimeShard>());
			Give(player, ModContent.ItemType<TwinsShard>());
			Give(player, ModContent.ItemType<DestroyerShard>());
			Give(player, ModContent.ItemType<PrimeShard>());
			Give(player, ModContent.ItemType<PlanteraShard>());
			Give(player, ModContent.ItemType<GolemShard>());

			string tail = "研究要自己做（多人时研究在你自己的客户端，服务器改不了）。";
			if (player.whoAmI == Main.myPlayer && Main.netMode == NetmodeID.SinglePlayer) {
				ArcanePlayer ap = player.GetModPlayer<ArcanePlayer>();
				foreach (string id in CraftResearch.All)
					ap.Unlock(id);
				tail = "两张笔记“注魔”“淬晶”已解锁。";
			}
			ArcaneDebugger.Reply(player, "注魔全套：已设世纪之花之后的进度并发放物品。" + tail
				+ "做法：七曜台每侧 2 座以上、粉笔 10 枚，中间放阵心；第一颗晶体放进阵心（阵核），第二件东西（晶体、神圣锭、淬晶剂、残片）右键阵心放进工件槽，再右键开始。先用“脚下灵气设为 800”。");
		}

		private static void Aura(Player player)
		{
			Point cell = AuraGrid.CellOfTile((int)(player.Center.X / 16f), (int)(player.Center.Y / 16f));
			int now = AuraSystem.GetAura(cell.X, cell.Y);
			AuraSystem.AddAura(cell.X, cell.Y, 800 - now);
			ArcaneDebugger.Reply(player, $"这一格的灵气 {now} → {AuraSystem.GetAura(cell.X, cell.Y)}（会自己慢慢回落）。");
		}

		private static bool Ground(Player player, int dx, out int x, out int y)
		{
			x = (int)(player.Center.X / 16f) + dx;
			y = (int)(player.Bottom.Y / 16f) - 1;
			return WorldGen.InWorld(x, y + 1, 6) && !Main.tile[x, y].HasTile && WorldGen.SolidTile(x, y + 1);
		}

		/// <summary>Places a crystal seed (tier 1, nothing read yet) at the tile; false when the tile is not free.</summary>
		private static bool Seed(int x, int y)
		{
			if (!WorldGen.InWorld(x, y, 6) || Main.tile[x, y].HasTile || !WorldGen.SolidTile(x, y + 1))
				return false;
			WorldGen.PlaceTile(x, y, ModContent.TileType<CrystalClusterTile>(), mute: true, forced: true);
			if (!Main.tile[x, y].HasTile)
				return false;
			ModContent.GetInstance<CrystalTE>().Place(x, y);
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendTileSquare(-1, x, y, 1);
			return true;
		}

		private static void PlantSeed(Player player, int dx)
		{
			if (!Ground(player, dx, out int x, out int y) || !Seed(x, y)) {
				ArcaneDebugger.Reply(player, "脚下放不下晶种：这格要是空的，下面要是实心方块。");
				return;
			}
			string where = y > Main.worldSurface ? "地下" : "地表（生·虚晶要求在地下）";
			ArcaneDebugger.Reply(player, $"已种下一颗晶种（{where}）。用“催熟附近的晶种一阶”，等一秒它长到下一阶并按自然规则读魔素；再催一次到阶 3。");
		}

		private static void Ripen(Player player)
		{
			int n = 0;
			int px = (int)(player.Center.X / 16f), py = (int)(player.Center.Y / 16f);
			foreach (Terraria.DataStructures.TileEntity te in Terraria.DataStructures.TileEntity.ByID.Values) {
				if (te is not CrystalTE crystal || Math.Abs(crystal.Position.X - px) > 8 || Math.Abs(crystal.Position.Y - py) > 8 || crystal.Tier >= CrystalData.MaxGrowTier)
					continue;
				crystal.Progress = CrystalTE.ProgressPerTier - 1;
				Point cell = AuraGrid.CellOfTile(crystal.Position.X, crystal.Position.Y);
				if (AuraSystem.GetAura(cell.X, cell.Y) < 100)
					AuraSystem.AddAura(cell.X, cell.Y, 300);
				n++;
			}
			ArcaneDebugger.Reply(player, n == 0 ? "附近 8 格内没有还在长的晶种。" : $"{n} 颗晶种已到阶临界，下一秒长一阶。");
		}

		private static void SetBlock(int x, int y, int type)
		{
			if (!WorldGen.InWorld(x, y, 6))
				return;
			WorldGen.KillTile(x, y, noItem: true);
			WorldGen.PlaceTile(x, y, type, mute: true, forced: true);
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendTileSquare(-1, x, y, 1);
		}

		private static void Bed(Player player)
		{
			int cx = (int)(player.Center.X / 16f), floor = (int)(player.Bottom.Y / 16f);
			int row = floor - 1;
			// Two pads at your level: jungle grass on the right with an ebonstone block four tiles on, a discord-land block on the left.
			int discord = DiscordLand.DiscordOf(TileID.Stone);
			if (discord == 0) {
				ArcaneDebugger.Reply(player, "没有找到不谐地方块（DiscordLand 还没登记），先别搭。");
				return;
			}
			SetBlock(cx + 2, floor, TileID.JungleGrass);
			SetBlock(cx + 6, floor, TileID.Ebonstone);
			SetBlock(cx - 3, floor, discord);
			bool a = Seed(cx + 2, row), b = Seed(cx - 3, row);
			string where = row > Main.worldSurface ? "" : " 你在地表，生·虚晶要求在地下，请到地下再搭。";
			ArcaneDebugger.Reply(player, $"试验台：右边丛林草（+腐化石）{(a ? "已种" : "没种成")}，左边不谐地方块{(b ? "已种" : "没种成")}。催熟两次，看魔素：右边应是 生·虚，左边应是 乱·虚。{where}");
		}
	}
}
