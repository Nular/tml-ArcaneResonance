using System;
using System.IO;
using ArcaneResonance.Common.Aspects;
using Microsoft.Xna.Framework;
using Terraria.ModLoader.IO;

namespace ArcaneResonance.Common.Data
{
	/// <summary>
	/// Data of one grown crystal (plan-review 1.2): 1-2 aspects, quality 0-100, tier 1-3.
	/// B grows it, A reads it as a book core, C reads it as a rite core.
	/// Stacking rule: two crystals stack only when all four fields are equal (<see cref="Equals(CrystalData)"/>).
	/// </summary>
	public readonly struct CrystalData : IEquatable<CrystalData>
	{
		public const int MaxQuality = 100;
		public const int MaxTier = 3;

		/// <summary>Aspect ids. AspectB is <see cref="AspectRegistry.None"/> for a single-aspect crystal.</summary>
		public readonly byte AspectA, AspectB;
		public readonly byte Quality;
		public readonly byte Tier;

		public CrystalData(int aspectA, int aspectB, int quality, int tier)
		{
			// Order the pair so (Fire, Order) and (Order, Fire) are the same crystal.
			byte a = ToByte(aspectA), b = ToByte(aspectB);
			if (a == AspectRegistry.None || (b != AspectRegistry.None && b < a))
				(a, b) = (b, a);
			if (a == b)
				b = AspectRegistry.None;
			AspectA = a;
			AspectB = b;
			Quality = (byte)Math.Clamp(quality, 0, MaxQuality);
			Tier = (byte)Math.Clamp(tier, 1, MaxTier);
		}

		private static byte ToByte(int aspect) => aspect >= 0 && aspect < AspectRegistry.Count ? (byte)aspect : AspectRegistry.None;

		/// <summary>default(CrystalData) has Tier 0 and means "no crystal".</summary>
		public bool IsEmpty => Tier == 0 || AspectA == AspectRegistry.None;

		public bool IsComposite => AspectB != AspectRegistry.None;

		public bool Has(int aspect) => !IsEmpty && aspect != AspectRegistry.None && (AspectA == aspect || AspectB == aspect);

		/// <summary>Number of aspects in this crystal that are in the given set (for signature matching).</summary>
		public int CountMatches(ReadOnlySpan<int> aspects)
		{
			int n = 0;
			foreach (int a in aspects)
				if (Has(a))
					n++;
			return n;
		}

		/// <summary>Main colour: aspect A, mixed with B for composites.</summary>
		public Color Color
		{
			get {
				if (IsEmpty)
					return Color.White;
				Color a = AspectRegistry.Get(AspectA).Color;
				return IsComposite ? Color.Lerp(a, AspectRegistry.Get(AspectB).Color, 0.5f) : a;
			}
		}

		/// <summary>"火·律" style name from the localized aspect names.</summary>
		public string AspectText =>
			IsEmpty ? "?" : IsComposite
				? AspectRegistry.Get(AspectA).DisplayName.Value + "·" + AspectRegistry.Get(AspectB).DisplayName.Value
				: AspectRegistry.Get(AspectA).DisplayName.Value;

		// ---------- save (by aspect name) ----------

		public const int SaveVersion = 1;

		public TagCompound Save() => new() {
			["ver"] = SaveVersion,
			["a"] = AspectA == AspectRegistry.None ? "" : AspectRegistry.Get(AspectA).Name,
			["b"] = AspectB == AspectRegistry.None ? "" : AspectRegistry.Get(AspectB).Name,
			["q"] = (int)Quality,
			["t"] = (int)Tier,
		};

		public static CrystalData Load(TagCompound tag)
		{
			if (tag == null || tag.GetInt("t") <= 0)
				return default;
			return new CrystalData(IdOf(tag.GetString("a")), IdOf(tag.GetString("b")), tag.GetInt("q"), tag.GetInt("t"));
		}

		private static int IdOf(string name) => AspectRegistry.TryGet(name ?? "", out AspectDef def) ? def.Id : AspectRegistry.None;

		// ---------- network (by id, 4 bytes) ----------

		public void Write(BinaryWriter w)
		{
			w.Write(AspectA);
			w.Write(AspectB);
			w.Write(Quality);
			w.Write(Tier);
		}

		/// <summary>Validates every byte; network input is untrusted.</summary>
		public static CrystalData Read(BinaryReader r)
		{
			byte a = r.ReadByte(), b = r.ReadByte(), q = r.ReadByte(), t = r.ReadByte();
			if (t == 0)
				return default;
			return new CrystalData(a, b, q, t);
		}

		public bool Equals(CrystalData o) => AspectA == o.AspectA && AspectB == o.AspectB && Quality == o.Quality && Tier == o.Tier;

		public override bool Equals(object obj) => obj is CrystalData o && Equals(o);

		public override int GetHashCode() => HashCode.Combine(AspectA, AspectB, Quality, Tier);

		public static bool operator ==(CrystalData l, CrystalData r) => l.Equals(r);

		public static bool operator !=(CrystalData l, CrystalData r) => !l.Equals(r);
	}
}
