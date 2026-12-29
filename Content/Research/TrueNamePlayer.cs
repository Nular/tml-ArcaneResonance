using System.Collections.Generic;
using System.Linq;
using ArcaneResonance.Common.Save;
using Terraria;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArcaneResonance.Content.Research
{
	/// <summary>
	/// Lit true-name runes, personal and per world (runes are shuffled per world): world id -> boss key -> move ids seen.
	/// Saved as a.truename v1. Only the local player's copy is filled; nothing is synced.
	/// </summary>
	public sealed class TrueNamePlayer : ModPlayer
	{
		public const string SaveKey = "a.truename";
		public const int SaveVersion = 1;

		/// <summary>Cap per boss, far above the rune count, so a broken reporter cannot grow the save.</summary>
		private const int MaxMovesPerBoss = 32;

		private readonly Dictionary<(string world, string boss), HashSet<int>> seen = new();

		/// <summary>Synced world id (WorldData sends UniqueId); "" before a world is loaded.</summary>
		internal static string WorldKey => Main.ActiveWorldFileData?.UniqueId.ToString() ?? "";

		public static int MovesSeen(Player player, int npcType)
		{
			var tp = player.GetModPlayer<TrueNamePlayer>();
			return tp.seen.TryGetValue((WorldKey, ScanTargets.NpcKey(npcType)), out HashSet<int> set) ? set.Count : 0;
		}

		/// <summary>True when the move was new for this boss in this world.</summary>
		public static bool AddMove(Player player, int npcType, int moveId)
		{
			var tp = player.GetModPlayer<TrueNamePlayer>();
			var key = (WorldKey, ScanTargets.NpcKey(npcType));
			if (!tp.seen.TryGetValue(key, out HashSet<int> set))
				tp.seen[key] = set = new HashSet<int>();
			return set.Count < MaxMovesPerBoss && set.Add(moveId);
		}

		/// <summary>Boss keys with at least one lit rune in this world (book pages besides the registered signatures).</summary>
		public static IEnumerable<string> BossesSeen(Player player)
		{
			string w = WorldKey;
			return player.GetModPlayer<TrueNamePlayer>().seen.Where(kv => kv.Key.world == w && kv.Value.Count > 0).Select(kv => kv.Key.boss);
		}

		// A chant can be learned by watching several creatures. Each move belongs to a page in this world.
		internal int LitInWorld(int needed)
		{
			string here = WorldKey;
			int lit = 0;
			foreach (var entry in seen) {
				if (entry.Key.world == here)
					lit += entry.Value.Count;
				if (lit >= needed)
					return needed;
			}
			return lit;
		}

		public override void Initialize() => seen.Clear();

		public override void SaveData(TagCompound tag)
		{
			if (seen.Count == 0)
				return;
			ArcaneSave.Write(tag, SaveKey, SaveVersion, t => {
				t["list"] = seen.Select(kv => new TagCompound {
					["w"] = kv.Key.world,
					["boss"] = kv.Key.boss,
					["moves"] = kv.Value.ToList(),
				}).ToList();
			});
		}

		public override void LoadData(TagCompound tag)
		{
			ArcaneSave.Read(tag, SaveKey, SaveVersion, t => {
				foreach (TagCompound e in t.GetList<TagCompound>("list"))
					seen[(e.GetString("w"), e.GetString("boss"))] = new HashSet<int>(e.GetList<int>("moves").Take(MaxMovesPerBoss));
			});
		}
	}
}
