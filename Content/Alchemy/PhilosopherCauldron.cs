using ArcaneResonance.Common;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Alchemy.Cauldron;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace ArcaneResonance.Content.Alchemy
{
	/// <summary>The three-tile cauldron adds the metal ladder and its own elixir recipes.</summary>
	public sealed class PhilosopherCauldronTE : CrucibleTE
	{
		/// <summary>Width of the tile in tiles (the frame stride is 18 px per tile).</summary>
		public const int TileWidth = 3;

		public override int MaxAspects => 5;
		public override int Capacity => 100;
		protected override int TileType => ModContent.TileType<PhilosopherCauldronTile>();

		public override bool IsTileValidForEntity(int x, int y)
		{
			Tile t = Main.tile[x, y];
			return t.HasTile && t.TileType == TileType && t.TileFrameX % (TileWidth * 18) == 0 && t.TileFrameY == 0;
		}

		internal AspectDef Fuse()
		{
			if (FindFusable() is not { } pair || !AspectRegistry.TryGet(pair.recipe.Product, out AspectDef product))
				return null;
			Contents.TrySpend(pair.a, 2);
			Contents.TrySpend(pair.b, 2);
			Contents.Add(product.Id, 3);
			return product;
		}

		internal bool Brew(int recipe)
		{
			if (!Water || recipe < 0 || recipe >= CauldronRecipes.All.Length || CauldronRecipes.All[recipe].Plan(Contents) is not { } plan)
				return false;
			foreach ((int aspect, int amount) in plan)
				Contents.TrySpend(aspect, amount);
			return true;
		}
	}

	/// <summary>贤者之釜 (3x2). Uses the same controls as the other pots.</summary>
	public sealed class PhilosopherCauldronTile : CrucibleTileBase
	{
		public override string LocalizationCategory => "M4C.Tiles";

		protected override CrucibleTE Entity => ModContent.GetInstance<PhilosopherCauldronTE>();
		protected override int ItemType => ModContent.ItemType<PhilosopherCauldronItem>();
		protected override Color MapColor => new(190, 170, 235);

		public override void SetStaticDefaults()
		{
			// Not base.SetStaticDefaults(): that sets up the 2x2 layout of the other crucibles.
			Main.tileFrameImportant[Type] = true;
			Main.tileNoAttach[Type] = true;
			Main.tileLavaDeath[Type] = false;
			TileObjectData.newTile.CopyFrom(TileObjectData.Style3x2);
			TileObjectData.newTile.Origin = new Point16(1, 1);
			TileObjectData.newTile.CoordinateHeights = new[] { 16, 16 };
			TileObjectData.newTile.HookPostPlaceMyPlayer = Entity.Generic_HookPostPlaceMyPlayer;
			TileObjectData.addTile(Type);
			AddMapEntry(MapColor, CreateMapEntryName());
			DustType = DustID.PurpleTorch;
			AnimationFrameHeight = 36; // M4 T3: the art has 4 frames of 54x36 stacked (docs/art/m4/Cauldron), the golden liquid moves
		}

		/// <summary>Advances by game ticks (never by draw frames): 4 frames, a new one every 12 ticks.</summary>
		public override void AnimateTile(ref int frame, ref int frameCounter)
		{
			if (++frameCounter >= 12) {
				frameCounter = 0;
				frame = (frame + 1) % 4;
			}
		}
	}

	public sealed class PhilosopherCauldronItem : ModItem
	{
		public override string LocalizationCategory => "M4C.Items";

		public override void SetDefaults()
		{
			Item.DefaultToPlaceableTile(ModContent.TileType<PhilosopherCauldronTile>());
			Item.width = 38;
			Item.height = 28;
			Item.rare = ItemRarityID.Cyan;
			Item.value = Item.sellPrice(gold: 8);
		}

		public override void AddRecipes() =>
			CreateRecipe()
				.AddIngredient(ModContent.ItemType<MithrilCrucibleItem>())
				.AddIngredient(ItemID.Ectoplasm, 4)
				.AddIngredient(ItemID.HallowedBar, 10)
				.AddTile(TileID.LunarCraftingStation)
				.AddCondition(ResearchConditions.Unlocked(CauldronResearch.NoteCauldron))
				.Register();
	}
}
