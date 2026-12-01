using System.Collections.Generic;
using System.Linq;
using ArcaneResonance.Common.Aspects;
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
		/// <summary>v2 (M2 A1): adds "cluesrc". v1 saves load unchanged (sources unknown).</summary>
		public const int SaveVersion = 2;

		/// <summary>Scans done per pool.</summary>
		public readonly Dictionary<string, int> PoolScans = new();
		/// <summary>Codex keys in first-scan order.</summary>
		public readonly List<string> CodexKeys = new();
		/// <summary>Codex key -> its pool, when they differ (slimes, banner variants).</summary>
		public readonly Dictionary<string, string> KeyPools = new();

		/// <summary>Scans done on the pool of a codex key.</summary>
		public int TimesForKey(string key) => TimesScanned(KeyPools.TryGetValue(key, out string pool) ? pool : key, key);
		/// <summary>Boss NPC key -> revealed signature aspect names.</summary>
		public readonly Dictionary<string, HashSet<string>> Clues = new();
		/// <summary>(boss NPC key, counter buff name) -> times seen working.</summary>
		public readonly Dictionary<(string boss, string counter), int> Counters = new();
		/// <summary>(boss NPC key, arcanum id) -> best aspect matches of a try (0 none, 1 faint, 2+ worked).</summary>
		public readonly Dictionary<(string boss, string arcanum), int> Attempts = new();

		public int TimesScanned(string pool, string key)
		{
			if (PoolScans.TryGetValue(pool, out int n))
				return n;
			// Scans made by the M1-1 slice only recorded the key once in ArcanePlayer.Scanned.
			return Player.Arcane().Scanned.Contains(key) ? 1 : 0;
		}

		/// <summary>Local player: records one scan and returns the points given (already added to the player's aspect points).</summary>
		public (int aspect, int amount)[] RecordScan(in ScanTarget t, out int timesBefore)
		{
			timesBefore = TimesScanned(t.Pool, t.Key);
			PoolScans[t.Pool] = timesBefore + 1;
			if (!CodexKeys.Contains(t.Key))
				CodexKeys.Add(t.Key);
			if (t.Pool != t.Key)
				KeyPools[t.Key] = t.Pool;
			Player.Arcane().Scanned.Add(t.Key);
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

		/// <summary>(boss NPC key, aspect name) -> where the clue first came from (M2 A1; ClueSource as a byte).</summary>
		public readonly Dictionary<(string boss, string aspect), byte> ClueSources = new();

		/// <summary>Returns true when the aspect was new for this boss. Prefer SignatureClues.Reveal, which also records the source and shares.</summary>
		public bool AddClue(int bossType, int aspect) => AddClue(bossType, aspect, Common.Research.ClueSource.Scan);

		public bool AddClue(int bossType, int aspect, Common.Research.ClueSource src)
		{
			string boss = ScanTargets.NpcKey(bossType);
			if (!Clues.TryGetValue(boss, out HashSet<string> set))
				Clues[boss] = set = new HashSet<string>();
			string name = AspectRegistry.Get(aspect).Name;
			if (!set.Add(name))
				return false;
			ClueSources[(boss, name)] = (byte)src;
			return true;
		}

		public override void Initialize()
		{
			PoolScans.Clear();
			CodexKeys.Clear();
			KeyPools.Clear();
			Clues.Clear();
			ClueSources.Clear();
			Counters.Clear();
			Attempts.Clear();
		}

		public override void SaveData(TagCompound tag)
		{
			ArcaneSave.Write(tag, SaveKey, SaveVersion, t => {
				t["pools"] = PoolScans.Select(p => new TagCompound { ["k"] = p.Key, ["n"] = p.Value }).ToList();
				t["codex"] = CodexKeys.ToList();
				t["keypools"] = KeyPools.Select(p => new TagCompound { ["k"] = p.Key, ["p"] = p.Value }).ToList();
				t["clues"] = Clues.Select(c => new TagCompound { ["boss"] = c.Key, ["aspects"] = c.Value.ToList() }).ToList();
				t["counters"] = Counters.Select(c => new TagCompound { ["boss"] = c.Key.boss, ["counter"] = c.Key.counter, ["n"] = c.Value }).ToList();
				t["tries"] = Attempts.Select(c => new TagCompound { ["boss"] = c.Key.boss, ["arcanum"] = c.Key.arcanum, ["m"] = c.Value }).ToList();
				t["cluesrc"] = ClueSources.Select(c => new TagCompound { ["boss"] = c.Key.boss, ["a"] = c.Key.aspect, ["s"] = c.Value }).ToList();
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
				foreach (TagCompound c in t.GetList<TagCompound>("clues"))
					Clues[c.GetString("boss")] = new HashSet<string>(c.GetList<string>("aspects"));
				foreach (TagCompound c in t.GetList<TagCompound>("counters"))
					Counters[(c.GetString("boss"), c.GetString("counter"))] = c.GetInt("n");
				foreach (TagCompound c in t.GetList<TagCompound>("tries"))
					Attempts[(c.GetString("boss"), c.GetString("arcanum"))] = c.GetInt("m");
				foreach (TagCompound c in t.GetList<TagCompound>("cluesrc"))
					ClueSources[(c.GetString("boss"), c.GetString("a"))] = c.GetByte("s");
			}, migrate: (t, from) => true); // v1 -> v2: "cluesrc" is new and optional; GetList returns empty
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
