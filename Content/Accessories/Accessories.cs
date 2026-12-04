using ArcaneResonance.Common.Players;
using ArcaneResonance.Content.Glyphs;
using ArcaneResonance.Content.Mana;
using ArcaneResonance.Content.Potions2;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Accessories
{
	/// <summary>
	/// The three accessories of this mod (M4 T2-E, m4-systems 9.1). Text lives in Localization/*_Mods.ArcaneResonance.M4E.hjson (category "M4E.Items").
	/// None of them changes a vanilla field directly: the numbers go through the shared places of M4 T0, so they obey the stage caps with every other source.
	///   律环        Order Ring           gear zone +4% (ArcaneZones.AddGear), for this mod's spells and magic weapons (<see cref="AccessoryPlayer"/>).
	///   池心坠      Pool Heart Pendant   pool swallow pays 25% instead of 20% (PoolSwallowPlayer.BonusShare, which reaches LimitAccumulator.AddManaCut),
	///                                    and +2 mana a second by a pool (<see cref="AccessoryPlayer"/>, capped by ArcaneLimits.ClampManaRegen).
	///   静谧护符    Stillness Amulet     insight fades twice as fast, hallucinations come half as often, the overflow life cost is 1.5% (<see cref="StillnessAmulet"/>).
	/// </summary>
	public abstract class ArcaneAccessory : ModItem
	{
		public override string LocalizationCategory => "M4E.Items";

		protected virtual int Rarity => ItemRarityID.Cyan;

		public override void SetDefaults()
		{
			Item.accessory = true;
			Item.width = 28;
			Item.height = 28;
			Item.rare = Rarity;
			Item.value = Item.sellPrice(gold: 6);
		}

		/// <summary>"Requires: Plantera down" and the like, shown in the recipe browser.</summary>
		internal static Condition NeedWorld(string key, System.Func<bool> met) =>
			new(ModContent.GetInstance<ArcaneResonance>().GetLocalization("M4E.Condition." + key, () => key), met);
	}

	/// <summary>律环 (H3): gear zone +4% while worn, for glyph book spells and magic weapons (the equipment zone share of m4-systems 11.2).</summary>
	public sealed class OrderRing : ArcaneAccessory
	{
		/// <summary>Gear zone share (m3-systems 5.3.2: this mod's accessories add up to at most 4%).</summary>
		public const float GearBonus = 0.04f;

		public override LocalizedText DisplayName => this.GetLocalization(nameof(DisplayName), () => "Order Ring");

		public override LocalizedText Tooltip => this.GetLocalization(nameof(Tooltip), () => "4% increased spell and magic weapon damage");

		protected override int Rarity => ItemRarityID.Lime;

		public override void UpdateAccessory(Player player, bool hideVisual) => player.GetModPlayer<AccessoryPlayer>().HasRing = true;

		public override void AddRecipes()
		{
			// shortcut: "any ring" is three vanilla rings (a recipe group); widen the group if another mod's ring should count.
			RecipeGroup.RegisterGroup("ArcaneResonance:AnyRing", new RecipeGroup(
				() => Language.GetTextValue("Mods.ArcaneResonance.M4E.Condition.AnyRing"),
				ItemID.BandofRegeneration, ItemID.BandofStarpower, ItemID.GoldRing));
			CreateRecipe()
				.AddIngredient(ModContent.ItemType<OrderDraught>(), 3)
				.AddIngredient(ItemID.ChlorophyteBar, 8)
				.AddRecipeGroup("ArcaneResonance:AnyRing")
				.AddTile(TileID.MythrilAnvil)
				.AddCondition(Condition.DownedPlantera)
				.Register();
		}
	}

	/// <summary>池心坠 (H4): beside a mana pool the pool swallow share rises to 25% and 2 more mana a second come in (inside the pool regen cap).</summary>
	public sealed class PoolHeartPendant : ArcaneAccessory
	{
		/// <summary>Added to the pool swallow's 20% share (m4-systems 9.1: 25%).</summary>
		public const float SwallowBonus = 0.05f;
		/// <summary>Mana a second by a pool, and how far the pendant reaches (tiles); the pool itself serves 6.</summary>
		public const float RegenPerSecond = 2f;
		public const int RegenRange = 8;

		public override LocalizedText DisplayName => this.GetLocalization(nameof(DisplayName), () => "Pool Heart Pendant");

		public override LocalizedText Tooltip => this.GetLocalization(nameof(Tooltip), () => "Within 8 tiles of a mana pool, regain 2 more mana per second\nPool Swallow pays 25% of a cast instead of 20%");

		public override void UpdateAccessory(Player player, bool hideVisual)
		{
			player.GetModPlayer<AccessoryPlayer>().HasPoolHeart = true;
			// T2-B's hook: reset every tick with the rest of the player, and it reaches the accumulator through PoolSwallowPlayer, not from here.
			player.GetModPlayer<PoolSwallowPlayer>().BonusShare += SwallowBonus;
		}

		public override void AddRecipes() =>
			CreateRecipe()
				.AddIngredient(ModContent.ItemType<ManaPoolItem>())
				.AddIngredient(ItemID.FragmentNebula, 8)
				.AddTile(TileID.LunarCraftingStation)
				.AddCondition(NeedWorld("Cultist", () => NPC.downedAncientCultist))
				.Register();
	}

	/// <summary>静谧护符 (H4): insight fades twice as fast, hallucinations come half as often, the overflow life cost falls to 1.5%.</summary>
	public sealed class StillnessAmulet : ArcaneAccessory
	{
		public const float DecayMult = 2f;
		/// <summary>Hallucination spawn interval factor: twice as long a wait is half the frequency.</summary>
		public const float HallucinationIntervalMult = 2f;
		public const float OverflowLifeCost = 0.015f;

		public override LocalizedText DisplayName => this.GetLocalization(nameof(DisplayName), () => "Stillness Amulet");

		public override LocalizedText Tooltip => this.GetLocalization(nameof(Tooltip), () =>
			"Insight fades twice as fast\nHallucinations come half as often\nThe life cost of overflow is 1.5%");

		public override void UpdateAccessory(Player player, bool hideVisual) => player.GetModPlayer<AccessoryPlayer>().HasStillness = true;

		public override void ModifyTooltips(System.Collections.Generic.List<TooltipLine> tooltips)
		{
			// Insight is the local player's own number; for anyone else (and on a server) Get is 0.
			int insight = InsightApi.Get(Main.LocalPlayer);
			tooltips.Add(new TooltipLine(Mod, "StillnessInsight", Language.GetTextValue("Mods.ArcaneResonance.M4E.Items.StillnessAmulet.Now", insight)) {
				OverrideColor = new Microsoft.Xna.Framework.Color(170, 150, 215),
			});
		}

		public override void AddRecipes() =>
			CreateRecipe()
				.AddIngredient(ModContent.ItemType<ClarityDraught>(), 3)
				.AddIngredient(ItemID.FragmentStardust, 8)
				.AddTile(TileID.LunarCraftingStation)
				.AddCondition(NeedWorld("Cultist", () => NPC.downedAncientCultist))
				.Register();

		/// <summary>True while the local view of this player wears the amulet. Read by the insight and forbidden-glyph code (see docs/dev/m4/t2-e.md, 需集成).</summary>
		public static bool Worn(Player player) => player != null && player.GetModPlayer<AccessoryPlayer>().HasStillness;
	}
}
