using Terraria;

namespace ArcaneResonance.Common
{
	/// <summary>
	/// F1: the item a player really holds, for code that takes items out of it (crucible, rite core).
	/// With an item on the cursor Terraria sets selectedItem to 58 and rebuilds inventory[58] from Main.mouseItem as a CLONE on every
	/// tick (Player.Update). Taking from <c>player.HeldItem</c> then changed the clone and the item came back: nothing was paid.
	/// </summary>
	public static class HeldItems
	{
		/// <summary>The item to take from. For the local player with an item on the cursor that is <see cref="Main.mouseItem"/> itself.</summary>
		public static Item Real(Player player) =>
			player.whoAmI == Main.myPlayer && player.selectedItem == 58 && !Main.mouseItem.IsAir ? Main.mouseItem : player.HeldItem;
	}
}
