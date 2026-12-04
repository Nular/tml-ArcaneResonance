using System;
using Terraria;

namespace ArcaneResonance.Common.Players
{
	/// <summary>Where an insight change came from (m4-systems 1.2). T2-A may add values at the end; never renumber.</summary>
	public enum InsightSource : byte
	{
		/// <summary>A forbidden research note was finished.</summary>
		Note,
		/// <summary>First scan of a moon-event thing.</summary>
		Scan,
		/// <summary>A forbidden glyph was cast.</summary>
		Glyph,
		/// <summary>Clarity potion, sleep, the passing of game hours: anything that lowers insight.</summary>
		Decay,
		/// <summary>Debugger.</summary>
		Debug,
	}

	/// <summary>
	/// Insight (m4-systems 1): a per-player number, 0-100, that only drives the local hallucinations and whispers. It adds no damage.
	/// M4 T0 0-7: the interface only. Every body returns 0 / does nothing until T2-A fills it in
	/// (<c>InsightPlayer</c>, save key "a.insight" v1). Other groups call this and never read the player class.
	/// Tiers (m4-systems 1.3): 0 still (0-29), 1 hearing (30-59), 2 seeing (60-89), 3 overflow (90-100).
	/// </summary>
	public static class InsightApi
	{
		public const int TierStill = 0, TierHearing = 1, TierSeeing = 2, TierOverflow = 3;

		/// <summary>Raised on the owning client when a player's tier changes: (player, new tier). T2-A raises it.</summary>
		public static event Action<Player, int> TierChanged;

		/// <summary>Current insight, 0-100. Stub: 0.</summary>
		public static int Get(Player player) => 0;

		/// <summary>Adds (or, with a negative amount, removes) insight. Local player only; others are ignored. Stub: does nothing.</summary>
		public static void Add(Player player, float amount, InsightSource src)
		{
		}

		/// <summary>Tier 0-3 of <see cref="Get"/>. Stub: 0.</summary>
		public static int Tier(Player player) => TierStill;

		/// <summary>For T2-A: raise the event from InsightPlayer.</summary>
		internal static void RaiseTierChanged(Player player, int tier) => TierChanged?.Invoke(player, tier);
	}
}
