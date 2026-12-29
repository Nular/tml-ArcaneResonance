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

	/// <summary>One brew of the cauldron: what the pot must hold (and spend) and what the bottle becomes.</summary>
	public sealed class CauldronRecipe
	{
		/// <summary>The research id that opens the brew (checked on the client, research is the player's own).</summary>
		public string Research;
		public Func<int> Result;
		/// <summary>The (aspect, amount) pairs to spend for this pot, or null when the pot cannot make it.</summary>
		public Func<AspectList, (int aspect, int amount)[]> Plan;
	}

	/// <summary>
	/// The cauldron's brews. The index is sent over the network, so append only. The clay / brass recipes of <see cref="CrucibleRecipes"/> stay valid
	/// in the cauldron through the base pot (that table has no registration port and is not this group's file); these two are the cauldron's own.
	///   天穹药剂  Order + Light/Aether + Spirit, or the three hybrids (see Celestial).
	///   清明剂    律 3, 水 2, 光 1 [估算, the design names the potion but no recipe].   Drunk: insight -25 and no rise for 60 s (m4-systems 1.2).
	/// </summary>
	public static class CauldronRecipes
	{
		public static readonly CauldronRecipe[] All = {
			new() {
				Research = M4Ids.RecipeCelestial,
				Result = () => ModContent.ItemType<CelestialDraught>(),
				Plan = Celestial,
			},
			new() {
				Research = M4Ids.RecipeClarity,
				Result = () => ModContent.ItemType<ClarityDraught>(),
				Plan = c => {
					int light = Id("Light");
					if (c[AspectRegistry.Order] < 3 || c[AspectRegistry.Water] < 2 || light < 0 || c[light] < 1)
						return null;
					return new[] { (AspectRegistry.Order, 3), (AspectRegistry.Water, 2), (light, 1) };
				},
			},
		};

		private static (int aspect, int amount)[] Celestial(AspectList c)
		{
			int aether = Id("Aether"), light = Id("Light"), spirit = Id("Spirit");
			int bright = aether >= 0 && c[aether] >= 2 ? aether : light;
			if (c[AspectRegistry.Order] >= 2 && bright >= 0 && c[bright] >= 2 && spirit >= 0 && c[spirit] >= 1)
				return new[] { (AspectRegistry.Order, 2), (bright, 2), (spirit, 1) };

			// One of each hybrid: fuse Dawnstar first, then add Smokedew and Witherbloom.
			// Light and the four unfused parents of Spirit fill all five kinds exactly.
			if (light < 0 || c[light] < 3 || c[AspectRegistry.Air] < 2 || c[AspectRegistry.Water] < 1 ||
				c[AspectRegistry.Life] < 2 || c[AspectRegistry.Void] < 1)
				return null;
			return new[] { (light, 3), (AspectRegistry.Air, 2), (AspectRegistry.Water, 1), (AspectRegistry.Life, 2), (AspectRegistry.Void, 1) };
		}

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
