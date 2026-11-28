using System;
using System.IO;
using System.IO.Compression;
using ArcaneResonance.Common.Aspects;
using Microsoft.Xna.Framework;

namespace ArcaneResonance.Common.Aura
{
	/// <summary>
	/// Coarse aura grid (灵气格): one cell per 32x32 tiles, three layers (chosen-design 3.3 / 8.1).
	/// Plain data, no game logic. Values are written on the server only, through <see cref="AuraSystem"/>.
	/// </summary>
	public sealed class AuraGrid
	{
		public const int CellSize = 32;
		public const ushort MaxValue = 1000;

		/// <summary>Bytes per cell in the save / network layout: aura u16, dissonance u16, tendency u8.</summary>
		public const int BytesPerCell = 5;

		public int Width { get; }
		public int Height { get; }

		/// <summary>灵气 0..1000.</summary>
		public ushort[] Aura { get; }

		/// <summary>不谐 0..1000 (M2 layer, kept here so the save layout does not change later).</summary>
		public ushort[] Dissonance { get; }

		/// <summary>魔素倾向: an aspect id, or <see cref="AspectRegistry.None"/>.</summary>
		public byte[] Tendency { get; }

		/// <summary>
		/// Natural aura 0..1000 that <see cref="Aura"/> recovers toward (seeding + nodes). Server / single player only:
		/// not part of the network layout, saved separately.
		/// </summary>
		public ushort[] Base { get; }

		public AuraGrid(int width, int height)
		{
			Width = width;
			Height = height;
			Aura = new ushort[width * height];
			Dissonance = new ushort[width * height];
			Tendency = new byte[width * height];
			Base = new ushort[width * height];
			Array.Fill(Tendency, AspectRegistry.None);
		}

		public static AuraGrid ForWorldSize(int maxTilesX, int maxTilesY) =>
			new((maxTilesX + CellSize - 1) / CellSize, (maxTilesY + CellSize - 1) / CellSize);

		public bool InBounds(int cx, int cy) => cx >= 0 && cy >= 0 && cx < Width && cy < Height;

		public int Index(int cx, int cy) => cy * Width + cx;

		public static Point CellOfTile(int i, int j) => new(i / CellSize, j / CellSize);

		public static Point CellOfWorld(Vector2 worldPos) => new((int)(worldPos.X / 16f) / CellSize, (int)(worldPos.Y / 16f) / CellSize);

		public void Fill(ushort aura, ushort dissonance, byte tendency)
		{
			Array.Fill(Aura, aura);
			Array.Fill(Base, aura);
			Array.Fill(Dissonance, dissonance);
			Array.Fill(Tendency, tendency);
		}

		/// <summary>Base layer as gzip bytes (u16 per cell).</summary>
		public byte[] BaseToCompressed()
		{
			using var ms = new MemoryStream();
			using (var gz = new GZipStream(ms, CompressionLevel.Fastest, leaveOpen: true))
			using (var w = new BinaryWriter(gz)) {
				foreach (ushort v in Base)
					w.Write(v);
			}
			return ms.ToArray();
		}

		public void BaseFromCompressed(byte[] data)
		{
			using var ms = new MemoryStream(data);
			using var gz = new GZipStream(ms, CompressionMode.Decompress);
			using var r = new BinaryReader(gz);
			for (int i = 0; i < Base.Length; i++)
				Base[i] = Math.Min(r.ReadUInt16(), MaxValue);
		}

		public void WriteCell(BinaryWriter w, int index)
		{
			w.Write(Aura[index]);
			w.Write(Dissonance[index]);
			w.Write(Tendency[index]);
		}

		/// <summary>Reads one cell; values are clamped and unknown tendencies become None (input may come from the network).</summary>
		public void ReadCell(BinaryReader r, int index)
		{
			Aura[index] = Math.Min(r.ReadUInt16(), MaxValue);
			Dissonance[index] = Math.Min(r.ReadUInt16(), MaxValue);
			byte t = r.ReadByte();
			Tendency[index] = t < AspectRegistry.Count ? t : AspectRegistry.None;
		}

		/// <summary>Whole grid as gzip bytes, for TagCompound. About 100 KB raw for a large world before compression.</summary>
		public byte[] ToCompressed()
		{
			using var ms = new MemoryStream();
			using (var gz = new GZipStream(ms, CompressionLevel.Fastest, leaveOpen: true))
			using (var w = new BinaryWriter(gz)) {
				for (int i = 0; i < Aura.Length; i++)
					WriteCell(w, i);
			}
			return ms.ToArray();
		}

		public void FromCompressed(byte[] data)
		{
			using var ms = new MemoryStream(data);
			using var gz = new GZipStream(ms, CompressionMode.Decompress);
			using var r = new BinaryReader(gz);
			for (int i = 0; i < Aura.Length; i++)
				ReadCell(r, i);
		}
	}
}
