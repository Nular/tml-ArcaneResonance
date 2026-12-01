using System;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Common.Research
{
	/// <summary>
	/// 真名之书 data (chosen-design 3.1, 4.6; plan.md 2.2 #10): each boss has a row of runes, shuffled per world.
	/// Every move the player sees lights one rune; when half are lit, the second signature aspect is revealed.
	///   <see cref="Observe"/> is called on the client for its local player (A1's fallback watcher: one rune per 10 s of fight;
	///   R4/R5 counters report real moves through Content.Research.TrueNameNet.ReportMove, which the server sends only to
	///   players within 50 tiles, once per move per second).
	/// M2 A1: lit moves are saved on the player per world (Content.Research.TrueNamePlayer, a.truename v1).
	/// The world part of the rune shuffle is Main.worldID: WorldData sends it to clients, the world seed is not sent
	/// (decompiled 1.4.4.9 NetMessage), so the seed would differ between server and clients.
	/// </summary>
	public static class TrueNames
	{
		public const int DefaultRuneCount = 8;
		/// <summary>Size of the rune alphabet (FxTextures.Runes frames).</summary>
		public const int Alphabet = 8;

		private static Action<Player, int> onHalfLit = (_, _) => { };

		public static int RuneCount(int npcType) => DefaultRuneCount;

		/// <summary>The i-th rune of a boss's true name in this world (0..Alphabet-1). Same on every client of a world.</summary>
		public static int RuneOf(int npcType, int i)
		{
			uint h = (uint)Main.worldID * 2654435761u ^ (uint)Key(npcType) * 40503u ^ (uint)i * 97u;
			h ^= h >> 15;
			h *= 2246822519u;
			h ^= h >> 13;
			return (int)(h % Alphabet);
		}

		/// <summary>Client: the local player saw move moveId of this boss. Lights the next rune for each new move.</summary>
		public static void Observe(int npcType, int moveId)
		{
			if (Main.dedServ || Main.gameMenu || npcType <= 0)
				return;
			Player me = Main.LocalPlayer;
			int count = RuneCount(npcType);
			int before = Math.Min(Content.Research.TrueNamePlayer.MovesSeen(me, npcType), count);
			if (before >= count || !Content.Research.TrueNamePlayer.AddMove(me, npcType, moveId))
				return;
			int now = Math.Min(before + 1, count);
			Content.Research.TrueNameFx.RuneLit(npcType, now - 1);
			int half = (count + 1) / 2;
			if (before < half && now >= half)
				onHalfLit(me, npcType);
		}

		/// <summary>Runes lit for this boss in this world (meaningful for the local player; others have no data on this client).</summary>
		public static int Lit(Player player, int npcType) =>
			player == null ? 0 : Math.Min(Content.Research.TrueNamePlayer.MovesSeen(player, npcType), RuneCount(npcType));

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

		/// <summary>Nothing per world is cached here any more (saved on the player since M2 A1); kept for CommonRegistries.</summary>
		internal static void ClearWorld()
		{
		}

		internal static void Unload() => onHalfLit = (_, _) => { };
	}
}
