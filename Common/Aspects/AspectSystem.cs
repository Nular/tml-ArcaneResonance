using System.Collections.Generic;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Common.Aspects
{
	/// <summary>
	/// Owns the item -> aspects table (chosen-design 10.1 "魔素表").
	/// Content code calls <see cref="SetItemAspects"/> in its own ModSystem.PostSetupContent or in ModItem.SetStaticDefaults.
	/// </summary>
	public sealed class AspectSystem : ModSystem
	{
		private static readonly Dictionary<int, AspectList> itemAspects = new();

		/// <summary>Replaces the aspects of an item type. Pairs are (aspect id, amount).</summary>
		public static void SetItemAspects(int itemType, params (int aspect, int amount)[] pairs)
		{
			var list = new AspectList();
			foreach ((int aspect, int amount) in pairs)
				list.Add(aspect, amount);
			itemAspects[itemType] = list;
		}

		/// <summary>The aspects of an item type, or null when it has none registered.</summary>
		public static AspectList GetItemAspects(int itemType) =>
			itemAspects.TryGetValue(itemType, out AspectList list) ? list : null;

		// Builds the base table (and registers its localization keys) during load, before any content asks for it.
		public override void OnModLoad() => _ = AspectRegistry.Count;

		public override void PostSetupContent()
		{
			// shortcut: a few vanilla samples only; the full table and the value/type guess for other mods' items come with group A (scanning).
			SetItemAspects(ItemID.DirtBlock, (AspectRegistry.Earth, 1));
			SetItemAspects(ItemID.StoneBlock, (AspectRegistry.Earth, 2));
			SetItemAspects(ItemID.Torch, (AspectRegistry.Fire, 1), (AspectRegistry.Order, 1));
			SetItemAspects(ItemID.Gel, (AspectRegistry.Water, 1), (AspectRegistry.Life, 1));
			SetItemAspects(ItemID.Wood, (AspectRegistry.Life, 1), (AspectRegistry.Earth, 1));
			SetItemAspects(ItemID.FallenStar, (AspectRegistry.Order, 2), (AspectRegistry.Void, 1));

			AspectRegistry.Freeze();
		}

		public override void OnModUnload()
		{
			itemAspects.Clear();
			AspectRegistry.Unload();
		}
	}
}
