using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Aura;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Content.Alchemy;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual
{
	/// <summary>Why a rite cannot start. Values are sent over the network; append only.</summary>
	public enum RiteBlock : byte
	{
		None,
		NotResearched,
		NoCore,
		NeedPedestals,
		BossNearby,
		Running,
		NoOfferings,
		Invalid,
		NoChalk,
		WrongConditions,
		Cooldown,
		Disabled,
		HostOnly,
	}

	/// <summary>Kinds of diagram parts the core scans for.</summary>
	public enum RitePartKind : byte
	{
		MirrorPedestal,
		RainBasin,
		Chalk,
		Candle,
		StonePedestal,
	}

	/// <summary>Result of checking a rite core against its diagram and conditions.</summary>
	public struct RiteCheck
	{
		public RiteBlock Block;
		public RiteRecipe Recipe;
		/// <summary>Pedestals of the recipe's type on each side.</summary>
		public int LeftPedestals, RightPedestals;
		public int Chalk, Candles;
		/// <summary>Parts (any kind) without a same-kind mirror partner.</summary>
		public int Unmirrored;
		/// <summary>Unmirrored - mirrored candle pairs + 1 in a high-dissonance cell, at least 0 (chosen-design 4.3).</summary>
		public int Instability;
		public bool TimeOk, SiteOk;
		/// <summary>Top tiles of the recipe's pedestals.</summary>
		public List<Point> Pedestals;

		/// <summary>Time or site missed: an arcanum then makes a 残印 (base effect only).</summary>
		public bool Residual => !TimeOk || !SiteOk;
	}

	/// <summary>
	/// Diagram scan and the shared checks for every rite recipe (<see cref="RiteRecipes"/>).
	/// Box: 12 tiles left and right of the 2x2 core, 3 rows above and below its top row.
	/// Mirror rule (2D left-right symmetry, chosen-design 4.3): with L = the core's left column, a part at column L-d
	/// mirrors one of the same kind at L+1+d on the same row. Each part without its partner adds 1 instability;
	/// each mirrored candle pair removes 1.
	/// </summary>
	public static class RiteDiagram
	{
		public const int SearchHalfWidth = 12;
		public const int SearchRows = 3;
		public const int BossRange = 50 * 16;
		public const int StayRange = 30 * 16;

		/// <summary>Scans the box once. parts[kind] = list of top tiles.</summary>
		public static Dictionary<RitePartKind, List<Point>> ScanParts(int left, int top)
		{
			int mirror = ModContent.TileType<MirrorPedestalTile>();
			int basin = ModContent.TileType<RainBasinTile>();
			int chalk = ModContent.TileType<ChalkTile>();
			int candle = ModContent.TileType<RiteCandleTile>();
			int stone = ModContent.TileType<StonePedestalTile>();
			var parts = new Dictionary<RitePartKind, List<Point>>();
			foreach (RitePartKind k in Enum.GetValues<RitePartKind>())
				parts[k] = new List<Point>();
			for (int x = left - SearchHalfWidth; x <= left + 1 + SearchHalfWidth; x++) {
				for (int y = top - SearchRows; y <= top + SearchRows; y++) {
					if (!WorldGen.InWorld(x, y))
						continue;
					Tile t = Main.tile[x, y];
					if (!t.HasTile)
						continue;
					int type = t.TileType;
					if (type == mirror && t.TileFrameY == 0)
						parts[RitePartKind.MirrorPedestal].Add(new Point(x, y));
					else if (type == basin && t.TileFrameY == 0)
						parts[RitePartKind.RainBasin].Add(new Point(x, y));
					else if (type == chalk)
						parts[RitePartKind.Chalk].Add(new Point(x, y));
					else if (type == candle)
						parts[RitePartKind.Candle].Add(new Point(x, y));
					else if (type == stone && t.TileFrameY == 0)
						parts[RitePartKind.StonePedestal].Add(new Point(x, y));
				}
			}
			return parts;
		}

		/// <summary>Top tiles of all pedestals (any type), for FX threads.</summary>
		public static void ScanPedestals(int left, int top, List<Point> into)
		{
			var parts = ScanParts(left, top);
			into.AddRange(parts[RitePartKind.MirrorPedestal]);
			into.AddRange(parts[RitePartKind.RainBasin]);
			into.AddRange(parts[RitePartKind.StonePedestal]);
		}

		/// <summary>The recipe the diagram asks for: the pedestal type with the most pieces (ties: the first recipe).</summary>
		public static RiteRecipe PickRecipe(Dictionary<RitePartKind, List<Point>> parts)
		{
			RiteRecipe best = RiteRecipes.All[0];
			foreach (RiteRecipe r in RiteRecipes.All)
				if (parts[r.Part].Count > parts[best.Part].Count)
					best = r;
			return best;
		}

		/// <summary>Checks everything except the offerings (the server cannot see inventories).</summary>
		public static RiteCheck Evaluate(RiteCoreTE te, Player starter)
		{
			var check = new RiteCheck { Pedestals = new List<Point>() };
			if (te == null) {
				check.Block = RiteBlock.Invalid;
				check.Recipe = RiteRecipes.Get(RiteKind.MirrorVeil);
				return check;
			}
			int left = te.Position.X, top = te.Position.Y;
			var parts = ScanParts(left, top);
			RiteRecipe recipe = te.Running ? RiteRecipes.Get(te.Recipe) : PickRecipe(parts);
			check.Recipe = recipe;
			check.Pedestals.AddRange(parts[recipe.Part]);
			foreach (Point p in check.Pedestals) {
				if (p.X <= left)
					check.LeftPedestals++;
				else
					check.RightPedestals++;
			}
			check.Chalk = parts[RitePartKind.Chalk].Count;
			check.Candles = parts[RitePartKind.Candle].Count;

			int candlePairs = 0;
			foreach ((RitePartKind kind, List<Point> list) in parts) {
				var set = new HashSet<Point>(list);
				foreach (Point p in list) {
					if (!set.Contains(new Point(2 * left + 1 - p.X, p.Y)))
						check.Unmirrored++;
					else if (kind == RitePartKind.Candle && p.X <= left)
						candlePairs++;
				}
			}
			Point cell = AuraGrid.CellOfTile(left, top);
			int dissonanceExtra = AuraSystem.GetDissonance(cell.X, cell.Y) >= AuraSystem.HighDissonance ? 1 : 0;
			check.Instability = Math.Max(0, check.Unmirrored - candlePairs) + dissonanceExtra;

			check.TimeOk = recipe.Time();
			check.SiteOk = recipe.Site(te);

			ArcanePlayer ap = starter.Arcane();
			bool researched = true;
			foreach (string id in recipe.Research)
				researched &= ap.IsUnlocked(id);

			if (te.Running)
				check.Block = RiteBlock.Running;
			else if (!researched)
				check.Block = RiteBlock.NotResearched;
			else if (recipe.NeedsCore && te.Core.IsEmpty)
				check.Block = RiteBlock.NoCore;
			else if (check.LeftPedestals < recipe.MinPerSide || check.RightPedestals < recipe.MinPerSide)
				check.Block = RiteBlock.NeedPedestals;
			else if (check.Chalk < recipe.MinChalk)
				check.Block = RiteBlock.NoChalk;
			else if (BossOrEventNear(te.Center))
				check.Block = RiteBlock.BossNearby;
			else if (!recipe.ResidualAllowed && check.Residual)
				check.Block = RiteBlock.WrongConditions;
			else if (recipe.ExtraBlock != null)
				check.Block = recipe.ExtraBlock(starter.whoAmI);
			return check;
		}

		public static bool BossOrEventNear(Vector2 center)
		{
			if (Main.invasionType > 0)
				return true;
			foreach (NPC n in Main.ActiveNPCs)
				if (n.boss && n.Distance(center) < BossRange)
					return true;
			return false;
		}

		public static bool HasOfferings(Player p, RiteRecipe recipe)
		{
			foreach ((int type, int stack) in recipe.Offerings())
				if (p.CountItem(type, stack) < stack)
					return false;
			return true;
		}

		public static void ConsumeOfferings(Player p, RiteRecipe recipe)
		{
			foreach ((int type, int stack) in recipe.Offerings())
				for (int n = 0; n < stack; n++)
					p.ConsumeItem(type);
		}

		/// <summary>Server / single player: gives offerings back. fraction 1 = all, 0.5 = half (rounded down).</summary>
		public static void Refund(Player p, RiteRecipe recipe, float fraction)
		{
			foreach ((int type, int stack) in recipe.Offerings()) {
				int n = (int)(stack * fraction);
				if (n > 0)
					p.QuickSpawnItem(p.GetSource_Misc("ArcaneRiteRefund"), type, n);
			}
		}

		/// <summary>Server / single player: gives a crystal back to a player.</summary>
		public static void GiveCrystal(Player p, CrystalData data)
		{
			if (data.IsEmpty)
				return;
			var item = new Item(ModContent.ItemType<ArcaneCrystal>());
			((ArcaneCrystal)item.ModItem).SetData(data);
			p.QuickSpawnItem(p.GetSource_Misc("ArcaneRiteCore"), item);
		}
	}
}
