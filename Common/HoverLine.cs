using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using Terraria.UI;

namespace ArcaneResonance.Common
{
	/// <summary>
	/// M3 R4: keeps the cursor line (icon and text) of a hovered tile of this mod on screen in frames without a game tick.
	/// Vanilla clears the line at the top of every Main.DoUpdate call (MouseOversTryToClear) but only sets it again inside a game
	/// tick (Player.LookForTileInteractions -> ModTile.MouseOver / MouseOverFar). With Frame Skip "Off" the game draws once per screen
	/// refresh and runs a tick only every 1/60 s, so on a 120/144/240 Hz screen most drawn frames come after a clear with no tick:
	/// the line shows on one frame and is gone on the next ones. Tiles call <see cref="Remember"/> from their MouseOver; the layer
	/// below saves the finished line in a frame where it is shown and puts it back in the frames of the same tick where it was cleared.
	/// </summary>
	public sealed class HoverLine : ModSystem
	{
		private static uint tick;      // counts real game ticks (UpdateUI runs once per tick, also while paused)
		private static bool marked;    // a tile of this mod set the cursor line in the current tick
		private static uint savedTick = uint.MaxValue;
		private static int icon;
		private static string text = "";

		/// <summary>Call from a tile's MouseOver / MouseOverFar that sets the player's cursor icon or text.</summary>
		public static void Remember() => marked = true;

		public override void UpdateUI(GameTime gameTime)
		{
			tick++;
			marked = false;
		}

		public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
		{
			int idx = layers.FindIndex(l => l.Name == "Vanilla: Interact Item Icon");
			if (idx < 0)
				return;
			layers.Insert(idx, new LegacyGameInterfaceLayer("ArcaneResonance: Hover Line", () => {
				Player player = Main.LocalPlayer;
				if (player == null)
					return true;
				if (player.cursorItemIconEnabled) {
					// A frame right after the tick: the line is vanilla's own, save it if it is ours (text appended by subclasses included).
					if (marked) {
						savedTick = tick;
						icon = player.cursorItemIconID;
						text = player.cursorItemIconText;
					}
				}
				else if (savedTick == tick && !player.mouseInterface && !Main.HoveringOverAnNPC && !Main.mouseText && !ArcaneUi.AnyOpen && Main.mouseItem.IsAir) {
					// No tick since the save: the clear came from a DoUpdate call that skipped the tick, so show the same line again.
					player.cursorItemIconEnabled = true;
					player.cursorItemIconID = icon;
					player.cursorItemIconText = text;
				}
				return true;
			}, InterfaceScaleType.UI));
		}
	}
}
