using System.Collections.Generic;
using ArcaneResonance.Common;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Research;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.DomainBasic
{
	/// <summary>Texts of this arcanum: Mods.ArcaneResonance.M3ArcanaDomainBasic.* from Localization/*_Mods.ArcaneResonance.M3ArcanaDomainBasic.hjson (F1Text style).</summary>
	public static class DomainText
	{
		public static LocalizedText Get(string key, string fallback) =>
			ModContent.GetInstance<ArcaneResonance>().GetLocalization("M3ArcanaDomainBasic." + key, () => fallback);
	}

	/// <summary>
	/// 压域: put on non-boss enemies the field hits, so they move slower inside it. Not a counter (the generic domain has no signature), and bosses are skipped:
	/// a generic arcanum changes no boss mechanic (chosen-design 4.7 "只克制不秒杀"). Same pull-back the counters use: part of this tick's velocity is taken from the
	/// position, the AI still sees its own velocity (CounterKitNPC.PostAI).
	/// </summary>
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

	/// <summary>
	/// 通用领域 (chosen-design 5.5: one basic arcanum per form, no signature, for other mods' bosses and normal play; round3-plan 3.1, written like M2's 通用爆发).
	/// Registers here:
	///   diagram part  重岩基座 (<see cref="RitePartKind.StonePedestal"/>, read only), 2 per side, 6 chalk marks (round = domain);
	///   core          tier 2 or more, and not one that a signature rite would take (<see cref="CoreOk"/>). A refused core runs the same rite and is kept (no sigil data lost);
	///   offerings     stone x50, mossbell x2 (the plan says "any magic herb"; the recipe format has one item per slot, so one is fixed);
	///   time / site   any (no signature, so there is nothing a 残印 would lose);
	///   output        a sigil (<see cref="DomainSigil"/>). It is always marked residual, so <see cref="SigilSystem.TryApplyCounter"/> never matches it, whatever its core.
	///                 The core is only the field's colour.
	/// Registration: <see cref="RiteRecipe.Fallback"/> and registered in PostSetupContent, after every other mod system's OnModLoad, so it is last in the list and
	/// <see cref="RiteDiagram.PickAmong"/> takes it only when nothing else is left (docs/dev/m3/t4-b.md section 3: the selection matrix).
	/// </summary>
	public sealed class DomainRite : ModSystem
	{
		public const string ArcanumId = "C.M3r.ArcanumDomain";
		public const int BuildTicks = 30 * 60;

		public override void OnModLoad()
		{
			ResearchIds.RegisterM2(ArcanumId);
			Mod.GetLocalization("Research.Names." + ArcanumId.Replace('.', '_'), () => "Arcanum: Universal Domain");
			Mod.GetLocalization("Ritual.Recipes.DomainBasic.Name", () => "Universal Domain");
			Mod.GetLocalization("Ritual.Recipes.DomainBasic.Success", () => "The ring closes. A domain sigil settles in your hands.");
		}

		public override void PostSetupContent()
		{
			// Same note as the basic burst: the M2 diagrams and basic arcana hang on "阵学二层".
			ResearchData.RegisterUnlock(A1ResearchIds.NoteCircles, ArcanumId);

			RiteRecipes.Register(new RiteRecipe {
				Kind = RiteKind.DomainBasic,
				Key = "DomainBasic",
				Research = new[] { ResearchIds.DiagramDomain, ArcanumId },
				Form = RiteForm.Domain,
				PedestalTile = ModContent.TileType<StonePedestalTile>,
				Part = RitePartKind.StonePedestal,
				PedestalItem = ModContent.ItemType<StonePedestalItem>,
				MinPerSide = 2,
				MinChalk = 6,
				NeedsCore = true,
				CoreOk = CoreOk,
				ResidualAllowed = true,
				Output = RiteOutput.Sigil,
				Offerings = () => new (int, int)[] { (ItemID.StoneBlock, 50), (ModContent.ItemType<MossbellHerb>(), 2) },
				Time = () => true,
				Site = _ => true,
				DurationTicks = BuildTicks,
				Aspect = AspectRegistry.Earth,
				Complete = Complete,
				Fallback = true,
			});
		}

		/// <summary>
		/// Tier 2 or more and a core no other arcanum on the stone pedestal wants: not matched by a domain-form signature (2 aspects, the way the sigil is matched),
		/// and not accepted by the CoreOk of any other recipe on the same pedestal. So a core is only ever "spent" here when it would give no counter anywhere else.
		/// Runs at rite checks and in the selection (server and client), after every recipe is registered.
		/// </summary>
		public static bool CoreOk(CrystalData core)
		{
			if (core.IsEmpty || core.Tier < 2)
				return false;
			var asDomain = new SigilData(core, RiteForm.Domain, false);
			foreach (KeyValuePair<int, Signature> kv in Signatures.Registered)
				if (kv.Value.Form == RiteForm.Domain && Signatures.Match(Signatures.Get(kv.Key), asDomain) >= 2)
					return false;
			foreach (RiteRecipe r in RiteRecipes.All)
				if (r.Kind != RiteKind.DomainBasic && !r.Fallback && r.Part == RitePartKind.StonePedestal && r.CoreOk != null && r.CoreOk(core))
					return false;
			return true;
		}

		/// <summary>Server / single player: gives the sigil. A core that passed is used up (it tints the field); a refused one stays in the rite core.</summary>
		private static void Complete(RiteCoreTE te, Player starter, bool residual)
		{
			CrystalData carried = residual ? default : te.Core;
			if (starter != null && starter.active) {
				var item = new Item(ModContent.ItemType<DomainSigil>());
				((DomainSigil)item.ModItem).SetData(new SigilData(carried, RiteForm.Domain, true));
				starter.QuickSpawnItem(starter.GetSource_Misc("ArcaneRite"), item);
			}
			if (!residual)
				te.Core = default;
		}
	}

	/// <summary>
	/// 通用领域 sigil. Base effect = a 20 s domain at the caster's feet (<see cref="DomainFieldProj"/>). No signature, no counter.
	/// Use rules, codex record and save live in <see cref="SigilItemBase"/>; the tooltip lines are read from this arcanum's own hjson.
	/// </summary>
	public sealed class DomainSigil : SigilItemBase
	{
		/// <summary>What the debugger hands out: a plain sigil with a Life-Air core (only the colour of the field).</summary>
		public static SigilData Plain => new(new CrystalData(AspectRegistry.Life, AspectRegistry.Air, 80, 2), RiteForm.Domain, true);

		public override string LocalizationCategory => "M3ArcanaDomainBasic.Items";

		protected override string ArcanumId => DomainRite.ArcanumId;

		public override void SetStaticDefaults()
		{
			DomainText.Get("Items.DomainSigil.CoreLine", "Core: {0}");
			DomainText.Get("Items.DomainSigil.ResidualLine", "Residual sigil: no counter effect");
		}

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
			// ai[1] and ai[2] carry the core's two aspects (+1; 0 = none) so every client tints the field the same way.
			CrystalData core = Data.Core;
			float a = core.IsEmpty ? 0f : core.AspectA + 1f;
			float b = core.IsEmpty || !core.IsComposite ? 0f : core.AspectB + 1f;
			Projectile.NewProjectile(source, player.Bottom - new Vector2(0f, 4f), Vector2.Zero, type, damage, knockback, player.whoAmI, 0f, a, b);
		}

		public override void ModifyTooltips(List<TooltipLine> tooltips)
		{
			if (Data.Core.IsEmpty)
				return;
			tooltips.Add(new TooltipLine(Mod, "SigilCore", DomainText.Get("Items.DomainSigil.CoreLine", "Core: {0}").Format(Data.Core.AspectText)) { OverrideColor = Data.Core.Color });
			if (Data.Residual)
				tooltips.Add(new TooltipLine(Mod, "SigilResidual", DomainText.Get("Items.DomainSigil.ResidualLine", "Residual sigil: no counter effect").Value) { OverrideColor = Color.Gray });
		}
	}
}
