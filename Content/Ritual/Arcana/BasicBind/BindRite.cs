using ArcaneResonance.Common;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Content.Ritual.Arcana.GenericArcana;
using ArcaneResonance.Content.Ritual.Arcana.VeinChain;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.BasicBind
{
	/// <summary>Pin ordinary enemies in place. Heavier enemies can still advance.</summary>
	public sealed class BindDebuff : ModBuff
	{
		public const int EnemyTicks = 90;
		public const int BossTicks = 8 * 60;
		public const float PullEnemy = 1f;
		public const float PullBoss = 0.10f;

		public override string LocalizationCategory => "M4ArcanaBasicBind.Buffs";

		public override void SetStaticDefaults()
		{
			Main.debuff[Type] = true;
			Main.buffNoSave[Type] = true;
		}

		public static bool IsBoss(NPC npc) => npc.boss || BossFight.Counts(npc);

		public override void Update(NPC npc, ref int buffIndex)
		{
			// M5-C: every side takes the move back, like every other slow here. Clients also move NPCs and the server syncs velocity, not the pulled-back one, so a server-only pull lets a client's NPC run on and get dragged back (M4 S5 undone).
			npc.position -= npc.velocity * (IsBoss(npc) ? PullBoss : PullEnemy);
			if (Main.dedServ || npc.buffTime[buffIndex] % 5 != 0)
				return;
			// A ring of small sparks turns round the held enemy: the chain the mark closed.
			Color gold = AspectRegistry.Get(AspectRegistry.Order).Color;
			FxParticles.Spawn(new FxParticle {
				Anchor = npc.Center,
				Position = npc.Center,
				Radius = MathHelper.Max(npc.width, npc.height) * 0.7f + 6f,
				Angle = Main.rand.NextFloat(MathHelper.TwoPi),
				AngularSpeed = 0.1f,
				Scale = 0.22f,
				ScaleEnd = 0.04f,
				Color = Color.Lerp(gold, Color.White, Main.rand.NextFloat(0.4f)),
				Glow = true,
				MaxLife = 24,
				Motion = FxMotion.Orbit,
				Sprite = FxSprite.Spark,
				Layer = FxLayer.BehindNPCs,
				Intensity = 0.5f,
			});
		}
	}

	public sealed class BindRite : ModSystem
	{
		public const string ArcanumId = "C.M4r.BasicBind";

		public override void OnModLoad()
		{
			GenericRite.RegisterResearch(Mod, ArcanumId, "BindBasic", "Snare Chain");
			RiteRecipes.Register(GenericRite.Recipe<GenericBlockSigil>(RiteKind.BindBasic, "BindBasic", R4aResearchIds.DiagramSeal, ArcanumId,
				RiteForm.Seal, RitePartKind.ChainStake, ModContent.TileType<ChainStakeTile>, ModContent.ItemType<ChainStakeItem>,
				2, 6, Offerings, AspectRegistry.Order));
		}

		public static (int type, int stack)[] Offerings() => new (int, int)[] { (ItemID.Chain, 3), (ItemID.Cobweb, 5) };
	}

	public sealed class GenericBlockSigil : GenericSigilBase
	{
		protected override RiteForm Form => RiteForm.Seal;
		protected override string Group => "M4ArcanaBasicBind";
		protected override string ArcanumId => BindRite.ArcanumId;

		public override void SetDefaults()
		{
			base.SetDefaults();
			Item.damage = 40;
			Item.knockBack = 2f;
			Item.shoot = ModContent.ProjectileType<BindProj>();
			Item.UseSound = SoundID.Item29;
		}

		protected override void SpawnBase(Player player, EntitySource_ItemUse_WithAmmo source, int type, int damage, float knockback)
		{
			Vector2 aim = (Main.MouseWorld - player.Center).SafeNormalize(new Vector2(player.direction, 0f));
			GenericTint.Pack(Data.Core, out float a, out float b);
			Projectile.NewProjectile(source, player.Center, aim * BindProj.Speed, type, damage, knockback, player.whoAmI, 0f, a, b);
		}
	}
}
