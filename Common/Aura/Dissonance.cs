using System;
using System.Collections.Generic;
using System.IO;
using ArcaneResonance.Common.Net;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Common.Aura
{
	/// <summary>What added dissonance (chosen-design 3.3: casting, alchemy and rites all pollute).</summary>
	public enum DissonanceSource : byte
	{
		Spell,
		Alchemy,
		Rite,
		Other,
	}

	/// <summary>
	/// The dissonance layer for every line (plan.md 2.2 #5).
	///   read: <see cref="Get"/>, <see cref="IsDiscordTile"/>, <see cref="Protected"/>;
	///   write: <see cref="Pollute"/>. On the server / in single player it adds at once. On a client it is summed per cell and
	///   sent once a second (core message <see cref="ArcaneMessageType.DissonanceReport"/>); the server clamps each report.
	/// C1 (M2 R2): the discord tiles are registered and <see cref="Protected"/> is set by Content.World.DiscordLand
	/// (beds, pylons, town NPC homes, purification circles, 25 tiles). Server clamps: 60 per cell, 32 cells, 240 in total
	/// per report, one report per player per 45 ticks, only cells within 4 of the reporter. Clients send nothing while
	/// dissonance is off; cells past the first 32 wait for the next report.
	/// shortcut: <see cref="DissonanceSource"/> is not weighted yet; every source adds its amount as given.
	/// </summary>
	public sealed class Dissonance : ModSystem
	{
		/// <summary>Most dissonance one report may add to one cell.</summary>
		public const int MaxPerReport = 60;
		/// <summary>Most cells in one report.</summary>
		public const int MaxCellsPerReport = 32;
		private const int ReportTicks = 60;

		private static readonly HashSet<int> discordTiles = new();
		private static readonly Dictionary<Point, int> pending = new();
		private static Func<Point, bool> protector = _ => false;
		private static int timer;

		public static ushort Get(Point cell) => AuraSystem.GetDissonance(cell.X, cell.Y);

		/// <summary>C1 registers its discord-land tiles (Func: tile types exist only after load).</summary>
		public static void RegisterDiscordTile(int tileType) => discordTiles.Add(tileType);

		public static bool IsDiscordTile(int tileType) => discordTiles.Contains(tileType);

		/// <summary>C1 sets the protection rule (beds, pylons, town houses, purify circles within 25 tiles).</summary>
		public static void SetProtector(Func<Point, bool> isProtected) => protector = isProtected ?? (_ => false);

		/// <summary>True when discord land must not convert this tile (chosen-design 8.2).</summary>
		public static bool Protected(Point tile) => protector(tile);

		/// <summary>Adds dissonance where something polluting happened. Any side; amount is clamped.</summary>
		public static void Pollute(Vector2 world, DissonanceSource src, int amount)
		{
			// The server config is synced to clients, so a client with dissonance off sends nothing (C1).
			if (amount <= 0 || !AuraSystem.DissonanceEnabled)
				return;
			Point cell = AuraGrid.CellOfWorld(world);
			if (Main.netMode != NetmodeID.MultiplayerClient) {
				AuraSystem.AddDissonance(cell.X, cell.Y, Math.Min(amount, MaxPerReport));
				return;
			}
			pending.TryGetValue(cell, out int sum);
			pending[cell] = Math.Min(sum + amount, MaxPerReport);
		}

		/// <summary>Most dissonance one report may add over all its cells (C1: 4 full cells).</summary>
		public const int MaxTotalPerReport = MaxPerReport * 4;

		/// <summary>Fewest ticks between two accepted reports from one player (a client reports every 60).</summary>
		public const int MinReportGap = 45;

		private static readonly uint[] lastReport = new uint[Main.maxPlayers];
		private static readonly List<Point> sentCells = new();

		public override void OnModLoad() =>
			ArcaneNet.Register(ArcaneMessageType.DissonanceReport, NetReceiver.Server, HandleReport);

		public override void Unload()
		{
			discordTiles.Clear();
			pending.Clear();
			protector = _ => false;
		}

		public override void ClearWorld()
		{
			pending.Clear();
			Array.Clear(lastReport);
		}

		public override void PostUpdatePlayers()
		{
			if (Main.netMode != NetmodeID.MultiplayerClient || ++timer < ReportTicks)
				return;
			timer = 0;
			if (pending.Count == 0)
				return;
			ModPacket p = ArcaneNet.Start(ArcaneMessageType.DissonanceReport);
			int n = Math.Min(pending.Count, MaxCellsPerReport);
			p.Write((byte)n);
			sentCells.Clear();
			foreach (var kv in pending) {
				if (sentCells.Count >= n)
					break;
				p.Write((short)kv.Key.X);
				p.Write((short)kv.Key.Y);
				p.Write((byte)kv.Value);
				sentCells.Add(kv.Key);
			}
			p.Send();
			// Cells past the first 32 wait for the next report instead of being lost (C1).
			foreach (Point c in sentCells)
				pending.Remove(c);
		}

		private static void HandleReport(BinaryReader r, int from)
		{
			int n = Math.Min((int)r.ReadByte(), MaxCellsPerReport);
			bool ok = from >= 0 && from < Main.maxPlayers && Main.player[from].active;
			// One report per second per player: a modified client cannot flood the layer by sending faster (C1).
			if (ok && lastReport[from] != 0 && Main.GameUpdateCount - lastReport[from] < MinReportGap)
				ok = false;
			if (ok)
				lastReport[from] = Main.GameUpdateCount;
			int total = 0;
			for (int i = 0; i < n; i++) {
				int cx = r.ReadInt16(), cy = r.ReadInt16();
				int amount = Math.Min((int)r.ReadByte(), MaxPerReport);
				if (!ok)
					continue;
				// Only cells near the reporting player count (an untrusted client cannot pollute far away).
				Point near = AuraGrid.CellOfWorld(Main.player[from].Center);
				if (Math.Abs(near.X - cx) > 4 || Math.Abs(near.Y - cy) > 4)
					continue;
				amount = Math.Min(amount, MaxTotalPerReport - total);
				if (amount <= 0)
					continue; // keep reading: the packet must be read to its end
				total += amount;
				AuraSystem.AddDissonance(cx, cy, amount);
			}
		}
	}
}
