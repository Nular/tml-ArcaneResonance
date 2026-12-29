using ArcaneResonance.Content.Ritual;
using ArcaneResonance.Content.Ritual.Arcana.DomainBasic;

namespace ArcaneResonance.Content.Codex
{
	public static partial class CodexData
	{
		private static void M3ArcanaDomainBasic()
		{
			E("arcana.domain", "arcana").TextPrefix("M3ArcanaDomainBasic")
				.Locked(Any(R(DomainRite.ArcanumId), Owned<DomainSigil>()))
				.Item<DomainSigil>().Diagram(RiteKind.DomainBasic)
				.See("arcana.basics", "herbs.mossbell", "herbs.hybrid", "research.n_mountain", "rite.pedestal");
			CodexIndex.RegisterAlias("arcana.domain", "苔庭", "苔庭秘印");
			CodexRegistry.Get("research.n_mountain")?.See("arcana.domain");
			CodexRegistry.Get("arcana.slime")?.See("arcana.domain");
		}
	}
}
