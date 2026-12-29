using ArcaneResonance.Content.Mana;
using ArcaneResonance.Content.Potions2;
using ArcaneResonance.Content.Research;
using ArcaneResonance.Content.Research.Dualism;

namespace ArcaneResonance.Content.Codex
{
	public static partial class CodexData
	{
		/// <summary>
		/// M3 group D (T2-D herbs and dualism), text in Localization/*_Mods.ArcaneResonance.Codex.M3D.hjson (TextPrefix "M3D").
		/// New pages and the page whose See leads out to each (round3-plan 4.2, three states):
		///   herbs.light            led out of herbs.biome (older page) and research.n_lightlaw;
		///   herbs.redvein          led out of herbs.biome, herbs.light and research.n_shadowdecay;
		///   research.n_lightlaw    led out of research.notes (older page) and herbs.light;
		///   research.n_shadowdecay led out of research.notes, research.n_lightlaw and herbs.redvein;
		///   alchemy.m3_draughts    led out of alchemy.potions (older page) and herbs.light;
		///   alchemy.elixir         led out of alchemy.m3_draughts, aspects.zones (older page) and research.n_shadowdecay.
		/// The See links of the older pages are added here with CodexEntry.See, because CodexData.Craft / Research are shared files (this runs after them in
		/// <see cref="Register"/>); the integrator may move them. research.n_dawndusk (T1, registered after this method runs) cannot be reached from here:
		/// it needs .See("research.n_lightlaw") added by the integrator (see docs/dev/m3/t2-d.md).
		/// </summary>
		private static void M3D()
		{
			E("herbs.light", "herbs").TextPrefix("M3D")
				.Locked(Any(R(DualismResearch.HerbLight), FoundCrop("Dawnstar")))
				.Item(ItemNamed("Haloorchid")).Item(ItemNamed("HaloorchidSeeds")).Item(ItemNamed("Dawnstar")).Item(ItemNamed("DawnstarSeeds"))
				.Tile(TileNamed("HaloorchidTile")).Tile(TileNamed("DawnstarTile"))
				.See("herbs.biome", "herbs.redvein", "research.n_lightlaw", "alchemy.m3_draughts", "potions.celestial");
			E("herbs.redvein", "herbs").TextPrefix("M3D")
				.Locked(Any(R(DualismResearch.HerbRedvein), FoundCrop("Redvein")))
				.Item(ItemNamed("Redvein")).Item(ItemNamed("RedveinSeeds")).Tile(TileNamed("RedveinTile"))
				.See("herbs.biome", "herbs.withering", "research.n_shadowdecay", "alchemy.elixir");
			E("research.n_lightlaw", "research").TextPrefix("M3D")
				.Locked(All(Owned<ResearchTableItem>(), CodexCond.World(DualismResearch.MechBossDown)))
				.See("herbs.light", "research.n_shadowdecay", "research.notes");
			E("research.n_shadowdecay", "research").TextPrefix("M3D")
				.Locked(All(Owned<ResearchTableItem>(), R(DualismResearch.NoteLightLaw)))
				.See("herbs.redvein", "alchemy.elixir", "research.n_lightlaw");
			E("alchemy.m3_draughts", "alchemy").TextPrefix("M3D")
				.Locked(R(B2ResearchIds.Potions))
				.Item<RustTonic>().Item<MistDraught>().Item<GuardDraught>().Item<BoneDraught>()
				.See("alchemy.potions", "herbs.light", "arcana.destroyer", "arcana.pirate", "arcana.oldones", "arcana.plantera", "alchemy.elixir");
			E("alchemy.elixir", "alchemy").TextPrefix("M3D")
				.Locked(R(DualismResearch.Elixir))
				.Item<ArcaneElixir>()
				.See("alchemy.m3_draughts", "aspects.zones", "herbs.light", "herbs.redvein");

			// Leads in from the older pages.
			CodexRegistry.Get("herbs.biome")?.See("herbs.light", "herbs.redvein");
			CodexRegistry.Get("research.notes")?.See("research.n_lightlaw");
			CodexRegistry.Get("alchemy.potions")?.See("alchemy.m3_draughts");
			CodexRegistry.Get("aspects.zones")?.See("alchemy.elixir");
		}
	}
}
