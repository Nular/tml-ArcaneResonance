using ArcaneResonance.Content.Ritual;
using ArcaneResonance.Content.Ritual.Arcana.BasicSummon;
using ArcaneResonance.Content.Ritual.Arcana.Shared;

namespace ArcaneResonance.Content.Codex
{
	public static partial class CodexData
	{
		private static void M4ArcanaBasicSummon()
		{
			E("arcana.gather", "arcana").TextPrefix("M4ArcanaBasicSummon")
				.Locked(Any(R(SummonRite.ArcanumId), Owned<GenericSummonSigil>(), Owned<SummonBellItem>()))
				.Item<GenericSummonSigil>().Item<SummonBellItem>().Tile<SummonBellTile>().Diagram(RiteKind.SummonBasic)
				.See("arcana.basics", "arcana.burst", "world.tuning_tower", "rite.pedestal", "arcana.pillar");
			CodexIndex.RegisterAlias("arcana.gather", "拾遗铃", "拾遗铃秘印", "唤引铃座");
			CodexRegistry.Get("arcana.pillar")?.See("arcana.gather");
		}
	}
}
