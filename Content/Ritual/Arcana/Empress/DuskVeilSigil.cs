using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.Empress
{
	/// <summary>
	/// 暮帘 sigil. Base effect = a veil of dusk settles where the caster stands for 15 s (<see cref="DuskVeilProj"/>): the light dims inside it and enemy shots
	/// fired inside leave 10% slower. Counter: see <see cref="EmpressRite"/>. Use rules, codex record and save live in <see cref="SigilItemBase"/>.
	/// </summary>
	public sealed class DuskVeilSigil : SigilItemBase
	{
		/// <summary>What the debugger hands out and a perfect rite makes: a star core 律·火·风, domain form.</summary>
		public static SigilData Perfect =>
			new(new CrystalData(AspectRegistry.Fire, AspectRegistry.Air, 80, CrystalData.MaxGrowTier, CrystalTrait.None, AspectRegistry.Order), RiteForm.Domain, false);

		public override string LocalizationCategory => "M4ArcanaEmpress.Items";

		protected override string ArcanumId => EmpressRite.ArcanumId;

		public override void SetStaticDefaults()
		{
			EmpressText.Get("Items.CoreLine", "Core: {0}");
			EmpressText.Get("Items.ResidualLine", "Residual sigil: no counter effect");
		}

		public override void SetDefaults()
		{
			base.SetDefaults();
			Item.damage = 0; // the veil does not hurt anything
			Item.knockBack = 0f;
			Item.shoot = ModContent.ProjectileType<DuskVeilProj>();
			Item.rare = ItemRarityID.Lime;
			Item.UseSound = SoundID.Item29 with { Pitch = -0.6f };
		}

		protected override void SpawnBase(Player player, EntitySource_ItemUse_WithAmmo source, int type, int damage, float knockback) =>
			Projectile.NewProjectile(source, player.Center, Vector2.Zero, type, 0, 0f, player.whoAmI);

		public override void ModifyTooltips(List<TooltipLine> tooltips)
		{
			if (Data.Core.IsEmpty)
				return;
			tooltips.Add(new TooltipLine(Mod, "SigilCore", EmpressText.Get("Items.CoreLine", "Core: {0}").Format(Data.Core.AspectText)) { OverrideColor = Data.Core.Color });
			if (Data.Residual)
				tooltips.Add(new TooltipLine(Mod, "SigilResidual", EmpressText.Get("Items.ResidualLine", "Residual sigil: no counter effect").Value) { OverrideColor = Color.Gray });
		}
	}
}
