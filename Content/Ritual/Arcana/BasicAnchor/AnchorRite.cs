using ArcaneResonance.Common;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Ritual.Anchor;
using ArcaneResonance.Content.Ritual.Arcana.GenericArcana;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.BasicAnchor
{
	/// <summary>The anchor slows nearby ordinary enemies, with or without a crystal.</summary>
	public sealed class AnchorDebuff : ModBuff
	{
		/// <summary>Share of each tick's movement that is taken back (m4-systems 10.2: 移速 −20%).</summary>
		public const float Pull = 0.20f;

		public override string LocalizationCategory => "M4ArcanaBasicAnchor.Buffs";

		public override void SetStaticDefaults()
		{
			Main.debuff[Type] = true;
			Main.buffNoSave[Type] = true;
		}

		public override void Update(NPC npc, ref int buffIndex)
		{
			if (!npc.boss && !BossFight.Counts(npc))
				npc.position -= npc.velocity * Pull;
		}
	}

	public sealed class AnchorRite : ModSystem
	{
		public const string ArcanumId = "C.M4r.BasicAnchor";

		public override void OnModLoad()
		{
			GenericRite.RegisterResearch(Mod, ArcanumId, "AnchorBasic", "Steadfast Anchor");
			RiteRecipes.Register(GenericRite.Recipe<GenericAnchorSigil>(RiteKind.AnchorBasic, "AnchorBasic", ResearchIds.DiagramAnchor, ArcanumId,
				RiteForm.Anchor, RitePartKind.AnchorPile, ModContent.TileType<AnchorPileTile>, ModContent.ItemType<AnchorPileItem>,
				1, 4, Offerings, AspectRegistry.Earth));
		}

		public static (int type, int stack)[] Offerings() => new (int, int)[] { (ItemID.StoneBlock, 20), (GenericRite.IronBar, 3) };
	}

	public sealed class GenericAnchorSigil : GenericSigilBase
	{
		protected override RiteForm Form => RiteForm.Anchor;
		protected override string Group => "M4ArcanaBasicAnchor";
		protected override string ArcanumId => AnchorRite.ArcanumId;

		public override void SetDefaults()
		{
			base.SetDefaults();
			Item.damage = 0; // the anchor does no damage: it holds ground
			Item.knockBack = 0f;
			Item.shoot = ModContent.ProjectileType<AnchorProj>();
			Item.UseSound = SoundID.Item37;
		}

		protected override void SpawnBase(Player player, EntitySource_ItemUse_WithAmmo source, int type, int damage, float knockback)
		{
			GenericTint.Pack(Data.Core, out float a, out float b);
			Projectile.NewProjectile(source, player.Bottom - new Vector2(0f, 4f), Vector2.Zero, type, 0, 0f, player.whoAmI, 0f, a, b);
		}
	}
}
