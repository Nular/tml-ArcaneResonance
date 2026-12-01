using System.Collections.Generic;
using Terraria;
using Terraria.ModLoader;
using Terraria.UI;

namespace ArcaneResonance.Common
{
	/// <summary>
	/// F1: keeps the cursor line of a hovered tile (herbs, mana blooms) for a few ticks.
	/// Vanilla rebuilds the cursor icon and text on every update and clears them on others, so anything that clears them between the
	/// tile's MouseOver and the draw made the text blink. Tiles call <see cref="Remember"/> from their MouseOver; a layer in front of
	/// "Interact Item Icon" puts the line back when it was cleared and the cursor is still on the same tile.
	/// </summary>
	public sealed class HoverLine : ModSystem
	{
		private const int KeepTicks = 4;

		private static int tileX = -1, tileY = -1, icon;
		private static string text = "";
		private static uint until;

		/// <summary>Call from MouseOver after the player's cursor icon and text are set.</summary>
		public static void Remember(int i, int j)
		{
			Player player = Main.LocalPlayer;
			tileX = i;
			tileY = j;
			icon = player.cursorItemIconID;
			text = player.cursorItemIconText;
			until = Main.GameUpdateCount + KeepTicks;
		}

		public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
		{
			int idx = layers.FindIndex(l => l.Name == "Vanilla: Interact Item Icon");
			if (idx < 0)
				return;
			layers.Insert(idx, new LegacyGameInterfaceLayer("ArcaneResonance: Hover Line", () => {
				Player player = Main.LocalPlayer;
				if (player != null && !player.cursorItemIconEnabled && until >= Main.GameUpdateCount && Player.tileTargetX == tileX && Player.tileTargetY == tileY
					&& !player.mouseInterface && !Main.HoveringOverAnNPC && !ArcaneUi.AnyOpen && Main.mouseItem.IsAir) {
					player.cursorItemIconEnabled = true;
					player.cursorItemIconID = icon;
					player.cursorItemIconText = text;
				}
				return true;
			}, InterfaceScaleType.UI));
		}
	}
}
