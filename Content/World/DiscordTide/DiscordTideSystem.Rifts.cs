using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Aura;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.World.DiscordTide
{
	/// <summary>The rift half of <see cref="DiscordTideSystem"/>: where rifts open, and what they may spawn.</summary>
	public sealed partial class DiscordTideSystem
	{
		private static int RiftType => ModContent.NPCType<DiscordRift>();

		public static int RiftsAlive()
		{
			int n = 0, type = RiftType;
			foreach (NPC npc in Main.ActiveNPCs)
				if (npc.type == type)
					n++;
			return n;
		}

		/// <summary>Opens one more rift. Tries discord ground in cells near the players first; after 10 s without a first rift, any ground near a player.</summary>
		private static bool OpenRift()
		{
			if (riftsOpened >= RiftsWanted || !FindSite(phaseTicks >= 600 || riftsOpened > 0 && phaseTicks >= 300, out Point ground))
				return false;
			int i = NPC.NewNPC(new EntitySource_Misc("ArcaneResonance:DiscordTide"), ground.X * 16 + 8, ground.Y * 16, RiftType);
			if (i < 0 || i >= Main.maxNPCs)
				return false;
			riftsOpened++;
			SendRiftFx(Main.npc[i].Center, closing: false);
			return true;
		}

		private static bool FindSite(bool anyGround, out Point ground)
		{
			ground = default;
			var existing = new List<Vector2>();
			foreach (NPC n in Main.ActiveNPCs)
				if (n.type == RiftType)
					existing.Add(n.Center);
			if (Tower is Point tower)
				return TowerSite(tower, riftsOpened, existing, out ground);
			var players = new List<Player>();
			foreach (Player p in Main.ActivePlayers)
				if (!p.dead)
					players.Add(p);
			if (players.Count == 0)
				return false;
			AuraGrid g = AuraSystem.Grid;
			for (int attempt = 0; attempt < 80; attempt++) {
				Player pl = players[Main.rand.Next(players.Count)];
				int x, y0, y1;
				if (attempt < 50 && g != null) {
					Point pc = AuraGrid.CellOfWorld(pl.Center);
					int cx = pc.X + Main.rand.Next(-5, 6), cy = pc.Y + Main.rand.Next(-3, 4);
					if (!g.InBounds(cx, cy) || g.Dissonance[g.Index(cx, cy)] < HotDissonance)
						continue;
					x = cx * AuraGrid.CellSize + Main.rand.Next(AuraGrid.CellSize);
					y0 = cy * AuraGrid.CellSize;
					y1 = y0 + AuraGrid.CellSize;
				}
				else if (anyGround) {
					x = (int)(pl.Center.X / 16f) + Main.rand.Next(30, 90) * (Main.rand.NextBool() ? 1 : -1);
					y0 = (int)(pl.Center.Y / 16f) - 40;
					y1 = y0 + 90;
				}
				else
					continue;
				if (!WorldGen.InWorld(x, y0, 30) || !FindGround(x, Math.Max(y0, 30), Math.Min(y1, Main.maxTilesY - 30), out int gy))
					continue;
				var site = new Vector2(x * 16f, gy * 16f);
				bool apart = true;
				foreach (Vector2 e in existing)
					if (Vector2.Distance(e, site) < 30 * 16f)
						apart = false;
				if (!apart)
					continue;
				ground = new Point(x, gy);
				return true;
			}
			// A sky bridge or a low cavern may have no solid ground with the usual headroom.
			return anyGround && existing.Count == 0 &&
				TowerSite(players[Main.rand.Next(players.Count)].Center.ToTileCoordinates(), riftsOpened, existing, out ground);
		}

		// Attack from both flanks, then above the tower, then further out. A builder can prepare
		// platforms under the rifts; in open air they can also hover. Never require a particular biome.
		internal static bool TowerSite(Point tower, int opened, List<Vector2> existing, out Point ground)
		{
			ground = default;
			int offset = opened switch { 0 => -22, 1 => 22, 2 => 0, 3 => -42, _ => 42 };
			int x0 = tower.X + offset, y0 = tower.Y + (offset == 0 ? -9 : 2);
			int best = int.MaxValue;
			for (int x = tower.X - 48; x <= tower.X + 48; x++) {
				for (int y = tower.Y - 18; y <= tower.Y + 18; y++) {
					int score = (x - x0) * (x - x0) + (y - y0) * (y - y0);
					if (score >= best || !WorldGen.InWorld(x, y, 10) || !ClearSpace(x, y, 4))
						continue;
					if (offset != 0 && !WorldGen.SolidTile(x, y) && !(Main.tile[x, y].HasTile && TileID.Sets.Platforms[Main.tile[x, y].TileType]))
						score += 36;
					Vector2 center = new(x * 16 + 8, y * 16 - 31);
					if (score >= best || Vector2.DistanceSquared(center, tower.ToWorldCoordinates()) < 6 * 16 * 6 * 16)
						continue;
					bool apart = true;
					foreach (Vector2 at in existing)
						if (Vector2.DistanceSquared(at, center) < 10 * 16 * 10 * 16)
							apart = false;
					if (!apart)
						continue;
					ground = new Point(x, y);
					if ((best = score) == 0)
						return true;
				}
			}
			return best != int.MaxValue;
		}

		private static bool ClearSpace(int x, int y, int height)
		{
			for (int k = 1; k <= height; k++)
				for (int dx = -1; dx <= 1; dx++)
					if (WorldGen.SolidTile(x + dx, y - k) || Main.tile[x + dx, y - k].LiquidAmount > 0)
						return false;
			return true;
		}

		/// <summary>The first solid tile in column x between y0 and y1 with a 3-wide, 6-high clear space above it.</summary>
		private static bool FindGround(int x, int y0, int y1, out int groundY)
		{
			groundY = 0;
			for (int y = y0; y < y1; y++) {
				if (WorldGen.SolidTile(x, y) && ClearSpace(x, y, 6)) {
					groundY = y;
					return true;
				}
			}
			return false;
		}

		// ---------- spawns (called by DiscordRift on the server / single player) ----------

		public static int MonsterCap => Math.Min(18, 6 + 3 * CountPlayers());

		public static bool CanSpawnMonster()
		{
			if (Phase != TidePhase.Rifts)
				return false;
			int n = 0;
			foreach (NPC npc in Main.ActiveNPCs)
				if (npc.ModNPC is TideMonster)
					n++;
			return n < MonsterCap;
		}

		/// <summary>Picks a monster type by weight: ghost 30, bat 30, golem 25, shard 15.</summary>
		public static int PickMonster()
		{
			int r = Main.rand.Next(100);
			if (r < 30)
				return ModContent.NPCType<DiscordGhost>();
			if (r < 60)
				return ModContent.NPCType<DiscordBat>();
			if (r < 85)
				return ModContent.NPCType<DiscordGolem>();
			return ModContent.NPCType<DiscordShard>();
		}

		private static NPC FindBoss()
		{
			int type = ModContent.NPCType<OffKeyOne>();
			foreach (NPC n in Main.ActiveNPCs)
				if (n.type == type)
					return n;
			return null;
		}

		private static void RemoveAll(bool rifts, bool monsters, bool boss, bool fx)
		{
			int riftType = RiftType, bossType = ModContent.NPCType<OffKeyOne>();
			foreach (NPC n in Main.ActiveNPCs) {
				bool hit = rifts && n.type == riftType || monsters && n.ModNPC is TideMonster || boss && n.type == bossType;
				if (!hit)
					continue;
				if (fx && n.type == riftType)
					SendRiftFx(n.Center, closing: true);
				n.active = false;
				n.netSkip = -1;
				n.life = 0;
				if (Main.netMode == NetmodeID.Server)
					NetMessage.SendData(MessageID.SyncNPC, number: n.whoAmI);
			}
		}
	}
}
