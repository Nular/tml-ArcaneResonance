using System;
using System.IO;
using ArcaneResonance.Common.Aspects;
using Microsoft.Xna.Framework;
using Terraria.ModLoader.IO;

namespace ArcaneResonance.Common.Data
{
	/// <summary>
	/// Data of one crystal (plan-review 1.2): 1-2 aspects, quality 0-100, tier 1-4, and (M3 T0, v2) a trait.
	/// M4 T0 (v3, m4-systems 4.2): a star core has a third aspect slot (<see cref="AspectC"/>). It holds three distinct BASE aspects (ids 0-7, ascending),
	/// is always tier 3 and has no trait. It exists for one job, the core of a rite that needs three aspects (the sky seal for the Moon Lord), and it
	/// is not a "plain tier 3 crystal" (<c>CrystalCraft.IsPlain3</c> refuses it), so no rite that rebuilds a crystal from A and B can take it and lose the third slot.
	/// B grows it (up to <see cref="MaxGrowTier"/>), the quench rite makes tier 4 and traits, A reads it as a book core, C reads it as a rite core.
	/// Stacking rule: two crystals stack only when all six fields are equal (<see cref="Equals(CrystalData)"/>).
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
		// The third aspect plus 1, 0 = none, so default(CrystalData) (the "no crystal") has no third slot without any special case.
		private readonly byte thirdPlusOne;

		/// <summary>
		/// The third aspect of a star core (a base aspect), <see cref="AspectRegistry.None"/> for every other crystal. Only a star core has one.
		/// </summary>
		public byte AspectC => thirdPlusOne == 0 ? AspectRegistry.None : (byte)(thirdPlusOne - 1);

		/// <summary>True for a star core: three base aspects (A, B, C), tier 3, no trait.</summary>
		public bool IsStarCore => thirdPlusOne != 0 && !IsEmpty;

		/// <param name="aspectC">
		/// Only for a star core: when it is set, aspectA, aspectB and aspectC must be three different base aspects (0-7); they are put in ascending order,
		/// the tier becomes 3 and the trait none. Any other combination (a composite, a repeat, an empty one) drops the third slot and builds the ordinary crystal.
		/// </param>
		public CrystalData(int aspectA, int aspectB, int quality, int tier, CrystalTrait trait = CrystalTrait.None, int aspectC = AspectRegistry.None)
		{
			byte a = ToByte(aspectA), b = ToByte(aspectB), c = ToByte(aspectC);
			byte third = 0;
			if (c != AspectRegistry.None && IsBase(a) && IsBase(b) && IsBase(c) && a != b && a != c && b != c) {
				if (a > b)
					(a, b) = (b, a);
				if (b > c)
					(b, c) = (c, b);
				if (a > b)
					(a, b) = (b, a);
				third = (byte)(c + 1);
				tier = MaxGrowTier;
				trait = CrystalTrait.None;
			}
			else {
				// Order the pair so (Fire, Order) and (Order, Fire) are the same crystal.
				if (a == AspectRegistry.None || (b != AspectRegistry.None && b < a))
					(a, b) = (b, a);
				if (a == b)
					b = AspectRegistry.None;
			}
			AspectA = a;
			AspectB = b;
			thirdPlusOne = third;
			Quality = (byte)Math.Clamp(quality, 0, MaxQuality);
			Tier = (byte)Math.Clamp(tier, 1, MaxTier);
			Trait = (byte)CrystalTraits.Sanitize((int)trait);
		}

		private static bool IsBase(byte aspect) => aspect < AspectRegistry.BaseCount;

		/// <summary>This crystal with another trait (the quench rite). A star core keeps its three aspects and takes no trait.</summary>
		public CrystalData WithTrait(CrystalTrait trait) => new(AspectA, AspectB, Quality, Tier, trait, AspectC);

		/// <summary>This crystal at another tier (clamped to 1-<see cref="MaxTier"/>). A star core keeps its three aspects and stays tier 3.</summary>
		public CrystalData WithTier(int tier) => new(AspectA, AspectB, Quality, tier, TraitValue, AspectC);

		public CrystalTrait TraitValue => (CrystalTrait)Trait;

		private static byte ToByte(int aspect) => aspect >= 0 && aspect < AspectRegistry.Count ? (byte)aspect : AspectRegistry.None;

		/// <summary>default(CrystalData) has Tier 0 and means "no crystal".</summary>
		public bool IsEmpty => Tier == 0 || AspectA == AspectRegistry.None;

		public bool IsComposite => AspectB != AspectRegistry.None;

		public bool Has(int aspect) => !IsEmpty && aspect != AspectRegistry.None && (AspectA == aspect || AspectB == aspect || (thirdPlusOne != 0 && AspectC == aspect));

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
			return PartOf(AspectA, aspect) || PartOf(AspectB, aspect); // a star core holds base aspects only, so its third slot is never part of a composite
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
			if (IsStarCore) // three base slots: both parents of the composite are among them
				return Has(def.ParentA) && Has(def.ParentB);
			return (AspectA == def.ParentA && AspectB == def.ParentB) || (AspectA == def.ParentB && AspectB == def.ParentA);
		}

		/// <summary>Main colour: aspect A, mixed with B for composites.</summary>
		public Color Color
		{
			get {
				if (IsEmpty)
					return Color.White;
				Color a = AspectRegistry.Get(AspectA).Color;
				if (IsStarCore) // the mean of the three colours
					return Color.Lerp(Color.Lerp(a, AspectRegistry.Get(AspectB).Color, 0.5f), AspectRegistry.Get(AspectC).Color, 1f / 3f);
				return IsComposite ? Color.Lerp(a, AspectRegistry.Get(AspectB).Color, 0.5f) : a;
			}
		}

		/// <summary>"火·律" style name from the localized aspect names.</summary>
		public string AspectText =>
			IsEmpty ? "?" : IsStarCore
				? AspectRegistry.Get(AspectA).DisplayName.Value + "·" + AspectRegistry.Get(AspectB).DisplayName.Value + "·" + AspectRegistry.Get(AspectC).DisplayName.Value
				: IsComposite
				? AspectRegistry.Get(AspectA).DisplayName.Value + "·" + AspectRegistry.Get(AspectB).DisplayName.Value
				: AspectRegistry.Get(AspectA).DisplayName.Value;

		// ---------- save (by aspect name) ----------

		/// <summary>2 since M3 T0: adds "tr" (the trait number, written only when set). A v1 save has none and reads as no trait.
		/// 3 since M4 T0: adds "c" (the third aspect name of a star core, written only when set). A v1 / v2 save has none, so AspectC is None.</summary>
		public const int SaveVersion = 3;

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
			if (thirdPlusOne != 0)
				tag["c"] = AspectRegistry.Get(AspectC).Name;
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
				CrystalTraits.Sanitize(tag.ContainsKey("tr") ? tag.GetInt("tr") : 0), tag.ContainsKey("c") ? IdOf(tag.GetString("c")) : AspectRegistry.None);
		}

		/// <summary>Rewrites an older layout into the current one. v1 -> v2 -> v3 only add the optional "tr" and "c", so nothing to rewrite.</summary>
		private static TagCompound Migrate(TagCompound tag, int fromVersion)
		{
			switch (fromVersion) {
				// case 1: (when SaveVersion becomes 2) fill the v2 fields from the v1 ones here, then fall through.
				default:
					return tag;
			}
		}

		private static int IdOf(string name) => AspectRegistry.TryGet(name ?? "", out AspectDef def) ? def.Id : AspectRegistry.None;

		// ---------- network (by id, 6 bytes since M4 T0: aspect A, aspect B, quality, tier, trait, aspect C; 5 bytes in M3) ----------

		public void Write(BinaryWriter w)
		{
			w.Write(AspectA);
			w.Write(AspectB);
			w.Write(Quality);
			w.Write(Tier);
			w.Write(Trait);
			w.Write(AspectC);
		}

		/// <summary>Validates every byte; network input is untrusted.</summary>
		public static CrystalData Read(BinaryReader r)
		{
			byte a = r.ReadByte(), b = r.ReadByte(), q = r.ReadByte(), t = r.ReadByte(), tr = r.ReadByte(), c = r.ReadByte();
			if (t == 0)
				return default;
			return new CrystalData(a, b, q, t, CrystalTraits.Sanitize(tr), c); // a bad third slot (not three different base aspects) is dropped by the constructor
		}

		public bool Equals(CrystalData o) => AspectA == o.AspectA && AspectB == o.AspectB && Quality == o.Quality && Tier == o.Tier && Trait == o.Trait && thirdPlusOne == o.thirdPlusOne;

		public override bool Equals(object obj) => obj is CrystalData o && Equals(o);

		public override int GetHashCode() => HashCode.Combine(AspectA, AspectB, Quality, Tier, Trait, thirdPlusOne);

		public static bool operator ==(CrystalData l, CrystalData r) => l.Equals(r);

		public static bool operator !=(CrystalData l, CrystalData r) => !l.Equals(r);
	}
}
