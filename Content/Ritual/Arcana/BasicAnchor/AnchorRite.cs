using ArcaneResonance.Common;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Research;
using ArcaneResonance.Content.Ritual.Anchor;
using ArcaneResonance.Content.Ritual.Arcana.GenericArcana;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.BasicAnchor
{
	/// <summary>
	/// 定锚: the debuff of the generic anchor's field. A non-boss enemy inside loses a fifth of its move (a fifth of last tick's move is taken back, the AI still sees its own velocity,
	/// the way the universal domain's press does). Bosses are skipped (chosen-design 4.7: a generic arcanum changes no boss mechanic). Put on by <see cref="AnchorProj"/> on the
	/// server or in single player (vanilla syncs NPC buffs).
	/// </summary>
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
			// M4 review S5: only the side that owns NPC movement takes the move back (same as BindDebuff and the universal domain's press).
			if (Main.netMode != NetmodeID.MultiplayerClient && !npc.boss && !BossFight.Counts(npc))
				npc.position -= npc.velocity * Pull;
		}
	}

	/// <summary>
	/// 通用锚定 (chosen-design 5.5, m4-systems 10.2, M4 T5-c: one basic arcanum per form, no signature, for other mods' bosses and normal play). Registers here:
	///   diagram part  镇渊铁桩 (the anchor form's pedestal, read only), 1 per side, 4 chalk marks (the same size as the abyss nail's);
	///   core          <see cref="GenericCore.GenericCoreOk"/>: tier 2 or more, and not one that an anchor-form rite wants (the abyss nail wants 熔, the node-creating rite a tier 3 without 熔). A refused core runs the same rite and is kept;
	///   offerings     50 stone blocks and 5 iron bars (lead bars in a lead world);
	///   time / site   any (no signature, so a 残印 would lose nothing); 30 s;
	///   output        <see cref="GenericAnchorSigil"/>, always marked residual.
	/// Registered in PostSetupContent with <see cref="RiteRecipe.Fallback"/>: it is picked only when nothing else is left (docs/dev/m4/t5-bc.md, the selection cells).
	/// The research is the note 「五形之余」 (<see cref="BasicsNote"/>) and the anchor diagram, which every anchor-form arcanum needs.
	/// </summary>
	public sealed class AnchorRite : ModSystem
	{
		public const string ArcanumId = "C.M4r.BasicAnchor";

		public override void OnModLoad()
		{
			GenericRite.RegisterResearch(Mod, ArcanumId, "Basic Anchor");
			Mod.GetLocalization("Ritual.Recipes.AnchorBasic.Name", () => "Universal Anchor");
			Mod.GetLocalization("Ritual.Recipes.AnchorBasic.Success", () => "The pile bites into the ground. An anchor sigil drops into your hands.");
		}

		public override void PostSetupContent()
		{
			ResearchData.RegisterUnlock(BasicsNote.NoteId, ArcanumId);
			RiteRecipes.Register(GenericRite.Recipe(RiteKind.AnchorBasic, "AnchorBasic", ResearchIds.DiagramAnchor, ArcanumId, RiteForm.Anchor, RitePartKind.AnchorPile,
				ModContent.TileType<AnchorPileTile>, ModContent.ItemType<AnchorPileItem>, 1, 4, Offerings, AspectRegistry.Earth, Complete));
		}

		/// <summary>Called again by the debugger.</summary>
		public static (int type, int stack)[] Offerings() => new (int, int)[] { (ItemID.StoneBlock, 50), (GenericRite.IronBar, 5) };

		/// <summary>The core passes for the generic anchor (the same rule the recipe uses; the debugger asks it too).</summary>
		public static bool CoreOk(CrystalData core) => Shared.GenericCore.GenericCoreOk(core, RiteForm.Anchor, RitePartKind.AnchorPile);

		private static void Complete(RiteCoreTE te, Player starter, bool residual) => GenericRite.Give<GenericAnchorSigil>(te, starter, residual, RiteForm.Anchor);
	}

	/// <summary>
	/// 通用锚定 sigil. Base effect = an anchor driven into the ground at the caster's feet for 20 s (<see cref="AnchorProj"/>): enemies near it are slowed, players near it are not knocked
	/// back. No signature, no counter. Use rules, codex record and save live in <see cref="SigilItemBase"/>.
	/// </summary>
	public sealed class GenericAnchorSigil : GenericSigilBase
	{
		/// <summary>What the debugger hands out: a plain sigil with a water-air core (only the colour of the field).</summary>
		public static SigilData Plain => new(new CrystalData(AspectRegistry.Water, AspectRegistry.Air, 80, 2), RiteForm.Anchor, true);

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
