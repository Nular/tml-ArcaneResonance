using System.Collections.Generic;
using System.Linq;
using ArcaneResonance.Content.Ritual;
using ArcaneResonance.Common.Players;
using ArcaneResonance.Common.Save;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArcaneResonance.Content.Research
{
	/// <summary>
	/// Group A's personal data (chosen-design 10.1: research, codex and signature clues live on the player, unsynced):
	/// scan counts per pool (diminishing returns), codex entries, signature clues, counters seen and sigil tries.
	/// The shared <see cref="ArcanePlayer.Scanned"/> set still gets every key, so other lines can ask "was this scanned".
	/// </summary>
	public sealed class ResearchPlayer : ModPlayer
	{
		public const string SaveKey = "a.research";
		/// <summary>v3 scopes randomized clues and records personal sigil successes separately.</summary>
		public const int SaveVersion = 3;

		/// <summary>Scans done per pool.</summary>
		public readonly Dictionary<string, int> PoolScans = new();
		/// <summary>Codex keys in first-scan order.</summary>
		public readonly List<string> CodexKeys = new();
		/// <summary>Codex key -> its pool, when they differ (slimes, banner variants).</summary>
		public readonly Dictionary<string, string> KeyPools = new();

		/// <summary>Scans done on the pool of a codex key.</summary>
		public int TimesForKey(string key) => TimesScanned(KeyPools.TryGetValue(key, out string pool) ? pool : key, key);
		internal readonly ClueJournal Clues = new();
		/// <summary>(boss NPC key, counter buff name) -> times seen working.</summary>
		public readonly Dictionary<(string boss, string counter), int> Counters = new();
		internal readonly Dictionary<(string boss, string counter), int> OwnCounters = new();
		internal bool HasSeenCounter => Counters.Count > 0;
		/// <summary>Best matches across attempts. Even a full match can be blocked by the team cap.</summary>
		public readonly Dictionary<(string boss, string arcanum), int> Attempts = new();

		public int TimesScanned(string pool, string key)
		{
			if (PoolScans.TryGetValue(pool, out int n))
				return n;
			// Scans made by the M1-1 slice only recorded the key once in ArcanePlayer.Scanned.
			return Player.Arcane().Scanned.Contains(key) ? 1 : 0;
		}

		/// <summary>Local player: records one scan and returns the points given (already added to the player's aspect points).</summary>
		public (int aspect, int amount)[] RecordScan(in ScanTarget t, out int timesBefore) => RecordScan(t, out timesBefore, out _);

		internal (int aspect, int amount)[] RecordScan(in ScanTarget t, out int timesBefore, out FieldStudy learned)
		{
			timesBefore = TimesScanned(t.Pool, t.Key);
			PoolScans[t.Pool] = timesBefore + 1;
			if (!CodexKeys.Contains(t.Key))
				CodexKeys.Add(t.Key);
			if (t.Pool != t.Key)
				KeyPools[t.Key] = t.Pool;
			Player.Arcane().Scanned.Add(t.Key);
			learned = t.Study.Learn(Player.Arcane());
			var given = new List<(int, int)>();
			foreach ((int aspect, int amount) in t.Points) {
				int n = ResearchData.ScanGain(amount, timesBefore);
				if (n <= 0)
					continue;
				Player.Arcane().AspectPoints.Add(aspect, n);
				given.Add((aspect, n));
			}
			return given.ToArray();
		}

		public bool AddClue(int bossType, int aspect) => AddClue(bossType, aspect, Common.Research.ClueSource.Scan);

		public bool AddClue(int bossType, int aspect, Common.Research.ClueSource src) =>
			Clues.Add(TrueNamePlayer.WorldKey, ScanTargets.NpcKey(bossType), Signatures.Get(bossType), aspect, (byte)src);

		internal void Observe((string boss, string counter) key, bool ownSigil, bool firstSeen)
		{
			if (firstSeen)
				Counters[key] = Counters.GetValueOrDefault(key) + 1;
			if (ownSigil)
				OwnCounters[key] = OwnCounters.GetValueOrDefault(key) + 1;
		}

		public override void Initialize()
		{
			PoolScans.Clear();
			CodexKeys.Clear();
			KeyPools.Clear();
			Clues.Clear();
			OwnCounters.Clear();
			Counters.Clear();
			Attempts.Clear();
		}

		public override void SaveData(TagCompound tag)
		{
			ArcaneSave.Write(tag, SaveKey, SaveVersion, t => {
				t["pools"] = PoolScans.Select(p => new TagCompound { ["k"] = p.Key, ["n"] = p.Value }).ToList();
				t["codex"] = CodexKeys.ToList();
				t["keypools"] = KeyPools.Select(p => new TagCompound { ["k"] = p.Key, ["p"] = p.Value }).ToList();
				Clues.Save(t);
				t["counters"] = Counters.Select(c => new TagCompound {
					["boss"] = c.Key.boss, ["counter"] = c.Key.counter, ["n"] = c.Value, ["own"] = OwnCounters.GetValueOrDefault(c.Key)
				}).ToList();
				t["tries"] = Attempts.Select(c => new TagCompound { ["boss"] = c.Key.boss, ["arcanum"] = c.Key.arcanum, ["m"] = c.Value }).ToList();
			});
		}

		public override void LoadData(TagCompound tag)
		{
			ArcaneSave.Read(tag, SaveKey, SaveVersion, t => {
				foreach (TagCompound p in t.GetList<TagCompound>("pools"))
					PoolScans[p.GetString("k")] = p.GetInt("n");
				foreach (string k in t.GetList<string>("codex"))
					if (!CodexKeys.Contains(k))
						CodexKeys.Add(k);
				foreach (TagCompound p in t.GetList<TagCompound>("keypools"))
					KeyPools[p.GetString("k")] = p.GetString("p");
				Clues.Load(t);
				foreach (TagCompound c in t.GetList<TagCompound>("counters")) {
					var key = (c.GetString("boss"), c.GetString("counter"));
					Counters[key] = c.GetInt("n");
					if (c.GetInt("own") > 0)
						OwnCounters[key] = c.GetInt("own");
				}
				foreach (TagCompound c in t.GetList<TagCompound>("tries"))
					Attempts[(c.GetString("boss"), c.GetString("arcanum"))] = c.GetInt("m");
			}, migrate: (t, from) => from >= 1);
		}

		public override void OnEnterWorld()
		{
			// Slice saves: keys scanned before A1 appear in the codex too.
			foreach (string k in Player.Arcane().Scanned)
				if (!CodexKeys.Contains(k))
					CodexKeys.Add(k);
		}
	}

	public static class ResearchPlayerExtensions
	{
		public static ResearchPlayer Research(this Terraria.Player player) => player.GetModPlayer<ResearchPlayer>();
	}
}
