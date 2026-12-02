using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Alchemy
{
	/// <summary>
	/// 魔化汞液 (M3 S3c, design 5.7.4 汞阶祭品). Design has the Brass Crucible brew it from "雾魔素量3点+瓶装水",
	/// but 雾 (Mist) can never reach a crucible's Contents in this build: that needs the Mithril Crucible's "融合"
	/// (design 3.3), which no task has built yet, and no raw item carries 雾 either. shortcut: a plain crafting
	/// recipe instead (vanilla has no mercury bar, so silver - "quicksilver" - stands in for it with bottled
	/// water). Revisit and switch to the crucible recipe once 融合 or a 雾-bearing item exists.
	/// </summary>
	public sealed class EnchantedMercury : ModItem
	{
		public override void SetDefaults()
		{
			Item.width = 20;
			Item.height = 26;
			Item.maxStack = Item.CommonMaxStack;
			Item.rare = ItemRarityID.LightRed;
			Item.value = Item.sellPrice(silver: 8);
			Item.UseSound = SoundID.Item4;
		}

		public override void AddRecipes()
		{
			CreateRecipe()
				.AddIngredient(ItemID.BottledWater, 2)
				.AddIngredient(ItemID.SilverBar, 2)
				.AddTile(TileID.Bottles)
				.Register();
		}
	}
}
