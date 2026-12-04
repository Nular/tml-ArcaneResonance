using ArcaneResonance.Content.Ritual.Arcana.DomainBasic;

namespace ArcaneResonance.Content.Codex
{
	public static partial class CodexData
	{
		/// <summary>
		/// M3 arcanum DomainBasic (generic domain, T4-b): its page, text in Localization/*_Mods.ArcaneResonance.Codex.M3ArcanaDomainBasic.hjson (TextPrefix).
		/// Where it is led out of (round3-plan 2.1, three states): arcana.domain by arcana.overview, arcana.burst (the other basic arcanum) and arcana.slime (the first
		/// domain-form boss); the See links are added below with CodexEntry.See, because CodexData.Rites is a shared file and this runs after it in <see cref="Register"/>.
		/// </summary>
		private static void M3ArcanaDomainBasic()
		{
			E("arcana.domain", "arcana").TextPrefix("M3ArcanaDomainBasic")
				.Locked(Any(R(DomainRite.ArcanumId), Owned<DomainSigil>()))
				.Item<DomainSigil>()
				.See("arcana.burst", "arcana.slime", "arcana.signature", "rite.pedestal");

			CodexRegistry.Get("arcana.overview")?.See("arcana.domain");
			CodexRegistry.Get("arcana.burst")?.See("arcana.domain");
			CodexRegistry.Get("arcana.slime")?.See("arcana.domain");
		}
	}
}
