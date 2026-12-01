using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Common.Research
{
	/// <summary>
	/// 真名之书 data (chosen-design 3.1, 4.6; plan.md 2.2 #10): each boss has a row of runes, shuffled by the world seed.
	/// Every move the player sees lights one rune; when half are lit, the second signature aspect is revealed.
	///   <see cref="Observe"/> is called on the client for its local player (A1's fallback watcher: one rune per 10 s of fight;
	///   R4/R5 counters report real moves; the server sends move events only to players within 50 tiles, once per move per second).
	/// shortcut: R0a keeps lit runes in memory only (lost on exit). A1 saves them on its ResearchPlayer in R2 and calls
	/// <see cref="SetOnHalfLit"/> to reveal the clue.
	/// </summary>
	public static class TrueNames
	{
		public const int DefaultRuneCount = 8;
		/// <summary>Size of the rune alphabet (FxTextures.Runes frames).</summary>
		public const int Alphabet = 8;

		private static readonly Dictionary<int, HashSet<int>> lit = new();
		private static Action<Player, int> onHalfLit = (_, _) => { };

		public static int RuneCount(int npcType) => DefaultRuneCount;

		/// <summary>The i-th rune of a boss's true name in this world (0..Alphabet-1). Same on every client of a world.</summary>
		public static int RuneOf(int npcType, int i)
		{
			uint h = (uint)(Main.ActiveWorldFileData?.Seed ?? 0) * 2654435761u ^ (uint)Key(npcType) * 40503u ^ (uint)i * 97u;
			h ^= h >> 15;
			h *= 2246822519u;
			h ^= h >> 13;
			return (int)(h % Alphabet);
		}

		/// <summary>Client: the local player saw move moveId of this boss. Lights the next rune for each new move.</summary>
		public static void Observe(int npcType, int moveId)
		{
			if (Main.dedServ)
				return;
			if (!lit.TryGetValue(npcType, out HashSet<int> moves))
				lit[npcType] = moves = new HashSet<int>();
			int before = Math.Min(moves.Count, RuneCount(npcType));
			if (!moves.Add(moveId))
				return;
			int now = Math.Min(moves.Count, RuneCount(npcType));
			int half = (RuneCount(npcType) + 1) / 2;
			if (before < half && now >= half)
				onHalfLit(Main.LocalPlayer, npcType);
		}

		/// <summary>Runes lit for this boss (the local player).</summary>
		public static int Lit(Player player, int npcType) =>
			lit.TryGetValue(npcType, out HashSet<int> moves) ? Math.Min(moves.Count, RuneCount(npcType)) : 0;

		/// <summary>A1: what happens when half of a boss's runes are lit (reveal the second aspect through SignatureClues).</summary>
		public static void SetOnHalfLit(Action<Player, int> action) => onHalfLit = action ?? ((_, _) => { });

		// Stable per NPC across loads: vanilla type, or a hash of the mod NPC's full name.
		private static int Key(int npcType)
		{
			if (npcType < NPCID.Count)
				return npcType;
			string name = NPCLoader.GetNPC(npcType)?.FullName ?? npcType.ToString();
			uint h = 2166136261;
			foreach (char c in name)
				h = (h ^ c) * 16777619;
			return (int)h;
		}

		internal static void ClearWorld() => lit.Clear();

		internal static void Unload()
		{
			lit.Clear();
			onHalfLit = (_, _) => { };
		}
	}
}
