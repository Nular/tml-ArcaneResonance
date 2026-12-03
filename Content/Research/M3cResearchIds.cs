using ArcaneResonance.Common.Research;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Research
{
	/// <summary>
	/// M3 R3 (design m3-systems.md 5.7.4, m3-review.md 建议 #7): a real research note per rebinding tier, instead
	/// of the stage gate alone. Registered into ResearchIds.M2 from OnModLoad, same bucket every mod-wide id lands
	/// in (plan.md 2.3). Never rename a shipped id (saves keep them).
	/// shortcut: this is the research side only. Completing a note here makes <c>player.Arcane().IsUnlocked(id)</c>
	/// true (ResearchTableNet.ClientCompleted already calls ap.Unlock(note.Id) for every note), but
	/// <see cref="ArcaneResonance.Common.Casting.BindingStage"/>'s stage gate and the 7 <c>RebindRiteTiers</c> /
	/// <c>RebindRite</c> recipes keep reading the world flag directly (<c>Content/Ritual/</c>, <c>Common/Casting/</c>
	/// are out of this task's file list). A later task that owns those files can AND the world flag with
	/// <c>ap.IsUnlocked(NoteRebindXxx)</c> to make the note itself gate the rite, matching design 5.7.4 step 2-3.
	/// 金阶/精粹阶 (M4) get no note here, same cutoff the rest of M3 uses.
	/// </summary>
	public sealed class M3cResearchIds : ModSystem
	{
		/// <summary>锡阶之礼 (design 5.7.4): appears once the Slime King is down.</summary>
		public const string NoteRebindTin = "A.M3c.Note.RebindTin";
		/// <summary>铁阶之礼: appears once Skeletron is down.</summary>
		public const string NoteRebindIron = "A.M3c.Note.RebindIron";
		/// <summary>铜阶之礼: appears once hardmode starts.</summary>
		public const string NoteRebindCopper = "A.M3c.Note.RebindCopper";
		/// <summary>汞阶之礼: appears once all 3 mechanical bosses are down.</summary>
		public const string NoteRebindMercury = "A.M3c.Note.RebindMercury";
		/// <summary>银阶之礼: appears once Plantera is down.</summary>
		public const string NoteRebindSilver = "A.M3c.Note.RebindSilver";

		public static readonly string[] All = { NoteRebindTin, NoteRebindIron, NoteRebindCopper, NoteRebindMercury, NoteRebindSilver };

		/// <summary>RegisterM2 itself throws when "A.M3c." is not in ResearchIds.M2Prefixes (added alongside this file).</summary>
		public override void OnModLoad() => ResearchIds.RegisterM2(All);

		/// <summary>English defaults of Research.Names.{id} until the hjson is translated by whoever does the full M3c pass.</summary>
		private static readonly (string id, string name)[] Names = {
			(NoteRebindTin, "Rite of the Tin Tier"), (NoteRebindIron, "Rite of the Iron Tier"), (NoteRebindCopper, "Rite of the Copper Tier"),
			(NoteRebindMercury, "Rite of the Mercury Tier"), (NoteRebindSilver, "Rite of the Silver Tier"),
		};

		public override void SetStaticDefaults()
		{
			foreach ((string id, string name) in Names)
				Mod.GetLocalization($"Research.Names.{id.Replace('.', '_')}", () => name);
		}
	}
}
