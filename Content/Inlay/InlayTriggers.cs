using ArcaneResonance.Common.Data;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneResonance.Content.Inlay
{
	/// <summary>
	/// "At most 6 triggers a second" (m3-systems 4.5): a ring of the last 6 trigger ticks. A seventh trigger inside 60 ticks is refused.
	/// Ticks are <see cref="Main.GameUpdateCount"/>, which counts world ticks only (it stops while paused and never moves in a draw frame).
	/// </summary>
	public sealed class TriggerLimiter
	{
		public const int PerSecond = 6;
		public const uint WindowTicks = 60;

		private readonly uint[] stamps;
		private int head;

		/// <param name="perSecond">How many triggers one second may hold (6 for an effect trigger, 2 for a world request).</param>
		public TriggerLimiter(int perSecond = PerSecond) => stamps = new uint[perSecond];

		/// <summary>Records a trigger at <paramref name="now"/> when fewer than 6 happened in the last second; false (and nothing recorded) otherwise.</summary>
		public bool TryTake(uint now)
		{
			uint oldest = stamps[head];
			if (oldest != 0 && now - oldest < WindowTicks)
				return false;
			stamps[head] = now == 0 ? 1u : now;
			head = (head + 1) % stamps.Length;
			return true;
		}

		public void Clear()
		{
			System.Array.Clear(stamps);
			head = 0;
		}
	}

	/// <summary>Shared helpers of the inlay effects: the server's own limiter per player, and the extra strike.</summary>
	public static class InlayTriggers
	{
		/// <summary>The server's count of triggers per player (world requests, effect projectiles). A client cannot talk it out of this.</summary>
		private static readonly TriggerLimiter[] server = new TriggerLimiter[Main.maxPlayers];

		/// <summary>Server / single player: take one trigger slot of a player. Clients always pass (their own gate runs in <see cref="InlayPlayer"/>).</summary>
		public static bool ServerTake(int who)
		{
			if (Main.netMode == NetmodeID.MultiplayerClient)
				return true;
			if (who < 0 || who >= Main.maxPlayers)
				return false;
			return (server[who] ??= new TriggerLimiter()).TryTake(Main.GameUpdateCount);
		}

		internal static void ClearServer() => System.Array.Clear(server);

		/// <summary>
		/// A fixed hit on an enemy (R2 second strike, R5 thorns): damage is the number given, no zone applied (m3-systems 5.3.4). Goes through
		/// <see cref="NPC.SimpleStrikeNPC"/>, which sends the strike to the server on a client like any vanilla hit.
		/// </summary>
		public static void Strike(NPC target, int damage, int direction)
		{
			if (damage <= 0 || !target.active || target.life <= 0 || target.immortal || target.dontTakeDamage)
				return;
			target.SimpleStrikeNPC(damage, direction >= 0 ? 1 : -1, false, 0f, DamageClass.Magic);
		}

		/// <summary>An enemy the effects may act on.</summary>
		public static bool IsEnemy(NPC n) => n.active && !n.friendly && !n.dontTakeDamage && !n.immortal && n.lifeMax > 5 && !n.townNPC;
	}

	/// <summary>Clears the caches of this folder when the mod unloads or a world closes.</summary>
	public sealed class InlayCaches : ModSystem
	{
		public override void Unload()
		{
			InlayLoadout.Unload();
			InlayEffects.Unload();
			InlayTriggers.ClearServer();
		}

		public override void ClearWorld() => InlayTriggers.ClearServer();
	}
}
