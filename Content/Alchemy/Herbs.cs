using ArcaneResonance.Common.Research;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Alchemy
{
	/// <summary>
	/// 苔铃 (土 2 生 1): earth herb. Trait "shade-loving": grows twice as fast below the surface layer.
	/// Lit, not glowing (chosen-design 6.3). Grows on stone, dirt, grass, mud, clay and pots.
	/// </summary>
	public sealed class MossbellTile : HerbTileBase
	{
		protected override Color MapColor => new(120, 150, 80);
		protected override int SeedType => ModContent.ItemType<MossbellSeeds>();
		protected override int HerbType => ModContent.ItemType<MossbellHerb>();
		protected override int[] Soil => new int[] { TileID.Stone, TileID.Dirt, TileID.Grass, TileID.Mud, TileID.JungleGrass, TileID.ClayBlock };
		public override byte Species => HerbSpecies.Mossbell;

		public override float Liking(int i, int j) => j > Main.worldSurface ? 2f : 1f;
	}

	public sealed class MossbellSeeds : HerbSeedBase
	{
		protected override int PlantTile => ModContent.TileType<MossbellTile>();

		public override void AddRecipes()
		{
			CreateRecipe(2)
				.AddIngredient(ItemID.Acorn)
				.AddIngredient(ItemID.Mushroom)
				.AddCondition(ResearchConditions.Unlocked(ResearchIds.HerbMossbell))
				.Register();
		}
	}

	public sealed class MossbellHerb : HerbItemBase
	{
		public override string Texture => "ArcaneResonance/Content/Alchemy/Mossbell";
	}

	/// <summary>
	/// 雨百合 (水 2 生 1): water herb. Traits "rain-loving" (x2 while raining) and "full-moon" (x1.5 on a full-moon night).
	/// Lit, not glowing. Grows on grass, dirt, mud, sand and pots.
	/// </summary>
	public sealed class RainlilyTile : HerbTileBase
	{
		protected override Color MapColor => new(120, 170, 255);
		protected override int SeedType => ModContent.ItemType<RainlilySeeds>();
		protected override int HerbType => ModContent.ItemType<RainlilyHerb>();
		protected override int[] Soil => new int[] { TileID.Grass, TileID.HallowedGrass, TileID.Dirt, TileID.Mud, TileID.JungleGrass, TileID.Sand };
		protected override int Dust => DustID.Water;
		public override byte Species => HerbSpecies.Rainlily;

		public override float Liking(int i, int j)
		{
			float k = Main.raining ? 2f : 1f;
			if (!Main.dayTime && Main.moonPhase == 0)
				k *= 1.5f;
			return k;
		}
	}

	public sealed class RainlilySeeds : HerbSeedBase
	{
		protected override int PlantTile => ModContent.TileType<RainlilyTile>();

		public override void AddRecipes()
		{
			CreateRecipe(2)
				.AddIngredient(ItemID.Acorn)
				.AddIngredient(ItemID.BottledWater)
				.AddCondition(ResearchConditions.Unlocked(ResearchIds.HerbRainlily))
				.Register();
		}
	}

	public sealed class RainlilyHerb : HerbItemBase
	{
		public override string Texture => "ArcaneResonance/Content/Alchemy/Rainlily";
	}
}
