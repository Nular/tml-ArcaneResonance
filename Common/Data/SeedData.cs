using System;
using System.IO;
using Terraria.ModLoader.IO;

namespace ArcaneResonance.Common.Data
{
	/// <summary>
	/// A seed that carries data (chosen-design 3.2 杂交 / 性状; plan.md 2.2 #8).
	///   Species: B1's species id (append only, saved as is);
	///   TraitMask: bit per trait (yield, aspect bias, moon phase, light...);
	///   Generation: how many crosses deep, 0 = wild.
	/// Seeds stack only when the data is equal (use <see cref="CanStack"/> from ModItem.CanStack).
	/// shortcut: R0a stub; B1 defines the species and trait bits.
	/// </summary>
	public readonly struct SeedData : IEquatable<SeedData>
	{
		public const int SaveVersion = 1;

		public readonly byte Species;
		public readonly byte TraitMask;
		public readonly byte Generation;

		public SeedData(byte species, byte traitMask, byte generation)
		{
			Species = species;
			TraitMask = traitMask;
			Generation = generation;
		}

		public bool HasTrait(int bit) => (TraitMask & (1 << bit)) != 0;

		public TagCompound Save() => new() { ["ver"] = SaveVersion, ["species"] = Species, ["traits"] = TraitMask, ["gen"] = Generation };

		public static SeedData Load(TagCompound t) =>
			t == null ? default : new SeedData(t.GetByte("species"), t.GetByte("traits"), t.GetByte("gen"));

		public void Write(BinaryWriter w)
		{
			w.Write(Species);
			w.Write(TraitMask);
			w.Write(Generation);
		}

		public static SeedData Read(BinaryReader r) => new(r.ReadByte(), r.ReadByte(), r.ReadByte());

		public static bool CanStack(in SeedData a, in SeedData b) => a.Equals(b);

		public bool Equals(SeedData o) => Species == o.Species && TraitMask == o.TraitMask && Generation == o.Generation;

		public override bool Equals(object obj) => obj is SeedData o && Equals(o);

		public override int GetHashCode() => HashCode.Combine(Species, TraitMask, Generation);
	}
}
