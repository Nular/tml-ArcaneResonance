using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Research;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.Burst
{
	/// <summary>R4b research ids (prefix C.M2r., plan.md 2.3).</summary>
	public static class BurstResearchIds
	{
		/// <summary>Burst (triangle) diagram and its pedestal.</summary>
		public const string DiagramBurst = "C.M2r.DiagramBurst";
		/// <summary>The basic burst arcanum (通用爆发).</summary>
		public const string ArcanumBurst = "C.M2r.ArcanumBurst";
	}

	/// <summary>三角基座: the 1x2 pedestal of burst-form arcana (<see cref="RitePartKind.BurstPedestal"/>).</summary>
	public sealed class BurstPedestalTile : PedestalTileBase
	{
		protected override Color MapColor => new(230, 140, 90);

		protected override int ItemType => ModContent.ItemType<BurstPedestalItem>();

		public override void SetStaticDefaults()
		{
			base.SetStaticDefaults();
			DustType = DustID.Torch;
		}
	}

	public sealed class BurstPedestalItem : ModItem
	{
		public override void SetDefaults()
		{
			Item.DefaultToPlaceableTile(ModContent.TileType<BurstPedestalTile>());
			Item.width = 16;
			Item.height = 30;
			Item.maxStack = Item.CommonMaxStack;
			Item.value = Item.sellPrice(silver: 5);
		}

		public override void AddRecipes()
		{
			CreateRecipe()
				.AddIngredient(ItemID.StoneBlock, 10)
				.AddIngredient(ItemID.FallenStar, 1)
				.AddTile(TileID.WorkBenches)
				.AddCondition(ResearchConditions.Unlocked(BurstResearchIds.DiagramBurst))
				.Register();
		}
	}

	/// <summary>
	/// 通用爆发 (chosen-design 5.5: one basic arcanum per form, for other mods' bosses and normal play). Registers here (plan.md 2.1):
	///   diagram part  三角基座 as <see cref="RitePartKind.BurstPedestal"/>, 1 per side, 3 chalk marks (triangle: left, right, apex);
	///   core          not needed and never used up (a core in the rite core stays there);
	///   offerings     fallen star x3, bomb x5, torch x20;
	///   time / site   any (no signature, so there is nothing a 残印 would lose);
	///   output        a sigil (<see cref="BurstSigil"/>). It carries no aspects and is marked residual, so
	///                 <see cref="SigilSystem.TryApplyCounter"/> never matches it (no counter on any boss, even burst-form ones).
	///                 Releasing it in a boss fight still uses the player's one sigil for that fight (chosen-design 4.7).
	/// </summary>
	public sealed class BurstRite : ModSystem
	{
		public override void OnModLoad()
		{
			ResearchIds.RegisterM2(BurstResearchIds.DiagramBurst, BurstResearchIds.ArcanumBurst);
			Mod.GetLocalization("Research.Names." + BurstResearchIds.DiagramBurst.Replace('.', '_'), () => "Burst Diagram");
			Mod.GetLocalization("Research.Names." + BurstResearchIds.ArcanumBurst.Replace('.', '_'), () => "Arcanum: Basic Burst");

			RiteParts.RegisterPart(ModContent.TileType<BurstPedestalTile>, RitePartKind.BurstPedestal, topRowOnly: true);
			RiteRecipes.Register(new RiteRecipe {
				Kind = RiteKind.BurstBasic,
				Key = "BurstBasic",
				Research = new[] { BurstResearchIds.DiagramBurst, BurstResearchIds.ArcanumBurst },
				Form = RiteForm.Burst,
				PedestalTile = ModContent.TileType<BurstPedestalTile>,
				Part = RitePartKind.BurstPedestal,
				PedestalItem = ModContent.ItemType<BurstPedestalItem>,
				MinPerSide = 1,
				MinChalk = 3,
				NeedsCore = false,
				ResidualAllowed = true,
				Output = RiteOutput.Sigil,
				Offerings = () => new (int, int)[] { (ItemID.FallenStar, 3), (ItemID.Bomb, 5), (ItemID.Torch, 20) },
				Time = () => true,
				Site = _ => true,
				DurationTicks = 30 * 60,
				Aspect = AspectRegistry.Fire,
				Complete = Complete,
			});
			Mod.GetLocalization("Ritual.Recipes.BurstBasic.Name", () => "Basic Burst");
			Mod.GetLocalization("Ritual.Recipes.BurstBasic.Success", () => "The triangle closes. A burst sigil drops into your hands.");
		}

		/// <summary>Server / single player: gives the sigil; the core (if any) is left in place.</summary>
		private static void Complete(RiteCoreTE te, Player starter, bool residual)
		{
			if (starter == null || !starter.active)
				return;
			var item = new Item(ModContent.ItemType<BurstSigil>());
			((BurstSigil)item.ModItem).SetData(BurstSigil.Plain);
			starter.QuickSpawnItem(starter.GetSource_Misc("ArcaneRite"), item);
		}
	}

	/// <summary>
	/// 通用爆发 sigil. Base effect = a triangle circle at the cursor (within 30 tiles) that detonates three times (<see cref="BurstProj"/>).
	/// No signature, no counter. Use rules, codex record and save live in <see cref="SigilItemBase"/>.
	/// </summary>
	public sealed class BurstSigil : SigilItemBase
	{
		public const float MaxCastRange = 30 * 16f;

		/// <summary>The only data this sigil has: no core, burst form, residual (never a counter).</summary>
		public static SigilData Plain => new(default, RiteForm.Burst, true);

		/// <summary>For the debugger: same as <see cref="Plain"/>.</summary>
		public static SigilData Perfect => Plain;

		protected override string ArcanumId => BurstResearchIds.ArcanumBurst;

		public override void SetStaticDefaults()
		{
			this.GetLocalization("CoreLine", () => "Core: {0}");
			this.GetLocalization("ResidualLine", () => "Residual sigil: no counter effect");
		}

		public override void SetDefaults()
		{
			base.SetDefaults();
			Item.damage = 60;
			Item.knockBack = 7f;
			Item.shoot = ModContent.ProjectileType<BurstProj>();
			Item.UseSound = SoundID.Item117;
			SetData(Plain);
		}

		protected override void SpawnBase(Player player, EntitySource_ItemUse_WithAmmo source, int type, int damage, float knockback)
		{
			Vector2 to = Main.MouseWorld - player.Center;
			if (to.Length() > MaxCastRange)
				to = to.SafeNormalize(Vector2.UnitX) * MaxCastRange;
			Projectile.NewProjectile(source, player.Center + to, Vector2.Zero, type, damage, knockback, player.whoAmI);
		}
	}
}
