using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using ArcaneResonance.Common.Research;

namespace ArcaneResonance.Content.Alchemy
{
	/// <summary>A four-aspect crucible that can fuse a selected pair.</summary>
	public sealed class MithrilCrucibleTE : CrucibleTE
	{
		public override int MaxAspects => 4;
		public override int Capacity => 60;
		protected override int TileType => ModContent.TileType<MithrilCrucibleTile>();
	}

	public sealed class MithrilCrucibleTile : CrucibleTileBase
	{
		protected override CrucibleTE Entity => ModContent.GetInstance<MithrilCrucibleTE>();
		protected override int ItemType => ModContent.ItemType<MithrilCrucibleItem>();
		protected override Color MapColor => new(150, 170, 190);

		public override void SetStaticDefaults()
		{
			base.SetStaticDefaults();
			DustType = DustID.PlatinumCoin;
		}
	}

	public sealed class MithrilCrucibleItem : ModItem
	{
		public override void SetDefaults()
		{
			Item.DefaultToPlaceableTile(ModContent.TileType<MithrilCrucibleTile>());
			Item.width = 28;
			Item.height = 24;
			Item.rare = ItemRarityID.Pink;
			Item.value = Item.sellPrice(gold: 1);
		}

		public override void AddRecipes()
		{
			// A world has either mythril or orichalcum ore, so either bar works; both use the same anvil tile id.
			foreach (int bar in new[] { ItemID.MythrilBar, ItemID.OrichalcumBar })
				CreateRecipe()
					.AddIngredient(ModContent.ItemType<BrassCrucibleItem>())
					.AddIngredient(bar, 6)
					.AddTile(TileID.MythrilAnvil)
					.AddCondition(Common.Research.ResearchConditions.Unlocked(B1ResearchIds.BrassCrucible))
					.Register();
		}
	}
}
