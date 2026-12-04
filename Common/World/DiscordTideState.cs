using System;

namespace ArcaneResonance.Common.World
{
	/// <summary>
	/// State of the discord tide (不谐潮) event as other systems see it (M3 round 3, round3-plan 0-8). FROZEN members; T2-C owns the
	/// writes (<see cref="Start"/>, <see cref="SetProgress"/>, <see cref="End"/>), everybody else only reads.
	/// Readers: T5-b (the 调律长鸣 ward slows the rift spawns while it runs). Every side keeps the same values (T2-C syncs them).
	/// </summary>
	public static class DiscordTideState
	{
		public static bool Active { get; private set; }

		/// <summary>0..1, kills over the goal.</summary>
		public static float Progress { get; private set; }

		public static event Action Started;
		public static event Action Ended;

		public static void Start()
		{
			if (Active)
				return;
			Active = true;
			Progress = 0f;
			Started?.Invoke();
		}

		public static void SetProgress(float progress) => Progress = Math.Clamp(progress, 0f, 1f);

		public static void End()
		{
			if (!Active)
				return;
			Active = false;
			Ended?.Invoke();
		}

		/// <summary>World change (T2-C calls it from ClearWorld): clear the state without raising events. Subscribers stay.</summary>
		public static void Reset()
		{
			Active = false;
			Progress = 0f;
		}
	}
}