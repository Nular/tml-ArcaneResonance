using System;
using ArcaneResonance.Common.Configs;
using Terraria;

namespace ArcaneResonance.Common.Fx
{
	public enum FxTier
	{
		Low,
		Medium,
		High,
		Ultra,
	}

	/// <summary>Numbers of one tier (chosen-design 6.4 table).</summary>
	public readonly record struct FxTierSettings(int ParticleCap, int CircleSegments, float Distortion, float TrailScale);

	/// <summary>
	/// Current effect tier = config tier minus automatic downgrades.
	/// All FX code asks this class for counts instead of hard-coding them.
	/// </summary>
	public static class FxQuality
	{
		private static readonly FxTierSettings[] table = {
			new(300, 24, 0f, 0.5f),
			new(1000, 48, 0.5f, 0.75f),
			new(2500, 64, 1f, 1f),
			new(5000, 128, 1f, 1.5f),
		};

		/// <summary>Size of the particle array; the active cap of the tier is never above it.</summary>
		public const int HardParticleCap = 5000;

		private static int downgrades;
		private static FxTier lastConfigured = FxTier.High;
		private static float lowFpsSeconds;

		public static FxTier Configured => ArcaneClientConfig.Instance?.EffectQuality ?? FxTier.High;

		public static FxTier Effective => (FxTier)Math.Max(0, (int)Configured - downgrades);

		public static FxTierSettings Current => table[(int)Effective];

		public static FxTierSettings For(FxTier tier) => table[(int)tier];

		/// <summary>Distortion strength 0..1 after tier and the client switch.</summary>
		public static float Distortion => ArcaneClientConfig.Instance?.Distortion == false ? 0f : Current.Distortion;

		/// <summary>Segments for a circle of the given radius in pixels (64 px radius gets the tier's full count).</summary>
		public static int Segments(float radius)
		{
			int full = Current.CircleSegments;
			return Math.Clamp((int)(full * radius / 64f), 12, full * 2);
		}

		/// <summary>Scales a particle count written for the High tier to the current tier.</summary>
		public static int Particles(int countAtHigh)
		{
			if (countAtHigh <= 0)
				return 0;
			return Math.Max(1, countAtHigh * Current.ParticleCap / table[(int)FxTier.High].ParticleCap);
		}

		/// <summary>Trail length in points for the current tier.</summary>
		public static int TrailLength(int lengthAtHigh) => Math.Max(2, (int)(lengthAtHigh * Current.TrailScale));

		/// <summary>Called once per update tick on clients.</summary>
		internal static void UpdateAutoDowngrade()
		{
			if (Configured != lastConfigured) {
				lastConfigured = Configured;
				downgrades = 0;
				lowFpsSeconds = 0f;
			}
			if (ArcaneClientConfig.Instance?.AutoDowngrade == false || Main.gamePaused || !Main.hasFocus) {
				lowFpsSeconds = 0f;
				return;
			}
			// shortcut: Main.frameRate is the last second's frame count; good enough for a 3 s rule. Never upgrades again until the config changes or the world reloads.
			lowFpsSeconds = Main.frameRate > 0 && Main.frameRate < 50 ? lowFpsSeconds + 1f / 60f : 0f;
			if (lowFpsSeconds >= 3f && Effective > FxTier.Low) {
				downgrades++;
				lowFpsSeconds = 0f;
			}
		}

		internal static void Reset()
		{
			downgrades = 0;
			lowFpsSeconds = 0f;
		}
	}
}
