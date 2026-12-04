using Terraria;
using Terraria.GameInput;
using Terraria.ModLoader;

namespace ArcaneResonance.Common
{
	/// <summary>
	/// M3 R4 (docs/dev/m3/r4-frametime.md): the game tick vs draw frame rules of this mod, in one place.
	/// Checked against the decompiled tModLoader 1.4.4 Main.DoUpdate / Main.DoDraw / PlayerInput.UpdateInput:
	/// <list type="bullet">
	/// <item>Main.DoUpdate runs once per draw frame, but with Frame Skip Off or Subtle the tick part of it (UI update, input, world)
	/// runs only every 1/60 s. On a 240 Hz screen with Frame Skip Off, 3 of 4 drawn frames have no tick.</item>
	/// <item>Input (Main.mouseLeft / mouseLeftRelease, ModKeybind.JustPressed, Main.keyState) and UIElement click / hover events
	/// change only in a tick. Click logic in draw code would run up to 4 times for one click; text input in draw code repeats
	/// Backspace up to 4 times as fast.</item>
	/// <item>Main.DoDraw clears player.mouseInterface and Main.HoverItem at the start of every draw frame; Main.DoUpdate clears the
	/// cursor line (cursorItemIcon*) in every call, tick or not (see <see cref="HoverLine"/>).</item>
	/// <item>Main.GlobalTimeWrappedHourly is real time, set in every DoUpdate call: smooth, runs on while paused. Main.timeForVisualEffects
	/// counts ticks (stops while the window is unfocused); Main.GameUpdateCount counts world ticks (stops while paused).</item>
	/// </list>
	/// Rules: advance state (timers, ages, spawns, trails, smoothing) in a tick hook; draw code only reads it. Motion that only
	/// exists on screen may read Main.GlobalTimeWrappedHourly in draw code.
	/// </summary>
	public sealed class FrameClock : ModSystem
	{
		/// <summary>
		/// Counts game ticks as the UI sees them: ModSystem.UpdateUI runs once per tick, also while the game is paused or the window is
		/// unfocused (Main.UpdateUIStates comes before those early returns), and never in a draw frame without a tick.
		/// </summary>
		public static uint UiTick { get; private set; }

		public override void UpdateUI(Microsoft.Xna.Framework.GameTime gameTime) => UiTick++;

		/// <summary>
		/// Real seconds since the last call with the same <paramref name="last"/>, from Main.GlobalTimeWrappedHourly (wraps every hour).
		/// For draw code that turns something at a speed that changes: phase += speed * dt moves the same at 60 and 240 Hz and does not
		/// jump when the speed changes (time * speed does). Capped at 0.1 s, so a hitch or an alt-tab does not leap.
		/// </summary>
		public static float RealDelta(ref float last)
		{
			float now = Main.GlobalTimeWrappedHourly;
			float dt = now - last;
			if (dt < 0f)
				dt += 3600f;
			last = now;
			return dt > 0.1f ? 0.1f : dt;
		}

		/// <summary>
		/// The mouse is over one of this mod's panels: blocks the held item and, with <paramref name="scrollLock"/>, the vanilla hotbar scroll.
		/// Call it from the panel's Update (tick: item use and tile clicks of this tick are blocked) and from its Draw (frame: vanilla clears
		/// mouseInterface at the start of each draw, then reads it for NPC names, sign text, the cursor and Player.lastMouseInterface).
		/// Returns <paramref name="over"/>.
		/// </summary>
		public static bool HoldMouse(bool over, string scrollLock = null)
		{
			if (!over)
				return false;
			Main.LocalPlayer.mouseInterface = true;
			if (scrollLock != null)
				PlayerInput.LockVanillaMouseScroll(scrollLock); // idempotent; vanilla clears the list once per tick
			return true;
		}
	}
}
