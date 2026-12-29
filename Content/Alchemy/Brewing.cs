using System;
using System.Collections.Generic;
using System.Linq;
using ArcaneResonance.Common;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Content.Alchemy.Cauldron;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using A = ArcaneResonance.Common.Aspects.AspectRegistry;

namespace ArcaneResonance.Content.Alchemy
{
	internal static class StillText
	{
		internal static string Get(string key, params object[] args) =>
			Language.GetTextValue("Mods.ArcaneResonance.Still." + key, args);
	}

	internal enum FormulaKind : byte { Draught, Elixir, Fusion, Metal }

	/// <summary>The selected result and, for the celestial draught, the selected way of making it.
	/// The UI and the authority ask the same tables. No costs, rewards or yields arrive from a client.</summary>
	internal readonly record struct Formula(FormulaKind Kind, int Key, int Variant = 0)
	{
		internal bool IsMetal => Kind == FormulaKind.Metal;
		internal bool IsFusion => Kind == FormulaKind.Fusion;
		internal bool IsBottle => Kind is FormulaKind.Draught or FormulaKind.Elixir;
		internal int Routes => Kind == FormulaKind.Elixir ? CauldronRecipes.All[Key].Routes : 1;

		internal bool Allowed(CrucibleTE pot, Player p)
		{
			if (Variant != 0 && Kind != FormulaKind.Elixir) return false;
			return Kind switch {
				FormulaKind.Draught => (uint)Key < CrucibleRecipes.All.Length && CrucibleRecipes.All[Key].Fits(pot.MaxAspects),
				FormulaKind.Elixir => pot is PhilosopherCauldronTE && (uint)Key < CauldronRecipes.All.Length &&
					(uint)Variant < Routes && p.Arcane().IsUnlocked(CauldronRecipes.All[Key].Research),
				FormulaKind.Fusion => pot.Fuses && (uint)Key < A.Count &&
					AspectTree.RecipeOf(A.Get(Key).Name) is { } pair && AspectTree.IsLayerOpen(pair.Layer),
				FormulaKind.Metal => pot.Brass ? TransmuteTable.TryGet(Key, out _) : pot is PhilosopherCauldronTE &&
					p.Arcane().IsUnlocked(CauldronResearch.Transmute) && CauldronLadder.TryNext(Key, out _),
				_ => false,
			};
		}

		internal static IEnumerable<Formula> Recipes(CrucibleTE pot, Player player)
		{
			for (int i = 0; i < CrucibleRecipes.All.Length; i++)
				if (CrucibleRecipes.All[i].Fits(pot.MaxAspects))
					yield return new Formula(FormulaKind.Draught, i);
			if (pot is PhilosopherCauldronTE) {
				for (int i = 0; i < CauldronRecipes.All.Length; i++) {
					var f = new Formula(FormulaKind.Elixir, i);
					if (f.Allowed(pot, player))
						yield return f.BestRoute(pot);
				}
			}
		}

		internal Formula BestRoute(CrucibleTE pot)
		{
			if (Routes == 1) return this;
			Formula best = this;
			int least = int.MaxValue;
			for (int i = 0; i < Routes; i++) {
				var f = this with { Variant = i };
				var needs = f.Needs(pot);
				// Recommend what this world can currently supply. Imported stock in the pot
				// still works, and the player can always select a different route by hand.
				bool available = true;
				int missing = 0;
				foreach (var (id, need) in needs.Entries) {
					int shortfall = need - pot.Contents[id];
					if (shortfall <= 0) continue;
					if (AspectTree.RecipeOf(A.Get(id).Name) is { } source && !AspectTree.IsLayerOpen(source.Layer)) {
						available = false;
						break;
					}
					missing += shortfall;
				}
				if (!available) continue;
				if (missing < least) {
					least = missing;
					best = f;
				}
			}
			return best;
		}

		internal AspectList Needs(CrucibleTE pot)
		{
			var list = new AspectList();
			switch (Kind) {
				case FormulaKind.Draught:
					var brew = CrucibleRecipes.All[Key];
					list.Add(brew.AspectA, brew.NeedA).Add(brew.AspectB, brew.NeedB);
					if (brew.NeedC > 0) list.Add(brew.AspectC, brew.NeedC);
					break;
				case FormulaKind.Elixir:
					foreach (var (id, n) in CauldronRecipes.All[Key].Ingredients(Variant))
						list.Add(id, n);
					break;
				case FormulaKind.Fusion:
					var pair = AspectTree.RecipeOf(A.Get(Key).Name);
					list.Add(pair.ParentA, 2).Add(pair.ParentB, 2);
					break;
				case FormulaKind.Metal:
					list.Add(A.Order, pot.Brass ? CrucibleNet.TransmuteOrder : CauldronLadder.OrderNeed);
					break;
			}
			return list;
		}

		internal (int Type, int Count) Product(CrucibleTE pot)
		{
			if (IsFusion) return (0, 3);
			if (Kind == FormulaKind.Draught) return (CrucibleRecipes.All[Key].Result(), 1);
			if (Kind == FormulaKind.Elixir) return (CauldronRecipes.All[Key].Result(), 1);
			if (pot.Brass) {
				TransmuteTable.TryGet(Key, out int result);
				return (result, 1);
			}
			CauldronLadder.TryNext(Key, out int next);
			return (next, CauldronLadder.Out);
		}

		internal (int Type, int Count) Cost(CrucibleTE pot) =>
			IsFusion ? (0, 0) : IsMetal ? (Key, pot.Brass ? CrucibleNet.TransmuteCount : CauldronLadder.In) : (ItemID.Bottle, 1);

		internal int Batches(CrucibleTE pot) => !pot.Water || !IsBottle ? 0 :
			Needs(pot).Entries.Min(e => pot.Contents[e.Key] / e.Value);

		internal bool Ready(CrucibleTE pot)
		{
			if (!pot.Water) return false;
			if (IsFusion) return pot.CanFuse(Key);
			return Needs(pot).Entries.All(e => pot.Contents[e.Key] >= e.Value);
		}

		internal string Label(CrucibleTE pot) => IsFusion ? A.Get(Key).DisplayName.Value : Lang.GetItemNameValue(Product(pot).Type);

		internal void Spend(CrucibleTE pot, int times = 1)
		{
			foreach (var e in Needs(pot).Entries)
				pot.Contents.TrySpend(e.Key, e.Value * times);
			if (IsFusion)
				pot.Contents.Add(Key, Product(pot).Count);
		}
	}

	internal enum StillOp : byte { Fill, Add, Make, Store, Take, Stash, Supply, Empty, SupplyOne, StashAll }

	internal readonly record struct StillOrder(StillOp Op, int Id = 0, int Units = 1, Formula Recipe = default)
	{
		internal bool UsesRecipe => Op is StillOp.Make or StillOp.Supply or StillOp.SupplyOne or StillOp.Stash;
		internal bool Transfers => Op is StillOp.Store or StillOp.Take or StillOp.Stash or StillOp.Supply or StillOp.SupplyOne or StillOp.StashAll;
		internal int Mana(CrucibleTE pot) => Op == StillOp.Make && pot.Brass ? CrucibleNet.BrassMana * Units : 0;
		internal (int Type, int Count) Cost(CrucibleTE pot) => Op switch {
			StillOp.Fill => (Id, 1),
			StillOp.Add => (Id, Units),
			StillOp.Make => Recipe.IsBottle ? (ItemID.Bottle, Units) : Recipe.Cost(pot),
			_ => (0, 0),
		};

		internal static AspectList Ingredient(int type, int count)
		{
			if (type <= 0 || type >= ItemLoader.ItemCount || count <= 0 || count > 100)
				return null;
			var unit = AspectSystem.GetItemAspects(type);
			if (unit == null || unit.Count == 0) return null;
			if (count == 1) return unit;
			var add = new AspectList();
			foreach (var (a, n) in unit.Entries)
				add.Add(a, n * count);
			return add;
		}

		internal string Problem(CrucibleTE pot, Player p)
		{
			if (UsesRecipe && !Recipe.Allowed(pot, p)) return "Unavailable";
			if (Op == StillOp.Fill)
				return pot.Water || Id is not (ItemID.WaterBucket or ItemID.BottledWater) ? "FullWater" : null;
			if (!pot.Water) return "Dry";
			switch (Op) {
				case StillOp.Add:
					return pot.CheckIngredient(Ingredient(Id, Units)) switch {
						IngredientResult.Added => null,
						IngredientResult.Full => "Full",
						IngredientResult.TooManyKinds => "Kinds",
						_ => "NoEssence",
					};
				case StillOp.Make:
					if (Units < 1 || Units > 1 && (!Recipe.IsBottle || Units > Recipe.Batches(pot))) return "NotReady";
					return Recipe.Ready(pot) ? null : "NotReady";
				case StillOp.Take:
				case StillOp.Store:
					return (uint)Id >= A.Count || Units < 1 ? "Unavailable" : null;
				case StillOp.Empty:
					return Id == pot.Revision ? null : "NewMixture";
				case StillOp.SupplyOne:
				case StillOp.Supply:
				case StillOp.StashAll:
				case StillOp.Stash:
					return null;
				default:
					return "Unavailable";
			}
		}

		// Transfer only what still exists when this player's turn arrives. Never turn a full
		// shelf into a spill, or take an extra point when two players request the last one.
		internal int Move(CrucibleTE pot, IReadOnlyList<AspectJarTE> shelf)
		{
			if (!Transfers || !pot.Water) return 0;
			if (Op == StillOp.Store || Op == StillOp.Take)
				return Transfer(pot, shelf, Id, Units, Op == StillOp.Store);
			var need = Op == StillOp.StashAll ? new AspectList() : Recipe.Needs(pot);
			if (Op == StillOp.SupplyOne)
				return Transfer(pot, shelf, Id, need[Id] - pot.Contents[Id], false);
			int moved = 0;
			if (Op is StillOp.Stash or StillOp.StashAll) {
				foreach (var e in pot.Contents.Entries.OrderBy(e => e.Key).ToArray())
					moved += Transfer(pot, shelf, e.Key, e.Value - need[e.Key], true);
			}
			else {
				foreach (var e in need.Entries)
					moved += Transfer(pot, shelf, e.Key, e.Value - pot.Contents[e.Key], false);
			}
			return moved;
		}

		private static int Transfer(CrucibleTE pot, IReadOnlyList<AspectJarTE> shelf, int id, int wanted, bool store)
		{
			if (wanted <= 0 || (uint)id >= A.Count) return 0;
			if (!store && pot.Contents[id] == 0 && pot.Contents.Count >= pot.MaxAspects) return 0;
			int left = Math.Min(wanted, store ? pot.Contents[id] : pot.Capacity - pot.Total);
			int before = left;
			// Top up jars of this colour before claiming an empty one.
			for (int pass = 0; pass <= (store ? 1 : 0) && left > 0; pass++) {
				foreach (var jar in shelf) {
					var f = jar.Fill;
					if ((f.Amount == 0) != (pass == 1) || f.Amount > 0 && f.Aspect != id)
						continue;
					int n = Math.Min(left, store ? f.Room(id) : f.Amount);
					if (n <= 0) continue;
					int delta = store ? n : -n;
					jar.Fill = f.Amount + delta == 0 ? default : new JarFill(id, f.Amount + delta);
					pot.Contents.Add(id, -delta);
					jar.Sync();
					left -= n;
					if (left == 0) break;
				}
			}
			return before - left;
		}
	}
}
