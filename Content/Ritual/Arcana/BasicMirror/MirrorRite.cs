using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Ritual.Arcana.GenericArcana;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.BasicMirror
{
	public sealed class MirrorRite : ModSystem
	{
		public const string ArcanumId = "C.M4r.BasicMirror";

		public override void OnModLoad()
		{
			GenericRite.RegisterResearch(Mod, ArcanumId, "MirrorBasic", "Glass Curtain");
			RiteRecipes.Register(GenericRite.Recipe<GenericMirrorSigil>(RiteKind.MirrorBasic, "MirrorBasic", ResearchIds.DiagramMirror, ArcanumId,
				RiteForm.Mirror, RitePartKind.MirrorPedestal, ModContent.TileType<MirrorPedestalTile>, ModContent.ItemType<MirrorPedestalItem>,
				2, 4, Offerings, AspectRegistry.Air));
		}

		public static (int type, int stack)[] Offerings() => new (int, int)[] { (ItemID.Glass, 8), (ItemID.Lens, 1) };
	}

	public sealed class GenericMirrorSigil : GenericSigilBase
	{
		protected override RiteForm Form => RiteForm.Mirror;
		protected override string Group => "M4ArcanaBasicMirror";
		protected override string ArcanumId => MirrorRite.ArcanumId;

		public override void SetDefaults()
		{
			base.SetDefaults();
			Item.damage = 30;
			Item.knockBack = 4f;
			Item.shoot = ModContent.ProjectileType<MirrorCurtainProj>();
		}

		protected override void SpawnBase(Player player, EntitySource_ItemUse_WithAmmo source, int type, int damage, float knockback)
		{
			GenericTint.Pack(Data.Core, out float a, out float b);
			Projectile.NewProjectile(source, player.Center, Vector2.Zero, type, damage, knockback, player.whoAmI, (Main.MouseWorld - player.Center).ToRotation(), a, b);
		}
	}
}
