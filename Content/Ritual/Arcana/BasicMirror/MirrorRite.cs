using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Research;
using ArcaneResonance.Content.Ritual.Arcana.GenericArcana;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.BasicMirror
{
	/// <summary>
	/// 通用镜像 (chosen-design 5.5, m4-systems 10.2, M4 T5-c: one basic arcanum per form, no signature, for other mods' bosses and normal play). Registers here:
	///   diagram part  镜面基座 (the mirror form's pedestal, read only), 2 per side, 4 chalk marks;
	///   core          <see cref="GenericCore.GenericCoreOk"/>: tier 2 or more, and not one that a mirror-form rite wants. A refused core runs the same rite and is kept;
	///   offerings     20 glass and 1 sapphire (the plan's "any gem" is one item per slot; the sapphire keeps this set apart from the Mirror Veil's glass, 3 amethysts and draught);
	///   time / site   any (no signature, so a 残印 would lose nothing); 30 s;
	///   output        <see cref="GenericMirrorSigil"/>, always marked residual.
	/// Registered in PostSetupContent with <see cref="RiteRecipe.Fallback"/>: it is picked only when nothing else is left (docs/dev/m4/t5-bc.md, the selection cells).
	/// The research is the note 「五形之余」 (<see cref="BasicsNote"/>) and the mirror diagram, which every mirror-form arcanum needs.
	/// </summary>
	public sealed class MirrorRite : ModSystem
	{
		public const string ArcanumId = "C.M4r.BasicMirror";

		public override void OnModLoad()
		{
			GenericRite.RegisterResearch(Mod, ArcanumId, "Basic Mirror");
			Mod.GetLocalization("Ritual.Recipes.MirrorBasic.Name", () => "Universal Mirror");
			Mod.GetLocalization("Ritual.Recipes.MirrorBasic.Success", () => "The glass holds still. A mirror sigil drops into your hands.");
		}

		public override void PostSetupContent()
		{
			ResearchData.RegisterUnlock(BasicsNote.NoteId, ArcanumId);
			RiteRecipes.Register(GenericRite.Recipe(RiteKind.MirrorBasic, "MirrorBasic", ResearchIds.DiagramMirror, ArcanumId, RiteForm.Mirror, RitePartKind.MirrorPedestal,
				ModContent.TileType<MirrorPedestalTile>, ModContent.ItemType<MirrorPedestalItem>, 2, 4, Offerings, AspectRegistry.Air, Complete));
		}

		/// <summary>Called again by the debugger.</summary>
		public static (int type, int stack)[] Offerings() => new (int, int)[] { (ItemID.Glass, 20), (ItemID.Sapphire, 1) };

		/// <summary>The core passes for the generic mirror (the same rule the recipe uses; the debugger asks it too).</summary>
		public static bool CoreOk(CrystalData core) => Shared.GenericCore.GenericCoreOk(core, RiteForm.Mirror, RitePartKind.MirrorPedestal);

		private static void Complete(RiteCoreTE te, Player starter, bool residual) => GenericRite.Give<GenericMirrorSigil>(te, starter, residual, RiteForm.Mirror);
	}

	/// <summary>
	/// 通用镜像 sigil. Base effect = an 8 s mirror curtain in front of the player, facing the cursor (<see cref="MirrorCurtainProj"/>). No signature, no counter.
	/// Use rules, codex record and save live in <see cref="SigilItemBase"/>.
	/// </summary>
	public sealed class GenericMirrorSigil : GenericSigilBase
	{
		/// <summary>What the debugger hands out: a plain sigil with an air-earth core (only the colour of the curtain).</summary>
		public static SigilData Plain => new(new CrystalData(AspectRegistry.Air, AspectRegistry.Earth, 80, 2), RiteForm.Mirror, true);

		protected override string Group => "M4ArcanaBasicMirror";

		protected override string ArcanumId => MirrorRite.ArcanumId;

		public override void SetDefaults()
		{
			base.SetDefaults();
			Item.damage = 30;
			Item.knockBack = 4f;
			Item.shoot = ModContent.ProjectileType<MirrorCurtainProj>();
		}

		protected override void SpawnBase(Player player, EntitySource_ItemUse_WithAmmo source, int type, int damage, float knockback)
		{
			GenericTint.Pack(Data.Core, out float a, out float b);
			Projectile.NewProjectile(source, player.Center, Vector2.Zero, type, damage, knockback, player.whoAmI, (Main.MouseWorld - player.Center).ToRotation(), a, b);
		}
	}
}
