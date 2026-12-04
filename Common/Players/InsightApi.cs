using System;
using ArcaneResonance.Content.Research.Insight;
using Terraria;
using Terraria.ID;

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
	/// M4 T2-A (bodies): the value lives on <see cref="InsightPlayer"/> (save key "a.insight" v1). Other groups call this and never read the player class.
	/// Tiers (m4-systems 1.3): 0 still (0-29), 1 hearing (30-59), 2 seeing (60-89), 3 overflow (90-100).
	/// Insight is personal and not synced: <see cref="Get"/> and <see cref="Tier"/> are only meaningful for the local player; for any other player (or on
	/// a dedicated server) they return 0.
	/// </summary>
	public static class InsightApi
	{
		public const int TierStill = 0, TierHearing = 1, TierSeeing = 2, TierOverflow = 3;

		/// <summary>Raised on the owning client when a player's tier changes: (player, new tier). Raised by <see cref="InsightPlayer"/>.</summary>
		public static event Action<Player, int> TierChanged;

		/// <summary>Current insight, 0-100 (rounded down). 0 for any player but the local one.</summary>
		public static int Get(Player player) => IsLocal(player) ? player.GetModPlayer<InsightPlayer>().Level : 0;

		/// <summary>
		/// Adds (or, with a negative amount, removes) insight. On the owning client it applies the rules of m4-systems 1.2 by source:
		/// a rise is ignored for 60 s after a <see cref="InsightSource.Decay"/> drop (clarity potion); <see cref="InsightSource.Glyph"/> rises total at most +6 per minute;
		/// <see cref="InsightSource.Debug"/> sets exactly (floor of the current value + amount). On a dedicated server the change is sent to the owning
		/// client (message 214); for any other player it is ignored.
		/// </summary>
		public static void Add(Player player, float amount, InsightSource src)
		{
			if (player == null || amount == 0f || float.IsNaN(amount) || float.IsInfinity(amount))
				return;
			if (Main.netMode == NetmodeID.Server) {
				InsightPlayer.SendToOwner(player, amount, src);
				return;
			}
			if (IsLocal(player))
				player.GetModPlayer<InsightPlayer>().Apply(amount, src);
		}

		/// <summary>Tier 0-3 of <see cref="Get"/>.</summary>
		public static int Tier(Player player) => TierOf(Get(player));

		/// <summary>The tier of an insight value (30, 60 and 90 are the first values of tiers 1, 2 and 3).</summary>
		public static int TierOf(int insight) => insight >= 90 ? TierOverflow : insight >= 60 ? TierSeeing : insight >= 30 ? TierHearing : TierStill;

		private static bool IsLocal(Player player) => player != null && Main.netMode != NetmodeID.Server && player.whoAmI == Main.myPlayer;

		/// <summary>For <see cref="InsightPlayer"/>: raise the event.</summary>
		internal static void RaiseTierChanged(Player player, int tier) => TierChanged?.Invoke(player, tier);
	}
}
