using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Content.Ritual.Arcana.VeinChain;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.TwinPrism
{
	/// <summary>
	/// 双镜棱光 sigil. Base effect = two prisms float in front of the caster for 16 s and throw light bolts at the nearest enemies (<see cref="TwinPrismProj"/>).
	/// Use rules, codex record and save live in <see cref="SigilItemBase"/>.
	/// </summary>
	public sealed class TwinPrismSigil : SigilItemBase
	{
		/// <summary>What the debugger hands out and a perfect rite makes in this world: a tier 3 core matching the laser eye's signature, mirror form.</summary>
		public static SigilData Perfect =>
			new(ArcanaAspects.PerfectCore(NPCID.Retinazer, AspectRegistry.Fire, AspectRegistry.Order), RiteForm.Mirror, false);

		public override string LocalizationCategory => "M3ArcanaTwinPrism.Items";

		protected override string ArcanumId => TwinPrismRite.ArcanumId;

		public override void SetStaticDefaults()
		{
			PrismText.Get("Items.TwinPrismSigil.CoreLine", "Core: {0}");
			PrismText.Get("Items.TwinPrismSigil.ResidualLine", "Residual sigil: no counter effect");
		}

		public override void SetDefaults()
		{
			base.SetDefaults();
			Item.damage = TwinPrismProj.BoltDamage;
			Item.knockBack = 1f;
			Item.shoot = ModContent.ProjectileType<TwinPrismProj>();
			Item.UseSound = SoundID.Item29 with { Pitch = 0.3f };
		}

		protected override void SpawnBase(Player player, EntitySource_ItemUse_WithAmmo source, int type, int damage, float knockback) =>
			Projectile.NewProjectile(source, player.Center, Vector2.Zero, type, damage, knockback, player.whoAmI, (Main.MouseWorld - player.Center).ToRotation());

		public override void ModifyTooltips(List<TooltipLine> tooltips)
		{
			if (Data.Core.IsEmpty)
				return;
			tooltips.Add(new TooltipLine(Mod, "SigilCore", PrismText.Get("Items.TwinPrismSigil.CoreLine", "Core: {0}").Format(Data.Core.AspectText)) { OverrideColor = Data.Core.Color });
			if (Data.Residual)
				tooltips.Add(new TooltipLine(Mod, "SigilResidual", PrismText.Get("Items.TwinPrismSigil.ResidualLine", "Residual sigil: no counter effect").Value) { OverrideColor = Color.Gray });
		}
	}
}
