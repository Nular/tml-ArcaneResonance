using ArcaneResonance.Common.Aspects;
using Microsoft.Xna.Framework;

namespace ArcaneResonance.Common.Aura
{
	/// <summary>One tuning tower (调律塔) as other systems see it. Aspect = the aspect it sets on its cells, <see cref="AspectRegistry.None"/> when it has no crystal.</summary>
	public readonly record struct TowerInfo(Point Tile, int Aspect);

	/// <summary>
	/// Interface stub of the tuning towers (M3 round 3, round3-plan 0-8). FROZEN signatures; T2-A fills the bodies and may add
	/// members. Until then no tower exists: the queries answer "none".
	/// Readers: T2-E (the nearest tower's aspect picks the crystal's main aspect, ReadMainAspect step 3), T5-b (the tide arcanum needs a tower within 20 tiles).
	/// </summary>
	public static class TuningTowers
	{
		/// <summary>The nearest tower within <paramref name="range"/> tiles of <paramref name="tile"/>. Any side may ask (tower data is world data, synced).</summary>
		public static bool TryNearest(Point tile, int range, out TowerInfo tower)
		{
			tower = default;
			return false; // stub: T2-A
		}

		/// <summary>The aspect a tower sets on this aura cell (<see cref="AuraGrid"/> cell), or <see cref="AspectRegistry.None"/> when no tower changes it.</summary>
		public static int TendencyAt(Point cell) => AspectRegistry.None; // stub: T2-A
	}
}