using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using Microsoft.Xna.Framework;

namespace ArcaneResonance.Common.Aura
{
	/// <summary>One tuning tower (调律塔) as other systems see it. Tile = its top-left tile. Aspect = the aspect it sets on its cells, <see cref="AspectRegistry.None"/> when it has no crystal.</summary>
	public readonly record struct TowerInfo(Point Tile, int Aspect);

	/// <summary>
	/// The tuning towers (M3 round 3, round3-plan 0-8). Signatures frozen in T0; filled by T2-A.
	/// The list and the cell overlay are rebuilt on every side by Content.World.Tuning.TuningNetwork from the tower tile entities
	/// (which are synced), so a client answers the same as the server. Nothing here is saved.
	/// Readers: T2-E (the nearest tower's aspect picks the crystal's main aspect, ReadMainAspect step 3), T5-b (the tide arcanum needs a tower within 20 tiles).
	/// </summary>
	public static class TuningTowers
	{
		/// <summary>A tower is 2 tiles wide and 4 tall; this is the offset of its middle from <see cref="TowerInfo.Tile"/>.</summary>
		public static readonly Point CenterOffset = new(1, 2);

		private static readonly List<TowerInfo> towers = new();
		private static readonly Dictionary<Point, int> cells = new();

		public static IReadOnlyList<TowerInfo> All => towers;

		/// <summary>The nearest tower whose middle is within <paramref name="range"/> tiles of <paramref name="tile"/>. Any side may ask (tower data is world data, synced).</summary>
		public static bool TryNearest(Point tile, int range, out TowerInfo tower)
		{
			tower = default;
			bool found = false;
			float best = range * (float)range;
			foreach (TowerInfo t in towers) {
				float d = Vector2.DistanceSquared(new Vector2(t.Tile.X + CenterOffset.X, t.Tile.Y + CenterOffset.Y), new Vector2(tile.X, tile.Y));
				if (d <= best) {
					best = d;
					tower = t;
					found = true;
				}
			}
			return found;
		}

		/// <summary>The aspect a tower sets on this aura cell (<see cref="AuraGrid"/> cell), or <see cref="AspectRegistry.None"/> when no tower changes it.</summary>
		public static int TendencyAt(Point cell) => cells.TryGetValue(cell, out int aspect) ? aspect : AspectRegistry.None;

		/// <summary>The tendency a reader should use for a cell: a tower's overlay when it has one, else the grid's own.</summary>
		public static int EffectiveTendency(Point cell)
		{
			int over = TendencyAt(cell);
			return over != AspectRegistry.None ? over : AuraSystem.GetTendency(cell.X, cell.Y);
		}

		/// <summary>
		/// The one aspect a crystal sets on cells: a crystal of two base aspects that make a registered composite sets the composite
		/// (Life + Void sets the composite of both); any other crystal sets its first aspect.
		/// </summary>
		public static int MainAspect(CrystalData crystal)
		{
			if (crystal.IsEmpty)
				return AspectRegistry.None;
			if (crystal.IsComposite) {
				AspectDef both = AspectRegistry.Combine(crystal.AspectA, crystal.AspectB);
				if (both != null)
					return both.Id;
			}
			return crystal.AspectA;
		}

		/// <summary>Replaces the tower list and the cell overlay. TuningNetwork only.</summary>
		internal static void Set(List<TowerInfo> list, Dictionary<Point, int> overlay)
		{
			towers.Clear();
			towers.AddRange(list);
			cells.Clear();
			foreach (KeyValuePair<Point, int> kv in overlay)
				cells[kv.Key] = kv.Value;
		}

		internal static void Clear()
		{
			towers.Clear();
			cells.Clear();
		}
	}
}
