using ArcaneResonance.Common.Aspects;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Alchemy
{
	/// <summary>
	/// 魔化汞液 (M3 S3c, design 5.7.4 汞阶祭品, M3 T2-E: back to the crucible recipe of the design). The design brews it from 3 points of 雾 (Mist) and the
	/// bottled water of the pot. 雾 reaches a crucible only through the mithril crucible's 融合 (design 3.3), which exists since the R3 round, so the
	/// stand-in crafting recipe of S3c (2 bottled water + 2 silver bars at a bottle) is gone and <see cref="Brew"/> is the recipe.
	/// <see cref="Brew"/> is a <see cref="CrucibleRecipe"/> of the central table <see cref="CrucibleRecipes.All"/> (Crucible.cs, the integrator's file, no
	/// registration port): the integrator appends <c>EnchantedMercury.Brew</c> as the LAST entry of that array (the index goes over the network, append only).
	/// Until it is appended the item has no source (the debugger kits of group E and the rebinding rites give it).
	/// The recipe has two aspect slots, so the second is water with 0 needed: the pot's water is the "bottled water", and 水 in the pot is not spent.
	/// </summary>
	public sealed class EnchantedMercury : ModItem
	{
		/// <summary>3 points of 雾 in a pot that has water (the mithril crucible after a 融合 of 水 and 风) make one bottle.</summary>
		public static CrucibleRecipe Brew => new(MistId, 3, AspectRegistry.Water, 0, () => ModContent.ItemType<EnchantedMercury>());

		private static int MistId => AspectRegistry.TryGet("Mist", out AspectDef mist) ? mist.Id : AspectRegistry.Water;

		public override void SetDefaults()
		{
			Item.width = 20;
			Item.height = 26;
			Item.maxStack = Item.CommonMaxStack;
			Item.rare = ItemRarityID.LightRed;
			Item.value = Item.sellPrice(silver: 8);
			Item.UseSound = SoundID.Item4;
		}
	}
}
