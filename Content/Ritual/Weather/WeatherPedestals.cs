using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.World;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Weather
{
	/// <summary>唤风基座 (1x2): the pedestal of the wind rites (call wind, calm wind, stop rain).</summary>
	public sealed class WindPedestalTile : PedestalTileBase
	{
		protected override Color MapColor => new(170, 230, 210);

		protected override int ItemType => ModContent.ItemType<WindPedestalItem>();

		public override void SetStaticDefaults()
		{
			base.SetStaticDefaults();
			DustType = DustID.Cloud;
		}
	}

	public sealed class WindPedestalItem : ModItem
	{
		public override void SetDefaults()
		{
			Item.DefaultToPlaceableTile(ModContent.TileType<WindPedestalTile>());
			Item.width = 16;
			Item.height = 30;
			Item.maxStack = Item.CommonMaxStack;
			Item.value = Item.sellPrice(silver: 5);
		}

		public override void AddRecipes()
		{
			CreateRecipe()
				.AddIngredient(ItemID.StoneBlock, 5)
				.AddIngredient(ItemID.Cobweb, 5)
				.AddTile(TileID.WorkBenches)
				.AddCondition(ResearchConditions.Unlocked(LeyResearchIds.Wind))
				.Register();
		}
	}

	/// <summary>晨昏基座 (1x2): the pedestal of the twilight rites (dawn, dusk, end the blood moon, lock the moon).</summary>
	public sealed class DuskPedestalTile : PedestalTileBase
	{
		protected override Color MapColor => new(255, 190, 120);

		protected override int ItemType => ModContent.ItemType<DuskPedestalItem>();
	}

	public sealed class DuskPedestalItem : ModItem
	{
		public override void SetDefaults()
		{
			Item.DefaultToPlaceableTile(ModContent.TileType<DuskPedestalTile>());
			Item.width = 16;
			Item.height = 30;
			Item.maxStack = Item.CommonMaxStack;
			Item.value = Item.sellPrice(silver: 5);
		}

		public override void AddRecipes()
		{
			CreateRecipe()
				.AddIngredient(ItemID.StoneBlock, 5)
				.AddIngredient(ItemID.Torch, 3)
				.AddIngredient(ItemID.FallenStar)
				.AddTile(TileID.WorkBenches)
				.AddCondition(ResearchConditions.Unlocked(LeyResearchIds.Twilight))
				.Register();
		}
	}
}
