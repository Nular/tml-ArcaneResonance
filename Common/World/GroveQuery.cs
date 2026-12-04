using Microsoft.Xna.Framework;

namespace ArcaneResonance.Common.World
{
	/// <summary>
	/// Interface stub of the arcane grove (奥术林地, M3 round 3, round3-plan 0-8). FROZEN signature; T2-B fills the body.
	/// Readers: T2-C (the discord land does not spread into a grove). Until T2-B there is no grove.
	/// </summary>
	public static class GroveQuery
	{
		/// <summary>True when the tile is inside an arcane grove. Any side may ask (the grove is world data, synced).</summary>
		public static bool InGrove(Point tile) => false; // stub: T2-B
	}
}