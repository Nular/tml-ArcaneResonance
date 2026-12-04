using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Research;
using Terraria;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Alchemy.Cauldron
{
	/// <summary>
	/// The research of the philosopher's cauldron (m4-systems 6.2, plan 2.4 T2-C). Ids (prefix B.M4p., reserved in T0):
	///   <see cref="NoteCauldron"/>  the note 「大业」 (anchors 火, 虚, 律; appears after the Lunatic Cultist). Opens the cauldron recipe, 点金 and the celestial draught.
	///   <see cref="Transmute"/>     点金 (checked on the client before a bar is paid).
	///   <see cref="M4Ids.RecipeCelestial"/>  天穹药剂; opened by 「大业」.
	///   <see cref="M4Ids.RecipeClarity"/>    清明剂; opened by the forbidden note 禁·一 (<see cref="M4Ids.NoteVeil"/>), which group T2-B registers.
	/// The clarity unlock is added in PostSetupContent, after every group's OnModLoad, because <see cref="ResearchData.RegisterUnlock"/> throws on a note
	/// nobody has registered yet and ModSystem load order is not defined. On a branch without T2-B the note does not exist and the unlock is skipped (the debugger
	/// action unlocks the recipe by hand there).
	/// Board of 「大业」: anchors 火 (-3,0), 虚 (3,0), 律 (0,3). 火 and 律 are linked by tree parenthood, 律 and 虚 both touch 风, so a chain of 风 closes the three:
	/// 律 at (-2,0), 风 at (-1,0) (0,0) (1,0) (2,0) (0,1) (0,2) = 7 placed hexes (checked by hand against <see cref="HexBoard.Related"/>: 律 has parents 火+风, 虚 has parents 土+风).
	/// "光、灵、律" of the design are composites and anchors are base aspects here, as in M3's dualism notes: 火 and 律 make 光, 虚 is the hollow of 灵.
	/// The Chinese text of the note (Research.Notes.Cauldron.*, Research.Names.*) belongs to the main hjson; the English defaults are registered below
	/// and the Chinese lines are in docs/dev/m4/t2-c.md ("待集成").
	/// </summary>
	public sealed class CauldronResearch : ModSystem
	{
		public const string NoteCauldron = "B.M4p.Cauldron";
		public const string Transmute = "B.M4p.Transmute";

		public static readonly string[] All = { NoteCauldron, Transmute, M4Ids.RecipeCelestial, M4Ids.RecipeClarity };

		private static int C(int q, int r) => HexBoard.Index(q, r);

		public override void OnModLoad()
		{
			ResearchIds.RegisterM2(All);
			ResearchData.RegisterNote(new ResearchNote(
				NoteCauldron, "Cauldron",
				new[] { (AspectRegistry.Fire, 4), (AspectRegistry.Void, 4), (AspectRegistry.Order, 4) },
				new string[0],
				new string[0],
				new[] { (C(-3, 0), AspectRegistry.Fire), (C(3, 0), AspectRegistry.Void), (C(0, 3), AspectRegistry.Order) },
				new[] { C(1, -1), C(-1, 1) },
				() => NPC.downedAncientCultist,
				"Notes.Cauldron.Gate"));
			ResearchData.RegisterUnlock(NoteCauldron, Transmute, M4Ids.RecipeCelestial);
		}

		public override void PostSetupContent()
		{
			if (ResearchData.NoteIndex(M4Ids.NoteVeil) >= 0)
				ResearchData.RegisterUnlock(M4Ids.NoteVeil, M4Ids.RecipeClarity);
		}

		public override void SetStaticDefaults()
		{
			Mod.GetLocalization("Research.Notes.Cauldron.Name", () => "The Great Work");
			Mod.GetLocalization("Research.Notes.Cauldron.Body", () => "Light and spirit, held by order in one vessel. What the old books promised of lead, the fifth pot can try.");
			Mod.GetLocalization("Research.Notes.Cauldron.Gate", () => "the Lunatic Cultist is defeated");
			Mod.GetLocalization("Research.Names." + NoteCauldron.Replace('.', '_'), () => "Note: The Great Work");
			Mod.GetLocalization("Research.Names." + Transmute.Replace('.', '_'), () => "Transmutation of metals");
			Mod.GetLocalization("Research.Names." + M4Ids.RecipeCelestial.Replace('.', '_'), () => "Celestial Draught");
			Mod.GetLocalization("Research.Names." + M4Ids.RecipeClarity.Replace('.', '_'), () => "Clarity Potion");
		}
	}
}
