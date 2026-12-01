using System;
using System.Collections.Generic;
using Terraria;

namespace ArcaneResonance.Common.Research
{
	/// <summary>Where a signature clue came from (chosen-design 4.6).</summary>
	public enum ClueSource : byte
	{
		Scan,
		TrueName,
		Attempt,
		Note,
		Scholar,
	}

	/// <summary>The store behind <see cref="SignatureClues"/>; A1 implements it on its ResearchPlayer.</summary>
	public interface ISignatureClueStore
	{
		/// <summary>Returns true when the aspect was new for this boss.</summary>
		bool Reveal(Player player, int npcType, int aspect, ClueSource src);

		IReadOnlyCollection<int> Known(Player player, int npcType);
	}

	/// <summary>
	/// Signature clues for every line (plan.md 2.2 #9). Personal, like research; ShareResearchWithTeam may share them later.
	/// The interface uses int ids; the store saves strings (NPC full name, aspect name), because a mod NPC's type changes
	/// between loads. shortcut: R0a ships a thin store over M1's ResearchPlayer.Clues (Content/Research/SignatureClueStore.cs);
	/// A1 extends it in R2 (sources, team share).
	/// </summary>
	public static class SignatureClues
	{
		private static ISignatureClueStore store;

		public static void SetStore(ISignatureClueStore s) => store = s;

		public static bool Reveal(Player player, int npcType, int aspect, ClueSource src) =>
			player != null && store != null && store.Reveal(player, npcType, aspect, src);

		public static IReadOnlyCollection<int> Known(Player player, int npcType) =>
			player == null || store == null ? Array.Empty<int>() : store.Known(player, npcType);

		internal static void Unload() => store = null;
	}
}
