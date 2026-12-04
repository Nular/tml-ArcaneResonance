using System.Collections.Generic;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Mana;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Craft
{
	/// <summary>
	/// 淬晶剂 (M3 T2-E): the trait catalyst of the quench rite C3 (淬晶), one item per trait. Design 5.6.7 lists the catalyst as one of the offerings,
	/// but a rite recipe has one fixed offering list and one recipe, so six traits cannot be six offering lists. Instead the catalyst is made first
	/// (at an alchemy table, from the materials the design names: its recipe is the design's catalyst column) and put in the rite core's work slot;
	/// its type picks the trait, and it is used up when the rite succeeds (and given back when it fails, like every work item).
	/// The sprite is the trait's own mark (Content/UI/TraitMarks/T1..T6) until there is art for the bottles.
	/// Stage gate: the work slot refuses an agent whose trait is not yet open (<see cref="CrystalTraits.MinStage"/> against <see cref="ArcaneZones.Stage"/>).
	/// </summary>
	public abstract class QuenchAgent : ModItem
	{
		public abstract CrystalTrait Trait { get; }

		public override string Texture => CrystalTraits.IconPath(Trait);

		public override string LocalizationCategory => "M3E.Items";

		public override void SetStaticDefaults() => Item.ResearchUnlockCount = 1;

		public override void SetDefaults()
		{
			Item.width = 14;
			Item.height = 16;
			Item.maxStack = Item.CommonMaxStack;
			Item.rare = MinStage >= 5 ? ItemRarityID.Lime : ItemRarityID.LightRed;
			Item.value = Item.sellPrice(gold: 2);
		}

		/// <summary>The first stage index (<see cref="ArcaneZones.Stage"/>) the rite takes this agent.</summary>
		public int MinStage => CrystalTraits.MinStage(Trait);

		public bool Open => ArcaneZones.Stage() >= MinStage;

		public override void ModifyTooltips(List<TooltipLine> tooltips)
		{
			if (!Open)
				tooltips.Add(new TooltipLine(Mod, "AgentAsleep", CraftText.Get("Tooltip.AgentAsleep", "Asleep until {0}.").Format(StageName(MinStage))) { OverrideColor = Color.Gray });
			string book = CrystalTraits.Line(Trait, "Book"), inlay = CrystalTraits.Line(Trait, "Inlay"), core = CrystalTraits.Line(Trait, "Core");
			if (book.Length > 0)
				tooltips.Add(new TooltipLine(Mod, "AgentBook", CraftText.Get("Tooltip.TraitBook", "  Book core: {0}").Format(book)));
			if (inlay.Length > 0)
				tooltips.Add(new TooltipLine(Mod, "AgentInlay", CraftText.Get("Tooltip.TraitInlay", "  Inlay: {0}").Format(inlay)));
			if (core.Length > 0)
				tooltips.Add(new TooltipLine(Mod, "AgentCore", CraftText.Get("Tooltip.TraitCore", "  Rite core: {0}").Format(core)));
		}

		private static string StageName(int stage) => stage switch {
			3 => CraftText.Get("Stage.H1", "the Wall of Flesh").Value,
			4 => CraftText.Get("Stage.H2", "all three mechanical bosses").Value,
			_ => CraftText.Get("Stage.H3", "Plantera").Value,
		};
	}

	/// <summary>Catalyst: Soul of Light x3 (design: 灵魂碎片×3).</summary>
	public sealed class QuenchAgentResonance : QuenchAgent
	{
		public override CrystalTrait Trait => CrystalTrait.Resonance;

		public override void AddRecipes() => QuenchRecipes.Make(this, (ItemID.SoulofLight, 3));
	}

	/// <summary>Catalyst: Bone x50 and a Common Soul Seal (design: 骨头×50＋魂印).</summary>
	public sealed class QuenchAgentFixation : QuenchAgent
	{
		public override CrystalTrait Trait => CrystalTrait.Fixation;

		public override void AddRecipes() => QuenchRecipes.Make(this, (ItemID.Bone, 50), (ModContent.ItemType<SoulSealCommon>(), 1));
	}

	/// <summary>Catalyst: Mana Bloom seeds x10 and 2 Souls of Might (design: 魔力花×10＋机械魂).</summary>
	public sealed class QuenchAgentPoolDraw : QuenchAgent
	{
		public override CrystalTrait Trait => CrystalTrait.PoolDraw;

		public override void AddRecipes() => QuenchRecipes.Make(this, (ModContent.ItemType<ManaBloomSeeds>(), 10), (ItemID.SoulofMight, 2));
	}

	/// <summary>Catalyst: 5 each of the three mechanical souls (design: 三种魂各 5).</summary>
	public sealed class QuenchAgentLoop : QuenchAgent
	{
		public override CrystalTrait Trait => CrystalTrait.Loop;

		public override void AddRecipes() => QuenchRecipes.Make(this, (ItemID.SoulofMight, 5), (ItemID.SoulofSight, 5), (ItemID.SoulofFright, 5));
	}

	/// <summary>Catalyst: Chlorophyte bar x15.</summary>
	public sealed class QuenchAgentRadiance : QuenchAgent
	{
		public override CrystalTrait Trait => CrystalTrait.Radiance;

		public override void AddRecipes() => QuenchRecipes.Make(this, (ItemID.ChlorophyteBar, 15));
	}

	/// <summary>Catalyst: Lihzahrd brick x30.</summary>
	public sealed class QuenchAgentHeft : QuenchAgent
	{
		public override CrystalTrait Trait => CrystalTrait.Heft;

		public override void AddRecipes() => QuenchRecipes.Make(this, (ItemID.LihzahrdBrick, 30));
	}

	internal static class QuenchRecipes
	{
		/// <summary>An alchemy table recipe for one agent; it needs the research "淬晶" (<see cref="CraftResearch.Quench"/>).</summary>
		public static void Make(ModItem agent, params (int item, int stack)[] ingredients)
		{
			Recipe recipe = agent.CreateRecipe();
			foreach ((int item, int stack) in ingredients)
				recipe.AddIngredient(item, stack);
			recipe.AddTile(TileID.AlchemyTable)
				.AddCondition(ResearchConditions.Unlocked(CraftResearch.Quench))
				.Register();
		}
	}
}
