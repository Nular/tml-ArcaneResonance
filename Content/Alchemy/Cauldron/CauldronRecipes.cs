using System;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Potions2;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Alchemy.Cauldron
{
	/// <summary>
	/// 点金 (m4-systems 6.2): 10 bars of one metal + 5 points of 律 in the pot -> 9 bars of the next metal of the seven-metal order
	/// (铅 -> 锡 -> 铁 -> 铜 -> 银 -> 金; 汞 and the fifth element do not take part). The output is always the named bar, so a world without
	/// tin still makes tin, and a platinum world still makes gold. Every step keeps 90% and adds 20 dissonance to the cell.
	/// shortcut: tungsten bars count as the silver rung (the same tier in the brass crucible's pairs); platinum and gold bars are the top and go no higher;
	/// other mods' bars are not on the ladder.
	/// </summary>
	public static class CauldronLadder
	{
		public const int In = 10, Out = 9, OrderNeed = 5, Pollute = 20;

		/// <summary>The rungs in order. Index is the rung; the bar of that rung is the output of the rung below it.</summary>
		internal static readonly int[] Inputs = { ItemID.LeadBar, ItemID.TinBar, ItemID.IronBar, ItemID.CopperBar, ItemID.SilverBar, ItemID.TungstenBar };
		private static readonly int[] rungs = { ItemID.LeadBar, ItemID.TinBar, ItemID.IronBar, ItemID.CopperBar, ItemID.SilverBar, ItemID.GoldBar };

		/// <summary>The bar that 10 of <paramref name="type"/> turn into, or false when it is not on the ladder or already the top.</summary>
		public static bool TryNext(int type, out int next)
		{
			next = 0;
			int rung = Array.IndexOf(rungs, type == ItemID.TungstenBar ? ItemID.SilverBar : type);
			if (rung < 0 || rung >= rungs.Length - 1)
				return false;
			next = rungs[rung + 1];
			return true;
		}
	}

	/// <summary>One result can have several payment routes. UI and brewing share the actual recipe.</summary>
	public sealed class CauldronRecipe
	{
		public string Research;
		public Func<int> Result;
		public int Routes = 1;
		public Func<int, (int aspect, int amount)[]> Ingredients;

		public (int aspect, int amount)[] Plan(AspectList contents)
		{
			for (int i = 0; i < Routes; i++) {
				var plan = Ingredients(i);
				if (Array.TrueForAll(plan, e => contents[e.aspect] >= e.amount))
					return plan;
			}
			return null;
		}
	}

	public static class CauldronRecipes
	{
		public static readonly CauldronRecipe[] All = {
			new() {
				Research = M4Ids.RecipeCelestial,
				Result = () => ModContent.ItemType<CelestialDraught>(),
				Routes = 3,
				Ingredients = route => route switch {
					0 => new[] { (AspectRegistry.Order, 2), (Id("Aether"), 2), (Id("Spirit"), 1) },
					1 => new[] { (AspectRegistry.Order, 2), (Id("Light"), 2), (Id("Spirit"), 1) },
					// Fuse Dawnstar before adding the other two flowers. This fits five kinds.
					_ => new[] { (Id("Light"), 3), (AspectRegistry.Air, 2), (AspectRegistry.Water, 1),
						(AspectRegistry.Life, 2), (AspectRegistry.Void, 1) },
				},
			},
			new() {
				Research = M4Ids.RecipeClarity,
				Result = () => ModContent.ItemType<ClarityDraught>(),
				Ingredients = _ => new[] { (AspectRegistry.Order, 3), (AspectRegistry.Water, 2), (Id("Light"), 1) },
			},
		};

		private static int Id(string name) => AspectRegistry.TryGet(name, out AspectDef d) ? d.Id : -1;

		/// <summary>The first brew whose research is open (when a player is given) and whose plan fits the pot, or -1.</summary>
		public static int Find(AspectList contents, Player player = null)
		{
			for (int i = 0; i < All.Length; i++)
				if ((player == null || player.Arcane().IsUnlocked(All[i].Research)) && All[i].Plan(contents) != null)
					return i;
			return -1;
		}
	}
}
