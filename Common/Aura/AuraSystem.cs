using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Configs;
using ArcaneResonance.Common.Net;
using ArcaneResonance.Common.Save;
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

		/// <summary>Aura of a cell before seeding, and everywhere when backfill is off.</summary>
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

		public static ushort GetDissonance(int cx, int cy) => Grid != null && Grid.InBounds(cx, cy) ? Grid.Dissonance[Grid.Index(cx, cy)] : (ushort)0;

		/// <summary>Server / single player only.</summary>
		public static void AddDissonance(int cx, int cy, int delta)
		{
			if (!CanWrite(cx, cy))
				return;
			int idx = Grid.Index(cx, cy);
			Grid.Dissonance[idx] = (ushort)Math.Clamp(Grid.Dissonance[idx] + delta, 0, AuraGrid.MaxValue);
			dirty.Add(idx);
		}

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

		public const string SaveKey = "core.aura";

		/// <summary>True until a saved grid is loaded; the first world tick then seeds the grid from the tiles.</summary>
		private static bool needsSeed;

		public override void OnModLoad()
		{
			ArcaneNet.Register(ArcaneMessageType.AuraRegionRequest, NetReceiver.Server, HandleRegionRequest);
			ArcaneNet.Register(ArcaneMessageType.AuraRegionSync, NetReceiver.Client, HandleRegionSync);
			ArcaneNet.Register(ArcaneMessageType.AuraCellDelta, NetReceiver.Client, HandleCellDelta);
		}

		public override void ClearWorld()
		{
			Grid = null;
			dirty.Clear();
			deltaTimer = 0;
			needsSeed = true;
			lastRequestCell = new Point(-9999, -9999);
		}

		public override void OnWorldLoad() => EnsureGrid();

		private static void EnsureGrid()
		{
			AuraGrid want = AuraGrid.ForWorldSize(Main.maxTilesX, Main.maxTilesY);
			if (Grid != null && Grid.Width == want.Width && Grid.Height == want.Height)
				return;
			Grid = want;
			Grid.Fill(DefaultAura, 0, AspectRegistry.None);
		}

		public override void SaveWorldData(TagCompound tag)
		{
			if (Grid == null)
				return;
			ArcaneSave.Write(tag, SaveKey, SaveVersion, t => {
				t["w"] = Grid.Width;
				t["h"] = Grid.Height;
				t["cells"] = Grid.ToCompressed();
				// Tendency stores runtime ids; the palette maps them back to names if composite ids move.
				t["palette"] = AspectRegistry.All.Select(a => a.Name).ToList();
			});
		}

		public override void LoadWorldData(TagCompound tag)
		{
			EnsureGrid();
			// legacyRoot: M1-0 wrote the fields straight into the system tag.
			ArcaneSave.Read(tag, SaveKey, SaveVersion, ReadGrid, legacyRoot: true);
		}

		private void ReadGrid(TagCompound t)
		{
			if (t.GetInt("w") != Grid.Width || t.GetInt("h") != Grid.Height) {
				Mod.Logger.Warn("Aura grid size changed; grid rebuilt.");
				return;
			}
			try {
				Grid.FromCompressed(t.GetByteArray("cells"));
			}
			catch (Exception e) when (e is InvalidDataException or EndOfStreamException) {
				Mod.Logger.Warn($"Aura grid data corrupt ({e.Message}); grid rebuilt.");
				Grid.Fill(DefaultAura, 0, AspectRegistry.None);
				return;
			}
			RemapTendency(t.GetList<string>("palette"));
			needsSeed = false;
		}

		public override void PreUpdateWorld()
		{
			// Runs on server / single player only. Tiles are certainly loaded here, unlike in OnWorldLoad.
			if (!needsSeed)
				return;
			needsSeed = false;
			EnsureGrid();
			if (ArcaneServerConfig.Instance.BackfillOldWorlds)
				AuraSeeder.Seed(Grid);
			Mod.Logger.Info($"Aura grid {Grid.Width}x{Grid.Height} seeded (backfill {ArcaneServerConfig.Instance.BackfillOldWorlds}).");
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

		private static Point lastRequestCell;
		private static int followTimer;

		public override void PostUpdateEverything()
		{
			// Client: keep the cells around the local player fresh as they travel (deltas cover changes nearby).
			if (Main.netMode != NetmodeID.MultiplayerClient || ++followTimer < 120)
				return;
			followTimer = 0;
			Point c = AuraGrid.CellOfWorld(Main.LocalPlayer.Center);
			if (Math.Abs(c.X - lastRequestCell.X) >= MaxRegionW / 4 || Math.Abs(c.Y - lastRequestCell.Y) >= MaxRegionH / 4)
				RequestRegionAround(Main.LocalPlayer.Center);
		}

		/// <summary>Client: asks for the cells around a world position.</summary>
		public static void RequestRegionAround(Vector2 worldPos)
		{
			Point c = AuraGrid.CellOfWorld(worldPos);
			lastRequestCell = c;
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
