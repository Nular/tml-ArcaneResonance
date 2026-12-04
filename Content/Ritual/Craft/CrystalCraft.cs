using System;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Content.Alchemy;
using Terraria;

namespace ArcaneResonance.Content.Ritual.Craft
{
	/// <summary>
	/// The crystal rules of the crafting rites (M3 T2-E, design m3-systems 5.6.7), kept out of the recipes so the rules read in one place and the
	/// recipes' filters stay one line. Pure functions of <see cref="CrystalData"/> and items: no world state except the open layers of the synthesis tree.
	/// </summary>
	public static class CrystalCraft
	{
		/// <summary>Quality lost when two crystals are fused (design C1: the mean of both, -10).</summary>
		public const int FuseQualityLoss = 10;

		/// <summary>The crystal an item carries, or an empty one.</summary>
		public static CrystalData Of(Item item) => item?.ModItem is ArcaneCrystal c ? c.Data : default;

		/// <summary>A crystal of exactly tier 3 without a trait: what 融晶, 地利融晶 and 淬晶 take (a tier 4 or quenched crystal is never an input, so nothing is lost by a slip).</summary>
		public static bool IsPlain3(in CrystalData d) => !d.IsEmpty && !d.IsStarCore && d.Tier == CrystalData.MaxGrowTier && d.Trait == 0; // a star core (M4) is tier 3 with no trait too, but these rites rebuild a crystal from A and B and would lose the third slot

		public static bool IsPlain3(Item item) => IsPlain3(Of(item));

		/// <summary>M4 T2-F: the crystal is a single-aspect 以太 crystal (what fusing 光 and 灵 makes once the Moon Lord is down).</summary>
		public static bool IsAether(in CrystalData d) => !d.IsEmpty && !d.IsStarCore && d.AspectA == IdOf("Aether") && d.AspectA != AspectRegistry.None;

		private static bool Named(string name, out int id)
		{
			id = AspectRegistry.None;
			if (!AspectRegistry.TryGet(name, out AspectDef def))
				return false;
			id = def.Id;
			return true;
		}

		/// <summary>Id of the aspect called <paramref name="name"/>, or <see cref="AspectRegistry.None"/> (a name that is not registered never matches).</summary>
		public static int IdOf(string name) => Named(name, out int id) ? id : AspectRegistry.None;

		/// <summary>The crystal satisfies the aspect called <paramref name="name"/> (it has it, or its two aspects are the two parents of it).</summary>
		public static bool Satisfies(in CrystalData d, string name) => Named(name, out int id) && d.Satisfies(id);

		/// <summary>
		/// 融晶 (C1): what fusing the crystals <paramref name="a"/> and <paramref name="b"/> makes, or false when nothing reacts.
		/// Each of the (up to two) aspects of one is tried against each of the other, in order; the first pair with a recipe in the synthesis tree
		/// (<see cref="AspectTree.RecipeFor"/>, its layer open) decides. 光 and 灵 are never a product here (only 地利融晶 makes them, design 5.6.7); 以太 is, once layer 4 is open (M4 T2-F: 光 + 灵, the rite itself asks for space, see CraftRites.Fuse), and an opposite
		/// diagonal (火+水, 土+风) gives 乱 or 虚 like the tree says. The result is a single-aspect crystal of tier 3, quality = the mean - 10.
		/// </summary>
		public static bool TryFuse(in CrystalData a, in CrystalData b, out CrystalData result)
		{
			result = default;
			if (a.IsEmpty || b.IsEmpty || a.IsStarCore || b.IsStarCore)
				return false;
			Span<int> pa = stackalloc int[2], pb = stackalloc int[2];
			int na = Aspects(a, pa), nb = Aspects(b, pb);
			int light = IdOf("Light"), spirit = IdOf("Spirit");
			for (int i = 0; i < na; i++) {
				for (int j = 0; j < nb; j++) {
					if (pa[i] == pb[j])
						continue;
					AspectRecipe r = AspectTree.RecipeFor(pa[i], pb[j]);
					if (r == null || !AspectTree.IsLayerOpen(r.Layer) || !AspectRegistry.TryGet(r.Product, out AspectDef product))
						continue;
					if (product.Id == light || product.Id == spirit)
						continue;
					int quality = Math.Max(0, (a.Quality + b.Quality) / 2 - FuseQualityLoss);
					result = new CrystalData(product.Id, AspectRegistry.None, quality, CrystalData.MaxGrowTier);
					return true;
				}
			}
			return false;
		}

		private static int Aspects(in CrystalData d, Span<int> into)
		{
			int n = 0;
			if (d.AspectA != AspectRegistry.None)
				into[n++] = d.AspectA;
			if (d.AspectB != AspectRegistry.None)
				into[n++] = d.AspectB;
			return n;
		}

		/// <summary>
		/// 铸符 (C6): does this crystal fit the rune of the shard? Index 0-5 = R1-R6 (<see cref="RuneNames"/>). The design only names an example ("晶泪＝混合魔素"),
		/// so each rune asks for the aspect of its boss's theme: 晶泪 晶构, 双瞳 乱, 锈蚀 腐, 卡榫 律, 荆刺 生, 古砖 土.
		/// A crystal of the two parents counts (土·律 for 晶构, 生·虚 for 腐, a 生·水 for 生), like <see cref="CrystalData.Satisfies"/> / <see cref="CrystalData.HasPart"/>.
		/// </summary>
		public static bool RuneCoreOk(int runeIndex, in CrystalData core)
		{
			if (core.IsEmpty || core.IsStarCore || core.Tier < CrystalData.MaxGrowTier)
				return false;
			return runeIndex switch {
				0 => Satisfies(core, "Crystalline"),
				1 => core.Has(AspectRegistry.Chaos),
				2 => Satisfies(core, "Decay"),
				3 => core.Has(AspectRegistry.Order),
				4 => core.HasPart(AspectRegistry.Life),
				5 => core.HasPart(AspectRegistry.Earth),
				_ => false,
			};
		}
	}
}
