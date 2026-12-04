using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Research;
using Terraria;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Ritual.Craft
{
	/// <summary>
	/// The research of the crafting rites (M3 T2-E, registered through the T0 ports, prefix "B.M3x.", round3-plan 0-6):
	///   note "注魔" (Infuse)  from hardmode: unlocks B.M3x.Fuse, the rites 融晶 (C1) and 地利融晶 (C2);
	///   note "淬晶" (Quench)  needs "注魔": unlocks B.M3x.Quench (the rite 淬晶 C3 and the recipes of the six 淬晶剂) and B.M3x.Forge (the rite 铸符 C6).
	/// Both boards have the validated shape of the "Crystals" note (anchors reachable, the middle cells blocked).
	/// The texts are the English defaults below; the Chinese ones go into the main hjson (the research texts are read from Research.* there, see "需集成").
	/// </summary>
	public sealed class CraftResearch : ModSystem
	{
		public const string NoteInfuse = "B.M3x.Note.Infuse";
		public const string NoteQuench = "B.M3x.Note.Quench";
		public const string Fuse = "B.M3x.Fuse";
		public const string Quench = "B.M3x.Quench";
		public const string Forge = "B.M3x.Forge";

		public static readonly string[] All = { NoteInfuse, NoteQuench, Fuse, Quench, Forge };

		private static int C(int q, int r) => HexBoard.Index(q, r);

		public override void OnModLoad()
		{
			ResearchIds.RegisterM2(All);
			ResearchData.RegisterNote(new ResearchNote(
				NoteInfuse, "Infuse",
				new[] { (AspectRegistry.Earth, 3), (AspectRegistry.Air, 3), (AspectRegistry.Order, 2) },
				new string[0],
				new string[0],
				new[] { (C(-3, 0), AspectRegistry.Earth), (C(3, 0), AspectRegistry.Air), (C(0, 3), AspectRegistry.Order) },
				new[] { C(0, -1), C(0, 0) },
				() => Main.hardMode,
				"Notes.Infuse.Gate"));
			ResearchData.RegisterUnlock(NoteInfuse, Fuse);
			ResearchData.RegisterNote(new ResearchNote(
				NoteQuench, "Quench",
				new[] { (AspectRegistry.Fire, 3), (AspectRegistry.Earth, 3), (AspectRegistry.Order, 3) },
				new string[0],
				new[] { NoteInfuse },
				new[] { (C(-3, 0), AspectRegistry.Fire), (C(3, 0), AspectRegistry.Order), (C(0, 3), AspectRegistry.Earth) },
				new[] { C(0, -1), C(0, 0) },
				() => Main.hardMode,
				"Notes.Quench.Gate"));
			ResearchData.RegisterUnlock(NoteQuench, Quench, Forge);
		}

		public override void SetStaticDefaults()
		{
			Mod.GetLocalization("Research.Notes.Infuse.Name", () => "Infusion");
			Mod.GetLocalization("Research.Notes.Infuse.Body", () => "Two crystals meet on the seven-star altar and what they are made of is asked again. Some pairs answer, and some never will.");
			Mod.GetLocalization("Research.Notes.Infuse.Gate", () => "enter hardmode");
			Mod.GetLocalization("Research.Notes.Quench.Name", () => "Quenching");
			Mod.GetLocalization("Research.Notes.Quench.Body", () => "A crystal held in the fire of a catalyst remembers the fire. Press a boss's shard against it and it will sing the boss's line.");
			Mod.GetLocalization("Research.Notes.Quench.Gate", () => "enter hardmode");
			ResName(NoteInfuse, "Note: Infusion");
			ResName(NoteQuench, "Note: Quenching");
			ResName(Fuse, "Crystal fusing");
			ResName(Quench, "Quenching and traits");
			ResName(Forge, "Rune casting");
		}

		private void ResName(string id, string english) => Mod.GetLocalization("Research.Names." + id.Replace('.', '_'), () => english);
	}
}
