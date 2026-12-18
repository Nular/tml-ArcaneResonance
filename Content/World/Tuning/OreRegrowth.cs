using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Configs;
using ArcaneResonance.Common.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Utilities;

namespace ArcaneResonance.Content.World.Tuning
{
	/// <summary>
	/// Ore regrowth along the tower beams (chosen-design 3.3, round3-plan 2.4). Server / single player only, and only while the server
	/// config <see cref="ArcaneServerConfig.OreRegrowth"/> is on.
	/// Every <see cref="TuningNetwork.OreInterval"/> ticks each beam may turn one block into ore:
	///   where     a plain stone block (TileID.Stone) within <see cref="Spread"/> tiles of the beam line, below the world surface and above the underworld,
	///             with no furniture, torch, door, chest ... (any frame-important tile) and no house wall within 2 tiles, so a wall a player built is left alone;
	///   which     only ores of the stage reached or below (<see cref="Allowed"/>), the world's own ore (Tin / Lead ... through WorldGen.SavedOreTiers),
	///             the lower tiers more often;
	///   how many  at most <see cref="TuningTowerTE.DailyOre"/> blocks per tower per game day (the tower with the lower position owns the beam).
	/// shortcut: "natural stone" cannot be told from a stone block the player placed (vanilla keeps no flag), so a block placed far from any building can
	/// turn into ore; the frame-important / house wall test covers the usual cases. Upgrade by recording player-placed tiles when that matters.
	/// </summary>
	public static class OreRegrowth
	{
		public const int Spread = 3;
		private const int Tries = 6;

		private static readonly UnifiedRandom rand = new();
		private static readonly List<int> ores = new();

		/// <summary>Ore tiles open at the current stage, lowest tier first: copper, iron, silver and gold from the first boss on, then cobalt (hard mode), mythril (three mechanical bosses), adamantite (Plantera).</summary>
		public static IReadOnlyList<int> Allowed()
		{
			ores.Clear();
			int stage = ArcaneZones.Stage();
			ores.Add(WorldGen.SavedOreTiers.Copper);
			if (stage >= 1)
				ores.Add(WorldGen.SavedOreTiers.Iron);
			if (stage >= 2) {
				ores.Add(WorldGen.SavedOreTiers.Silver);
				ores.Add(WorldGen.SavedOreTiers.Gold);
			}
			if (stage >= 3)
				ores.Add(WorldGen.SavedOreTiers.Cobalt);
			if (stage >= 4)
				ores.Add(WorldGen.SavedOreTiers.Mythril);
			if (stage >= 5)
				ores.Add(WorldGen.SavedOreTiers.Adamantite);
			return ores;
		}

		internal static bool Enabled(ArcaneServerConfig cfg) => cfg.AllowWorldChanges && cfg.OreRegrowth;

		public static void Step(IReadOnlyList<TowerBeam> beams)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient || !Enabled(ArcaneServerConfig.Instance))
				return;
			foreach (TowerBeam beam in beams) {
				TuningTowerTE owner = beam.A;
				if (owner.OreUsed >= TuningTowerTE.DailyOre)
					continue;
				for (int i = 0; i < Tries; i++) {
					if (!TryConvert(beam))
						continue;
					owner.OreUsed++;
					break;
				}
			}
		}

		private static bool TryConvert(TowerBeam beam)
		{
			Vector2 p = Vector2.Lerp(beam.From, beam.To, rand.NextFloat()) / 16f;
			int x = (int)p.X + rand.Next(-Spread, Spread + 1), y = (int)p.Y + rand.Next(-Spread, Spread + 1);
			if (!WorldGen.InWorld(x, y, 10) || y <= Main.worldSurface + 5 || y >= Main.maxTilesY - 200)
				return false;
			Tile t = Main.tile[x, y];
			if (!t.HasTile || t.TileType != TileID.Stone || t.IsActuated)
				return false;
			if (!LooksNatural(x, y))
				return false;
			IReadOnlyList<int> open = Allowed();
			// Two rolls, the lower wins: the cheap ores are the common ones.
			int ore = open[Math.Min(rand.Next(open.Count), rand.Next(open.Count))];
			t.TileType = (ushort)ore;
			WorldGen.SquareTileFrame(x, y, true);
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendTileSquare(-1, x, y, 1);
			return true;
		}

		/// <summary>No frame-important tile (furniture, torches, chests, doors, platforms' neighbours of a house ...) and no house wall within 2 tiles.</summary>
		private static bool LooksNatural(int x, int y)
		{
			for (int i = x - 2; i <= x + 2; i++) {
				for (int j = y - 2; j <= y + 2; j++) {
					if (!WorldGen.InWorld(i, j, 1))
						return false;
					Tile n = Main.tile[i, j];
					if (n.HasTile && Main.tileFrameImportant[n.TileType])
						return false;
					if (n.WallType != WallID.None && Main.wallHouse[n.WallType])
						return false;
				}
			}
			return true;
		}
	}
}
