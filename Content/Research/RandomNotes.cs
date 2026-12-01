using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using Terraria;
using Terraria.ModLoader;
using Terraria.Utilities;

namespace ArcaneResonance.Content.Research
{
	/// <summary>
	/// Random boards of the M2 notes (chosen-design 3.1 "M2 起随机生成"; plan.md 6.2 #3). Only notes with
	/// <see cref="ResearchNote.RandomBoard"/> roll; the M1 notes and "锚" stay fixed.
	/// Seed = world + note id, the same on the server and every client of a world, so players can talk about one board.
	/// The world part is <see cref="Main.worldID"/>: WorldData sends it to clients, the world seed is not sent
	/// (checked in the decompiled 1.4.4.9 NetMessage: worldID and UniqueId are written, Seed is not).
	/// Rolls run on every side whenever worldID changes (first tick of a world) and swap the note's Anchors / Blocked.
	/// </summary>
	public sealed class RandomNotes : ModSystem
	{
		private static int rolledFor = int.MinValue;
		private static readonly Dictionary<int, ((int cell, int aspect)[] anchors, int[] blocked)> fallback = new();

		/// <summary>Forces a new roll on the next tick (unlock lists changed, or a test).</summary>
		public static void Invalidate() => rolledFor = int.MinValue;

		public override void ClearWorld() => Invalidate();

		public override void PreUpdateEntities() => Ensure();

		/// <summary>Rolls when the world changed. Cheap when nothing changed; UI and server handlers may call it too.</summary>
		public static void Ensure()
		{
			if (rolledFor == Main.worldID)
				return;
			rolledFor = Main.worldID;
			for (int i = 0; i < ResearchData.Notes.Length; i++) {
				ResearchNote n = ResearchData.Notes[i];
				if (!n.RandomBoard)
					continue;
				if (!fallback.TryGetValue(i, out var fb))
					fallback[i] = fb = (n.Anchors, n.Blocked);
				var board = Roll(n, Main.worldID) ?? fb;
				ResearchData.Notes[i] = n with { Anchors = board.anchors, Blocked = board.blocked };
			}
		}

		/// <summary>FNV-1a; string.GetHashCode is randomised per process.</summary>
		private static int StableHash(string s)
		{
			uint h = 2166136261;
			foreach (char c in s)
				h = (h ^ c) * 16777619;
			return (int)h;
		}

		/// <summary>
		/// One board: theme anchors + 1 (tier 1) or 2 (tier 2) rolled base aspects on outer cells at least 3 apart,
		/// 2-3 (tier 1) or 4-5 (tier 2) blocked cells. Retried until every anchor can reach the first with enough cells
		/// in between for the aspect ring chain (<see cref="Solvable"/>); null after 60 tries (the fixed board is used).
		/// </summary>
		internal static ((int cell, int aspect)[] anchors, int[] blocked)? Roll(ResearchNote n, int world)
		{
			var rand = new UnifiedRandom(world ^ StableHash(n.Id));
			int[] theme = n.Theme ?? new[] { n.Anchors[0].aspect };
			int extra = n.Tier >= 2 ? 2 : 1;
			var outer = new List<int>();
			for (int c = 0; c < HexBoard.Count; c++)
				if (Distance(c, HexBoard.Index(0, 0)) >= HexBoard.Radius - 1)
					outer.Add(c);
			for (int attempt = 0; attempt < 60; attempt++) {
				var aspects = new List<int>(theme);
				while (aspects.Count < theme.Length + extra) {
					int a = rand.Next(AspectRegistry.BaseCount);
					if (!aspects.Contains(a))
						aspects.Add(a);
				}
				var cells = new List<int>();
				for (int guard = 0; cells.Count < aspects.Count && guard < 200; guard++) {
					int c = outer[rand.Next(outer.Count)];
					bool far = true;
					foreach (int o in cells)
						far &= Distance(o, c) >= 3;
					if (far)
						cells.Add(c);
				}
				if (cells.Count < aspects.Count)
					continue;
				var anchors = new (int cell, int aspect)[aspects.Count];
				for (int k = 0; k < anchors.Length; k++)
					anchors[k] = (cells[k], aspects[k]);
				int blockCount = n.Tier >= 2 ? 4 + rand.Next(2) : 2 + rand.Next(2);
				var blocked = new List<int>();
				for (int guard = 0; blocked.Count < blockCount && guard < 200; guard++) {
					int c = rand.Next(HexBoard.Count);
					if (!cells.Contains(c) && !blocked.Contains(c))
						blocked.Add(c);
				}
				if (Solvable(anchors, blocked))
					return (anchors, blocked.ToArray());
			}
			return null;
		}

		/// <summary>
		/// Every anchor reaches the first through open cells, and the shortest path has at least (ring distance - 1)
		/// cells between them (a chain of related aspects needs that many). Same aspects link, so longer paths always work.
		/// shortcut: checks each anchor against the first only, not the whole tree; boards are small and anchors far apart.
		/// </summary>
		private static bool Solvable((int cell, int aspect)[] anchors, List<int> blocked)
		{
			var dist = new int[HexBoard.Count];
			Array.Fill(dist, -1);
			var queue = new Queue<int>();
			int start = anchors[0].cell;
			dist[start] = 0;
			queue.Enqueue(start);
			while (queue.Count > 0) {
				int c = queue.Dequeue();
				foreach (int k in HexBoard.Neighbours(c)) {
					if (dist[k] >= 0 || blocked.Contains(k))
						continue;
					dist[k] = dist[c] + 1;
					// Other anchors are fixed cells: a path may end on one but not pass through it.
					bool isAnchor = false;
					foreach ((int cell, _) in anchors)
						isAnchor |= cell == k;
					if (!isAnchor)
						queue.Enqueue(k);
				}
			}
			for (int i = 1; i < anchors.Length; i++) {
				int d = dist[anchors[i].cell];
				if (d < 0 || d - 1 < RingDistance(anchors[0].aspect, anchors[i].aspect) - 1)
					return false;
			}
			return true;
		}

		private static int RingDistance(int a, int b)
		{
			int ia = Array.IndexOf(HexBoard.Ring, a), ib = Array.IndexOf(HexBoard.Ring, b);
			if (ia < 0 || ib < 0)
				return 1;
			int d = Math.Abs(ia - ib);
			return Math.Min(d, HexBoard.Ring.Length - d);
		}

		private static int Distance(int a, int b)
		{
			var pa = HexBoard.Cells[a];
			var pb = HexBoard.Cells[b];
			int dq = pa.X - pb.X, dr = pa.Y - pb.Y;
			return (Math.Abs(dq) + Math.Abs(dr) + Math.Abs(dq + dr)) / 2;
		}

		public override void Unload()
		{
			fallback.Clear();
			rolledFor = int.MinValue;
		}
	}
}
