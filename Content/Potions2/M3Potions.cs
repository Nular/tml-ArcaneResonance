using ArcaneResonance.Common.Players;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Mana;
using ArcaneResonance.Content.Research.Dualism;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Potions2
{
	/// <summary>
	/// M3 T2-D (round3-plan 2.4): the four offering draughts of the M3 arcana and the Arcane Elixir. Text lives in Localization/*_Mods.ArcaneResonance.M3D.hjson
	/// (category "M3D.Items" / "M3D.Buffs"); the English strings below are the defaults. Made like the B2 draughts, at a placed bottle
	/// (<see cref="B2PotionBase.Brew"/>: bottled water, research <see cref="B2ResearchIds.Potions"/>).
	///   锈药      Rust Tonic       offering of 锈蚀雨 (Destroyer)       iron bars, an earth herb (苔铃), a water herb (雨百合)
	///   雾气药剂  Mist Draught     offering of 海雾帷 (Pirates)         two 风铃草 and a 雨百合 (water over air = mist)
	///   护卫药剂  Guard Draught    offering of 守晶叠阵 (Old One's Army) two 苔铃 and an 律药剂 (earth held by order)
	///   骸骨药剂  Bone Draught     offering of 枯荣轮转 (Plantera)      bones and a 蚀心苔
	///   秘药      Arcane Elixir    drunk: potion zone +8% for 8 minutes, from H2 on (all three mechanical bosses down).
	/// shortcut: crafting at the bottle, like the B2 draughts. The brass crucible's recipe table (<c>CrucibleRecipes.All</c>) is a fixed array with no
	/// registration port, so crucible recipes for these four are an integrator item (see docs/dev/m3/t2-d.md).
	/// </summary>
	public abstract class M3PotionBase : B2PotionBase
	{
		public override string LocalizationCategory => "M3D.Items";

		public override void SetDefaults()
		{
			base.SetDefaults();
			Item.value = Item.sellPrice(silver: 20);
		}
	}

	public sealed class RustTonic : M3PotionBase
	{
		public override LocalizedText DisplayName => this.GetLocalization(nameof(DisplayName), () => "Rust Tonic");

		public override LocalizedText Tooltip => this.GetLocalization(nameof(Tooltip), () =>
			"Iron goes red where earth meets water\nAn offering for the rite against the Destroyer");

		public override void AddRecipes() =>
			Brew().AddRecipeGroup(RecipeGroupID.IronBar, 2)
				.AddIngredient(ModContent.ItemType<MossbellHerb>())
				.AddIngredient(ModContent.ItemType<RainlilyHerb>())
				.Register();
	}

	public sealed class MistDraught : M3PotionBase
	{
		public override LocalizedText DisplayName => this.GetLocalization(nameof(DisplayName), () => "Mist Draught");

		public override LocalizedText Tooltip => this.GetLocalization(nameof(Tooltip), () =>
			"Cold, pale and slow to settle\nAn offering for the ward against the Pirate Invasion");

		public override void AddRecipes() =>
			Brew().AddIngredient(BiomeHerbs.Get("Windbell").Herb.Type, 2)
				.AddIngredient(ModContent.ItemType<RainlilyHerb>())
				.Register();
	}

	public sealed class GuardDraught : M3PotionBase
	{
		public override LocalizedText DisplayName => this.GetLocalization(nameof(DisplayName), () => "Guard Draught");

		public override LocalizedText Tooltip => this.GetLocalization(nameof(Tooltip), () =>
			"Heavy as a wall, still as a held breath\nAn offering for the ward of the Old One's Army");

		public override void AddRecipes() =>
			Brew().AddIngredient(ModContent.ItemType<MossbellHerb>(), 2)
				.AddIngredient(ModContent.ItemType<OrderDraught>())
				.Register();
	}

	public sealed class BoneDraught : M3PotionBase
	{
		public override LocalizedText DisplayName => this.GetLocalization(nameof(DisplayName), () => "Bone Draught");

		public override LocalizedText Tooltip => this.GetLocalization(nameof(Tooltip), () =>
			"What the flesh forgot, the marrow remembers\nAn offering for the rite against Plantera");

		public override void AddRecipes() =>
			Brew().AddIngredient(ItemID.Bone, 10)
				.AddIngredient(BiomeHerbs.Get("Gloommoss").Herb.Type)
				.Register();
	}

	/// <summary>
	/// 秘药: potion zone +8% for 8 minutes (m3-systems 5.3.1 potion row: 护心 5% ... 秘药 8% from H2). The zone takes the highest potion, so it
	/// replaces the Heartguard draught's 5% and does not stack with it. The recipe waits for H2 (all three mechanical bosses) and both
	/// dualism notes; <see cref="ArcaneElixirBuff"/> also falls back to 5% if the stage is lower (a carried or debug-given draught).
	/// </summary>
	public sealed class ArcaneElixir : M3PotionBase
	{
		public override LocalizedText DisplayName => this.GetLocalization(nameof(DisplayName), () => "Arcane Elixir");

		public override LocalizedText Tooltip => this.GetLocalization(nameof(Tooltip), () =>
			"8% increased damage\nOnly the highest potion bonus counts");

		public override void SetDefaults()
		{
			base.SetDefaults();
			Drinkable(ModContent.BuffType<ArcaneElixirBuff>(), 8);
			Item.rare = ItemRarityID.LightPurple;
			Item.value = Item.sellPrice(gold: 1);
		}

		public override void OnConsumeItem(Player player) => DrinkRing(player, new Microsoft.Xna.Framework.Color(255, 220, 150));

		public override void AddRecipes() =>
			Brew().AddIngredient(BiomeHerbs.Get("Dawnstar").Herb.Type)
				.AddIngredient(BiomeHerbs.Get("Redvein").Herb.Type)
				.AddIngredient(ModContent.ItemType<HeartguardDraught>())
				.AddCondition(ResearchConditions.Unlocked(DualismResearch.Elixir))
				.AddCondition(Condition.DownedMechBossAll)
				.Register();
	}

	public sealed class ArcaneElixirBuff : ModBuff
	{
		public const float Bonus = 0.08f;
		/// <summary>The Heartguard value, used while the stage is below H2.</summary>
		public const float EarlyBonus = HeartguardBuff.Bonus;
		private const int StageH2 = 4;

		public override string LocalizationCategory => "M3D.Buffs";

		// shortcut: no own icon yet (the art list has none); borrows the Heartguard icon.
		public override string Texture => "ArcaneResonance/Content/Potions2/HeartguardBuff";

		public override LocalizedText DisplayName => this.GetLocalization(nameof(DisplayName), () => "Arcane Elixir");

		public override LocalizedText Description => this.GetLocalization(nameof(Description), () => "8% increased damage");

		public override void Update(Player player, ref int buffIndex) =>
			player.Zones().AddPotion(Type, ArcaneZones.Stage() >= StageH2 ? Bonus : EarlyBonus);
	}
}
