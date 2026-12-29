using ArcaneResonance.Content.Ritual;
using ArcaneResonance.Content.Ritual.Arcana.BasicBind;
using ArcaneResonance.Content.Ritual.Arcana.BasicAnchor;
using ArcaneResonance.Content.Ritual.Arcana.BasicMirror;
using ArcaneResonance.Content.Ritual.Arcana.BasicSummon;
using ArcaneResonance.Content.Ritual.Arcana.DomainBasic;
using ArcaneResonance.Content.Ritual.Arcana.Burst;
using ArcaneResonance.Content.Ritual.Arcana.GenericArcana;

namespace ArcaneResonance.Content.Codex
{
	public static partial class CodexData
	{
		private static void M4ArcanaBasicBind()
		{
			E("arcana.basics", "arcana").TextPrefix("M4ArcanaBasicBind")
				.Locked(Any(R(BasicsNote.NoteId), R(BindRite.ArcanumId), R(MirrorRite.ArcanumId), R(AnchorRite.ArcanumId),
					R(SummonRite.ArcanumId), R(DomainRite.ArcanumId), R(BurstResearchIds.ArcanumBurst), Owned<GenericBlockSigil>(),
					Owned<GenericMirrorSigil>(), Owned<GenericAnchorSigil>(), Owned<GenericSummonSigil>(), Owned<DomainSigil>(), Owned<BurstSigil>()))
				.IconItem(Terraria.ModLoader.ModContent.ItemType<GenericBlockSigil>)
				.See("arcana.curtain", "arcana.domain", "arcana.burst", "arcana.snare", "arcana.anchor", "arcana.gather", "research.table", "rite.flow");
			CodexIndex.RegisterAlias("arcana.basics", "制印入门", "日常秘印");
			CodexRegistry.Get("arcana.overview")?.See("arcana.basics");
			CodexRegistry.Get("arcana.burst")?.See("arcana.basics", "arcana.snare");
			CodexRegistry.Get("research.table")?.See("arcana.basics");

			E("arcana.snare", "arcana").TextPrefix("M4ArcanaBasicBind")
				.Locked(Any(R(BindRite.ArcanumId), Owned<GenericBlockSigil>()))
				.Item<GenericBlockSigil>().Diagram(RiteKind.BindBasic)
				.See("arcana.basics", "arcana.burst", "research.table", "rite.pedestal");
			CodexIndex.RegisterAlias("arcana.snare", "缚足链", "缚足链秘印");
			CodexRegistry.Get("research.n_circles")?.See("arcana.snare");
		}
	}
}
