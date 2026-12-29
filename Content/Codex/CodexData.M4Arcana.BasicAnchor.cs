using ArcaneResonance.Content.Ritual;
using ArcaneResonance.Content.Ritual.Arcana.BasicAnchor;

namespace ArcaneResonance.Content.Codex
{
	public static partial class CodexData
	{
		private static void M4ArcanaBasicAnchor()
		{
			E("arcana.anchor", "arcana").TextPrefix("M4ArcanaBasicAnchor")
				.Locked(Any(R(AnchorRite.ArcanumId), Owned<GenericAnchorSigil>()))
				.Item<GenericAnchorSigil>().Diagram(RiteKind.AnchorBasic)
				.See("arcana.basics", "research.n_anchor", "arcana.domain", "rite.pedestal");
			CodexIndex.RegisterAlias("arcana.anchor", "稳足锚", "稳足锚秘印");
			CodexRegistry.Get("research.n_anchor")?.See("arcana.anchor");
		}
	}
}
