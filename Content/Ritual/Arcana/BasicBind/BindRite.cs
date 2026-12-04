using ArcaneResonance.Common;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Fx;
using ArcaneResonance.Content.Research;
using ArcaneResonance.Content.Ritual.Arcana.GenericArcana;
using ArcaneResonance.Content.Ritual.Arcana.VeinChain;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.BasicBind
{
	/// <summary>
	/// 封锁: the debuff of the generic bind sigil's mark. A non-boss enemy is held still (the whole of last tick's move is taken back, the AI still sees its own velocity, the way the universal
	/// domain's press does); a boss only loses a tenth of its move (chosen-design 4.7: a generic arcanum changes no boss mechanic, it only eases it). Put on by the owner's client
	/// when the mark hits (vanilla syncs NPC buffs); the particles run on every client.
	/// shortcut: a boss that is immune to every buff (the Moon Lord) is not slowed; the mark's damage still lands. Upgrade only if a boss list of immunities is wanted.
	/// </summary>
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
			// M4 review S5: only the side that owns NPC movement (server / single player) takes the move back; a client that does it too fights the position the server syncs and the enemy jitters.
			if (Main.netMode != NetmodeID.MultiplayerClient)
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

	/// <summary>
	/// 通用封锁 (chosen-design 5.5, m4-systems 10.2, M4 T5-b: one basic arcanum per form, no signature, for other mods' bosses and normal play). Registers here:
	///   diagram part  锁链桩 (the seal form's pedestal, read only), 2 per side, 6 chalk marks;
	///   core          <see cref="GenericCore.GenericCoreOk"/>: tier 2 or more, and not one that a seal-form rite wants. A refused core runs the same rite and is kept;
	///   offerings     10 iron bars (lead bars in a lead world) and 10 chains;
	///   time / site   any (no signature, so a 残印 would lose nothing); 30 s;
	///   output        <see cref="GenericBlockSigil"/>, always marked residual.
	/// Registered in PostSetupContent with <see cref="RiteRecipe.Fallback"/>: it is picked only when nothing else is left (docs/dev/m4/t5-bc.md, the selection cells).
	/// The research is the note 「五形之余」 (<see cref="BasicsNote"/>) and the seal diagram, which every seal-form arcanum needs.
	/// </summary>
	public sealed class BindRite : ModSystem
	{
		public const string ArcanumId = "C.M4r.BasicBind";

		public override void OnModLoad()
		{
			GenericRite.RegisterResearch(Mod, ArcanumId, "Basic Block");
			Mod.GetLocalization("Ritual.Recipes.BindBasic.Name", () => "Universal Block");
			Mod.GetLocalization("Ritual.Recipes.BindBasic.Success", () => "The chain hangs taut. A block sigil drops into your hands.");
		}

		public override void PostSetupContent()
		{
			ResearchData.RegisterUnlock(BasicsNote.NoteId, ArcanumId);
			RiteRecipes.Register(GenericRite.Recipe(RiteKind.BindBasic, "BindBasic", R4aResearchIds.DiagramSeal, ArcanumId, RiteForm.Seal, RitePartKind.ChainStake,
				ModContent.TileType<ChainStakeTile>, ModContent.ItemType<ChainStakeItem>, 2, 6, Offerings, AspectRegistry.Order, Complete));
		}

		/// <summary>Called again by the debugger.</summary>
		public static (int type, int stack)[] Offerings() => new (int, int)[] { (GenericRite.IronBar, 10), (ItemID.Chain, 10) };

		/// <summary>The core passes for the generic block (the same rule the recipe uses; the debugger asks it too).</summary>
		public static bool CoreOk(CrystalData core) => Shared.GenericCore.GenericCoreOk(core, RiteForm.Seal, RitePartKind.ChainStake);

		private static void Complete(RiteCoreTE te, Player starter, bool residual) => GenericRite.Give<GenericBlockSigil>(te, starter, residual, RiteForm.Seal);
	}

	/// <summary>
	/// 通用封锁 sigil. Base effect = a seal mark flung at the cursor (<see cref="BindProj"/>): an enemy it hits is held still for 1.5 s, a boss only slowed by a tenth for 8 s.
	/// No signature, no counter. Use rules, codex record and save live in <see cref="SigilItemBase"/>.
	/// </summary>
	public sealed class GenericBlockSigil : GenericSigilBase
	{
		/// <summary>What the debugger hands out: a plain sigil with an order-earth core (only the colour of the mark).</summary>
		public static SigilData Plain => new(new CrystalData(AspectRegistry.Order, AspectRegistry.Earth, 80, 2), RiteForm.Seal, true);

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
