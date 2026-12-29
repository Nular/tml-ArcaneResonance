using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Ritual.Arcana.GenericArcana;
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

	public sealed class BurstRite : ModSystem
	{
		public override void OnModLoad()
		{
			ResearchIds.RegisterM2(BurstResearchIds.DiagramBurst);
			Mod.GetLocalization("Research.Names." + BurstResearchIds.DiagramBurst.Replace('.', '_'), () => "Burst Diagram");
			RiteParts.RegisterPart(ModContent.TileType<BurstPedestalTile>, RitePartKind.BurstPedestal, topRowOnly: true);
			GenericRite.RegisterResearch(Mod, BurstResearchIds.ArcanumBurst, "BurstBasic", "Triple Flare");
			RiteRecipes.Register(GenericRite.Recipe<BurstSigil>(RiteKind.BurstBasic, "BurstBasic", BurstResearchIds.DiagramBurst, BurstResearchIds.ArcanumBurst,
				RiteForm.Burst, RitePartKind.BurstPedestal, ModContent.TileType<BurstPedestalTile>, ModContent.ItemType<BurstPedestalItem>,
				1, 4, Offerings, AspectRegistry.Fire));
		}

		public static (int type, int stack)[] Offerings() => new (int, int)[] { (ItemID.FallenStar, 1), (ItemID.Bomb, 2), (ItemID.Torch, 6) };
	}

	public sealed class BurstSigil : GenericSigilBase
	{
		protected override RiteForm Form => RiteForm.Burst;
		public const float MaxCastRange = 30 * 16f;
		public static SigilData Perfect => new(default, RiteForm.Burst, false);
		protected override string ArcanumId => BurstResearchIds.ArcanumBurst;

		public override void SetDefaults()
		{
			base.SetDefaults();
			Item.damage = 60;
			Item.knockBack = 7f;
			Item.shoot = ModContent.ProjectileType<BurstProj>();
			Item.UseSound = SoundID.Item117;
		}

		protected override void SpawnBase(Player player, EntitySource_ItemUse_WithAmmo source, int type, int damage, float knockback)
		{
			Vector2 to = Main.MouseWorld - player.Center;
			if (to.Length() > MaxCastRange)
				to = to.SafeNormalize(Vector2.UnitX) * MaxCastRange;
			GenericTint.Pack(Data.Core, out float a, out float b);
			Projectile.NewProjectile(source, player.Center + to, Vector2.Zero, type, damage, knockback, player.whoAmI, 0f, a, b);
		}
	}
}
