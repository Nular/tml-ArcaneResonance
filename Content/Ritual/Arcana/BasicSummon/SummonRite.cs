using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Content.Research;
using ArcaneResonance.Content.Ritual.Arcana.GenericArcana;
using ArcaneResonance.Content.Ritual.Arcana.Shared;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.BasicSummon
{
	/// <summary>
	/// 通用唤引 (chosen-design 5.5, m4-systems 10.2, M4 T5-c: one basic arcanum per form, no signature, for other mods' bosses and normal play). Registers here:
	///   diagram part  唤引铃座 (the summon form's pedestal, <see cref="SummonBellTile"/>, read only), 2 per side, 6 chalk marks (the same as the four pillars and the true-name chant);
	///   core          <see cref="GenericCore.GenericCoreOk"/>: tier 2 or more, and not one that a summon-form rite wants (a pillar or the chant matching it in 2 aspects). A refused core runs the same rite and is kept;
	///   offerings     3 souls of night (the plan's "any soul" is one item per slot; night is the bell's own material) and 1 mana flower;
	///   time / site   any (no signature, so a 残印 would lose nothing); 30 s;
	///   output        <see cref="GenericSummonSigil"/>, always marked residual.
	/// Registered in PostSetupContent with <see cref="RiteRecipe.Fallback"/>: it is picked only when nothing else is left. That makes it independent of the load order of the four pillars
	/// and the chant, which register in OnModLoad (docs/dev/m4/t5-bc.md, the selection cells, run in both orders).
	/// The research is the note 「五形之余」 (<see cref="BasicsNote"/>) and the summon diagram (<see cref="SummonBellResearch.DiagramSummon"/>, the note 「三星同照」).
	/// </summary>
	public sealed class SummonRite : ModSystem
	{
		public const string ArcanumId = "C.M4r.BasicSummon";

		public override void OnModLoad()
		{
			GenericRite.RegisterResearch(Mod, ArcanumId, "Basic Summon");
			Mod.GetLocalization("Ritual.Recipes.SummonBasic.Name", () => "Universal Summon");
			Mod.GetLocalization("Ritual.Recipes.SummonBasic.Success", () => "The bells answer at once. A summon sigil drops into your hands.");
		}

		public override void PostSetupContent()
		{
			ResearchData.RegisterUnlock(BasicsNote.NoteId, ArcanumId);
			RiteRecipes.Register(GenericRite.Recipe(RiteKind.SummonBasic, "SummonBasic", SummonBellResearch.DiagramSummon, ArcanumId, RiteForm.Summon, RitePartKind.SummonBell,
				ModContent.TileType<SummonBellTile>, ModContent.ItemType<SummonBellItem>, 2, 6, Offerings, AspectRegistry.Void, Complete));
		}

		/// <summary>Called again by the debugger.</summary>
		public static (int type, int stack)[] Offerings() => new (int, int)[] { (ItemID.SoulofNight, 3), (ItemID.ManaFlower, 1) };

		/// <summary>The core passes for the generic summon (the same rule the recipe uses; the debugger asks it too).</summary>
		public static bool CoreOk(CrystalData core) => GenericCore.GenericCoreOk(core, RiteForm.Summon, RitePartKind.SummonBell);

		private static void Complete(RiteCoreTE te, Player starter, bool residual) => GenericRite.Give<GenericSummonSigil>(te, starter, residual, RiteForm.Summon);
	}

	/// <summary>
	/// 通用唤引 sigil. Base effect = a summoning bell at the cursor (<see cref="SummonProj"/>): for 2 s it draws the non-boss enemies within 40 tiles toward itself, then bursts once.
	/// No signature, no counter. Use rules, codex record and save live in <see cref="SigilItemBase"/>.
	/// </summary>
	public sealed class GenericSummonSigil : GenericSigilBase
	{
		public const float MaxCastRange = 30 * 16f;

		/// <summary>What the debugger hands out: a plain sigil with a water-fire core (only the colour of the bell).</summary>
		public static SigilData Plain => new(new CrystalData(AspectRegistry.Water, AspectRegistry.Fire, 80, 2), RiteForm.Summon, true);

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
