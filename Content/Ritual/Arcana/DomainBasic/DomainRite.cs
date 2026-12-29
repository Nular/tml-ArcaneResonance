using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Common;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Ritual.Arcana.GenericArcana;
using Microsoft.Xna.Framework;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria;

namespace ArcaneResonance.Content.Ritual.Arcana.DomainBasic
{
	/// <summary>Slow regular enemies while the moss field is making contact.</summary>
	public sealed class DomainDebuff : ModBuff
	{
		/// <summary>Share of each tick's movement that is taken back.</summary>
		public const float Pull = 0.25f;

		public override string LocalizationCategory => "M3ArcanaDomainBasic.Buffs";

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

	public sealed class DomainRite : ModSystem
	{
		public const string ArcanumId = "C.M3r.ArcanumDomain";

		public override void OnModLoad()
		{
			GenericRite.RegisterResearch(Mod, ArcanumId, "DomainBasic", "Moss Garden");
			RiteRecipes.Register(GenericRite.Recipe<DomainSigil>(RiteKind.DomainBasic, "DomainBasic", ResearchIds.DiagramDomain, ArcanumId,
				RiteForm.Domain, RitePartKind.StonePedestal, ModContent.TileType<StonePedestalTile>, ModContent.ItemType<StonePedestalItem>,
				2, 6, Offerings, AspectRegistry.Earth));
		}

		public static (int type, int stack)[] Offerings() => new (int, int)[] { (ItemID.StoneBlock, 20), (ModContent.ItemType<MossbellHerb>(), 1) };
	}

	public sealed class DomainSigil : GenericSigilBase
	{
		protected override RiteForm Form => RiteForm.Domain;
		protected override string Group => "M3ArcanaDomainBasic";
		protected override string ArcanumId => DomainRite.ArcanumId;

		public override void SetDefaults()
		{
			base.SetDefaults();
			Item.damage = 30;
			Item.knockBack = 0f;
			Item.shoot = ModContent.ProjectileType<DomainFieldProj>();
			Item.UseSound = SoundID.Item29;
		}

		protected override void SpawnBase(Player player, EntitySource_ItemUse_WithAmmo source, int type, int damage, float knockback)
		{
			GenericTint.Pack(Data.Core, out float a, out float b);
			Projectile.NewProjectile(source, player.Bottom - new Vector2(0f, 4f), Vector2.Zero, type, damage, knockback, player.whoAmI, 0f, a, b);
		}
	}
}
