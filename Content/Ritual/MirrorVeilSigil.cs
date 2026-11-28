using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Research;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual
{
	/// <summary>
	/// 镜光帷幕 sigil. Base effect = a 12 s rotating mirror veil in front of the player (<see cref="MirrorVeilProj"/>).
	/// Use rules, codex record and save live in <see cref="SigilItemBase"/>.
	/// </summary>
	public sealed class MirrorVeilSigil : SigilItemBase
	{
		/// <summary>The sigil the debugger hands out and a perfect rite makes: Fire·Order core, mirror form.</summary>
		public static SigilData Perfect => new(new CrystalData(AspectRegistry.Fire, AspectRegistry.Order, 80, 3), RiteForm.Mirror, false);

		protected override string ArcanumId => ResearchIds.ArcanumMirrorVeil;

		public override void SetDefaults()
		{
			base.SetDefaults();
			Item.damage = 30;
			Item.knockBack = 4f;
			Item.shoot = ModContent.ProjectileType<MirrorVeilProj>();
		}

		protected override void SpawnBase(Player player, EntitySource_ItemUse_WithAmmo source, int type, int damage, float knockback) =>
			Projectile.NewProjectile(source, player.Center, Vector2.Zero, type, damage, knockback, player.whoAmI, (Main.MouseWorld - player.Center).ToRotation());
	}
}
