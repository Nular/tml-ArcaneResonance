using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using Microsoft.Xna.Framework;

namespace ArcaneResonance.Content.Research
{
	/// <summary>
	/// The research table board: a hexagon of radius 3 (37 cells, axial coordinates q, r) and the link rule
	/// (brainstorm 02 section 1.2: "start and end aspects, lay a chain of aspects that may sit next to each other").
	/// Two filled neighbours link when they are the same aspect, next to each other on the aspect ring,
	/// or a composite and one of its parents. A note is solved when all its anchors are in one linked group.
	/// </summary>
	public static class HexBoard
	{
		public const int Radius = 3;
		public const byte Empty = byte.MaxValue;

		/// <summary>Axial coordinates of every cell, by index.</summary>
		public static readonly Point[] Cells;
		private static readonly Dictionary<Point, int> indexOf = new();
		private static readonly int[][] neighbours;

		public static int Count => Cells.Length;

		/// <summary>
		/// The ring of base aspects. Each base aspect links to its two ring neighbours:
		/// fire - order (light) - air (sky) - water (rain) - life - earth - void (the deep) - chaos - fire.
		/// shortcut: a fixed M1 ring; when M2 adds random notes the ring may move into the aspect registry.
		/// </summary>
		public static readonly int[] Ring = {
			AspectRegistry.Fire, AspectRegistry.Order, AspectRegistry.Air, AspectRegistry.Water,
			AspectRegistry.Life, AspectRegistry.Earth, AspectRegistry.Void, AspectRegistry.Chaos,
		};

		private static readonly Point[] Dirs = { new(1, 0), new(1, -1), new(0, -1), new(-1, 0), new(-1, 1), new(0, 1) };

		static HexBoard()
		{
			var list = new List<Point>();
			for (int r = -Radius; r <= Radius; r++)
				for (int q = -Radius; q <= Radius; q++)
					if (Math.Abs(q + r) <= Radius)
						list.Add(new Point(q, r));
			Cells = list.ToArray();
			for (int i = 0; i < Cells.Length; i++)
				indexOf[Cells[i]] = i;
			neighbours = new int[Cells.Length][];
			for (int i = 0; i < Cells.Length; i++) {
				var n = new List<int>(6);
				foreach (Point d in Dirs)
					if (indexOf.TryGetValue(new Point(Cells[i].X + d.X, Cells[i].Y + d.Y), out int k))
						n.Add(k);
				neighbours[i] = n.ToArray();
			}
		}

		public static int Index(int q, int r) => indexOf.TryGetValue(new Point(q, r), out int i) ? i : -1;

		public static int[] Neighbours(int cell) => neighbours[cell];

		/// <summary>Pixel offset of a cell centre from the board centre (pointy-top hexes of the given size).</summary>
		public static Vector2 ToPixel(int cell, float size)
		{
			Point c = Cells[cell];
			return new Vector2(size * MathF.Sqrt(3f) * (c.X + c.Y / 2f), size * 1.5f * c.Y);
		}

		/// <summary>The cell under a pixel offset from the board centre, or -1.</summary>
		public static int FromPixel(Vector2 offset, float size)
		{
			int best = -1;
			float bestD = size * size * 0.8f;
			for (int i = 0; i < Cells.Length; i++) {
				float d = Vector2.DistanceSquared(offset, ToPixel(i, size));
				if (d < bestD) {
					bestD = d;
					best = i;
				}
			}
			return best;
		}

		public static bool Related(int a, int b)
		{
			if (a == b)
				return true;
			if (a < 0 || b < 0 || a >= AspectRegistry.Count || b >= AspectRegistry.Count)
				return false;
			AspectDef da = AspectRegistry.Get(a), db = AspectRegistry.Get(b);
			if (da.IsComposite && (da.ParentA == b || da.ParentB == b))
				return true;
			if (db.IsComposite && (db.ParentA == a || db.ParentB == a))
				return true;
			int ia = Array.IndexOf(Ring, a), ib = Array.IndexOf(Ring, b);
			if (ia < 0 || ib < 0)
				return false;
			int diff = Math.Abs(ia - ib);
			return diff == 1 || diff == Ring.Length - 1;
		}

		/// <summary>The aspect in a cell: an anchor of the note, else what was placed, else <see cref="Empty"/>.</summary>
		public static int AspectAt(ResearchNote note, byte[] placed, int cell)
		{
			foreach ((int c, int aspect) in note.Anchors)
				if (c == cell)
					return aspect;
			return placed[cell] == Empty ? -1 : placed[cell];
		}

		/// <summary>True when the cell can hold a placed aspect (not an anchor, not blocked).</summary>
		public static bool IsOpen(ResearchNote note, int cell)
		{
			if (cell < 0 || cell >= Count)
				return false;
			foreach ((int c, _) in note.Anchors)
				if (c == cell)
					return false;
			return Array.IndexOf(note.Blocked, cell) < 0;
		}

		/// <summary>Cells reached from the first anchor through links; the note is solved when every anchor is in it.</summary>
		public static bool[] LinkedFromFirst(ResearchNote note, byte[] placed)
		{
			var seen = new bool[Count];
			if (note.Anchors.Length == 0)
				return seen;
			var queue = new Queue<int>();
			queue.Enqueue(note.Anchors[0].cell);
			seen[note.Anchors[0].cell] = true;
			while (queue.Count > 0) {
				int c = queue.Dequeue();
				int ac = AspectAt(note, placed, c);
				foreach (int n in neighbours[c]) {
					if (seen[n])
						continue;
					int an = AspectAt(note, placed, n);
					if (an >= 0 && Related(ac, an)) {
						seen[n] = true;
						queue.Enqueue(n);
					}
				}
			}
			return seen;
		}

		public static bool Solved(ResearchNote note, byte[] placed)
		{
			bool[] seen = LinkedFromFirst(note, placed);
			foreach ((int c, _) in note.Anchors)
				if (!seen[c])
					return false;
			return true;
		}

		/// <summary>
		/// The full cost: the note's base cost plus 1 point per placed hex of that aspect. Assisted = base x2, no board;
		/// on the research desk (tier 2, M2 A1) assisted is base x1.5, rounded up.
		/// </summary>
		public static AspectList Cost(ResearchNote note, byte[] placed, bool assisted, int tableTier = 1)
		{
			var cost = new AspectList();
			foreach ((int aspect, int amount) in note.Cost)
				cost.Add(aspect, !assisted ? amount : tableTier >= 2 ? (amount * 3 + 1) / 2 : amount * 2);
			if (!assisted)
				for (int i = 0; i < Count; i++)
					if (placed[i] != Empty && IsOpen(note, i))
						cost.Add(placed[i], 1);
			return cost;
		}

		public static byte[] NewBoard()
		{
			var b = new byte[Count];
			Array.Fill(b, Empty);
			return b;
		}
	}
}
