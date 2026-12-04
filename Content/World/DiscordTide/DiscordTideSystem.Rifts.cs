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
		private static void OpenRift()
		{
			if (riftsOpened >= riftsWanted || !FindSite(phaseTicks >= 600 || riftsOpened > 0 && phaseTicks >= 300, out Point ground))
				return;
			int i = NPC.NewNPC(new EntitySource_Misc("ArcaneResonance:DiscordTide"), ground.X * 16 + 8, ground.Y * 16, RiftType);
			if (i < 0 || i >= Main.maxNPCs)
				return;
			riftsOpened++;
			SendRiftFx(Main.npc[i].Center, closing: false);
		}

		private static bool FindSite(bool anyGround, out Point ground)
		{
			ground = default;
			var players = new List<Player>();
			foreach (Player p in Main.ActivePlayers)
				if (!p.dead)
					players.Add(p);
			if (players.Count == 0)
				return false;
			var existing = new List<Vector2>();
			foreach (NPC n in Main.ActiveNPCs)
				if (n.type == RiftType)
					existing.Add(n.Center);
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
			return false;
		}

		/// <summary>The first solid tile in column x between y0 and y1 with a 3-wide, 6-high clear space above it.</summary>
		private static bool FindGround(int x, int y0, int y1, out int groundY)
		{
			groundY = 0;
			for (int y = y0; y < y1; y++) {
				if (!WorldGen.SolidTile(x, y))
					continue;
				bool clear = true;
				for (int k = 1; k <= 6 && clear; k++)
					for (int dx = -1; dx <= 1 && clear; dx++)
						if (WorldGen.SolidTile(x + dx, y - k) || Main.tile[x + dx, y - k].LiquidAmount > 0)
							clear = false;
				if (clear) {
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
