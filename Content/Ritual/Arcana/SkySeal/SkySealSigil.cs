using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.SkySeal
{
	/// <summary>
	/// 天穹封印 sigil. Base effect = a seal at the cursor and a column of light into it (<see cref="SkySealProj"/>), then 10 s of slower enemy shots around it.
	/// A perfect star core (<see cref="SkySealRite.CoreOk"/>) shatters the next deathray from the Moon Lord.
	/// Use rules, codex record and save live in <see cref="SigilItemBase"/> (the star core is saved by CrystalData v3).
	/// </summary>
	public sealed class SkySealSigil : SigilItemBase
	{
		public const float MaxCastRange = 40 * 16f;

		/// <summary>What the debugger hands out and a perfect rite makes: a star core 虚·律·乱, seal form.</summary>
		public static SigilData Perfect =>
			new(new CrystalData(AspectRegistry.Void, AspectRegistry.Order, 80, CrystalData.MaxGrowTier, CrystalTrait.None, AspectRegistry.Chaos), RiteForm.Seal, false);

		public override string LocalizationCategory => "M4ArcanaSkySeal.Items";

		protected override string ArcanumId => SkySealRite.ArcanumId;

		public override void SetStaticDefaults()
		{
			SkyText.Get("Items.CoreLine", "Core: {0}");
			SkyText.Get("Items.ResidualLine", "Residual sigil casts the spell without the crystal wave");
		}

		public override void SetDefaults()
		{
			base.SetDefaults();
			Item.damage = 90;
			Item.knockBack = 0f;
			Item.shoot = ModContent.ProjectileType<SkySealProj>();
			Item.rare = ItemRarityID.Red;
			Item.UseSound = SoundID.Item117;
		}

		protected override void SpawnBase(Player player, EntitySource_ItemUse_WithAmmo source, int type, int damage, float knockback)
		{
			Vector2 to = Main.MouseWorld - player.Center;
			if (to.Length() > MaxCastRange)
				to = to.SafeNormalize(Vector2.UnitX) * MaxCastRange;
			Projectile.NewProjectile(source, player.Center + to, Vector2.Zero, type, damage, knockback, player.whoAmI);
			player.GetModPlayer<SkyEmbers>().Kindle(damage);
		}

		public override void ModifyTooltips(List<TooltipLine> tooltips)
		{
			if (Data.Core.IsEmpty)
				return;
			tooltips.Add(new TooltipLine(Mod, "SigilCore", SkyText.Get("Items.CoreLine", "Core: {0}").Format(Data.Core.AspectText)) { OverrideColor = Data.Core.Color });
			if (Data.Residual)
				tooltips.Add(new TooltipLine(Mod, "SigilResidual", SkyText.Get("Items.ResidualLine", "Residual sigil casts the spell without the crystal wave").Value) { OverrideColor = Color.Gray });
		}
	}
}
