using System;
using System.Collections.Generic;
using System.IO;
using Terraria;
using Terraria.ModLoader.IO;

namespace ArcaneResonance.Common.Data
{
	/// <summary>How one socket's piece is read (M3 S5, design 4.3/4.6). Rune is reserved for future 符文片 items: none exist yet.</summary>
	public enum InlayPieceKind : byte
	{
		Crystal,
		Rune,
		/// <summary>A v1 (M2) single gem, read back after the M3 upgrade: keeps the flat old bonus, no aspect effect (design 4.6).</summary>
		LegacyCrystal,
	}

	/// <summary>One socket's contents (M3 S5, design 4.6). default = empty socket.</summary>
	public readonly struct InlayPiece : IEquatable<InlayPiece>
	{
		public readonly InlayPieceKind Kind;
		/// <summary>Kind Crystal / LegacyCrystal only; empty for Rune (no rune item exists in M3 S5).</summary>
		public readonly CrystalData Crystal;

		public InlayPiece(InlayPieceKind kind, CrystalData crystal)
		{
			Kind = kind;
			Crystal = crystal;
		}

		public static InlayPiece OfCrystal(CrystalData c) => c.IsEmpty ? default : new InlayPiece(InlayPieceKind.Crystal, c);

		public static InlayPiece OfLegacy(CrystalData c) => c.IsEmpty ? default : new InlayPiece(InlayPieceKind.LegacyCrystal, c);

		public bool IsEmpty => Kind != InlayPieceKind.Rune && Crystal.IsEmpty;

		public TagCompound Save() => new() { ["kind"] = (byte)Kind, ["crystal"] = Crystal.Save() };

		public static InlayPiece Load(TagCompound tag)
		{
			if (tag == null)
				return default;
			byte kind = tag.ContainsKey("kind") ? tag.GetByte("kind") : (byte)InlayPieceKind.Crystal;
			CrystalData c = tag.ContainsKey("crystal") ? CrystalData.Load(tag.GetCompound("crystal")) : default;
			return new InlayPiece(kind <= (byte)InlayPieceKind.LegacyCrystal ? (InlayPieceKind)kind : InlayPieceKind.Crystal, c);
		}

		public void Write(BinaryWriter w)
		{
			w.Write((byte)Kind);
			Crystal.Write(w);
		}

		public static InlayPiece Read(BinaryReader r)
		{
			byte kind = r.ReadByte();
			CrystalData c = CrystalData.Read(r);
			return new InlayPiece(kind <= (byte)InlayPieceKind.LegacyCrystal ? (InlayPieceKind)kind : InlayPieceKind.Crystal, c);
		}

		public bool Equals(InlayPiece o) => Kind == o.Kind && Crystal == o.Crystal;
		public override bool Equals(object obj) => obj is InlayPiece o && Equals(o);
		public override int GetHashCode() => HashCode.Combine(Kind, Crystal);
	}

	/// <summary>
	/// 镶嵌 (chosen-design 3.2/7.3 gear zone; M3 S5, design 4.2/4.3/4.6): up to <see cref="MaxSockets"/> (3) pieces.
	/// How many are usable is <see cref="Sockets"/> (0-3), raised one at a time only by an opening rite (design 4.7);
	/// nothing in this type lets a player open a socket directly.
	/// v1 (M2): one slot, no "sockets" field (every researched magic weapon could always take 1 crystal).
	/// v2 (M3): v1's single crystal becomes socket 0, kind LegacyCrystal, Sockets=1 (design 4.6: old gear never regresses,
	/// keeps the flat M2 bonus and no aspect effect; take it out and re-insert a new crystal to get the M3 rules).
	/// shortcut: only Crystal and LegacyCrystal pieces exist in M3 S5 (no 符文片 item is built yet); Rune is reserved data.
	/// </summary>
	public readonly struct InlayData : IEquatable<InlayData>
	{
		public const int SaveVersion = 2;
		public const int MaxSockets = 3;

		/// <summary>0-3: sockets opened so far.</summary>
		public readonly byte Sockets;

		/// <summary>Length MaxSockets when non-null (every InlayData built through this type keeps that invariant); index >= Sockets is always empty.</summary>
		private readonly InlayPiece[] pieces;

		private InlayData(byte sockets, InlayPiece[] pieces)
		{
			Sockets = sockets;
			this.pieces = pieces;
		}

		public static readonly InlayData Empty = default;

		/// <summary>No sockets opened and nothing sitting in any (a fresh weapon, or an untouched vanilla/other-mod one).</summary>
		public bool IsEmpty => Sockets == 0 && !HasAnyPiece();

		public InlayPiece PieceAt(int slot) => pieces != null && slot >= 0 && slot < pieces.Length ? pieces[slot] : default;

		/// <summary>True when any open socket holds something (any kind).</summary>
		public bool HasAnyPiece()
		{
			if (pieces == null)
				return false;
			for (int i = 0; i < pieces.Length; i++)
				if (!pieces[i].IsEmpty)
					return true;
			return false;
		}

		/// <summary>The lowest-index open (&lt; Sockets) empty socket, or -1 if none (all full, or no socket opened yet).</summary>
		public int FirstEmptySlot()
		{
			for (int i = 0; i < Sockets; i++)
				if (PieceAt(i).IsEmpty)
					return i;
			return -1;
		}

		/// <summary>The highest-index open socket that holds something, or -1 if every open socket is empty.</summary>
		public int LastFilledSlot()
		{
			for (int i = Math.Min((int)Sockets, MaxSockets) - 1; i >= 0; i--)
				if (!PieceAt(i).IsEmpty)
					return i;
			return -1;
		}

		/// <summary>New InlayData with socket slot set to piece. Copy-on-write: the backing array is never shared or mutated in place.</summary>
		public InlayData WithPiece(int slot, InlayPiece piece)
		{
			if (slot < 0 || slot >= MaxSockets)
				return this;
			var next = new InlayPiece[MaxSockets];
			for (int i = 0; i < MaxSockets; i++)
				next[i] = PieceAt(i);
			next[slot] = piece;
			return new InlayData(Sockets, next);
		}

		/// <summary>New InlayData with one more socket opened (the opening rite, design 4.7). A no-op past MaxSockets.</summary>
		public InlayData WithSocketOpened()
		{
			byte next = (byte)Math.Min(Sockets + 1, MaxSockets);
			var pieceCopy = new InlayPiece[MaxSockets];
			for (int i = 0; i < MaxSockets; i++)
				pieceCopy[i] = PieceAt(i);
			return new InlayData(next, pieceCopy);
		}

		// ---------- save ----------

		public TagCompound Save()
		{
			var list = new List<TagCompound>(MaxSockets);
			for (int i = 0; i < MaxSockets; i++)
				list.Add(PieceAt(i).Save());
			return new TagCompound { ["ver"] = SaveVersion, ["sockets"] = Sockets, ["pieces"] = list };
		}

		/// <summary>Reads v1 (M2, "gem0" only) or v2 (M3, "sockets" + "pieces"); see the type doc for the v1 -> v2 read.</summary>
		public static InlayData Load(TagCompound tag)
		{
			if (tag == null)
				return default;
			int ver = tag.ContainsKey("ver") ? tag.GetInt("ver") : 1;
			if (ver <= 1) {
				CrystalData gem0 = tag.ContainsKey("gem0") ? CrystalData.Load(tag.GetCompound("gem0")) : default;
				if (gem0.IsEmpty)
					return default;
				var legacy = new InlayPiece[MaxSockets];
				legacy[0] = InlayPiece.OfLegacy(gem0);
				return new InlayData(1, legacy);
			}
			byte sockets = (byte)Math.Clamp(tag.ContainsKey("sockets") ? tag.GetByte("sockets") : 0, 0, MaxSockets);
			var pieces = new InlayPiece[MaxSockets];
			if (tag.ContainsKey("pieces")) {
				IList<TagCompound> list = tag.GetList<TagCompound>("pieces");
				for (int i = 0; i < MaxSockets && i < list.Count; i++)
					pieces[i] = InlayPiece.Load(list[i]);
			}
			return new InlayData(sockets, pieces);
		}

		// ---------- network ----------

		public void Write(BinaryWriter w)
		{
			w.Write(Sockets);
			for (int i = 0; i < MaxSockets; i++)
				PieceAt(i).Write(w);
		}

		/// <summary>Validates every byte; network input is untrusted.</summary>
		public static InlayData Read(BinaryReader r)
		{
			byte sockets = (byte)Math.Clamp((int)r.ReadByte(), 0, MaxSockets);
			var pieces = new InlayPiece[MaxSockets];
			for (int i = 0; i < MaxSockets; i++)
				pieces[i] = InlayPiece.Read(r);
			return new InlayData(sockets, pieces);
		}

		public bool Equals(InlayData o)
		{
			if (Sockets != o.Sockets)
				return false;
			for (int i = 0; i < MaxSockets; i++)
				if (!PieceAt(i).Equals(o.PieceAt(i)))
					return false;
			return true;
		}

		public override bool Equals(object obj) => obj is InlayData o && Equals(o);

		public override int GetHashCode()
		{
			var h = new HashCode();
			h.Add(Sockets);
			for (int i = 0; i < MaxSockets; i++)
				h.Add(PieceAt(i));
			return h.ToHashCode();
		}

		private static Func<Item, InlayData?> reader = _ => null;

		/// <summary>B2/E4: how to read the inlay of an item (its GlobalItem). Common code never references Content types.</summary>
		public static void SetReader(Func<Item, InlayData?> read) => reader = read ?? (_ => null);

		/// <summary>The item's inlay, false for items without one (or with sockets=0 and nothing in them).</summary>
		public static bool TryGet(Item item, out InlayData inlay)
		{
			InlayData? got = item == null || item.IsAir ? null : reader(item);
			inlay = got ?? default;
			return got.HasValue && !inlay.IsEmpty;
		}

		/// <summary>
		/// M3 S5 (design 4.7): like <see cref="TryGet"/>, but true for a 0-socket Inlayable weapon too (so the opening
		/// rites can tell apart a magic weapon with no inlay data at all yet from one that already has some).
		/// </summary>
		public static bool TryGetRaw(Item item, out InlayData inlay)
		{
			InlayData? got = item == null || item.IsAir ? null : reader(item);
			inlay = got ?? default;
			return got.HasValue;
		}

		internal static void Unload() => reader = _ => null;
	}
}
