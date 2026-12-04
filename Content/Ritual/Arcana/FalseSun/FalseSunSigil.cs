using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Content.Ritual.Arcana.VeinChain;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.FalseSun
{
	/// <summary>
	/// 伪日轮 sigil. Base effect = a false sun hangs where the cursor points (at most 28 tiles from the caster) for 16 s and scorches what stands in its light
	/// (<see cref="FalseSunProj"/>). Use rules, codex record and save live in <see cref="SigilItemBase"/>.
	/// </summary>
	public sealed class FalseSunSigil : SigilItemBase
	{
		/// <summary>How far from the caster the sun may be put (pixels).</summary>
		public const float MaxAim = 28 * 16f;

		/// <summary>What the debugger hands out and a perfect rite makes in this world: a core matching Mothron's signature, mirror form.</summary>
		public static SigilData Perfect =>
			new(ArcanaAspects.PerfectCore(NPCID.Mothron, AspectRegistry.Fire, AspectRegistry.Order), RiteForm.Mirror, false);

		public override string LocalizationCategory => "M3ArcanaFalseSun.Items";

		protected override string ArcanumId => FalseSunRite.ArcanumId;

		public override void SetStaticDefaults()
		{
			SunText.Get("Items.FalseSunSigil.CoreLine", "Core: {0}");
			SunText.Get("Items.FalseSunSigil.ResidualLine", "Residual sigil: no counter effect");
		}

		public override void SetDefaults()
		{
			base.SetDefaults();
			Item.damage = FalseSunProj.PulseDamage;
			Item.knockBack = 0f;
			Item.shoot = ModContent.ProjectileType<FalseSunProj>();
			Item.UseSound = SoundID.Item29 with { Pitch = -0.4f };
		}

		protected override void SpawnBase(Player player, EntitySource_ItemUse_WithAmmo source, int type, int damage, float knockback)
		{
			Vector2 aim = Main.MouseWorld - player.Center;
			if (aim.Length() > MaxAim)
				aim = aim.SafeNormalize(Vector2.UnitY * -1f) * MaxAim;
			Vector2 at = player.Center + aim;
			at.X = MathHelper.Clamp(at.X, 80f, Main.maxTilesX * 16f - 80f);
			at.Y = MathHelper.Clamp(at.Y, 80f, Main.maxTilesY * 16f - 80f);
			Projectile.NewProjectile(source, at, Vector2.Zero, type, damage, knockback, player.whoAmI);
		}

		public override void ModifyTooltips(List<TooltipLine> tooltips)
		{
			if (Data.Core.IsEmpty)
				return;
			tooltips.Add(new TooltipLine(Mod, "SigilCore", SunText.Get("Items.FalseSunSigil.CoreLine", "Core: {0}").Format(Data.Core.AspectText)) { OverrideColor = Data.Core.Color });
			if (Data.Residual)
				tooltips.Add(new TooltipLine(Mod, "SigilResidual", SunText.Get("Items.FalseSunSigil.ResidualLine", "Residual sigil: no counter effect").Value) { OverrideColor = Color.Gray });
		}
	}
}
