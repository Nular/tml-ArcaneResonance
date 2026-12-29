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

			var cast = player.GetModPlayer<CodexPlayer>().CastSigils;
			yield return (CodexText.Get("UI.SigilLog"), Gold);
			if (cast.Count == 0)
				yield return (ResearchText.Get("Codex.None").Value, Color.Gray);
			foreach (string item in cast)
				yield return ("  " + ScanTargets.DisplayName("Item/" + item), new Color(166, 235, 185));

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
			var current = rp.Clues.Current().ToList();
			if (current.Count == 0)
				yield return (ResearchText.Get("Codex.None").Value, Color.Gray);
			foreach (var (boss, aspects, sig) in current) {
				string shown = string.Join(" ", aspects.Select(a => AspectRegistry.Get(a).DisplayName.Value));
				int hidden = sig == null ? 1 : System.Math.Max(0, sig.Aspects.Length - aspects.Count);
				yield return ($"  {ScanTargets.DisplayName(boss)}: {shown}{string.Concat(Enumerable.Repeat(" ?", hidden))}", Color.White);
				if (SigilAdvice.BagHint(player, sig, aspects) is string match)
					yield return ("    " + match, new Color(125, 225, 160));
			}

			foreach (var (boss, aspect) in rp.Clues.Legacy()) {
				string name = AspectRegistry.TryGet(aspect, out var a) ? a.DisplayName.Value : aspect;
				yield return ("  " + ResearchText.Format("Codex.LegacyClue", ScanTargets.DisplayName(boss), name), Color.Gray);
			}

			yield return (ResearchText.Get("Codex.Counters").Value, Gold);
			if (rp.Counters.Count == 0)
				yield return (ResearchText.Get("Codex.None").Value, Color.Gray);
			foreach (((string boss, string counter), int times) in rp.Counters) {
				string line = ResearchText.Format("Codex.CounterRow", ScanTargets.DisplayName(boss), BuffName(counter), times);
				if (rp.OwnCounters.TryGetValue((boss, counter), out int own))
					line += ResearchText.Format("Codex.OwnCounter", own);
				yield return ("  " + line, new Color(255, 220, 140));
				// Keep the effect of a lucky match out of the spell page until someone has seen it.
				if (CodexRegistry.ForNpc(ScanTargets.NpcType(boss)) is { } page &&
					CodexText.Opt($"Entries.{page.Id}.Witness") is string witness)
					yield return ("    " + witness, new Color(186, 212, 230));
			}

			if (rp.Attempts.Count > 0) {
				yield return (ResearchText.Get("Codex.Attempts").Value, Gold);
				foreach (((string boss, string arcanum), int m) in rp.Attempts) {
					string k = AttemptKey(m);
					yield return ("  " + ResearchText.Format(k, ScanTargets.DisplayName(boss), ResearchText.IdName(arcanum)), Color.White);
				}
			}
		}

		internal static string AttemptKey(int matches) =>
			matches >= 2 ? "Codex.AttemptMatched" : matches == 1 ? "Codex.AttemptWeak" : "Codex.AttemptNone";

		private static string BuffName(string fullName) =>
			ModContent.TryFind(fullName, out ModBuff b) ? Lang.GetBuffName(b.Type) : fullName;
	}
}
