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
	/// shortcut: R0a minimal body. C1 registers discord tiles, fills <see cref="Protected"/> (beds, pylons, town houses,
	/// purify circles, 25 tiles) and may tune the clamps.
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
			if (amount <= 0)
				return;
			Point cell = AuraGrid.CellOfWorld(world);
			if (Main.netMode != NetmodeID.MultiplayerClient) {
				AuraSystem.AddDissonance(cell.X, cell.Y, Math.Min(amount, MaxPerReport));
				return;
			}
			pending.TryGetValue(cell, out int sum);
			pending[cell] = Math.Min(sum + amount, MaxPerReport);
		}

		public override void OnModLoad() =>
			ArcaneNet.Register(ArcaneMessageType.DissonanceReport, NetReceiver.Server, HandleReport);

		public override void Unload()
		{
			discordTiles.Clear();
			pending.Clear();
			protector = _ => false;
		}

		public override void ClearWorld() => pending.Clear();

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
			int written = 0;
			foreach (var kv in pending) {
				if (written++ >= n)
					break;
				p.Write((short)kv.Key.X);
				p.Write((short)kv.Key.Y);
				p.Write((byte)kv.Value);
			}
			p.Send();
			pending.Clear();
		}

		private static void HandleReport(BinaryReader r, int from)
		{
			int n = Math.Min((int)r.ReadByte(), MaxCellsPerReport);
			for (int i = 0; i < n; i++) {
				int cx = r.ReadInt16(), cy = r.ReadInt16();
				int amount = Math.Min((int)r.ReadByte(), MaxPerReport);
				if (from < 0 || from >= Main.maxPlayers || !Main.player[from].active)
					continue;
				// Only cells near the reporting player count (an untrusted client cannot pollute far away).
				Point near = AuraGrid.CellOfWorld(Main.player[from].Center);
				if (Math.Abs(near.X - cx) > 4 || Math.Abs(near.Y - cy) > 4)
					continue;
				AuraSystem.AddDissonance(cx, cy, amount);
			}
		}
	}
}
