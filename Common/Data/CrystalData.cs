using System;
using System.IO;
using ArcaneResonance.Common.Aspects;
using Microsoft.Xna.Framework;
using Terraria.ModLoader.IO;

namespace ArcaneResonance.Common.Data
{
	/// <summary>
	/// Data of one crystal (plan-review 1.2): 1-2 aspects, quality 0-100, tier 1-4, and (M3 T0, v2) a trait.
	/// B grows it (up to <see cref="MaxGrowTier"/>), the quench rite makes tier 4 and traits, A reads it as a book core, C reads it as a rite core.
	/// Stacking rule: two crystals stack only when all five fields are equal (<see cref="Equals(CrystalData)"/>).
	/// </summary>
	public readonly struct CrystalData : IEquatable<CrystalData>
	{
		public const int MaxQuality = 100;
		/// <summary>Highest tier a crystal can have (tier 4 only from the quench rite).</summary>
		public const int MaxTier = 4;
		/// <summary>Highest tier a crystal grows to by itself (<see cref="MaxTier"/> was 3 before M3; "full grown" tests read this).</summary>
		public const int MaxGrowTier = 3;

		/// <summary>Aspect ids. AspectB is <see cref="AspectRegistry.None"/> for a single-aspect crystal.</summary>
		public readonly byte AspectA, AspectB;
		public readonly byte Quality;
		public readonly byte Tier;
		/// <summary>A <see cref="CrystalTrait"/> value, 0 = none.</summary>
		public readonly byte Trait;

		public CrystalData(int aspectA, int aspectB, int quality, int tier, CrystalTrait trait = CrystalTrait.None)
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
			Trait = (byte)CrystalTraits.Sanitize((int)trait);
		}

		/// <summary>This crystal with another trait (the quench rite).</summary>
		public CrystalData WithTrait(CrystalTrait trait) => new(AspectA, AspectB, Quality, Tier, trait);

		/// <summary>This crystal at another tier (clamped to 1-<see cref="MaxTier"/>).</summary>
		public CrystalData WithTier(int tier) => new(AspectA, AspectB, Quality, tier, TraitValue);

		public CrystalTrait TraitValue => (CrystalTrait)Trait;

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

		/// <summary>
		/// M3 S4 (design 3.3 "匹配"): true when the crystal has <paramref name="aspect"/> exactly (<see cref="Has"/>),
		/// or carries a composite whose direct parent is <paramref name="aspect"/> (one level only; 4-7 are not composite
		/// and so never match this way, design 3.1 #2). <see cref="Has"/> itself is unchanged by this.
		/// </summary>
		public bool HasPart(int aspect)
		{
			if (Has(aspect))
				return true;
			if (aspect == AspectRegistry.None)
				return false;
			return PartOf(AspectA, aspect) || PartOf(AspectB, aspect);
		}

		private static bool PartOf(int slot, int aspect)
		{
			if (slot == AspectRegistry.None || slot >= AspectRegistry.Count)
				return false;
			AspectDef def = AspectRegistry.Get(slot);
			return def.IsComposite && (def.ParentA == aspect || def.ParentB == aspect);
		}

		/// <summary>
		/// M3 S4 (design 3.3 "匹配", used by the binding tier core check): true when the crystal has
		/// <paramref name="aspect"/> exactly, or <paramref name="aspect"/> is a composite and the crystal's two slots
		/// are exactly its two direct parents (so the crystal "adds up to" it without carrying it). A non-composite
		/// aspect falls back to <see cref="Has"/>.
		/// </summary>
		public bool Satisfies(int aspect)
		{
			if (Has(aspect))
				return true;
			if (aspect == AspectRegistry.None || aspect >= AspectRegistry.Count)
				return false;
			AspectDef def = AspectRegistry.Get(aspect);
			if (!def.IsComposite)
				return false;
			return (AspectA == def.ParentA && AspectB == def.ParentB) || (AspectA == def.ParentB && AspectB == def.ParentA);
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

		/// <summary>2 since M3 T0: adds "tr" (the trait number, written only when set). A v1 save has none and reads as no trait.</summary>
		public const int SaveVersion = 2;

		public TagCompound Save()
		{
			var tag = new TagCompound {
				["ver"] = SaveVersion,
				["a"] = AspectA == AspectRegistry.None ? "" : AspectRegistry.Get(AspectA).Name,
				["b"] = AspectB == AspectRegistry.None ? "" : AspectRegistry.Get(AspectB).Name,
				["q"] = (int)Quality,
				["t"] = (int)Tier,
			};
			if (Trait != 0)
				tag["tr"] = (int)Trait;
			return tag;
		}

		/// <summary>
		/// Reads any saved version (M1 review 4.4). ver 1 (before M3) and ver 2 are known; a save without "ver" is read as 1.
		/// A newer version (from a later mod build) is read with the fields this build knows.
		/// When the layout changes: bump <see cref="SaveVersion"/>, write the new fields in Save, and add a case to <see cref="Migrate"/>.
		/// </summary>
		public static CrystalData Load(TagCompound tag)
		{
			if (tag == null)
				return default;
			int ver = tag.ContainsKey("ver") ? tag.GetInt("ver") : 1;
			tag = Migrate(tag, ver);
			if (tag.GetInt("t") <= 0)
				return default;
			return new CrystalData(IdOf(tag.GetString("a")), IdOf(tag.GetString("b")), tag.GetInt("q"), tag.GetInt("t"),
				CrystalTraits.Sanitize(tag.ContainsKey("tr") ? tag.GetInt("tr") : 0));
		}

		/// <summary>Rewrites an older layout into the current one. v1 -> v2 only adds the optional "tr", so nothing to rewrite.</summary>
		private static TagCompound Migrate(TagCompound tag, int fromVersion)
		{
			switch (fromVersion) {
				// case 1: (when SaveVersion becomes 2) fill the v2 fields from the v1 ones here, then fall through.
				default:
					return tag;
			}
		}

		private static int IdOf(string name) => AspectRegistry.TryGet(name ?? "", out AspectDef def) ? def.Id : AspectRegistry.None;

		// ---------- network (by id, 5 bytes since M3 T0: aspect A, aspect B, quality, tier, trait) ----------

		public void Write(BinaryWriter w)
		{
			w.Write(AspectA);
			w.Write(AspectB);
			w.Write(Quality);
			w.Write(Tier);
			w.Write(Trait);
		}

		/// <summary>Validates every byte; network input is untrusted.</summary>
		public static CrystalData Read(BinaryReader r)
		{
			byte a = r.ReadByte(), b = r.ReadByte(), q = r.ReadByte(), t = r.ReadByte(), tr = r.ReadByte();
			if (t == 0)
				return default;
			return new CrystalData(a, b, q, t, CrystalTraits.Sanitize(tr));
		}

		public bool Equals(CrystalData o) => AspectA == o.AspectA && AspectB == o.AspectB && Quality == o.Quality && Tier == o.Tier && Trait == o.Trait;

		public override bool Equals(object obj) => obj is CrystalData o && Equals(o);

		public override int GetHashCode() => HashCode.Combine(AspectA, AspectB, Quality, Tier, Trait);

		public static bool operator ==(CrystalData l, CrystalData r) => l.Equals(r);

		public static bool operator !=(CrystalData l, CrystalData r) => !l.Equals(r);
	}
}
