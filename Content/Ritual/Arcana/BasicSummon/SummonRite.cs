using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Content.Ritual.Arcana.GenericArcana;
using ArcaneResonance.Content.Ritual.Arcana.Shared;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.BasicSummon
{
	public sealed class SummonRite : ModSystem
	{
		public const string ArcanumId = "C.M4r.BasicSummon";

		public override void OnModLoad()
		{
			GenericRite.RegisterResearch(Mod, ArcanumId, "SummonBasic", "Gathering Bell");
			RiteRecipes.Register(GenericRite.Recipe<GenericSummonSigil>(RiteKind.SummonBasic, "SummonBasic", SummonBellResearch.DiagramSummon, ArcanumId,
				RiteForm.Summon, RitePartKind.SummonBell, ModContent.TileType<SummonBellTile>, ModContent.ItemType<SummonBellItem>,
				2, 6, Offerings, AspectRegistry.Void));
		}

		public static (int type, int stack)[] Offerings() => new (int, int)[] { (ItemID.SoulofNight, 1), (ItemID.Silk, 5) };
	}

	public sealed class GenericSummonSigil : GenericSigilBase
	{
		protected override RiteForm Form => RiteForm.Summon;
		public const float MaxCastRange = 30 * 16f;
		protected override string Group => "M4ArcanaBasicSummon";
		protected override string ArcanumId => SummonRite.ArcanumId;

		public override void SetDefaults()
		{
			base.SetDefaults();
			Item.damage = 60;
			Item.knockBack = 6f;
			Item.shoot = ModContent.ProjectileType<SummonProj>();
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
