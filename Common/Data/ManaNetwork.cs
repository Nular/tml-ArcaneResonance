using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneResonance.Common.Data
{
	/// <summary>A store of mana in the world (B2 魔力池 / 产能花).</summary>
	public interface IManaSource
	{
		int Available { get; }

		/// <summary>Server / single player. Takes amount if there is enough; false and no change otherwise.</summary>
		bool TryDraw(int amount);
	}

	/// <summary>
	/// Mana for crucibles, crystal racks and rites (chosen-design 3.2, 4.4; plan.md 2.2 #7).
	/// shortcut: R0a stub, no sources yet. B2 registers a finder for its pools; until then every draw falls back to the player.
	/// </summary>
	public static class ManaNetwork
	{
		private static readonly List<Func<Point, int, IManaSource>> finders = new();

		/// <summary>B2: finds a source within range (tiles) of a tile, or null.</summary>
		public static void RegisterFinder(Func<Point, int, IManaSource> finder) => finders.Add(finder);

		public static IManaSource FindNear(Point tile, int range)
		{
			foreach (var f in finders) {
				IManaSource s = f(tile, range);
				if (s != null && s.Available > 0)
					return s;
			}
			return null;
		}

		/// <summary>
		/// Takes mana from a source near tile; when none has enough, from the fallback player.
		/// The player fallback only works in single player: in multiplayer the player's mana belongs to their client,
		/// so this returns false and the caller must have the client pay first (as rites and pedestals do in M1).
		/// </summary>
		public static bool Draw(Point tile, int range, Player fallback, int amount)
		{
			if (amount <= 0)
				return true;
			IManaSource s = FindNear(tile, range);
			if (s != null && s.Available >= amount && s.TryDraw(amount))
				return true;
			if (fallback == null || Main.netMode != NetmodeID.SinglePlayer)
				return false;
			return fallback.CheckMana(amount, pay: true);
		}

		internal static void Unload() => finders.Clear();
	}
}
