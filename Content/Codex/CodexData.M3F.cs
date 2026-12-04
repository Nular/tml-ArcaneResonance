using ArcaneResonance.Content.Inlay.Runes;
using ArcaneResonance.Content.Mana;
using Terraria;

namespace ArcaneResonance.Content.Codex
{
	public static partial class CodexData
	{
		/// <summary>
		/// M3 group F (T2-F inlay effects and rune shards). Text: Localization/*_Mods.ArcaneResonance.Codex.M3F.hjson (TextPrefix "M3F").
		/// New pages and the page whose <c>See</c> leads to each (round3-plan 4.2, three-state codex):
		///   inlay.effects  led by alchemy.inlay (M2 page, the link is added below) and alchemy.crystal_use;
		///   inlay.unique   led by inlay.effects;
		///   inlay.runes    led by inlay.effects and inlay.unique.
		/// The two <c>See</c> additions on older pages are made here with <see cref="CodexEntry.See"/> (this runs after Alchemy() in <see cref="Register"/>);
		/// the integrator may move them into CodexData.Craft.cs.
		/// </summary>
		private static void M3F()
		{
			E("inlay.effects", "alchemy").TextPrefix("M3F")
				.Locked(R(B2ResearchIds.Inlay))
				.See("inlay.unique", "inlay.runes", "alchemy.inlay", "alchemy.crystal_aspects", "aspects.zones");
			E("inlay.unique", "alchemy").TextPrefix("M3F")
				.Locked(All(R(B2ResearchIds.Inlay), CodexCond.World(() => Main.hardMode)))
				.See("inlay.effects", "inlay.runes", "aspects.tree", "alchemy.crystal_use");
			E("inlay.runes", "alchemy").TextPrefix("M3F")
				.Locked(Any(Owned<RuneCrystalTear>(), Owned<RuneTwinEye>(), Owned<RuneRust>(), Owned<RuneTenon>(), Owned<RuneThorn>(), Owned<RuneBrick>()))
				.Item<RuneCrystalTear>().Item<RuneTwinEye>().Item<RuneRust>().Item<RuneTenon>().Item<RuneThorn>().Item<RuneBrick>()
				.See("inlay.effects", "inlay.unique", "alchemy.inlay", "alchemy.runecast"); // runecast: T2-E's casting rite (T3)

			// Leads in from the older pages.
			CodexRegistry.Get("alchemy.inlay")?.See("inlay.effects");
			CodexRegistry.Get("alchemy.crystal_use")?.See("inlay.effects");
		}
	}
}
