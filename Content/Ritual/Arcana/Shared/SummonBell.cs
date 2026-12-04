using ArcaneResonance.Common.Research;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.Shared
{
	/// <summary>
	/// 唤引铃座 (M4 T1, plan 2.3 step 3): the 1x2 pedestal of every summon-form arcanum (the four pillars, the true-name chant, the generic summon).
	/// It is a <see cref="PedestalTileBase"/> like the other pedestals: the core scans it as <see cref="RitePartKind.SummonBell"/> (top tile only), it flashes
	/// red in an imbalance event and is steadied with a right-click, and its cursor line goes through <c>HoverLine.Remember</c> in the base class.
	/// Frozen after T1 (plan 2.3): T4-b and T5 only use it.
	/// Research: the diagram <see cref="SummonBellResearch.DiagramSummon"/>, opened by the note 「三星同照」 (see the star core rite), gates the item's recipe.
	/// </summary>
	public static class SummonBellResearch
	{
		/// <summary>唤引阵图: unlocks the summon bell item (the pedestal of the summon form).</summary>
		public const string DiagramSummon = "C.M4r.DiagramSummon";
	}

	public sealed class SummonBellTile : PedestalTileBase
	{
		protected override Color MapColor => new(200, 175, 230);

		public override string LocalizationCategory => "M4ArcanaShared.Tiles";

		protected override int ItemType => ModContent.ItemType<SummonBellItem>();

		public override void SetStaticDefaults()
		{
			base.SetStaticDefaults();
			DustType = DustID.PurificationPowder;
		}
	}

	public sealed class SummonBellItem : ModItem
	{
		public override string LocalizationCategory => "M4ArcanaShared.Items";

		public override void SetDefaults()
		{
			Item.DefaultToPlaceableTile(ModContent.TileType<SummonBellTile>());
			Item.width = 16;
			Item.height = 30;
			Item.maxStack = Item.CommonMaxStack;
			Item.value = Item.sellPrice(silver: 20);
			Item.rare = ItemRarityID.Pink;
		}

		public override void AddRecipes()
		{
			CreateRecipe()
				.AddIngredient(ItemID.StoneBlock, 10)
				.AddIngredient(ItemID.SoulofNight, 2)
				.AddIngredient(ItemID.Silk, 3)
				.AddTile(TileID.MythrilAnvil)
				.AddCondition(ResearchConditions.Unlocked(SummonBellResearch.DiagramSummon))
				.Register();
		}
	}

	public sealed class SummonBellSystem : ModSystem
	{
		public override void OnModLoad()
		{
			ResearchIds.RegisterM2(SummonBellResearch.DiagramSummon);
			RiteParts.RegisterPart(ModContent.TileType<SummonBellTile>, RitePartKind.SummonBell, topRowOnly: true);
			Mod.GetLocalization("Research.Names." + SummonBellResearch.DiagramSummon.Replace('.', '_'), () => "Summon Diagram");
		}
	}
}
