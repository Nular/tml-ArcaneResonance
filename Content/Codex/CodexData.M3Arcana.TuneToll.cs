using ArcaneResonance.Content.Ritual;
using ArcaneResonance.Content.Ritual.Arcana.TuneToll;
using ArcaneResonance.Content.World.DiscordTide;

namespace ArcaneResonance.Content.Codex
{
	public static partial class CodexData
	{
		/// <summary>
		/// M3 arcanum TuneToll (discord tide, T5-b): its page, text in Localization/*_Mods.ArcaneResonance.Codex.M3ArcanaTuneToll.hjson (TextPrefix).
		/// Where it is led out of (round3-plan 2.1, three states): arcana.tide by arcana.overview, arcana.ward and world.discord_tide (added below with
		/// CodexEntry.See, because those pages are in other groups' files and this runs after them in <see cref="Register"/>; the integrator may move them there).
		/// Opens with the arcanum's research (a ward has no item). P on a rift or a 走调碎片 opens the page.
		/// </summary>
		private static void M3ArcanaTuneToll()
		{
			E("arcana.tide", "arcana").TextPrefix("M3ArcanaTuneToll")
				.Locked(R(TuneTollRite.ArcanumId))
				.Item<OffKeyShard>().Npc<DiscordRift>()
				.Diagram(RiteKind.TuneToll).See("arcana.ward", "world.discord_tide", "arcana.signature", "rite.purify", "rite.pedestal");

			// Leads in from the older pages (the three-state codex shows a locked page only when an open page mentions it).
			CodexRegistry.Get("arcana.overview")?.See("arcana.tide");
			CodexRegistry.Get("arcana.ward")?.See("arcana.tide");
			CodexRegistry.Get("world.discord_tide")?.See("arcana.tide");
		}
	}
}