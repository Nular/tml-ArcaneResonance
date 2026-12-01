using System.Collections.Generic;
using ArcaneResonance.Content.Ritual.Purify;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneResonance.Content.World
{
	/// <summary>
	/// The body of <see cref="Common.Aura.Dissonance.Protected"/> (chosen-design 8.2): no discord land within 25 tiles of
	/// a bed, a pylon, a town NPC's home tile or a purification circle (<see cref="PurifyWorld.Points"/>).
	/// Beds and pylons are found by scanning tiles around a 16x16 block once and caching the result for 10 s, so a
	/// conversion batch costs one scan of (16 + 50)^2 tiles at most, never a world scan. Town NPC homes are read from the
	/// NPC list with the same refresh.
	/// shortcut: a bed or pylon placed inside the 10 s cache window is seen up to 10 s late; fine for a slow, mild spread.
	/// </summary>
	public static class DiscordProtection
	{
		public const int Radius = 25;
		private const int Block = 16;
		private const int RefreshTicks = 600;
		private const int MaxCachedBlocks = 2048;

		private static readonly Dictionary<int, List<Point>> blocks = new();
		private static readonly List<Point> homes = new();
		private static uint stamp;
		private static bool valid;

		public static bool IsProtected(Point tile)
		{
			Refresh();
			int bx = tile.X / Block, by = tile.Y / Block;
			int key = bx * 4096 + by;
			if (!blocks.TryGetValue(key, out List<Point> found)) {
				found = ScanBlock(bx, by);
				blocks[key] = found;
			}
			return AnyNear(found, tile) || AnyNear(homes, tile) || AnyNear(PurifyWorld.Points, tile);
		}

		/// <summary>Drops the cache (world unload, or a purification circle added or removed).</summary>
		public static void Invalidate() => valid = false;

		private static bool AnyNear(IReadOnlyList<Point> points, Point tile)
		{
			for (int i = 0; i < points.Count; i++) {
				int dx = points[i].X - tile.X, dy = points[i].Y - tile.Y;
				if (dx * dx + dy * dy <= Radius * Radius)
					return true;
			}
			return false;
		}

		private static void Refresh()
		{
			if (valid && Main.GameUpdateCount - stamp < RefreshTicks && blocks.Count < MaxCachedBlocks)
				return;
			valid = true;
			stamp = Main.GameUpdateCount;
			blocks.Clear();
			homes.Clear();
			foreach (NPC npc in Main.ActiveNPCs)
				if (npc.townNPC && !npc.homeless)
					homes.Add(new Point(npc.homeTileX, npc.homeTileY));
		}

		private static List<Point> ScanBlock(int bx, int by)
		{
			var list = new List<Point>();
			int x0 = System.Math.Max(0, bx * Block - Radius), x1 = System.Math.Min(Main.maxTilesX - 1, bx * Block + Block - 1 + Radius);
			int y0 = System.Math.Max(0, by * Block - Radius), y1 = System.Math.Min(Main.maxTilesY - 1, by * Block + Block - 1 + Radius);
			for (int x = x0; x <= x1; x++) {
				for (int y = y0; y <= y1; y++) {
					Tile t = Main.tile[x, y];
					if (!t.HasTile)
						continue;
					int type = t.TileType;
					if (TileID.Sets.CanBeSleptIn[type] || type == TileID.TeleportationPylon || System.Array.IndexOf(TileID.Sets.CountsAsPylon, type) >= 0)
						list.Add(new Point(x, y));
				}
			}
			return list;
		}
	}
}
