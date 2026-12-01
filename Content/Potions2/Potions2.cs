using ArcaneResonance.Common.Fx;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Mana;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Potions2
{
	/// <summary>
	/// B2 draughts (plan.md 4.3). Made at a placed bottle / alchemy table after research <see cref="B2ResearchIds.Potions"/>.
	///   明眸药剂 Bright Eye   offering of the Brain of Cthulhu rite (R5); drunk: vanilla Hunter for 5 min (shows hidden enemies).
	///   律药剂   Order        offering of the Goblin Army ward (R5); not drinkable, glows like the M1 fire·order draught.
	///   护心药剂 Heartguard   the potion-zone sample: +5% damage for 8 min (all classes), through ArcaneZones.AddPotion.
	/// Vanilla buffs (Hunter) add no damage multiplier (chosen-design 7.3).
	/// shortcut: crafting-table recipes; move them to the brass crucible when B1's recipe table is registry-style (needs integration).
	/// </summary>
	public abstract class B2PotionBase : ModItem
	{
		protected void Drinkable(int buff, int minutes)
		{
			Item.useStyle = ItemUseStyleID.DrinkLiquid;
			Item.useAnimation = 17;
			Item.useTime = 17;
			Item.useTurn = true;
			Item.UseSound = SoundID.Item3;
			Item.consumable = true;
			Item.buffType = buff;
			Item.buffTime = minutes * 60 * 60;
		}

		public override void SetStaticDefaults() => Item.ResearchUnlockCount = 20;

		public override void SetDefaults()
		{
			Item.width = 20;
			Item.height = 26;
			Item.maxStack = 30;
			Item.rare = ItemRarityID.Green;
			Item.value = Item.sellPrice(silver: 5);
		}

		protected Recipe Brew() =>
			CreateRecipe()
				.AddIngredient(ItemID.BottledWater)
				.AddTile(TileID.Bottles)
				.AddCondition(ResearchConditions.Unlocked(B2ResearchIds.Potions));

		/// <summary>A ring that closes on the drinker (client, follows them).</summary>
		protected static void DrinkRing(Player p, Color color)
		{
			if (Main.dedServ)
				return;
			float k = FxSafety.Intensity(p.whoAmI, p.Center, 40f);
			int n = FxQuality.Particles(18);
			for (int i = 0; i < n; i++) {
				FxParticles.Spawn(new FxParticle {
					Anchor = p.Center,
					Squash = new Vector2(1f, 0.6f),
					Angle = MathHelper.TwoPi * i / n,
					AngularSpeed = -0.09f,
					Radius = 40f,
					RadiusSpeed = 0.9f,
					Scale = 0.4f,
					ScaleEnd = 0.05f,
					Color = color,
					Glow = true,
					MaxLife = 40,
					Motion = FxMotion.Orbit,
					Sprite = i % 2 == 0 ? FxSprite.Glow : FxSprite.Spark,
					Follow = FxParticles.FollowPlayer(p.whoAmI),
					Intensity = k,
				});
			}
		}
	}

	public sealed class BrightEyeDraught : B2PotionBase
	{
		public override LocalizedText DisplayName => this.GetLocalization(nameof(DisplayName), () => "Bright Eye Draught");

		public override LocalizedText Tooltip => this.GetLocalization(nameof(Tooltip), () =>
			"Shows the location of enemies\nAn offering for the rite against the Brain of Cthulhu");

		public override void SetDefaults()
		{
			base.SetDefaults();
			Drinkable(BuffID.Hunter, 5);
		}

		public override void OnConsumeItem(Player player) => DrinkRing(player, new Color(150, 230, 255));

		public override void AddRecipes() =>
			Brew().AddIngredient(ItemID.Lens, 2).AddIngredient(ItemID.Blinkroot).Register();
	}

	public sealed class OrderDraught : B2PotionBase
	{
		public override LocalizedText DisplayName => this.GetLocalization(nameof(DisplayName), () => "Order Draught");

		public override LocalizedText Tooltip => this.GetLocalization(nameof(Tooltip), () =>
			"Still, clear and heavy\nAn offering for the ward against the Goblin Army");

		public override void SetDefaults()
		{
			base.SetDefaults();
			Item.value = Item.sellPrice(silver: 15);
		}

		public override void PostUpdate() => Lighting.AddLight(Item.Center, 0.35f, 0.3f, 0.45f); // order glows (6.3)

		public override void AddRecipes() =>
			Brew().AddIngredient(ItemID.Daybloom, 2).AddIngredient(ItemID.Amethyst).Register();
	}

	public sealed class HeartguardDraught : B2PotionBase
	{
		public override LocalizedText DisplayName => this.GetLocalization(nameof(DisplayName), () => "Heartguard Draught");

		public override LocalizedText Tooltip => this.GetLocalization(nameof(Tooltip), () => "5% increased damage");

		public override void SetDefaults()
		{
			base.SetDefaults();
			Drinkable(ModContent.BuffType<HeartguardBuff>(), 8);
		}

		public override void OnConsumeItem(Player player) => DrinkRing(player, new Color(255, 120, 140));

		public override void AddRecipes() =>
			Brew().AddIngredient(ModContent.ItemType<MossbellHerb>()).AddIngredient(ItemID.Daybloom).Register();
	}

	/// <summary>护心: potion zone +5% (ArcaneZones: the highest potion counts, at most 3 potion buffs, zone cap +8%).</summary>
	public sealed class HeartguardBuff : ModBuff
	{
		public const float Bonus = 0.05f;

		public override LocalizedText DisplayName => this.GetLocalization(nameof(DisplayName), () => "Heartguard");

		public override LocalizedText Description => this.GetLocalization(nameof(Description), () => "5% increased damage");

		public override void Update(Player player, ref int buffIndex) => player.Zones().AddPotion(Type, Bonus);
	}
}
