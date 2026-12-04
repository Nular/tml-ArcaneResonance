using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Ritual.Counters;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.VeinChain
{
	/// <summary>Research ids of batch R4a (plan.md 2.3 prefix "C.M2r."). Registered once, in <see cref="VeinChainRite"/>.</summary>
	public static class R4aResearchIds
	{
		/// <summary>封锁法阵图: unlocks the chain stake (锁链桩), the pedestal of every seal-form arcanum.</summary>
		public const string DiagramSeal = "C.M2r.DiagramSeal";
		public const string ArcanumVeinChain = "C.M2r.VeinChain";
		public const string ArcanumRequiem = "C.M2r.Requiem";

		public static readonly string[] All = { DiagramSeal, ArcanumVeinChain, ArcanumRequiem };
	}

	/// <summary>Base-aspect test that splits composites first (熔 = 火 + 土), like Signatures.Match does.</summary>
	public static class ArcanaAspects
	{
		public static bool HasBase(CrystalData core, int baseAspect) =>
			!core.IsEmpty && (Contains(core.AspectA, baseAspect) || Contains(core.AspectB, baseAspect) || Contains(core.AspectC, baseAspect));

		private static bool Contains(int aspect, int baseAspect)
		{
			if (aspect == AspectRegistry.None || aspect < 0 || aspect >= AspectRegistry.Count)
				return false;
			if (aspect == baseAspect)
				return true;
			AspectDef def = AspectRegistry.Get(aspect);
			return def.IsComposite && (Contains(def.ParentA, baseAspect) || Contains(def.ParentB, baseAspect));
		}

		/// <summary>The current world's signature as a crystal (for the debugger's perfect sigil): first two aspects.</summary>
		public static CrystalData PerfectCore(int npcType, int fallbackA, int fallbackB)
		{
			Signature sig = Signatures.Get(npcType);
			int a = sig?.Aspects.Length > 0 ? sig.Aspects[0] : fallbackA;
			int b = sig?.Aspects.Length > 1 ? sig.Aspects[1] : fallbackB;
			return new CrystalData(a, b, 80, 3);
		}
	}

	/// <summary>
	/// 脉锁链 (chosen-design 5.3, Eater of Worlds; plan.md 5 batch 1). Everything registers here (plan.md 2.1):
	///   diagram part  锁链桩 (<see cref="ChainStakeTile"/>) as <see cref="RitePartKind.ChainStake"/>, 2 per side (双环), 6 chalk;
	///                 安魂钟 (Requiem) uses the same stake, so CoreOk / Time / Site tell the two apart (PickRecipe filter, M2 R4 integrator);
	///   core          must contain 虚 (Void, the signature's fixed aspect), else only a residual sigil;
	///   offerings     rotten chunk x10, demonite ore x15, soul seal 碎魂 x1 (B1);
	///   time / site   new moon night (moonPhase 4) / 80+ corruption tiles within 25 tiles of the core; 40 s build;
	///   signature     Eater of Worlds head (NPCID 13): 虚 fixed + 1 from {土, 混, 水} (default 虚·土), seal form, 15 s;
	///                 the debuff is spread to every segment by <see cref="EowChainSync"/>.
	///   counter       CounterKit.Slow 0.8 and CounterKit.Mark +8% on head, body and tail (executors by the R3 integrator).
	/// </summary>
	public sealed class VeinChainRite : ModSystem
	{
		public const int CounterTicks = 15 * 60;
		public const int CorruptTilesNeeded = 80;
		public const int SiteHalf = 25;
		public const float MoveScale = 0.8f;
		public const float DamageTaken = 0.08f;

		public static readonly int[] Segments = { NPCID.EaterofWorldsHead, NPCID.EaterofWorldsBody, NPCID.EaterofWorldsTail };

		public override void OnModLoad()
		{
			ResearchIds.RegisterM2(R4aResearchIds.All);
			RiteParts.RegisterPart(ModContent.TileType<ChainStakeTile>, RitePartKind.ChainStake, topRowOnly: true);
			RiteRecipes.Register(new RiteRecipe {
				Kind = RiteKind.VeinChain,
				Key = "VeinChain",
				Research = new[] { R4aResearchIds.DiagramSeal, R4aResearchIds.ArcanumVeinChain },
				Form = RiteForm.Seal,
				PedestalTile = ModContent.TileType<ChainStakeTile>,
				Part = RitePartKind.ChainStake,
				PedestalItem = ModContent.ItemType<ChainStakeItem>,
				MinPerSide = 2,
				MinChalk = 6,
				NeedsCore = true,
				CoreOk = core => ArcanaAspects.HasBase(core, AspectRegistry.Void),
				ResidualAllowed = true,
				Output = RiteOutput.Sigil,
				Offerings = () => new (int, int)[] { (ItemID.RottenChunk, 10), (ItemID.DemoniteOre, 15), (ModContent.ItemType<SoulSealShatter>(), 1) },
				Time = () => !Main.dayTime && Main.moonPhase == 4,
				Site = te => CorruptTilesNear(te.Position.X, te.Position.Y) >= CorruptTilesNeeded,
				DurationTicks = 40 * 60,
				Aspect = AspectRegistry.Void,
				Complete = Complete,
			});

			int buff = ModContent.BuffType<VeinLockDebuff>();
			Signatures.Register(NPCID.EaterofWorldsHead, new Signature(
				new[] { AspectRegistry.Void, AspectRegistry.Earth }, RiteForm.Seal, buff, CounterTicks,
				Mod.GetLocalization("Ritual.VeinChain.CounterLine", () => "Threaded on one vein - the pieces cannot scatter!"),
				new[] { AspectRegistry.Earth, AspectRegistry.Chaos, AspectRegistry.Water }));
			foreach (int type in Segments) {
				CounterKit.Slow(type, buff, MoveScale);
				CounterKit.Mark(type, buff, DamageTaken);
			}

			Mod.GetLocalization("Ritual.Recipes.VeinChain.Name", () => "Vein Chain");
			Mod.GetLocalization("Ritual.Recipes.VeinChain.Success", () => "The vein chain is forged. A Vein Chain sigil appears.");
			Mod.GetLocalization("Research.Names.C_M2r_DiagramSeal", () => "Seal Diagram");
			Mod.GetLocalization("Research.Names.C_M2r_VeinChain", () => "Arcanum: Vein Chain");
			Mod.GetLocalization("Research.Names.C_M2r_Requiem", () => "Arcanum: Requiem Bell");
		}

		/// <summary>Corruption blocks in the box around the 2x2 core. Server / single player; at most 52 x 52 tiles.</summary>
		public static int CorruptTilesNear(int left, int top)
		{
			int n = 0;
			for (int x = left - SiteHalf; x <= left + 1 + SiteHalf; x++) {
				for (int y = top - SiteHalf; y <= top + 1 + SiteHalf; y++) {
					if (!WorldGen.InWorld(x, y))
						continue;
					Tile t = Main.tile[x, y];
					if (t.HasTile && TileID.Sets.Corrupt[t.TileType])
						n++;
				}
			}
			return n;
		}

		private static void Complete(RiteCoreTE te, Player starter, bool residual)
		{
			if (starter != null && starter.active) {
				var item = new Item(ModContent.ItemType<VeinChainSigil>());
				((VeinChainSigil)item.ModItem).SetData(new SigilData(te.Core, RiteForm.Seal, residual));
				starter.QuickSpawnItem(starter.GetSource_Misc("ArcaneRite"), item);
				te.Core = default; // the core crystal goes into the sigil
			}
		}
	}

	/// <summary>锁链桩: the 1x2 pedestal of seal-form arcana (脉锁链, 安魂钟; later 断途石圈). Flashes red and is steadied like the M1 pedestals.</summary>
	public sealed class ChainStakeTile : PedestalTileBase
	{
		protected override Color MapColor => new(125, 115, 135);

		protected override int ItemType => ModContent.ItemType<ChainStakeItem>();

		public override void SetStaticDefaults()
		{
			base.SetStaticDefaults();
			DustType = DustID.Iron;
		}
	}

	public sealed class ChainStakeItem : ModItem
	{
		public override void SetDefaults()
		{
			Item.DefaultToPlaceableTile(ModContent.TileType<ChainStakeTile>());
			Item.width = 16;
			Item.height = 30;
			Item.maxStack = Item.CommonMaxStack;
			Item.value = Item.sellPrice(silver: 8);
		}

		public override void AddRecipes()
		{
			CreateRecipe()
				.AddIngredient(ItemID.Chain, 3)
				.AddIngredient(ItemID.StoneBlock, 10)
				.AddRecipeGroup(RecipeGroupID.IronBar, 2)
				.AddTile(TileID.Anvils)
				.AddCondition(ResearchConditions.Unlocked(R4aResearchIds.DiagramSeal))
				.Register();
		}
	}
}
