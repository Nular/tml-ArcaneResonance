using ArcaneResonance.Common.Research;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Alchemy
{
	/// <summary>
	/// 夜焰花 (火 2 律 1): fire herb. Trait "night-blooming": grows twice as fast at night. The mature bloom glows (chosen-design 6.3).
	/// Grows on grass, dirt, clay, mud, clay pots and planter boxes.
	/// </summary>
	public sealed class EmberbloomTile : HerbTileBase
	{
		protected override Color MapColor => new(255, 120, 50);
		protected override int SeedType => ModContent.ItemType<EmberbloomSeeds>();
		protected override int HerbType => ModContent.ItemType<EmberbloomHerb>();
		protected override int[] Soil => new int[] { TileID.Grass, TileID.HallowedGrass, TileID.Dirt, TileID.ClayBlock, TileID.Mud, TileID.JungleGrass };
		protected override Vector3 MatureLight => new(0.35f, 0.15f, 0.05f);
		protected override int Dust => DustID.Torch;
		public override byte Species => HerbSpecies.Emberbloom;

		public override float Liking(int i, int j) => Main.dayTime ? 1f : 2f;
	}

	public sealed class EmberbloomSeeds : HerbSeedBase
	{
		protected override int PlantTile => ModContent.TileType<EmberbloomTile>();

		public override void AddRecipes()
		{
			CreateRecipe(2)
				.AddIngredient(ItemID.Acorn)
				.AddIngredient(ItemID.Torch, 3)
				.AddCondition(ResearchConditions.Unlocked(ResearchIds.HerbEmberbloom))
				.Register();
		}
	}

	public sealed class EmberbloomHerb : HerbItemBase
	{
		public override string Texture => "ArcaneResonance/Content/Alchemy/Emberbloom";
	}
}
