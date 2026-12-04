using System;
using System.Collections.Generic;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Research;
using ArcaneResonance.Content.Ritual.Arcana.Shared;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Arcana.GenericArcana
{
	/// <summary>Texts of a generic arcanum: Mods.ArcaneResonance.&lt;group&gt;.* from Localization/*_Mods.ArcaneResonance.&lt;group&gt;.hjson (F1Text style).</summary>
	public static class GenericText
	{
		public static LocalizedText Get(string group, string key, string fallback) =>
			ModContent.GetInstance<ArcaneResonance>().GetLocalization(group + "." + key, () => fallback);
	}

	/// <summary>
	/// The core of a generic sigil only tints its effect. The two aspects travel with the projectile (ai[1] and ai[2] = aspect + 1, 0 = none), so every client colours it
	/// the same way (the same convention as the universal domain's field).
	/// </summary>
	public static class GenericTint
	{
		public static void Pack(CrystalData core, out float a, out float b)
		{
			a = core.IsEmpty ? 0f : core.AspectA + 1f;
			b = core.IsEmpty || !core.IsComposite ? 0f : core.AspectB + 1f;
		}

		private static Color Of(float stored, Color fallback)
		{
			int id = (int)stored - 1;
			return id >= 0 && id < AspectRegistry.Count ? AspectRegistry.Get(id).Color : fallback;
		}

		/// <summary>First colour: the core's first aspect, or the order gold without a core.</summary>
		public static Color A(Projectile p) => Of(p.ai[1], AspectRegistry.Get(AspectRegistry.Order).Color);

		/// <summary>Second colour: the core's second aspect, or the first lightened.</summary>
		public static Color B(Projectile p) => Of(p.ai[2], Color.Lerp(A(p), Color.White, 0.5f));
	}

	/// <summary>
	/// Shared parts of the four generic arcana (chosen-design 5.5, m4-systems 10.2; M4 T5-b / T5-c): block, mirror, anchor, summon. Each has no signature (so no counter on any boss),
	/// is the catch-all of its pedestal (<see cref="RiteRecipe.Fallback"/>, registered in PostSetupContent so it is last whatever the load order, and its core must pass
	/// <see cref="GenericCore.GenericCoreOk"/>) and makes a sigil that is always residual: the core is only the colour of the effect, and the base effect hits a boss for at most 6%.
	/// </summary>
	public static class GenericRite
	{
		/// <summary>The iron bar of this world (lead in a lead world), as the other iron offerings do.</summary>
		public static int IronBar => WorldGen.SavedOreTiers.Iron == TileID.Lead ? ItemID.LeadBar : ItemID.IronBar;

		/// <summary>One recipe of a generic arcanum. The caller registers it from PostSetupContent.</summary>
		public static RiteRecipe Recipe(RiteKind kind, string key, string diagram, string arcanum, RiteForm form, RitePartKind part, Func<int> tile, Func<int> pedestalItem,
			int minPerSide, int minChalk, Func<(int, int)[]> offerings, int aspect, Action<RiteCoreTE, Player, bool> complete) =>
			new() {
				Kind = kind,
				Key = key,
				Research = new[] { diagram, arcanum },
				Form = form,
				PedestalTile = tile,
				Part = part,
				PedestalItem = pedestalItem,
				MinPerSide = minPerSide,
				MinChalk = minChalk,
				NeedsCore = true,
				CoreOk = core => GenericCore.GenericCoreOk(core, form, part),
				ResidualAllowed = true,
				Output = RiteOutput.Sigil,
				Offerings = offerings,
				Time = () => true,
				Site = _ => true,
				DurationTicks = 30 * 60,
				Aspect = aspect,
				Complete = complete,
				Fallback = true,
			};

		/// <summary>
		/// Server / single player: gives the sigil. A core that passed is used up (it tints the effect); a refused one stays in the rite core, so no crystal is lost to a sigil that
		/// would not have used it. The sigil is always marked residual, so <see cref="SigilSystem.TryApplyCounter"/> never matches it.
		/// </summary>
		public static void Give<T>(RiteCoreTE te, Player starter, bool residual, RiteForm form) where T : GenericSigilBase
		{
			CrystalData carried = residual ? default : te.Core;
			if (starter != null && starter.active) {
				var item = new Item(ModContent.ItemType<T>());
				((T)item.ModItem).SetData(new SigilData(carried, form, true));
				starter.QuickSpawnItem(starter.GetSource_Misc("ArcaneRite"), item);
				if (!residual)
					te.Core = default;
			}
		}

		/// <summary>Registers what every generic arcanum needs by id: the arcanum's research id (opened by the note 「五形之余」) and its name.</summary>
		public static void RegisterResearch(Mod mod, string arcanumId, string enName)
		{
			ResearchIds.RegisterM2(arcanumId);
			mod.GetLocalization("Research.Names." + arcanumId.Replace('.', '_'), () => "Arcanum: " + enName);
		}
	}

	/// <summary>
	/// The base of the four generic sigils: always residual, the core is only a tint. Use rules, codex record and save live in <see cref="SigilItemBase"/>; the tooltip
	/// lines are read from the arcanum's own hjson group (Items.CoreLine, Items.ResidualLine).
	/// </summary>
	public abstract class GenericSigilBase : SigilItemBase
	{
		/// <summary>Localization group of the arcanum, for example M4ArcanaBasicBind.</summary>
		protected abstract string Group { get; }

		public override string LocalizationCategory => Group + ".Items";

		public override void SetStaticDefaults()
		{
			GenericText.Get(Group, "Items.CoreLine", "Core: {0}");
			GenericText.Get(Group, "Items.ResidualLine", "Residual sigil: no counter effect");
		}

		public override void ModifyTooltips(List<TooltipLine> tooltips)
		{
			if (Data.Core.IsEmpty)
				return;
			tooltips.Add(new TooltipLine(Mod, "SigilCore", GenericText.Get(Group, "Items.CoreLine", "Core: {0}").Format(Data.Core.AspectText)) { OverrideColor = Data.Core.Color });
			if (Data.Residual)
				tooltips.Add(new TooltipLine(Mod, "SigilResidual", GenericText.Get(Group, "Items.ResidualLine", "Residual sigil: no counter effect").Value) { OverrideColor = Color.Gray });
		}
	}

	/// <summary>
	/// 研究笔记「五形之余」 (m4-systems 10.2, plan 4.2 `arcana.basics`): opens the four generic arcana in one go (each arcanum adds its own id to the unlock list from its own
	/// ModSystem, so the note works whichever of them is built). After the Lunatic Cultist; the diagrams of the forms come from their own notes, as for every other arcanum of the form.
	/// The note's name, body and gate text are Research.Notes.Basics.* in the main hjson (the integrator's).
	/// </summary>
	public sealed class BasicsNote : ModSystem
	{
		public const string NoteId = "C.M4r.Basics";

		private static int C(int q, int r) => HexBoard.Index(q, r);

		public override void OnModLoad()
		{
			ResearchIds.RegisterM2(NoteId);
			// The same corner-anchor board as the notes already proven reachable (the star core note), aspects of the five forms: order, earth, chaos.
			ResearchData.RegisterNote(new ResearchNote(
				NoteId, "Basics",
				new[] { (AspectRegistry.Order, 3), (AspectRegistry.Earth, 3) },
				new string[0],
				new string[0],
				new[] { (C(-3, 0), AspectRegistry.Earth), (C(3, 0), AspectRegistry.Order), (C(0, 3), AspectRegistry.Chaos) },
				new[] { C(0, -1), C(0, 0) },
				() => NPC.downedAncientCultist,
				"Notes.Basics.Gate"));
		}

		public override void SetStaticDefaults()
		{
			Mod.GetLocalization("Research.Notes.Basics.Name", () => "What the Five Forms Leave");
			Mod.GetLocalization("Research.Notes.Basics.Body", () => "Every form has a plain version that asks for no boss's name: it only does what its shape does. Set the diagram, keep the core that nobody else wants.");
			Mod.GetLocalization("Research.Notes.Basics.Gate", () => "the Lunatic Cultist is defeated");
			Mod.GetLocalization("Research.Names." + NoteId.Replace('.', '_'), () => "Note: What the Five Forms Leave");
		}
	}
}
