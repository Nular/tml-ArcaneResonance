using System;
using Microsoft.Xna.Framework;

namespace ArcaneResonance.Common.World
{
	/// <summary>
	/// Arcane grove (奥术林地, M3 round 3, round3-plan 0-8). FROZEN signature: <see cref="InGrove"/>. T2-B owns the body; the answer comes from
	/// Content/World/Grove/GroveWorld through <see cref="SetProvider"/> (Common never references Content, same pattern as Dissonance.SetProtector).
	/// Readers: T2-C (the discord land does not spread into a grove).
	/// A tile is "in a grove" when it is a grove block or grove wall, or when it lies within the reached radius of a standing grove altar.
	/// Any side may ask: altars are tile entities and the blocks are tiles, both synced to clients.
	/// </summary>
	public static class GroveQuery
	{
		private static Func<Point, bool> provider;

		/// <summary>Called once from the grove system's OnModLoad.</summary>
		public static void SetProvider(Func<Point, bool> inGrove) => provider = inGrove;

		/// <summary>True when the tile is inside an arcane grove. Before the grove system loads (or with no provider) there is no grove.</summary>
		public static bool InGrove(Point tile) => provider != null && provider(tile);
	}
}
