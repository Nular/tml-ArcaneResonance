using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Aura;
using ArcaneResonance.Common.Configs;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Common.Save;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.Utilities;

namespace ArcaneResonance.Content.World.Tuning
{
	/// <summary>One light line between two towers. Rebuilt identically on every side from the synced tower entities and the ley lines.</summary>
	public sealed class TowerBeam
	{
		public TuningTowerTE A, B;
		public Vector2 From, To;
		/// <summary>Aura grid cell indexes the line crosses (server uses them for the boost).</summary>
		public readonly List<int> Cells = new();
		public float Length => Vector2.Distance(From, To);
	}

	/// <summary>
	/// The tuning tower network (M3 T2-A, chosen-design 3.3 "调律塔网", round3-plan 2.4). Everything here is derived: the towers are tile
	/// entities (synced by vanilla), the nodes ride on WorldData and the ley lines are rebuilt on every side, so the list of towers, the beams
	/// and the cell overlay are the same on the server and on every client without a message of their own. Only the server (or single
	/// player) changes the world:
	///   beam    two towers join when they stand on a common ley line (within <see cref="OnLineTiles"/> tiles of one segment between two
	///           nodes, or within <see cref="NodeTiles"/> of a node), are at most <see cref="BeamRange"/> tiles apart, and neither already has
	///           <see cref="MaxBeamsPerTower"/> beams (nearest pairs first);
	///   aura    every <see cref="AuraSystem.FlowInterval"/> ticks the Base of each aura cell a beam crosses rises by <see cref="BoostStep"/>
	///           up to <see cref="MaxBoost"/>; a cell no beam crosses falls back by the same step. The amounts are kept in <see cref="bonus"/> and
	///           saved, so pulling a tower really returns the cell to its natural level (round3-plan 6.2: environment zone, outside the cap);
	///   ore     see <see cref="OreRegrowth"/>;
	///   crystal from stage H3 a tower holds one crystal; its aspect becomes the tendency of the cells within <see cref="TendencyRadius"/> cells
	///           (an overlay read through <see cref="TuningTowers.TendencyAt"/>, the grid itself is not rewritten, so pulling the tower or the
	///           crystal restores the old tendency at once).
	/// shortcut: the tower list is rebuilt every <see cref="RefreshTicks"/> ticks (and when a tower dies), one pass over TileEntity.ByID; switch to place / kill hooks if worlds with thousands of tile entities show it in a profile.
	/// </summary>
	public sealed class TuningNetwork : ModSystem
	{
		public const int BeamRange = 60;
		public const int OnLineTiles = 12;
		public const int NodeTiles = 8;
		public const int MaxBeamsPerTower = 3;
		public const int MaxBoost = 150;
		public const int BoostStep = 2;
		public const int TendencyRadius = 3;
		public const int RefreshTicks = 30;
		public const int OreInterval = 600;

		private static readonly List<TuningTowerTE> towers = new();
		private static readonly List<TowerBeam> beams = new();
		private static readonly HashSet<int> beamCells = new();
		private static readonly Dictionary<int, int> bonus = new();
		private static readonly List<int> scratch = new();
		private static bool dirty = true;
		private static int refreshTimer;
		private static int boostTimer;
		private static int oreTimer;
		private static int lastNodeVersion = -1;

		public static IReadOnlyList<TuningTowerTE> Towers => towers;
		public static IReadOnlyList<TowerBeam> Beams => beams;

		/// <summary>True when an aura cell sits under a beam (client and server).</summary>
		public static bool CellHasBeam(int cx, int cy) => AuraSystem.Grid != null && AuraSystem.Grid.InBounds(cx, cy) && beamCells.Contains(AuraSystem.Grid.Index(cx, cy));

		/// <summary>The server's current Base lift of a cell (0 on a client, which does not keep it).</summary>
		public static int BonusAt(int cx, int cy) => AuraSystem.Grid != null && AuraSystem.Grid.InBounds(cx, cy) && bonus.TryGetValue(AuraSystem.Grid.Index(cx, cy), out int b) ? b : 0;

		public static void MarkDirty() => dirty = true;

		public static int BeamCountOf(TuningTowerTE te)
		{
			int n = 0;
			foreach (TowerBeam b in beams)
				if (b.A == te || b.B == te)
					n++;
			return n;
		}

		public override void OnModLoad()
		{
			AuraSystem.Seeded += OnGridSeeded;
			LeyLines.Rebuilt += MarkDirty;
		}

		public override void Unload()
		{
			AuraSystem.Seeded -= OnGridSeeded;
			LeyLines.Rebuilt -= MarkDirty;
			Reset();
		}

		/// <summary>The grid was rebuilt from tiles: the Base lifts are gone with it, so forget them.</summary>
		private static void OnGridSeeded() => bonus.Clear();

		public override void OnWorldLoad() => Reset();

		public override void OnWorldUnload() => Reset();

		private static void Reset()
		{
			towers.Clear();
			beams.Clear();
			beamCells.Clear();
			bonus.Clear();
			TuningTowers.Clear();
			dirty = true;
			refreshTimer = boostTimer = oreTimer = 0;
			lastNodeVersion = -1;
		}

		// ---------- geometry ----------

		/// <summary>Distance in tiles from p to the segment ab.</summary>
		private static float DistToSegment(Vector2 p, Vector2 a, Vector2 b)
		{
			Vector2 ab = b - a;
			float len2 = ab.LengthSquared();
			if (len2 < 0.0001f)
				return Vector2.Distance(p, a);
			float t = MathHelper.Clamp(Vector2.Dot(p - a, ab) / len2, 0f, 1f);
			return Vector2.Distance(p, a + ab * t);
		}

		/// <summary>
		/// The ley lines a tower at this middle tile stands on: -1 - i for a node i within <see cref="NodeTiles"/>, e for a ley segment e
		/// (an index into <see cref="LeyLines.Edges"/>) within <see cref="OnLineTiles"/>. Empty = it stands on no line.
		/// </summary>
		internal static void LinesAt(Vector2 centerTile, HashSet<int> into)
		{
			into.Clear();
			IReadOnlyList<AuraNode> nodes = AuraNodes.All;
			for (int i = 0; i < nodes.Count; i++)
				if (Vector2.Distance(centerTile, new Vector2(nodes[i].X, nodes[i].Y)) <= NodeTiles)
					into.Add(-1 - i);
			IReadOnlyList<(int a, int b)> edges = LeyLines.Edges;
			for (int e = 0; e < edges.Count; e++) {
				(int a, int b) = edges[e];
				if (a < 0 || b < 0 || a >= nodes.Count || b >= nodes.Count)
					continue;
				if (DistToSegment(centerTile, new Vector2(nodes[a].X, nodes[a].Y), new Vector2(nodes[b].X, nodes[b].Y)) <= OnLineTiles)
					into.Add(e);
			}
		}

		private static readonly HashSet<int> probe = new();

		/// <summary>
		/// A tower may stand where it is within <see cref="NodeTiles"/> tiles of a node or within <see cref="OnLineTiles"/> tiles of a ley segment.
		/// (The plan says "within 8 tiles of a node"; nodes are at least 90 tiles apart, so towers that only stand at nodes could never be 60 apart across two
		/// nodes. Standing on the line is what lets a network cross between nodes; a node counts as a line end.)
		/// </summary>
		public static bool CanStandAt(Vector2 centerTile)
		{
			LinesAt(centerTile, probe);
			return probe.Count > 0;
		}

		// ---------- rebuild (every side) ----------

		public override void PostUpdateEverything()
		{
			if (Main.gameMenu)
				return;
			if (AuraNodeSystem.Version != lastNodeVersion) {
				lastNodeVersion = AuraNodeSystem.Version;
				dirty = true;
			}
			using var perfScope = global::ArcaneResonance.Common.Fx.PerfProbe.Measure(global::ArcaneResonance.Common.Fx.PerfId.TuningNet);
			if (--refreshTimer <= 0) {
				refreshTimer = RefreshTicks;
				Rebuild();
			}
			else if (dirty)
				Rebuild();
		}

		private static readonly Dictionary<TuningTowerTE, HashSet<int>> lines = new();
		private static readonly List<(float d, int i, int j)> pairs = new();

		internal static void Rebuild()
		{
			dirty = false;
			towers.Clear();
			foreach (TileEntity te in TileEntity.ByID.Values)
				if (te is TuningTowerTE t)
					towers.Add(t);
			// Same order on every side (the entity ids may differ between server and client).
			towers.Sort((a, b) => a.Position.X != b.Position.X ? a.Position.X.CompareTo(b.Position.X) : a.Position.Y.CompareTo(b.Position.Y));

			lines.Clear();
			foreach (TuningTowerTE t in towers) {
				var set = new HashSet<int>();
				LinesAt(t.CenterTile, set);
				lines[t] = set;
			}

			pairs.Clear();
			for (int i = 0; i < towers.Count; i++) {
				for (int j = i + 1; j < towers.Count; j++) {
					float d = Vector2.Distance(towers[i].CenterTile, towers[j].CenterTile);
					if (d > BeamRange || !Shares(lines[towers[i]], lines[towers[j]]))
						continue;
					pairs.Add((d, i, j));
				}
			}
			pairs.Sort((p, q) => p.d != q.d ? p.d.CompareTo(q.d) : p.i != q.i ? p.i.CompareTo(q.i) : p.j.CompareTo(q.j));

			beams.Clear();
			beamCells.Clear();
			var degree = new int[towers.Count];
			foreach (var (_, i, j) in pairs) {
				if (degree[i] >= MaxBeamsPerTower || degree[j] >= MaxBeamsPerTower)
					continue;
				degree[i]++;
				degree[j]++;
				var beam = new TowerBeam { A = towers[i], B = towers[j], From = towers[i].Orb, To = towers[j].Orb };
				CrossedCells(beam);
				beams.Add(beam);
			}

			// Overlay and the public list.
			var list = new List<TowerInfo>(towers.Count);
			var overlay = new Dictionary<Point, int>();
			var bestDist = new Dictionary<Point, int>();
			foreach (TuningTowerTE t in towers) {
				int aspect = t.Aspect;
				list.Add(new TowerInfo(new Point(t.Position.X, t.Position.Y), aspect));
				if (aspect == AspectRegistry.None)
					continue;
				Point c = AuraGrid.CellOfTile(t.Position.X + 1, t.Position.Y + 2);
				for (int dx = -TendencyRadius; dx <= TendencyRadius; dx++) {
					for (int dy = -TendencyRadius; dy <= TendencyRadius; dy++) {
						var cell = new Point(c.X + dx, c.Y + dy);
						if (cell.X < 0 || cell.Y < 0)
							continue;
						int dist = dx * dx + dy * dy;
						if (bestDist.TryGetValue(cell, out int old) && old <= dist)
							continue;
						bestDist[cell] = dist;
						overlay[cell] = aspect;
					}
				}
			}
			TuningTowers.Set(list, overlay);
		}

		private static bool Shares(HashSet<int> a, HashSet<int> b)
		{
			foreach (int x in a)
				if (b.Contains(x))
					return true;
			return false;
		}

		private static void CrossedCells(TowerBeam beam)
		{
			if (AuraSystem.Grid == null)
				return;
			Vector2 a = beam.From / 16f, b = beam.To / 16f;
			int steps = Math.Max(1, (int)(Vector2.Distance(a, b) / 4f));
			for (int s = 0; s <= steps; s++) {
				Vector2 p = Vector2.Lerp(a, b, s / (float)steps);
				Point c = AuraGrid.CellOfTile((int)p.X, (int)p.Y);
				if (!AuraSystem.Grid.InBounds(c.X, c.Y))
					continue;
				int idx = AuraSystem.Grid.Index(c.X, c.Y);
				if (beamCells.Add(idx))
					beam.Cells.Add(idx);
			}
		}

		// ---------- the server's side effects ----------

		public override void PostUpdateWorld()
		{
			// Runs on the server and in single player only (WorldGen.UpdateWorld is skipped on a client).
			if (!AuraSystem.IsReady)
				return;
			if (++boostTimer >= AuraSystem.FlowInterval) {
				boostTimer = 0;
				Boost();
			}
			if (++oreTimer >= OreInterval) {
				oreTimer = 0;
				OreRegrowth.Step(beams);
			}
		}

		/// <summary>Debugger: one beam aura step and one ore step now, without waiting for the timers.</summary>
		public static void DebugStep()
		{
			if (Main.netMode == NetmodeID.MultiplayerClient || !AuraSystem.IsReady)
				return;
			Rebuild();
			Boost();
			OreRegrowth.Step(beams);
		}

		/// <summary>One aura step: lift the cells under a beam, let the others fall back. Uses AuraSystem.AddBase only (Common/Aura is read only for this group).</summary>
		private static void Boost()
		{
			AuraGrid g = AuraSystem.Grid;
			foreach (int idx in beamCells) {
				bonus.TryGetValue(idx, out int cur);
				if (cur >= MaxBoost)
					continue;
				bonus[idx] = cur + Lift(g, idx, Math.Min(BoostStep, MaxBoost - cur));
			}
			scratch.Clear();
			foreach (int idx in bonus.Keys)
				if (!beamCells.Contains(idx))
					scratch.Add(idx);
			foreach (int idx in scratch) {
				int cur = bonus[idx];
				int give = Math.Min(BoostStep, cur);
				int left = cur + Lift(g, idx, -give);
				if (left <= 0)
					bonus.Remove(idx);
				else
					bonus[idx] = left;
			}
		}

		/// <summary>AddBase on a cell by index; returns the change that really happened (the grid clamps to 0..1000).</summary>
		private static int Lift(AuraGrid g, int idx, int delta)
		{
			int cx = idx % g.Width, cy = idx / g.Width;
			int before = g.Base[idx];
			AuraSystem.AddBase(cx, cy, delta);
			return g.Base[idx] - before;
		}

		// ---------- save ----------

		public const string SaveKey = "m3a.tuning";
		public const int SaveVersion = 1;

		public override void SaveWorldData(TagCompound tag)
		{
			if (bonus.Count == 0)
				return;
			ArcaneSave.Write(tag, SaveKey, SaveVersion, t => {
				var idx = new int[bonus.Count];
				var val = new int[bonus.Count];
				int n = 0;
				foreach (KeyValuePair<int, int> kv in bonus) {
					idx[n] = kv.Key;
					val[n] = kv.Value;
					n++;
				}
				t["idx"] = idx;
				t["val"] = val;
			});
		}

		public override void LoadWorldData(TagCompound tag)
		{
			bonus.Clear();
			ArcaneSave.Read(tag, SaveKey, SaveVersion, t => {
				int[] idx = t.GetIntArray("idx"), val = t.GetIntArray("val");
				for (int i = 0; i < idx.Length && i < val.Length; i++) {
					if (idx[i] < 0 || val[i] <= 0)
						continue;
					bonus[idx[i]] = Math.Min(val[i], MaxBoost);
				}
			});
		}
	}
}
