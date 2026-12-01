using System;
using System.IO;
using Terraria;
using Terraria.ModLoader.IO;

namespace ArcaneResonance.Common.Data
{
	/// <summary>
	/// 镶嵌 (chosen-design 3.2 / 7.3 gear zone): the crystal set into a magic weapon (plan.md 2.2 #6).
	/// M2: one slot (<see cref="Gem0"/>). M3 adds a second slot; the save keeps a version for that.
	/// The glyph book cannot take an inlay (plan.md 6.2 #2, default, user may change).
	/// shortcut: R0a stub. B2 owns the GlobalItem that stores it and calls <see cref="SetReader"/>.
	/// </summary>
	public readonly struct InlayData : IEquatable<InlayData>
	{
		public const int SaveVersion = 1;

		public readonly CrystalData Gem0;

		public InlayData(CrystalData gem0) => Gem0 = gem0;

		public bool IsEmpty => Gem0.IsEmpty;

		public TagCompound Save() => new() { ["ver"] = SaveVersion, ["gem0"] = Gem0.Save() };

		public static InlayData Load(TagCompound tag) =>
			tag == null ? default : new InlayData(tag.ContainsKey("gem0") ? CrystalData.Load(tag.GetCompound("gem0")) : default);

		public void Write(BinaryWriter w) => Gem0.Write(w);

		public static InlayData Read(BinaryReader r) => new(CrystalData.Read(r));

		public bool Equals(InlayData o) => Gem0 == o.Gem0;

		public override bool Equals(object obj) => obj is InlayData o && Equals(o);

		public override int GetHashCode() => Gem0.GetHashCode();

		private static Func<Item, InlayData?> reader = _ => null;

		/// <summary>B2: how to read the inlay of an item (its GlobalItem). Common code never references Content types.</summary>
		public static void SetReader(Func<Item, InlayData?> read) => reader = read ?? (_ => null);

		/// <summary>The item's inlay, false for items without one.</summary>
		public static bool TryGet(Item item, out InlayData inlay)
		{
			InlayData? got = item == null || item.IsAir ? null : reader(item);
			inlay = got ?? default;
			return got.HasValue && !inlay.IsEmpty;
		}

		internal static void Unload() => reader = _ => null;
	}
}
