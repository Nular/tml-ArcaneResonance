using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneResonance.Common.Casting
{
	/// <summary>
	/// Spell events other lines listen to (plan.md 2.2). Server / single player only, so listeners that place tiles
	/// (B1 余韵植物) run once, not on every client.
	/// shortcut: R0a declares the event; A2 raises it from GlyphSpellProj.OnKill in R2.
	/// </summary>
	public static class SpellEvents
	{
		/// <summary>A glyph spell ended at a world position. Args: position (world pixels), the spell's main aspect id.</summary>
		public static event Action<Vector2, int> SpellLanded;

		public static void RaiseLanded(Vector2 worldPos, int aspect)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;
			SpellLanded?.Invoke(worldPos, aspect);
		}

		internal static void Unload() => SpellLanded = null;
	}
}
