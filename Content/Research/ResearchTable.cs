using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace ArcaneResonance.Content.Research
{
	/// <summary>研究桌 (3x2). Right-click opens the note panel. Research is personal, so no tile entity or lock is needed yet.</summary>
	public sealed class ResearchTableTile : ModTile
	{
		public override void SetStaticDefaults()
		{
			Main.tileFrameImportant[Type] = true;
			Main.tileNoAttach[Type] = true;
			Main.tileTable[Type] = true;
			Main.tileLavaDeath[Type] = true;
			TileID.Sets.HasOutlines[Type] = false;
			TileObjectData.newTile.CopyFrom(TileObjectData.Style3x2);
			TileObjectData.newTile.CoordinateHeights = new[] { 16, 16 };
			TileObjectData.addTile(Type);
			AddMapEntry(new Color(140, 95, 55), CreateMapEntryName());
			DustType = DustID.WoodFurniture;
		}

		public override bool RightClick(int i, int j)
		{
			ResearchUISystem.Toggle(new Point(i, j));
			return true;
		}

		public override void MouseOver(int i, int j)
		{
			Player player = Main.LocalPlayer;
			player.noThrow = 2;
			player.cursorItemIconEnabled = true;
			player.cursorItemIconID = ModContent.ItemType<ResearchTableItem>();
		}
	}

	public sealed class ResearchTableItem : ModItem
	{
		public override void SetDefaults()
		{
			Item.DefaultToPlaceableTile(ModContent.TileType<ResearchTableTile>());
			Item.width = 32;
			Item.height = 24;
			Item.value = Item.sellPrice(silver: 30);
		}

		public override void AddRecipes()
		{
			CreateRecipe()
				.AddRecipeGroup(RecipeGroupID.Wood, 15)
				.AddIngredient(ItemID.Torch, 3)
				.AddTile(TileID.WorkBenches)
				.Register();
		}
	}
}
