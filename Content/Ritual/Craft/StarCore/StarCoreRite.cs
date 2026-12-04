using System;
using System.Numerics;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Data;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Alchemy;
using ArcaneResonance.Content.Research;
using ArcaneResonance.Content.Ritual.Arcana.PillarResonance;
using ArcaneResonance.Content.Ritual.Arcana.Shared;
using ArcaneResonance.Content.Ritual.Arcana.SkySeal;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Craft.StarCore
{
	/// <summary>
	/// The rules of the star core rite (C7, m4-systems 4.3), pure functions of two crystals so the rite, the debugger and the selection matrix read one place.
	/// Both crystals are expanded into base aspects (a composite into its two parents, down to the eight base ones; the base aspects 4-7 never split, and
	/// there is no cap of three, unlike <see cref="Signatures.Match"/>), and the union decides: exactly three base aspects make a star core of those three.
	/// </summary>
	public static class StarCoreRules
	{
		/// <summary>Quality lost on the way (m4-systems 4.3: the mean of both, minus 10, the same as fusing).</summary>
		public const int QualityLoss = 10;

		/// <summary>Base aspects needed: a star core carries exactly this many.</summary>
		public const int Stars = 3;

		/// <summary>The base aspects of one aspect id as a bit mask (bit n = base aspect n); a composite is split into its parents, recursively.</summary>
		public static int Mask(int aspect)
		{
			if (aspect == AspectRegistry.None || aspect < 0 || aspect >= AspectRegistry.Count)
				return 0;
			if (aspect < AspectRegistry.BaseCount)
				return 1 << aspect;
			AspectDef def = AspectRegistry.Get(aspect);
			return def.IsComposite ? Mask(def.ParentA) | Mask(def.ParentB) : 0;
		}

		/// <summary>The base aspects of everything a crystal carries.</summary>
		public static int Mask(in CrystalData d) => d.IsEmpty ? 0 : Mask(d.AspectA) | Mask(d.AspectB) | Mask(d.AspectC);

		public static int Count(int mask) => BitOperations.PopCount((uint)mask);

		/// <summary>Both crystals can be an input: tier 3, no trait, not a star core already (the same test as fusing, <see cref="CrystalCraft.IsPlain3(in CrystalData)"/>).</summary>
		public static bool Usable(in CrystalData a, in CrystalData b) => CrystalCraft.IsPlain3(a) && CrystalCraft.IsPlain3(b);

		/// <summary>"火·土·律" from a mask, in aspect id order.</summary>
		public static string Describe(int mask)
		{
			var names = new System.Collections.Generic.List<string>();
			for (int id = 0; id < AspectRegistry.BaseCount; id++)
				if ((mask & 1 << id) != 0)
					names.Add(AspectRegistry.Get(id).DisplayName.Value);
			return string.Join("·", names);
		}

		/// <summary>The star core two crystals make, or false when the union is not exactly three base aspects (or an input is not usable).</summary>
		public static bool TryMake(in CrystalData a, in CrystalData b, out CrystalData star)
		{
			star = default;
			if (!Usable(a, b))
				return false;
			int mask = Mask(a) | Mask(b);
			if (Count(mask) != Stars)
				return false;
			Span<int> ids = stackalloc int[Stars];
			int n = 0;
			for (int id = 0; id < AspectRegistry.BaseCount; id++)
				if ((mask & 1 << id) != 0)
					ids[n++] = id;
			int quality = Math.Max(0, (a.Quality + b.Quality) / 2 - QualityLoss);
			star = new CrystalData(ids[0], ids[1], quality, CrystalData.MaxGrowTier, CrystalTrait.None, ids[2]);
			return star.IsStarCore;
		}

		/// <summary>Why a pair is refused (the text the preview shows in red), or null when it makes a star core.</summary>
		public static string Refusal(in CrystalData core, in CrystalData work)
		{
			if (!Usable(core, work))
				return StarCoreText.Get("Refusal.NotPlain", "The star rite takes ordinary tier 3 crystals only: no trait, and not a star core.").Value;
			int mask = Mask(core) | Mask(work);
			return Count(mask) == Stars ? null
				: StarCoreText.Get("Refusal.Count", "Star count off: the two crystals together carry {0} aspects ({1}); it needs exactly 3.").Format(Count(mask), Describe(mask));
		}
	}

	/// <summary>Texts of the star core: Mods.ArcaneResonance.M4StarCore.* from Localization/*_Mods.ArcaneResonance.M4StarCore.hjson (F1Text style).</summary>
	public static class StarCoreText
	{
		public static LocalizedText Get(string key, string fallback) =>
			ModContent.GetInstance<ArcaneResonance>().GetLocalization("M4StarCore." + key, () => fallback);
	}

	/// <summary>
	/// 星核仪式 C7 (M4 T1, plan 2.3 step 2, m4-systems 4.3), on the 七曜台 like the other crafting rites:
	///   diagram       七曜台 3 per side, 16 chalk marks;
	///   core / work   a tier 3 crystal A in the core, another tier 3 crystal B as the work item (ordinary ones: no trait, no star core);
	///   rule          the union of their base aspects must be exactly 3 (<see cref="StarCoreRules"/>), else the preview says "星数不合" and the rite will not start;
	///   offerings     5 fragments of the stardust pillar, 5 of the nebula pillar, 1 soul seal; night, in space (not met: no start, no lesser product); 120 s;
	///   gate          the Lunatic Cultist is down; the research is the note 「三星同照」 (B.M4x.Note.StarCore, anchors Order, Void, Chaos);
	///   product       a star core of the three aspects, tier 3, quality = the mean - 10; both crystals are used up.
	/// The note also opens, in one go, what the rest of this slice needs: the summon diagram (the bell), the pillar arcanum and the sky seal arcanum.
	/// The server runs the rite (RiteCoreTE), clients only draw. The core crystal's three slots are saved and sent by CrystalData v3 (M4 T0).
	/// </summary>
	public sealed class StarCoreRite : ModSystem
	{
		/// <summary>The rite's research id (opened by the note).</summary>
		public const string RiteResearch = "B.M4x.StarCore";

		/// <summary>Seconds of the rite.</summary>
		public const int Seconds = 120;

		private static int C(int q, int r) => HexBoard.Index(q, r);

		/// <summary>Space: the tile row of the core is in the sky layer (the same line as Player.ZoneSkyHeight, decompiled tML 1.4.4.9 Terraria.Player line 15402).</summary>
		public static bool InSpace(int tileY) => tileY <= Main.worldSurface * 0.35;

		public override void OnModLoad()
		{
			ResearchIds.RegisterM2(M4Ids.NoteStarCore, RiteResearch);
			ResearchData.RegisterNote(new ResearchNote(
				M4Ids.NoteStarCore, "StarCore",
				new[] { (AspectRegistry.Order, 4), (AspectRegistry.Void, 4), (AspectRegistry.Chaos, 4) },
				new string[0],
				new string[0],
				new[] { (C(-3, 0), AspectRegistry.Order), (C(3, 0), AspectRegistry.Void), (C(0, 3), AspectRegistry.Chaos) },
				new[] { C(0, -1), C(0, 0) },
				() => NPC.downedAncientCultist,
				"Notes.StarCore.Gate"));
			ResearchData.RegisterUnlock(M4Ids.NoteStarCore, RiteResearch, SummonBellResearch.DiagramSummon, PillarResonanceRite.ArcanumId, SkySealRite.ArcanumId);

			RiteRecipes.Register(new RiteRecipe {
				Kind = RiteKind.StarCore,
				Key = "StarCore",
				Research = new[] { RiteResearch },
				Form = RiteForm.Qiyao,
				PedestalTile = ModContent.TileType<QiyaoAltarTile>,
				Part = RitePartKind.QiyaoAltar,
				PedestalItem = ModContent.ItemType<QiyaoAltarItem>,
				MinPerSide = 3,
				MinChalk = 16,
				NeedsCore = true,
				CoreOk = core => CrystalCraft.IsPlain3(core),
				WorkFilter = item => CrystalCraft.IsPlain3(item),
				ResidualAllowed = false,
				Output = RiteOutput.Craft,
				ReturnCore = false,
				Preferred = true, // M4 T3: wins the one cell where fusing is just as ready (both offering sets, night, space, aura 500), whatever OnModLoad order
				Offerings = () => new (int, int)[] { (ItemID.FragmentStardust, 5), (ItemID.FragmentNebula, 5), (ModContent.ItemType<SoulSealCommon>(), 1) },
				Time = () => !Main.dayTime,
				Site = te => InSpace(te.Position.Y),
				DurationTicks = Seconds * 60,
				Aspect = AspectRegistry.Order,
				ExtraBlock = starter => NPC.downedAncientCultist ? RiteBlock.None : RiteBlock.StageLocked,
				Refusal = te => StarCoreRules.Refusal(te.Core, CrystalCraft.Of(te.Work)),
				Produce = (te, p, residual) => {
					if (!StarCoreRules.TryMake(te.Core, CrystalCraft.Of(te.Work), out CrystalData star))
						return new[] { te.Work }; // checked at the start; if the world changed since, give the work crystal back and keep the core
					te.Core = default;
					return new[] { ArcaneCrystal.Make(star) };
				},
			});
		}

		public override void SetStaticDefaults()
		{
			Mod.GetLocalization("Ritual.Recipes.StarCore.Name", () => "Star Core Rite");
			Mod.GetLocalization("Ritual.Recipes.StarCore.Success", () => "Three stars shine on one stone. A star core settles in the dust.");
			Mod.GetLocalization("Research.Notes.StarCore.Name", () => "Three Stars as One");
			Mod.GetLocalization("Research.Notes.StarCore.Body", () => "Two crystals, one altar, and exactly three aspects between them. Two aspects is a pair; four is a crowd.");
			Mod.GetLocalization("Research.Notes.StarCore.Gate", () => "the Lunatic Cultist is defeated");
			Mod.GetLocalization("Research.Names." + M4Ids.NoteStarCore.Replace('.', '_'), () => "Note: Three Stars as One");
			Mod.GetLocalization("Research.Names." + RiteResearch.Replace('.', '_'), () => "Star Core Rite");
		}
	}
}
