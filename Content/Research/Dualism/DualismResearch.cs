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

		// ---- M3 T2-D (round3-plan 2.4): the other two dualism notes, 光之律 and 影之腐 ----
		// Chain: 晨昏二分 (T1) -> 光之律 -> 影之腐. No world gate of their own: the first note already waits for any mechanical boss.
		/// <summary>Light note: Fire / Order / Air anchors (Light = Fire + Order).</summary>
		public const string NoteLightLaw = "A.M3d.Note.LightLaw";
		/// <summary>Shadow note: Life / Void / Air anchors (Decay = Life + Void; Void touches Air).</summary>
		public const string NoteShadowDecay = "A.M3d.Note.ShadowDecay";
		/// <summary>圣辉兰 and 晨星花: where they grow and the cross (codex page and hint).</summary>
		public const string HerbLight = "B.M3h.Light";
		/// <summary>赤脉藤: where it grows and its cross.</summary>
		public const string HerbRedvein = "B.M3h.Redvein";
		/// <summary>秘药 recipe (needs both notes, so it hangs on the second).</summary>
		public const string Elixir = "B.M3h.Elixir";
		/// <summary>The two geo-fuse rites of T2-E (Light crystal on hallowed ground, Spirit crystal in the dungeon): T2-E / the integrator gate them on these two.</summary>
		public const string GeoFuseLight = "A.M3d.GeoFuseLight";
		public const string GeoFuseSpirit = "A.M3d.GeoFuseSpirit";

		public static readonly string[] LightShadow = { NoteLightLaw, NoteShadowDecay, HerbLight, HerbRedvein, Elixir, GeoFuseLight, GeoFuseSpirit };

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

			// Registered here (after the first note, in the same method) so the "requires" check finds it whatever the ModSystem load order.
			// Boards checked offline (a BFS over the real link rule, Related = same aspect or direct tree parent): each solves with 7 placed hexes.
			ResearchIds.RegisterM2(LightShadow);
			ResearchData.RegisterNote(new ResearchNote(
				NoteLightLaw, "LightLaw",
				new[] { (AspectRegistry.Fire, 4), (AspectRegistry.Order, 3), (AspectRegistry.Air, 2) },
				new string[0],
				new[] { NoteDawnDusk },
				new[] { (C(-3, 1), AspectRegistry.Fire), (C(3, -2), AspectRegistry.Order), (C(0, 3), AspectRegistry.Air) },
				new[] { C(0, 0), C(1, 0), C(-1, 1) }));
			ResearchData.RegisterNote(new ResearchNote(
				NoteShadowDecay, "ShadowDecay",
				new[] { (AspectRegistry.Life, 4), (AspectRegistry.Void, 4), (AspectRegistry.Earth, 2) },
				new string[0],
				new[] { NoteLightLaw },
				new[] { (C(-3, 0), AspectRegistry.Life), (C(3, 0), AspectRegistry.Void), (C(0, 3), AspectRegistry.Air) },
				new[] { C(0, -1), C(0, 0), C(1, -1) }));
			ResearchData.RegisterUnlock(NoteLightLaw, HerbLight, GeoFuseLight);
			ResearchData.RegisterUnlock(NoteShadowDecay, HerbRedvein, Elixir, GeoFuseSpirit);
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

			// M3 T2-D: names of the two notes and what they open.
			Mod.GetLocalization("Research.Notes.LightLaw.Name", () => "Law of Light");
			Mod.GetLocalization("Research.Notes.LightLaw.Body", () => "Light is fire that keeps to a rule. Hold the flame to order and the dawn flower opens.");
			Mod.GetLocalization("Research.Notes.ShadowDecay.Name", () => "Shadow of Decay");
			Mod.GetLocalization("Research.Notes.ShadowDecay.Body", () => "Rot is life with a hollow in it. Follow it down to the earth and the air above, and the dark has a door.");
			Mod.GetLocalization("Research.Names." + NoteLightLaw.Replace('.', '_'), () => "Note: Law of Light");
			Mod.GetLocalization("Research.Names." + NoteShadowDecay.Replace('.', '_'), () => "Note: Shadow of Decay");
			Mod.GetLocalization("Research.Names." + HerbLight.Replace('.', '_'), () => "Haloorchid and Dawnstar");
			Mod.GetLocalization("Research.Names." + HerbRedvein.Replace('.', '_'), () => "Redvein");
			Mod.GetLocalization("Research.Names." + Elixir.Replace('.', '_'), () => "Arcane Elixir");
			Mod.GetLocalization("Research.Names." + GeoFuseLight.Replace('.', '_'), () => "Geo-fusion: Light");
			Mod.GetLocalization("Research.Names." + GeoFuseSpirit.Replace('.', '_'), () => "Geo-fusion: Spirit");
		}
	}
}
