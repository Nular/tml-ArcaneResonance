using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Enums;
using Terraria.ID;

namespace ArcaneResonance.Content.Glyphs
{
	/// <summary>
	/// World uses of the effect glyphs (chosen-design 9: every effect works in combat and on the world).
	/// Call on the casting client only; tile edits go through the same vanilla messages a pickaxe or the Ice Rod
	/// uses (MessageID.TileManipulation), so the server applies its own tile rules.
	/// </summary>
	public static class GlyphWorld
	{
		/// <summary>Server setting "allow world changes" (M1 review 2.8): off = glyphs never dig, freeze water or cut tiles.</summary>
		private static bool WorldChangesAllowed => Common.Configs.ArcaneServerConfig.Instance.AllowWorldChanges;

		/// <summary>Dig: mines like the player's best pickaxe (same pick power, dungeon / temple rules, chests).
		/// An ore tile pulls the whole vein up to <paramref name="maxTiles"/>; any other tile mines a small patch.</summary>
		public static int Dig(Player owner, int x, int y, int stage, int maxTiles)
		{
			if (owner.whoAmI != Main.myPlayer || !WorldGen.InWorld(x, y, 10) || !WorldChangesAllowed)
				return 0;
			int power = owner.GetBestPickaxe()?.pick ?? 0;
			if (power <= 0)
				return 0;
			Tile t = Main.tile[x, y];
			if (!t.HasTile)
				return 0;

			int mined = 0;
			if (TileID.Sets.Ore[t.TileType]) {
				// Flood fill the vein, 8-neighbourhood, same tile type.
				ushort type = t.TileType;
				var open = new Queue<Point>();
				var seen = new HashSet<Point>();
				open.Enqueue(new Point(x, y));
				seen.Add(new Point(x, y));
				while (open.Count > 0 && mined < maxTiles) {
					Point p = open.Dequeue();
					if (!MineOne(owner, p.X, p.Y, power))
						continue;
					mined++;
					for (int dx = -1; dx <= 1; dx++) {
						for (int dy = -1; dy <= 1; dy++) {
							var q = new Point(p.X + dx, p.Y + dy);
							if (seen.Count < 256 && WorldGen.InWorld(q.X, q.Y, 10) && seen.Add(q) && Main.tile[q.X, q.Y].HasTile && Main.tile[q.X, q.Y].TileType == type)
								open.Enqueue(q);
						}
					}
				}
				return mined;
			}

			int r = stage >= 3 ? 1 : stage == 2 ? 1 : 0;
			for (int dx = -r; dx <= r && mined < maxTiles; dx++) {
				for (int dy = -r; dy <= r && mined < maxTiles; dy++) {
					if (stage == 2 && dx != 0 && dy != 0)
						continue; // stage 2: plus shape
					if (MineOne(owner, x + dx, y + dy, power))
						mined++;
				}
			}
			return mined;
		}

		private static bool MineOne(Player owner, int x, int y, int power)
		{
			if (!WorldGen.InWorld(x, y, 10))
				return false;
			Tile t = Main.tile[x, y];
			if (!t.HasTile || Main.tileContainer[t.TileType] || TileID.Sets.BasicChest[t.TileType] || !WorldGen.CanKillTile(x, y))
				return false;
			// Belt and braces on top of the vanilla pick rules.
			if (Main.tileDungeon[t.TileType] && !NPC.downedBoss3)
				return false;
			if ((t.TileType == TileID.LihzahrdBrick || t.TileType == TileID.LihzahrdAltar) && !NPC.downedPlantBoss)
				return false;
			// PickTile is one pickaxe hit (damage, sound, sync); a few hits break anything the pickaxe could.
			for (int i = 0; i < 6 && Main.tile[x, y].HasTile; i++)
				owner.PickTile(x, y, power);
			return !Main.tile[x, y].HasTile;
		}

		/// <summary>Freeze: turns water surface tiles near the point into ice blocks (the Ice Rod's tile), a bridge over water.</summary>
		public static int FreezeWater(Player owner, Vector2 world, int radiusTiles, int maxTiles)
		{
			if (owner.whoAmI != Main.myPlayer || maxTiles <= 0 || !WorldChangesAllowed)
				return 0;
			Point c = world.ToTileCoordinates();
			int made = 0;
			for (int dx = -radiusTiles; dx <= radiusTiles && made < maxTiles; dx++) {
				for (int dy = -radiusTiles; dy <= radiusTiles && made < maxTiles; dy++) {
					int x = c.X + dx, y = c.Y + dy;
					if (!WorldGen.InWorld(x, y, 10) || !IsWaterSurface(x, y))
						continue;
					Tile t = Main.tile[x, y];
					t.LiquidAmount = 0;
					if (WorldGen.PlaceTile(x, y, TileID.MagicalIceBlock, mute: true, forced: true)) {
						made++;
						if (Main.netMode == NetmodeID.MultiplayerClient)
							NetMessage.SendData(MessageID.TileManipulation, -1, -1, null, 1, x, y, TileID.MagicalIceBlock);
					}
				}
			}
			return made;
		}

		public static bool IsWaterSurface(int x, int y)
		{
			Tile t = Main.tile[x, y];
			if (t.HasTile || t.LiquidAmount < 128 || t.LiquidType != LiquidID.Water)
				return false;
			Tile up = Main.tile[x, y - 1];
			return up.LiquidAmount == 0 && !(up.HasTile && Main.tileSolid[up.TileType]);
		}

		/// <summary>Cuts tiles in a radius. onlyType = -1 cuts everything a projectile may cut (grass, vines, pots, webs).</summary>
		public static int Cut(Player owner, Vector2 world, int radiusTiles, int onlyType = -1)
		{
			if (owner.whoAmI != Main.myPlayer || !WorldChangesAllowed)
				return 0;
			Point c = world.ToTileCoordinates();
			int cut = 0;
			for (int dx = -radiusTiles; dx <= radiusTiles; dx++) {
				for (int dy = -radiusTiles; dy <= radiusTiles; dy++) {
					int x = c.X + dx, y = c.Y + dy;
					if (dx * dx + dy * dy > radiusTiles * radiusTiles || !WorldGen.InWorld(x, y, 10))
						continue;
					Tile t = Main.tile[x, y];
					if (!t.HasTile || !Main.tileCut[t.TileType] || (onlyType >= 0 && t.TileType != onlyType) || !WorldGen.CanCutTile(x, y, TileCuttingContext.AttackProjectile))
						continue;
					WorldGen.KillTile(x, y);
					if (Main.netMode == NetmodeID.MultiplayerClient)
						NetMessage.SendData(MessageID.TileManipulation, -1, -1, null, 0, x, y);
					cut++;
				}
			}
			return cut;
		}
	}
}
