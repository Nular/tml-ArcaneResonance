using System;
using System.Linq;
using ArcaneResonance.Common.Aspects;
using Terraria.ID;

namespace ArcaneResonance.Content.Research
{
	/// <summary>Prices and scan suggestions for the research table. Reading a hint never spends points or records a scan.</summary>
	internal static class ResearchAdvice
	{
		// Common targets only. Don't give away late biomes, enemies or research discoveries.
		private static readonly int[] Tiles = {
			TileID.Torches, TileID.Stone, TileID.Trees, TileID.Sand, TileID.Grass, TileID.Dirt,
			TileID.Glass, TileID.Campfire, TileID.Furnaces, TileID.Anvils, TileID.Pots, TileID.Cobweb,
		};

		// Return the pieces before paying. The same point can cover both, so take the larger
		// requirement per aspect. An assisted completion ignores the board altogether.
		internal static AspectList Missing(AspectList cost, AspectList held, AspectList pieces = null)
		{
			var missing = new AspectList();
			foreach ((int aspect, int amount) in cost.Entries)
				if (held[aspect] < amount)
					missing.Add(aspect, amount - held[aspect]);
			if (pieces != null) {
				foreach ((int aspect, int amount) in pieces.Entries)
					if (amount > held[aspect] && amount > cost[aspect])
						missing.Set(aspect, amount - held[aspect]);
			}
			return missing;
		}

		// Rank the next scan by how much of this specific bill it covers. The first target wins ties.
		internal static (string key, (int aspect, int amount)[] gains) Suggest(ResearchPlayer player, AspectList missing)
		{
			string best = null;
			int score = 0, scans = 0;
			(int aspect, int amount)[] points = null;
			void Consider(string key, (int aspect, int amount)[] source)
			{
				int before = player.TimesForKey(key);
				int useful = 0;
				foreach ((int aspect, int amount) in source)
					useful += Math.Min(missing[aspect], ResearchData.ScanGain(amount, before));
				if (useful <= score)
					return;
				(best, score, scans, points) = (key, useful, before, source);
			}

			foreach (int type in Tiles)
				Consider(ScanTargets.TileKey(type), ResearchData.Tiles[type]);
			Consider("Liquid/" + ResearchData.LiquidNames[LiquidID.Water], ResearchData.Liquids[LiquidID.Water]);
			string sky = ScanTargets.SkyState();
			foreach (var entry in ResearchData.Sky)
				if (entry.name == sky)
					Consider("Sky/" + sky, entry.points);

			return best == null ? default : (best, points.Select(p => (p.aspect, ResearchData.ScanGain(p.amount, scans))).ToArray());
		}

		internal static string Amounts(AspectList points) =>
			string.Join("  ", points.Entries.Select(p => $"{AspectRegistry.Get(p.Key).DisplayName.Value} {p.Value}"));

		internal static string Hint(ResearchPlayer player, AspectList missing)
		{
			string text = ResearchText.Format("Table.Missing", Amounts(missing));
			var (key, gains) = Suggest(player, missing);
			return key == null ? text : text + "\n" + ResearchText.Format("Table.TryScan", ScanTargets.DisplayName(key), ScanTargets.PointsText(gains));
		}
	}
}
