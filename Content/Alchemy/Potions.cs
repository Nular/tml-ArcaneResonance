using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Alchemy
{
	/// <summary>
	/// 火·律药剂 (Fire 6 + Order 4 in the clay pot): rite offering for 镜光帷幕 (chosen-design 5.3). Not drinkable.
	/// </summary>
	public sealed class FireOrderDraught : ModItem
	{
		public override void SetStaticDefaults() => Item.ResearchUnlockCount = 5;

		public override void SetDefaults()
		{
			Item.width = 20;
			Item.height = 26;
			Item.maxStack = 30;
			Item.rare = ItemRarityID.Green;
			Item.value = Item.sellPrice(silver: 20);
		}

		public override void PostUpdate() => Lighting.AddLight(Item.Center, 0.4f, 0.3f, 0.12f); // fire / order glow (6.3)
	}

	/// <summary>
	/// 苔铃滋补剂 (Earth 4 + Life 4): Ironskin for 4 minutes. A vanilla buff, so it adds no damage multiplier (chosen-design 7.3).
	/// </summary>
	public sealed class MossTonic : ModItem
	{
		public override void SetStaticDefaults() => Item.ResearchUnlockCount = 20;

		public override void SetDefaults()
		{
			Item.width = 20;
			Item.height = 26;
			Item.useStyle = ItemUseStyleID.DrinkLiquid;
			Item.useAnimation = 17;
			Item.useTime = 17;
			Item.useTurn = true;
			Item.UseSound = SoundID.Item3;
			Item.maxStack = 30;
			Item.consumable = true;
			Item.rare = ItemRarityID.Blue;
			Item.value = Item.sellPrice(silver: 2);
			Item.buffType = BuffID.Ironskin;
			Item.buffTime = 4 * 60 * 60;
		}
	}

	/// <summary>
	/// 雨露药剂 (Water 4 + Life 4): heals 70 life, with potion sickness like any healing potion.
	/// Between the lesser (50) and normal (100) healing potion, for the pre-Eye stage.
	/// </summary>
	public sealed class RainDraught : ModItem
	{
		public override void SetStaticDefaults() => Item.ResearchUnlockCount = 20;

		public override void SetDefaults()
		{
			Item.width = 20;
			Item.height = 26;
			Item.useStyle = ItemUseStyleID.DrinkLiquid;
			Item.useAnimation = 17;
			Item.useTime = 17;
			Item.useTurn = true;
			Item.UseSound = SoundID.Item3;
			Item.maxStack = 30;
			Item.consumable = true;
			Item.rare = ItemRarityID.Blue;
			Item.value = Item.sellPrice(silver: 2);
			Item.healLife = 70;
			Item.potion = true;
		}
	}
}

namespace ArcaneResonance.Content.Alchemy
{
	/// <summary>
	/// 热汤药剂 (brass crucible: Fire 4 + Water 4 + Life 4): Warmth for 8 minutes, and the offering of the Deerclops rite
	/// (plan.md 4.3). A vanilla buff, so it adds no damage multiplier (chosen-design 7.3).
	/// </summary>
	public sealed class HeartyBroth : ModItem
	{
		public override void SetStaticDefaults() => Item.ResearchUnlockCount = 20;

		public override void SetDefaults()
		{
			Item.width = 20;
			Item.height = 26;
			Item.useStyle = ItemUseStyleID.DrinkLiquid;
			Item.useAnimation = 17;
			Item.useTime = 17;
			Item.useTurn = true;
			Item.UseSound = SoundID.Item3;
			Item.maxStack = 30;
			Item.consumable = true;
			Item.rare = ItemRarityID.Green;
			Item.value = Item.sellPrice(silver: 10);
			Item.buffType = BuffID.Warmth;
			Item.buffTime = 8 * 60 * 60;
		}

		public override void PostUpdate() => Lighting.AddLight(Item.Center, 0.3f, 0.18f, 0.08f); // warm fire glow
	}

	/// <summary>
	/// 血水 (血苔 2 + bottled water, or Life 3 + Chaos 3 in any crucible): offering of the Blood Moon ward (plan.md 4.3). Not drinkable.
	/// </summary>
	public sealed class BloodWater : ModItem
	{
		public override void SetStaticDefaults() => Item.ResearchUnlockCount = 5;

		public override void SetDefaults()
		{
			Item.width = 20;
			Item.height = 26;
			Item.maxStack = 30;
			Item.rare = ItemRarityID.Green;
			Item.value = Item.sellPrice(silver: 8);
		}

		public override void AddRecipes()
		{
			CreateRecipe()
				.AddIngredient(ModContent.ItemType<BloodmossItem>(), 2)
				.AddIngredient(ItemID.BottledWater)
				.AddTile(TileID.Bottles)
				.Register();
		}
	}
}
