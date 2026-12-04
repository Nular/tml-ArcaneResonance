using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Research;
using Terraria;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Research.Dualism
{
	/// <summary>
	/// M3 round 3 T1 (round3-plan 2.3 steps 1 and 8): the first note of the dualism line, "晨昏二分" (生 / 虚 / 律 on a fixed board).
	/// Everything registers from OnModLoad through the T0 registration ports, so no shared research file is edited:
	///   ids          prefixes A.M3d. (notes), B.M3h. (herbs), B.M3x. (crystals), C.M3r. (arcana), reserved in T0 0-6;
	///   note         <see cref="ResearchData.RegisterNote"/>; shows from the world gate "any mechanical boss down" (the same gate
	///                vanilla puts on Plantera's bulb: WorldGen.UpdateWorld, <c>Main.hardMode &amp;&amp; NPC.downedMechBossAny</c>);
	///   unlocks      <see cref="ResearchData.RegisterUnlock"/>: the cross rule for the withering herb, the life-void crystal hint, the arcanum.
	/// Board: anchors 生 (-3,0), 虚 (3,0), 律 (0,3). 生 and 虚 are both children of 土, so a row of 土 links them; 律 is a child of 风,
	/// which is also a parent of 虚, so two 风 close the third anchor (5 土 + 2 风, checked by hand against AspectTree).
	/// "光" of the plan's wording is a composite and anchors must be base aspects; 律 is the order half of 光 (火 + 律).
	/// Texts: the English defaults below are registered in <see cref="SetStaticDefaults"/> under the same keys ResearchText reads
	/// (Research.Notes.DawnDusk.*), so the table shows them until the integrator copies the Chinese from the group hjson.
	/// </summary>
	public sealed class DualismResearch : ModSystem
	{
		/// <summary>The note itself.</summary>
		public const string NoteDawnDusk = "A.M3d.Note.DawnDusk";
		/// <summary>How to cross a withering herb (the herb page and the cross hint).</summary>
		public const string HerbWitherbloom = "B.M3h.Witherbloom";
		/// <summary>The life-void crystal: where it grows.</summary>
		public const string CrystalWither = "B.M3x.WitherCrystal";
		/// <summary>The 枯荣轮转 arcanum (also asked by the rite recipe).</summary>
		public const string ArcanumWithering = "C.M3r.ArcanumWithering";

		public static readonly string[] All = { NoteDawnDusk, HerbWitherbloom, CrystalWither, ArcanumWithering };

		private static int C(int q, int r) => HexBoard.Index(q, r);

		/// <summary>Mechanical bosses are down (any one): what makes Plantera's bulb grow in vanilla.</summary>
		public static bool MechBossDown() => Main.hardMode && NPC.downedMechBossAny;

		public override void OnModLoad()
		{
			ResearchIds.RegisterM2(All);
			ResearchData.RegisterNote(new ResearchNote(
				NoteDawnDusk, "DawnDusk",
				new[] { (AspectRegistry.Life, 3), (AspectRegistry.Void, 3), (AspectRegistry.Order, 2) },
				new string[0],
				new string[0],
				new[] { (C(-3, 0), AspectRegistry.Life), (C(3, 0), AspectRegistry.Void), (C(0, 3), AspectRegistry.Order) },
				new[] { C(0, -1), C(0, 1) },
				MechBossDown,
				"Notes.DawnDusk.Gate"));
			ResearchData.RegisterUnlock(NoteDawnDusk, HerbWitherbloom, CrystalWither, ArcanumWithering);
		}

		public override void SetStaticDefaults()
		{
			// ResearchText.Get reads Research.{key}; registering the same key first fixes the English default (the zh text is the integrator's).
			Mod.GetLocalization("Research.Notes.DawnDusk.Name", () => "Dawn and Dusk");
			Mod.GetLocalization("Research.Notes.DawnDusk.Body", () => "A flower that blooms and a flower that rots are one flower. Set life against the void, and let order turn the wheel.");
			Mod.GetLocalization("Research.Notes.DawnDusk.Gate", () => "defeat any mechanical boss");
			Mod.GetLocalization("Research.Names." + NoteDawnDusk.Replace('.', '_'), () => "Dawn and Dusk");
			Mod.GetLocalization("Research.Names." + HerbWitherbloom.Replace('.', '_'), () => "Witherbloom crossing");
			Mod.GetLocalization("Research.Names." + CrystalWither.Replace('.', '_'), () => "Life-Void crystal");
			Mod.GetLocalization("Research.Names." + ArcanumWithering.Replace('.', '_'), () => "Arcanum: Wheel of Wither and Bloom");
		}
	}
}
