using Terraria;
using Terraria.ID;

namespace ArcaneResonance.Common
{
	/// <summary>
	/// F1: the item a player really holds, for code that takes items out of it (crucible, rite core).
	/// With an item on the cursor Terraria sets selectedItem to 58 and rebuilds inventory[58] from Main.mouseItem as a CLONE on every
	/// tick (Player.Update). Taking from <c>player.HeldItem</c> then changed the clone and the item came back: nothing was paid.
	/// </summary>
	public static class HeldItems
	{
		// After payment the real stack can already be empty while slot 58 still shows the old clone.
		internal static Item Cursor(Player player) =>
			Main.netMode != NetmodeID.Server && player.whoAmI == Main.myPlayer && player.selectedItem == 58 ? Main.mouseItem : null;

		public static Item Real(Player player) => Cursor(player) ?? player.HeldItem;
	}
}
