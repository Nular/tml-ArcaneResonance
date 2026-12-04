using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Research;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Inlay.Runes
{
	/// <summary>
	/// M3 T3 (round3-plan 2.5, T2-F "需集成"): the research note and the workshop recipes of the six rune shards.
	///   note     "符文铸造" (B.M3i.Note.Runes), from hardmode; same validated board shape as the "Crystals" note;
	///   unlock   B.M3i.Runes (RegisterUnlock): the recipes below ask for it;
	///   recipes  at the mythril / orichalcum anvil, one soul or boss material each. shortcut: stand-ins until T2-E's casting rite (C6)
	///            turns boss shards into runes (design 5.6.7); then these recipes should go, or ask for the shard.
	/// </summary>
	public sealed class RuneResearch : ModSystem
	{
		public const string NoteRunes = "B.M3i.Note.Runes";
		public const string Recipes = "B.M3i.Runes";

		private static int C(int q, int r) => HexBoard.Index(q, r);

		public override void OnModLoad()
		{
			ResearchIds.RegisterM2(NoteRunes, Recipes);
			ResearchData.RegisterNote(new ResearchNote(
				NoteRunes, "Runes",
				new[] { (AspectRegistry.Earth, 2), (AspectRegistry.Order, 2) },
				new string[0],
				new string[0],
				new[] { (C(-3, 0), AspectRegistry.Earth), (C(3, 0), AspectRegistry.Order), (C(0, 3), AspectRegistry.Fire) },
				new[] { C(0, -1), C(0, 0) },
				() => Main.hardMode,
				"Notes.Runes.Gate"));
			ResearchData.RegisterUnlock(NoteRunes, Recipes);
		}

		public override void SetStaticDefaults()
		{
			Mod.GetLocalization("Research.Notes.Runes.Name", () => "Rune Casting");
			Mod.GetLocalization("Research.Notes.Runes.Body", () => "A shard remembers its owner. Press a soul into it and it will sing the owner's one line.");
			Mod.GetLocalization("Research.Notes.Runes.Gate", () => "enter hardmode");
			Mod.GetLocalization("Research.Names." + NoteRunes.Replace('.', '_'), () => "Note: Rune Casting");
			Mod.GetLocalization("Research.Names." + Recipes.Replace('.', '_'), () => "Rune shards");
		}

		public override void AddRecipes()
		{
			Add<RuneCrystalTear>((ItemID.CrystalShard, 10), (ItemID.PinkGel, 10));
			Add<RuneTwinEye>((ItemID.SoulofSight, 8), (ItemID.Lens, 4));
			Add<RuneRust>((ItemID.SoulofMight, 8), (ItemID.Wire, 20));
			Add<RuneTenon>((ItemID.SoulofFright, 8), (ItemID.Cog, 6));
			Add<RuneThorn>((ItemID.ChlorophyteBar, 12), (ItemID.JungleSpores, 10));
			Add<RuneBrick>((ItemID.LihzahrdBrick, 30), (ItemID.ChlorophyteBar, 5));
		}

		private static void Add<T>(params (int item, int stack)[] ingredients) where T : ModItem
		{
			Recipe recipe = Recipe.Create(ModContent.ItemType<T>());
			foreach ((int item, int stack) in ingredients)
				recipe.AddIngredient(item, stack);
			recipe.AddTile(TileID.MythrilAnvil) // a world has mythril or orichalcum; both use this tile id
				.AddCondition(ResearchConditions.Unlocked(Recipes))
				.Register();
		}
	}
}
