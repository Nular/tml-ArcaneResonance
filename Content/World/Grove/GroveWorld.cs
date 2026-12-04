using System;
using System.Collections.Generic;
using System.IO;
using ArcaneResonance.Common.Aura;
using ArcaneResonance.Common.Configs;
using ArcaneResonance.Common.Net;
using ArcaneResonance.Common.Save;
using ArcaneResonance.Common.World;
using ArcaneResonance.Content.Ritual.Purify;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArcaneResonance.Content.World.Grove
{
	/// <summary>Grove messages (round3-plan 0-7: 200-201).</summary>
	public enum GroveMsg : byte
	{
		/// <summary>Server -> nearby clients: which tiles the altar just converted, for the leaf burst.</summary>
		GrowFx = 200,
	}

	/// <summary>
	/// The world side of the 奥术林地 (round3-plan 2.4 T2-B). Server / single player owns everything here; clients only get tiles
	/// (SendTileSquare), altars (TileEntitySharing) and one FX packet.
	///
	/// Growth (<see cref="Step"/>, called by <see cref="GroveAltarTE.Update"/>): every <see cref="BatchInterval"/> ticks one altar converts up to
	/// <see cref="BatchTiles"/> tiles and walls in one 8x8 window inside its reached disk, then one SendTileSquare. At most one batch per tick in
	/// the whole world (several altars take turns). The disk grows by 1 tile after <see cref="MissLimit"/> empty batches in a row, up to the
	/// server setting ArcaneGroveRadius (20~80), so a grove stops by itself: it never becomes a fourth spreading biome.
	/// Converts only natural blocks: grass, stone, dirt (and corruption / crimson versions; hallowed ones only with PurifyHallow on), natural
	/// walls. Never a tile behind a house wall, never a tile that carries something other than a cuttable plant (furniture, chest, herb, tree).
	/// Setting: AllowWorldChanges off = no growth (already converted blocks stay).
	///
	/// Resisting the vanilla biomes: <see cref="PostSetupContent"/> adds a conversion delegate to every vanilla tile and wall type for
	/// the Corruption, Hallow and Crimson conversions; inside an altar's reached disk it answers "do not convert" (see docs/dev/m3/t2-b.md for
	/// the decompiled hooks). The grove blocks themselves are modded types that no vanilla table lists, so nothing converts them.
	///
	/// Reverting: <see cref="QueueRevert"/> swaps grove blocks back to their originals, a few rows per tick. A new purification circle
	/// (<see cref="PurifyWorld.Points"/>) queues one for its radius automatically.
	///
	/// Aura: the first time a 32x32 aura cell gets a grove block, its natural level rises by <see cref="AuraBoost"/> (AuraSystem.AddBase, the cell
	/// stays raised for good, like the blocks). The set of raised cells is saved as world key c.grove v1.
	/// </summary>
	public sealed class GroveWorld : ModSystem
	{
		public const int SaveVersion = 1;
		public const int BatchInterval = 15;
		public const int BatchTiles = 8;
		public const int Window = 8;
		public const int MissLimit = 12;
		public const int AuraBoost = 200;
		public const int RevertRowsPerTick = 4;
		public const int MaxRevertJobs = 8;
		public const int MaxRevertRadius = 80;
		private const int WatchTicks = 60;
		private const float FxRange = 150 * 16f;
		private const int FxMax = 12;

		private static int groveGrass, groveStone, groveLeaf, groveWall;
		private static bool[] naturalWall = Array.Empty<bool>();
		private static readonly HashSet<int> boosted = new();
		private static readonly List<Point> changed = new();
		private static readonly List<RevertJob> jobs = new();
		private static readonly HashSet<Point> knownCircles = new();
		private static uint workTick = uint.MaxValue;
		private static int watchTimer;
		private static bool watching;

		/// <summary>Debugger: while above 0 the altars convert a batch every tick, 6 times as many tiles (hand tests only).</summary>
		public static int FastTicks;

		private struct RevertJob
		{
			public Point Center;
			public int Radius;
			public int Cursor;
		}

		public static int PendingReverts => jobs.Count;

		public static int BoostedCells => boosted.Count;

		// ---------- load ----------

		public override void OnModLoad()
		{
			ArcaneNet.Register(GroveMsg.GrowFx, NetReceiver.Client, HandleFx);
			GroveQuery.SetProvider(InGroveTile);
			AuraSystem.Seeded += ReapplyBoost;
		}

		public override void PostSetupContent()
		{
			groveGrass = ModContent.TileType<GroveGrassTile>();
			groveStone = ModContent.TileType<GroveStoneTile>();
			groveLeaf = ModContent.TileType<GroveLeafTile>();
			groveWall = ModContent.WallType<GroveWall>();

			naturalWall = new bool[WallLoader.WallCount];
			foreach (int w in new int[] {
				WallID.DirtUnsafe, WallID.DirtUnsafe1, WallID.DirtUnsafe2, WallID.DirtUnsafe3, WallID.DirtUnsafe4,
				WallID.CaveUnsafe, WallID.Cave2Unsafe, WallID.Cave3Unsafe, WallID.Cave4Unsafe, WallID.Cave5Unsafe, WallID.Cave6Unsafe,
				WallID.Cave7Unsafe, WallID.Cave8Unsafe, WallID.CaveWall, WallID.CaveWall2, WallID.GrassUnsafe, WallID.FlowerUnsafe,
				WallID.EbonstoneUnsafe, WallID.CorruptGrassUnsafe, WallID.CrimstoneUnsafe, WallID.CrimsonGrassUnsafe,
			})
				naturalWall[w] = true;

			// The hook vanilla gives for spreading biomes: TileLoader.Convert / WallLoader.Convert run every registered delegate of the
			// tile type; one that returns false stops the vanilla conversion of that tile. SpreadInfectionToNearbyTile, the hardmode
			// stripe and the Clentaminator all go through them (SpreadGrass is the one path that does not; see the report).
			foreach (int conversion in new[] { BiomeConversionID.Corruption, BiomeConversionID.Hallow, BiomeConversionID.Crimson }) {
				for (int t = 0; t < TileID.Count; t++)
					TileLoader.RegisterConversion(t, conversion, AllowTileConversion);
				for (int w = 1; w < WallID.Count; w++)
					WallLoader.RegisterConversion(w, conversion, AllowWallConversion);
			}
		}

		public override void Unload()
		{
			GroveQuery.SetProvider(null);
			GroveText.Reset();
			naturalWall = Array.Empty<bool>();
			groveGrass = groveStone = groveLeaf = groveWall = 0;
		}

		public override void ClearWorld()
		{
			boosted.Clear();
			changed.Clear();
			jobs.Clear();
			knownCircles.Clear();
			watching = false;
			watchTimer = 0;
			workTick = uint.MaxValue;
			FastTicks = 0;
			GroveAltarTE.ForgetAll();
		}

		/// <summary>Vanilla asks "may this tile convert?": not inside a growing grove.</summary>
		private static bool AllowTileConversion(int i, int j, int type, int conversionType) => !GroveAltarTE.Covers(i, j);

		private static bool AllowWallConversion(int i, int j, int type, int conversionType) => !GroveAltarTE.Covers(i, j);

		// ---------- the question T2-C asks ----------

		private static bool InGroveTile(Point p)
		{
			if (!WorldGen.InWorld(p.X, p.Y, 1))
				return false;
			Tile t = Main.tile[p.X, p.Y];
			if (t.HasTile && IsGroveTile(t.TileType))
				return true;
			if (groveWall != 0 && t.WallType == groveWall)
				return true;
			return GroveAltarTE.Covers(p.X, p.Y);
		}

		public static bool IsGroveTile(int type) => type != 0 && (type == groveGrass || type == groveStone || type == groveLeaf);

		/// <summary>The vanilla block a grove block turns back into, or 0.</summary>
		public static int OriginalOf(int type) =>
			type == groveGrass ? TileID.Grass : type == groveStone ? TileID.Stone : type == groveLeaf ? TileID.Dirt : 0;

		/// <summary>The grove block a vanilla block becomes, or 0.</summary>
		private static int GroveOf(int type)
		{
			bool hallow = ArcaneServerConfig.Instance.PurifyHallow;
			switch (type) {
				case TileID.Stone:
				case TileID.Ebonstone:
				case TileID.Crimstone:
					return groveStone;
				case TileID.Grass:
				case TileID.CorruptGrass:
				case TileID.CrimsonGrass:
					return groveGrass;
				case TileID.Dirt:
					return groveLeaf;
				case TileID.Pearlstone:
					return hallow ? groveStone : 0;
				case TileID.HallowedGrass:
					return hallow ? groveGrass : 0;
				default:
					return 0;
			}
		}

		private static bool IsNaturalWall(int wall)
		{
			if (wall <= 0 || wall >= naturalWall.Length || Main.wallHouse[wall])
				return false;
			return naturalWall[wall] || ArcaneServerConfig.Instance.PurifyHallow && (wall == WallID.HallowedGrassUnsafe || wall == WallID.PearlstoneBrickUnsafe);
		}

		// ---------- growth (server / single player) ----------

		/// <summary>One altar's turn. Called every tick from <see cref="GroveAltarTE.Update"/>.</summary>
		internal static void Step(GroveAltarTE te)
		{
			if (te.Radius < GroveAltarTE.BaseRadius) {
				te.Radius = GroveAltarTE.BaseRadius;
				te.Sync();
			}
			if (groveGrass == 0 || !ArcaneServerConfig.Instance.AllowWorldChanges || !GroveAltarTE.IsActive(te))
				return;
			if (++te.Timer < (FastTicks > 0 ? 1 : BatchInterval) || workTick == Main.GameUpdateCount)
				return; // not yet, or another altar had this tick: try again next tick
			te.Timer = 0;
			workTick = Main.GameUpdateCount;

			int radius = te.Radius;
			double dist = Main.rand.NextBool() ? radius - Main.rand.Next(Math.Min(radius, 8)) : Math.Sqrt(Main.rand.NextDouble()) * radius;
			double angle = Main.rand.NextDouble() * Math.PI * 2.0;
			int x0 = te.Middle.X + (int)(Math.Cos(angle) * dist) - Window / 2;
			int y0 = te.Middle.Y + (int)(Math.Sin(angle) * dist) - Window / 2;
			int start = Main.rand.Next(Window * Window);
			int budget = FastTicks > 0 ? BatchTiles * 6 : BatchTiles;
			changed.Clear();
			for (int k = 0; k < Window * Window && budget > 0; k++) {
				int n = (start + k) % (Window * Window);
				int x = x0 + n % Window, y = y0 + n / Window;
				int dx = x - te.Middle.X, dy = y - te.Middle.Y;
				if (dx * dx + dy * dy > radius * radius)
					continue;
				budget -= ConvertAt(x, y);
			}

			if (changed.Count > 0)
				te.Miss = 0;
			else if (++te.Miss >= MissLimit && radius < GroveAltarTE.MaxRadius) {
				te.Miss = 0;
				te.Radius = radius + 1;
				te.Sync();
			}
			Flush();
		}

		/// <summary>Converts the block and the wall at one tile when they qualify. Returns how many things changed (0~2).</summary>
		private static int ConvertAt(int x, int y)
		{
			if (!WorldGen.InWorld(x, y, 10))
				return 0;
			Tile t = Main.tile[x, y];
			int done = 0;
			if (t.HasTile && !t.IsActuated) {
				int to = GroveOf(t.TileType);
				if (to > 0 && CanConvertTile(x, y, t)) {
					t.TileType = (ushort)to;
					WorldGen.SquareTileFrame(x, y, true);
					done++;
				}
			}
			if (IsNaturalWall(t.WallType)) {
				t.WallType = (ushort)groveWall;
				WorldGen.SquareWallFrame(x, y, true);
				done++;
			}
			if (done > 0) {
				changed.Add(new Point(x, y));
				Boost(x, y);
			}
			return done;
		}

		/// <summary>Same "never convert" list as the discord land: house walls and anything but a cuttable plant standing on top.</summary>
		private static bool CanConvertTile(int x, int y, Tile t)
		{
			if (t.WallType != WallID.None && Main.wallHouse[t.WallType])
				return false;
			Tile above = Main.tile[x, y - 1];
			return !(above.HasTile && Main.tileFrameImportant[above.TileType] && !Main.tileCut[above.TileType]);
		}

		private static void Boost(int x, int y)
		{
			AuraGrid g = AuraSystem.Grid;
			if (g == null)
				return;
			Point c = AuraGrid.CellOfTile(x, y);
			if (g.InBounds(c.X, c.Y) && boosted.Add(g.Index(c.X, c.Y)))
				AuraSystem.AddBase(c.X, c.Y, AuraBoost);
		}

		/// <summary>The aura grid was seeded afresh from tiles (an old or rebuilt grid): put the grove cells back on their raised level.</summary>
		private static void ReapplyBoost()
		{
			AuraGrid g = AuraSystem.Grid;
			if (g == null)
				return;
			foreach (int idx in boosted)
				if (idx >= 0 && idx < g.Aura.Length)
					AuraSystem.AddBase(idx % g.Width, idx / g.Width, AuraBoost);
		}

		// ---------- reverting (purification) ----------

		/// <summary>Server / single player: swap grove blocks and walls back within radius tiles of center, a few rows per tick. Not saved (shortcut).</summary>
		public static void QueueRevert(Point center, int radius)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;
			radius = Math.Clamp(radius, 1, MaxRevertRadius);
			if (jobs.Count >= MaxRevertJobs)
				jobs.RemoveAt(0);
			jobs.Add(new RevertJob { Center = center, Radius = radius });
		}

		public override void PostUpdateWorld()
		{
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;
			if (FastTicks > 0)
				FastTicks--;
			if (++watchTimer >= WatchTicks) {
				watchTimer = 0;
				WatchPurification();
			}
			if (jobs.Count > 0 && groveGrass != 0)
				RunRevert();
		}

		/// <summary>A purification circle that appeared since the last look reverts the grove inside its radius (the circle stays; so it keeps a stubborn altar from regrowing it only if the altar is mined first).</summary>
		private static void WatchPurification()
		{
			IReadOnlyList<Point> now = PurifyWorld.Points;
			foreach (Point p in now) {
				if (knownCircles.Add(p) && watching)
					QueueRevert(new Point(p.X + 1, p.Y + 1), PurifyRite.Radius);
			}
			knownCircles.RemoveWhere(p => !Contains(now, p));
			watching = true;
		}

		private static bool Contains(IReadOnlyList<Point> list, Point p)
		{
			for (int i = 0; i < list.Count; i++)
				if (list[i] == p)
					return true;
			return false;
		}

		private static void RunRevert()
		{
			RevertJob job = jobs[0];
			int side = job.Radius * 2 + 1;
			int end = Math.Min(job.Cursor + side * RevertRowsPerTick, side * side);
			int budget = BatchTiles;
			changed.Clear();
			int i = job.Cursor;
			for (; i < end && budget > 0; i++) {
				int dx = i % side - job.Radius, dy = i / side - job.Radius;
				if (dx * dx + dy * dy > job.Radius * job.Radius)
					continue;
				int x = job.Center.X + dx, y = job.Center.Y + dy;
				if (!WorldGen.InWorld(x, y, 10))
					continue;
				Tile t = Main.tile[x, y];
				bool did = false;
				int back = t.HasTile ? OriginalOf(t.TileType) : 0;
				if (back > 0) {
					t.TileType = (ushort)back;
					WorldGen.SquareTileFrame(x, y, true);
					did = true;
				}
				if (t.WallType == groveWall && groveWall != 0) {
					// The exact vanilla wall is not kept (shortcut): shallow ground gets the dirt wall, deep ground the cave wall.
					t.WallType = (ushort)(y < Main.rockLayer ? WallID.DirtUnsafe : WallID.CaveUnsafe);
					WorldGen.SquareWallFrame(x, y, true);
					did = true;
				}
				if (did) {
					changed.Add(new Point(x, y));
					budget--;
				}
			}
			job.Cursor = i;
			if (job.Cursor >= side * side)
				jobs.RemoveAt(0);
			else
				jobs[0] = job;
			Flush();
		}

		// ---------- sync ----------

		/// <summary>One SendTileSquare over this tick's changes (plus a 1-tile border for the neighbours' frames), and the FX packet.</summary>
		private static void Flush()
		{
			if (changed.Count == 0)
				return;
			int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
			foreach (Point p in changed) {
				minX = Math.Min(minX, p.X);
				minY = Math.Min(minY, p.Y);
				maxX = Math.Max(maxX, p.X);
				maxY = Math.Max(maxY, p.Y);
			}
			minX = Math.Max(0, minX - 1);
			minY = Math.Max(0, minY - 1);
			maxX = Math.Min(Main.maxTilesX - 1, maxX + 1);
			maxY = Math.Min(Main.maxTilesY - 1, maxY + 1);
			if (Main.netMode == NetmodeID.Server) {
				NetMessage.SendTileSquare(-1, minX, minY, maxX - minX + 1, maxY - minY + 1);
				SendFx(minX, minY);
			}
			else
				GroveFx.PlayGrow(changed);
			changed.Clear();
		}

		private static void SendFx(int baseX, int baseY)
		{
			var mid = new Vector2(changed[0].X * 16, changed[0].Y * 16);
			int sent = Math.Min(changed.Count, FxMax);
			for (int who = 0; who < Main.maxPlayers; who++) {
				Player pl = Main.player[who];
				if (!pl.active || pl.Distance(mid) > FxRange)
					continue;
				ModPacket p = ArcaneNet.Start(GroveMsg.GrowFx);
				p.Write((short)baseX);
				p.Write((short)baseY);
				p.Write((byte)sent); // the count sent is the count written: an unread tail is a read underflow
				for (int c = 0; c < sent; c++) {
					p.Write((byte)Math.Clamp(changed[c].X - baseX, 0, 255));
					p.Write((byte)Math.Clamp(changed[c].Y - baseY, 0, 255));
				}
				p.Send(toClient: who);
			}
		}

		private static readonly List<Point> fxBuffer = new();

		private static void HandleFx(BinaryReader r, int from)
		{
			int bx = r.ReadInt16(), by = r.ReadInt16();
			int n = Math.Min((int)r.ReadByte(), FxMax);
			fxBuffer.Clear();
			for (int i = 0; i < n; i++)
				fxBuffer.Add(new Point(bx + r.ReadByte(), by + r.ReadByte()));
			GroveFx.PlayGrow(fxBuffer);
		}

		// ---------- save ----------

		public override void SaveWorldData(TagCompound tag)
		{
			if (boosted.Count == 0)
				return;
			ArcaneSave.Write(tag, "c.grove", SaveVersion, t => {
				var cells = new int[boosted.Count];
				boosted.CopyTo(cells);
				t["cells"] = cells;
			});
		}

		public override void LoadWorldData(TagCompound tag) =>
			ArcaneSave.Read(tag, "c.grove", SaveVersion, t => {
				boosted.Clear();
				foreach (int idx in t.GetIntArray("cells"))
					if (idx >= 0)
						boosted.Add(idx);
			});
	}

	/// <summary>Texts of the grove that code reads directly. Keys sit under Mods.ArcaneResonance.M3B.* (Localization/*_Mods.ArcaneResonance.M3B.hjson).</summary>
	internal static class GroveText
	{
		private static LocalizedText hover;

		/// <summary>"Grove: {0} / {1} tiles" for the altar's cursor line.</summary>
		public static LocalizedText Hover => hover ??= Get("Altar.Hover", "Grove: {0} / {1} tiles");

		public static LocalizedText Get(string key, string fallback) =>
			ModContent.GetInstance<ArcaneResonance>().GetLocalization("M3B." + key, () => fallback);

		internal static void Reset() => hover = null;
	}
}
