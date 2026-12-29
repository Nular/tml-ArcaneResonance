using System.Collections.Generic;
using ArcaneResonance.Common.Data;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.PillarResonance
{
	/// <summary>
	/// The four resonance sigils share everything but the pillar: the row number picks the tower, the two aspects of the core and the ember
	/// (<see cref="PillarResonanceRite.Rows"/>). Base effect = a burst of that pillar's colours at the cursor (<see cref="PillarBurstProj"/>, "对应魔素的大爆发").
	/// M5 S4: used while the moon event runs, a cast aimed at a pillar its core matches earns that pillar's 共振余烬, countered or not, residual or not, so a residual sigil
	/// never blocks the way to the sky seal (plan 2.1 / m4-systems 10.1). The server decides which ember (<see cref="EmberGrant"/>); the row is the pillar's, not the item's.
	/// Used when the event is not up there is no ember.
	/// Use rules, codex record and save live in <see cref="SigilItemBase"/>.
	/// </summary>
	public abstract class PillarSigilBase : SigilItemBase
	{
		public const float MaxCastRange = 36 * 16f;

		/// <summary>Index into <see cref="PillarResonanceRite.Rows"/>.</summary>
		protected abstract int RowIndex { get; }

		/// <summary>What the debugger hands out: a core matching the pillar's pair, summon form.</summary>
		public static SigilData Perfect(int rowIndex)
		{
			PillarRow row = PillarResonanceRite.Rows[rowIndex];
			return new SigilData(new CrystalData(row.AspectA, row.AspectB, 80, CrystalData.MaxGrowTier), RiteForm.Summon, false);
		}

		public override string LocalizationCategory => "M4ArcanaPillarResonance.Items";

		protected override string ArcanumId => PillarResonanceRite.ArcanumId;

		public override void SetStaticDefaults()
		{
			PillarText.Get("Items.CoreLine", "Core: {0}");
			PillarText.Get("Items.ResidualLine", "Residual sigil: no counter effect");
		}

		public override void SetDefaults()
		{
			base.SetDefaults();
			Item.damage = 70;
			Item.knockBack = 4f;
			Item.shoot = ModContent.ProjectileType<PillarBurstProj>();
			Item.rare = ItemRarityID.Cyan;
			Item.UseSound = SoundID.Item117;
		}

		protected override void SpawnBase(Player player, EntitySource_ItemUse_WithAmmo source, int type, int damage, float knockback)
		{
			Vector2 to = Main.MouseWorld - player.Center;
			if (to.Length() > MaxCastRange)
				to = to.SafeNormalize(Vector2.UnitX) * MaxCastRange;
			Projectile.NewProjectile(source, player.Center + to, Vector2.Zero, type, damage, knockback, player.whoAmI, RowIndex);
		}

		public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
		{
			bool result = base.Shoot(player, source, position, velocity, type, damage, knockback);
			// Owner's client, once per use. The ember is a gift of the lit pillars, only while the moon event is up (m4-systems 10.1, plan-review S2).
			// M5 S4: the server decides which ember (the row of the pillar this cast aimed at, <see cref="EmberGrant"/>) and sends it back, so nothing is given here.
			if (player.whoAmI == Main.myPlayer && EmberGrant.LiveMask == 0)
				Main.NewText(PillarText.Get("Ember.None", "The pillars are not standing. The sigil burns out and leaves no ember.").Value, Color.Gray);
			return result;
		}

		public override void ModifyTooltips(List<TooltipLine> tooltips)
		{
			if (Data.Core.IsEmpty)
				return;
			tooltips.Add(new TooltipLine(Mod, "SigilCore", PillarText.Get("Items.CoreLine", "Core: {0}").Format(Data.Core.AspectText)) { OverrideColor = Data.Core.Color });
			if (Data.Residual)
				tooltips.Add(new TooltipLine(Mod, "SigilResidual", PillarText.Get("Items.ResidualLine", "Residual sigil: no counter effect").Value) { OverrideColor = Color.Gray });
			bool matched = false;
			for (int i = 0; i < PillarResonanceRite.Rows.Length; i++) {
				if (!PillarResonanceRite.CoreOk(PillarResonanceRite.Rows[i], Data.Core))
					continue;
				matched = true;
				tooltips.Add(new TooltipLine(Mod, "EmberTarget" + i, PillarText.ActionFor(i)) { OverrideColor = new Color(150, 235, 175) });
			}
			if (!matched)
				tooltips.Add(new TooltipLine(Mod, "NoEmber", PillarText.Get("Ember.NoMatch", "This core matches no pillar and cannot earn an ember.").Value) { OverrideColor = Color.Orange });
		}
	}

	public sealed class PillarSolarSigil : PillarSigilBase { protected override int RowIndex => 0; }

	public sealed class PillarVortexSigil : PillarSigilBase { protected override int RowIndex => 1; }

	public sealed class PillarNebulaSigil : PillarSigilBase { protected override int RowIndex => 2; }

	public sealed class PillarStardustSigil : PillarSigilBase { protected override int RowIndex => 3; }

	/// <summary>
	/// Each Sky Seal takes one ember from each pillar. Extra embers stack and can be shared.
	/// </summary>
	public abstract class EmberBase : ModItem
	{
		public override string LocalizationCategory => "M4ArcanaPillarResonance.Items";

		public override void SetDefaults()
		{
			Item.width = 26;
			Item.height = 26;
			Item.maxStack = Item.CommonMaxStack;
			Item.rare = ItemRarityID.Cyan;
			Item.value = Item.sellPrice(gold: 1);
		}
	}

	public sealed class EmberSolar : EmberBase { }

	public sealed class EmberVortex : EmberBase { }

	public sealed class EmberNebula : EmberBase { }

	public sealed class EmberStardust : EmberBase { }
}
