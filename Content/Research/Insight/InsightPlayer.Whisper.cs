using System.Collections.Generic;
using System.Linq;
using ArcaneResonance.Common.Aspects;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Common.Research;
using ArcaneResonance.Content.Ritual;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace ArcaneResonance.Content.Research.Insight
{
	/// <summary>The whispers (m4-systems 1.5). Local client only: a chat line and a few aspect points; nothing is sent.</summary>
	public sealed partial class InsightPlayer
	{
		/// <summary>Length of the pool of lines (keys M4A.Whisper.L01 .. L20).</summary>
		public const int WhisperLines = 20;
		/// <summary>One whisper every 4 real minutes while insight is at the hearing tier or above.</summary>
		public const int WhisperIntervalTicks = 4 * 60 * 60;
		/// <summary>Aspect points the whispers give per game day, at most.</summary>
		public const int WhisperDailyCap = 30;
		/// <summary>Chance that the first whisper of a game day is a signature riddle.</summary>
		public const float RiddleChance = 0.3f;

		private int whisperTicks;
		private int whisperToday;
		private bool riddleDone;

		private static readonly Color WhisperColor = new(168, 148, 205);

		/// <summary>Counted per tick while the tier is at least hearing (the counter stands still below it).</summary>
		private void TickWhisper()
		{
			if (++whisperTicks < WhisperIntervalTicks)
				return;
			whisperTicks = 0;
			Whisper();
		}

		/// <summary>Says one whisper now (the timer, and the debugger, call it).</summary>
		internal void Whisper()
		{
			string line = InsightText.Get("Whisper.L" + (Main.rand.Next(WhisperLines) + 1).ToString("00"), "...").Value;
			if (!riddleDone) {
				riddleDone = true; // the first whisper of a game day is the one that may turn into a riddle
				if (Main.rand.NextFloat() < RiddleChance && TryRiddle())
					return;
			}
			int tier = Tier;
			float mult = tier >= InsightApi.TierOverflow ? 2f : tier >= InsightApi.TierSeeing ? 1.5f : 1f;
			int points = (int)(Main.rand.Next(1, 4) * mult);
			int gain = System.Math.Min(points, WhisperDailyCap - whisperToday);
			AspectDef def = RandomDiscovered();
			if (gain > 0 && def != null) {
				Player.Arcane().AspectPoints.Add(def.Id, gain);
				whisperToday += gain;
				line += " " + InsightText.Get("Whisper.Gain", "({0} +{1})").Format(def.DisplayName?.Value ?? def.Name, gain);
			}
			Main.NewText(line, WhisperColor);
		}

		private AspectDef RandomDiscovered()
		{
			var found = new List<AspectDef>();
			foreach (string name in Player.Arcane().DiscoveredAspects)
				if (AspectRegistry.TryGet(name, out AspectDef def))
					found.Add(def);
			return found.Count == 0 ? null : found[Main.rand.Next(found.Count)];
		}

		/// <summary>
		/// The signature riddle: one boss with a signature in this world whose second aspect the player has not read yet; the line is the scholar's own hint
		/// for that aspect (Research.Scholar.AspectHint.*) and the clue goes into the normal clue store, so it shows in the true name book like any other.
		/// </summary>
		private bool TryRiddle()
		{
			var candidates = new List<(int type, int aspect)>();
			foreach (KeyValuePair<int, Signature> kv in Signatures.Registered) {
				if (!IsBoss(kv.Key))
					continue;
				Signature sig = Signatures.Get(kv.Key);
				if (sig == null || sig.Aspects.Length < 2)
					continue;
				int aspect = sig.Aspects[1];
				if (aspect < 0 || aspect >= AspectRegistry.BaseCount || SignatureClues.Known(Player, kv.Key).Contains(aspect))
					continue;
				candidates.Add((kv.Key, aspect));
			}
			if (candidates.Count == 0)
				return false;
			(int type, int aspectId) = candidates[Main.rand.Next(candidates.Count)];
			string hint = ResearchText.Get("Scholar.AspectHint." + AspectRegistry.Get(aspectId).Name).Value;
			Main.NewText(InsightText.Get("Whisper.Riddle", "{0}: {1}").Format(Lang.GetNPCNameValue(type), hint), WhisperColor);
			SignatureClues.Reveal(Player, type, aspectId, ClueSource.Note);
			return true;
		}

		private static bool IsBoss(int npcType) =>
			ContentSamples.NpcsByNetId.TryGetValue(npcType, out NPC sample) && (sample.boss || NPCID.Sets.ShouldBeCountedAsBoss[npcType]);
	}
}
