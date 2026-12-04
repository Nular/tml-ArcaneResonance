using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.Cultist
{
	/// <summary>
	/// 真名点唱 sigil. Base effect = a name is sung (<see cref="TrueNameCarolProj"/>): for 15 s every enemy within a screen of the caster that hides (invisible, or a clone of the Lunatic Cultist)
	/// is marked with a ring and a rune, and the real Lunatic Cultist with a gold one. Counter: see <see cref="TrueNameSongRite"/>. Use rules, codex record and save live in <see cref="SigilItemBase"/>.
	/// </summary>
	public sealed class TrueNameCarolSigil : SigilItemBase
	{
		/// <summary>What the debugger hands out and a perfect rite makes: a tier 3 crystal 虚·律, summon form.</summary>
		public static SigilData Perfect =>
			new(new CrystalData(AspectRegistry.Void, AspectRegistry.Order, 80, CrystalData.MaxGrowTier), RiteForm.Summon, false);

		public override string LocalizationCategory => "M4ArcanaCultist.Items";

		protected override string ArcanumId => TrueNameSongRite.ArcanumId;

		public override void SetStaticDefaults()
		{
			CultistText.Get("Items.CoreLine", "Core: {0}");
			CultistText.Get("Items.ResidualLine", "Residual sigil: no counter effect");
		}

		public override void SetDefaults()
		{
			base.SetDefaults();
			Item.damage = 0; // the name hurts nothing, it only shows
			Item.knockBack = 0f;
			Item.shoot = ModContent.ProjectileType<TrueNameCarolProj>();
			Item.rare = ItemRarityID.Red;
			Item.UseSound = SoundID.Item4 with { Pitch = -0.2f };
		}

		protected override void SpawnBase(Player player, EntitySource_ItemUse_WithAmmo source, int type, int damage, float knockback) =>
			Projectile.NewProjectile(source, player.Center, Vector2.Zero, type, 0, 0f, player.whoAmI);

		public override void ModifyTooltips(List<TooltipLine> tooltips)
		{
			if (Data.Core.IsEmpty)
				return;
			tooltips.Add(new TooltipLine(Mod, "SigilCore", CultistText.Get("Items.CoreLine", "Core: {0}").Format(Data.Core.AspectText)) { OverrideColor = Data.Core.Color });
			if (Data.Residual)
				tooltips.Add(new TooltipLine(Mod, "SigilResidual", CultistText.Get("Items.ResidualLine", "Residual sigil: no counter effect").Value) { OverrideColor = Color.Gray });
		}
	}
}
