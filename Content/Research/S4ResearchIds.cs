using ArcaneResonance.Common.Research;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Research
{
	/// <summary>
	/// M3 S4 research ids (design m3-systems.md 3.3, 7 节 S4). Registered into ResearchIds.M2 from OnModLoad, the same
	/// bucket every mod-wide id lands in (plan.md 2.3); M3 did not need a new prefix bucket before this group.
	/// Never rename a shipped id (saves keep them).
	/// </summary>
	public sealed class S4ResearchIds : ModSystem
	{
		/// <summary>Note: opens the research table's synthesis page for layer 1 of the aspect tree.</summary>
		public const string NoteAspectSynthesis = "A.M3s4.Note.AspectSynthesis";

		public static readonly string[] All = { NoteAspectSynthesis };

		/// <summary>RegisterM2 itself throws when "A.M3s4." is not in ResearchIds.M2Prefixes (added alongside this file).</summary>
		public override void OnModLoad() => ResearchIds.RegisterM2(All);
	}
}
