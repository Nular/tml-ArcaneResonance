using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ArcaneResonance.Common.Aura
{
	/// <summary>
	/// 灵脉 (chosen-design 3.3): the minimum spanning tree between aura nodes (plan.md 2.2 #4).
	/// Edges are indexes into <see cref="AuraNodes.All"/>.
	/// Filled by Content.World.LeyNetwork (C2) on every side whenever the node list changes: Prim's tree over the nodes and
	/// a cached per-cell strength field (1 on a line, 0 at 3 cells). Nothing is saved; it follows from the saved nodes.
	/// </summary>
	public static class LeyLines
	{
		private static readonly List<(int a, int b)> edges = new();
		private static Func<Point, float> strength = _ => 0f;

		public static IReadOnlyList<(int a, int b)> Edges => edges;

		/// <summary>Raised on every side after the edges change (world load, sync, new node).</summary>
		public static event Action Rebuilt;

		/// <summary>0..1: 1 on a ley line, falling to 0 a few cells away. Must be cheap (cached).</summary>
		public static float StrengthAt(Point tile) => strength(tile);

		/// <summary>C2 only.</summary>
		public static void SetEdges(IEnumerable<(int a, int b)> newEdges, Func<Point, float> strengthAt)
		{
			edges.Clear();
			edges.AddRange(newEdges);
			strength = strengthAt ?? (_ => 0f);
			Rebuilt?.Invoke();
		}

		internal static void Unload()
		{
			edges.Clear();
			strength = _ => 0f;
			Rebuilt = null;
		}
	}
}
