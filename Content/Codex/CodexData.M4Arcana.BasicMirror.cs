using ArcaneResonance.Content.Ritual;
using ArcaneResonance.Content.Ritual.Arcana.BasicMirror;

namespace ArcaneResonance.Content.Codex
{
	public static partial class CodexData
	{
		private static void M4ArcanaBasicMirror()
		{
			E("arcana.curtain", "arcana").TextPrefix("M4ArcanaBasicMirror")
				.Locked(Any(R(MirrorRite.ArcanumId), Owned<GenericMirrorSigil>()))
				.Item<GenericMirrorSigil>().Diagram(RiteKind.MirrorBasic)
				.See("arcana.basics", "research.n_mirror", "arcana.eye", "rite.pedestal");
			CodexIndex.RegisterAlias("arcana.curtain", "折光镜幕", "折光镜幕秘印");
			CodexRegistry.Get("research.n_mirror")?.See("arcana.curtain");
			CodexRegistry.Get("arcana.eye")?.See("arcana.curtain");
		}
	}
}
