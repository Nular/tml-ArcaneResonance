using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Debug
{
	/// <summary>
	/// Debug item for the FX sample: draws a rotating multi-layer magic circle at the player's feet for 5 s.
	/// Recipe: 1 dirt block, no station. Uses the vanilla Amethyst Staff sprite.
	/// </summary>
	public sealed class FxSampleWand : ModItem
	{
		public override string Texture => $"Terraria/Images/Item_{ItemID.AmethystStaff}";

		public override void SetDefaults()
		{
			Item.width = 40;
			Item.height = 40;
			Item.useStyle = ItemUseStyleID.HoldUp;
			Item.useTime = 30;
			Item.useAnimation = 30;
			Item.noMelee = true;
			Item.shoot = ModContent.ProjectileType<FxSampleCircleProj>();
			Item.shootSpeed = 0f;
			Item.rare = ItemRarityID.Blue;
			Item.UseSound = SoundID.Item29;
		}

		public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
		{
			// One circle per player: restart instead of stacking.
			foreach (Projectile p in Main.ActiveProjectiles) {
				if (p.owner == player.whoAmI && p.type == type)
					p.Kill();
			}
			Projectile.NewProjectile(source, player.Bottom, Vector2.Zero, type, 0, 0f, player.whoAmI);
			return false;
		}

		public override void AddRecipes()
		{
			CreateRecipe()
				.AddIngredient(ItemID.DirtBlock)
				.Register();
		}
	}
}
