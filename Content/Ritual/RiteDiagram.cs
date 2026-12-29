using System;
using System.Collections.Generic;
using System.Linq;
using ArcaneResonance.Common;
using ArcaneResonance.Common.Aura;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Visitors;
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
		VisitorPresent,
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
		CallingLamp,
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
		/// <summary>Null if there is no matching pedestal or a paid recipe no longer matches.</summary>
		public RiteRecipe Recipe;
		internal Dictionary<RitePartKind, List<Point>> Parts;
		internal RiteKind EffectiveKind;
		internal int Choices;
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

		/// <summary>The recipe the diagram asks for, or null before a pedestal has been placed.</summary>
		public static RiteRecipe PickRecipe(Dictionary<RitePartKind, List<Point>> parts) => PickRecipe(parts, null, null);

		/// <summary>
		/// The pedestal type with the most pieces decides. Recipes on that type (and on other types with as many pieces) are
		/// tied, and the tie is narrowed step by step; a step that would leave nothing is skipped (M2-5b).
		/// Order since M3 T0 (round3-plan 0-3, review M3): WorkFilter, then the offerings, then the core, time and site, so a
		/// recipe whose CoreOk is narrower than its neighbours' cannot hide one the player brought offerings for:
		///   0. the work item qualifies (craft rites);
		///   1. the starter carries every offering;
		///   1b. when several remain, prefer ones the starter has researched;
		///   2. CoreOk exists and accepts the core in the core slot;
		///   2b. drop recipes whose CoreOk refuses that core (keeps M1: a recipe without CoreOk, such as Mirror Veil or
		///       Mountain Seal, is not lost to a newer recipe just because its own time is wrong);
		///   3. Time() holds;  4. Site(te) holds;
		///   then the first in registration order. Register a catch-all recipe (the generic domain) last.
		/// </summary>
		public static RiteRecipe PickRecipe(Dictionary<RitePartKind, List<Point>> parts, RiteCoreTE te, Player starter)
		{
			var tied = Candidates(parts, RiteRecipes.All);
			int pairs = te == null ? 0 : Symmetry(parts, te.Position.X).CandlePairs;
			return Recommend(tied, te, starter, starter == null ? null : starter.Arcane().IsUnlocked, pairs);
		}

		internal static List<RiteRecipe> Candidates(Dictionary<RitePartKind, List<Point>> parts, IReadOnlyList<RiteRecipe> recipes)
		{
			int most = 0;
			foreach (RiteRecipe r in recipes)
				most = Math.Max(most, parts[r.Part].Count);
			var tied = new List<RiteRecipe>();
			foreach (RiteRecipe r in recipes)
				if (most > 0 && parts[r.Part].Count == most && !r.VariantOnly)
					tied.Add(r);
			return tied;
		}

		// Never re-rank against a paid inventory, and never resolve an unknown id via Get's fallback.
		internal static RiteRecipe Select(List<RiteRecipe> tied, RiteKind? paidFor, Func<RiteRecipe> recommend) =>
			paidFor.HasValue ? tied.Find(r => r.Kind == paidFor.Value) : recommend();

		private static RiteRecipe Recommend(List<RiteRecipe> tied, RiteCoreTE te, Player starter, Func<string, bool> unlocked, int candlePairs)
		{
			if (tied.Count == 0)
				return null; // no pedestal yet, so there is no quote to show
			// A held lamp offering names the guest even if another guest is easier to call here.
			// Choose still applies a deliberate Ctrl selection, and Select keeps an already paid rite.
			if (starter != null && CallingRites.Offering(HeldItems.Real(starter)) is RiteKind guest &&
				tied.Find(r => r.Kind == guest) is RiteRecipe named && HasOfferings(starter, named))
				return named;
			return PickAmong(tied, r => r.WorkFilter == null || (te != null && r.WorkFilter(te.Work)), te?.Core ?? default,
				te != null ? r => r.SiteReady(te, candlePairs) : null,
				starter != null ? r => HasOfferings(starter, r) : null, unlocked);
		}

		internal static RiteRecipe Choose(List<RiteRecipe> choices, RiteRecipe recommended, RiteKind? selected, bool cycle)
		{
			int i = choices.FindIndex(r => r.Kind == selected);
			if (!cycle || choices.Count == 0)
				return i < 0 ? recommended : choices[i];
			if (i < 0)
				i = choices.IndexOf(recommended);
			return choices[(i + 1) % choices.Count];
		}

		/// <summary>
		/// The narrowing of <see cref="PickRecipe"/> without the world: <paramref name="tied"/> is changed in place and its first
		/// entry is returned. A null predicate skips that step. Kept separate so the selection matrix (docs/dev/m3/t0-base.md,
		/// tools/rite_matrix) can run it on stub recipes outside the game.
		/// </summary>
		public static RiteRecipe PickAmong(List<RiteRecipe> tied, Func<RiteRecipe, bool> workOk, CrystalData core,
			Func<RiteRecipe, bool> siteOk, Func<RiteRecipe, bool> offeringsOk) =>
			PickAmong(tied, workOk, core, siteOk, offeringsOk, null);

		private static RiteRecipe PickAmong(List<RiteRecipe> tied, Func<RiteRecipe, bool> workOk, CrystalData core,
			Func<RiteRecipe, bool> siteOk, Func<RiteRecipe, bool> offeringsOk, Func<string, bool> unlocked)
		{
			// M3 S3 (design 5.6.6/5.7.3): several recipes can share one pedestal type (七曜台's 8 rebinding tiers).
			// The work item (if any is placed) is the real disambiguator, so it narrows first.
			if (workOk != null)
				Narrow(tied, workOk);
			bool packed = offeringsOk != null && Narrow(tied, offeringsOk);
			// An incomplete set should lead to a useful shopping list, not a locked late-game recipe
			// that accepts the same crystal. A uniquely prepared recipe still gets its own lock message.
			if (unlocked != null)
				Narrow(tied, r => r.KnownBy(unlocked));
			bool hasCore = !core.IsEmpty;
			// With both sets packed, an empty circle suggests the batch. Inserting a crystal
			// suggests the infused spell. Ctrl can still pick either, including a tinted batch.
			if (!hasCore)
				Narrow(tied, r => r.Standalone);
			else if (!Narrow(tied, r => r.CoreOk != null && r.CoreOk(core))) {
				Narrow(tied, r => r.CoreOk == null);
				if (!packed)
					Narrow(tied, r => r.Standalone);
			}
			Narrow(tied, r => r.Time == null || r.Time());
			if (siteOk != null)
				Narrow(tied, siteOk);
			// With two equally suitable recipes, use a stable id, independent of mod load order.
			return tied.MinBy(r => (r.Fallback, !r.Preferred, r.Kind));
		}

		private static bool Narrow(List<RiteRecipe> list, Func<RiteRecipe, bool> keep)
		{
			if (list.Count <= 1)
				return false;
			var pass = list.FindAll(r => keep(r));
			if (pass.Count == 0)
				return false;
			list.Clear();
			list.AddRange(pass);
			return true;
		}

		/// <summary>Checks everything except the offerings (the server cannot see inventories).</summary>
		public static RiteCheck Evaluate(RiteCoreTE te, Player starter) => Evaluate(te, starter, null, null, false);

		internal static RiteCheck Evaluate(RiteCoreTE te, Player starter, RiteKind? paidFor, RiteKind? selected = null, bool cycle = false)
		{
			if (te == null)
				return new RiteCheck { Block = RiteBlock.Invalid, Recipe = RiteRecipes.Get(RiteKind.MirrorVeil), Pedestals = new List<Point>() };
			return CheckParts(te, starter, ScanParts(te.Position.X, te.Position.Y), starter.Arcane().IsUnlocked,
				BossOrEventNear(te.Center), paidFor, selected, cycle);
		}

		// Use the very same candle pairs for site selection, the confirmed quote and instability.
		internal static (int Unmirrored, int CandlePairs) Symmetry(Dictionary<RitePartKind, List<Point>> parts, int left)
		{
			int unmirrored = 0, candlePairs = 0;
			foreach ((RitePartKind kind, List<Point> list) in parts) {
				var set = new HashSet<Point>(list);
				foreach (Point p in list) {
					if (!set.Contains(new Point(2 * left + 1 - p.X, p.Y)))
						unmirrored++;
					else if (kind == RitePartKind.Candle && p.X <= left)
						candlePairs++;
				}
			}
			return (unmirrored, candlePairs);
		}

		/// <summary>Shared preview and start validation using one scan and the starter's research.</summary>
		internal static RiteCheck CheckParts(RiteCoreTE te, Player starter, Dictionary<RitePartKind, List<Point>> parts,
			Func<string, bool> unlocked, bool threatened, RiteKind? paidFor = null, RiteKind? selected = null, bool cycle = false)
		{
			int left = te.Position.X, top = te.Position.Y;
			var (unmirrored, candlePairs) = Symmetry(parts, left);
			var check = new RiteCheck { Parts = parts, Pedestals = new List<Point>(), Unmirrored = unmirrored };
			RiteRecipe recipe;
			if (te.Running)
				recipe = RiteRecipes.Get(te.Recipe);
			else {
				var tied = Candidates(parts, RiteRecipes.All);
				int available = 0;
				recipe = Select(tied, paidFor, () => {
					var choices = tied.FindAll(r => (r.WorkFilter == null || r.WorkFilter(te.Work)) && HasOfferings(starter, r));
					available = choices.Count;
					return Choose(choices, Recommend(tied, te, starter, unlocked, candlePairs), selected, cycle);
				});
				check.Choices = available;
				if (recipe == null) {
					check.Block = paidFor.HasValue ? RiteBlock.RecipeChanged
						: te.PendingRefund ? RiteBlock.Running : RiteBlock.NeedPedestals;
					return check;
				}
			}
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

			Point cell = AuraGrid.CellOfTile(left, top);
			int dissonanceExtra = AuraSystem.GetDissonance(cell.X, cell.Y) >= AuraSystem.HighDissonance ? 1 : 0;
			check.Instability = Craft.CoreTraits.InstabilityAfter(Math.Max(0, check.Unmirrored - candlePairs) + dissonanceExtra, te.Core); // 固灵 (T2-E): -1

			check.TimeOk = recipe.Time();
			check.SiteOk = recipe.SiteReady(te, candlePairs);
			check.EffectiveKind = te.Running ? te.Recipe : recipe.Variant?.Invoke(te) ?? recipe.Kind;
			check.CoreOk = recipe.CoreOk == null || te.Core.IsEmpty || recipe.CoreOk(te.Core);
			check.WorkOk = recipe.WorkFilter == null || recipe.WorkFilter(te.Work);
			if (recipe.Refusal != null && !te.Core.IsEmpty && (recipe.WorkFilter == null || check.WorkOk))
				check.Refusal = recipe.Refusal(te);

			if (te.Running || te.PendingRefund)
				check.Block = RiteBlock.Running;
			else if (!recipe.KnownBy(unlocked))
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
			else if (threatened)
				check.Block = RiteBlock.BossNearby;
			else if (!recipe.ResidualAllowed && check.Residual)
				check.Block = RiteBlock.WrongConditions;
			else {
				var effective = check.EffectiveKind == recipe.Kind ? recipe : RiteRecipes.Get(check.EffectiveKind);
				check.Block = effective.ExtraBlock?.Invoke(starter.whoAmI) ?? RiteBlock.None;
			}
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

		public static bool HasOfferings(Player p, RiteRecipe recipe) => new RiteBill(recipe.Offerings()).CanPay(p);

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
