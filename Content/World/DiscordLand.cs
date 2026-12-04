using System;
using System.Collections.Generic;
using System.IO;
using ArcaneResonance.Common.Aura;
using ArcaneResonance.Common.Configs;
using ArcaneResonance.Common.Net;
using ArcaneResonance.Common.Save;
using ArcaneResonance.Content.Ritual.Purify;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArcaneResonance.Content.World
{
	/// <summary>C1 messages (plan.md 2.4: 137-160).</summary>
	public enum DiscordMsg : byte
	{
		/// <summary>Server -> nearby clients: which tiles just turned discord or back, for the burst FX.</summary>
		LandFx = 137,

		/// <summary>Server -> nearby clients: a purification rite finished here (the expanding wave FX).</summary>
		PurifyWave = 138,
	}

	/// <summary>
	/// Discord land (不谐地), the M2 mild tier (plan.md 4.2 C1, chosen-design 8.2, plan-review 1.5 / 5.1 / 5.2). Server / single player.
	///   whitelist   stone, dirt, sand, snow; each maps to one discord block (<see cref="DiscordTileBase"/>), so purifying swaps back;
	///   where       only inside aura cells whose dissonance is at least <see cref="MildThreshold"/>; never across a cell (no spread);
	///   never       tiles behind a house wall, tiles carrying furniture or a chest, tiles within 25 of a bed, pylon, town NPC
	///               home or purification circle (<see cref="DiscordProtection"/>);
	///   speed       one batch per <see cref="BatchInterval"/> ticks in one 8x8 window, at most <see cref="MaxTilesPerTick"/> tiles
	///               per tick for converting and restoring together; each batch is one NetMessage.SendTileSquare;
	///   settings    DiscordLand Off = nothing converts (restoring still runs); AllowWorldChanges off or Dissonance off = no
	///               new conversion.
	/// Restoring (purification) runs as jobs: a circle scanned a few rows per tick, discord blocks swapped back.
	/// M3 T2-C (round3-plan 2.4, chosen-design 8.2):
	///   spread     Standard only: a discord block picked by the vanilla random tile update (<see cref="DiscordSpread"/>) queues its neighbours here
	///              (<see cref="QueueSpread"/>), drained a few tiles per tick like a conversion batch. Needs hardmode (nothing spreads before the Wall
	///              of Flesh), the same settings as converting, and the same "never" list plus <see cref="DiscordProtection.IsShielded"/> (towers, grove altars, groves);
	///   purify     after Plantera (<see cref="NPC.downedPlantBoss"/>) a purification circle reaches twice as far (<see cref="PurifyRadius"/>).
	/// shortcut: the spread covers the 4 whitelisted blocks only (stone, dirt, sand, snow); grass, mud and ice get discord blocks when art for them exists.	/// </summary>
	public sealed class DiscordLand : ModSystem
	{
		public const int MildThreshold = 800;
		public const int MaxTilesPerTick = 8;
		public const int BatchInterval = 20;
		public const int Window = 8;
		public const int MaxJobs = 16;
		/// <summary>Twice the purification rite's 40 (the high-tier purification after Plantera).</summary>
		public const int MaxRestoreRadius = 80;
		/// <summary>Most tiles waiting to be converted by the spread; extra picks are dropped (the random update will pick again).</summary>
		public const int MaxSpreadQueue = 96;
		public const int RestoreRowsPerTick = 4;
		public const int SaveVersion = 1;
		private const int ScanInterval = 60;
		private const float FxRange = 150 * 16f;

		private static int[] toDiscord = Array.Empty<int>();
		private static int[] toOriginal = Array.Empty<int>();
		private static readonly List<int> hot = new();
		private static readonly List<RestoreJob> jobs = new();
		private static readonly List<Point> changed = new();
		private static readonly Queue<Point> spreadQueue = new();
		private static int scanTimer, batchTimer, cursor;

		private struct RestoreJob
		{
			public Point Center;
			public int Radius;
			/// <summary>Next tile to look at, row-major inside the (2R+1)^2 square.</summary>
			public int Cursor;
		}

		/// <summary>Cells at or above the mild threshold, refreshed once a second (server / single player).</summary>
		public static int HotCells => hot.Count;

		public static int PendingRestores => jobs.Count;

		public override void OnModLoad()
		{
			Dissonance.SetProtector(DiscordProtection.IsProtected);
			ArcaneNet.Register(DiscordMsg.LandFx, NetReceiver.Client, HandleFx);
		}

		public override void PostSetupContent()
		{
			toDiscord = new int[TileLoader.TileCount];
			toOriginal = new int[TileLoader.TileCount];
			foreach (ModTile t in ModContent.GetContent<ModTile>()) {
				if (t is not DiscordTileBase d || d.Mod != Mod)
					continue;
				toDiscord[d.Original] = d.Type;
				toOriginal[d.Type] = d.Original;
				Dissonance.RegisterDiscordTile(d.Type);
			}
		}

		public override void Unload()
		{
			toDiscord = Array.Empty<int>();
			toOriginal = Array.Empty<int>();
			hot.Clear();
			jobs.Clear();
			spreadQueue.Clear();
		}

		public override void ClearWorld()
		{
			hot.Clear();
			jobs.Clear();
			changed.Clear();
			spreadQueue.Clear();
			scanTimer = batchTimer = cursor = 0;
			DiscordProtection.Invalidate();
		}

		/// <summary>The discord block for a whitelisted tile, or 0.</summary>
		public static int DiscordOf(int tileType) => tileType >= 0 && tileType < toDiscord.Length ? toDiscord[tileType] : 0;

		/// <summary>The original block of a discord block, or 0.</summary>
		public static int OriginalOf(int tileType) => tileType >= 0 && tileType < toOriginal.Length ? toOriginal[tileType] : 0;

		/// <summary>The radius a purification circle of this base radius really reaches: doubled once Plantera is down (chosen-design 8.2 "世纪花后解锁高阶净化"), else unchanged.</summary>
		public static int PurifyRadius(int baseRadius) => NPC.downedPlantBoss ? baseRadius * 2 : baseRadius;

		/// <summary>
		/// Server / single player: swap discord blocks back within radius tiles of center, a few rows per tick. The radius goes through
		/// <see cref="PurifyRadius"/> here, so the purification rite (40) reaches 80 after Plantera without its own code changing; the aura cells in
		/// the extra ring lose the rite's <see cref="PurifyRite.Calm"/> too, so the next conversion pass does not take the blocks straight back.
		/// The rite's own calm loop and wave FX still use 40 (integration: read <see cref="PurifyRadius"/> there; the wave FX clamps at 60).
		/// </summary>
		public static void QueueRestore(Point center, int radius)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return;
			int baseRadius = radius;
			radius = Math.Clamp(PurifyRadius(radius), 1, MaxRestoreRadius);
			if (radius > baseRadius && AuraSystem.Grid != null) {
				Point o0 = AuraGrid.CellOfTile(center.X - baseRadius, center.Y - baseRadius), o1 = AuraGrid.CellOfTile(center.X + baseRadius, center.Y + baseRadius);
				Point c0 = AuraGrid.CellOfTile(center.X - radius, center.Y - radius), c1 = AuraGrid.CellOfTile(center.X + radius, center.Y + radius);
				for (int cx = c0.X; cx <= c1.X; cx++)
					for (int cy = c0.Y; cy <= c1.Y; cy++)
						if (cx < o0.X || cx > o1.X || cy < o0.Y || cy > o1.Y)
							AuraSystem.AddDissonance(cx, cy, -PurifyRite.Calm);
			}
			if (jobs.Count >= MaxJobs)
				jobs.RemoveAt(0);
			jobs.Add(new RestoreJob { Center = center, Radius = radius });
		}

		public override void PostUpdateWorld()
		{
			if (Main.netMode == NetmodeID.MultiplayerClient || toDiscord.Length == 0)
				return;
			if (RunRestore())
				return; // a restore batch used this tick's packet; converting waits a tick
			if (!RunConvert())
				RunSpread();
		}

		// ---------- spread (Standard) ----------

		/// <summary>
		/// Server / single player, from <see cref="DiscordSpread"/>: the discord block at <paramref name="source"/> was picked by the random tile update; queue the
		/// 8 neighbours that may turn discord. They are checked again when drained, because a bed or an altar may appear in between.
		/// </summary>
		public static void QueueSpread(Point source)
		{
			if (!SpreadAllowed())
				return;
			for (int dx = -1; dx <= 1; dx++) {
				for (int dy = -1; dy <= 1; dy++) {
					if ((dx != 0 || dy != 0) && spreadQueue.Count < MaxSpreadQueue && CanConvert(source.X + dx, source.Y + dy, out _))
						spreadQueue.Enqueue(new Point(source.X + dx, source.Y + dy));
				}
			}
		}

		/// <summary>Standard setting, after the Wall of Flesh, and the same switches as converting.</summary>
		public static bool SpreadAllowed()
		{
			var cfg = ArcaneServerConfig.Instance;
			return cfg.DiscordLand == DiscordLandMode.Standard && Main.hardMode && cfg.AllowWorldChanges && AuraSystem.DissonanceEnabled
				&& Main.netMode != NetmodeID.MultiplayerClient && toDiscord.Length > 0;
		}

		private static void RunSpread()
		{
			if (spreadQueue.Count == 0)
				return;
			if (!SpreadAllowed()) {
				spreadQueue.Clear();
				return;
			}
			int budget = MaxTilesPerTick;
			changed.Clear();
			while (budget > 0 && spreadQueue.Count > 0) {
				Point p = spreadQueue.Dequeue();
				if (!CanConvert(p.X, p.Y, out int to))
					continue;
				SetTile(p.X, p.Y, to);
				budget--;
			}
			Flush(purify: false);
		}

		// ---------- restore ----------

		private static bool RunRestore()
		{
			if (jobs.Count == 0)
				return false;
			RestoreJob job = jobs[0];
			int side = job.Radius * 2 + 1;
			int end = Math.Min(job.Cursor + side * RestoreRowsPerTick, side * side);
			int budget = MaxTilesPerTick;
			changed.Clear();
			int i = job.Cursor;
			for (; i < end && budget > 0; i++) {
				int dx = i % side - job.Radius, dy = i / side - job.Radius;
				if (dx * dx + dy * dy > job.Radius * job.Radius)
					continue;
				int x = job.Center.X + dx, y = job.Center.Y + dy;
				if (!WorldGen.InWorld(x, y, 2))
					continue;
				Tile t = Main.tile[x, y];
				int back = t.HasTile ? OriginalOf(t.TileType) : 0;
				if (back <= 0)
					continue;
				SetTile(x, y, back);
				budget--;
			}
			job.Cursor = i;
			if (job.Cursor >= side * side)
				jobs.RemoveAt(0);
			else
				jobs[0] = job;
			return Flush(purify: true);
		}

		// ---------- convert ----------

		/// <summary>True when this tick sent a conversion batch (so the spread waits a tick).</summary>
		private static bool RunConvert()
		{
			var cfg = ArcaneServerConfig.Instance;
			if (cfg.DiscordLand == DiscordLandMode.Off || !cfg.AllowWorldChanges || !AuraSystem.DissonanceEnabled || AuraSystem.Grid == null)
				return false;
			if (++scanTimer >= ScanInterval) {
				scanTimer = 0;
				RebuildHot();
			}
			if (hot.Count == 0 || ++batchTimer < BatchInterval)
				return false;
			batchTimer = 0;
			AuraGrid g = AuraSystem.Grid;
			int idx = hot[cursor++ % hot.Count];
			if (cursor >= hot.Count)
				cursor = 0;
			if (idx >= g.Dissonance.Length || g.Dissonance[idx] < MildThreshold)
				return false;
			int cx = idx % g.Width, cy = idx / g.Width;
			int x0 = cx * AuraGrid.CellSize + Main.rand.Next(AuraGrid.CellSize - Window + 1);
			int y0 = cy * AuraGrid.CellSize + Main.rand.Next(AuraGrid.CellSize - Window + 1);
			int start = Main.rand.Next(Window * Window);
			int budget = MaxTilesPerTick;
			changed.Clear();
			for (int k = 0; k < Window * Window && budget > 0; k++) {
				int n = (start + k) % (Window * Window);
				int x = x0 + n % Window, y = y0 + n / Window;
				if (!CanConvert(x, y, out int to))
					continue;
				SetTile(x, y, to);
				budget--;
			}
			return Flush(purify: false);
		}

		private static void RebuildHot()
		{
			hot.Clear();
			ushort[] d = AuraSystem.Grid.Dissonance;
			for (int i = 0; i < d.Length; i++)
				if (d[i] >= MildThreshold)
					hot.Add(i);
		}

		/// <summary>Whitelisted natural block that may turn discord now (chosen-design 8.2 "永不转化" list).</summary>
		private static bool CanConvert(int x, int y, out int to)
		{
			to = 0;
			if (!WorldGen.InWorld(x, y, 10))
				return false;
			Tile t = Main.tile[x, y];
			if (!t.HasTile || t.IsActuated)
				return false;
			to = DiscordOf(t.TileType);
			if (to <= 0)
				return false;
			if (t.WallType != WallID.None && Main.wallHouse[t.WallType])
				return false; // behind a placed house wall: a building, not natural ground
			Tile above = Main.tile[x, y - 1];
			if (above.HasTile && Main.tileFrameImportant[above.TileType])
				return false; // carries furniture, a chest, a pot or a plant
			return !DiscordProtection.IsShielded(new Point(x, y));
		}

		// ---------- tiles and sync ----------

		private static void SetTile(int x, int y, int type)
		{
			Tile t = Main.tile[x, y];
			t.TileType = (ushort)type;
			WorldGen.SquareTileFrame(x, y, true);
			changed.Add(new Point(x, y));
		}

		/// <summary>One SendTileSquare over this tick's changes (plus a 1-tile border for the neighbours' frames), and the FX packet.</summary>
		private static bool Flush(bool purify)
		{
			if (changed.Count == 0)
				return false;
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
				SendFx(minX, minY, purify);
			}
			else
				DiscordFx.PlayLand(changed, purify);
			changed.Clear();
			return true;
		}

		private static void SendFx(int baseX, int baseY, bool purify)
		{
			var mid = new Vector2(changed[0].X * 16, changed[0].Y * 16);
			for (int who = 0; who < Main.maxPlayers; who++) {
				Player pl = Main.player[who];
				if (!pl.active || pl.Distance(mid) > FxRange)
					continue;
				ModPacket p = ArcaneNet.Start(DiscordMsg.LandFx);
				p.Write(purify);
				p.Write((short)baseX);
				p.Write((short)baseY);
				// The handler reads at most FxMax points; the count sent must be the count written (M2-9: an unread tail is a read underflow).
				int sent = Math.Min(changed.Count, FxMax);
				p.Write((byte)sent);
				for (int ci = 0; ci < sent; ci++) {
					Point c = changed[ci];
					p.Write((byte)Math.Clamp(c.X - baseX, 0, 255));
					p.Write((byte)Math.Clamp(c.Y - baseY, 0, 255));
				}
				p.Send(toClient: who);
			}
		}

		private const int FxMax = 64;
		private static readonly List<Point> fxBuffer = new();

		private static void HandleFx(BinaryReader r, int from)
		{
			bool purify = r.ReadBoolean();
			int bx = r.ReadInt16(), by = r.ReadInt16();
			int n = Math.Min((int)r.ReadByte(), FxMax);
			fxBuffer.Clear();
			for (int i = 0; i < n; i++)
				fxBuffer.Add(new Point(bx + r.ReadByte(), by + r.ReadByte()));
			DiscordFx.PlayLand(fxBuffer, purify);
		}

		// ---------- save ----------

		public override void SaveWorldData(TagCompound tag)
		{
			if (jobs.Count == 0)
				return;
			ArcaneSave.Write(tag, "c.discord", SaveVersion, t => {
				var list = new List<TagCompound>();
				foreach (RestoreJob j in jobs)
					list.Add(new TagCompound { ["x"] = j.Center.X, ["y"] = j.Center.Y, ["r"] = j.Radius, ["at"] = j.Cursor });
				t["restore"] = list;
			});
		}

		public override void LoadWorldData(TagCompound tag) =>
			ArcaneSave.Read(tag, "c.discord", SaveVersion, t => {
				jobs.Clear();
				foreach (TagCompound j in t.GetList<TagCompound>("restore")) {
					if (jobs.Count >= MaxJobs)
						break;
					int radius = Math.Clamp(j.GetInt("r"), 1, MaxRestoreRadius);
					int side = radius * 2 + 1;
					jobs.Add(new RestoreJob {
						Center = new Point(Math.Clamp(j.GetInt("x"), 0, Main.maxTilesX - 1), Math.Clamp(j.GetInt("y"), 0, Main.maxTilesY - 1)),
						Radius = radius,
						Cursor = Math.Clamp(j.GetInt("at"), 0, side * side),
					});
				}
			});
	}
}
