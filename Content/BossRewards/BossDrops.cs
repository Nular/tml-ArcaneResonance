using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Visitors.Curator;
using ArcaneResonance.Content.Visitors.Moth;
using ArcaneResonance.Content.Visitors.Ray;
using ArcaneResonance.Content.World.DiscordTide;
using Terraria;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.BossRewards
{
	internal static class BossDrops
	{
		// In Expert and Master the engine sends a private bag to each participant and
		// zeroes NPC.value. The material and the coin roll then belong to the bag.
		internal static void Register<TBag, TRelic>(NPCLoot loot, params IItemDropRule[] classic)
			where TBag : ModItem where TRelic : ModItem
		{
			loot.Add(ItemDropRule.BossBag(ModContent.ItemType<TBag>()));
			loot.Add(ItemDropRule.MasterModeCommonDrop(ModContent.ItemType<TRelic>()));
			var direct = new LeadingConditionRule(new Conditions.NotExpert());
			foreach (IItemDropRule drop in classic)
				direct.OnSuccess(drop);
			loot.Add(direct);
		}

		internal static IItemDropRule Seeds<T>() where T : ModItem =>
			ItemDropRule.Common(ModContent.ItemType<T>(), 1, 2, 4);

		internal static IItemDropRule Shards() =>
			ItemDropRule.Common(ModContent.ItemType<OffKeyShard>(), 1, 14, 20);
	}

	public abstract class TreasureBag<TBoss> : ModItem where TBoss : ModNPC
	{
		public override string LocalizationCategory => "BossRewards.Items";
		protected virtual bool PreHardmode => false;

		public override void SetStaticDefaults()
		{
			ItemID.Sets.BossBag[Type] = true;
			ItemID.Sets.PreHardmodeLikeBossBag[Type] = PreHardmode;
			Item.ResearchUnlockCount = 3;
		}

		public override void SetDefaults()
		{
			Item.width = 32;
			Item.height = 34;
			Item.maxStack = Item.CommonMaxStack;
			Item.consumable = true;
			Item.expert = true;
			Item.rare = ItemRarityID.Expert;
		}

		public override bool CanRightClick() => true;

		public sealed override void ModifyItemLoot(ItemLoot itemLoot)
		{
			itemLoot.Add(ItemDropRule.CoinsBasedOnNPCValue(ModContent.NPCType<TBoss>()));
			Fill(itemLoot);
		}

		protected abstract void Fill(ItemLoot loot);
	}

	public sealed class TwinbloomBag : TreasureBag<TwinbloomMoth>
	{
		protected override bool PreHardmode => true;

		protected override void Fill(ItemLoot loot)
		{
			loot.Add(ItemDropRule.Common(ModContent.ItemType<TwinBud>()));
			loot.Add(BossDrops.Seeds<EmberbloomSeeds>());
			loot.Add(BossDrops.Seeds<RainlilySeeds>());
			loot.Add(ItemDropRule.Common(ItemID.Chain));
			loot.Add(ItemDropRule.Common(ItemID.BottledWater));
		}
	}

	public sealed class StarwellBag : TreasureBag<StarwellRay>
	{
		protected override bool PreHardmode => true;

		protected override void Fill(ItemLoot loot)
		{
			loot.Add(ItemDropRule.Common(ModContent.ItemType<TideBladder>()));
			loot.Add(ItemDropRule.Common(ItemID.Bottle));
			loot.Add(ItemDropRule.Common(ItemID.FallenStar));
		}
	}

	public sealed class CuratorBag : TreasureBag<MisboundCurator>
	{
		protected override void Fill(ItemLoot loot)
		{
			loot.Add(ItemDropRule.Common(ModContent.ItemType<CarbonLeaf>()));
			loot.Add(ItemDropRule.Common(ItemID.Silk, 1, 3, 3));
			loot.Add(ItemDropRule.Common(ItemID.Chain));
		}
	}

	public sealed class OffKeyBag : TreasureBag<OffKeyOne>
	{
		protected override void Fill(ItemLoot loot)
		{
			loot.Add(BossDrops.Shards());
			loot.Add(ItemDropRule.Common(ModContent.ItemType<CrystalSeed>()));
		}
	}
}
