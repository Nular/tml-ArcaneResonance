using ArcaneResonance.Common.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Potions2
{
	/// <summary>
	/// M4 T2-C: the two potions of the philosopher's cauldron (m4-systems 1.2, 9.2). Text lives in Localization/*_Mods.ArcaneResonance.M4C.hjson
	/// (categories "M4C.Items" / "M4C.Buffs"). They have no crafting-table recipe: only the cauldron makes them
	/// (<see cref="Content.Alchemy.Cauldron.CauldronRecipes"/>), after the research in <see cref="Content.Alchemy.Cauldron.CauldronResearch"/>.
	///   天穹药剂  Celestial Draught  drunk: potion zone +10% for 8 minutes (H4 and H5 potion cap, <see cref="ArcaneZones.PotionCapNow"/>); also the offering of the sky seal (T1 swaps its placeholder in T3).
	///   清明剂    Clarity Potion     drunk: insight -25 at once; <c>InsightApi</c> keeps insight from rising for 60 s after that (T2-A).
	/// </summary>
	public abstract class M4PotionBase : B2PotionBase
	{
		public override string LocalizationCategory => "M4C.Items";

		public override void SetDefaults()
		{
			base.SetDefaults();
			Item.value = Item.sellPrice(gold: 1);
			Item.rare = ItemRarityID.Cyan;
		}
	}

	public sealed class CelestialDraught : M4PotionBase
	{
		public override LocalizedText DisplayName => this.GetLocalization(nameof(DisplayName), () => "Celestial Draught");

		public override LocalizedText Tooltip => this.GetLocalization(nameof(Tooltip), () =>
			"10% increased damage\nOnly the highest potion bonus counts");

		public override void SetDefaults()
		{
			base.SetDefaults();
			Drinkable(ModContent.BuffType<CelestialBuff>(), 8);
		}

		public override void OnConsumeItem(Player player) => DrinkRing(player, new Color(200, 190, 255));
	}

	/// <summary>
	/// 天穹: potion zone +10% (m4-systems 9.2). The zone takes the highest potion and clamps to <see cref="ArcaneZones.PotionCapNow"/>
	/// (8% before the Lunatic Cultist, 10% after), so the buff text shows what the player really gets.
	/// </summary>
	public sealed class CelestialBuff : ModBuff
	{
		public const float Bonus = 0.10f;

		public override string LocalizationCategory => "M4C.Buffs";

		// shortcut: no own icon yet (the art list has one potion picture only); borrows the Heartguard icon. Replace when the art session draws it.
		public override string Texture => "ArcaneResonance/Content/Potions2/HeartguardBuff";

		public override LocalizedText DisplayName => this.GetLocalization(nameof(DisplayName), () => "Celestial");

		public override LocalizedText Description => this.GetLocalization(nameof(Description), () => "10% increased damage");

		public override void Update(Player player, ref int buffIndex) => player.Zones().AddPotion(Type, System.Math.Min(Bonus, ArcaneZones.PotionCapNow()));
	}

	public sealed class ClarityDraught : M4PotionBase
	{
		/// <summary>Insight removed at once (m4-systems 1.2).</summary>
		public const float Drop = 25f;

		public override LocalizedText DisplayName => this.GetLocalization(nameof(DisplayName), () => "Clarity Potion");

		public override LocalizedText Tooltip => this.GetLocalization(nameof(Tooltip), () =>
			"Lowers insight by 25\nInsight cannot rise for 60 seconds");

		public override void SetDefaults()
		{
			base.SetDefaults();
			Drinkable(0, 0); // no buff: insight is not a buff
		}

		public override void OnConsumeItem(Player player)
		{
			// InsightApi.Add acts on the local player only; the drink animation runs on every client.
			if (player.whoAmI == Main.myPlayer)
				InsightApi.Add(player, -Drop, InsightSource.Decay);
			DrinkRing(player, new Color(170, 230, 255));
		}
	}
}
