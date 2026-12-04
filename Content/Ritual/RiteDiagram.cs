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
		/// <summary>The server picked another recipe than the client that paid (M2-8, review 3.1): refunded.</summary>
		RecipeChanged,
		/// <summary>M3 S3 (design 5.6): this recipe needs an item in <see cref="RiteCoreTE.Work"/> that none is there, or it does not qualify.</summary>
		NoWork,
		/// <summary>M3 S3: the world stage gate for this recipe (a boss down, a tower broken...) is not met yet.</summary>
		StageLocked,
	}

	/// <summary>
	/// Kinds of diagram parts the core scans for. Tiles are mapped to kinds with <see cref="RiteParts.RegisterPart"/>.
	/// M2 values are reserved once here (plan.md 2.2 #16); only add at the end.
	/// </summary>
	public enum RitePartKind : byte
	{
		MirrorPedestal,
		RainBasin,
		Chalk,
		Candle,
		StonePedestal,
		/// <summary>封锁 form (R4: 脉锁链, 安魂钟, 断途石圈).</summary>
		ChainStake,
		/// <summary>锚定 form (R1: 镇渊铁桩).</summary>
		AnchorPile,
		/// <summary>爆发 form (R4: 通用爆发).</summary>
		BurstPedestal,
		/// <summary>C1 purification core.</summary>
		PurifyCore,
		/// <summary>C2 call / calm wind.</summary>
		WindPedestal,
		/// <summary>C2 dawn / dusk.</summary>
		DuskPedestal,
		/// <summary>M3 S3 (design 5.7.3): 七曜阵 shared pedestal (rebinding, and later the opening rites).</summary>
		QiyaoAltar,
		/// <summary>M4 T0 (plan 0-2): 唤引铃座, the pedestal of every Summon-form arcanum (T1 makes the item and tile).</summary>
		SummonBell,
		/// <summary>M4 T0 (plan 0-2): 天穹盘, the base of the sky rites (T2-D).</summary>
		SkyDial,
	}

	/// <summary>
	/// Part registry (plan.md 2.1): which tile counts as which diagram part. Register from ModSystem.OnModLoad:
	///   RiteParts.RegisterPart(ModContent.TileType&lt;AnchorPileTile&gt;, RitePartKind.AnchorPile, topRowOnly: true);
	/// topRowOnly = only the tile with TileFrameY == 0 counts (multi-tile pedestals count once).
	/// </summary>
	public static class RiteParts
	{
		private static readonly List<(Func<int> tile, RitePartKind kind, bool topRowOnly)> registered = new();
		private static Dictionary<int, (RitePartKind kind, bool topRowOnly)> byTile;

		public static void RegisterPart(Func<int> tileType, RitePartKind kind, bool topRowOnly)
		{
			registered.Add((tileType, kind, topRowOnly));
			byTile = null;
		}

		/// <summary>Tile type -> part, built on first use (tile types exist only after load).</summary>
		internal static bool TryGet(int tileType, out (RitePartKind kind, bool topRowOnly) part)
		{
			if (byTile == null) {
				EnsureBuiltIns();
				byTile = new Dictionary<int, (RitePartKind, bool)>();
				foreach (var r in registered)
					byTile[r.tile()] = (r.kind, r.topRowOnly);
			}
			return byTile.TryGetValue(tileType, out part);
		}

		private static bool builtIns;

		private static void EnsureBuiltIns()
		{
			if (builtIns)
				return;
			builtIns = true;
			registered.Insert(0, (ModContent.TileType<MirrorPedestalTile>, RitePartKind.MirrorPedestal, true));
			registered.Insert(1, (ModContent.TileType<RainBasinTile>, RitePartKind.RainBasin, true));
			registered.Insert(2, (ModContent.TileType<ChalkTile>, RitePartKind.Chalk, false));
			registered.Insert(3, (ModContent.TileType<RiteCandleTile>, RitePartKind.Candle, false));
			registered.Insert(4, (ModContent.TileType<StonePedestalTile>, RitePartKind.StonePedestal, true));
			registered.Insert(5, (ModContent.TileType<QiyaoAltarTile>, RitePartKind.QiyaoAltar, true));
		}

		internal static void Unload()
		{
			registered.Clear();
			byTile = null;
			builtIns = false;
		}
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
		/// <summary>The recipe's <see cref="RiteRecipe.CoreOk"/> passed (true when the recipe has none).</summary>
		public bool CoreOk;
		/// <summary>M3 S3: the recipe's <see cref="RiteRecipe.WorkFilter"/> passed (true when the recipe has none).</summary>
		public bool WorkOk;
		/// <summary>M4 T1: the recipe's <see cref="RiteRecipe.Refusal"/> text, null when it has none or nothing is refused.</summary>
		public string Refusal;
		/// <summary>Top tiles of the recipe's pedestals.</summary>
		public List<Point> Pedestals;

		/// <summary>Time, site or core missed: an arcanum then makes a 残印 (base effect only).</summary>
		public bool Residual => !TimeOk || !SiteOk || !CoreOk;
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
					if (RiteParts.TryGet(t.TileType, out var part) && (!part.topRowOnly || t.TileFrameY == 0))
						parts[part.kind].Add(new Point(x, y));
				}
			}
			return parts;
		}

		/// <summary>Top tiles of all pedestals (every part kind some recipe uses as its pedestal), for FX threads.</summary>
		public static void ScanPedestals(int left, int top, List<Point> into)
		{
			var parts = ScanParts(left, top);
			var seen = new HashSet<RitePartKind>();
			foreach (RiteRecipe r in RiteRecipes.All)
				if (seen.Add(r.Part))
					into.AddRange(parts[r.Part]);
		}

		/// <summary>The recipe the diagram asks for: the pedestal type with the most pieces (ties: the first recipe).</summary>
		public static RiteRecipe PickRecipe(Dictionary<RitePartKind, List<Point>> parts) => PickRecipe(parts, null, null);

		/// <summary>
		/// The pedestal type with the most pieces decides. Recipes on that type (and on other types with as many pieces) are
		/// tied, and the tie is narrowed step by step; a step that would leave nothing is skipped (M2-5b).
		/// Order since M3 T0 (round3-plan 0-3, review M3): WorkFilter, then the offerings, then the core, time and site, so a
		/// recipe whose CoreOk is narrower than its neighbours' cannot hide one the player brought offerings for:
		///   0. the work item qualifies (craft rites);
		///   1. the starter carries every offering;
		///   2. CoreOk exists and accepts the core in the core slot;
		///   2b. drop recipes whose CoreOk refuses that core (keeps M1: a recipe without CoreOk, such as Mirror Veil or
		///       Mountain Seal, is not lost to a newer recipe just because its own time is wrong);
		///   3. Time() holds;  4. Site(te) holds;
		///   then the first in registration order. Register a catch-all recipe (the generic domain) last.
		/// </summary>
		public static RiteRecipe PickRecipe(Dictionary<RitePartKind, List<Point>> parts, RiteCoreTE te, Player starter)
		{
			int most = 0;
			foreach (RiteRecipe r in RiteRecipes.All)
				most = Math.Max(most, parts[r.Part].Count);
			if (most == 0)
				return RiteRecipes.All[0]; // no pedestal yet: unchanged from M1
			var tied = new List<RiteRecipe>();
			foreach (RiteRecipe r in RiteRecipes.All)
				if (parts[r.Part].Count == most)
					tied.Add(r);
			return PickAmong(tied, r => r.WorkFilter == null || (te != null && r.WorkFilter(te.Work)), te?.Core ?? default,
				te != null ? r => r.Site == null || r.Site(te) : null,
				starter != null ? r => r.Offerings == null || HasOfferings(starter, r) : null);
		}

		/// <summary>
		/// The narrowing of <see cref="PickRecipe"/> without the world: <paramref name="tied"/> is changed in place and its first
		/// entry is returned. A null predicate skips that step. Kept separate so the selection matrix (docs/dev/m3/t0-base.md,
		/// tools/rite_matrix) can run it on stub recipes outside the game.
		/// </summary>
		public static RiteRecipe PickAmong(List<RiteRecipe> tied, Func<RiteRecipe, bool> workOk, CrystalData core,
			Func<RiteRecipe, bool> siteOk, Func<RiteRecipe, bool> offeringsOk)
		{
			// M3 S3 (design 5.6.6/5.7.3): several recipes can share one pedestal type (七曜台's 8 rebinding tiers).
			// The work item (if any is placed) is the real disambiguator, so it narrows first.
			if (workOk != null)
				Narrow(tied, workOk);
			if (offeringsOk != null)
				Narrow(tied, offeringsOk);
			bool hasCore = !core.IsEmpty;
			Narrow(tied, r => hasCore && r.CoreOk != null && r.CoreOk(core));
			Narrow(tied, r => !hasCore || r.CoreOk == null || r.CoreOk(core));
			Narrow(tied, r => r.Time == null || r.Time());
			if (siteOk != null)
				Narrow(tied, siteOk);
			return tied.Find(r => r.Preferred && !r.Fallback) ?? tied.Find(r => !r.Fallback) ?? tied[0]; // a Fallback recipe only wins when nothing else is left
		}

		/// <summary>Keeps only the recipes that pass, unless none would be left.</summary>
		private static void Narrow(List<RiteRecipe> list, Func<RiteRecipe, bool> keep)
		{
			if (list.Count <= 1)
				return;
			List<RiteRecipe> pass = list.FindAll(r => keep(r));
			if (pass.Count == 0)
				return;
			list.Clear();
			list.AddRange(pass);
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
			RiteRecipe recipe = te.Running ? RiteRecipes.Get(te.Recipe) : PickRecipe(parts, te, starter);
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
			check.Instability = Craft.CoreTraits.InstabilityAfter(Math.Max(0, check.Unmirrored - candlePairs) + dissonanceExtra, te.Core); // 固灵 (T2-E): -1

			check.TimeOk = recipe.Time();
			check.SiteOk = recipe.Site(te);
			check.CoreOk = recipe.CoreOk == null || te.Core.IsEmpty || recipe.CoreOk(te.Core);
			check.WorkOk = recipe.WorkFilter == null || recipe.WorkFilter(te.Work);
			if (recipe.Refusal != null && !te.Core.IsEmpty && (recipe.WorkFilter == null || check.WorkOk))
				check.Refusal = recipe.Refusal(te);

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
			else if (recipe.WorkFilter != null && !check.WorkOk)
				check.Block = RiteBlock.NoWork;
			else if (check.Refusal != null)
				check.Block = RiteBlock.Invalid;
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
				if (Common.BossFight.Counts(n) && n.Distance(center) < BossRange)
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
