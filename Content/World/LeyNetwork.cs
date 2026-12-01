using System;
using System.Collections.Generic;
using System.Diagnostics;
using ArcaneResonance.Common.Aura;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.World
{
	/// <summary>
	/// 灵脉 (chosen-design 3.3 / 8.1, plan.md 2.2 #4): the minimum spanning tree over the aura nodes.
	///   edges     Prim's algorithm on straight-line distance, O(n^2) with n &lt;= 120 nodes;
	///   strength  a cached field over the 32x32 aura cells: 1 on a line, falling linearly to 0 at <see cref="FalloffCells"/> cells;
	///             <see cref="LeyLines.StrengthAt"/> is one array read;
	///   when      rebuilt on every side (server, clients, single player) whenever AuraNodeSystem.Version changes,
	///             so world generation, old-world backfill, boss nodes and the WorldData sync all rebuild it.
	/// Nothing is saved: the tree follows from the node list, which is saved and synced already.
	/// </summary>
	public sealed class LeyNetwork : ModSystem
	{
		/// <summary>Cells (32 tiles each) from a line where the strength reaches 0.</summary>
		public const float FalloffCells = 3f;

		private static float[] field = Array.Empty<float>();
		private static int fieldW, fieldH;
		private static int builtVersion = int.MinValue;
		private static readonly List<(int a, int b)> edges = new();
		private static bool loggedTiming;

		public override void ClearWorld()
		{
			builtVersion = int.MinValue;
			edges.Clear();
			field = Array.Empty<float>();
			fieldW = fieldH = 0;
			LeyLines.SetEdges(edges, StrengthAt);
		}

		public override void PostUpdateEverything()
		{
			if (builtVersion != AuraNodeSystem.Version)
				Rebuild();
		}

		/// <summary>0..1 at a tile, from the cached field.</summary>
		public static float StrengthAt(Point tile)
		{
			int cx = tile.X / AuraGrid.CellSize, cy = tile.Y / AuraGrid.CellSize;
			if (cx < 0 || cy < 0 || cx >= fieldW || cy >= fieldH)
				return 0f;
			return field[cy * fieldW + cx];
		}

		private void Rebuild()
		{
			builtVersion = AuraNodeSystem.Version;
			var watch = Stopwatch.StartNew();
			IReadOnlyList<AuraNode> nodes = AuraNodes.All;
			BuildTree(nodes, edges);

			fieldW = Main.maxTilesX / AuraGrid.CellSize + 1;
			fieldH = Main.maxTilesY / AuraGrid.CellSize + 1;
			if (field.Length != fieldW * fieldH)
				field = new float[fieldW * fieldH];
			else
				Array.Clear(field);
			foreach ((int a, int b) in edges)
				Stamp(CellPos(nodes[a]), CellPos(nodes[b]));
			watch.Stop();

			LeyLines.SetEdges(edges, StrengthAt);
			if (!loggedTiming && nodes.Count > 1) {
				loggedTiming = true;
				Mod.Logger.Info($"Ley lines: {edges.Count} edges over {nodes.Count} nodes, field {fieldW}x{fieldH}, {watch.Elapsed.TotalMilliseconds:0.00} ms.");
			}
		}

		private static Vector2 CellPos(AuraNode n) => new((n.X + 0.5f) / AuraGrid.CellSize, (n.Y + 0.5f) / AuraGrid.CellSize);

		/// <summary>Prim's minimum spanning tree (dense graph, no heap needed).</summary>
		internal static void BuildTree(IReadOnlyList<AuraNode> nodes, List<(int a, int b)> into)
		{
			into.Clear();
			int n = nodes.Count;
			if (n < 2)
				return;
			var inTree = new bool[n];
			var best = new float[n];
			var from = new int[n];
			Array.Fill(best, float.MaxValue);
			best[0] = 0f;
			for (int step = 0; step < n; step++) {
				int u = -1;
				for (int i = 0; i < n; i++)
					if (!inTree[i] && (u < 0 || best[i] < best[u]))
						u = i;
				inTree[u] = true;
				if (step > 0)
					into.Add((from[u], u));
				for (int v = 0; v < n; v++) {
					if (inTree[v])
						continue;
					float dx = nodes[u].X - nodes[v].X, dy = nodes[u].Y - nodes[v].Y;
					float d = dx * dx + dy * dy;
					if (d < best[v]) {
						best[v] = d;
						from[v] = u;
					}
				}
			}
		}

		/// <summary>Writes max(1 - distance / falloff) into the cells around one segment (cell units).</summary>
		private static void Stamp(Vector2 a, Vector2 b)
		{
			int pad = (int)MathF.Ceiling(FalloffCells);
			int x0 = Math.Max(0, (int)MathF.Min(a.X, b.X) - pad), x1 = Math.Min(fieldW - 1, (int)MathF.Max(a.X, b.X) + pad);
			int y0 = Math.Max(0, (int)MathF.Min(a.Y, b.Y) - pad), y1 = Math.Min(fieldH - 1, (int)MathF.Max(a.Y, b.Y) + pad);
			Vector2 ab = b - a;
			float len2 = Math.Max(ab.LengthSquared(), 1e-4f);
			for (int y = y0; y <= y1; y++) {
				for (int x = x0; x <= x1; x++) {
					var p = new Vector2(x + 0.5f, y + 0.5f);
					float t = Math.Clamp(Vector2.Dot(p - a, ab) / len2, 0f, 1f);
					float d = Vector2.Distance(p, a + ab * t);
					float s = 1f - d / FalloffCells;
					int i = y * fieldW + x;
					if (s > field[i])
						field[i] = s;
				}
			}
		}
	}
}
