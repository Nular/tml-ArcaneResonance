using System;
using ArcaneResonance.Common.Aspects;
using Terraria;
using Terraria.ID;
using Terraria.Utilities;

namespace ArcaneResonance.Common.Aura
{
	/// <summary>
	/// Fills a fresh aura grid from the world's tiles: used for new worlds and for worlds made before the mod
	/// (chosen-design 10.3). Server / single player only, once per world.
	/// shortcut: samples every 4th tile and uses a few fixed rules; real nodes and ley lines come with group C.
	///   aura  = 150 + 80 underground + 150 in the underworld + up to 300 from lava + noise
	///   tendency = the most common of lava (Fire), water (Water), honey/plants (Life), stone (Earth), sky (Air)
	/// </summary>
	public static class AuraSeeder
	{
		private const int Step = 4;

		public static void Seed(AuraGrid grid)
		{
			var rand = new UnifiedRandom(Main.ActiveWorldFileData?.Seed ?? 0);
			Span<int> votes = stackalloc int[AspectRegistry.BaseCount];
			for (int cy = 0; cy < grid.Height; cy++) {
				for (int cx = 0; cx < grid.Width; cx++) {
					votes.Clear();
					int lava = 0, samples = 0;
					int x0 = cx * AuraGrid.CellSize, y0 = cy * AuraGrid.CellSize;
					for (int y = y0; y < y0 + AuraGrid.CellSize && y < Main.maxTilesY; y += Step) {
						for (int x = x0; x < x0 + AuraGrid.CellSize && x < Main.maxTilesX; x += Step) {
							samples++;
							Tile t = Main.tile[x, y];
							if (t.LiquidAmount > 0) {
								if (t.LiquidType == LiquidID.Lava) {
									lava++;
									votes[AspectRegistry.Fire] += 3;
								}
								else if (t.LiquidType == LiquidID.Honey)
									votes[AspectRegistry.Life] += 2;
								else
									votes[AspectRegistry.Water] += 2;
							}
							if (!t.HasTile)
								continue;
							ushort type = t.TileType;
							if (TileID.Sets.Conversion.Grass[type] || type == TileID.LeafBlock || type == TileID.JungleGrass || type == TileID.LivingWood)
								votes[AspectRegistry.Life]++;
							else if (type == TileID.Cloud || type == TileID.RainCloud || type == TileID.Sunplate)
								votes[AspectRegistry.Air] += 2;
							else if (Main.tileSolid[type])
								votes[AspectRegistry.Earth]++;
						}
					}

					int best = AspectRegistry.None, bestVotes = 4; // need a few votes, else no tendency
					for (int a = 0; a < votes.Length; a++) {
						if (votes[a] > bestVotes) {
							best = a;
							bestVotes = votes[a];
						}
					}

					int midY = y0 + AuraGrid.CellSize / 2;
					int aura = 150;
					if (midY > Main.worldSurface)
						aura += 80;
					if (midY > Main.maxTilesY - 200)
						aura += 150;
					if (samples > 0)
						aura += Math.Min(300, lava * 1500 / samples); // 20% lava samples = +300
					aura += rand.Next(-40, 41);

					int idx = grid.Index(cx, cy);
					grid.Aura[idx] = (ushort)Math.Clamp(aura, 0, AuraGrid.MaxValue);
					grid.Base[idx] = grid.Aura[idx];
					grid.Dissonance[idx] = 0;
					grid.Tendency[idx] = (byte)best;
				}
			}
		}
	}
}
