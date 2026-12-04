using System.Collections.Generic;
using ArcaneResonance.Content.Ritual.Craft;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Alchemy.Fragments
{
	/// <summary>
	/// Boss 残片 (M3 T2-E, design m3-systems 4.4 and 5.6.7 C6): one shard per boss of the six runes. A boss drops one to each player who fought it
	/// (<see cref="BossShardLoot"/>); in the 铸符 rite a shard becomes the rune of its boss (R1 晶泪 ... R6 古砖, the items of T2-F, found by the frozen names in RuneNames).
	/// The item type is the whole data, no save field.
	/// </summary>
	public abstract class BossShard : ModItem
	{
		/// <summary>0-5 = R1-R6, the index in <see cref="Common.Data.RuneNames.All"/>.</summary>
		public abstract int RuneIndex { get; }

		protected abstract int RarityId { get; }

		public override string LocalizationCategory => "M3E.Items";

		public override void SetStaticDefaults() => Item.ResearchUnlockCount = 1;

		public override void SetDefaults()
		{
			Item.width = 28;
			Item.height = 28;
			Item.maxStack = Item.CommonMaxStack;
			Item.rare = RarityId;
			Item.value = Item.sellPrice(gold: 1);
		}

		public override void PostUpdate() => Lighting.AddLight(Item.Center, 0.18f, 0.18f, 0.24f);
	}

	/// <summary>史莱姆皇后残片 (R1 晶泪).</summary>
	public sealed class QueenSlimeShard : BossShard
	{
		public override int RuneIndex => 0;
		protected override int RarityId => ItemRarityID.LightRed;
	}

	/// <summary>双子魔眼残片 (R2 双瞳).</summary>
	public sealed class TwinsShard : BossShard
	{
		public override int RuneIndex => 1;
		protected override int RarityId => ItemRarityID.LightRed;
	}

	/// <summary>毁灭者残片 (R3 锈蚀).</summary>
	public sealed class DestroyerShard : BossShard
	{
		public override int RuneIndex => 2;
		protected override int RarityId => ItemRarityID.LightRed;
	}

	/// <summary>机械骷髅王残片 (R4 卡榫).</summary>
	public sealed class PrimeShard : BossShard
	{
		public override int RuneIndex => 3;
		protected override int RarityId => ItemRarityID.LightRed;
	}

	/// <summary>世纪之花残片 (R5 荆刺).</summary>
	public sealed class PlanteraShard : BossShard
	{
		public override int RuneIndex => 4;
		protected override int RarityId => ItemRarityID.Lime;
	}

	/// <summary>石巨人残片 (R6 古砖).</summary>
	public sealed class GolemShard : BossShard
	{
		public override int RuneIndex => 5;
		protected override int RarityId => ItemRarityID.Yellow;
	}

	/// <summary>
	/// Where the shards drop (decompiled from tModLoader 1.4.4.9, ItemDropDatabase):
	///   Queen Slime 657, Skeletron Prime 127, Plantera 262 and Golem 245 register their loot on that one type;
	///   the Destroyer registers on the head 134 only (the segments 135 and 136 have no rules, so no double drop);
	///   the Twins register one rule on both 125 and 126 behind <see cref="Conditions.MissingTwin"/> (only the last twin's death drops).
	/// A shard is a <see cref="DropPerPlayerOnThePlayer"/>: on a server one item per interacting player lands at that player (so each player in a fight
	/// gets one, like a boss bag), in single player one drops. It is a plain rule, outside the "not expert" branch, so it drops in every difficulty.
	/// The rule is added to the boss's own loot, so a Mechdusa kill (all three mechanical bosses) gives one shard per boss, like three separate kills.
	/// </summary>
	public sealed class BossShardLoot : GlobalNPC
	{
		public override bool AppliesToEntity(NPC entity, bool lateInstantiation) => ShardFor(entity.type) > 0;

		private static int ShardFor(int npcType) => npcType switch {
			NPCID.QueenSlimeBoss => ModContent.ItemType<QueenSlimeShard>(),
			NPCID.Retinazer or NPCID.Spazmatism => ModContent.ItemType<TwinsShard>(),
			NPCID.TheDestroyer => ModContent.ItemType<DestroyerShard>(),
			NPCID.SkeletronPrime => ModContent.ItemType<PrimeShard>(),
			NPCID.Plantera => ModContent.ItemType<PlanteraShard>(),
			NPCID.Golem => ModContent.ItemType<GolemShard>(),
			_ => 0,
		};

		public override void ModifyNPCLoot(NPC npc, NPCLoot npcLoot)
		{
			int shard = ShardFor(npc.type);
			if (shard <= 0)
				return;
			var drop = new DropPerPlayerOnThePlayer(shard, 1, 1, 1, null);
			if (npc.type == NPCID.Retinazer || npc.type == NPCID.Spazmatism) {
				var last = new LeadingConditionRule(new Conditions.MissingTwin());
				last.OnSuccess(drop);
				npcLoot.Add(last);
			}
			else
				npcLoot.Add(drop);
		}
	}
}
