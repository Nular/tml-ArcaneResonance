using System.Collections.Generic;
using ArcaneResonance.Common.Research;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.Enums;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace ArcaneResonance.Content.Alchemy
{
	/// <summary>
	/// 夜焰花: the slice's one herb. Three growth stages in frameX (0 / 18 / 36), advanced by RandomUpdate on the server.
	/// Mature plants drop 1-2 blooms and a seed. Grows on grass, dirt, clay pots and planter boxes.
	/// shortcut: no traits, moon phase or hybridising yet (B adds them).
	/// </summary>
	public sealed class EmberbloomTile : ModTile
	{
		public const int StageWidth = 18;
		public const int MatureStage = 2;

		public override void SetStaticDefaults()
		{
			Main.tileFrameImportant[Type] = true;
			Main.tileNoFail[Type] = true;
			Main.tileObsidianKill[Type] = true;
			TileID.Sets.SwaysInWindBasic[Type] = true;
			TileObjectData.newTile.CopyFrom(TileObjectData.StyleAlch);
			TileObjectData.newTile.AnchorValidTiles = new int[] { TileID.Grass, TileID.HallowedGrass, TileID.Dirt, TileID.ClayBlock, TileID.Mud, TileID.JungleGrass };
			TileObjectData.newTile.AnchorAlternateTiles = new int[] { TileID.ClayPot, TileID.PlanterBox };
			TileObjectData.newTile.CoordinateHeights = new[] { 16 }; // placeholder sheet is 16 px frames, not vanilla's 20
			TileObjectData.newTile.DrawYOffset = 2;
			TileObjectData.addTile(Type);
			AddMapEntry(new Color(255, 120, 50), CreateMapEntryName());
			HitSound = SoundID.Grass;
			DustType = DustID.Torch;
		}

		public static int Stage(Tile t) => t.TileFrameX / StageWidth;

		public override bool CanPlace(int i, int j) => true;

		public override void RandomUpdate(int i, int j)
		{
			// Runs on the server / single player only.
			Tile t = Main.tile[i, j];
			if (Stage(t) >= MatureStage)
				return;
			t.TileFrameX += StageWidth;
			if (Main.netMode == NetmodeID.Server)
				NetMessage.SendTileSquare(-1, i, j, 1);
		}

		public override IEnumerable<Item> GetItemDrops(int i, int j)
		{
			if (Stage(Main.tile[i, j]) >= MatureStage) {
				yield return new Item(ModContent.ItemType<EmberbloomHerb>(), Main.rand.Next(1, 3));
				yield return new Item(ModContent.ItemType<EmberbloomSeeds>(), Main.rand.Next(1, 3));
			}
			else
				yield return new Item(ModContent.ItemType<EmberbloomSeeds>());
		}

		public override void SetSpriteEffects(int i, int j, ref Microsoft.Xna.Framework.Graphics.SpriteEffects effects)
		{
			if (i % 2 == 1)
				effects = Microsoft.Xna.Framework.Graphics.SpriteEffects.FlipHorizontally;
		}

		public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
		{
			// Fire herb: the bloom glows faintly (chosen-design 6.3).
			if (Stage(Main.tile[i, j]) >= MatureStage) {
				r = 0.35f;
				g = 0.15f;
				b = 0.05f;
			}
		}
	}

	public sealed class EmberbloomSeeds : ModItem
	{
		public override void SetDefaults()
		{
			Item.DefaultToPlaceableTile(ModContent.TileType<EmberbloomTile>());
			Item.width = 20;
			Item.height = 20;
			Item.maxStack = Item.CommonMaxStack;
			Item.value = Item.sellPrice(copper: 50);
		}

		public override void AddRecipes()
		{
			CreateRecipe(2)
				.AddIngredient(ItemID.Acorn)
				.AddIngredient(ItemID.Torch, 3)
				.AddCondition(ResearchConditions.Unlocked(ResearchIds.HerbEmberbloom))
				.Register();
		}
	}

	public sealed class EmberbloomHerb : ModItem
	{
		public override string Texture => "ArcaneResonance/Content/Alchemy/Emberbloom";

		public override void SetStaticDefaults() => Item.ResearchUnlockCount = 25;

		public override void SetDefaults()
		{
			Item.width = 24;
			Item.height = 26;
			Item.maxStack = Item.CommonMaxStack;
			Item.value = Item.sellPrice(silver: 2);
			Item.rare = ItemRarityID.Blue;
		}
	}
}
