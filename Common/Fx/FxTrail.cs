using System;
using Microsoft.Xna.Framework;

namespace ArcaneResonance.Common.Fx
{
	/// <summary>
	/// Position history drawn as a tapered strip. Keep one per projectile (client side), Push once per tick,
	/// Draw between FxPrim.Begin and Flush. Length is scaled by the tier's TrailScale at construction.
	/// </summary>
	public sealed class FxTrail
	{
		private readonly Vector2[] points;
		private readonly Vector2[] ordered;
		private int head, filled;

		/// <param name="lengthAtHigh">Points kept on the High tier.</param>
		public FxTrail(int lengthAtHigh)
		{
			int n = FxQuality.TrailLength(lengthAtHigh);
			points = new Vector2[n];
			ordered = new Vector2[n];
		}

		public void Push(Vector2 worldPos)
		{
			points[head] = worldPos;
			head = (head + 1) % points.Length;
			filled = Math.Min(filled + 1, points.Length);
		}

		public void Clear() => filled = head = 0;

		/// <summary>Newest point gets headWidth / headColor, the oldest tapers to zero / tailColor.</summary>
		public void Draw(float headWidth, Color headColor, Color tailColor)
		{
			if (filled < 2)
				return;
			// Oldest first so t = 0 is the tail.
			for (int i = 0; i < filled; i++)
				ordered[i] = points[(head - filled + i + points.Length) % points.Length];
			FxPrim.Polyline(ordered.AsSpan(0, filled), false, t => headWidth * t, t => Color.Lerp(tailColor, headColor, t) * t);
		}
	}
}
