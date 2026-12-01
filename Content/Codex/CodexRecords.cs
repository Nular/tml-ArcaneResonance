using System.Collections.Generic;
using System.Linq;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Research;
using ArcaneResonance.Content.Ritual;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Codex
{
	/// <summary>
	/// The live "my records" pages: what the player scanned, the state of every note, known signature clues, counters seen and sigil tries.
	/// This is the old three-tab codex (M1) moved into pages; the lines use the Research.Codex.* texts.
	/// </summary>
	public static class CodexRecords
	{
		private static readonly Color Gold = new(255, 214, 120);

		public static IEnumerable<(string, Color)> Scans(Player player)
		{
			ResearchPlayer rp = player.Research();
			yield return (ResearchText.Format("Codex.ScanCount", rp.CodexKeys.Count), Gold);
			foreach (string key in rp.CodexKeys.OrderBy(k => k)) {
				int times = rp.TimesForKey(key);
				yield return (ResearchText.Format("Codex.ScanRow", ScanTargets.DisplayName(key), System.Math.Min(times, ResearchData.MaxScansPerPool), ResearchData.MaxScansPerPool),
					times >= ResearchData.MaxScansPerPool ? Color.Gray : Color.White);
			}
		}

		public static IEnumerable<(string, Color)> Notes(Player player)
		{
			ArcanePlayer ap = player.Arcane();
			foreach (ResearchNote note in ResearchData.Notes) {
				string unlocks = string.Join(", ", note.Unlocks.Select(ResearchText.IdName));
				string shown = note.ShownName(ap);
				if (ap.IsUnlocked(note.Id))
					yield return (ResearchText.Format("Codex.NoteDone", shown), new Color(140, 200, 140));
				else if (note.RequirementsMet(ap))
					yield return (ResearchText.Format("Codex.NoteOpen", shown), Color.White);
				else
					yield return (ResearchText.Format("Codex.NoteLocked", shown, note.MissingText(ap)), Color.Gray);
				if (note.IsDiscovered(ap))
					yield return ("  " + ResearchText.Format("Table.Unlocks", unlocks), Color.LightGray);
			}
		}

		public static IEnumerable<(string, Color)> Arcana(Player player)
		{
			ResearchPlayer rp = player.Research();
			ArcanePlayer ap = player.Arcane();

			yield return (ResearchText.Get("Codex.KnownArcana").Value, Gold);
			// The arcanum id is the last research id of a sigil or ward recipe (the diagram comes first).
			var known = RiteRecipes.All
				.Where(r => (r.Output == RiteOutput.Sigil || r.Output == RiteOutput.Ward) && r.Research.Length > 0)
				.Select(r => r.Research[^1])
				.Where(ap.IsUnlocked).Distinct().ToList();
			if (known.Count == 0)
				yield return (ResearchText.Get("Codex.None").Value, Color.Gray);
			foreach (string id in known)
				yield return ("  " + ResearchText.IdName(id), Color.White);

			yield return (ResearchText.Get("Codex.Clues").Value, Gold);
			if (rp.Clues.Count == 0)
				yield return (ResearchText.Get("Codex.None").Value, Color.Gray);
			foreach ((string boss, HashSet<string> aspects) in rp.Clues) {
				string shown = string.Join(" ", aspects.Select(a => AspectRegistry.TryGet(a, out AspectDef d) ? d.DisplayName.Value : a));
				int type = ScanTargets.NpcType(boss);
				Signature sig = type > 0 ? Signatures.Get(type) : null;
				int hidden = sig == null ? 1 : System.Math.Max(0, sig.Aspects.Length - aspects.Count);
				yield return ($"  {ScanTargets.DisplayName(boss)}: {shown}{string.Concat(Enumerable.Repeat(" ?", hidden))}", Color.White);
			}

			yield return (ResearchText.Get("Codex.Counters").Value, Gold);
			if (rp.Counters.Count == 0)
				yield return (ResearchText.Get("Codex.None").Value, Color.Gray);
			foreach (((string boss, string counter), int times) in rp.Counters)
				yield return ("  " + ResearchText.Format("Codex.CounterRow", ScanTargets.DisplayName(boss), BuffName(counter), times), new Color(255, 220, 140));

			if (rp.Attempts.Count > 0) {
				yield return (ResearchText.Get("Codex.Attempts").Value, Gold);
				foreach (((string boss, string arcanum), int m) in rp.Attempts) {
					string k = m >= 2 ? "Codex.AttemptWorked" : m == 1 ? "Codex.AttemptWeak" : "Codex.AttemptNone";
					yield return ("  " + ResearchText.Format(k, ScanTargets.DisplayName(boss), ResearchText.IdName(arcanum)), Color.White);
				}
			}
		}

		private static string BuffName(string fullName) =>
			ModContent.TryFind(fullName, out ModBuff b) ? Lang.GetBuffName(b.Type) : fullName;
	}
}
