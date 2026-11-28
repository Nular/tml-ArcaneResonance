using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Net;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArcaneResonance.Common.Aura
{
	/// <summary>
	/// World data: the aura grid. Server authoritative (chosen-design 10.2):
	/// only the server (or single player) calls the setters; clients receive regions and deltas.
	/// </summary>
	public sealed class AuraSystem : ModSystem
	{
		public const int SaveVersion = 1;

		/// <summary>Starting aura of a fresh cell. shortcut: flat value, real worldgen (nodes, biomes) comes with group C.</summary>
		public const ushort DefaultAura = 200;

		/// <summary>Largest region one request may ask for, in cells (64*40*5 B = 12.8 KB per packet).</summary>
		public const int MaxRegionW = 64, MaxRegionH = 40;

		private const int DeltaInterval = 90; // ticks between delta broadcasts (1.5 s)
		private const int MaxDeltaPerPacket = 2000;

		public static AuraGrid Grid { get; private set; }

		private static readonly HashSet<int> dirty = new();
		private static int deltaTimer;

		// ---------- public API ----------

		public static ushort GetAura(int cx, int cy) => Grid != null && Grid.InBounds(cx, cy) ? Grid.Aura[Grid.Index(cx, cy)] : (ushort)0;

		public static byte GetTendency(int cx, int cy) => Grid != null && Grid.InBounds(cx, cy) ? Grid.Tendency[Grid.Index(cx, cy)] : AspectRegistry.None;

		/// <summary>Server / single player only. Clients must send a request message instead.</summary>
		public static void SetAura(int cx, int cy, int value)
		{
			if (!CanWrite(cx, cy))
				return;
			int idx = Grid.Index(cx, cy);
			Grid.Aura[idx] = (ushort)Math.Clamp(value, 0, AuraGrid.MaxValue);
			dirty.Add(idx);
		}

		public static void AddAura(int cx, int cy, int delta) => SetAura(cx, cy, GetAura(cx, cy) + delta);

		/// <summary>Server / single player only.</summary>
		public static void SetTendency(int cx, int cy, byte aspect)
		{
			if (!CanWrite(cx, cy))
				return;
			int idx = Grid.Index(cx, cy);
			Grid.Tendency[idx] = aspect < AspectRegistry.Count ? aspect : AspectRegistry.None;
			dirty.Add(idx);
		}

		private static bool CanWrite(int cx, int cy) =>
			Main.netMode != NetmodeID.MultiplayerClient && Grid != null && Grid.InBounds(cx, cy);

		// ---------- lifecycle ----------

		public override void ClearWorld()
		{
			Grid = null;
			dirty.Clear();
			deltaTimer = 0;
		}

		public override void OnWorldLoad() => EnsureGrid();

		private static void EnsureGrid()
		{
			if (Grid != null && Grid.Width == AuraGrid.ForWorldSize(Main.maxTilesX, Main.maxTilesY).Width
				&& Grid.Height == AuraGrid.ForWorldSize(Main.maxTilesX, Main.maxTilesY).Height)
				return;
			Grid = AuraGrid.ForWorldSize(Main.maxTilesX, Main.maxTilesY);
			Grid.Fill(DefaultAura, 0, AspectRegistry.None);
		}

		public override void SaveWorldData(TagCompound tag)
		{
			if (Grid == null)
				return;
			tag["ver"] = SaveVersion;
			tag["w"] = Grid.Width;
			tag["h"] = Grid.Height;
			tag["cells"] = Grid.ToCompressed();
			// Tendency stores runtime ids; the palette maps them back to names if composite ids move.
			tag["palette"] = AspectRegistry.All.Select(a => a.Name).ToList();
		}

		public override void LoadWorldData(TagCompound tag)
		{
			EnsureGrid();
			int ver = tag.ContainsKey("ver") ? tag.GetInt("ver") : 0;
			if (ver == 0 || ver > SaveVersion) {
				Mod.Logger.Warn($"Aura save version {ver} not readable (current {SaveVersion}); grid rebuilt.");
				return;
			}
			if (tag.GetInt("w") != Grid.Width || tag.GetInt("h") != Grid.Height) {
				Mod.Logger.Warn("Aura grid size changed; grid rebuilt.");
				return;
			}
			try {
				Grid.FromCompressed(tag.GetByteArray("cells"));
			}
			catch (Exception e) when (e is InvalidDataException or EndOfStreamException) {
				Mod.Logger.Warn($"Aura grid data corrupt ({e.Message}); grid rebuilt.");
				Grid.Fill(DefaultAura, 0, AspectRegistry.None);
				return;
			}
			RemapTendency(tag.GetList<string>("palette"));
		}

		private static void RemapTendency(IList<string> palette)
		{
			var map = new byte[256];
			Array.Fill(map, AspectRegistry.None);
			for (int i = 0; i < palette.Count && i < 255; i++)
				map[i] = AspectRegistry.TryGet(palette[i], out AspectDef def) ? (byte)def.Id : AspectRegistry.None;
			byte[] t = Grid.Tendency;
			for (int i = 0; i < t.Length; i++)
				t[i] = t[i] == AspectRegistry.None ? AspectRegistry.None : map[t[i]];
		}

		// ---------- network ----------

		// Sent with vanilla WorldData on join: only the size. Cells come by AuraRegionRequest / AuraRegionSync.
		public override void NetSend(BinaryWriter writer)
		{
			writer.Write((ushort)(Grid?.Width ?? 0));
			writer.Write((ushort)(Grid?.Height ?? 0));
		}

		public override void NetReceive(BinaryReader reader)
		{
			int w = reader.ReadUInt16();
			int h = reader.ReadUInt16();
			if (w > 0 && h > 0 && (Grid == null || Grid.Width != w || Grid.Height != h))
				Grid = new AuraGrid(w, h); // zeros until the server sends cells
		}

		public override void PostUpdateWorld()
		{
			if (Main.netMode != NetmodeID.Server) {
				dirty.Clear();
				return;
			}
			if (++deltaTimer < DeltaInterval || dirty.Count == 0)
				return;
			deltaTimer = 0;
			BroadcastDelta();
		}

		/// <summary>Client: asks for the cells around a world position.</summary>
		public static void RequestRegionAround(Vector2 worldPos)
		{
			Point c = AuraGrid.CellOfWorld(worldPos);
			ModPacket p = ArcaneNet.Start(ArcaneMessageType.AuraRegionRequest);
			p.Write((short)(c.X - MaxRegionW / 2));
			p.Write((short)(c.Y - MaxRegionH / 2));
			p.Write((byte)MaxRegionW);
			p.Write((byte)MaxRegionH);
			p.Send();
		}

		/// <summary>Server handler. Input is clamped, never trusted.</summary>
		internal static void HandleRegionRequest(BinaryReader r, int from)
		{
			int x0 = r.ReadInt16(), y0 = r.ReadInt16();
			int w = Math.Min((int)r.ReadByte(), MaxRegionW), h = Math.Min((int)r.ReadByte(), MaxRegionH);
			if (Grid == null)
				return;
			x0 = Math.Clamp(x0, 0, Grid.Width - 1);
			y0 = Math.Clamp(y0, 0, Grid.Height - 1);
			w = Math.Min(w, Grid.Width - x0);
			h = Math.Min(h, Grid.Height - y0);
			if (w <= 0 || h <= 0)
				return;

			ModPacket p = ArcaneNet.Start(ArcaneMessageType.AuraRegionSync);
			p.Write((short)x0);
			p.Write((short)y0);
			p.Write((byte)w);
			p.Write((byte)h);
			for (int y = y0; y < y0 + h; y++)
				for (int x = x0; x < x0 + w; x++)
					Grid.WriteCell(p, Grid.Index(x, y));
			p.Send(toClient: from);
		}

		/// <summary>Client handler.</summary>
		internal static void HandleRegionSync(BinaryReader r, int from)
		{
			int x0 = r.ReadInt16(), y0 = r.ReadInt16(), w = r.ReadByte(), h = r.ReadByte();
			for (int y = y0; y < y0 + h; y++) {
				for (int x = x0; x < x0 + w; x++) {
					if (Grid != null && Grid.InBounds(x, y))
						Grid.ReadCell(r, Grid.Index(x, y));
					else
						r.ReadBytes(AuraGrid.BytesPerCell);
				}
			}
		}

		private static void BroadcastDelta()
		{
			int[] cells = dirty.ToArray();
			dirty.Clear();
			for (int start = 0; start < cells.Length; start += MaxDeltaPerPacket) {
				int n = Math.Min(MaxDeltaPerPacket, cells.Length - start);
				ModPacket p = ArcaneNet.Start(ArcaneMessageType.AuraCellDelta);
				p.Write((ushort)n);
				for (int i = start; i < start + n; i++) {
					p.Write(cells[i]);
					Grid.WriteCell(p, cells[i]);
				}
				p.Send();
			}
		}

		/// <summary>Client handler.</summary>
		internal static void HandleCellDelta(BinaryReader r, int from)
		{
			int n = r.ReadUInt16();
			for (int i = 0; i < n; i++) {
				int idx = r.ReadInt32();
				if (Grid != null && idx >= 0 && idx < Grid.Aura.Length)
					Grid.ReadCell(r, idx);
				else
					r.ReadBytes(AuraGrid.BytesPerCell);
			}
		}
	}
}
